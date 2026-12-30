using UPlay.Application.Configuracion;

namespace UPlay.Application.Puertos;

/// <summary>Lectura y escritura de la configuración (RF-04, RF-05). La escritura es atómica.</summary>
public interface IConfigStore
{
    Task<ConfigLoadResult> LoadAsync(CancellationToken ct);

    Task SaveAsync(AppConfig config, CancellationToken ct);

    /// <summary>
    /// Reads the configuration schema version without creating, backing up, restoring or
    /// modifying <c>config.json</c>. Returns <see langword="null"/> when the file is missing,
    /// unreadable, damaged or has an unknown schema version (RF-08, RF-09, CA-18).
    /// </summary>
    Task<int?> ReadSchemaVersionAsync(CancellationToken ct);
}
