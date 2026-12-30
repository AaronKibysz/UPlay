using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Win32;
using UPlay.Application;
using UPlay.Application.Configuracion;
using UPlay.Application.Diagnosticos;
using UPlay.Application.Puertos;
using UPlay.Infrastructure.Configuracion;
using UPlay.Infrastructure.Datos;
using UPlay.Infrastructure.Seguridad;
using UPlay.Infrastructure.Sistema;
using Xunit;

namespace UPlay.Infrastructure.Tests.Diagnosticos;

public sealed class PaqueteDiagnosticosTests : IDisposable
{
    private static readonly string[] FakeSecrets =
    [
        "0123456789ABCDEF0123456789ABCDEF",
        "ficticio-token-123",
        "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJmaWN0aWNpbyJ9.firmaficticia123",
        "ClaveFicticia123",
        "ApiKeyFicticia456",
        "TokenFicticio789",
        "SecretoFicticio000",
        "ClaveSecreta111",
        "ContrasenaFicticia222",
        "valor-cabecera-ficticio-333"
    ];

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string _testBase;
    private readonly string _dataFolderPath;
    private readonly string _logsPath;
    private readonly string _packagePath;

    public PaqueteDiagnosticosTests()
    {
        _testBase = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        _dataFolderPath = Path.Combine(_testBase, DataFolderLocator.FolderName);
        _logsPath = Path.Combine(_dataFolderPath, DataFolderInitializer.LogsFolderName);
        _packagePath = Path.Combine(_testBase, "staging");
        Directory.CreateDirectory(_logsPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testBase))
        {
            Directory.Delete(_testBase, recursive: true);
        }
    }

    [Fact]
    public async Task BuildAsync_Ca06_NoFakeSecretFromConfigLogsOrExceptionAppearsInPackage()
    {
        var ct = TestContext.Current.CancellationToken;
        var config = new AppConfig(
            AppConfig.CurrentSchemaVersion,
            new JsonObject
            {
                ["apiKey"] = FakeSecrets[0],
                ["token"] = $"Bearer {FakeSecrets[1]}",
                ["jwt"] = FakeSecrets[2],
                ["password"] = FakeSecrets[3]
            });
        var configStore = new JsonConfigStore(_dataFolderPath);
        await configStore.SaveAsync(config, ct);
        var configPath = Path.Combine(_dataFolderPath, JsonConfigStore.ConfigFileName);
        var configBefore = await File.ReadAllTextAsync(configPath, ct);
        await File.WriteAllTextAsync(
            Path.Combine(_dataFolderPath, "config.json.corrupt-20261229T093000Z.bak"),
            $$"""{ "schemaVersion": 1, "settings": { "api_key": "{{FakeSecrets[4]}}" } }""",
            Utf8NoBom,
            ct);

        var userName = Environment.UserName;
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var rawLog = string.Join(
            '\n',
            "0000000001|2026-12-29T09:30:00.000Z|INFO|APP_START|GAME HUB 0.1.0 iniciado",
            $"0000000002|2026-12-29T09:30:01.000Z|WARN|CONFIG_CORRUPT|api_key={FakeSecrets[4]}",
            $"0000000003|2026-12-29T09:30:02.000Z|INFO|APP_START|Authorization: Bearer {FakeSecrets[9]}",
            $"0000000004|2026-12-29T09:30:03.000Z|INFO|APP_START|token={FakeSecrets[5]} secret={FakeSecrets[6]} clave={FakeSecrets[7]} contraseña={FakeSecrets[8]}",
            $"0000000005|2026-12-29T09:30:04.000Z|ERROR|UNHANDLED_EXCEPTION|System.InvalidOperationException: fallo con {FakeSecrets[0]} y jwt {FakeSecrets[2]}",
            $"0000000006|2026-12-29T09:30:05.000Z|INFO|APP_START|carpeta={_dataFolderPath} perfil={userProfile} cuenta={userName}");
        await File.WriteAllTextAsync(
            Path.Combine(_logsPath, "gamehub-000001.log"),
            rawLog,
            Utf8NoBom,
            ct);
        await File.WriteAllTextAsync(
            Path.Combine(_logsPath, "notas.txt"),
            $"no debe copiarse: {FakeSecrets[0]}",
            Utf8NoBom,
            ct);

        var builder = new DiagnosticsPackageBuilder(
            new DataFolderLocator(_testBase),
            new DataFolderInitializer(_dataFolderPath),
            configStore,
            new FakeWindowsInfo("25H2", "26200"),
            new RegexSecretRedactor());

        await builder.BuildAsync(_packagePath, ct);

        var files = Directory.GetFiles(_packagePath, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(_packagePath, path).Replace('\\', '/'))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(
            [
                DiagnosticsPackageBuilder.ReadmeFileName,
                "registros/gamehub-000001.log",
                DiagnosticsPackageBuilder.SummaryFileName
            ],
            files);

        foreach (var file in files)
        {
            var text = await File.ReadAllTextAsync(Path.Combine(_packagePath, file), ct);
            foreach (var secret in FakeSecrets)
            {
                Assert.DoesNotContain(secret, text, StringComparison.OrdinalIgnoreCase);
            }

            Assert.DoesNotContain("config.json", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Environment.UserName, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(userProfile, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(_dataFolderPath, text, StringComparison.OrdinalIgnoreCase);
        }

        Assert.False(File.Exists(Path.Combine(_packagePath, "config.json")));
        Assert.DoesNotContain(files, path => path.Contains("config.json", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(files, path => path.Contains(".bak", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(files, path => path.Contains("notas.txt", StringComparison.OrdinalIgnoreCase));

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
        Assert.Contains("Carpeta de datos escribible: Sí", summary, StringComparison.Ordinal);

        var copiedLog = await File.ReadAllTextAsync(
            Path.Combine(_packagePath, DiagnosticsPackageBuilder.CopiedLogsFolderName, "gamehub-000001.log"),
            ct);
        Assert.Contains(DiagnosticsPackageBuilder.DataFolderLocationMarker, copiedLog, StringComparison.Ordinal);
        Assert.Contains(DiagnosticsPackageBuilder.UserProfileMarker, copiedLog, StringComparison.Ordinal);
        Assert.Contains(DiagnosticsPackageBuilder.UserNameMarker, copiedLog, StringComparison.Ordinal);
        Assert.Contains("[REDACTADO]", copiedLog, StringComparison.Ordinal);
        Assert.Equal(configBefore, await File.ReadAllTextAsync(configPath, ct));
        Assert.False(File.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.ProbeFileName)));
    }

    [Fact]
    public async Task BuildAsync_NoLogFiles_CreatesEmptyRegistrosFolderAndReportsStatus()
    {
        var ct = TestContext.Current.CancellationToken;
        var builder = new DiagnosticsPackageBuilder(
            new DataFolderLocator(_testBase),
            new DataFolderInitializer(_dataFolderPath),
            new JsonConfigStore(_dataFolderPath),
            new FakeWindowsInfo("25H2", "26200"),
            new RegexSecretRedactor());

        await builder.BuildAsync(_packagePath, ct);

        var summary = await File.ReadAllTextAsync(
            Path.Combine(_packagePath, DiagnosticsPackageBuilder.SummaryFileName),
            ct);
        Assert.Contains("Carpeta de datos existe: Sí", summary, StringComparison.Ordinal);
        Assert.Contains("Carpeta de datos escribible: Sí", summary, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(Path.Combine(_packagePath, DiagnosticsPackageBuilder.CopiedLogsFolderName)));
    }

    [Fact]
    public async Task BuildAsync_CorruptConfig_LeavesConfigBytesAndBackupsUntouched()
    {
        var ct = TestContext.Current.CancellationToken;
        var configPath = Path.Combine(_dataFolderPath, JsonConfigStore.ConfigFileName);
        const string corrupt = "{ \"schemaVersion\": 1, \"settings\": ";
        var originalBytes = Utf8NoBom.GetBytes(corrupt);
        await File.WriteAllBytesAsync(configPath, originalBytes, ct);
        var builder = new DiagnosticsPackageBuilder(
            new DataFolderLocator(_testBase),
            new DataFolderInitializer(_dataFolderPath),
            new JsonConfigStore(_dataFolderPath),
            new FakeWindowsInfo("25H2", "26200"),
            new RegexSecretRedactor());

        await builder.BuildAsync(_packagePath, ct);

        var summary = await File.ReadAllTextAsync(
            Path.Combine(_packagePath, DiagnosticsPackageBuilder.SummaryFileName),
            ct);
        Assert.Contains(
            $"Versión de esquema de la configuración: {UPlay.Application.Textos.UiText.DiagnosticsPackage.UnknownSchemaVersion}",
            summary,
            StringComparison.Ordinal);
        Assert.Equal(originalBytes, await File.ReadAllBytesAsync(configPath, ct));
        Assert.Empty(Directory.GetFiles(_dataFolderPath, "*" + JsonConfigStore.BackupSuffix));
        Assert.False(File.Exists(Path.Combine(_dataFolderPath, JsonConfigStore.TempFileName)));
    }

    private sealed class FakeWindowsInfo(string displayVersion, string build) : IWindowsInfo
    {
        public string DisplayVersion { get; } = displayVersion;

        public string Build { get; } = build;
    }
}

public sealed class WindowsInfoTests
{
    [Fact]
    public void DefaultSubKeyPath_IsWindowsCurrentVersion()
    {
        Assert.Equal(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", WindowsInfo.DefaultSubKeyPath);
    }

    [Fact]
    public void Constructor_ReadsCurrentBuildAndDisplayVersionWithoutElevation()
    {
        using var key = Registry.LocalMachine.OpenSubKey(WindowsInfo.DefaultSubKeyPath, writable: false);
        var expectedDisplay = Normalize(key?.GetValue("DisplayVersion") as string);
        var expectedBuild = Normalize(key?.GetValue("CurrentBuild") as string);

        var info = new WindowsInfo();

        Assert.Equal(expectedDisplay, info.DisplayVersion);
        Assert.Equal(expectedBuild, info.Build);
        Assert.False(string.IsNullOrWhiteSpace(info.Build));
    }

    [Fact]
    public void Constructor_MissingSubKey_ReturnsUnknownValuesWithoutThrowing()
    {
        var info = new WindowsInfo($@"SOFTWARE\GAME HUB-Tests-{Guid.NewGuid():N}\Ausente");

        Assert.Equal(WindowsInfo.UnknownValue, info.DisplayVersion);
        Assert.Equal(WindowsInfo.UnknownValue, info.Build);
    }

    [Fact]
    public void Constructor_NullOrWhiteSpaceSubKey_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentNullException>(() => new WindowsInfo(null!));
        Assert.Throws<ArgumentException>(() => new WindowsInfo("   "));
    }

    private static string Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? WindowsInfo.UnknownValue : value;
}
