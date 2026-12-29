namespace UPlay.Application.Puertos;

/// <summary>Ruta de la carpeta de datos (RF-03): %LOCALAPPDATA%\GAME HUB.</summary>
public interface IDataFolderLocator
{
    string Path { get; }
}
