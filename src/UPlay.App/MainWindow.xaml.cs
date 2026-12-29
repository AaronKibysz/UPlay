using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UPlay.App.ViewModels;
using UPlay.Application.Textos;

namespace UPlay.App;

public sealed partial class MainWindow : Window
{
    private bool _syncingSelection;

    public MainWindow(MainWindowViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        Title = UiText.Product.Name;
        InitializeComponent();
        Navigation.Loaded += OnNavigationLoaded;
    }

    public MainWindowViewModel ViewModel { get; }

    public Visibility VisibleWhen(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

    public void AttachSettingsPage(SettingsViewModel settingsViewModel)
    {
        ArgumentNullException.ThrowIfNull(settingsViewModel);
        SettingsHost.Content = new Vistas.SettingsPage(settingsViewModel);
    }

    private void OnNavigationLoaded(object sender, RoutedEventArgs e)
    {
        if (Navigation.SelectedItem is null && !_syncingSelection)
        {
            _syncingSelection = true;
            try
            {
                Navigation.SelectedItem = ViewModel.Navigation.SelectedSection;
            }
            finally
            {
                _syncingSelection = false;
            }
        }
    }

    private void OnNavigationSelectionChanged(
        NavigationView sender,
        NavigationViewSelectionChangedEventArgs args)
    {
        if (_syncingSelection)
        {
            return;
        }

        var section = args.SelectedItem switch
        {
            NavigationSectionItem item => item,
            NavigationViewItem container when container.DataContext is NavigationSectionItem item => item,
            _ => null
        };

        if (section is not null)
        {
            ViewModel.Navigation.SelectedSection = section;
        }
    }
}
