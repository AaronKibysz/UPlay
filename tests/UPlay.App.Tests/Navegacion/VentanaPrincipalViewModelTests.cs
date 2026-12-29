using System.ComponentModel;
using UPlay.App.ViewModels;
using UPlay.Application.Textos;
using Xunit;

namespace UPlay.App.Tests.Navegacion;

public sealed class VentanaPrincipalViewModelTests
{
    [Fact]
    public void Default_StartsLoadingAndShowsNoContent()
    {
        using var viewModel = new MainWindowViewModel();

        Assert.True(viewModel.IsLoading);
        Assert.False(viewModel.IsContentVisible);
        Assert.False(viewModel.IsPlaceholderVisible);
        Assert.False(viewModel.IsSettingsVisible);
        Assert.Equal(UiText.Product.Name, viewModel.ProductName);
        Assert.Equal(UiText.Startup.Loading, viewModel.LoadingText);
        Assert.Equal(UiText.Startup.SlowLoadNotice, viewModel.SlowLoadingNoticeText);
        Assert.Equal(UiText.Startup.LogWriteFailureBanner, viewModel.LogWriteFailureNoticeText);
        Assert.Equal(UiText.Startup.ConfigRestoredNotice, viewModel.ConfigRestoredNoticeText);
        Assert.False(viewModel.ShowSlowLoadingNotice);
        Assert.False(viewModel.ShowLogWriteFailureNotice);
        Assert.False(viewModel.ShowConfigRestoredNotice);
        Assert.False(viewModel.ShowReadOnlyNotice);
    }

    [Fact]
    public void FinishingLoad_ShowsSelectedPlaceholder()
    {
        using var viewModel = new MainWindowViewModel();

        viewModel.IsLoading = false;

        Assert.True(viewModel.IsContentVisible);
        Assert.True(viewModel.IsPlaceholderVisible);
        Assert.False(viewModel.IsSettingsVisible);
    }

    [Fact]
    public void SelectingSettings_WhileLoaded_ShowsSettingsInsteadOfPlaceholder()
    {
        using var viewModel = new MainWindowViewModel();
        viewModel.IsLoading = false;

        viewModel.Navigation.NavigateTo(NavigationSection.Settings);

        Assert.False(viewModel.IsPlaceholderVisible);
        Assert.True(viewModel.IsSettingsVisible);
    }

    [Fact]
    public void SelectingSettings_WhileLoading_KeepsContentHidden()
    {
        using var viewModel = new MainWindowViewModel();

        viewModel.Navigation.NavigateTo(NavigationSection.Settings);

        Assert.False(viewModel.IsPlaceholderVisible);
        Assert.False(viewModel.IsSettingsVisible);
    }

    [Fact]
    public void ChangingNavigation_RaisesDerivedVisibilityNotifications()
    {
        using var viewModel = new MainWindowViewModel();
        viewModel.IsLoading = false;
        var changed = new List<string?>();
        ((INotifyPropertyChanged)viewModel).PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        viewModel.Navigation.NavigateTo(NavigationSection.Library);

        Assert.Contains(nameof(MainWindowViewModel.IsPlaceholderVisible), changed);
        Assert.Contains(nameof(MainWindowViewModel.IsSettingsVisible), changed);
    }

    [Fact]
    public void Notices_CanBeShownAndReadOnlyTextIsStored()
    {
        using var viewModel = new MainWindowViewModel();

        viewModel.ShowSlowLoadingNotice = true;
        viewModel.ShowLogWriteFailureNotice = true;
        viewModel.ShowConfigRestoredNotice = true;
        viewModel.ShowReadOnlyNotice = true;
        viewModel.ReadOnlyNoticeText = string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            UiText.Startup.ReadOnlyBannerFormat,
            UiText.Startup.IncompleteBanner);

        Assert.True(viewModel.ShowSlowLoadingNotice);
        Assert.True(viewModel.ShowLogWriteFailureNotice);
        Assert.True(viewModel.ShowConfigRestoredNotice);
        Assert.True(viewModel.ShowReadOnlyNotice);
        Assert.Contains(UiText.Startup.IncompleteBanner, viewModel.ReadOnlyNoticeText, StringComparison.Ordinal);
    }
}
