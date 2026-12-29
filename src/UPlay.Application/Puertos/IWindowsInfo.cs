namespace UPlay.Application.Puertos;

/// <summary>Versión de Windows para el paquete de diagnósticos (RF-08). Solo lectura.</summary>
public interface IWindowsInfo
{
    string DisplayVersion { get; }

    string Build { get; }
}
