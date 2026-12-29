using Microsoft.UI.Xaml;
using Microsoft.Windows.Storage.Pickers;
using UPlay.App.ViewModels;
using UPlay.Application.Textos;

namespace UPlay.App.Hosting;

/// <summary>Selector de carpeta de Windows App SDK 2.x para el destino de diagnósticos (CU-03).</summary>
public sealed class WinUiFolderPicker : IFolderPicker
{
    private readonly Window _window;

    public WinUiFolderPicker(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        _window = window;
    }

    public async Task<string?> PickFolderAsync()
    {
        var picker = new FolderPicker(_window.AppWindow.Id)
        {
            Title = UiText.Settings.ChooseDestinationTitle
        };

        var result = await picker.PickSingleFolderAsync();
        return result?.Path;
    }
}
