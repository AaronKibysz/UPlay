namespace UPlay.Application.Puertos;

/// <summary>Instancia única por cuenta de Windows (RF-10).</summary>
public interface IInstanceCoordinator : IDisposable
{
    /// <summary>Devuelve false si ya hay una primera instancia.</summary>
    bool TryBecomePrimary();
}
