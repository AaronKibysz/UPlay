using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using UPlay.Application.Configuracion;
using UPlay.Infrastructure.Configuracion;
using Xunit;

namespace UPlay.Infrastructure.Tests.Configuracion;

public sealed class EscrituraAtomicaTests : IDisposable
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string _testRoot;
    private readonly string _dataFolder;
    private readonly string _configPath;
    private readonly string _tempPath;

    public EscrituraAtomicaTests()
    {
        _testRoot = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        _dataFolder = Path.Combine(_testRoot, "GAME HUB");
        Directory.CreateDirectory(_dataFolder);
        _configPath = Path.Combine(_dataFolder, JsonConfigStore.ConfigFileName);
        _tempPath = Path.Combine(_dataFolder, JsonConfigStore.TempFileName);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
        {
            Directory.Delete(_testRoot, recursive: true);
        }
    }

    [Fact]
    public async Task Load_WithOrphanTempAfterPartialWrite_RemovesTempAndKeepsOriginalIntact()
    {
        var ct = TestContext.Current.CancellationToken;
        const string originalJson = "{\"schemaVersion\":1,\"settings\":{\"ficticio\":\"original\"}}";
        const string partialTemp = "{ \"schemaVersion\": 1, \"settings\": { \"ficticio\": \"nueva";
        File.WriteAllText(_configPath, originalJson, Utf8NoBom);
        File.WriteAllText(_tempPath, partialTemp, Utf8NoBom);
        var originalBytes = File.ReadAllBytes(_configPath);

        var result = await new JsonConfigStore(_dataFolder).LoadAsync(ct);

        var loaded = Assert.IsType<ConfigLoaded>(result);
        Assert.Equal("original", loaded.Config.Settings["ficticio"]!.GetValue<string>());
        Assert.False(File.Exists(_tempPath));
        Assert.Equal(originalBytes, File.ReadAllBytes(_configPath));
        Assert.Empty(Directory.GetFiles(_dataFolder, "*" + JsonConfigStore.BackupSuffix));
    }

    [Fact]
    public async Task Load_WhenOrphanTempExistsAndConfigIsMissing_RemovesTempAndCreatesDefault()
    {
        var ct = TestContext.Current.CancellationToken;
        File.WriteAllText(_tempPath, "{ parcial", Utf8NoBom);

        var result = await new JsonConfigStore(_dataFolder).LoadAsync(ct);

        var created = Assert.IsType<ConfigCreated>(result);
        Assert.Equal(AppConfig.CurrentSchemaVersion, created.Config.SchemaVersion);
        Assert.False(File.Exists(_tempPath));
        Assert.True(File.Exists(_configPath));
    }

    [Fact]
    public async Task Save_ReplacesDestinationAndLeavesNoTemp()
    {
        var ct = TestContext.Current.CancellationToken;
        File.WriteAllText(
            _configPath,
            "{\"schemaVersion\":1,\"settings\":{\"ficticio\":\"anterior\"}}",
            Utf8NoBom);
        var store = new JsonConfigStore(_dataFolder);
        var updated = new AppConfig(
            AppConfig.CurrentSchemaVersion,
            new JsonObject { ["ficticio"] = "actualizado" });

        await store.SaveAsync(updated, ct);

        Assert.False(File.Exists(_tempPath));
        Assert.Empty(Directory.GetFiles(_dataFolder, "*" + JsonConfigStore.BackupSuffix));
        var saved = Assert.IsType<JsonObject>(JsonNode.Parse(File.ReadAllText(_configPath)));
        var settings = Assert.IsType<JsonObject>(saved["settings"]);
        Assert.Equal("actualizado", settings["ficticio"]!.GetValue<string>());

        var reloaded = Assert.IsType<ConfigLoaded>(
            await new JsonConfigStore(_dataFolder).LoadAsync(ct));
        Assert.Equal("actualizado", reloaded.Config.Settings["ficticio"]!.GetValue<string>());
    }

    [Fact]
    public async Task Save_WhenUpdatingTwice_ReplacesDestinationEachTimeWithoutTemp()
    {
        var ct = TestContext.Current.CancellationToken;
        var store = new JsonConfigStore(_dataFolder);
        var first = new AppConfig(
            AppConfig.CurrentSchemaVersion,
            new JsonObject { ["ficticio"] = "primera" });
        var second = new AppConfig(
            AppConfig.CurrentSchemaVersion,
            new JsonObject { ["ficticio"] = "segunda" });

        await store.SaveAsync(first, ct);
        await store.SaveAsync(second, ct);

        Assert.False(File.Exists(_tempPath));
        Assert.Single(Directory.GetFiles(_dataFolder, JsonConfigStore.ConfigFileName));
        var reloaded = Assert.IsType<ConfigLoaded>(
            await new JsonConfigStore(_dataFolder).LoadAsync(ct));
        Assert.Equal("segunda", reloaded.Config.Settings["ficticio"]!.GetValue<string>());
    }
}
