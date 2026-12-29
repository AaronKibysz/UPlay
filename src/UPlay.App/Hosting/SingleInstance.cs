using Microsoft.Windows.AppLifecycle;

namespace UPlay.App.Hosting;

/// <summary>
/// Coordinación de instancia única con Windows App SDK (RF-10, H-04, T-019).
/// La primera instancia registra una clave y escucha activaciones redirigidas; la segunda
/// redirige su activación y termina.
/// </summary>
public static class SingleInstance
{
    private const string InstanceKey = "UPlay.GameHub.Main";
    private static readonly object Gate = new();
    private static Action? _activationHandler;
    private static int _pendingActivation;

    /// <summary>
    /// Devuelve <see langword="true"/> si esta es la primera instancia. Si ya existe otra,
    /// redirige la activación hacia ella y devuelve <see langword="false"/>.
    /// </summary>
    public static bool TryAcquireOrRedirect()
    {
        try
        {
            var activationArguments = AppInstance.GetCurrent().GetActivatedEventArgs();
            var keyInstance = AppInstance.FindOrRegisterForKey(InstanceKey);
            if (keyInstance.IsCurrent)
            {
                keyInstance.Activated += OnActivated;
                return true;
            }

            RedirectActivation(keyInstance, activationArguments);
            return false;
        }
        catch (Exception)
        {
            // Si la API de Windows App SDK no está disponible, el mutex de StartupService sigue
            // garantizando la instancia única; la app continúa como instancia principal.
            return true;
        }
    }

    /// <summary>Registra el manejador de la primera instancia para activaciones redirigidas.</summary>
    public static void RegisterActivationHandler(Action handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        bool pending;
        lock (Gate)
        {
            _activationHandler = handler;
            pending = Interlocked.Exchange(ref _pendingActivation, 0) == 1;
        }

        if (pending)
        {
            handler();
        }
    }

    private static void OnActivated(object? sender, AppActivationArguments args)
    {
        Action? handler;
        lock (Gate)
        {
            handler = _activationHandler;
            if (handler is null)
            {
                Interlocked.Exchange(ref _pendingActivation, 1);
                return;
            }
        }

        handler();
    }

    private static void RedirectActivation(AppInstance target, AppActivationArguments activationArguments)
    {
        _ = NativeMethods.AllowSetForegroundWindow((uint)target.ProcessId);

        var eventHandle = NativeMethods.CreateEvent(IntPtr.Zero, manualReset: true, initialState: false, name: null);
        if (eventHandle == IntPtr.Zero)
        {
            try
            {
                target.RedirectActivationToAsync(activationArguments).AsTask().GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                // La segunda instancia termina igualmente.
            }

            return;
        }

        try
        {
            Task.Run(() =>
            {
                try
                {
                    target.RedirectActivationToAsync(activationArguments).AsTask().GetAwaiter().GetResult();
                }
                catch (Exception)
                {
                    // La segunda instancia termina igualmente.
                }
                finally
                {
                    _ = NativeMethods.SetEvent(eventHandle);
                }
            });

            _ = NativeMethods.CoWaitForMultipleObjects(
                NativeMethods.CoWaitDefault,
                NativeMethods.Infinite,
                1,
                [eventHandle],
                out _);
        }
        finally
        {
            _ = NativeMethods.CloseHandle(eventHandle);
        }
    }
}
