using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UPlay.App.ViewModels;

namespace UPlay.App.Vistas;

public sealed partial class SettingsPage : UserControl
{
    public SettingsPage(SettingsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        InitializeComponent();
    }

    public SettingsViewModel ViewModel { get; }

    public Visibility VisibleWhen(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    public InfoBarSeverity ToSeverity(SettingsStatusKind kind) => kind switch
    {
        SettingsStatusKind.Success => InfoBarSeverity.Success,
        SettingsStatusKind.Error => InfoBarSeverity.Error,
        _ => InfoBarSeverity.Informational
    };
}
