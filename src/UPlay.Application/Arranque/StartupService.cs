using System.Globalization;
using UPlay.Application.Configuracion;
using UPlay.Application.Eventos;
using UPlay.Application.Puertos;
using UPlay.Application.Textos;

namespace UPlay.Application.Arranque;

/// <summary>
/// Orquesta el arranque de CU-01, CU-02 y CU-04 sin WinUI (plan.md §4, tarea T-009).
/// Orden: instancia única → decisión de carpeta de datos → inicialización y constancia →
/// carga de configuración → <c>APP_START</c>.
/// </summary>
public sealed class StartupService
{
    private readonly IInstanceCoordinator _instanceCoordinator;
    private readonly IDataFolderLocator _dataFolderLocator;
    private readonly IDataFolderInitializer _dataFolderInitializer;
    private readonly IFirstRunStore _firstRunStore;
    private readonly IConfigStore _configStore;
    private readonly IAppLog _log;
    private readonly TimeProvider _timeProvider;

    public StartupService(
        IInstanceCoordinator instanceCoordinator,
        IDataFolderLocator dataFolderLocator,
        IDataFolderInitializer dataFolderInitializer,
        IFirstRunStore firstRunStore,
        IConfigStore configStore,
        IAppLog log,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(instanceCoordinator);
        ArgumentNullException.ThrowIfNull(dataFolderLocator);
        ArgumentNullException.ThrowIfNull(dataFolderInitializer);
        ArgumentNullException.ThrowIfNull(firstRunStore);
        ArgumentNullException.ThrowIfNull(configStore);
        ArgumentNullException.ThrowIfNull(log);

        _instanceCoordinator = instanceCoordinator;
        _dataFolderLocator = dataFolderLocator;
        _dataFolderInitializer = dataFolderInitializer;
        _firstRunStore = firstRunStore;
        _configStore = configStore;
        _log = log;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Ejecuta el arranque y devuelve el resultado sin lanzar avisos de interfaz.</summary>
    public async Task<StartupOutcome> RunAsync(CancellationToken ct)
    {
        // Paso 1: instancia única antes de leer o escribir cualquier dato (RF-10, CU-04).
        if (!_instanceCoordinator.TryBecomePrimary())
        {
            return HandleSecondInstance();
        }

        ct.ThrowIfCancellationRequested();

        // Paso 2: decisión pura de primer arranque (plan.md §5.1, CA-18).
        var dataFolderPath = _dataFolderLocator.Path;
        var folderExists = Directory.Exists(dataFolderPath);

        FirstRunRecord? record = null;
        var recordUnavailable = false;
        try
        {
            record = _firstRunStore.Read();
        }
        catch (FirstRunStoreUnavailableException)
        {
            recordUnavailable = true;
        }

        var action = DataFolderDecision.Decide(folderExists, record, recordUnavailable);
        if (action == DataFolderAction.AskUser)
        {
            // No se crea carpeta, ni constancia, ni configuración, ni registro.
            var lastKnownPath = record?.LastKnownPath ?? dataFolderPath;
            var firstRunUtc = record?.FirstRunUtc ?? default;
            return new StartupNeedsUserDecision(lastKnownPath, firstRunUtc);
        }

        // En CreateNew y Ready la inicialización crea lo que falte y ejecuta la sonda de escritura.
        var status = _dataFolderInitializer.Initialize();
        if (!status.Exists || !status.IsWritable)
        {
            return new StartupReadOnly(string.IsNullOrWhiteSpace(status.FailureReason)
                ? UiText.Startup.DataFolderNotWritable
                : status.FailureReason);
        }

        // Primer arranque o carpeta existente sin constancia: se guarda la constancia si no existe.
        if (record is null && !recordUnavailable)
        {
            WriteFirstRunRecord();
        }

        // Paso 3: carga de configuración (RF-04, RF-05).
        var loadResult = await _configStore.LoadAsync(ct).ConfigureAwait(false);
        if (loadResult is ConfigRestoredDefault restored)
        {
            var backupFileName = Path.GetFileName(restored.BackupPath);
            _log.Write(
                AppLogLevel.Warning,
                AppEventCode.ConfigCorrupt,
                string.Format(
                    CultureInfo.InvariantCulture,
                    UiText.LogMessages.ConfigCorruptFormat,
                    restored.Problem,
                    backupFileName));
            _log.Write(
                AppLogLevel.Info,
                AppEventCode.ConfigBackup,
                string.Format(
                    CultureInfo.InvariantCulture,
                    UiText.LogMessages.ConfigBackupFormat,
                    backupFileName));
        }

        // Paso 4: evento de arranque con la versión (RF-06).
        _log.Write(
            AppLogLevel.Info,
            AppEventCode.AppStart,
            string.Format(
                CultureInfo.InvariantCulture,
                UiText.LogMessages.AppStartFormat,
                AppInfo.Name,
                AppInfo.Version));

        return new StartupReady(GetConfig(loadResult), loadResult);
    }

    private StartupOutcome HandleSecondInstance()
    {
        // La segunda instancia no crea ni modifica datos de usuario. Solo registra SECOND_INSTANCE
        // si la carpeta de datos ya existe y es escribible (RF-06, RF-10).
        DataFolderStatus status;
        try
        {
            status = _dataFolderInitializer.Inspect();
        }
        catch (Exception)
        {
            status = new DataFolderStatus(false, false, false, null);
        }

        if (status.Exists && status.IsWritable)
        {
            _log.Write(
                AppLogLevel.Info,
                AppEventCode.SecondInstance,
                UiText.LogMessages.SecondInstance);
        }

        return new StartupSecondInstance();
    }

    private void WriteFirstRunRecord()
    {
        try
        {
            _firstRunStore.Write(new FirstRunRecord(_timeProvider.GetUtcNow(), _dataFolderLocator.Path));
        }
        catch (Exception)
        {
            // No poder guardar la constancia no impide usar la aplicación; se documenta como riesgo R-02.
        }
    }

    private static AppConfig GetConfig(ConfigLoadResult result) => result switch
    {
        ConfigLoaded loaded => loaded.Config,
        ConfigCreated created => created.Config,
        ConfigRestoredDefault restored => restored.Config,
        _ => throw new InvalidOperationException("Unexpected configuration load result.")
    };
}
