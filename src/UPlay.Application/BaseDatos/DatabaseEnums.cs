namespace UPlay.Application.BaseDatos;

/// <summary>Modo de apertura de la base de datos local (plan.md §4.2).</summary>
public enum DatabaseAccessMode
{
    /// <summary>Lectura y escritura permitidas.</summary>
    ReadWrite,

    /// <summary>Solo lectura; nunca se crea ni modifica la base (RF-01).</summary>
    ReadOnly
}

/// <summary>Problemas de dominio de la base de datos; la interfaz los traduce con <c>UiText</c>.</summary>
public enum DatabaseProblem
{
    /// <summary>Sin problema.</summary>
    None,

    /// <summary>No existe <c>gamehub.db</c>.</summary>
    Missing,

    /// <summary><c>PRAGMA integrity_check</c> distinto de <c>ok</c> o página inválida.</summary>
    Corrupt,

    /// <summary>Archivo de tamaño cero o incompleto.</summary>
    Truncated,

    /// <summary>Cabecera SQLite ausente, archivo basura o <c>application_id</c> ajeno.</summary>
    UnknownFormat,

    /// <summary><c>user_version</c> no está en el catálogo de versiones.</summary>
    UnknownVersion,

    /// <summary>Versión anterior sin ruta de migración en el catálogo.</summary>
    OlderVersionWithoutMigration,

    /// <summary>Versión posterior a la admitida por esta instalación.</summary>
    FutureVersion,

    /// <summary>Fallo al ejecutar o verificar una migración.</summary>
    MigrationFailed,

    /// <summary>No se pudo crear o validar la copia previa.</summary>
    BackupFailed,

    /// <summary>El bloqueo agotó la espera máxima de 5 s.</summary>
    Locked,

    /// <summary>Permiso de lectura o escritura denegado.</summary>
    AccessDenied,

    /// <summary>Espacio, disco o error de E/S durante una escritura.</summary>
    DiskFullOrIoError,

    /// <summary>Carpeta de datos no escribible (RF-01).</summary>
    FolderNotWritable,

    /// <summary>Solo lectura con una versión anterior que necesita migración (Q-03).</summary>
    WritableRequiredForMigration,

    /// <summary>No se pudo preservar el archivo dañado antes de sustituirlo.</summary>
    PreserveDamagedFailed,

    /// <summary>Fallo al preparar, validar o reemplazar una restauración.</summary>
    RestoreFailed,

    /// <summary>Fallo de integridad detectado con la sesión abierta (RF-18).</summary>
    IntegrityFailureDuringUse,

    /// <summary>Fallo no clasificable en otro problema de dominio.</summary>
    Unknown
}

/// <summary>Acción confirmada por el usuario tras ofrecer la recuperación (RF-08).</summary>
public enum DatabaseRecoveryAction
{
    /// <summary>Restaurar la copia válida más reciente.</summary>
    RestoreLatestValidBackup,

    /// <summary>Crear una base nueva vacía preservando antes el archivo dañado.</summary>
    CreateNewEmpty
}

/// <summary>Motivo por el que se ofrece recuperación (plan.md §4.2).</summary>
public enum DatabaseRecoveryKind
{
    /// <summary>Base existente dañada, truncada o con formato desconocido.</summary>
    DamagedFile,

    /// <summary>No existe la base pero hay copias en <c>backups\</c>.</summary>
    MissingWithCopies,

    /// <summary>Versión anterior sin migración (se trata como dañada).</summary>
    UnknownOlderVersion
}

/// <summary>Resultado de validar un archivo candidato a copia de seguridad.</summary>
public enum DatabaseBackupValidity
{
    /// <summary>Copia válida y restaurable.</summary>
    Valid,

    /// <summary>El archivo no existe.</summary>
    Missing,

    /// <summary>Tamaño cero o incompleto.</summary>
    EmptyOrTruncated,

    /// <summary>Integridad o formato incorrectos.</summary>
    CorruptOrUnknownFormat,

    /// <summary>Versión de esquema no reconocida o sin migración disponible.</summary>
    UnsupportedVersion,

    /// <summary>No se pudo leer el archivo.</summary>
    Unreadable
}

/// <summary>Estado de una credencial referenciada desde la base de datos (nunca incluye el secreto).</summary>
public enum DatabaseCredentialStatus
{
    /// <summary>No hay secreto configurado.</summary>
    NotConfigured,

    /// <summary>El secreto está disponible para su uso en memoria.</summary>
    Configured,

    /// <summary>El secreto existe pero no puede leerse ni descifrarse.</summary>
    Unreadable
}
