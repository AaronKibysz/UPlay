using System.Text;
using Microsoft.Win32;
using UPlay.Application;
using UPlay.Application.Arranque;
using UPlay.Application.BaseDatos;
using UPlay.Application.Configuracion;
using UPlay.Application.Puertos;
using UPlay.Infrastructure.Configuracion;
using UPlay.Infrastructure.Datos;
using UPlay.Infrastructure.Instancia;
using UPlay.Infrastructure.Registro;
using UPlay.Infrastructure.Seguridad;
using UPlay.Infrastructure.Tests.Registro;
using Xunit;

namespace UPlay.Infrastructure.Tests.Arranque;

public sealed class StartupServiceIntegracionTests : IDisposable
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string _testBase;
    private readonly string _registrySubKeyPath;
    private readonly string _dataFolderPath;
    private readonly List<IDisposable> _disposables = [];

    public StartupServiceIntegracionTests()
    {
        _testBase = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testBase);
        _registrySubKeyPath = $@"Software\GAME HUB-Tests-{Guid.NewGuid():N}";
        var locator = new DataFolderLocator(_testBase);
        _dataFolderPath = locator.Path;
    }

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }

        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(_registrySubKeyPath, throwOnMissingSubKey: false);
        }
        catch (Exception)
        {
            // Limpieza de la clave creada por la prueba; no debe fallar al cerrar.
        }

        try
        {
            if (Directory.Exists(_testBase))
            {
                Directory.Delete(_testBase, recursive: true);
            }
        }
        catch (Exception)
        {
            // Limpieza de la carpeta temporal de la prueba.
        }
    }

    [Fact]
    public async Task RunAsync_FirstBoot_CreatesDataFolderConfigRecordAndAppStartLog()
    {
        var ct = TestContext.Current.CancellationToken;
        Assert.False(Directory.Exists(_dataFolderPath));

        var (service, log, _, firstRunStore, _) = CreateService();
        Assert.False(Directory.Exists(_dataFolderPath));

        var outcome = await service.RunAsync(ct);

        var ready = Assert.IsType<StartupReady>(outcome);
        var created = Assert.IsType<ConfigCreated>(ready.LoadResult);
        Assert.Equal(AppConfig.CurrentSchemaVersion, ready.Config.SchemaVersion);
        Assert.Equal(AppConfig.CurrentSchemaVersion, created.Config.SchemaVersion);
        Assert.True(Directory.Exists(_dataFolderPath));
        Assert.True(Directory.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.LogsFolderName)));
        Assert.True(Directory.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.TmpFolderName)));
        Assert.True(File.Exists(Path.Combine(_dataFolderPath, JsonConfigStore.ConfigFileName)));
        Assert.False(File.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.ProbeFileName)));

        var record = firstRunStore.Read();
        Assert.NotNull(record);
        Assert.Equal(_dataFolderPath, record.LastKnownPath);
        Assert.True(Math.Abs((DateTimeOffset.UtcNow - record.FirstRunUtc).TotalMinutes) < 5);

        await log.FlushAsync();
        var lines = await SharedLogFileReader.ReadAllLinesAsync(log.ActiveLogPath);
        var entry = Assert.Single(lines);
        Assert.Contains("|INFO|APP_START|", entry, StringComparison.Ordinal);
        Assert.Contains(AppInfo.Version, entry, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_CorruptConfig_RestoresDefaultAndLogsConfigEventsAndAppStart()
    {
        var ct = TestContext.Current.CancellationToken;
        Directory.CreateDirectory(_dataFolderPath);
        var configPath = Path.Combine(_dataFolderPath, JsonConfigStore.ConfigFileName);
        await File.WriteAllTextAsync(configPath, "{ \"schemaVersion\": 1, \"settings\": ", Utf8NoBom, ct);

        var (service, log, _, _, _) = CreateService();

        var outcome = await service.RunAsync(ct);

        var ready = Assert.IsType<StartupReady>(outcome);
        var restored = Assert.IsType<ConfigRestoredDefault>(ready.LoadResult);
        Assert.Equal(ConfigProblem.Corrupt, restored.Problem);
        Assert.True(File.Exists(restored.BackupPath));
        Assert.Equal(Path.GetDirectoryName(configPath), Path.GetDirectoryName(restored.BackupPath));
        Assert.True(File.Exists(configPath));

        await log.FlushAsync();
        var lines = await SharedLogFileReader.ReadAllLinesAsync(log.ActiveLogPath);
        Assert.Equal(3, lines.Length);
        Assert.Contains("|WARN|CONFIG_CORRUPT|", lines[0], StringComparison.Ordinal);
        Assert.Contains("|INFO|CONFIG_BACKUP|", lines[1], StringComparison.Ordinal);
        Assert.Contains("|INFO|APP_START|", lines[2], StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_DataFolderDeletedAfterPreviousBoot_ReturnsNeedsUserDecisionWithoutCreatingFiles()
    {
        var ct = TestContext.Current.CancellationToken;
        var (firstService, firstLog, _, firstRunStore, _) = CreateService();
        Assert.IsType<StartupReady>(await firstService.RunAsync(ct));
        await firstLog.DisposeAsync();
        var previousRecord = Assert.IsType<FirstRunRecord>(firstRunStore.Read());

        Directory.Delete(_dataFolderPath, recursive: true);
        Assert.False(Directory.Exists(_dataFolderPath));

        var (secondService, secondLog, _, _, _) = CreateService();

        var outcome = await secondService.RunAsync(ct);

        var decision = Assert.IsType<StartupNeedsUserDecision>(outcome);
        Assert.Equal(previousRecord.LastKnownPath, decision.LastKnownPath);
        Assert.Equal(previousRecord.FirstRunUtc, decision.FirstRunUtc);
        Assert.False(Directory.Exists(_dataFolderPath));
        Assert.False(File.Exists(Path.GetFullPath(Path.Combine(_dataFolderPath, "config.json"))));
        await secondLog.FlushAsync();
        Assert.False(Directory.Exists(_dataFolderPath));
    }

    [Fact]
    public async Task RunAsync_SecondInstanceWithWritableFolder_DoesNotWriteLogOrChangeConfig()
    {
        var ct = TestContext.Current.CancellationToken;
        var initializer = new DataFolderInitializer(_dataFolderPath);
        Assert.True(initializer.Initialize().IsWritable);
        var configStore = new JsonConfigStore(_dataFolderPath);
        await configStore.SaveAsync(new AppConfig(), ct);
        var configPath = Path.Combine(_dataFolderPath, JsonConfigStore.ConfigFileName);
        var configBefore = await File.ReadAllTextAsync(configPath, Utf8NoBom, ct);

        var sid = $"S-1-5-21-{Guid.NewGuid():N}";
        using var primary = new MutexInstanceCoordinator(sid);
        Assert.True(primary.TryBecomePrimary());
        var secondary = new MutexInstanceCoordinator(sid);
        _disposables.Add(secondary);

        var log = new LogWriter(Path.Combine(_dataFolderPath, DataFolderInitializer.LogsFolderName), new RegexSecretRedactor());
        _disposables.Add(log);
        var service = new StartupService(
            secondary,
            new DataFolderLocator(_testBase),
            initializer,
            new RegistryFirstRunStore(_registrySubKeyPath),
            configStore,
            new PassThroughDatabaseBootstrapper(),
            log);

        var outcome = await service.RunAsync(ct);

        Assert.IsType<StartupSecondInstance>(outcome);
        await log.FlushAsync();
        Assert.False(File.Exists(log.ActiveLogPath));
        Assert.Equal(configBefore, await File.ReadAllTextAsync(configPath, Utf8NoBom, ct));
        Assert.False(File.Exists(Path.Combine(_dataFolderPath, DataFolderInitializer.ProbeFileName)));
        Assert.False(File.Exists(Path.Combine(_dataFolderPath, JsonConfigStore.TempFileName)));
    }

    [Fact]
    public async Task RunAsync_SecondInstanceWithoutDataFolder_DoesNotCreateFolderOrLog()
    {
        var ct = TestContext.Current.CancellationToken;
        Assert.False(Directory.Exists(_dataFolderPath));
        var sid = $"S-1-5-21-{Guid.NewGuid():N}";
        using var primary = new MutexInstanceCoordinator(sid);
        Assert.True(primary.TryBecomePrimary());
        var secondary = new MutexInstanceCoordinator(sid);
        _disposables.Add(secondary);

        var log = new LogWriter(Path.Combine(_dataFolderPath, DataFolderInitializer.LogsFolderName), new RegexSecretRedactor());
        _disposables.Add(log);
        var service = new StartupService(
            secondary,
            new DataFolderLocator(_testBase),
            new DataFolderInitializer(_dataFolderPath),
            new RegistryFirstRunStore(_registrySubKeyPath),
            new JsonConfigStore(_dataFolderPath),
            new PassThroughDatabaseBootstrapper(),
            log);

        var outcome = await service.RunAsync(ct);

        Assert.IsType<StartupSecondInstance>(outcome);
        await log.FlushAsync();
        Assert.False(Directory.Exists(_dataFolderPath));
        Assert.False(File.Exists(log.ActiveLogPath));
    }

    private (
        StartupService Service,
        LogWriter Log,
        JsonConfigStore ConfigStore,
        RegistryFirstRunStore FirstRunStore,
        DataFolderInitializer Initializer) CreateService()
    {
        var locator = new DataFolderLocator(_testBase);
        var initializer = new DataFolderInitializer(locator);
        var firstRunStore = new RegistryFirstRunStore(_registrySubKeyPath);
        var configStore = new JsonConfigStore(locator);
        var log = new LogWriter(
            Path.Combine(locator.Path, DataFolderInitializer.LogsFolderName),
            new RegexSecretRedactor());
        var coordinator = new MutexInstanceCoordinator($"S-1-5-21-{Guid.NewGuid():N}");
        _disposables.Add(coordinator);
        _disposables.Add(log);

        var service = new StartupService(
            coordinator,
            locator,
            initializer,
            firstRunStore,
            configStore,
            new PassThroughDatabaseBootstrapper(),
            log);

        return (service, log, configStore, firstRunStore, initializer);
    }

    private sealed class PassThroughDatabaseBootstrapper : IDatabaseBootstrapper
    {
        public Task<DatabaseOpenResult> PrepareAsync(DataFolderStatus folderStatus, CancellationToken ct) =>
            Task.FromResult<DatabaseOpenResult>(
                folderStatus.Exists && folderStatus.IsWritable
                    ? new DatabaseOpened(
                        new DatabaseSessionInfo(DatabaseAccessMode.ReadWrite, 0, CreatedNew: false),
                        new PassThroughSession())
                    : new DatabaseBlocked(DatabaseProblem.FolderNotWritable, CanRetry: false));
    }

    private sealed class PassThroughSession : IDatabaseSession
    {
        public DatabaseSessionInfo Info { get; } = new(DatabaseAccessMode.ReadWrite, 0, CreatedNew: false);

        public bool WritesAllowed => false;

        public DatabaseProblem Health => DatabaseProblem.None;

        public event Action<DatabaseIntegrityFailure>? IntegrityFailureDetected
        {
            add { }
            remove { }
        }

        public Task<IDatabaseWriteScope> AcquireWriteAsync(CancellationToken ct) =>
            Task.FromException<IDatabaseWriteScope>(new NotSupportedException());

        public Task<bool> VerifyIntegrityAsync(CancellationToken ct) => Task.FromResult(true);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
