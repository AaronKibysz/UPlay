using System.IO;
using System.Text;
using UPlay.Infrastructure.Datos;
using Xunit;

namespace UPlay.Infrastructure.Tests.Datos;

public sealed class RutaNoAsciiTests : IDisposable
{
    private const string NonAsciiBaseFolderName = "Usuário-Ñandú";
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string _testRoot;
    private readonly string _nonAsciiBase;
    private readonly string _dataFolderPath;

    public RutaNoAsciiTests()
    {
        _testRoot = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        _nonAsciiBase = Path.Combine(_testRoot, NonAsciiBaseFolderName);
        Directory.CreateDirectory(_nonAsciiBase);
        _dataFolderPath = new DataFolderLocator(_nonAsciiBase).Path;
    }

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
        {
            Directory.Delete(_testRoot, recursive: true);
        }
    }

    [Fact]
    public void Initialize_WithNonAsciiBaseCreatesStructureAndAllowsWriteAndRead()
    {
        var locator = new DataFolderLocator(_nonAsciiBase);
        var initializer = new DataFolderInitializer(locator);

        var status = initializer.Initialize();

        Assert.True(status.Exists);
        Assert.True(status.IsReadable);
        Assert.True(status.IsWritable);
        Assert.Null(status.FailureReason);
        Assert.Contains(NonAsciiBaseFolderName, locator.Path);
        Assert.Equal(_dataFolderPath, locator.Path);
        Assert.True(Directory.Exists(locator.Path));
        Assert.True(Directory.Exists(Path.Combine(locator.Path, DataFolderInitializer.LogsFolderName)));
        Assert.True(Directory.Exists(Path.Combine(locator.Path, DataFolderInitializer.TmpFolderName)));

        const string configContent = "{\"schemaVersion\":1,\"settings\":{}}";
        const string logContent = "0000000001|2026-12-26T10:15:03.120Z|INFO|APP_START|GAME HUB 0.1.0 iniciado";
        var configPath = Path.Combine(locator.Path, "config.json");
        var logPath = Path.Combine(
            locator.Path,
            DataFolderInitializer.LogsFolderName,
            "gamehub-000001.log");

        File.WriteAllText(configPath, configContent, Utf8NoBom);
        File.WriteAllText(logPath, logContent, Utf8NoBom);

        Assert.Equal(configContent, File.ReadAllText(configPath, Utf8NoBom));
        Assert.Equal(logContent, File.ReadAllText(logPath, Utf8NoBom));
        Assert.False(File.Exists(Path.Combine(locator.Path, DataFolderInitializer.ProbeFileName)));
    }
}
