using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using UPlay.Application.Textos;

namespace UPlay.App.ViewModels;

/// <summary>
/// Root ViewModel of the main window: navigation state (RF-01), loading state (CU-02) and
/// top-bar notices (RF-05, RF-06, spec §10). Keeps no WinUI dependency so it can be unit tested.
/// </summary>
public sealed class MainWindowViewModel : ObservableObject, IDisposable
{
    private bool _isLoading = true;
    private bool _showSlowLoadingNotice;
    private bool _showLogWriteFailureNotice;
    private bool _showConfigRestoredNotice;
    private bool _showReadOnlyNotice;
    private string _readOnlyNoticeText = string.Empty;
    private bool _disposed;

    public MainWindowViewModel()
        : this(new NavigationViewModel())
    {
    }

    public MainWindowViewModel(NavigationViewModel navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);

        Navigation = navigation;
        Navigation.PropertyChanged += OnNavigationPropertyChanged;
    }

    public NavigationViewModel Navigation { get; }

    public string ProductName => UiText.Product.Name;

    public string LoadingText => UiText.Startup.Loading;

    public string SlowLoadingNoticeText => UiText.Startup.SlowLoadNotice;

    public string LogWriteFailureNoticeText => UiText.Startup.LogWriteFailureBanner;

    public string ConfigRestoredNoticeText => UiText.Startup.ConfigRestoredNotice;

    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (SetProperty(ref _isLoading, value))
            {
                OnPropertyChanged(nameof(IsContentVisible));
                OnPropertyChanged(nameof(IsPlaceholderVisible));
                OnPropertyChanged(nameof(IsSettingsVisible));
            }
        }
    }

    public bool IsContentVisible => !IsLoading;

    public bool IsPlaceholderVisible => !IsLoading && Navigation.IsPlaceholderVisible;

    public bool IsSettingsVisible => !IsLoading && Navigation.IsSettingsVisible;

    public bool ShowSlowLoadingNotice
    {
        get => _showSlowLoadingNotice;
        set => SetProperty(ref _showSlowLoadingNotice, value);
    }

    public bool ShowLogWriteFailureNotice
    {
        get => _showLogWriteFailureNotice;
        set => SetProperty(ref _showLogWriteFailureNotice, value);
    }

    public bool ShowConfigRestoredNotice
    {
        get => _showConfigRestoredNotice;
        set => SetProperty(ref _showConfigRestoredNotice, value);
    }

    public bool ShowReadOnlyNotice
    {
        get => _showReadOnlyNotice;
        set => SetProperty(ref _showReadOnlyNotice, value);
    }

    public string ReadOnlyNoticeText
    {
        get => _readOnlyNoticeText;
        set => SetProperty(ref _readOnlyNoticeText, value);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Navigation.PropertyChanged -= OnNavigationPropertyChanged;
    }

    private void OnNavigationPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        OnPropertyChanged(nameof(IsPlaceholderVisible));
        OnPropertyChanged(nameof(IsSettingsVisible));
    }
}
