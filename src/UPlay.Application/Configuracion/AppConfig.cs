using System.Text.Json.Nodes;

namespace UPlay.Application.Configuracion;

/// <summary>
/// Modelo de <c>config.json</c> (RF-04, A-02). <see cref="Settings"/> está reservado para ajustes de otras specs
/// y en SPEC-001 queda vacío. Las propiedades raíz desconocidas las gestiona el almacén, no este modelo.
/// </summary>
public sealed record AppConfig(int SchemaVersion, JsonObject Settings)
{
    public const int CurrentSchemaVersion = 1;

    /// <summary>Configuración predeterminada: versión de esquema 1 y <see cref="Settings"/> vacío.</summary>
    public AppConfig() : this(CurrentSchemaVersion, new JsonObject())
    {
    }
}
