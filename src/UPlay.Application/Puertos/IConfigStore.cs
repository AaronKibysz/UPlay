using UPlay.Application.Configuracion;

namespace UPlay.Application.Puertos;

/// <summary>Lectura y escritura de la configuración (RF-04, RF-05). La escritura es atómica.</summary>
public interface IConfigStore
{
    Task<ConfigLoadResult> LoadAsync(CancellationToken ct);

    Task SaveAsync(AppConfig config, CancellationToken ct);
}
