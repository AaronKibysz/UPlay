using UPlay.Infrastructure.BaseDatos.Migrations;

namespace UPlay.Infrastructure.BaseDatos;

/// <summary>Entrada del catálogo de versiones de esquema (plan.md §5.2 y §5.5.3).</summary>
public sealed record DatabaseMigrationEntry(
    int Version,
    string MigrationId,
    string Name,
    Type MigrationType);

/// <summary>
/// Catálogo inyectable <c>versión → migración EF Core</c>. Producción v1 contiene solo
/// <c>1 → InitialBaseline</c>; las pruebas pueden construir catálogos con versiones adicionales.
/// </summary>
public sealed class DatabaseMigrationCatalog
{
    public DatabaseMigrationCatalog(IEnumerable<DatabaseMigrationEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var list = entries.OrderBy(entry => entry.Version).ToList();
        if (list.Count == 0)
        {
            throw new ArgumentException("El catálogo de migraciones no puede estar vacío.", nameof(entries));
        }

        var previous = 0;
        foreach (var entry in list)
        {
            if (entry.Version <= previous)
            {
                throw new ArgumentException(
                    $"Versiones de migración duplicadas o no crecientes: {entry.Version}.",
                    nameof(entries));
            }

            if (string.IsNullOrWhiteSpace(entry.MigrationId) || string.IsNullOrWhiteSpace(entry.Name))
            {
                throw new ArgumentException("Cada migración requiere identificador y nombre.", nameof(entries));
            }

            previous = entry.Version;
        }

        Entries = list.AsReadOnly();
    }

    /// <summary>Versión máxima del catálogo.</summary>
    public int CurrentVersion => Entries[^1].Version;

    /// <summary>Entradas ordenadas por versión ascendente.</summary>
    public IReadOnlyList<DatabaseMigrationEntry> Entries { get; }

    /// <summary>Catálogo de producción (solo línea base v1).</summary>
    public static DatabaseMigrationCatalog CreateProduction() =>
        new(
        [
            new DatabaseMigrationEntry(
                1,
                "20261230000000_InitialBaseline",
                "InitialBaseline",
                typeof(InitialBaseline))
        ]);

    /// <summary>Busca una versión concreta.</summary>
    public bool TryGet(int version, out DatabaseMigrationEntry entry)
    {
        foreach (var candidate in Entries)
        {
            if (candidate.Version == version)
            {
                entry = candidate;
                return true;
            }
        }

        entry = null!;
        return false;
    }

    /// <summary>Identificador de migración EF de una versión, o <see langword="null"/> si no existe.</summary>
    public string? GetMigrationId(int version) =>
        TryGet(version, out var entry) ? entry.MigrationId : null;

    /// <summary>
    /// Indica si existe una ruta de migración encadenada desde <paramref name="fromVersion"/>
    /// hasta <paramref name="toVersion"/> (ambas versiones incluidas en el catálogo y pasos
    /// consecutivos <c>v → v+1</c>).
    /// </summary>
    public bool HasMigrationPath(int fromVersion, int toVersion)
    {
        if (fromVersion < 0 || toVersion < 0 || toVersion < fromVersion)
        {
            return false;
        }

        if (fromVersion > 0 && !TryGet(fromVersion, out _))
        {
            return false;
        }

        if (toVersion > 0 && !TryGet(toVersion, out _))
        {
            return false;
        }

        for (var version = fromVersion + 1; version <= toVersion; version++)
        {
            if (!TryGet(version, out _))
            {
                return false;
            }
        }

        return true;
    }
}
