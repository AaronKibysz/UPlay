using System.Text;
using System.Text.Json.Nodes;
using UPlay.Application;
using UPlay.Application.Configuracion;
using UPlay.Application.Diagnosticos;
using UPlay.Application.Puertos;
using Xunit;

namespace UPlay.Application.Tests.Diagnosticos;

public sealed class DiagnosticsPackageBuilderTests : IDisposable
{
    private const string FakeSecret = "secreto-de-prueba";
    private const string Redacted = "[REDACTADO]";

    private readonly string _testBase;
    private readonly string _dataFolderPath;
    private readonly string _packagePath;

    public DiagnosticsPackageBuilderTests()
    {
        _testBase = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        _dataFolderPath = Path.Combine(_testBase, "GAME HUB");
        _packagePath = Path.Combine(_testBase, "paquete");
        Directory.CreateDirectory(Path.Combine(_dataFolderPath, "logs"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_testBase))
        {
            Directory.Delete(_testBase, recursive: true);
        }
    }

    [Fact]
    public async Task BuildAsync_CreatesExpectedStructureAndCopiesOnlyLogFiles()
    {
        var ct = TestContext.Current.CancellationToken;
        await File.WriteAllTextAsync(
            Path.Combine(_dataFolderPath, "logs", "gamehub-000001.log"),
            "0000000001|2026-12-29T09:30:00.000Z|INFO|APP_START|inicio con " + FakeSecret,
            Encoding.UTF8,
            ct);
        await File.WriteAllTextAsync(
            Path.Combine(_dataFolderPath, "logs", "gamehub-000002.log"),
            "0000000002|2026-12-29T09:31:00.000Z|INFO|APP_STOP|fin",
            Encoding.UTF8,
            ct);
        await File.WriteAllTextAsync(
            Path.Combine(_dataFolderPath, "logs", "notas.txt"),
            "archivo ajeno",
            Encoding.UTF8,
            ct);
        await File.WriteAllTextAsync(
            Path.Combine(_dataFolderPath, "logs", "gamehub-000003.txt"),
            "extension distinta",
            Encoding.UTF8,
            ct);
        await File.WriteAllTextAsync(
            Path.Combine(_dataFolderPath, "config.json"),
            "{\"schemaVersion\":1,\"settings\":{}}",
            Encoding.UTF8,
            ct);
        var initializer = new FakeDataFolderInitializer(
            new DataFolderStatus(Exists: true, IsReadable: true, IsWritable: false, FailureReason: null));
        var configStore = new FakeConfigStore(new ConfigLoaded(new AppConfig(1, new JsonObject())));
        var builder = CreateBuilder(initializer, configStore, new FakeWindowsInfo("25H2", "26200"));

        await builder.BuildAsync(_packagePath, ct);

        Assert.True(File.Exists(Path.Combine(_packagePath, DiagnosticsPackageBuilder.ReadmeFileName)));
        Assert.True(File.Exists(Path.Combine(_packagePath, DiagnosticsPackageBuilder.SummaryFileName)));
        var registros = Path.Combine(_packagePath, DiagnosticsPackageBuilder.CopiedLogsFolderName);
        Assert.True(Directory.Exists(registros));
        Assert.Equal(
            ["gamehub-000001.log", "gamehub-000002.log"],
            Directory.GetFiles(registros).Select(Path.GetFileName).OrderBy(name => name, StringComparer.Ordinal));
        Assert.False(File.Exists(Path.Combine(registros, "notas.txt")));
        Assert.False(File.Exists(Path.Combine(registros, "gamehub-000003.txt")));
        Assert.False(File.Exists(Path.Combine(_packagePath, "config.json")));

        var copiedLog = await File.ReadAllTextAsync(Path.Combine(registros, "gamehub-000001.log"), ct);
        Assert.DoesNotContain(FakeSecret, copiedLog, StringComparison.Ordinal);
        Assert.Contains(Redacted, copiedLog, StringComparison.Ordinal);

        var summary = await File.ReadAllTextAsync(
            Path.Combine(_packagePath, DiagnosticsPackageBuilder.SummaryFileName),
            ct);
        Assert.Contains(AppInfo.Name, summary, StringComparison.Ordinal);
        Assert.Contains(AppInfo.Version, summary, StringComparison.Ordinal);
        Assert.Contains("25H2", summary, StringComparison.Ordinal);
        Assert.Contains("26200", summary, StringComparison.Ordinal);
        Assert.Contains("Versión de esquema de la configuración: 1", summary, StringComparison.Ordinal);
        Assert.Contains(DiagnosticsPackageBuilder.DataFolderLocationMarker, summary, StringComparison.Ordinal);
        Assert.Contains("Carpeta de datos existe: Sí", summary, StringComparison.Ordinal);
        Assert.Contains("Carpeta de datos legible: Sí", summary, StringComparison.Ordinal);
        Assert.Contains("Carpeta de datos escribible: No", summary, StringComparison.Ordinal);

        var readme = await File.ReadAllTextAsync(
            Path.Combine(_packagePath, DiagnosticsPackageBuilder.ReadmeFileName),
            ct);
        Assert.Contains(DiagnosticsPackageBuilder.SummaryFileName, readme, StringComparison.Ordinal);
        Assert.Contains("compartirlo", readme, StringComparison.Ordinal);

        Assert.Equal(1, initializer.InspectCalls);
        Assert.Equal(0, initializer.InitializeCalls);
        Assert.Equal(0, configStore.LoadCalls);
        Assert.Equal(1, configStore.SchemaVersionCalls);
    }

    [Fact]
    public async Task BuildAsync_ReplacesDataFolderUserProfileAndUserNameWithMarkers()
    {
        var ct = TestContext.Current.CancellationToken;
        var userName = Environment.UserName;
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var logContent = string.Join(
            '\n',
            $@"Carpeta: {_dataFolderPath}\logs\gamehub-000001.log",
            $@"Perfil: {userProfile}\Documentos\archivo.txt",
            $"Cuenta: {userName}",
            $"Secreto: {FakeSecret}");
        await File.WriteAllTextAsync(
            Path.Combine(_dataFolderPath, "logs", "gamehub-000001.log"),
            logContent,
            Encoding.UTF8,
            ct);
        var builder = CreateBuilder(
            new FakeDataFolderInitializer(DataFolderStatusForSummary()),
            new FakeConfigStore(new ConfigLoaded(new AppConfig())),
            new FakeWindowsInfo("25H2", "26200"));

        await builder.BuildAsync(_packagePath, ct);

        var copiedLog = await File.ReadAllTextAsync(
            Path.Combine(_packagePath, DiagnosticsPackageBuilder.CopiedLogsFolderName, "gamehub-000001.log"),
            ct);
        Assert.DoesNotContain(_dataFolderPath, copiedLog, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(userProfile, copiedLog, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(userName, copiedLog, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(FakeSecret, copiedLog, StringComparison.Ordinal);
        Assert.Contains(DiagnosticsPackageBuilder.DataFolderLocationMarker, copiedLog, StringComparison.Ordinal);
        Assert.Contains(DiagnosticsPackageBuilder.UserProfileMarker, copiedLog, StringComparison.Ordinal);
        Assert.Contains(DiagnosticsPackageBuilder.UserNameMarker, copiedLog, StringComparison.Ordinal);
        Assert.Contains(Redacted, copiedLog, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BuildAsync_WhenRedactorThrows_NeverWritesOriginalText()
    {
        var ct = TestContext.Current.CancellationToken;
        await File.WriteAllTextAsync(
            Path.Combine(_dataFolderPath, "logs", "gamehub-000001.log"),
            "contenido con " + FakeSecret,
            Encoding.UTF8,
            ct);
        var builder = CreateBuilder(
            new FakeDataFolderInitializer(DataFolderStatusForSummary()),
            new FakeConfigStore(new ConfigLoaded(new AppConfig())),
            new FakeWindowsInfo("25H2", "26200"),
            new ThrowingSecretRedactor());

        await builder.BuildAsync(_packagePath, ct);

        var copiedLog = await File.ReadAllTextAsync(
            Path.Combine(_packagePath, DiagnosticsPackageBuilder.CopiedLogsFolderName, "gamehub-000001.log"),
            ct);
        Assert.Equal(Redacted, copiedLog);
        var summary = await File.ReadAllTextAsync(
            Path.Combine(_packagePath, DiagnosticsPackageBuilder.SummaryFileName),
            ct);
        Assert.Equal(Redacted, summary);
    }

    [Fact]
    public async Task BuildAsync_NoLogsFolder_StillCreatesEmptyRegistrosFolder()
    {
        var ct = TestContext.Current.CancellationToken;
        Directory.Delete(Path.Combine(_dataFolderPath, "logs"), recursive: true);
        var builder = CreateBuilder(
            new FakeDataFolderInitializer(DataFolderStatusForSummary()),
            new FakeConfigStore(new ConfigCreated(new AppConfig())),
            new FakeWindowsInfo("25H2", "26200"));

        await builder.BuildAsync(_packagePath, ct);

        var registros = Path.Combine(_packagePath, DiagnosticsPackageBuilder.CopiedLogsFolderName);
        Assert.True(Directory.Exists(registros));
        Assert.Empty(Directory.GetFileSystemEntries(registros));
        Assert.True(File.Exists(Path.Combine(_packagePath, DiagnosticsPackageBuilder.ReadmeFileName)));
        Assert.True(File.Exists(Path.Combine(_packagePath, DiagnosticsPackageBuilder.SummaryFileName)));
    }

    [Fact]
    public async Task BuildAsync_UsesReadOnlySchemaVersionWithoutLoadingConfig()
    {
        var ct = TestContext.Current.CancellationToken;
        var configStore = new FakeConfigStore(new ConfigLoaded(new AppConfig()), schemaVersion: 1);
        var builder = CreateBuilder(
            new FakeDataFolderInitializer(DataFolderStatusForSummary()),
            configStore,
            new FakeWindowsInfo("25H2", "26200"));

        await builder.BuildAsync(_packagePath, ct);

        var summary = await File.ReadAllTextAsync(
            Path.Combine(_packagePath, DiagnosticsPackageBuilder.SummaryFileName),
            ct);
        Assert.Contains("Versión de esquema de la configuración: 1", summary, StringComparison.Ordinal);
        Assert.Equal(0, configStore.LoadCalls);
        Assert.Equal(1, configStore.SchemaVersionCalls);
    }

    [Fact]
    public async Task BuildAsync_UnknownSchemaVersion_SummaryShowsUnknownText()
    {
        var ct = TestContext.Current.CancellationToken;
        var configStore = new FakeConfigStore(new ConfigLoaded(new AppConfig()), schemaVersion: null);
        var builder = CreateBuilder(
            new FakeDataFolderInitializer(DataFolderStatusForSummary()),
            configStore,
            new FakeWindowsInfo("25H2", "26200"));

        await builder.BuildAsync(_packagePath, ct);

        var summary = await File.ReadAllTextAsync(
            Path.Combine(_packagePath, DiagnosticsPackageBuilder.SummaryFileName),
            ct);
        Assert.Contains(
            $"Versión de esquema de la configuración: {UPlay.Application.Textos.UiText.DiagnosticsPackage.UnknownSchemaVersion}",
            summary,
            StringComparison.Ordinal);
        Assert.Equal(0, configStore.LoadCalls);
        Assert.Equal(1, configStore.SchemaVersionCalls);
    }

    [Fact]
    public async Task BuildAsync_DataFolderMissing_ThrowsAndDoesNotRecreateFolder()
    {
        var ct = TestContext.Current.CancellationToken;
        Directory.Delete(_dataFolderPath, recursive: true);
        var builder = CreateBuilder(
            new FakeDataFolderInitializer(new DataFolderStatus(false, false, false, null)),
            new FakeConfigStore(new ConfigLoaded(new AppConfig())),
            new FakeWindowsInfo("25H2", "26200"));

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => builder.BuildAsync(_packagePath, ct));

        Assert.False(Directory.Exists(_dataFolderPath));
        Assert.False(Directory.Exists(_packagePath));
    }

    [Fact]
    public async Task BuildAsync_CancelledBeforeStart_ThrowsAndDoesNotCreatePackageFolder()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var builder = CreateBuilder(
            new FakeDataFolderInitializer(DataFolderStatusForSummary()),
            new FakeConfigStore(new ConfigLoaded(new AppConfig())),
            new FakeWindowsInfo("25H2", "26200"));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => builder.BuildAsync(_packagePath, cts.Token));

        Assert.False(Directory.Exists(_packagePath));
    }

    [Fact]
    public void Constructor_NullDependencies_ThrowArgumentNullException()
    {
        var locator = new FakeDataFolderLocator(_dataFolderPath);
        var initializer = new FakeDataFolderInitializer(DataFolderStatusForSummary());
        var configStore = new FakeConfigStore(new ConfigLoaded(new AppConfig()));
        var windowsInfo = new FakeWindowsInfo("25H2", "26200");
        var redactor = new FakeSecretRedactor();

        Assert.Throws<ArgumentNullException>(() => new DiagnosticsPackageBuilder(null!, initializer, configStore, windowsInfo, redactor));
        Assert.Throws<ArgumentNullException>(() => new DiagnosticsPackageBuilder(locator, null!, configStore, windowsInfo, redactor));
        Assert.Throws<ArgumentNullException>(() => new DiagnosticsPackageBuilder(locator, initializer, null!, windowsInfo, redactor));
        Assert.Throws<ArgumentNullException>(() => new DiagnosticsPackageBuilder(locator, initializer, configStore, null!, redactor));
        Assert.Throws<ArgumentNullException>(() => new DiagnosticsPackageBuilder(locator, initializer, configStore, windowsInfo, null!));
    }

    [Fact]
    public async Task BuildAsync_BlankPackageDirectory_ThrowsArgumentException()
    {
        var builder = CreateBuilder(
            new FakeDataFolderInitializer(DataFolderStatusForSummary()),
            new FakeConfigStore(new ConfigLoaded(new AppConfig())),
            new FakeWindowsInfo("25H2", "26200"));

        await Assert.ThrowsAnyAsync<ArgumentException>(() => builder.BuildAsync("   ", TestContext.Current.CancellationToken));
    }

    private static DataFolderStatus DataFolderStatusForSummary() =>
        new(Exists: true, IsReadable: true, IsWritable: true, FailureReason: null);

    private DiagnosticsPackageBuilder CreateBuilder(
        IDataFolderInitializer initializer,
        IConfigStore configStore,
        IWindowsInfo windowsInfo,
        ISecretRedactor? redactor = null)
    {
        return new DiagnosticsPackageBuilder(
            new FakeDataFolderLocator(_dataFolderPath),
            initializer,
            configStore,
            windowsInfo,
            redactor ?? new FakeSecretRedactor());
    }

    private sealed class FakeDataFolderLocator(string path) : IDataFolderLocator
    {
        public string Path { get; } = path;
    }

    private sealed class FakeDataFolderInitializer(DataFolderStatus status) : IDataFolderInitializer
    {
        public int InitializeCalls { get; private set; }

        public int InspectCalls { get; private set; }

        public DataFolderStatus Initialize()
        {
            InitializeCalls++;
            return status;
        }

        public DataFolderStatus Inspect()
        {
            InspectCalls++;
            return status;
        }
    }

    private sealed class FakeConfigStore(
        ConfigLoadResult result,
        int? schemaVersion = AppConfig.CurrentSchemaVersion) : IConfigStore
    {
        public int LoadCalls { get; private set; }

        public int SchemaVersionCalls { get; private set; }

        public Task<ConfigLoadResult> LoadAsync(CancellationToken ct)
        {
            LoadCalls++;
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(result);
        }

        public Task SaveAsync(AppConfig config, CancellationToken ct) => Task.CompletedTask;

        public Task<int?> ReadSchemaVersionAsync(CancellationToken ct)
        {
            SchemaVersionCalls++;
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(schemaVersion);
        }
    }

    private sealed class FakeWindowsInfo(string displayVersion, string build) : IWindowsInfo
    {
        public string DisplayVersion { get; } = displayVersion;

        public string Build { get; } = build;
    }

    private sealed class FakeSecretRedactor : ISecretRedactor
    {
        public string Redact(string text) => text.Replace(FakeSecret, Redacted, StringComparison.Ordinal);
    }

    private sealed class ThrowingSecretRedactor : ISecretRedactor
    {
        public string Redact(string text) => throw new InvalidOperationException("fallo de redacción de prueba");
    }
}
