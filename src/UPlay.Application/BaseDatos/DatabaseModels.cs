namespace UPlay.Application.BaseDatos;

/// <summary>Información pública de una sesión de base de datos abierta.</summary>
public sealed record DatabaseSessionInfo(
    DatabaseAccessMode Mode,
    int SchemaVersion,
    bool CreatedNew);

/// <summary>Metadatos de una copia de seguridad; solo el nombre relativo dentro de <c>backups\</c>.</summary>
public sealed record DatabaseBackupInfo(
    string FileName,
    DateTimeOffset CreatedUtc,
    int SchemaVersion,
    long SizeBytes);

/// <summary>Opciones de recuperación ofrecidas al usuario cuando la base no se puede abrir.</summary>
public sealed record DatabaseRecoveryOffer(
    DatabaseRecoveryKind Kind,
    bool HasValidBackup,
    DatabaseBackupInfo? LatestValidBackup,
    bool CanCreateNewEmpty);

/// <summary>Resultado de preparar o abrir la base de datos en el arranque.</summary>
public abstract record DatabaseOpenResult;

/// <summary>La base se abrió correctamente; incluye la sesión que la aplicación conserva.</summary>
public sealed record DatabaseOpened(
    DatabaseSessionInfo Info,
    IDatabaseSession Session) : DatabaseOpenResult;

/// <summary>La base no es utilizable y requiere una acción confirmada por el usuario.</summary>
public sealed record DatabaseRecoveryRequired(
    DatabaseRecoveryOffer Offer) : DatabaseOpenResult;

/// <summary>La base no se puede abrir en este momento; el usuario puede reintentar o cerrar.</summary>
public sealed record DatabaseBlocked(
    DatabaseProblem Problem,
    bool CanRetry) : DatabaseOpenResult;

/// <summary>Resultado de una acción de recuperación confirmada.</summary>
public sealed record DatabaseRecoveryResult(
    bool Succeeded,
    DatabaseProblem Problem,
    bool DamagedPreserved,
    bool RestoredFromBackup);

/// <summary>Fallo de integridad detectado con la sesión abierta (RF-18).</summary>
public sealed record DatabaseIntegrityFailure(
    DatabaseProblem Problem,
    DateTimeOffset DetectedUtc);
