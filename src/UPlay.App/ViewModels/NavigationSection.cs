namespace UPlay.App.ViewModels;

/// <summary>The seven top-level sections of GAME HUB (RF-01).</summary>
public enum NavigationSection
{
    Home,
    Library,
    Suggestions,
    Downloads,
    Statistics,
    Platforms,
    Settings
}

/// <summary>Navigation entry shown in the sidebar. Its label comes from UiText (RF-13).</summary>
public sealed record NavigationSectionItem(
    NavigationSection Section,
    string Label,
    string Glyph,
    string? PlaceholderText)
{
    public bool HasPlaceholder => PlaceholderText is not null;

    public bool IsSettings => Section == NavigationSection.Settings;
}
