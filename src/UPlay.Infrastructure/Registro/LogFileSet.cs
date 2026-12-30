using System.Globalization;
using System.Text.RegularExpressions;

namespace UPlay.Infrastructure.Registro;

/// <summary>
/// Technical log size limits (RF-07, plan.md §5.3, B-03).
/// Production values are fixed constants; other values are only injectable from tests.
/// </summary>
internal sealed record LogLimits(long MaxFileBytes, int MaxFileCount, int MaxEntryBytes = LogLimits.ProductionMaxEntryBytes)
{
    public const long ProductionMaxFileBytes = 2L * 1024 * 1024;
    public const int ProductionMaxFileCount = 5;
    public const int ProductionMaxEntryBytes = 64 * 1024;
    public const long ProductionTotalMaxBytes = ProductionMaxFileBytes * ProductionMaxFileCount;

    public static LogLimits Production { get; } = new(ProductionMaxFileBytes, ProductionMaxFileCount, ProductionMaxEntryBytes);

    public void Validate()
    {
        if (MaxFileBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxFileBytes));
        }

        if (MaxFileCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxFileCount));
        }

        if (MaxEntryBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxEntryBytes));
        }
    }
}

/// <summary>
/// Tracks the set of technical log files in <c>logs</c> (RF-07, CA-05, plan.md §5.3):
/// discovers the newest <c>gamehub-NNNNNN.log</c> as active on startup, decides size-based
/// rotation and deletes only the oldest matching log file when the file count limit is exceeded.
/// Files that do not match the log file name pattern are never deleted.
/// </summary>
internal sealed class LogFileSet
{
    private const string FileNamePrefix = "gamehub-";
    private const string FileNameExtension = ".log";

    private static readonly Regex LogFileNameRegex = new(
        @"^gamehub-(?<sequence>[0-9]{6})\.log$",
        RegexOptions.CultureInvariant);

    private readonly LogLimits _limits;
    private long _activeSequence = 1;
    private long _activeSize;

    public LogFileSet(string logsDirectory, LogLimits limits)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logsDirectory);
        ArgumentNullException.ThrowIfNull(limits);
        limits.Validate();

        LogsDirectory = logsDirectory;
        _limits = limits;
    }

    public string LogsDirectory { get; }

    public string ActiveFileName => FormatFileName(_activeSequence);

    public string ActivePath => Path.Combine(LogsDirectory, ActiveFileName);

    public long ActiveSize => _activeSize;

    /// <summary>
    /// Selects the newest existing matching log file as active without creating the logs folder.
    /// No write path creates the data folder or the logs folder: if the folder is missing the
    /// writer reports an I/O failure in memory (RF-03, CA-18, T-009).
    /// </summary>
    public void Initialize()
    {
        var files = EnumerateLogFiles();
        if (files.Count == 0)
        {
            _activeSequence = 1;
            _activeSize = 0;
            return;
        }

        var newest = files[^1];
        _activeSequence = newest.Sequence;
        _activeSize = newest.Size;
    }

    public bool ShouldRotate(long incomingBytes)
    {
        return _activeSize > 0 && incomingBytes > _limits.MaxFileBytes - _activeSize;
    }

    public void AddBytes(long bytes)
    {
        _activeSize += bytes;
    }

    public void SyncSize(long size)
    {
        _activeSize = size;
    }

    /// <summary>
    /// Switches to the next sequence number and deletes the oldest matching log files until
    /// the file count limit, including the new file, is satisfied.
    /// </summary>
    /// <returns>Name of the new active log file.</returns>
    public string Rotate()
    {
        var files = EnumerateLogFiles();

        var maxSequence = _activeSequence;
        foreach (var file in files)
        {
            if (file.Sequence > maxSequence)
            {
                maxSequence = file.Sequence;
            }
        }

        var newSequence = maxSequence + 1;
        var remainingToDelete = files.Count + 1 - _limits.MaxFileCount;
        foreach (var file in files)
        {
            if (remainingToDelete <= 0)
            {
                break;
            }

            if (file.Sequence == newSequence)
            {
                continue;
            }

            File.Delete(file.Path);
            remainingToDelete--;
        }

        _activeSequence = newSequence;
        _activeSize = 0;
        return ActiveFileName;
    }

    private List<LogFileEntry> EnumerateLogFiles()
    {
        var files = new List<LogFileEntry>();
        if (!Directory.Exists(LogsDirectory))
        {
            return files;
        }

        foreach (var path in Directory.EnumerateFiles(LogsDirectory))
        {
            var fileName = Path.GetFileName(path);
            if (fileName is null)
            {
                continue;
            }

            var match = LogFileNameRegex.Match(fileName);
            if (!match.Success)
            {
                continue;
            }

            if (!long.TryParse(
                    match.Groups["sequence"].Value,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var sequence))
            {
                continue;
            }

            files.Add(new LogFileEntry(sequence, path, new FileInfo(path).Length));
        }

        files.Sort(static (left, right) => left.Sequence.CompareTo(right.Sequence));
        return files;
    }

    private static string FormatFileName(long sequence)
    {
        return FileNamePrefix + sequence.ToString("D6", CultureInfo.InvariantCulture) + FileNameExtension;
    }

    private sealed record LogFileEntry(long Sequence, string Path, long Size);
}
