using System.Text;
using UPlay.Application.Configuracion;
using UPlay.Application.Diagnosticos;
using UPlay.Application.Eventos;
using UPlay.Application.Puertos;
using UPlay.Infrastructure.Configuracion;
using UPlay.Infrastructure.Datos;
using UPlay.Infrastructure.Diagnosticos;
using UPlay.Infrastructure.Registro;
using UPlay.Infrastructure.Seguridad;
using UPlay.Infrastructure.Tests.Registro;
using Xunit;

namespace UPlay.Infrastructure.Tests.Diagnosticos;

public sealed class ExportacionAtomicaTests : IDisposable
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 29, 9, 30, 0, TimeSpan.Zero);
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string _testBase;
    private readonly string _dataFolderPath;
    private readonly string _logsPath;
    private readonly string _tmpPath;
    private readonly string _destinationPath;

    public ExportacionAtomicaTests()
    {
        _testBase = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        _dataFolderPath = Path.Combine(_testBase, DataFolderLocator.FolderName);
        _logsPath = Path.Combine(_dataFolderPath, DataFolderInitializer.LogsFolderName);
        _tmpPath = Path.Combine(_dataFolderPath, DataFolderInitializer.TmpFolderName);
        _destinationPath = Path.Combine(_testBase, "destino");
        Directory.CreateDirectory(_logsPath);
        Directory.CreateDirectory(_tmpPath);
        Directory.CreateDirectory(_destinationPath);
        File.WriteAllText(
            Path.Combine(_dataFolderPath, JsonConfigStore.ConfigFileName),
            """{"schemaVersion":1,"settings":{}}""",
            Utf8NoBom);
        File.WriteAllText(
            Path.Combine(_logsPath, "gamehub-000001.log"),
            "0000000001|2026-12-29T09:00:00.000Z|INFO|APP_START|inicio de prueba",
            Utf8NoBom);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testBase))
        {
            Directory.Delete(_testBase, recursive: true);
        }
    }

    [Fact]
    public async Task ExportAsync_Success_CreatesCompletePackageAndLogsDiagExportOnce()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var log = new LogWriter(_logsPath, new RegexSecretRedactor());
        log.Write(AppLogLevel.Info, AppEventCode.AppStart, "GAME HUB 0.1.0 iniciado");
        await log.FlushAsync();

        var exporter = new DiagnosticsExporter(
            new DataFolderLocator(_testBase),
            CreateBuilder(),
            log,
            new FixedTimeProvider(FixedUtcNow));

        var result = await exporter.ExportAsync(_destinationPath, ct);

        var expectedPath = Path.Combine(_destinationPath, "GAMEHUB-diagnostico-20261229T093000Z");
        Assert.True(result.Succeeded);
        Assert.Equal(expectedPath, result.PackagePath);
        Assert.Null(result.FailureReason);
        Assert.True(Directory.Exists(expectedPath));
        Assert.False(Directory.Exists(expectedPath + DiagnosticsExporter.PartialSuffix));
        Assert.False(File.Exists(expectedPath + DiagnosticsExporter.PartialSuffix));
        Assert.Equal(["GAMEHUB-diagnostico-20261229T093000Z"], Directory.GetFileSystemEntries(_destinationPath).Select(Path.GetFileName));

        Assert.True(File.Exists(Path.Combine(expectedPath, DiagnosticsPackageBuilder.ReadmeFileName)));
        Assert.True(File.Exists(Path.Combine(expectedPath, DiagnosticsPackageBuilder.SummaryFileName)));
        var copiedLog = await File.ReadAllTextAsync(
            Path.Combine(expectedPath, DiagnosticsPackageBuilder.CopiedLogsFolderName, "gamehub-000001.log"),
            ct);
        Assert.Contains("APP_START", copiedLog, StringComparison.Ordinal);
        Assert.DoesNotContain("DIAG_EXPORT", copiedLog, StringComparison.Ordinal);

        Assert.Empty(Directory.GetFileSystemEntries(_tmpPath));

        await log.FlushAsync();
        var dataLogLines = await SharedLogFileReader.ReadAllLinesAsync(log.ActiveLogPath);
        var diagEntries = dataLogLines
            .Where(line => line.Contains("DIAG_EXPORT", StringComparison.Ordinal))
            .ToArray();
        var entry = Assert.Single(diagEntries);
        Assert.Contains("|INFO|DIAG_EXPORT|", entry, StringComparison.Ordinal);
        Assert.Contains("GAMEHUB-diagnostico-20261229T093000Z", entry, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExportAsync_CancelledMidCopy_LeavesNoFinalOrPartialAndCleansStaging()
    {
        using var cts = new CancellationTokenSource();
        var log = new RecordingAppLog();
        var ops = new CancellingFileOperations(cts);
        var exporter = CreateExporter(log, ops);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => exporter.ExportAsync(_destinationPath, cts.Token));

        Assert.Empty(Directory.GetFileSystemEntries(_destinationPath));
        Assert.Empty(Directory.GetFileSystemEntries(_tmpPath));
        Assert.Empty(log.Entries);
        Assert.True(ops.CopyAttempts >= 2);
    }

    [Fact]
    public async Task ExportAsync_IOExceptionDuringCopy_LeavesNoFinalOrPartialAndCleansStaging()
    {
        var ct = TestContext.Current.CancellationToken;
        var log = new RecordingAppLog();
        var ops = new FailingCopyFileOperations(new IOException("No space left on device (simulado)."));
        var exporter = CreateExporter(log, ops);

        var result = await exporter.ExportAsync(_destinationPath, ct);

        Assert.False(result.Succeeded);
        Assert.Null(result.PackagePath);
        Assert.NotNull(result.FailureReason);
        Assert.Contains(nameof(IOException), result.FailureReason, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFileSystemEntries(_destinationPath));
        Assert.Empty(Directory.GetFileSystemEntries(_tmpPath));
        Assert.Empty(log.Entries);
        Assert.True(ops.CopyAttempts >= 2);
    }

    [Fact]
    public async Task ExportAsync_DestinationEqualToOrInsideDataFolder_IsRejectedWithoutCreatingAnything()
    {
        var ct = TestContext.Current.CancellationToken;
        var subFolder = Path.Combine(_dataFolderPath, "destino-interno");
        Directory.CreateDirectory(subFolder);
        var log = new RecordingAppLog();
        var exporter = CreateExporter(log, new DiagnosticsFileOperations());

        var equalResult = await exporter.ExportAsync(_dataFolderPath, ct);
        var trailingSeparatorResult = await exporter.ExportAsync(_dataFolderPath + Path.DirectorySeparatorChar, ct);
        var insideResult = await exporter.ExportAsync(subFolder, ct);

        foreach (var result in new[] { equalResult, trailingSeparatorResult, insideResult })
        {
            Assert.False(result.Succeeded);
            Assert.Null(result.PackagePath);
            Assert.Equal(DiagnosticsExporter.DestinationInsideDataFolderReason, result.FailureReason);
        }

        Assert.Empty(Directory.GetFileSystemEntries(subFolder));
        Assert.Empty(Directory.GetFileSystemEntries(_tmpPath));
        Assert.DoesNotContain(
            Directory.GetFileSystemEntries(_dataFolderPath),
            entry => Path.GetFileName(entry).StartsWith(DiagnosticsExporter.PackagePrefix, StringComparison.Ordinal));
        Assert.Empty(log.Entries);
    }

    [Fact]
    public async Task ExportAsync_MissingDestination_IsRejected()
    {
        var ct = TestContext.Current.CancellationToken;
        var log = new RecordingAppLog();
        var exporter = CreateExporter(log, new DiagnosticsFileOperations());
        var missingPath = Path.Combine(_testBase, "no-existe");

        var result = await exporter.ExportAsync(missingPath, ct);

        Assert.False(result.Succeeded);
        Assert.Null(result.PackagePath);
        Assert.Equal(DiagnosticsExporter.DestinationMissingReason, result.FailureReason);
        Assert.False(Directory.Exists(missingPath));
        Assert.Empty(Directory.GetFileSystemEntries(_tmpPath));
        Assert.Empty(log.Entries);
    }

    [Fact]
    public async Task ExportAsync_MissingDataFolder_IsRejectedWithoutRecreatingItOrWritingDestination()
    {
        var ct = TestContext.Current.CancellationToken;
        Directory.Delete(_dataFolderPath, recursive: true);
        Assert.False(Directory.Exists(_dataFolderPath));
        var log = new RecordingAppLog();
        var exporter = CreateExporter(log, new DiagnosticsFileOperations());

        var result = await exporter.ExportAsync(_destinationPath, ct);

        Assert.False(result.Succeeded);
        Assert.Null(result.PackagePath);
        Assert.Equal(DiagnosticsExporter.DataFolderMissingReason, result.FailureReason);
        Assert.False(Directory.Exists(_dataFolderPath));
        Assert.Empty(Directory.GetFileSystemEntries(_destinationPath));
        Assert.Empty(log.Entries);
    }

    [Fact]
    public async Task ExportAsync_CorruptConfig_DoesNotModifyConfigFile()
    {
        var ct = TestContext.Current.CancellationToken;
        var configPath = Path.Combine(_dataFolderPath, JsonConfigStore.ConfigFileName);
        const string corrupt = "{ \"schemaVersion\": 1, \"settings\": ";
        var originalBytes = Utf8NoBom.GetBytes(corrupt);
        await File.WriteAllBytesAsync(configPath, originalBytes, ct);
        var log = new RecordingAppLog();
        var exporter = CreateExporter(log, new DiagnosticsFileOperations());

        var result = await exporter.ExportAsync(_destinationPath, ct);

        Assert.True(result.Succeeded);
        Assert.Equal(originalBytes, await File.ReadAllBytesAsync(configPath, ct));
        Assert.Empty(Directory.GetFiles(_dataFolderPath, "*" + JsonConfigStore.BackupSuffix));
        Assert.False(File.Exists(Path.Combine(_dataFolderPath, JsonConfigStore.TempFileName)));
    }

    [Fact]
    public async Task ExportAsync_DestinationWithoutWritePermission_IsRejectedWithoutLeavingStaging()
    {
        var ct = TestContext.Current.CancellationToken;
        var log = new RecordingAppLog();
        var ops = new UnauthorizedCreateDirectoryOperations(_destinationPath);
        var exporter = CreateExporter(log, ops);

        var result = await exporter.ExportAsync(_destinationPath, ct);

        Assert.False(result.Succeeded);
        Assert.Null(result.PackagePath);
        Assert.Equal(DiagnosticsExporter.DestinationNotWritableReason, result.FailureReason);
        Assert.Empty(Directory.GetFileSystemEntries(_destinationPath));
        Assert.Empty(Directory.GetFileSystemEntries(_tmpPath));
        Assert.Empty(log.Entries);
        Assert.False(ops.BuildReached);
    }

    [Fact]
    public async Task ExportAsync_SameTimestampTwice_UsesSuffixWithoutOverwritingFirstPackage()
    {
        var ct = TestContext.Current.CancellationToken;
        var log = new RecordingAppLog();
        var exporter = CreateExporter(log, new DiagnosticsFileOperations());

        var first = await exporter.ExportAsync(_destinationPath, ct);
        var second = await exporter.ExportAsync(_destinationPath, ct);

        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        Assert.Equal(Path.Combine(_destinationPath, "GAMEHUB-diagnostico-20261229T093000Z"), first.PackagePath);
        Assert.Equal(Path.Combine(_destinationPath, "GAMEHUB-diagnostico-20261229T093000Z-1"), second.PackagePath);
        Assert.True(Directory.Exists(first.PackagePath!));
        Assert.True(Directory.Exists(second.PackagePath!));
        Assert.Empty(Directory.GetFileSystemEntries(_tmpPath));
        Assert.Equal(2, log.Entries.Count(entry => entry.Code == AppEventCode.DiagnosticsExport));
    }

    [Fact]
    public async Task ExportAsync_PreCancelledToken_ThrowsWithoutCreatingAnything()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var log = new RecordingAppLog();
        var exporter = CreateExporter(log, new DiagnosticsFileOperations());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => exporter.ExportAsync(_destinationPath, cts.Token));

        Assert.Empty(Directory.GetFileSystemEntries(_destinationPath));
        Assert.Empty(Directory.GetFileSystemEntries(_tmpPath));
        Assert.Empty(log.Entries);
    }

    [Fact]
    public void Constructor_NullDependencies_ThrowArgumentNullException()
    {
        var locator = new DataFolderLocator(_testBase);
        var builder = CreateBuilder();
        var log = new RecordingAppLog();

        Assert.Throws<ArgumentNullException>(() => new DiagnosticsExporter(null!, builder, log));
        Assert.Throws<ArgumentNullException>(() => new DiagnosticsExporter(locator, null!, log));
        Assert.Throws<ArgumentNullException>(() => new DiagnosticsExporter(locator, builder, null!));
        Assert.Throws<ArgumentNullException>(() => new DiagnosticsExporter(locator, builder, log, null!, new DiagnosticsFileOperations()));
        Assert.Throws<ArgumentNullException>(() => new DiagnosticsExporter(locator, builder, log, TimeProvider.System, null!));
    }

    private DiagnosticsPackageBuilder CreateBuilder()
    {
        return new DiagnosticsPackageBuilder(
            new DataFolderLocator(_testBase),
            new DataFolderInitializer(_dataFolderPath),
            new JsonConfigStore(_dataFolderPath),
            new FakeWindowsInfo(),
            new RegexSecretRedactor());
    }

    private DiagnosticsExporter CreateExporter(IAppLog log, IDiagnosticsFileOperations operations)
    {
        return new DiagnosticsExporter(
            new DataFolderLocator(_testBase),
            CreateBuilder(),
            log,
            new FixedTimeProvider(FixedUtcNow),
            operations);
    }

    private sealed class FakeWindowsInfo : IWindowsInfo
    {
        public string DisplayVersion => "25H2";

        public string Build => "26200";
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class RecordingAppLog : IAppLog
    {
        public List<RecordedEntry> Entries { get; } = [];

        public void Write(AppLogLevel level, AppEventCode code, string message, Exception? exception = null)
        {
            Entries.Add(new RecordedEntry(level, code, message));
        }
    }

    private sealed record RecordedEntry(AppLogLevel Level, AppEventCode Code, string Message);

    private sealed class CancellingFileOperations(CancellationTokenSource cts) : IDiagnosticsFileOperations
    {
        private readonly DiagnosticsFileOperations _inner = new();

        public int CopyAttempts { get; private set; }

        public void CreateDirectory(string path) => _inner.CreateDirectory(path);

        public async Task CopyFileAsync(string sourcePath, string destinationPath, CancellationToken ct)
        {
            CopyAttempts++;
            if (CopyAttempts >= 2)
            {
                await cts.CancelAsync();
                ct.ThrowIfCancellationRequested();
            }

            await _inner.CopyFileAsync(sourcePath, destinationPath, ct);
        }

        public void MoveDirectory(string sourcePath, string destinationPath) => _inner.MoveDirectory(sourcePath, destinationPath);

        public void DeleteDirectory(string path) => _inner.DeleteDirectory(path);
    }

    private sealed class FailingCopyFileOperations(IOException failure) : IDiagnosticsFileOperations
    {
        private readonly DiagnosticsFileOperations _inner = new();

        public int CopyAttempts { get; private set; }

        public void CreateDirectory(string path) => _inner.CreateDirectory(path);

        public async Task CopyFileAsync(string sourcePath, string destinationPath, CancellationToken ct)
        {
            CopyAttempts++;
            if (CopyAttempts >= 2)
            {
                throw failure;
            }

            await _inner.CopyFileAsync(sourcePath, destinationPath, ct);
        }

        public void MoveDirectory(string sourcePath, string destinationPath) => _inner.MoveDirectory(sourcePath, destinationPath);

        public void DeleteDirectory(string path) => _inner.DeleteDirectory(path);
    }

    private sealed class UnauthorizedCreateDirectoryOperations(string rejectedDestination) : IDiagnosticsFileOperations
    {
        private readonly DiagnosticsFileOperations _inner = new();

        public bool BuildReached { get; private set; }

        public void CreateDirectory(string path)
        {
            if (path.StartsWith(rejectedDestination, StringComparison.OrdinalIgnoreCase)
                && !path.StartsWith(Path.Combine(rejectedDestination, "tmp"), StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Acceso denegado (simulado).");
            }

            _inner.CreateDirectory(path);
        }

        public Task CopyFileAsync(string sourcePath, string destinationPath, CancellationToken ct)
        {
            BuildReached = true;
            return _inner.CopyFileAsync(sourcePath, destinationPath, ct);
        }

        public void MoveDirectory(string sourcePath, string destinationPath) => _inner.MoveDirectory(sourcePath, destinationPath);

        public void DeleteDirectory(string path) => _inner.DeleteDirectory(path);
    }
}
