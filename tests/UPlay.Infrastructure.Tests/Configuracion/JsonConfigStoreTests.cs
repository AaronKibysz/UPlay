using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using UPlay.Application.Configuracion;
using UPlay.Infrastructure.Configuracion;
using Xunit;

namespace UPlay.Infrastructure.Tests.Configuracion;

public sealed class JsonConfigStoreTests : IDisposable
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 26, 10, 15, 3, TimeSpan.Zero);

    private readonly string _testRoot;
    private readonly string _dataFolder;
    private readonly string _configPath;

    public JsonConfigStoreTests()
    {
        _testRoot = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        _dataFolder = Path.Combine(_testRoot, "GAME HUB");
        Directory.CreateDirectory(_dataFolder);
        _configPath = Path.Combine(_dataFolder, JsonConfigStore.ConfigFileName);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
        {
            Directory.Delete(_testRoot, recursive: true);
        }
    }

    [Fact]
    public async Task SaveThenReload_RestoresSettingsValues()
    {
        var ct = TestContext.Current.CancellationToken;
        var config = new AppConfig(
            AppConfig.CurrentSchemaVersion,
            new JsonObject
            {
                ["ficticio"] = "valor-de-prueba",
                ["numero"] = 42,
                ["activo"] = true
            });

        await new JsonConfigStore(_dataFolder).SaveAsync(config, ct);

        var result = await new JsonConfigStore(_dataFolder).LoadAsync(ct);

        var loaded = Assert.IsType<ConfigLoaded>(result);
        Assert.Equal(config.SchemaVersion, loaded.Config.SchemaVersion);
        Assert.Equal(config.Settings.ToJsonString(), loaded.Config.Settings.ToJsonString());
        Assert.Empty(Directory.GetFiles(_dataFolder, "*" + JsonConfigStore.BackupSuffix));
        Assert.False(File.Exists(Path.Combine(_dataFolder, JsonConfigStore.TempFileName)));
    }

    [Fact]
    public async Task Save_PreservesUnknownRootPropertiesAndSettings()
    {
        var ct = TestContext.Current.CancellationToken;
        const string initialJson = """
            {
              "schemaVersion": 1,
              "settings": { "ficticio": "valor-de-prueba" },
              "propiedadDesconocida": { "anidada": [1, 2, 3] },
              "otra": "texto",
              "nulo": null
            }
            """;
        File.WriteAllText(_configPath, initialJson, Utf8NoBom);

        var store = new JsonConfigStore(_dataFolder);
        var loaded = Assert.IsType<ConfigLoaded>(await store.LoadAsync(ct));
        loaded.Config.Settings["ficticio"] = JsonValue.Create("actualizado");
        loaded.Config.Settings["nuevaClave"] = JsonValue.Create("valor-nuevo");

        await store.SaveAsync(loaded.Config, ct);

        var saved = Assert.IsType<JsonObject>(JsonNode.Parse(File.ReadAllText(_configPath)));
        Assert.Equal(1, saved["schemaVersion"]!.GetValue<int>());
        var savedSettings = Assert.IsType<JsonObject>(saved["settings"]);
        Assert.Equal("actualizado", savedSettings["ficticio"]!.GetValue<string>());
        Assert.Equal("valor-nuevo", savedSettings["nuevaClave"]!.GetValue<string>());
        Assert.Equal("texto", saved["otra"]!.GetValue<string>());
        Assert.True(saved.ContainsKey("nulo"));
        Assert.Null(saved["nulo"]);
        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse("""{ "anidada": [1, 2, 3] }"""),
            saved["propiedadDesconocida"]));
    }

    [Fact]
    public async Task Load_WhenFileMissing_ReturnsCreatedDefaultWithoutBackup()
    {
        var ct = TestContext.Current.CancellationToken;
        Assert.False(File.Exists(_configPath));

        var result = await new JsonConfigStore(_dataFolder).LoadAsync(ct);

        var created = Assert.IsType<ConfigCreated>(result);
        Assert.Equal(AppConfig.CurrentSchemaVersion, created.Config.SchemaVersion);
        Assert.Empty(created.Config.Settings);
        Assert.Empty(Directory.GetFiles(_dataFolder, "*" + JsonConfigStore.BackupSuffix));
        Assert.False(File.Exists(Path.Combine(_dataFolder, JsonConfigStore.TempFileName)));
        Assert.True(File.Exists(_configPath));

        var reloaded = Assert.IsType<ConfigLoaded>(
            await new JsonConfigStore(_dataFolder).LoadAsync(ct));
        Assert.Equal(AppConfig.CurrentSchemaVersion, reloaded.Config.SchemaVersion);
        Assert.Empty(reloaded.Config.Settings);
    }

    [Fact]
    public async Task Load_WhenFileCorrupt_BacksUpOriginalAndRestoresDefault()
    {
        var ct = TestContext.Current.CancellationToken;
        const string corruptContent = "{ \"schemaVersion\": 1, \"settings\": ";
        File.WriteAllText(_configPath, corruptContent, Utf8NoBom);
        var store = new JsonConfigStore(_dataFolder, new FixedTimeProvider(FixedUtcNow));

        var result = await store.LoadAsync(ct);

        var restored = Assert.IsType<ConfigRestoredDefault>(result);
        Assert.Equal(ConfigProblem.Corrupt, restored.Problem);
        Assert.Equal(AppConfig.CurrentSchemaVersion, restored.Config.SchemaVersion);
        Assert.Empty(restored.Config.Settings);
        var expectedBackupPath = Path.Combine(_dataFolder, "config.json.corrupt-20261226T101503Z.bak");
        Assert.Equal(expectedBackupPath, restored.BackupPath);
        Assert.True(File.Exists(expectedBackupPath));
        Assert.Equal(corruptContent, File.ReadAllText(expectedBackupPath, Utf8NoBom));
        Assert.False(File.Exists(Path.Combine(_dataFolder, JsonConfigStore.TempFileName)));

        var reloaded = Assert.IsType<ConfigLoaded>(
            await new JsonConfigStore(_dataFolder).LoadAsync(ct));
        Assert.Equal(AppConfig.CurrentSchemaVersion, reloaded.Config.SchemaVersion);
        Assert.Empty(reloaded.Config.Settings);
    }

    [Theory]
    [InlineData("{\"schemaVersion\":2,\"settings\":{}}")]
    [InlineData("{\"settings\":{}}")]
    [InlineData("{\"schemaVersion\":\"1\",\"settings\":{}}")]
    [InlineData("{\"schemaVersion\":1.5,\"settings\":{}}")]
    [InlineData("{\"schemaVersion\":true,\"settings\":{}}")]
    [InlineData("{\"schemaVersion\":null,\"settings\":{}}")]
    public async Task Load_WhenSchemaVersionUnknown_BacksUpOriginalAndReportsUnknownSchemaVersion(string content)
    {
        var ct = TestContext.Current.CancellationToken;
        File.WriteAllText(_configPath, content, Utf8NoBom);
        var store = new JsonConfigStore(_dataFolder, new FixedTimeProvider(FixedUtcNow));

        var result = await store.LoadAsync(ct);

        var restored = Assert.IsType<ConfigRestoredDefault>(result);
        Assert.Equal(ConfigProblem.UnknownSchemaVersion, restored.Problem);
        Assert.Equal(AppConfig.CurrentSchemaVersion, restored.Config.SchemaVersion);
        Assert.Empty(restored.Config.Settings);
        Assert.True(File.Exists(restored.BackupPath));
        Assert.Equal(content, File.ReadAllText(restored.BackupPath, Utf8NoBom));
        Assert.False(File.Exists(Path.Combine(_dataFolder, JsonConfigStore.TempFileName)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("\"texto\"")]
    [InlineData("null")]
    [InlineData("{ no es json")]
    [InlineData("{\"schemaVersion\":1,\"settings\":[]}")]
    public async Task Load_WhenContentIsCorrupt_BacksUpOriginalAndReportsCorrupt(string content)
    {
        var ct = TestContext.Current.CancellationToken;
        File.WriteAllText(_configPath, content, Utf8NoBom);
        var store = new JsonConfigStore(_dataFolder, new FixedTimeProvider(FixedUtcNow));

        var result = await store.LoadAsync(ct);

        var restored = Assert.IsType<ConfigRestoredDefault>(result);
        Assert.Equal(ConfigProblem.Corrupt, restored.Problem);
        Assert.Equal(AppConfig.CurrentSchemaVersion, restored.Config.SchemaVersion);
        Assert.Empty(restored.Config.Settings);
        Assert.True(File.Exists(restored.BackupPath));
        Assert.Equal(content, File.ReadAllText(restored.BackupPath, Utf8NoBom));
    }

    [Fact]
    public async Task Load_WhenFileExceedsOneMegabyte_ReportsTooLargeAndBacksUpOriginal()
    {
        var ct = TestContext.Current.CancellationToken;
        var content = new byte[JsonConfigStore.MaxFileSizeBytes + 1];
        Array.Fill(content, (byte)' ');
        File.WriteAllBytes(_configPath, content);
        var store = new JsonConfigStore(_dataFolder, new FixedTimeProvider(FixedUtcNow));

        var result = await store.LoadAsync(ct);

        var restored = Assert.IsType<ConfigRestoredDefault>(result);
        Assert.Equal(ConfigProblem.TooLarge, restored.Problem);
        Assert.Equal(AppConfig.CurrentSchemaVersion, restored.Config.SchemaVersion);
        Assert.Empty(restored.Config.Settings);
        Assert.True(File.Exists(restored.BackupPath));
        Assert.Equal(content, File.ReadAllBytes(restored.BackupPath));
        Assert.False(File.Exists(Path.Combine(_dataFolder, JsonConfigStore.TempFileName)));

        var reloaded = Assert.IsType<ConfigLoaded>(
            await new JsonConfigStore(_dataFolder).LoadAsync(ct));
        Assert.Equal(AppConfig.CurrentSchemaVersion, reloaded.Config.SchemaVersion);
    }

    [Fact]
    public async Task Load_WhenFileIsExactlyOneMegabyte_LoadsConfiguration()
    {
        var ct = TestContext.Current.CancellationToken;
        const string json = "{\"schemaVersion\":1,\"settings\":{\"ficticio\":\"valor-de-prueba\"}}";
        var padded = json + new string(' ', checked((int)JsonConfigStore.MaxFileSizeBytes) - json.Length);
        var bytes = Utf8NoBom.GetBytes(padded);
        Assert.Equal(JsonConfigStore.MaxFileSizeBytes, bytes.Length);
        File.WriteAllBytes(_configPath, bytes);

        var result = await new JsonConfigStore(_dataFolder).LoadAsync(ct);

        var loaded = Assert.IsType<ConfigLoaded>(result);
        Assert.Equal("valor-de-prueba", loaded.Config.Settings["ficticio"]!.GetValue<string>());
    }

    [Fact]
    public async Task Load_WhenBackupNameCollides_KeepsBothBackupsWithSuffix()
    {
        var ct = TestContext.Current.CancellationToken;
        var fixedTime = new FixedTimeProvider(FixedUtcNow);
        const string firstCorrupt = "{ primero";
        const string secondCorrupt = "{ segundo";
        File.WriteAllText(_configPath, firstCorrupt, Utf8NoBom);

        var first = Assert.IsType<ConfigRestoredDefault>(
            await new JsonConfigStore(_dataFolder, fixedTime).LoadAsync(ct));
        File.WriteAllText(_configPath, secondCorrupt, Utf8NoBom);
        var second = Assert.IsType<ConfigRestoredDefault>(
            await new JsonConfigStore(_dataFolder, fixedTime).LoadAsync(ct));

        var firstExpected = Path.Combine(_dataFolder, "config.json.corrupt-20261226T101503Z.bak");
        var secondExpected = Path.Combine(_dataFolder, "config.json.corrupt-20261226T101503Z-1.bak");
        Assert.Equal(firstExpected, first.BackupPath);
        Assert.Equal(secondExpected, second.BackupPath);
        Assert.True(File.Exists(firstExpected));
        Assert.True(File.Exists(secondExpected));
        Assert.Equal(firstCorrupt, File.ReadAllText(firstExpected, Utf8NoBom));
        Assert.Equal(secondCorrupt, File.ReadAllText(secondExpected, Utf8NoBom));
    }

    [Fact]
    public async Task SaveAfterRestore_DoesNotDeletePreviousBackup()
    {
        var ct = TestContext.Current.CancellationToken;
        const string corruptContent = "{ dañado";
        File.WriteAllText(_configPath, corruptContent, Utf8NoBom);
        var store = new JsonConfigStore(_dataFolder, new FixedTimeProvider(FixedUtcNow));
        var restored = Assert.IsType<ConfigRestoredDefault>(await store.LoadAsync(ct));

        await store.SaveAsync(new AppConfig(), ct);
        await store.SaveAsync(new AppConfig(), ct);

        Assert.True(File.Exists(restored.BackupPath));
        Assert.Equal(corruptContent, File.ReadAllText(restored.BackupPath, Utf8NoBom));
        Assert.Single(Directory.GetFiles(_dataFolder, "*" + JsonConfigStore.BackupSuffix));
    }

    [Fact]
    public async Task Load_WithUtf8Bom_LoadsConfiguration()
    {
        var ct = TestContext.Current.CancellationToken;
        const string json = "{\"schemaVersion\":1,\"settings\":{\"ficticio\":\"valor-de-prueba\"}}";
        var body = Utf8NoBom.GetBytes(json);
        var preamble = Encoding.UTF8.GetPreamble();
        var bytes = new byte[preamble.Length + body.Length];
        preamble.CopyTo(bytes, 0);
        body.CopyTo(bytes, preamble.Length);
        File.WriteAllBytes(_configPath, bytes);

        var result = await new JsonConfigStore(_dataFolder).LoadAsync(ct);

        var loaded = Assert.IsType<ConfigLoaded>(result);
        Assert.Equal("valor-de-prueba", loaded.Config.Settings["ficticio"]!.GetValue<string>());
    }

    [Fact]
    public async Task Save_WritesIndentedUtf8WithoutBom()
    {
        var ct = TestContext.Current.CancellationToken;
        var config = new AppConfig(
            AppConfig.CurrentSchemaVersion,
            new JsonObject { ["ficticio"] = "valor-de-prueba" });
        var store = new JsonConfigStore(_dataFolder);

        await store.SaveAsync(config, ct);

        var bytes = File.ReadAllBytes(_configPath);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
        var text = Utf8NoBom.GetString(bytes);
        Assert.Contains("\n", text, StringComparison.Ordinal);
        Assert.Contains("\"schemaVersion\": 1", text, StringComparison.Ordinal);
        Assert.Contains("\"settings\": {", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadSchemaVersion_MissingFile_ReturnsNullWithoutCreatingAnything()
    {
        var ct = TestContext.Current.CancellationToken;
        var store = new JsonConfigStore(_dataFolder, new FixedTimeProvider(FixedUtcNow));

        var version = await store.ReadSchemaVersionAsync(ct);

        Assert.Null(version);
        Assert.False(File.Exists(_configPath));
        Assert.Empty(Directory.GetFileSystemEntries(_dataFolder));
    }

    [Theory]
    [InlineData("{ \"schemaVersion\": 1, \"settings\": ")]
    [InlineData("{\"schemaVersion\":2,\"settings\":{}}")]
    [InlineData("{\"schemaVersion\":\"1\",\"settings\":{}}")]
    [InlineData("")]
    public async Task ReadSchemaVersion_DamagedOrUnknown_ReturnsNullWithoutModifyingConfig(string content)
    {
        var ct = TestContext.Current.CancellationToken;
        var originalBytes = Utf8NoBom.GetBytes(content);
        File.WriteAllBytes(_configPath, originalBytes);
        var store = new JsonConfigStore(_dataFolder, new FixedTimeProvider(FixedUtcNow));

        var version = await store.ReadSchemaVersionAsync(ct);

        Assert.Null(version);
        Assert.Equal(originalBytes, File.ReadAllBytes(_configPath));
        Assert.Empty(Directory.GetFiles(_dataFolder, "*" + JsonConfigStore.BackupSuffix));
        Assert.False(File.Exists(Path.Combine(_dataFolder, JsonConfigStore.TempFileName)));
    }

    [Fact]
    public async Task ReadSchemaVersion_ValidFile_ReturnsCurrentSchemaVersion()
    {
        var ct = TestContext.Current.CancellationToken;
        File.WriteAllText(_configPath, "{\"schemaVersion\":1,\"settings\":{}}", Utf8NoBom);

        var version = await new JsonConfigStore(_dataFolder).ReadSchemaVersionAsync(ct);

        Assert.Equal(AppConfig.CurrentSchemaVersion, version);
    }

    [Fact]
    public async Task Operations_WhenDataFolderMissing_DoNotRecreateIt()
    {
        var ct = TestContext.Current.CancellationToken;
        var missingFolder = Path.Combine(_testRoot, "GAME HUB ausente");
        Assert.False(Directory.Exists(missingFolder));
        var store = new JsonConfigStore(missingFolder);

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => store.LoadAsync(ct));
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => store.SaveAsync(new AppConfig(), ct));
        Assert.Null(await store.ReadSchemaVersionAsync(ct));
        Assert.False(Directory.Exists(missingFolder));
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
