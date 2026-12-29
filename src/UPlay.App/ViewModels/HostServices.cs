namespace UPlay.App.ViewModels;

/// <summary>Host operations needed by the Settings page, abstracted for unit tests.</summary>
public interface IShellService
{
    bool OpenFolder(string folderPath);
}

/// <summary>Folder picker used by the diagnostics export flow, abstracted for unit tests.</summary>
public interface IFolderPicker
{
    Task<string?> PickFolderAsync();
}
