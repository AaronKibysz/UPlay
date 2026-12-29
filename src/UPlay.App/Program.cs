using Microsoft.UI.Dispatching;
using UPlay.App.Hosting;
using UPlay.Application.Textos;

namespace UPlay.App;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (!WindowsCompatibility.IsCurrentOsSupported(out _))
        {
            _ = NativeMethods.MessageBox(
                IntPtr.Zero,
                UiText.Startup.UnsupportedWindows,
                UiText.Product.Name,
                NativeMethods.MessageBoxOk | NativeMethods.MessageBoxIconWarning);
            return 1;
        }

        WinRT.ComWrappersSupport.InitializeComWrappers();
        if (!SingleInstance.TryAcquireOrRedirect())
        {
            // La instancia principal registra SECOND_INSTANCE al recibir la activación redirigida.
            return 0;
        }

        Microsoft.UI.Xaml.Application.Start(_ =>
        {
            var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            new App();
        });
        return 0;
    }
}
