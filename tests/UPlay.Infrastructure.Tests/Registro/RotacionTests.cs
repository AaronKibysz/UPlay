using System.Globalization;
using System.Text.RegularExpressions;
using UPlay.Application.Eventos;
using UPlay.Application.Puertos;
using UPlay.Infrastructure.Registro;
using UPlay.Infrastructure.Seguridad;
using Xunit;

namespace UPlay.Infrastructure.Tests.Registro;

public sealed class RotacionTests
{
    private static readonly Regex LogFilePattern = new(
        @"^gamehub-[0-9]{6}\.log$",
        RegexOptions.CultureInvariant);

    [Fact]
    public void ProductionLimits_MatchRf07Constants()
    {
        Assert.Equal(2L * 1024 * 1024, LogLimits.ProductionMaxFileBytes);
        Assert.Equal(5, LogLimits.ProductionMaxFileCount);
        Assert.Equal(64 * 1024, LogLimits.ProductionMaxEntryBytes);
        Assert.Equal(10L * 1024 * 1024, LogLimits.ProductionTotalMaxBytes);
        Assert.Equal(LogLimits.ProductionMaxFileBytes, LogLimits.Production.MaxFileBytes);
        Assert.Equal(LogLimits.ProductionMaxFileCount, LogLimits.Production.MaxFileCount);
        Assert.Equal(LogLimits.ProductionMaxEntryBytes, LogLimits.Production.MaxEntryBytes);
    }

    [Fact]
    public async Task Write_OversizedEntry_IsTruncatedWithMarkerAndRespectsLimits()
    {
        using var temp = new TempLogDirectory();
        const int maxEntryBytes = 512;
        var limits = new LogLimits(2 * 1024, 3, maxEntryBytes);
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor(), limits);

        writer.Write(AppLogLevel.Error, AppEventCode.UnhandledException, new string('x', 10_000));
        await writer.FlushAsync();

        var line = Assert.Single(await SharedLogFileReader.ReadAllLinesAsync(writer.ActiveLogPath));
        Assert.True(
            System.Text.Encoding.UTF8.GetByteCount(line) + Environment.NewLine.Length <= maxEntryBytes,
            $"La línea ocupa {System.Text.Encoding.UTF8.GetByteCount(line)} bytes.");
        Assert.EndsWith(LogWriter.TruncationMarker, line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Write_OversizedEntryWhenMaxEntryExceedsFileLimit_StillWritesOnce()
    {
        using var temp = new TempLogDirectory();
        var limits = new LogLimits(300, 2, MaxEntryBytes: 1024);
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor(), limits);

        writer.Write(AppLogLevel.Info, AppEventCode.AppStart, new string('y', 1_000));
        writer.Write(AppLogLevel.Info, AppEventCode.AppStart, "después");
        await writer.FlushAsync();

        var files = GetLogFiles(temp.LogsPath);
        Assert.Equal(2, files.Length);
        foreach (var file in files)
        {
            Assert.True(new FileInfo(file).Length <= limits.MaxFileBytes, $"El archivo {file} supera el límite.");
        }

        var activeLines = await SharedLogFileReader.ReadAllLinesAsync(writer.ActiveLogPath);
        Assert.Contains(activeLines, line => line.EndsWith("|APP_START|después", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Write_WhenSizeLimitIsExceeded_RotatesAndDeletesOldestLog()
    {
        using var temp = new TempLogDirectory();
        const long maxFileBytes = 2 * 1024;
        const int maxFileCount = 3;
        var limits = new LogLimits(maxFileBytes, maxFileCount);
        Directory.CreateDirectory(temp.LogsPath);
        var ct = TestContext.Current.CancellationToken;
        var foreignNote = Path.Combine(temp.LogsPath, "notas.txt");
        await File.WriteAllTextAsync(foreignNote, "archivo ajeno", ct);

        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor(), limits);

        for (var i = 0; i < 50; i++)
        {
            writer.Write(AppLogLevel.Info, AppEventCode.AppStart, $"{i:D3}-{new string('x', 180)}");
        }

        await writer.FlushAsync();

        var logFiles = GetLogFiles(temp.LogsPath)
            .Select(path => new FileEntry(path, ParseFileSequence(path)))
            .OrderBy(entry => entry.Sequence)
            .ToArray();

        Assert.Equal(maxFileCount, logFiles.Length);
        Assert.True(logFiles[0].Sequence > 1, "El archivo más antiguo debería haberse eliminado.");
        Assert.Equal(logFiles[0].Sequence + 1, logFiles[1].Sequence);
        Assert.Equal(logFiles[0].Sequence + 2, logFiles[2].Sequence);
        Assert.Equal(logFiles[^1].Path, writer.ActiveLogPath, ignoreCase: true);
        Assert.True(File.Exists(writer.ActiveLogPath));

        var previousSeq = 0L;
        foreach (var file in logFiles)
        {
            Assert.True(new FileInfo(file.Path).Length <= maxFileBytes, $"El archivo {file.Path} supera el límite.");
            foreach (var line in await SharedLogFileReader.ReadAllLinesAsync(file.Path))
            {
                var seq = ParseLineSequence(line);
                Assert.True(seq > previousSeq, $"seq no creciente: {previousSeq} -> {seq}");
                previousSeq = seq;
            }
        }

        writer.Write(AppLogLevel.Info, AppEventCode.AppStart, "después de rotar");
        await writer.FlushAsync();

        var activeLines = await SharedLogFileReader.ReadAllLinesAsync(writer.ActiveLogPath);
        Assert.True(
            activeLines.Any(line => line.EndsWith("|APP_START|después de rotar", StringComparison.Ordinal)),
            "La sesión debe seguir escribiendo después de rotar.");

        Assert.True(File.Exists(foreignNote));
        Assert.Equal("archivo ajeno", await File.ReadAllTextAsync(foreignNote, ct));
    }

    [Fact]
    public async Task Rotation_WritesLogRotationEventInNewFile()
    {
        using var temp = new TempLogDirectory();
        var limits = new LogLimits(512, 3);
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor(), limits);
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        writer.Write(AppLogLevel.Info, AppEventCode.AppStart, new string('a', 200));
        writer.Write(AppLogLevel.Info, AppEventCode.AppStart, new string('b', 200));
        writer.Write(AppLogLevel.Info, AppEventCode.AppStart, "entrada que rota");
        await writer.FlushAsync();

        var after = DateTimeOffset.UtcNow.AddSeconds(1);
        var newFile = Path.Combine(temp.LogsPath, "gamehub-000002.log");
        Assert.Equal(newFile, writer.ActiveLogPath, ignoreCase: true);

        var lines = await SharedLogFileReader.ReadAllLinesAsync(newFile);
        Assert.Equal(2, lines.Length);

        var parts = lines[0].Split('|', 5);
        Assert.Equal(5, parts.Length);
        Assert.Equal("0000000003", parts[0]);
        Assert.True(
            DateTimeOffset.TryParseExact(
                parts[1],
                "yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var timestamp),
            $"Marca temporal con formato inesperado: {parts[1]}");
        Assert.Equal(TimeSpan.Zero, timestamp.Offset);
        Assert.InRange(timestamp, before, after);
        Assert.Equal("INFO", parts[2]);
        Assert.Equal("LOG_ROTATION", parts[3]);
        Assert.Equal("gamehub-000001.log -> gamehub-000002.log", parts[4]);

        var triggeringParts = lines[1].Split('|', 5);
        Assert.Equal("0000000004", triggeringParts[0]);
        Assert.Equal("APP_START", triggeringParts[3]);
        Assert.Equal("entrada que rota", triggeringParts[4]);
    }

    [Fact]
    public async Task Restart_ContinuesSequenceFromNewestLogAndLeavesForeignFilesUntouched()
    {
        using var temp = new TempLogDirectory();
        Directory.CreateDirectory(temp.LogsPath);
        var ct = TestContext.Current.CancellationToken;

        var oldestPath = Path.Combine(temp.LogsPath, "gamehub-000001.log");
        var middlePath = Path.Combine(temp.LogsPath, "gamehub-000002.log");
        var newestPath = Path.Combine(temp.LogsPath, "gamehub-000003.log");
        var oldestContent = BuildLine(5, "APP_START", "antiguo") + Environment.NewLine;
        var middleContent = BuildLine(6, "APP_START", "intermedio") + Environment.NewLine;
        var newestContent =
            BuildLine(8, "APP_START", "previo-1") + Environment.NewLine +
            BuildLine(9, "APP_STOP", "previo-2") + Environment.NewLine;
        await File.WriteAllTextAsync(oldestPath, oldestContent, ct);
        await File.WriteAllTextAsync(middlePath, middleContent, ct);
        await File.WriteAllTextAsync(newestPath, newestContent, ct);

        var foreignFiles = new Dictionary<string, string>
        {
            ["notas.txt"] = "archivo ajeno",
            ["gamehub-abc.log"] = "no sigue el patrón",
            ["gamehub-000003.log.bak"] = "copia ajena"
        };
        foreach (var (name, content) in foreignFiles)
        {
            await File.WriteAllTextAsync(Path.Combine(temp.LogsPath, name), content, ct);
        }

        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor());
        writer.Write(AppLogLevel.Info, AppEventCode.AppStart, "reinicio");
        await writer.FlushAsync();

        Assert.Equal(newestPath, writer.ActiveLogPath, ignoreCase: true);

        var newestLines = await SharedLogFileReader.ReadAllLinesAsync(newestPath);
        Assert.Equal(3, newestLines.Length);
        Assert.StartsWith("0000000008|", newestLines[0]);
        Assert.StartsWith("0000000009|", newestLines[1]);
        Assert.StartsWith("0000000010|", newestLines[2]);
        Assert.EndsWith("|APP_START|reinicio", newestLines[2], StringComparison.Ordinal);

        Assert.Equal(oldestContent, await File.ReadAllTextAsync(oldestPath, ct));
        Assert.Equal(middleContent, await File.ReadAllTextAsync(middlePath, ct));
        foreach (var (name, content) in foreignFiles)
        {
            Assert.Equal(content, await File.ReadAllTextAsync(Path.Combine(temp.LogsPath, name), ct));
        }
    }

    [Fact]
    public async Task Restart_RotationContinuesNumberingAndDeletesOnlyOldestMatchingLog()
    {
        using var temp = new TempLogDirectory();
        Directory.CreateDirectory(temp.LogsPath);
        var ct = TestContext.Current.CancellationToken;

        var oldestPath = Path.Combine(temp.LogsPath, "gamehub-000001.log");
        var middlePath = Path.Combine(temp.LogsPath, "gamehub-000002.log");
        var previousActivePath = Path.Combine(temp.LogsPath, "gamehub-000004.log");
        await File.WriteAllTextAsync(oldestPath, BuildLine(1, "APP_START", "uno") + Environment.NewLine, ct);
        await File.WriteAllTextAsync(middlePath, BuildLine(2, "APP_START", "dos") + Environment.NewLine, ct);
        await File.WriteAllTextAsync(
            previousActivePath,
            BuildLine(7, "APP_START", new string('z', 250)) + Environment.NewLine,
            ct);

        var foreignPatternPath = Path.Combine(temp.LogsPath, "gamehub-abc.log");
        var foreignBackupPath = Path.Combine(temp.LogsPath, "gamehub-000004.log.bak");
        await File.WriteAllTextAsync(foreignPatternPath, "archivo ajeno", ct);
        await File.WriteAllTextAsync(foreignBackupPath, "copia ajena", ct);

        var limits = new LogLimits(300, 3);
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor(), limits);
        Assert.Equal(previousActivePath, writer.ActiveLogPath, ignoreCase: true);

        writer.Write(AppLogLevel.Info, AppEventCode.AppStart, "después de reiniciar");
        await writer.FlushAsync();

        var newPath = Path.Combine(temp.LogsPath, "gamehub-000005.log");
        Assert.Equal(newPath, writer.ActiveLogPath, ignoreCase: true);
        Assert.True(File.Exists(newPath));
        Assert.False(File.Exists(oldestPath), "El archivo más antiguo por número de secuencia debería haberse eliminado.");
        Assert.True(File.Exists(middlePath));
        Assert.True(File.Exists(previousActivePath), "El archivo activo anterior no se borra al rotar.");

        var newLines = await SharedLogFileReader.ReadAllLinesAsync(newPath);
        Assert.Equal(2, newLines.Length);
        var rotationParts = newLines[0].Split('|', 5);
        Assert.Equal("0000000008", rotationParts[0]);
        Assert.Equal("INFO", rotationParts[2]);
        Assert.Equal("LOG_ROTATION", rotationParts[3]);
        Assert.Equal("gamehub-000004.log -> gamehub-000005.log", rotationParts[4]);
        Assert.StartsWith("0000000009|", newLines[1]);

        Assert.Equal("archivo ajeno", await File.ReadAllTextAsync(foreignPatternPath, ct));
        Assert.Equal("copia ajena", await File.ReadAllTextAsync(foreignBackupPath, ct));
        Assert.Equal(3, GetLogFiles(temp.LogsPath).Length);
    }

    [Fact]
    public async Task Rotation_NeverDeletesCurrentActiveFile()
    {
        using var temp = new TempLogDirectory();
        var limits = new LogLimits(400, 2);
        await using var writer = new LogWriter(temp.LogsPath, new RegexSecretRedactor(), limits);

        for (var i = 0; i < 30; i++)
        {
            writer.Write(AppLogLevel.Info, AppEventCode.AppStart, $"{i:D3}-{new string('y', 150)}");
        }

        await writer.FlushAsync();

        var logFiles = GetLogFiles(temp.LogsPath)
            .Select(path => new FileEntry(path, ParseFileSequence(path)))
            .OrderBy(entry => entry.Sequence)
            .ToArray();

        Assert.Equal(2, logFiles.Length);
        Assert.True(File.Exists(writer.ActiveLogPath));
        Assert.Equal(logFiles[^1].Path, writer.ActiveLogPath, ignoreCase: true);
    }

    private static string[] GetLogFiles(string logsDirectory)
    {
        return Directory.GetFiles(logsDirectory)
            .Where(path =>
            {
                var fileName = Path.GetFileName(path);
                return fileName is not null && LogFilePattern.IsMatch(fileName);
            })
            .ToArray();
    }

    private static string BuildLine(long seq, string code, string message)
    {
        return $"{seq.ToString("D10", CultureInfo.InvariantCulture)}|2026-12-26T10:15:03.120Z|INFO|{code}|{message}";
    }

    private static long ParseFileSequence(string path)
    {
        var fileName = Path.GetFileName(path) ?? throw new InvalidOperationException("La ruta no tiene nombre de archivo.");
        var number = fileName["gamehub-".Length..^".log".Length];
        return long.Parse(number, CultureInfo.InvariantCulture);
    }

    private static long ParseLineSequence(string line)
    {
        var separator = line.IndexOf('|');
        return long.Parse(line.AsSpan(0, separator), CultureInfo.InvariantCulture);
    }

    private sealed record FileEntry(string Path, long Sequence);
}
