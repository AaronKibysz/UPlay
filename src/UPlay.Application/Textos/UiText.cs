namespace UPlay.Application.Textos;

/// <summary>
/// Punto único de los textos visibles de la capa de aplicación (RF-13, RNF-08).
/// Los literales visibles en XAML y en C# de interfaz deberán salir de aquí (tarea C-01).
/// </summary>
public static class UiText
{
    /// <summary>Datos visibles del producto.</summary>
    public static class Product
    {
        public const string Name = AppInfo.Name;
    }

    /// <summary>Textos compartidos por varios avisos y páginas.</summary>
    public static class Common
    {
        public const string Close = "Cerrar";
    }

    /// <summary>Nombres de las siete secciones de navegación (RF-01).</summary>
    public static class Navigation
    {
        public const string Home = "Inicio";
        public const string Library = "Biblioteca";
        public const string Suggestions = "Sugerencias para jugar";
        public const string Downloads = "Descargas";
        public const string Statistics = "Estadísticas";
        public const string Platforms = "Plataformas";
        public const string Settings = "Configuración";
    }

    /// <summary>Avisos y acciones del arranque (RF-03, RF-06, RF-10, CA-18).</summary>
    public static class Startup
    {
        public const string DataFolderNotWritable = "No se puede escribir en la carpeta de datos de GAME HUB. La aplicación continúa en modo de solo lectura.";
        public const string DataFolderUnreadable = "No se puede leer la carpeta de datos de GAME HUB. La aplicación continúa en modo de solo lectura.";
        public const string DataFolderUnavailable = "No se puede crear la carpeta de datos de GAME HUB. La aplicación continúa en modo de solo lectura.";
        public const string SecondInstance = "GAME HUB ya está en ejecución. Se ha restaurado la ventana existente.";
        public const string FirstRunMissingTitle = "No se encuentra la carpeta de datos";
        public const string FirstRunMissingMessage = "Existe constancia de un arranque anterior, pero la carpeta de datos no está en la ubicación esperada. No se ha borrado nada.";
        public const string LastKnownPathFormat = "Última ubicación conocida: {0}";
        public const string LocatePreviousFolder = "Localizar la carpeta anterior";
        public const string StartFresh = "Iniciar de cero";
        public const string Retry = "Reintentar";
        public const string LogWriteFailureBanner = "No se pueden escribir los registros técnicos en disco. Los eventos de esta sesión no se guardarán.";
        public const string Loading = "Cargando…";
        public const string SlowLoadNotice = "La lectura de la configuración está tardando más de lo esperado.";
        public const string StartupFailureNotice = "No se pudo completar el arranque de GAME HUB. La aplicación se cerrará.";
        public const string ReadOnlyDialogTitle = "No se puede usar la carpeta de datos";
        public const string ContinueReadOnly = "Continuar en modo de solo lectura";
        public const string ReadOnlyBannerFormat = "Modo de solo lectura: {0}";
        public const string ConfigRestoredNotice = "La configuración estaba dañada o tenía una versión no reconocida. Se ha restaurado la configuración predeterminada y se ha conservado una copia del archivo original.";
        public const string IncompleteBanner = "El arranque no se completó correctamente. La aplicación continúa en modo limitado.";
        public const string ParentFolderOpened = "Se ha abierto la carpeta padre en el Explorador.";
        public const string UnsupportedWindows = "GAME HUB requiere Windows 11 25H2 (compilación 26200) o posterior.";
    }

    /// <summary>Textos explicativos de las secciones con marcador (RF-02, CU-01).</summary>
    public static class Placeholders
    {
        public const string Home = "Aquí se mostrará el resumen de GAME HUB y el acceso a tus juegos.";
        public const string Library = "Aquí se mostrará tu biblioteca de juegos.";
        public const string Suggestions = "Aquí se mostrarán las sugerencias para jugar.";
        public const string Downloads = "Aquí se mostrarán las descargas.";
        public const string Statistics = "Aquí se mostrarán tus estadísticas de juego.";
        public const string Platforms = "Aquí se gestionarán tus plataformas.";
    }

    /// <summary>Página Configuración (RF-12, RF-14, CU-03).</summary>
    public static class Settings
    {
        public const string VersionLabel = "Versión";
        public const string OpenDataFolder = "Abrir carpeta de datos";
        public const string OpenLogsFolder = "Abrir carpeta de registros";
        public const string DataFolderMissing = "La carpeta de datos no existe. No se ha creado ninguna carpeta.";
        public const string LogsFolderMissing = "La carpeta de registros no existe. No se ha creado ninguna carpeta.";
        public const string ExplorerOpenFailed = "No se pudo abrir la carpeta en el Explorador.";
        public const string ExportResultTitle = "Resultado de la exportación";
        public const string ChooseDestinationTitle = "Selecciona la carpeta de destino del paquete de diagnósticos";
        public const string FolderPickerFailed = "No se pudo abrir el selector de carpeta.";
    }

    /// <summary>Aviso de excepción no controlada (RF-11). La opción de exportar reutiliza <see cref="Diagnostics.Action"/>.</summary>
    public static class Errors
    {
        public const string Title = "Error inesperado";
        public const string Message = "Se ha producido un error no controlado. Los datos ya guardados se conservan.";
        public const string OptionContinue = "Continuar";
        public const string LogWriteFailedFormat = "No se pudo escribir el registro técnico ({0}).";
    }

    /// <summary>Exportación manual de diagnósticos (RF-08, RF-11, CU-03).</summary>
    public static class Diagnostics
    {
        public const string Title = "Exportación de diagnósticos";
        public const string Description = "Se creará un paquete con los registros técnicos y el estado de la aplicación. Revisa el contenido antes de compartirlo.";
        public const string Action = "Exportar diagnósticos";
        public const string Success = "Paquete de diagnósticos exportado en: {0}";
        public const string Error = "No se pudo exportar el paquete de diagnósticos.";
        public const string DataFolderRejected = "La carpeta de datos de GAME HUB no puede ser el destino de la exportación.";
    }

    /// <summary>Contenido de texto legible del paquete de diagnósticos (RF-08, RF-09, RF-13).</summary>
    public static class DiagnosticsPackage
    {
        public const string Readme = """
            Paquete de diagnósticos de GAME HUB

            Este paquete contiene información técnica para diagnosticar problemas de la aplicación:
            - LEEME.txt: descripción del paquete y este aviso.
            - resumen.txt: versión de la aplicación, versión de Windows, versión de esquema de la configuración y estado de la carpeta de datos.
            - registros\: copias de los registros técnicos de GAME HUB, redactadas de nuevo.

            El paquete no contiene la configuración, credenciales ni el nombre de la cuenta de Windows.
            Las rutas personales se sustituyen por marcadores como %LOCALAPPDATA%\GAME HUB.

            Revisa el contenido antes de compartirlo. GAME HUB no envía este paquete a ningún sitio.
            """;

        public const string SummaryFormat = """
            GAME HUB - Resumen de diagnósticos
            Versión de la aplicación: {0} {1}
            Versión de Windows: {2} (compilación {3})
            Versión de esquema de la configuración: {4}
            Ubicación de la carpeta de datos: {5}
            Carpeta de datos existe: {6}
            Carpeta de datos legible: {7}
            Carpeta de datos escribible: {8}
            """;

        public const string Yes = "Sí";
        public const string No = "No";
        public const string UnknownSchemaVersion = "desconocida";
    }

    /// <summary>Mensajes de los eventos técnicos que pueden acabar en el registro y en el paquete (RF-06, RF-13).</summary>
    public static class LogMessages
    {
        public const string ConfigCorruptFormat = "Configuración dañada o versión desconocida ({0}). Copia conservada: {1}";
        public const string ConfigBackupFormat = "Copia de configuración conservada: {0}";
        public const string AppStartFormat = "{0} {1} iniciado";
        public const string AppStop = "GAME HUB se ha cerrado";
        public const string SecondInstance = "Segunda instancia detectada; la instancia principal continúa.";
        public const string DiagnosticsExportFormat = "Paquete de diagnósticos exportado: {0}";
    }

    public sealed record UiTextEntry(string Key, string Value);

    /// <summary>Catálogo completo de solo lectura con claves y valores. Las pruebas comprueban que no hay claves ni valores vacíos ni duplicados.</summary>
    public static IReadOnlyList<UiTextEntry> All { get; } = Array.AsReadOnly(CreateEntries());

    private static UiTextEntry[] CreateEntries() =>
    [
        new(Key(nameof(Product), nameof(Product.Name)), Product.Name),
        new(Key(nameof(Common), nameof(Common.Close)), Common.Close),

        new(Key(nameof(Navigation), nameof(Navigation.Home)), Navigation.Home),
        new(Key(nameof(Navigation), nameof(Navigation.Library)), Navigation.Library),
        new(Key(nameof(Navigation), nameof(Navigation.Suggestions)), Navigation.Suggestions),
        new(Key(nameof(Navigation), nameof(Navigation.Downloads)), Navigation.Downloads),
        new(Key(nameof(Navigation), nameof(Navigation.Statistics)), Navigation.Statistics),
        new(Key(nameof(Navigation), nameof(Navigation.Platforms)), Navigation.Platforms),
        new(Key(nameof(Navigation), nameof(Navigation.Settings)), Navigation.Settings),

        new(Key(nameof(Startup), nameof(Startup.DataFolderNotWritable)), Startup.DataFolderNotWritable),
        new(Key(nameof(Startup), nameof(Startup.DataFolderUnreadable)), Startup.DataFolderUnreadable),
        new(Key(nameof(Startup), nameof(Startup.DataFolderUnavailable)), Startup.DataFolderUnavailable),
        new(Key(nameof(Startup), nameof(Startup.SecondInstance)), Startup.SecondInstance),
        new(Key(nameof(Startup), nameof(Startup.FirstRunMissingTitle)), Startup.FirstRunMissingTitle),
        new(Key(nameof(Startup), nameof(Startup.FirstRunMissingMessage)), Startup.FirstRunMissingMessage),
        new(Key(nameof(Startup), nameof(Startup.LastKnownPathFormat)), Startup.LastKnownPathFormat),
        new(Key(nameof(Startup), nameof(Startup.LocatePreviousFolder)), Startup.LocatePreviousFolder),
        new(Key(nameof(Startup), nameof(Startup.StartFresh)), Startup.StartFresh),
        new(Key(nameof(Startup), nameof(Startup.Retry)), Startup.Retry),
        new(Key(nameof(Startup), nameof(Startup.LogWriteFailureBanner)), Startup.LogWriteFailureBanner),
        new(Key(nameof(Startup), nameof(Startup.Loading)), Startup.Loading),
        new(Key(nameof(Startup), nameof(Startup.SlowLoadNotice)), Startup.SlowLoadNotice),
        new(Key(nameof(Startup), nameof(Startup.StartupFailureNotice)), Startup.StartupFailureNotice),
        new(Key(nameof(Startup), nameof(Startup.ReadOnlyDialogTitle)), Startup.ReadOnlyDialogTitle),
        new(Key(nameof(Startup), nameof(Startup.ContinueReadOnly)), Startup.ContinueReadOnly),
        new(Key(nameof(Startup), nameof(Startup.ReadOnlyBannerFormat)), Startup.ReadOnlyBannerFormat),
        new(Key(nameof(Startup), nameof(Startup.ConfigRestoredNotice)), Startup.ConfigRestoredNotice),
        new(Key(nameof(Startup), nameof(Startup.IncompleteBanner)), Startup.IncompleteBanner),
        new(Key(nameof(Startup), nameof(Startup.ParentFolderOpened)), Startup.ParentFolderOpened),
        new(Key(nameof(Startup), nameof(Startup.UnsupportedWindows)), Startup.UnsupportedWindows),

        new(Key(nameof(Placeholders), nameof(Placeholders.Home)), Placeholders.Home),
        new(Key(nameof(Placeholders), nameof(Placeholders.Library)), Placeholders.Library),
        new(Key(nameof(Placeholders), nameof(Placeholders.Suggestions)), Placeholders.Suggestions),
        new(Key(nameof(Placeholders), nameof(Placeholders.Downloads)), Placeholders.Downloads),
        new(Key(nameof(Placeholders), nameof(Placeholders.Statistics)), Placeholders.Statistics),
        new(Key(nameof(Placeholders), nameof(Placeholders.Platforms)), Placeholders.Platforms),

        new(Key(nameof(Settings), nameof(Settings.VersionLabel)), Settings.VersionLabel),
        new(Key(nameof(Settings), nameof(Settings.OpenDataFolder)), Settings.OpenDataFolder),
        new(Key(nameof(Settings), nameof(Settings.OpenLogsFolder)), Settings.OpenLogsFolder),
        new(Key(nameof(Settings), nameof(Settings.DataFolderMissing)), Settings.DataFolderMissing),
        new(Key(nameof(Settings), nameof(Settings.LogsFolderMissing)), Settings.LogsFolderMissing),
        new(Key(nameof(Settings), nameof(Settings.ExplorerOpenFailed)), Settings.ExplorerOpenFailed),
        new(Key(nameof(Settings), nameof(Settings.ExportResultTitle)), Settings.ExportResultTitle),
        new(Key(nameof(Settings), nameof(Settings.ChooseDestinationTitle)), Settings.ChooseDestinationTitle),
        new(Key(nameof(Settings), nameof(Settings.FolderPickerFailed)), Settings.FolderPickerFailed),

        new(Key(nameof(Errors), nameof(Errors.Title)), Errors.Title),
        new(Key(nameof(Errors), nameof(Errors.Message)), Errors.Message),
        new(Key(nameof(Errors), nameof(Errors.OptionContinue)), Errors.OptionContinue),
        new(Key(nameof(Errors), nameof(Errors.LogWriteFailedFormat)), Errors.LogWriteFailedFormat),

        new(Key(nameof(Diagnostics), nameof(Diagnostics.Title)), Diagnostics.Title),
        new(Key(nameof(Diagnostics), nameof(Diagnostics.Description)), Diagnostics.Description),
        new(Key(nameof(Diagnostics), nameof(Diagnostics.Action)), Diagnostics.Action),
        new(Key(nameof(Diagnostics), nameof(Diagnostics.Success)), Diagnostics.Success),
        new(Key(nameof(Diagnostics), nameof(Diagnostics.Error)), Diagnostics.Error),
        new(Key(nameof(Diagnostics), nameof(Diagnostics.DataFolderRejected)), Diagnostics.DataFolderRejected),

        new(Key(nameof(DiagnosticsPackage), nameof(DiagnosticsPackage.Readme)), DiagnosticsPackage.Readme),
        new(Key(nameof(DiagnosticsPackage), nameof(DiagnosticsPackage.SummaryFormat)), DiagnosticsPackage.SummaryFormat),
        new(Key(nameof(DiagnosticsPackage), nameof(DiagnosticsPackage.Yes)), DiagnosticsPackage.Yes),
        new(Key(nameof(DiagnosticsPackage), nameof(DiagnosticsPackage.No)), DiagnosticsPackage.No),
        new(Key(nameof(DiagnosticsPackage), nameof(DiagnosticsPackage.UnknownSchemaVersion)), DiagnosticsPackage.UnknownSchemaVersion),

        new(Key(nameof(LogMessages), nameof(LogMessages.ConfigCorruptFormat)), LogMessages.ConfigCorruptFormat),
        new(Key(nameof(LogMessages), nameof(LogMessages.ConfigBackupFormat)), LogMessages.ConfigBackupFormat),
        new(Key(nameof(LogMessages), nameof(LogMessages.AppStartFormat)), LogMessages.AppStartFormat),
        new(Key(nameof(LogMessages), nameof(LogMessages.AppStop)), LogMessages.AppStop),
        new(Key(nameof(LogMessages), nameof(LogMessages.SecondInstance)), LogMessages.SecondInstance),
        new(Key(nameof(LogMessages), nameof(LogMessages.DiagnosticsExportFormat)), LogMessages.DiagnosticsExportFormat)
    ];

    private static string Key(string group, string member) => $"{group}.{member}";
}
