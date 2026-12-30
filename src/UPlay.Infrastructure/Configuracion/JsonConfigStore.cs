using System.Globalization;
using System.IO;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using UPlay.Application.Configuracion;
using UPlay.Application.Puertos;

namespace UPlay.Infrastructure.Configuracion;

/// <summary>
/// JSON configuration store for <c>config.json</c> (RF-04, RF-05, plan.md §5.2).
/// Writes atomically through <c>config.json.tmp</c> and backs up damaged files to
/// <c>config.json.corrupt-&lt;yyyyMMddTHHmmssZ&gt;.bak</c> (UTC) without ever deleting previous backups.
/// Operations on the same instance are serialized with an internal <see cref="SemaphoreSlim"/>.
/// Unknown root-level properties are kept in memory after a load and re-emitted on save.
/// </summary>
public sealed class JsonConfigStore : IConfigStore
{
    public const string ConfigFileName = "config.json";
    public const string TempFileName = "config.json.tmp";
    public const string BackupPrefix = "config.json.corrupt-";
    public const string BackupSuffix = ".bak";
    public const long MaxFileSizeBytes = 1024 * 1024;

    private const string TimestampFormat = "yyyyMMdd'T'HHmmss'Z'";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    private readonly string _dataFolderPath;
    private readonly string _configPath;
    private readonly string _tempPath;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly JsonObject _unknownRootProperties = new();

    /// <summary>Creates the store rooted at <paramref name="dataFolderPath"/>. The folder is not created here.</summary>
    public JsonConfigStore(string dataFolderPath, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataFolderPath);

        _dataFolderPath = dataFolderPath;
        _configPath = Path.Combine(dataFolderPath, ConfigFileName);
        _tempPath = Path.Combine(dataFolderPath, TempFileName);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public JsonConfigStore(IDataFolderLocator locator, TimeProvider? timeProvider = null)
        : this(locator?.Path ?? throw new ArgumentNullException(nameof(locator)), timeProvider)
    {
    }

    public async Task<ConfigLoadResult> LoadAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ct.ThrowIfCancellationRequested();
            return await Task.Run(() => LoadCore(ct), ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(AppConfig config, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(config);

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ct.ThrowIfCancellationRequested();
            await Task.Run(() => WriteAtomically(config, ct), ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<int?> ReadSchemaVersionAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ct.ThrowIfCancellationRequested();
            return await Task.Run(() => ReadSchemaVersionCore(ct), ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private int? ReadSchemaVersionCore(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        try
        {
            if (!File.Exists(_configPath))
            {
                return null;
            }

            using var stream = new FileStream(_configPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length > MaxFileSizeBytes)
            {
                return null;
            }

            var bytes = new byte[checked((int)stream.Length)];
            stream.ReadExactly(bytes);
            ct.ThrowIfCancellationRequested();
            return TryReadSchemaVersion(bytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            return null;
        }
    }

    private static int? TryReadSchemaVersion(byte[] bytes)
    {
        ReadOnlySpan<byte> content = bytes;
        if (content.Length >= 3 && content[0] == 0xEF && content[1] == 0xBB && content[2] == 0xBF)
        {
            content = content[3..];
        }

        if (content.IsEmpty)
        {
            return null;
        }

        string json;
        try
        {
            json = StrictUtf8.GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }

        JsonNode? node;
        try
        {
            node = JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }

        if (node is not JsonObject root
            || !root.TryGetPropertyValue("schemaVersion", out var schemaNode)
            || schemaNode is not JsonValue schemaValue
            || !TryGetExactInt32(schemaValue, out var schemaVersion)
            || schemaVersion != AppConfig.CurrentSchemaVersion)
        {
            return null;
        }

        return schemaVersion;
    }

    private ConfigLoadResult LoadCore(CancellationToken ct)
    {
        DeleteOrphanTempFile();

        if (!File.Exists(_configPath))
        {
            _unknownRootProperties.Clear();
            var defaultConfig = new AppConfig();
            WriteAtomically(defaultConfig, ct);
            return new ConfigCreated(defaultConfig);
        }

        byte[] bytes;
        bool tooLarge;
        using (var stream = new FileStream(_configPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            tooLarge = stream.Length > MaxFileSizeBytes;
            if (tooLarge)
            {
                bytes = [];
            }
            else
            {
                bytes = new byte[checked((int)stream.Length)];
                stream.ReadExactly(bytes);
            }
        }

        if (tooLarge)
        {
            return RestoreDefault(ConfigProblem.TooLarge, ct);
        }

        var outcome = Parse(bytes);
        if (outcome.Config is null)
        {
            return RestoreDefault(outcome.Problem!.Value, ct);
        }

        return new ConfigLoaded(outcome.Config);
    }

    private ParseOutcome Parse(byte[] bytes)
    {
        ReadOnlySpan<byte> content = bytes;
        if (content.Length >= 3 && content[0] == 0xEF && content[1] == 0xBB && content[2] == 0xBF)
        {
            content = content[3..];
        }

        if (content.IsEmpty)
        {
            return ParseOutcome.Corrupt;
        }

        string json;
        try
        {
            json = StrictUtf8.GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return ParseOutcome.Corrupt;
        }

        JsonNode? node;
        try
        {
            node = JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            return ParseOutcome.Corrupt;
        }
        catch (ArgumentException)
        {
            return ParseOutcome.Corrupt;
        }

        if (node is not JsonObject root)
        {
            return ParseOutcome.Corrupt;
        }

        if (!root.TryGetPropertyValue("schemaVersion", out var schemaNode)
            || schemaNode is not JsonValue schemaValue
            || !TryGetExactInt32(schemaValue, out var schemaVersion)
            || schemaVersion != AppConfig.CurrentSchemaVersion)
        {
            return ParseOutcome.UnknownSchemaVersion;
        }

        JsonObject settings;
        if (root.TryGetPropertyValue("settings", out var settingsNode))
        {
            if (settingsNode is not JsonObject settingsObject)
            {
                return ParseOutcome.Corrupt;
            }

            settings = (JsonObject)settingsObject.DeepClone()!;
        }
        else
        {
            settings = new JsonObject();
        }

        _unknownRootProperties.Clear();
        foreach (var pair in root)
        {
            if (pair.Key is "schemaVersion" or "settings")
            {
                continue;
            }

            _unknownRootProperties[pair.Key] = pair.Value?.DeepClone();
        }

        return new ParseOutcome(new AppConfig(schemaVersion, settings), null);
    }

    private static bool TryGetExactInt32(JsonValue value, out int result)
    {
        if (value.TryGetValue<JsonElement>(out var element))
        {
            result = 0;
            return element.ValueKind == JsonValueKind.Number && element.TryGetInt32(out result);
        }

        return value.TryGetValue<int>(out result);
    }

    private ConfigLoadResult RestoreDefault(ConfigProblem problem, CancellationToken ct)
    {
        _unknownRootProperties.Clear();

        var backupPath = CopyToBackup();
        var defaultConfig = new AppConfig();
        WriteAtomically(defaultConfig, ct);
        return new ConfigRestoredDefault(defaultConfig, backupPath, problem);
    }

    /// <summary>
    /// Copies the current file to a new backup. If a backup with the same UTC second already exists,
    /// appends <c>-1</c>, <c>-2</c>, ... before the <c>.bak</c> suffix so no previous backup is overwritten.
    /// </summary>
    private string CopyToBackup()
    {
        var timestamp = _timeProvider.GetUtcNow().UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        var baseName = $"{BackupPrefix}{timestamp}";
        var candidatePath = Path.Combine(_dataFolderPath, $"{baseName}{BackupSuffix}");

        var suffix = 1;
        while (File.Exists(candidatePath))
        {
            candidatePath = Path.Combine(_dataFolderPath, $"{baseName}-{suffix}{BackupSuffix}");
            suffix++;
        }

        File.Copy(_configPath, candidatePath, overwrite: false);
        return candidatePath;
    }

    private void WriteAtomically(AppConfig config, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var root = new JsonObject
        {
            ["schemaVersion"] = config.SchemaVersion,
            ["settings"] = config.Settings?.DeepClone() ?? new JsonObject()
        };

        foreach (var pair in _unknownRootProperties)
        {
            root[pair.Key] = pair.Value?.DeepClone();
        }

        var json = root.ToJsonString(SerializerOptions);
        var bytes = Utf8NoBom.GetBytes(json);

        try
        {
            using (var stream = new FileStream(
                       _tempPath,
                       FileMode.Create,
                       FileAccess.Write,
                       FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            File.Move(_tempPath, _configPath, overwrite: true);
        }
        catch
        {
            DeleteOrphanTempFile();
            throw;
        }
    }

    /// <summary>Removes only the store's fixed temporary file; failures are ignored so the original stays intact.</summary>
    private void DeleteOrphanTempFile()
    {
        try
        {
            if (File.Exists(_tempPath))
            {
                File.Delete(_tempPath);
            }
        }
        catch (IOException)
        {
            // Best effort cleanup; a later save will overwrite the temporary file.
        }
        catch (UnauthorizedAccessException)
        {
            // Best effort cleanup; a later save will report the failure.
        }
    }

    private readonly record struct ParseOutcome(AppConfig? Config, ConfigProblem? Problem)
    {
        public static ParseOutcome Corrupt { get; } = new(null, ConfigProblem.Corrupt);

        public static ParseOutcome UnknownSchemaVersion { get; } = new(null, ConfigProblem.UnknownSchemaVersion);
    }
}
