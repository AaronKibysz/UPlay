using System.Globalization;
using System.Security.Cryptography;

namespace UPlay.Infrastructure.BaseDatos;

/// <summary>
/// Constantes de nombres, rutas relativas, formato y versión de la base de datos local
/// (plan.md §5.1 y §5.2).
/// </summary>
public static class DatabaseConstants
{
    /// <summary>Identificador de aplicación SQLite <c>GHUB</c> (<c>0x47485542</c>).</summary>
    public const int ApplicationId = 0x47485542;

    /// <summary>Versión de esquema actual de producción.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>Espera máxima de bloqueo y de comandos, en segundos.</summary>
    public const int DefaultTimeoutSeconds = 5;

    /// <summary>Nombre fijo del archivo de base de datos.</summary>
    public const string DatabaseFileName = "gamehub.db";

    /// <summary>Carpeta de copias previas a migración.</summary>
    public const string BackupsFolderName = "backups";

    /// <summary>Subcarpeta de archivos dañados preservados.</summary>
    public const string DamagedFolderName = "damaged";

    /// <summary>Carpeta de archivos temporales (SPEC-001).</summary>
    public const string TmpFolderName = "tmp";

    /// <summary>Ruta relativa de la carpeta de copias.</summary>
    public const string BackupsRelativePath = "backups";

    /// <summary>Ruta relativa de la carpeta de archivos dañados.</summary>
    public const string DamagedRelativePath = @"backups\damaged";

    /// <summary>Ruta relativa de la carpeta temporal.</summary>
    public const string TmpRelativePath = "tmp";

    /// <summary>Formato de nombre de copia previa: desde, hasta, marca UTC y nonce.</summary>
    public const string BackupNameFormat = "pre-migration-v{0}-to-v{1}-{2}-{3}.db";

    /// <summary>Expresión regular estricta para nombres válidos de copia previa.</summary>
    public const string BackupNameRegex =
        @"^pre-migration-v(?<from>\d+)-to-v(?<to>\d+)-(?<utc>\d{8}T\d{6}\d{3}Z)-(?<nonce>[0-9a-f]{8})\.db$";

    /// <summary>Formato de nombre de archivo dañado preservado.</summary>
    public const string DamagedNameFormat = "damaged-{0}-{1}.db";

    /// <summary>Expresión regular estricta para nombres válidos de archivo dañado.</summary>
    public const string DamagedNameRegex =
        @"^damaged-(?<utc>\d{8}T\d{6}\d{3}Z)-(?<nonce>[0-9a-f]{8})\.db$";

    /// <summary>Formato del staging de restauración en <c>tmp\</c>.</summary>
    public const string RestoreStagingFormat = "restore-{0}.db";

    /// <summary>Formato del staging de creación nueva en <c>tmp\</c>.</summary>
    public const string CreateStagingFormat = "create-{0}.db";

    /// <summary>Marca UTC con milisegundos para nombres de archivo.</summary>
    public static string FormatTimestamp(DateTimeOffset utc) =>
        utc.UtcDateTime.ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture);

    /// <summary>Nonce aleatorio de 8 caracteres hexadecimales en minúsculas.</summary>
    public static string CreateNonce() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();

    /// <summary>Construye el nombre de una copia previa a migración.</summary>
    public static string BuildBackupFileName(int fromVersion, int toVersion, DateTimeOffset utc, string nonce) =>
        string.Format(
            CultureInfo.InvariantCulture,
            BackupNameFormat,
            fromVersion,
            toVersion,
            FormatTimestamp(utc),
            nonce);

    /// <summary>Construye el nombre de un archivo dañado preservado.</summary>
    public static string BuildDamagedFileName(DateTimeOffset utc, string nonce) =>
        string.Format(CultureInfo.InvariantCulture, DamagedNameFormat, FormatTimestamp(utc), nonce);

    /// <summary>Construye el nombre relativo de un staging de restauración.</summary>
    public static string BuildRestoreStagingRelativePath(Guid id) =>
        TmpRelativePath + @"\" + string.Format(CultureInfo.InvariantCulture, RestoreStagingFormat, id.ToString("N"));

    /// <summary>Construye el nombre relativo de un staging de creación nueva.</summary>
    public static string BuildCreateStagingRelativePath(Guid id) =>
        TmpRelativePath + @"\" + string.Format(CultureInfo.InvariantCulture, CreateStagingFormat, id.ToString("N"));
}
