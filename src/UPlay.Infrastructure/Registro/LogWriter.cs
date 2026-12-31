using System.Globalization;
using System.Text;
using System.Threading.Channels;
using UPlay.Application.Eventos;
using UPlay.Application.Puertos;

namespace UPlay.Infrastructure.Registro;

/// <summary>
/// Asynchronous technical log writer (RF-06, RF-07, plan.md §5.3).
/// <see cref="Write"/> only enqueues; a background task performs disk I/O.
/// Use <see cref="FlushAsync"/> to drain queued entries deterministically and
/// <see cref="DisposeAsync"/> or <see cref="Dispose"/> to close the writer.
/// Disk failures never throw from <see cref="Write"/>; they are kept in memory
/// through <see cref="HasWriteFailure"/>, <see cref="LastWriteFailure"/> and <see cref="WriteFailed"/>.
/// </summary>
public sealed class LogWriter : IAppLog, IAsyncDisposable, IDisposable
{
    public const string LogsFolderName = "logs";
    public const string ActiveFileName = "gamehub-000001.log";
    public const string TruncationMarker = "[TRUNCADO]";

    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    private static readonly int NewLineByteCount = Encoding.UTF8.GetByteCount(Environment.NewLine);
    private static readonly int TruncationMarkerByteCount = Encoding.UTF8.GetByteCount(TruncationMarker);

    private readonly Channel<QueueItem> _channel;
    private readonly ISecretRedactor _redactor;
    private readonly LogFileSet _fileSet;
    private readonly LogLimits _limits;
    private readonly Task _backgroundTask;
    private StreamWriter? _writer;
    private long _nextSeq;
    private Exception? _lastWriteFailure;
    private int _disposed;

    public LogWriter(string logsDirectory, ISecretRedactor redactor)
        : this(logsDirectory, redactor, LogLimits.Production)
    {
    }

    internal LogWriter(string logsDirectory, ISecretRedactor redactor, LogLimits limits)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logsDirectory);
        ArgumentNullException.ThrowIfNull(redactor);
        ArgumentNullException.ThrowIfNull(limits);

        LogsDirectory = logsDirectory;
        _fileSet = new LogFileSet(logsDirectory, limits);
        _limits = limits;
        _redactor = redactor;
        _channel = Channel.CreateUnbounded<QueueItem>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });

        try
        {
            _fileSet.Initialize();
            _nextSeq = ReadLastSequence(_fileSet.ActivePath);
        }
        catch (Exception ex)
        {
            RecordFailure(ex);
        }

        _backgroundTask = Task.Run(ProcessAsync);
    }

    public string LogsDirectory { get; }

    public string ActiveLogPath => _fileSet.ActivePath;

    public bool HasWriteFailure => Volatile.Read(ref _lastWriteFailure) is not null;

    public Exception? LastWriteFailure => Volatile.Read(ref _lastWriteFailure);

    public event Action<Exception>? WriteFailed;

    public void Write(AppLogLevel level, AppEventCode code, string message, Exception? exception = null)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        var entry = new LogEntry(level, code, message ?? string.Empty, exception);
        _channel.Writer.TryWrite(new EntryItem(entry));
    }

    /// <summary>Waits until every entry enqueued before this call has been written or has failed.</summary>
    public async Task FlushAsync()
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_channel.Writer.TryWrite(new FlushItem(completion)))
        {
            return;
        }

        await completion.Task.ConfigureAwait(false);
    }

    /// <summary>
    /// Synchronously waits a bounded time for queued entries to be written without depending on
    /// the UI thread. Used on terminal error paths where asynchronous continuations may not run.
    /// Returns <see langword="true"/> if the queue drained before the timeout.
    /// </summary>
    public bool TryFlush(TimeSpan timeout)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return true;
        }

        try
        {
            return FlushAsync().Wait(timeout);
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _channel.Writer.TryComplete();
        try
        {
            await _backgroundTask.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            RecordFailure(ex);
        }
    }

    public void Dispose()
    {
        DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private async Task ProcessAsync()
    {
        try
        {
            await foreach (var item in _channel.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                switch (item)
                {
                    case EntryItem entry:
                        WriteEntry(entry.Entry);
                        break;
                    case FlushItem flush:
                        FlushWriter();
                        flush.Completion.TrySetResult();
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            RecordFailure(ex);
        }
        finally
        {
            while (_channel.Reader.TryRead(out var remaining))
            {
                if (remaining is FlushItem flush)
                {
                    flush.Completion.TrySetResult();
                }
            }

            FlushWriter();
            CloseWriter();
        }
    }

    private void WriteEntry(LogEntry entry)
    {
        try
        {
            var nextSeq = _nextSeq + 1;
            var line = FormatLine(nextSeq, entry);
            var lineBytes = LineByteCount(line);

            if (_fileSet.ShouldRotate(lineBytes))
            {
                Rotate(entry);
                return;
            }

            AppendLine(nextSeq, line, lineBytes);
        }
        catch (Exception ex)
        {
            RecordFailure(ex);
            CloseWriter();
        }
    }

    private void Rotate(LogEntry triggeringEntry)
    {
        var previousFileName = _fileSet.ActiveFileName;
        CloseWriter();
        var newFileName = _fileSet.Rotate();

        var rotationSeq = _nextSeq + 1;
        var rotationEntry = new LogEntry(
            AppLogLevel.Info,
            AppEventCode.LogRotation,
            $"{previousFileName} -> {newFileName}",
            null);
        var rotationLine = FormatLine(rotationSeq, rotationEntry);
        AppendLine(rotationSeq, rotationLine, LineByteCount(rotationLine));

        var entrySeq = _nextSeq + 1;
        var entryLine = FormatLine(entrySeq, triggeringEntry);
        AppendLine(entrySeq, entryLine, LineByteCount(entryLine));
    }

    private void AppendLine(long seq, string line, int byteCount)
    {
        var writer = EnsureWriter();
        _nextSeq = seq;
        writer.WriteLine(line);
        writer.Flush();
        _fileSet.AddBytes(byteCount);
    }

    private static int LineByteCount(string line)
    {
        return Encoding.UTF8.GetByteCount(line) + NewLineByteCount;
    }

    private StreamWriter EnsureWriter()
    {
        if (_writer is not null)
        {
            return _writer;
        }

        // La carpeta de registros no se crea aquí: la carpeta de datos solo la crea el
        // arranque con decisión del usuario (RF-03, CA-18). Si falta, el fallo de E/S se
        // registra en memoria y se comunica mediante el aviso de la barra superior.
        var stream = new FileStream(ActiveLogPath, FileMode.Append, FileAccess.Write, FileShare.Read);
        _fileSet.SyncSize(stream.Length);
        _writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return _writer;
    }

    private string FormatLine(long seq, LogEntry entry)
    {
        var text = _redactor.Redact(entry.Message);
        if (entry.Error is not null)
        {
            var exceptionText = _redactor.Redact(entry.Error.ToString());
            text = text.Length == 0 ? exceptionText : text + " | " + exceptionText;
        }

        var escaped = EscapeLineBreaks(text);
        var seqText = seq.ToString("D10", CultureInfo.InvariantCulture);
        var timestamp = DateTimeOffset.UtcNow.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        var level = LevelText(entry.Level);
        var code = CodeText(entry.Code);
        var prefix = $"{seqText}|{timestamp}|{level}|{code}|";
        var maxEntryBytes = (int)Math.Min(_limits.MaxEntryBytes, Math.Min(_limits.MaxFileBytes, int.MaxValue));
        var maxTextBytes = maxEntryBytes - NewLineByteCount - Encoding.UTF8.GetByteCount(prefix);
        if (maxTextBytes < 0)
        {
            maxTextBytes = 0;
        }

        if (Encoding.UTF8.GetByteCount(escaped) > maxTextBytes)
        {
            if (maxTextBytes > TruncationMarkerByteCount)
            {
                escaped = TruncateUtf8(escaped, maxTextBytes - TruncationMarkerByteCount) + TruncationMarker;
            }
            else
            {
                escaped = TruncationMarker;
            }
        }

        return prefix + escaped;
    }

    private static string TruncateUtf8(string value, int maxBytes)
    {
        if (maxBytes <= 0)
        {
            return string.Empty;
        }

        if (Encoding.UTF8.GetByteCount(value) <= maxBytes)
        {
            return value;
        }

        var bytes = Encoding.UTF8.GetBytes(value);
        var length = Math.Min(maxBytes, bytes.Length);
        while (length > 0 && (bytes[length] & 0xC0) == 0x80)
        {
            length--;
        }

        return Encoding.UTF8.GetString(bytes, 0, length);
    }

    private static string EscapeLineBreaks(string text)
    {
        if (!text.Contains('\r') && !text.Contains('\n'))
        {
            return text;
        }

        return text
            .Replace("\r\n", "\\n", StringComparison.Ordinal)
            .Replace("\r", "\\n", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal);
    }

    private static string LevelText(AppLogLevel level) => level switch
    {
        AppLogLevel.Info => "INFO",
        AppLogLevel.Warning => "WARN",
        AppLogLevel.Error => "ERROR",
        _ => "INFO"
    };

    private static string CodeText(AppEventCode code) => code switch
    {
        AppEventCode.AppStart => "APP_START",
        AppEventCode.AppStop => "APP_STOP",
        AppEventCode.ConfigCorrupt => "CONFIG_CORRUPT",
        AppEventCode.ConfigBackup => "CONFIG_BACKUP",
        AppEventCode.UnhandledException => "UNHANDLED_EXCEPTION",
        AppEventCode.LogRotation => "LOG_ROTATION",
        AppEventCode.SecondInstance => "SECOND_INSTANCE",
        AppEventCode.DiagnosticsExport => "DIAG_EXPORT",
        AppEventCode.DatabaseCreated => "DATABASE_CREATED",
        AppEventCode.DatabaseOpened => "DATABASE_OPENED",
        AppEventCode.DatabaseOpenedReadOnly => "DATABASE_OPENED_READONLY",
        AppEventCode.DatabaseMigrationStarted => "DATABASE_MIGRATION_STARTED",
        AppEventCode.DatabaseMigrationCompleted => "DATABASE_MIGRATION_COMPLETED",
        AppEventCode.DatabaseMigrationFailed => "DATABASE_MIGRATION_FAILED",
        AppEventCode.DatabaseBackupFailed => "DATABASE_BACKUP_FAILED",
        AppEventCode.DatabaseBackupCreated => "DATABASE_BACKUP_CREATED",
        AppEventCode.DatabaseOpenFailed => "DATABASE_OPEN_FAILED",
        AppEventCode.DatabaseCorrupt => "DATABASE_CORRUPT",
        AppEventCode.DatabaseFutureVersion => "DATABASE_FUTURE_VERSION",
        AppEventCode.DatabaseLocked => "DATABASE_LOCKED",
        AppEventCode.DatabaseLockTimeout => "DATABASE_LOCK_TIMEOUT",
        AppEventCode.DatabaseIntegrityFailure => "DATABASE_INTEGRITY_FAILURE",
        AppEventCode.DatabaseDamagedPreserved => "DATABASE_DAMAGED_PRESERVED",
        AppEventCode.DatabaseRecoveryStarted => "DATABASE_RECOVERY_STARTED",
        AppEventCode.DatabaseRecoveryCompleted => "DATABASE_RECOVERY_COMPLETED",
        AppEventCode.DatabaseRecoveryFailed => "DATABASE_RECOVERY_FAILED",
        AppEventCode.DatabaseWriteFailed => "DATABASE_WRITE_FAILED",
        AppEventCode.CredentialUnreadable => "CREDENTIAL_UNREADABLE",
        _ => code.ToString().ToUpperInvariant()
    };

    private static long ReadLastSequence(string path)
    {
        if (!File.Exists(path))
        {
            return 0;
        }

        long last = 0;
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('|');
            if (separator <= 0)
            {
                continue;
            }

            if (long.TryParse(
                    line.AsSpan(0, separator),
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var seq)
                && seq > last)
            {
                last = seq;
            }
        }

        return last;
    }

    private void FlushWriter()
    {
        try
        {
            _writer?.Flush();
        }
        catch (Exception ex)
        {
            RecordFailure(ex);
            CloseWriter();
        }
    }

    private void CloseWriter()
    {
        try
        {
            _writer?.Dispose();
        }
        catch (Exception ex)
        {
            RecordFailure(ex);
        }
        finally
        {
            _writer = null;
        }
    }

    private void RecordFailure(Exception exception)
    {
        Volatile.Write(ref _lastWriteFailure, exception);
        var handler = WriteFailed;
        if (handler is null)
        {
            return;
        }

        foreach (var subscriber in handler.GetInvocationList())
        {
            try
            {
                ((Action<Exception>)subscriber)(exception);
            }
            catch
            {
                // A failing subscriber must not stop the log writer.
            }
        }
    }

    private abstract record QueueItem;

    private sealed record EntryItem(LogEntry Entry) : QueueItem;

    private sealed record FlushItem(TaskCompletionSource Completion) : QueueItem;

    private sealed record LogEntry(AppLogLevel Level, AppEventCode Code, string Message, Exception? Error);
}
