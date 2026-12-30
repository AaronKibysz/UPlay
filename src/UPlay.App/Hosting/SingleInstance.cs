using Microsoft.Windows.AppLifecycle;
using UPlay.Application.Puertos;

namespace UPlay.App.Hosting;

/// <summary>
/// Coordinación de instancia única con Windows App SDK (RF-10, H-04, T-019).
/// La primera instancia registra una clave y escucha activaciones redirigidas; la segunda
/// redirige su activación y termina. Si la API de Windows App SDK falla se usa
/// <see cref="FallbackInstanceGuard"/> antes de crear servicios o ventana (CA-07).
/// </summary>
public static class SingleInstance
{
    private const string InstanceKey = "UPlay.GameHub.Main";
    private const int RedirectTimeoutMilliseconds = 5_000;
    private static readonly object Gate = new();
    private static Action? _activationHandler;
    private static int _pendingActivation;
    private static FallbackInstanceGuard? _fallbackSession;

    /// <summary>
    /// Devuelve <see langword="true"/> si esta es la primera instancia. Si ya existe otra,
    /// redirige la activación hacia ella y devuelve <see langword="false"/>.
    /// </summary>
    public static bool TryAcquireOrRedirect()
    {
        AppInstance keyInstance;
        AppActivationArguments activationArguments;
        try
        {
            activationArguments = AppInstance.GetCurrent().GetActivatedEventArgs();
            keyInstance = AppInstance.FindOrRegisterForKey(InstanceKey);
        }
        catch (Exception)
        {
            return TryStartFallback();
        }

        if (keyInstance.IsCurrent)
        {
            try
            {
                keyInstance.Activated += OnActivated;
            }
            catch (Exception)
            {
                // La instancia ya es la principal; no se abre una segunda ventana por esto.
            }

            return true;
        }

        try
        {
            RedirectActivation(keyInstance, activationArguments);
        }
        catch (Exception)
        {
            // La segunda instancia termina igualmente; nunca se abre una segunda ventana.
        }

        return false;
    }

    /// <summary>Coordinador del mutex de la alternativa si se usó <see cref="FallbackInstanceGuard"/>.</summary>
    public static IInstanceCoordinator? TakeFallbackCoordinator() => Volatile.Read(ref _fallbackSession)?.Coordinator;

    /// <summary>Detiene el hilo de activación de la alternativa al cerrar la aplicación.</summary>
    public static void ShutdownFallback()
    {
        var session = Interlocked.Exchange(ref _fallbackSession, null);
        session?.Dispose();
    }

    private static bool TryStartFallback()
    {
        try
        {
            var session = FallbackInstanceGuard.TryStart(InvokeActivationHandler);
            if (session is null)
            {
                // Segunda instancia: termina antes de crear AppServices, ventana o escribir datos.
                return false;
            }

            Volatile.Write(ref _fallbackSession, session);
            return true;
        }
        catch (Exception)
        {
            // Último recurso: el mutex de StartupService sigue comprobando la instancia única.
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
        InvokeActivationHandler();
    }

    private static void InvokeActivationHandler()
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
            var fallbackTask = Task.Run(() => Redirect(target, activationArguments));
            _ = fallbackTask.Wait(TimeSpan.FromMilliseconds(RedirectTimeoutMilliseconds));
            return;
        }

        Task? redirectTask = null;
        try
        {
            redirectTask = Task.Run(() =>
            {
                try
                {
                    Redirect(target, activationArguments);
                }
                finally
                {
                    _ = NativeMethods.SetEvent(eventHandle);
                }
            });

            _ = NativeMethods.CoWaitForMultipleObjects(
                NativeMethods.CoWaitDefault,
                RedirectTimeoutMilliseconds,
                1,
                [eventHandle],
                out _);
            if (!redirectTask.IsCompleted)
            {
                _ = redirectTask.Wait(TimeSpan.FromMilliseconds(500));
            }
        }
        finally
        {
            // El identificador solo se cierra cuando la tarea ya terminó: nunca se llama a
            // SetEvent sobre un identificador cerrado o reutilizado (M-07).
            if (redirectTask is null || redirectTask.IsCompleted)
            {
                _ = NativeMethods.CloseHandle(eventHandle);
            }
        }
    }

    private static void Redirect(AppInstance target, AppActivationArguments activationArguments)
    {
        try
        {
            target.RedirectActivationToAsync(activationArguments).AsTask().GetAwaiter().GetResult();
        }
        catch (Exception)
        {
            // La segunda instancia termina igualmente.
        }
    }
}
