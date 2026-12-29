namespace UPlay.Application.Eventos;

/// <summary>Eventos obligatorios del registro técnico (RF-06). Los nombres de texto se fijan en la implementación del registro.</summary>
public enum AppEventCode
{
    AppStart,
    AppStop,
    ConfigCorrupt,
    ConfigBackup,
    UnhandledException,
    LogRotation,
    SecondInstance,
    DiagnosticsExport
}
