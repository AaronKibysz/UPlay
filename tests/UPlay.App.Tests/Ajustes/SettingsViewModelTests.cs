using System.Globalization;
using UPlay.App.ViewModels;
using UPlay.Application.Puertos;
using UPlay.Application.Textos;
using Xunit;

namespace UPlay.App.Tests.Ajustes;

public sealed class SettingsViewModelTests
{
    private const string DataFolderPath = @"C:\datos-de-prueba\GAME HUB";
    private const string DestinationPath = @"C:\destino-de-prueba\exportaciones";

    [Fact]
    public void VisibleTexts_ComeFromUiTextAndAppInfo()
    {
        var viewModel = CreateViewModel(out _, out _, out _, out _);

        Assert.Equal(UiText.Product.Name, viewModel.ProductName);
        Assert.Equal(UiText.Settings.VersionLabel, viewModel.VersionLabel);
        Assert.Equal(UPlay.Application.AppInfo.Version, viewModel.Version);
        Assert.Equal(UiText.Settings.OpenDataFolder, viewModel.OpenDataFolderText);
        Assert.Equal(UiText.Settings.OpenLogsFolder, viewModel.OpenLogsFolderText);
        Assert.Equal(UiText.Diagnostics.Action, viewModel.ExportDiagnosticsText);
    }

    [Fact]
    public void OpenDataFolder_WhenFolderMissing_ShowsNoticeAndDoesNotOpenOrCreate()
    {
        var viewModel = CreateViewModel(out _, out var shell, out _, out _);
        var missingPath = Path.Combine(Path.GetTempPath(), "gamehub-missing-" + Guid.NewGuid().ToString("N"));
        viewModel = CreateViewModel(out _, out shell, out _, out _, missingPath);

        viewModel.OpenDataFolderCommand.Execute(null);

        Assert.False(Directory.Exists(missingPath));
        Assert.Equal(0, shell.OpenCount);
        Assert.True(viewModel.IsStatusOpen);
        Assert.Equal(SettingsStatusKind.Error, viewModel.StatusKind);
        Assert.Equal(UiText.Settings.DataFolderMissing, viewModel.StatusMessage);
    }

    [Fact]
    public void OpenDataFolder_WhenFolderExists_OpensIt()
    {
        var temporary = CreateTemporaryDirectory();
        try
        {
            var viewModel = CreateViewModel(out _, out var shell, out _, out _, temporary);

            viewModel.OpenDataFolderCommand.Execute(null);

            Assert.Equal(1, shell.OpenCount);
            Assert.Equal(temporary, shell.LastOpenedPath);
            Assert.False(viewModel.IsStatusOpen);
        }
        finally
        {
            Directory.Delete(temporary, recursive: true);
        }
    }

    [Fact]
    public void OpenDataFolder_WhenExplorerFails_ShowsExplorerError()
    {
        var temporary = CreateTemporaryDirectory();
        try
        {
            var viewModel = CreateViewModel(out _, out var shell, out _, out _, temporary);
            shell.Result = false;

            viewModel.OpenDataFolderCommand.Execute(null);

            Assert.Equal(SettingsStatusKind.Error, viewModel.StatusKind);
            Assert.Equal(UiText.Settings.ExplorerOpenFailed, viewModel.StatusMessage);
        }
        finally
        {
            Directory.Delete(temporary, recursive: true);
        }
    }

    [Fact]
    public void OpenLogsFolder_WhenLogsFolderMissing_ShowsNoticeAndDoesNotOpenOrCreate()
    {
        var temporary = CreateTemporaryDirectory();
        try
        {
            var viewModel = CreateViewModel(out _, out var shell, out _, out _, temporary);

            viewModel.OpenLogsFolderCommand.Execute(null);

            Assert.False(Directory.Exists(Path.Combine(temporary, "logs")));
            Assert.Equal(0, shell.OpenCount);
            Assert.Equal(SettingsStatusKind.Error, viewModel.StatusKind);
            Assert.Equal(UiText.Settings.LogsFolderMissing, viewModel.StatusMessage);
        }
        finally
        {
            Directory.Delete(temporary, recursive: true);
        }
    }

    [Fact]
    public void OpenLogsFolder_WhenLogsFolderExists_OpensIt()
    {
        var temporary = CreateTemporaryDirectory();
        try
        {
            var logs = Path.Combine(temporary, "logs");
            Directory.CreateDirectory(logs);
            var viewModel = CreateViewModel(out _, out var shell, out _, out _, temporary);

            viewModel.OpenLogsFolderCommand.Execute(null);

            Assert.Equal(1, shell.OpenCount);
            Assert.Equal(logs, shell.LastOpenedPath);
        }
        finally
        {
            Directory.Delete(temporary, recursive: true);
        }
    }

    [Fact]
    public async Task ExportDiagnostics_Success_ShowsPackagePath()
    {
        var viewModel = CreateViewModel(out var exporter, out _, out var picker, out _);
        picker.Result = DestinationPath;
        exporter.Result = new DiagnosticsResult(true, Path.Combine(DestinationPath, "GAMEHUB-diagnostico-20261229T101500Z"), null);

        await viewModel.ExportDiagnosticsCommand.ExecuteAsync(null);

        Assert.Equal(DestinationPath, exporter.LastDestination);
        Assert.Equal(SettingsStatusKind.Success, viewModel.StatusKind);
        Assert.Equal(
            string.Format(CultureInfo.InvariantCulture, UiText.Diagnostics.Success, exporter.Result.PackagePath),
            viewModel.StatusMessage);
        Assert.False(viewModel.IsBusy);
    }

    [Theory]
    [InlineData(DataFolderPath)]
    [InlineData(@"C:\datos-de-prueba\GAME HUB\subcarpeta")]
    public async Task ExportDiagnostics_RejectsDataFolderDestinationWithoutCallingExporter(string destination)
    {
        var viewModel = CreateViewModel(out var exporter, out _, out var picker, out _);
        picker.Result = destination;

        await viewModel.ExportDiagnosticsCommand.ExecuteAsync(null);

        Assert.Null(exporter.LastDestination);
        Assert.Equal(SettingsStatusKind.Error, viewModel.StatusKind);
        Assert.Equal(UiText.Diagnostics.DataFolderRejected, viewModel.StatusMessage);
    }

    [Fact]
    public async Task ExportDiagnostics_CancelledPicker_DoesNothing()
    {
        var viewModel = CreateViewModel(out var exporter, out _, out var picker, out _);
        picker.Result = null;

        await viewModel.ExportDiagnosticsCommand.ExecuteAsync(null);

        Assert.Null(exporter.LastDestination);
        Assert.False(viewModel.IsStatusOpen);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ExportDiagnostics_Failure_ShowsGenericError()
    {
        var viewModel = CreateViewModel(out var exporter, out _, out var picker, out _);
        picker.Result = DestinationPath;
        exporter.Result = new DiagnosticsResult(false, null, "IOException: secret detail");

        await viewModel.ExportDiagnosticsCommand.ExecuteAsync(null);

        Assert.Equal(SettingsStatusKind.Error, viewModel.StatusKind);
        Assert.Equal(UiText.Diagnostics.Error, viewModel.StatusMessage);
    }

    [Fact]
    public async Task ExportDiagnostics_ExporterThrows_ShowsGenericErrorAndReenablesCommands()
    {
        var viewModel = CreateViewModel(out var exporter, out _, out var picker, out _);
        picker.Result = DestinationPath;
        exporter.Exception = new InvalidOperationException();

        await viewModel.ExportDiagnosticsCommand.ExecuteAsync(null);

        Assert.Equal(SettingsStatusKind.Error, viewModel.StatusKind);
        Assert.Equal(UiText.Diagnostics.Error, viewModel.StatusMessage);
        Assert.False(viewModel.IsBusy);
        Assert.True(viewModel.ExportDiagnosticsCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExportDiagnostics_PickerThrows_ShowsPickerError()
    {
        var viewModel = CreateViewModel(out var exporter, out _, out var picker, out _);
        picker.Exception = new InvalidOperationException();

        await viewModel.ExportDiagnosticsCommand.ExecuteAsync(null);

        Assert.Null(exporter.LastDestination);
        Assert.Equal(SettingsStatusKind.Error, viewModel.StatusKind);
        Assert.Equal(UiText.Settings.FolderPickerFailed, viewModel.StatusMessage);
    }

    [Fact]
    public async Task ExportDiagnostics_WhileBusy_DisablesCommandsUntilFinished()
    {
        var viewModel = CreateViewModel(out var exporter, out _, out var picker, out _);
        picker.Result = DestinationPath;
        var completion = new TaskCompletionSource<DiagnosticsResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        exporter.PendingResult = completion.Task;

        var exportTask = viewModel.ExportDiagnosticsCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsBusy);
        Assert.False(viewModel.OpenDataFolderCommand.CanExecute(null));
        Assert.False(viewModel.OpenLogsFolderCommand.CanExecute(null));
        Assert.False(viewModel.ExportDiagnosticsCommand.CanExecute(null));

        completion.SetResult(new DiagnosticsResult(true, "C:\\destino\\paquete", null));
        await exportTask;

        Assert.False(viewModel.IsBusy);
        Assert.True(viewModel.OpenDataFolderCommand.CanExecute(null));
        Assert.True(viewModel.ExportDiagnosticsCommand.CanExecute(null));
    }

    private static SettingsViewModel CreateViewModel(
        out FakeDiagnosticsExporter exporter,
        out FakeShellService shell,
        out FakeFolderPicker picker,
        out FakeDataFolderLocator locator,
        string? dataFolderPath = null)
    {
        locator = new FakeDataFolderLocator(dataFolderPath ?? DataFolderPath);
        exporter = new FakeDiagnosticsExporter();
        shell = new FakeShellService();
        picker = new FakeFolderPicker();
        return new SettingsViewModel(locator, exporter, shell, picker);
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "gamehub-settings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class FakeDataFolderLocator : IDataFolderLocator
    {
        public FakeDataFolderLocator(string path)
        {
            Path = path;
        }

        public string Path { get; }
    }

    private sealed class FakeDiagnosticsExporter : IDiagnosticsExporter
    {
        public string? LastDestination { get; private set; }

        public DiagnosticsResult Result { get; set; } = new(true, null, null);

        public Task<DiagnosticsResult>? PendingResult { get; set; }

        public Exception? Exception { get; set; }

        public async Task<DiagnosticsResult> ExportAsync(string destinationParent, CancellationToken ct)
        {
            LastDestination = destinationParent;
            if (Exception is not null)
            {
                throw Exception;
            }

            return PendingResult is not null ? await PendingResult : Result;
        }
    }

    private sealed class FakeShellService : IShellService
    {
        public int OpenCount { get; private set; }

        public string? LastOpenedPath { get; private set; }

        public bool Result { get; set; } = true;

        public bool OpenFolder(string folderPath)
        {
            OpenCount++;
            LastOpenedPath = folderPath;
            return Result;
        }
    }

    private sealed class FakeFolderPicker : IFolderPicker
    {
        public string? Result { get; set; }

        public Exception? Exception { get; set; }

        public Task<string?> PickFolderAsync()
        {
            if (Exception is not null)
            {
                throw Exception;
            }

            return Task.FromResult(Result);
        }
    }
}
