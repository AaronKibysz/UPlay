namespace UPlay.Application.Puertos;

/// <summary>
/// Operaciones sobre la carpeta de datos que necesita la capa de aplicación (RF-03, RF-08,
/// plan.md §4). La implementa <c>UPlay.Infrastructure.Datos.DataFolderInitializer</c>.
/// </summary>
public interface IDataFolderInitializer
{
    /// <summary>Crea la carpeta y sus subcarpetas <c>logs\</c> y <c>tmp\</c> y comprueba su estado.</summary>
    DataFolderStatus Initialize();

    /// <summary>
    /// Comprueba el estado sin crear la carpeta ni subcarpetas. Si la carpeta existe, realiza la
    /// sonda de escritura en <c>.probe-gamehub</c> y la borra al terminar.
    /// </summary>
    DataFolderStatus Inspect();
}

/// <summary>Estado técnico de la carpeta de datos (RF-08): existencia, legibilidad y escritura.</summary>
public sealed record DataFolderStatus(
    bool Exists,
    bool IsReadable,
    bool IsWritable,
    string? FailureReason);
