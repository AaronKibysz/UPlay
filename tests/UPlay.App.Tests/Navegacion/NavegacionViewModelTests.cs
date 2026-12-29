using System.ComponentModel;
using UPlay.App.ViewModels;
using UPlay.Application.Textos;
using Xunit;

namespace UPlay.App.Tests.Navegacion;

public sealed class NavegacionViewModelTests
{
    [Fact]
    public void Sections_ExposeSevenSectionsInProductOrder()
    {
        var viewModel = new NavigationViewModel();

        Assert.Equal(
            [
                NavigationSection.Home,
                NavigationSection.Library,
                NavigationSection.Suggestions,
                NavigationSection.Downloads,
                NavigationSection.Statistics,
                NavigationSection.Platforms,
                NavigationSection.Settings
            ],
            viewModel.Sections.Select(section => section.Section));
    }

    [Fact]
    public void Sections_UseUiTextLabels()
    {
        var viewModel = new NavigationViewModel();

        Assert.Equal(
            [
                UiText.Navigation.Home,
                UiText.Navigation.Library,
                UiText.Navigation.Suggestions,
                UiText.Navigation.Downloads,
                UiText.Navigation.Statistics,
                UiText.Navigation.Platforms,
                UiText.Navigation.Settings
            ],
            viewModel.Sections.Select(section => section.Label));
    }

    [Fact]
    public void DefaultSelection_IsHome()
    {
        var viewModel = new NavigationViewModel();

        Assert.Equal(NavigationSection.Home, viewModel.CurrentSection);
        Assert.Equal(UiText.Navigation.Home, viewModel.CurrentTitle);
        Assert.Equal(UiText.Placeholders.Home, viewModel.CurrentPlaceholder);
        Assert.True(viewModel.IsPlaceholderVisible);
        Assert.False(viewModel.IsSettingsVisible);
    }

    [Fact]
    public void PlaceholderSections_AreSixAndHaveExplanatoryText()
    {
        var viewModel = new NavigationViewModel();

        var placeholders = viewModel.Sections.Where(section => section.HasPlaceholder).ToList();

        Assert.Equal(6, placeholders.Count);
        Assert.DoesNotContain(placeholders, section => section.Section == NavigationSection.Settings);
        Assert.All(placeholders, section => Assert.False(string.IsNullOrWhiteSpace(section.PlaceholderText)));
        Assert.Equal(
            [
                UiText.Placeholders.Home,
                UiText.Placeholders.Library,
                UiText.Placeholders.Suggestions,
                UiText.Placeholders.Downloads,
                UiText.Placeholders.Statistics,
                UiText.Placeholders.Platforms
            ],
            placeholders.Select(section => section.PlaceholderText));
    }

    [Fact]
    public void NavigateTo_ChangesSelectionAndRaisesNotifications()
    {
        var viewModel = new NavigationViewModel();
        var changed = new List<string?>();
        ((INotifyPropertyChanged)viewModel).PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        viewModel.NavigateTo(NavigationSection.Settings);

        Assert.Equal(NavigationSection.Settings, viewModel.CurrentSection);
        Assert.Equal(UiText.Navigation.Settings, viewModel.CurrentTitle);
        Assert.Null(viewModel.CurrentPlaceholder);
        Assert.False(viewModel.IsPlaceholderVisible);
        Assert.True(viewModel.IsSettingsVisible);
        Assert.Contains(nameof(NavigationViewModel.SelectedSection), changed);
        Assert.Contains(nameof(NavigationViewModel.CurrentSection), changed);
        Assert.Contains(nameof(NavigationViewModel.CurrentTitle), changed);
        Assert.Contains(nameof(NavigationViewModel.IsPlaceholderVisible), changed);
        Assert.Contains(nameof(NavigationViewModel.IsSettingsVisible), changed);
    }

    [Fact]
    public void NavigateTo_EverySection_SelectsThatSection()
    {
        var viewModel = new NavigationViewModel();

        foreach (var item in viewModel.Sections)
        {
            viewModel.NavigateTo(item.Section);
            Assert.Same(item, viewModel.SelectedSection);
        }
    }

    [Fact]
    public void SelectingSameSection_DoesNotRaiseNotifications()
    {
        var viewModel = new NavigationViewModel();
        var changed = new List<string?>();
        ((INotifyPropertyChanged)viewModel).PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        viewModel.SelectedSection = viewModel.Sections[0];

        Assert.Empty(changed);
    }
}
