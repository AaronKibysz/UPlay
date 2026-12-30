using UPlay.Application.Arranque;
using UPlay.Application.Configuracion;
using UPlay.Application.Eventos;
using UPlay.Application.Puertos;
using UPlay.Application.Textos;
using Xunit;

namespace UPlay.Application.Tests.Arranque;

public sealed class StartupServiceTests : IDisposable
{
    private static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 29, 9, 30, 0, TimeSpan.Zero);
    private static readonly FirstRunRecord ExistingRecord = new(
        new DateTimeOffset(2026, 12, 26, 10, 15, 3, TimeSpan.Zero),
        @"C:\datos-de-prueba\GAME HUB");

    private readonly string _testBase;
    private readonly string _dataFolderPath;

    public StartupServiceTests()
    {
        _testBase = Path.Combine(Path.GetTempPath(), $"GAMEHUB-Tests-{Guid.NewGuid():N}");
        _dataFolderPath = Path.Combine(_testBase, "GAME HUB");
        Directory.CreateDirectory(_testBase);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testBase))
        {
            Directory.Delete(_testBase, recursive: true);
        }
    }

    [Fact]
    public async Task RunAsync_SecondInstance_DoesNotInspectLogOrTouchData()
    {
        var steps = new List<string>();
        var coordinator = new FakeInstanceCoordinator(isPrimary: false, steps);
        var firstRunStore = new FakeFirstRunStore(null, recordUnavailable: false, steps);
        var initializer = new FakeDataFolderInitializer(WritableStatus(), steps);
        var configStore = new FakeConfigStore(new ConfigLoaded(new AppConfig()), steps);
        var log = new RecordingAppLog(steps);
        var service = CreateService(coordinator, firstRunStore, initializer, configStore, log);

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        Assert.IsType<StartupSecondInstance>(outcome);
        Assert.Equal(["instance"], steps);
        Assert.Equal(0, initializer.InitializeCalls);
        Assert.Equal(0, initializer.InspectCalls);
        Assert.Empty(firstRunStore.WrittenRecords);
        Assert.Equal(0, firstRunStore.ReadCalls);
        Assert.Equal(0, configStore.LoadCalls);
        Assert.Empty(log.Entries);
    }

    [Fact]
    public async Task RunAsync_SecondInstanceWithNonWritableFolder_DoesNotLogOrTouchData()
    {
        var steps = new List<string>();
        var initializer = new FakeDataFolderInitializer(
            new DataFolderStatus(Exists: true, IsReadable: false, IsWritable: false, "sin permisos"),
            steps);
        var log = new RecordingAppLog(steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: false, steps),
            new FakeFirstRunStore(null, recordUnavailable: false, steps),
            initializer,
            new FakeConfigStore(new ConfigLoaded(new AppConfig()), steps),
            log);

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        Assert.IsType<StartupSecondInstance>(outcome);
        Assert.Empty(log.Entries);
        Assert.Equal(0, initializer.InitializeCalls);
        Assert.Equal(0, initializer.InspectCalls);
    }

    [Fact]
    public async Task RunAsync_MissingFolderWithRecord_ReturnsNeedsUserDecisionWithoutWritingAnything()
    {
        var steps = new List<string>();
        var initializer = new FakeDataFolderInitializer(WritableStatus(), steps);
        var firstRunStore = new FakeFirstRunStore(ExistingRecord, recordUnavailable: false, steps);
        var configStore = new FakeConfigStore(new ConfigLoaded(new AppConfig()), steps);
        var log = new RecordingAppLog(steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: true, steps),
            firstRunStore,
            initializer,
            configStore,
            log);

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        var decision = Assert.IsType<StartupNeedsUserDecision>(outcome);
        Assert.Equal(ExistingRecord.LastKnownPath, decision.LastKnownPath);
        Assert.Equal(ExistingRecord.FirstRunUtc, decision.FirstRunUtc);
        Assert.Equal(["instance", "firstRun.Read"], steps);
        Assert.Equal(0, initializer.InitializeCalls);
        Assert.Equal(0, initializer.InspectCalls);
        Assert.Empty(firstRunStore.WrittenRecords);
        Assert.Equal(0, configStore.LoadCalls);
        Assert.Empty(log.Entries);
        Assert.False(Directory.Exists(_dataFolderPath));
    }

    [Fact]
    public async Task RunAsync_UnreadableRecordAndMissingFolder_ReturnsNeedsUserDecisionWithExpectedPath()
    {
        var steps = new List<string>();
        var initializer = new FakeDataFolderInitializer(WritableStatus(), steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: true, steps),
            new FakeFirstRunStore(null, recordUnavailable: true, steps),
            initializer,
            new FakeConfigStore(new ConfigLoaded(new AppConfig()), steps),
            new RecordingAppLog(steps));

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        var decision = Assert.IsType<StartupNeedsUserDecision>(outcome);
        Assert.Equal(_dataFolderPath, decision.LastKnownPath);
        Assert.Equal(default, decision.FirstRunUtc);
        Assert.Equal(0, initializer.InitializeCalls);
        Assert.False(Directory.Exists(_dataFolderPath));
    }

    [Fact]
    public async Task RunAsync_FirstBoot_CreatesFolderWritesRecordLoadsConfigAndLogsAppStart()
    {
        var steps = new List<string>();
        var initializer = new FakeDataFolderInitializer(WritableStatus(), steps);
        var firstRunStore = new FakeFirstRunStore(null, recordUnavailable: false, steps);
        var loadResult = new ConfigCreated(new AppConfig());
        var configStore = new FakeConfigStore(loadResult, steps);
        var log = new RecordingAppLog(steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: true, steps),
            firstRunStore,
            initializer,
            configStore,
            log);

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        var ready = Assert.IsType<StartupReady>(outcome);
        Assert.Same(loadResult, ready.LoadResult);
        Assert.Equal(AppConfig.CurrentSchemaVersion, ready.Config.SchemaVersion);
        Assert.Equal(["instance", "firstRun.Read", "folder.Initialize", "firstRun.Write", "config.Load", "log:AppStart"], steps);
        var record = Assert.Single(firstRunStore.WrittenRecords);
        Assert.Equal(FixedUtcNow, record.FirstRunUtc);
        Assert.Equal(_dataFolderPath, record.LastKnownPath);
        var entry = Assert.Single(log.Entries);
        Assert.Equal(AppLogLevel.Info, entry.Level);
        Assert.Equal(AppEventCode.AppStart, entry.Code);
        Assert.Contains(AppInfo.Version, entry.Message);
    }

    [Fact]
    public async Task RunAsync_ExistingFolderWithoutRecord_WritesRecordAndLogsAppStart()
    {
        Directory.CreateDirectory(_dataFolderPath);
        var steps = new List<string>();
        var initializer = new FakeDataFolderInitializer(WritableStatus(), steps);
        var firstRunStore = new FakeFirstRunStore(null, recordUnavailable: false, steps);
        var configStore = new FakeConfigStore(new ConfigLoaded(new AppConfig()), steps);
        var log = new RecordingAppLog(steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: true, steps),
            firstRunStore,
            initializer,
            configStore,
            log);

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        Assert.IsType<StartupReady>(outcome);
        Assert.Equal(["instance", "firstRun.Read", "folder.Initialize", "firstRun.Write", "config.Load", "log:AppStart"], steps);
        var record = Assert.Single(firstRunStore.WrittenRecords);
        Assert.Equal(_dataFolderPath, record.LastKnownPath);
        Assert.Single(log.Entries);
    }

    [Fact]
    public async Task RunAsync_ExistingFolderWithRecord_DoesNotRewriteRecord()
    {
        Directory.CreateDirectory(_dataFolderPath);
        var steps = new List<string>();
        var firstRunStore = new FakeFirstRunStore(ExistingRecord, recordUnavailable: false, steps);
        var log = new RecordingAppLog(steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: true, steps),
            firstRunStore,
            new FakeDataFolderInitializer(WritableStatus(), steps),
            new FakeConfigStore(new ConfigLoaded(new AppConfig()), steps),
            log);

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        Assert.IsType<StartupReady>(outcome);
        Assert.Empty(firstRunStore.WrittenRecords);
        Assert.Equal(["instance", "firstRun.Read", "folder.Initialize", "config.Load", "log:AppStart"], steps);
    }

    [Fact]
    public async Task RunAsync_ExistingFolderWithUnreadableRecord_ContinuesWithoutWritingRecord()
    {
        Directory.CreateDirectory(_dataFolderPath);
        var steps = new List<string>();
        var firstRunStore = new FakeFirstRunStore(null, recordUnavailable: true, steps);
        var log = new RecordingAppLog(steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: true, steps),
            firstRunStore,
            new FakeDataFolderInitializer(WritableStatus(), steps),
            new FakeConfigStore(new ConfigLoaded(new AppConfig()), steps),
            log);

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        Assert.IsType<StartupReady>(outcome);
        Assert.Empty(firstRunStore.WrittenRecords);
        Assert.Single(log.Entries);
    }

    [Fact]
    public async Task RunAsync_RestoredConfig_LogsConfigCorruptThenBackupThenAppStart()
    {
        Directory.CreateDirectory(_dataFolderPath);
        var steps = new List<string>();
        var config = new AppConfig();
        var backupPath = Path.Combine(_dataFolderPath, "config.json.corrupt-20261229T093000Z.bak");
        var loadResult = new ConfigRestoredDefault(config, backupPath, ConfigProblem.Corrupt);
        var log = new RecordingAppLog(steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: true, steps),
            new FakeFirstRunStore(ExistingRecord, recordUnavailable: false, steps),
            new FakeDataFolderInitializer(WritableStatus(), steps),
            new FakeConfigStore(loadResult, steps),
            log);

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        var ready = Assert.IsType<StartupReady>(outcome);
        Assert.Same(loadResult, ready.LoadResult);
        Assert.Collection(
            log.Entries,
            corrupt =>
            {
                Assert.Equal(AppLogLevel.Warning, corrupt.Level);
                Assert.Equal(AppEventCode.ConfigCorrupt, corrupt.Code);
                Assert.Contains(nameof(ConfigProblem.Corrupt), corrupt.Message);
                Assert.Contains(Path.GetFileName(backupPath), corrupt.Message);
                Assert.DoesNotContain(_dataFolderPath, corrupt.Message, StringComparison.OrdinalIgnoreCase);
            },
            backup =>
            {
                Assert.Equal(AppLogLevel.Info, backup.Level);
                Assert.Equal(AppEventCode.ConfigBackup, backup.Code);
                Assert.Contains(Path.GetFileName(backupPath), backup.Message);
                Assert.DoesNotContain(_dataFolderPath, backup.Message, StringComparison.OrdinalIgnoreCase);
            },
            appStart =>
            {
                Assert.Equal(AppLogLevel.Info, appStart.Level);
                Assert.Equal(AppEventCode.AppStart, appStart.Code);
            });
    }

    [Fact]
    public async Task RunAsync_UnwritableFolder_ReturnsReadOnlyWithoutConfigLoadOrLog()
    {
        Directory.CreateDirectory(_dataFolderPath);
        const string failureReason = "UnauthorizedAccessException: acceso denegado";
        var steps = new List<string>();
        var firstRunStore = new FakeFirstRunStore(ExistingRecord, recordUnavailable: false, steps);
        var initializer = new FakeDataFolderInitializer(
            new DataFolderStatus(Exists: true, IsReadable: true, IsWritable: false, failureReason),
            steps);
        var configStore = new FakeConfigStore(new ConfigLoaded(new AppConfig()), steps);
        var log = new RecordingAppLog(steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: true, steps),
            firstRunStore,
            initializer,
            configStore,
            log);

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        var readOnly = Assert.IsType<StartupReadOnly>(outcome);
        Assert.Equal(UiText.Startup.DataFolderNotWritable, readOnly.Reason);
        Assert.DoesNotContain("Exception", readOnly.Reason, StringComparison.Ordinal);
        Assert.Equal(0, configStore.LoadCalls);
        Assert.Empty(log.Entries);
        Assert.Empty(firstRunStore.WrittenRecords);
    }

    [Fact]
    public async Task RunAsync_FolderCreationFails_ReturnsReadOnlyWithoutWritingRecord()
    {
        var steps = new List<string>();
        var firstRunStore = new FakeFirstRunStore(null, recordUnavailable: false, steps);
        var initializer = new FakeDataFolderInitializer(
            new DataFolderStatus(Exists: false, IsReadable: false, IsWritable: false, "IOException: disco lleno"),
            steps);
        var configStore = new FakeConfigStore(new ConfigLoaded(new AppConfig()), steps);
        var log = new RecordingAppLog(steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: true, steps),
            firstRunStore,
            initializer,
            configStore,
            log);

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        var readOnly = Assert.IsType<StartupReadOnly>(outcome);
        Assert.Equal(UiText.Startup.DataFolderUnavailable, readOnly.Reason);
        Assert.DoesNotContain("IOException", readOnly.Reason, StringComparison.Ordinal);
        Assert.Empty(firstRunStore.WrittenRecords);
        Assert.Equal(0, configStore.LoadCalls);
        Assert.Empty(log.Entries);
    }

    [Fact]
    public async Task RunAsync_UnreadableFolder_ReturnsReadableUiTextReasonWithoutExceptionDetails()
    {
        var steps = new List<string>();
        var initializer = new FakeDataFolderInitializer(
            new DataFolderStatus(Exists: true, IsReadable: false, IsWritable: false, "System.UnauthorizedAccessException: denegado"),
            steps);
        var service = CreateService(
            new FakeInstanceCoordinator(isPrimary: true, steps),
            new FakeFirstRunStore(null, recordUnavailable: false, steps),
            initializer,
            new FakeConfigStore(new ConfigLoaded(new AppConfig()), steps),
            new RecordingAppLog(steps));

        var outcome = await service.RunAsync(TestContext.Current.CancellationToken);

        var readOnly = Assert.IsType<StartupReadOnly>(outcome);
        Assert.Equal(UiText.Startup.DataFolderUnreadable, readOnly.Reason);
        Assert.DoesNotContain("Exception", readOnly.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructor_NullDependencies_ThrowArgumentNullException()
    {
        var coordinator = new FakeInstanceCoordinator(true, []);
        var locator = new FakeDataFolderLocator(_dataFolderPath);
        var initializer = new FakeDataFolderInitializer(WritableStatus(), []);
        var firstRunStore = new FakeFirstRunStore(null, recordUnavailable: false, []);
        var configStore = new FakeConfigStore(new ConfigLoaded(new AppConfig()), []);
        var log = new RecordingAppLog([]);

        Assert.Throws<ArgumentNullException>(() => new StartupService(null!, locator, initializer, firstRunStore, configStore, log));
        Assert.Throws<ArgumentNullException>(() => new StartupService(coordinator, null!, initializer, firstRunStore, configStore, log));
        Assert.Throws<ArgumentNullException>(() => new StartupService(coordinator, locator, null!, firstRunStore, configStore, log));
        Assert.Throws<ArgumentNullException>(() => new StartupService(coordinator, locator, initializer, null!, configStore, log));
        Assert.Throws<ArgumentNullException>(() => new StartupService(coordinator, locator, initializer, firstRunStore, null!, log));
        Assert.Throws<ArgumentNullException>(() => new StartupService(coordinator, locator, initializer, firstRunStore, configStore, null!));
    }

    private StartupService CreateService(
        IInstanceCoordinator coordinator,
        IFirstRunStore firstRunStore,
        IDataFolderInitializer initializer,
        IConfigStore configStore,
        IAppLog log)
    {
        return new StartupService(
            coordinator,
            new FakeDataFolderLocator(_dataFolderPath),
            initializer,
            firstRunStore,
            configStore,
            log,
            new FixedTimeProvider(FixedUtcNow));
    }

    private static DataFolderStatus WritableStatus() =>
        new(Exists: true, IsReadable: true, IsWritable: true, FailureReason: null);

    private sealed class FakeInstanceCoordinator(bool isPrimary, List<string> steps) : IInstanceCoordinator
    {
        public bool TryBecomePrimary()
        {
            steps.Add("instance");
            return isPrimary;
        }

        public void Dispose()
        {
        }
    }

    private sealed class FakeDataFolderLocator(string path) : IDataFolderLocator
    {
        public string Path { get; } = path;
    }

    private sealed class FakeDataFolderInitializer(DataFolderStatus status, List<string> steps) : IDataFolderInitializer
    {
        public int InitializeCalls { get; private set; }

        public int InspectCalls { get; private set; }

        public DataFolderStatus Initialize()
        {
            InitializeCalls++;
            steps.Add("folder.Initialize");
            return status;
        }

        public DataFolderStatus Inspect()
        {
            InspectCalls++;
            steps.Add("folder.Inspect");
            return status;
        }
    }

    private sealed class FakeFirstRunStore(
        FirstRunRecord? record,
        bool recordUnavailable,
        List<string> steps) : IFirstRunStore
    {
        public int ReadCalls { get; private set; }

        public List<FirstRunRecord> WrittenRecords { get; } = [];

        public FirstRunRecord? Read()
        {
            ReadCalls++;
            steps.Add("firstRun.Read");
            if (recordUnavailable)
            {
                throw new FirstRunStoreUnavailableException("constancia ilegible de prueba");
            }

            return record;
        }

        public void Write(FirstRunRecord writtenRecord)
        {
            steps.Add("firstRun.Write");
            WrittenRecords.Add(writtenRecord);
        }
    }

    private sealed class FakeConfigStore(ConfigLoadResult result, List<string> steps) : IConfigStore
    {
        public int LoadCalls { get; private set; }

        public Task<ConfigLoadResult> LoadAsync(CancellationToken ct)
        {
            LoadCalls++;
            steps.Add("config.Load");
            return Task.FromResult(result);
        }

        public Task SaveAsync(AppConfig config, CancellationToken ct)
        {
            steps.Add("config.Save");
            return Task.CompletedTask;
        }

        public Task<int?> ReadSchemaVersionAsync(CancellationToken ct)
        {
            steps.Add("config.ReadSchemaVersion");
            return Task.FromResult<int?>(AppConfig.CurrentSchemaVersion);
        }
    }

    private sealed class RecordingAppLog(List<string> steps) : IAppLog
    {
        public List<RecordedEntry> Entries { get; } = [];

        public void Write(AppLogLevel level, AppEventCode code, string message, Exception? exception = null)
        {
            steps.Add($"log:{code}");
            Entries.Add(new RecordedEntry(level, code, message, exception));
        }
    }

    private sealed record RecordedEntry(AppLogLevel Level, AppEventCode Code, string Message, Exception? Exception);

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
