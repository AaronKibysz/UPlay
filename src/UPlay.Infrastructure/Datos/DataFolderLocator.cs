using UPlay.Application.Puertos;

namespace UPlay.Infrastructure.Datos;

/// <summary>Ruta de la carpeta de datos: %LOCALAPPDATA%\GAME HUB (plan.md, sección 5.1).</summary>
public sealed class DataFolderLocator : IDataFolderLocator
{
    public const string FolderName = "GAME HUB";

    public DataFolderLocator()
        : this(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))
    {
    }

    public DataFolderLocator(string localApplicationDataPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(localApplicationDataPath);

        Path = System.IO.Path.Combine(localApplicationDataPath, FolderName);
    }

    public string Path { get; }
}
