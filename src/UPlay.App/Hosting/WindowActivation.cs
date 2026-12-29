using Microsoft.UI.Xaml;
using UPlay.App.Hosting;
using Windows.Graphics;

namespace UPlay.App.Hosting;

/// <summary>Restaura, activa y trae al primer plano la ventana principal (RF-10, H-04).</summary>
public static class WindowActivation
{
    public static void RestoreAndFocus(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (window.AppWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter
            && presenter.State == Microsoft.UI.Windowing.OverlappedPresenterState.Minimized)
        {
            presenter.Restore();
        }

        window.Activate();
        var windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        if (windowHandle != IntPtr.Zero)
        {
            _ = NativeMethods.SetForegroundWindow(windowHandle);
        }
    }

    public static void ResizeInitial(Window window, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.AppWindow.Resize(new SizeInt32(width, height));
    }
}
