using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using UPlay.Infrastructure.Instancia;

namespace UPlay.App.Hosting;

/// <summary>
/// Alternativa de instancia única cuando la API de Windows App SDK no está disponible
/// (RF-10, CA-07). Usa el mutex de <see cref="MutexInstanceCoordinator"/> y un evento con
/// nombre para pedir a la instancia principal que restaure su ventana. La segunda instancia
/// termina antes de crear servicios o ventana y nunca escribe en la carpeta de datos.
/// </summary>
public sealed class FallbackInstanceGuard : IDisposable
{
    private const string EventNamePrefix = "Local\\UPlay.GameHub.Activate.";

    private readonly MutexInstanceCoordinator _coordinator;
    private readonly EventWaitHandle _activationEvent;
    private readonly Thread _listenerThread;
    private int _disposed;

    private FallbackInstanceGuard(
        MutexInstanceCoordinator coordinator,
        EventWaitHandle activationEvent,
        Action activationHandler)
    {
        _coordinator = coordinator;
        _activationEvent = activationEvent;
        _listenerThread = new Thread(() => Listen(activationHandler))
        {
            IsBackground = true,
            Name = nameof(FallbackInstanceGuard)
        };
        _listenerThread.Start();
    }

    /// <summary>Mutex adquirido por la instancia principal; se comparte con el arranque.</summary>
    public MutexInstanceCoordinator Coordinator => _coordinator;

    /// <summary>
    /// Devuelve una sesión si esta es la primera instancia. Si ya hay otra, señala el evento
    /// de activación para que la principal recupere el foco y devuelve <see langword="null"/>.
    /// </summary>
    public static FallbackInstanceGuard? TryStart(Action activationHandler, string? eventName = null)
    {
        ArgumentNullException.ThrowIfNull(activationHandler);

        var resolvedEventName = eventName ?? CreateDefaultEventName();
        var activationEvent = new EventWaitHandle(
            initialState: false,
            EventResetMode.AutoReset,
            resolvedEventName,
            out _);
        var coordinator = new MutexInstanceCoordinator();
        try
        {
            if (!coordinator.TryBecomePrimary())
            {
                try
                {
                    _ = activationEvent.Set();
                }
                catch (Exception)
                {
                    // La segunda instancia termina igualmente.
                }

                coordinator.Dispose();
                activationEvent.Dispose();
                return null;
            }

            return new FallbackInstanceGuard(coordinator, activationEvent, activationHandler);
        }
        catch (Exception)
        {
            coordinator.Dispose();
            activationEvent.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        try
        {
            _ = _activationEvent.Set();
        }
        catch (Exception)
        {
            // El evento puede estar ya cerrado; el hilo termina por el indicador de cierre.
        }

        _ = _listenerThread.Join(TimeSpan.FromSeconds(1));
        _activationEvent.Dispose();
        _coordinator.Dispose();
    }

    private static string CreateDefaultEventName()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var sid = identity.User?.Value ?? Environment.UserName;
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sid))).ToLowerInvariant();
            return EventNamePrefix + hash;
        }
        catch (Exception)
        {
            return EventNamePrefix;
        }
    }

    private void Listen(Action activationHandler)
    {
        while (Volatile.Read(ref _disposed) == 0)
        {
            try
            {
                if (!_activationEvent.WaitOne(TimeSpan.FromMilliseconds(200)))
                {
                    continue;
                }
            }
            catch (Exception)
            {
                return;
            }

            if (Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            try
            {
                activationHandler();
            }
            catch (Exception)
            {
                // Un fallo del manejador no debe terminar el hilo de activación.
            }
        }
    }
}
