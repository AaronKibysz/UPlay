using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UPlay.Application;
using UPlay.Application.Puertos;
using UPlay.Application.Textos;
using UPlay.Infrastructure.Datos;

namespace UPlay.App.ViewModels;

public enum SettingsStatusKind
{
    None,
    Success,
    Error
}

/// <summary>
/// Configuración page state (RF-12, RF-14, RF-08, CU-03, CA-11, CA-20).
/// Version, folder open and diagnostics export actions; no WinUI dependency.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IDataFolderLocator _dataFolderLocator;
    private readonly IDiagnosticsExporter _diagnosticsExporter;
    private readonly IShellService _shellService;
    private readonly IFolderPicker _folderPicker;
    private readonly string _logsFolderPath;
    private bool _isBusy;
    private bool _isStatusOpen;
    private string _statusMessage = string.Empty;
    private SettingsStatusKind _statusKind = SettingsStatusKind.None;

    public SettingsViewModel(
        IDataFolderLocator dataFolderLocator,
        IDiagnosticsExporter diagnosticsExporter,
        IShellService shellService,
        IFolderPicker folderPicker)
    {
        ArgumentNullException.ThrowIfNull(dataFolderLocator);
        ArgumentNullException.ThrowIfNull(diagnosticsExporter);
        ArgumentNullException.ThrowIfNull(shellService);
        ArgumentNullException.ThrowIfNull(folderPicker);

        _dataFolderLocator = dataFolderLocator;
        _diagnosticsExporter = diagnosticsExporter;
        _shellService = shellService;
        _folderPicker = folderPicker;
        _logsFolderPath = Path.Combine(dataFolderLocator.Path, DataFolderInitializer.LogsFolderName);
    }

    public string ProductName => UiText.Product.Name;

    public string VersionLabel => UiText.Settings.VersionLabel;

    public string Version => AppInfo.Version;

    public string OpenDataFolderText => UiText.Settings.OpenDataFolder;

    public string OpenLogsFolderText => UiText.Settings.OpenLogsFolder;

    public string ExportDiagnosticsText => UiText.Diagnostics.Action;

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OpenDataFolderCommand.NotifyCanExecuteChanged();
                OpenLogsFolderCommand.NotifyCanExecuteChanged();
                ExportDiagnosticsCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public SettingsStatusKind StatusKind
    {
        get => _statusKind;
        private set => SetProperty(ref _statusKind, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsStatusOpen
    {
        get => _isStatusOpen;
        private set => SetProperty(ref _isStatusOpen, value);
    }

    [RelayCommand(CanExecute = nameof(CanRunActions))]
    private void OpenDataFolder()
    {
        if (!Directory.Exists(_dataFolderLocator.Path))
        {
            SetStatus(SettingsStatusKind.Error, UiText.Settings.DataFolderMissing);
            return;
        }

        if (!_shellService.OpenFolder(_dataFolderLocator.Path))
        {
            SetStatus(SettingsStatusKind.Error, UiText.Settings.ExplorerOpenFailed);
            return;
        }

        ClearStatus();
    }

    [RelayCommand(CanExecute = nameof(CanRunActions))]
    private void OpenLogsFolder()
    {
        if (!Directory.Exists(_logsFolderPath))
        {
            SetStatus(SettingsStatusKind.Error, UiText.Settings.LogsFolderMissing);
            return;
        }

        if (!_shellService.OpenFolder(_logsFolderPath))
        {
            SetStatus(SettingsStatusKind.Error, UiText.Settings.ExplorerOpenFailed);
            return;
        }

        ClearStatus();
    }

    [RelayCommand(CanExecute = nameof(CanRunActions))]
    private async Task ExportDiagnosticsAsync()
    {
        string? destination;
        try
        {
            destination = await _folderPicker.PickFolderAsync();
        }
        catch (Exception)
        {
            SetStatus(SettingsStatusKind.Error, UiText.Settings.FolderPickerFailed);
            return;
        }

        if (string.IsNullOrWhiteSpace(destination))
        {
            return;
        }

        if (DiagnosticsDestinationGuard.IsSameOrInside(destination, _dataFolderLocator.Path))
        {
            SetStatus(SettingsStatusKind.Error, UiText.Diagnostics.DataFolderRejected);
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _diagnosticsExporter.ExportAsync(destination, CancellationToken.None);
            if (result.Succeeded && result.PackagePath is not null)
            {
                SetStatus(
                    SettingsStatusKind.Success,
                    string.Format(
                        CultureInfo.InvariantCulture,
                        UiText.Diagnostics.Success,
                        result.PackagePath));
            }
            else
            {
                SetStatus(SettingsStatusKind.Error, UiText.Diagnostics.Error);
            }
        }
        catch (OperationCanceledException)
        {
            ClearStatus();
        }
        catch (Exception)
        {
            SetStatus(SettingsStatusKind.Error, UiText.Diagnostics.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanRunActions() => !IsBusy;

    private void SetStatus(SettingsStatusKind kind, string message)
    {
        StatusKind = kind;
        StatusMessage = message;
        IsStatusOpen = true;
    }

    private void ClearStatus()
    {
        IsStatusOpen = false;
        StatusMessage = string.Empty;
        StatusKind = SettingsStatusKind.None;
    }
}
