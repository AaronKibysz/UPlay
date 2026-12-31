namespace UPlay.Application.BaseDatos;

/// <summary>
/// Sesión abierta de la base de datos local; única vía de acceso para los módulos futuros
/// (RF-10, RF-11, RF-14, RF-18; plan.md §4.2). No expone EF Core ni SQLite.
/// </summary>
public interface IDatabaseSession : IAsyncDisposable
{
    /// <summary>Información de la sesión (modo, versión de esquema, si se creó en este arranque).</summary>
    DatabaseSessionInfo Info { get; }

    /// <summary><see langword="false"/> en solo lectura y tras un fallo de integridad.</summary>
    bool WritesAllowed { get; }

    /// <summary><see cref="DatabaseProblem.None"/> mientras la sesión es sana.</summary>
    DatabaseProblem Health { get; }

    /// <summary>Se eleva una sola vez cuando se detecta un fallo de integridad en ejecución (RF-18).</summary>
    event Action<DatabaseIntegrityFailure>? IntegrityFailureDetected;

    /// <summary>
    /// Devuelve un ámbito de escritura exclusiva; espera hasta 5 s y falla con
    /// <see cref="DatabaseProblem.Locked"/>. Tras <see cref="DatabaseProblem.IntegrityFailureDuringUse"/>
    /// rechaza la escritura sin tocar el archivo.
    /// </summary>
    Task<IDatabaseWriteScope> AcquireWriteAsync(CancellationToken ct);

    /// <summary>
    /// Ejecuta <c>PRAGMA integrity_check</c>; si falla, marca la sesión como no escribible.
    /// Devuelve <see langword="true"/> si la base está íntegra.
    /// </summary>
    Task<bool> VerifyIntegrityAsync(CancellationToken ct);
}

/// <summary>Ámbito de escritura exclusiva; la transacción se confirma al liberar sin error.</summary>
public interface IDatabaseWriteScope : IAsyncDisposable
{
    /// <summary>Conexión de la transacción activa.</summary>
    IDatabaseConnection Connection { get; }
}

/// <summary>Abstracción mínima para ejecutar comandos y transacciones sin exponer EF Core ni SQLite.</summary>
public interface IDatabaseConnection
{
    /// <summary>Ejecuta una instrucción y devuelve el número de filas afectadas.</summary>
    Task<int> ExecuteAsync(string sql, IReadOnlyDictionary<string, object?> parameters, CancellationToken ct);

    /// <summary>Ejecuta una consulta y devuelve las filas como diccionarios columna-valor.</summary>
    Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> QueryAsync(
        string sql,
        IReadOnlyDictionary<string, object?> parameters,
        CancellationToken ct);

    /// <summary>Inicia una transacción; se confirma al liberar el ámbito sin error.</summary>
    Task<IAsyncDisposable> BeginTransactionAsync(CancellationToken ct);
}
