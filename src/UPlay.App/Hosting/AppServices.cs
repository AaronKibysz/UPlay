using UPlay.Application.Arranque;
using UPlay.Application.Diagnosticos;
using UPlay.Application.Errores;
using UPlay.Application.Puertos;
using UPlay.Infrastructure.Configuracion;
using UPlay.Infrastructure.Datos;
using UPlay.Infrastructure.Diagnosticos;
using UPlay.Infrastructure.Instancia;
using UPlay.Infrastructure.Registro;
using UPlay.Infrastructure.Seguridad;
using UPlay.Infrastructure.Sistema;

namespace UPlay.App.Hosting;

/// <summary>Composición manual de dependencias del host (T-019). Sin contenedor de DI.</summary>
public sealed class AppServices : IDisposable
{
    private AppServices(
        IDataFolderLocator dataFolderLocator,
        IDataFolderInitializer dataFolderInitializer,
        LogWriter logWriter,
        IConfigStore configStore,
        IInstanceCoordinator instanceCoordinator,
        StartupService startupService,
        DiagnosticsExporter diagnosticsExporter,
        UnhandledErrorHandler unhandledErrorHandler)
    {
        DataFolderLocator = dataFolderLocator;
        DataFolderInitializer = dataFolderInitializer;
        LogWriter = logWriter;
        ConfigStore = configStore;
        InstanceCoordinator = instanceCoordinator;
        StartupService = startupService;
        DiagnosticsExporter = diagnosticsExporter;
        UnhandledErrorHandler = unhandledErrorHandler;
    }

    public IDataFolderLocator DataFolderLocator { get; }

    public IDataFolderInitializer DataFolderInitializer { get; }

    public LogWriter LogWriter { get; }

    public IConfigStore ConfigStore { get; }

    public IInstanceCoordinator InstanceCoordinator { get; }

    public StartupService StartupService { get; }

    public DiagnosticsExporter DiagnosticsExporter { get; }

    public UnhandledErrorHandler UnhandledErrorHandler { get; }

    public static AppServices CreateDefault(IInstanceCoordinator? instanceCoordinator = null)
    {
        var dataFolderLocator = new DataFolderLocator();
        var dataFolderInitializer = new DataFolderInitializer(dataFolderLocator);
        var secretRedactor = new RegexSecretRedactor();
        var logWriter = new LogWriter(
            Path.Combine(dataFolderLocator.Path, UPlay.Infrastructure.Datos.DataFolderInitializer.LogsFolderName),
            secretRedactor);
        var configStore = new JsonConfigStore(dataFolderLocator);
        var windowsInfo = new WindowsInfo();
        var diagnosticsPackageBuilder = new DiagnosticsPackageBuilder(
            dataFolderLocator,
            dataFolderInitializer,
            configStore,
            windowsInfo,
            secretRedactor);
        var diagnosticsExporter = new DiagnosticsExporter(
            dataFolderLocator,
            diagnosticsPackageBuilder,
            logWriter);
        var coordinator = instanceCoordinator ?? new MutexInstanceCoordinator();
        var startupService = new StartupService(
            coordinator,
            dataFolderLocator,
            dataFolderInitializer,
            new RegistryFirstRunStore(),
            configStore,
            logWriter);
        var unhandledErrorHandler = new UnhandledErrorHandler(logWriter, secretRedactor);

        return new AppServices(
            dataFolderLocator,
            dataFolderInitializer,
            logWriter,
            configStore,
            coordinator,
            startupService,
            diagnosticsExporter,
            unhandledErrorHandler);
    }

    public void Dispose()
    {
        try
        {
            LogWriter.Dispose();
        }
        finally
        {
            InstanceCoordinator.Dispose();
        }
    }
}
