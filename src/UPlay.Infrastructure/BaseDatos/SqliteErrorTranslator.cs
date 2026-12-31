using Microsoft.Data.Sqlite;
using UPlay.Application.BaseDatos;

namespace UPlay.Infrastructure.BaseDatos;

/// <summary>
/// Traduce excepciones de SQLite y de E/S a problemas de dominio (plan.md §3 y §5.4). Nunca
/// expone códigos ni mensajes técnicos hacia la interfaz: esos datos son solo para el registro.
/// </summary>
public static class SqliteErrorTranslator
{
    private const int PrimaryCodeMask = 0xFF;

    /// <summary>Traduce una excepción de SQLite según su código primario.</summary>
    public static DatabaseProblem Translate(SqliteException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var primaryCode = exception.SqliteErrorCode & PrimaryCodeMask;
        return primaryCode switch
        {
            5 or 6 => DatabaseProblem.Locked,               // SQLITE_BUSY, SQLITE_LOCKED
            11 => DatabaseProblem.Corrupt,                   // SQLITE_CORRUPT
            26 => DatabaseProblem.UnknownFormat,             // SQLITE_NOTADB
            10 or 13 => DatabaseProblem.DiskFullOrIoError,   // SQLITE_IOERR, SQLITE_FULL
            3 or 8 or 14 => DatabaseProblem.AccessDenied,    // SQLITE_PERM, SQLITE_READONLY, SQLITE_CANTOPEN
            _ => DatabaseProblem.Unknown
        };
    }

    /// <summary>Traduce cualquier excepción de E/S o SQLite a un problema de dominio.</summary>
    public static DatabaseProblem Translate(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception switch
        {
            SqliteException sqliteException => Translate(sqliteException),
            UnauthorizedAccessException => DatabaseProblem.AccessDenied,
            IOException ioException when IsDiskFull(ioException) => DatabaseProblem.DiskFullOrIoError,
            IOException => DatabaseProblem.DiskFullOrIoError,
            _ => DatabaseProblem.Unknown
        };
    }

    /// <summary>Código de error SQLite primario, o <see langword="null"/> si la excepción no es de SQLite.</summary>
    public static int? GetPrimarySqliteCode(Exception exception) =>
        exception is SqliteException sqliteException ? sqliteException.SqliteErrorCode & PrimaryCodeMask : null;

    private static bool IsDiskFull(IOException exception)
    {
        // ERROR_DISK_FULL (112) y ERROR_HANDLE_DISK_FULL (39) en Windows.
        var win32 = exception.HResult & 0xFFFF;
        return win32 is 112 or 39;
    }
}
