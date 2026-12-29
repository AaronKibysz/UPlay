using CommunityToolkit.Mvvm.ComponentModel;
using UPlay.Application.Textos;

namespace UPlay.App.ViewModels;

/// <summary>
/// Navigation state for the main window (RF-01, RF-02, CA-09). Exposes the seven sections in
/// product order and the placeholder state of the selected section. Has no WinUI dependency.
/// </summary>
public sealed class NavigationViewModel : ObservableObject
{
    private NavigationSectionItem _selectedSection;

    public NavigationViewModel()
    {
        Sections = Array.AsReadOnly(
        [
            new NavigationSectionItem(NavigationSection.Home, UiText.Navigation.Home, "\uE80F", UiText.Placeholders.Home),
            new NavigationSectionItem(NavigationSection.Library, UiText.Navigation.Library, "\uE8F1", UiText.Placeholders.Library),
            new NavigationSectionItem(NavigationSection.Suggestions, UiText.Navigation.Suggestions, "\uE82F", UiText.Placeholders.Suggestions),
            new NavigationSectionItem(NavigationSection.Downloads, UiText.Navigation.Downloads, "\uE896", UiText.Placeholders.Downloads),
            new NavigationSectionItem(NavigationSection.Statistics, UiText.Navigation.Statistics, "\uE9D2", UiText.Placeholders.Statistics),
            new NavigationSectionItem(NavigationSection.Platforms, UiText.Navigation.Platforms, "\uE7FC", UiText.Placeholders.Platforms),
            new NavigationSectionItem(NavigationSection.Settings, UiText.Navigation.Settings, "\uE713", null)
        ]);
        _selectedSection = Sections[0];
    }

    public IReadOnlyList<NavigationSectionItem> Sections { get; }

    public NavigationSectionItem SelectedSection
    {
        get => _selectedSection;
        set
        {
            if (value is null || ReferenceEquals(_selectedSection, value))
            {
                return;
            }

            if (SetProperty(ref _selectedSection, value))
            {
                OnPropertyChanged(nameof(CurrentSection));
                OnPropertyChanged(nameof(CurrentTitle));
                OnPropertyChanged(nameof(CurrentPlaceholder));
                OnPropertyChanged(nameof(IsPlaceholderVisible));
                OnPropertyChanged(nameof(IsSettingsVisible));
            }
        }
    }

    public NavigationSection CurrentSection => SelectedSection.Section;

    public string CurrentTitle => SelectedSection.Label;

    public string? CurrentPlaceholder => SelectedSection.PlaceholderText;

    public bool IsPlaceholderVisible => SelectedSection.HasPlaceholder;

    public bool IsSettingsVisible => SelectedSection.IsSettings;

    /// <summary>Selects the section with the given identifier, if it exists.</summary>
    public void NavigateTo(NavigationSection section)
    {
        foreach (var item in Sections)
        {
            if (item.Section == section)
            {
                SelectedSection = item;
                return;
            }
        }
    }
}
