namespace UPlay.Application.Eventos;

/// <summary>Eventos obligatorios del registro técnico (RF-06; SPEC-002 plan.md §4.6). Los nombres de texto se fijan en la implementación del registro.</summary>
public enum AppEventCode
{
    AppStart,
    AppStop,
    ConfigCorrupt,
    ConfigBackup,
    UnhandledException,
    LogRotation,
    SecondInstance,
    DiagnosticsExport,

    DatabaseCreated,
    DatabaseOpened,
    DatabaseOpenedReadOnly,
    DatabaseMigrationStarted,
    DatabaseMigrationCompleted,
    DatabaseMigrationFailed,
    DatabaseBackupFailed,
    DatabaseBackupCreated,
    DatabaseOpenFailed,
    DatabaseCorrupt,
    DatabaseFutureVersion,
    DatabaseLocked,
    DatabaseLockTimeout,
    DatabaseIntegrityFailure,
    DatabaseDamagedPreserved,
    DatabaseRecoveryStarted,
    DatabaseRecoveryCompleted,
    DatabaseRecoveryFailed,
    DatabaseWriteFailed,
    CredentialUnreadable
}
