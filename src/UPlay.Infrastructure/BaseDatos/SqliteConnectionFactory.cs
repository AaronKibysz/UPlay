using Microsoft.Data.Sqlite;

namespace UPlay.Infrastructure.BaseDatos;

/// <summary>
/// Fábrica de conexiones y comandos SQLite con los parámetros fijos de plan.md §5.1, §5.4 y §5.6:
/// <c>Default Timeout=5</c>, <c>Pooling=False</c>, <c>Foreign Keys=True</c> y modo explícito.
/// </summary>
public sealed class SqliteConnectionFactory
{
    /// <summary>Espera máxima de bloqueo y de comandos.</summary>
    public static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(DatabaseConstants.DefaultTimeoutSeconds);

    /// <summary>Construye la cadena de conexión con los parámetros fijos del plan.</summary>
    public static string BuildConnectionString(string databasePath, SqliteOpenMode mode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = mode,
            Pooling = false,
            ForeignKeys = true,
            DefaultTimeout = DatabaseConstants.DefaultTimeoutSeconds
        };

        return builder.ToString();
    }

    /// <summary>Crea una conexión en modo <see cref="SqliteOpenMode.ReadWrite"/>.</summary>
    public SqliteConnection CreateReadWrite(string databasePath) =>
        new(BuildConnectionString(databasePath, SqliteOpenMode.ReadWrite));

    /// <summary>Crea una conexión en modo <see cref="SqliteOpenMode.ReadWriteCreate"/>.</summary>
    public SqliteConnection CreateReadWriteCreate(string databasePath) =>
        new(BuildConnectionString(databasePath, SqliteOpenMode.ReadWriteCreate));

    /// <summary>Crea una conexión en modo <see cref="SqliteOpenMode.ReadOnly"/>.</summary>
    public SqliteConnection CreateReadOnly(string databasePath) =>
        new(BuildConnectionString(databasePath, SqliteOpenMode.ReadOnly));

    /// <summary>Crea un comando con el tiempo máximo de 5 s y la transacción indicada.</summary>
    public static SqliteCommand CreateCommand(
        SqliteConnection connection,
        string sql,
        SqliteTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = DatabaseConstants.DefaultTimeoutSeconds;
        command.Transaction = transaction;
        return command;
    }

    /// <summary>
    /// Crea un <see cref="CancellationTokenSource"/> con el límite de 5 s enlazado al token
    /// recibido. El llamador debe liberarlo.
    /// </summary>
    public static CancellationTokenSource CreateOperationCancellation(CancellationToken ct)
    {
        var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(OperationTimeout);
        return timeout;
    }
}
