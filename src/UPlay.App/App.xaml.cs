using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using UPlay.App.Hosting;
using UPlay.App.ViewModels;
using UPlay.Application.Arranque;
using UPlay.Application.Configuracion;
using UPlay.Application.Errores;
using UPlay.Application.Eventos;
using UPlay.Application.Puertos;
using UPlay.Application.Textos;
using UPlay.Infrastructure.Diagnosticos;

namespace UPlay.App;

public partial class App : Microsoft.UI.Xaml.Application
{
    private readonly SemaphoreSlim _dialogGate = new(1, 1);
    private readonly SecondInstanceLogGate _secondInstanceLogGate = new();
    private readonly IShellService _shellService = new ExplorerShellService();
    private AppServices? _services;
    private MainWindow? _window;
    private MainWindowViewModel? _viewModel;
    private IFolderPicker? _folderPicker;
    private DispatcherQueue? _dispatcher;
    private bool _windowClosed;
    private bool _shutdownFinished;
    private bool _sessionStarted;
    private bool _windowActivationPending;
    private bool _errorNoticeShowing;

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUiUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        SingleInstance.RegisterActivationHandler(OnActivationRequested);
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _dispatcher = DispatcherQueue.GetForCurrentThread();
        _ = LaunchAsync();
    }

    private async Task LaunchAsync()
    {
        try
        {
            // Construir LogWriter y WindowsInfo hace E/S síncrona: fuera del hilo de interfaz (RNF-02).
            _services = await Task.Run(() => AppServices.CreateDefault(SingleInstance.TakeFallbackCoordinator()));
            _services.LogWriter.WriteFailed += OnLogWriteFailed;

            _viewModel = new MainWindowViewModel();
            _window = new MainWindow(_viewModel);
            _window.Closed += OnMainWindowClosed;
            _folderPicker = new WinUiFolderPicker(_window);
            var settingsViewModel = new SettingsViewModel(
                _services.DataFolderLocator,
                _services.DiagnosticsExporter,
                _shellService,
                _folderPicker);
            _window.AttachSettingsPage(settingsViewModel);

            WindowActivation.ResizeInitial(_window, 1100, 720);
            _window.Activate();

            if (_services.LogWriter.HasWriteFailure)
            {
                _viewModel.ShowLogWriteFailureNotice = true;
            }

            if (_windowActivationPending)
            {
                _windowActivationPending = false;
                WindowActivation.RestoreAndFocus(_window);
            }

            await RunStartupFlowAsync();
        }
        catch (Exception exception)
        {
            if (_window is null || _windowClosed || _window.Content?.XamlRoot is null)
            {
                TryShowMinimalStartupFailure(exception);
                return;
            }

            await ShowUnhandledErrorNoticeAsync(exception);
            if (!_windowClosed && _viewModel is not null && _viewModel.IsLoading)
            {
                _viewModel.IsLoading = false;
                _viewModel.ShowReadOnlyNotice = true;
                _viewModel.ReadOnlyNoticeText = UiText.Startup.IncompleteBanner;
            }
        }
    }

    private async Task RunStartupFlowAsync()
    {
        if (_services is null || _viewModel is null)
        {
            return;
        }

        var viewModel = _viewModel;
        var outcome = await RunStartupAttemptAsync();

        while (!_windowClosed)
        {
            switch (outcome)
            {
                case StartupReady ready:
                    _sessionStarted = true;
                    viewModel.IsLoading = false;
                    if (ready.LoadResult is ConfigRestoredDefault)
                    {
                        viewModel.ShowConfigRestoredNotice = true;
                    }

                    if (_secondInstanceLogGate.MarkReady())
                    {
                        LogSecondInstance();
                    }

                    return;

                case StartupSecondInstance:
                    CloseMainWindow();
                    return;

                case StartupReadOnly readOnly:
                    if (!await AskReadOnlyRetryAsync(readOnly.Reason))
                    {
                        EnterReadOnly(readOnly.Reason);
                        return;
                    }

                    outcome = await RunStartupAttemptAsync();
                    break;

                case StartupNeedsUserDecision decision:
                {
                    var resolution = await ResolveFirstRunDecisionAsync(decision);
                    if (resolution.ShouldExit || _windowClosed)
                    {
                        CloseMainWindow();
                        return;
                    }

                    if (resolution.ReadOnlyReason is not null)
                    {
                        EnterReadOnly(resolution.ReadOnlyReason);
                        return;
                    }

                    if (resolution.NextOutcome is null)
                    {
                        CloseMainWindow();
                        return;
                    }

                    outcome = resolution.NextOutcome;
                    break;
                }

                default:
                    CloseMainWindow();
                    return;
            }
        }
    }

    private async Task<StartupOutcome> RunStartupAttemptAsync()
    {
        var services = _services!;
        var viewModel = _viewModel!;
        viewModel.IsLoading = true;
        viewModel.ShowSlowLoadingNotice = false;

        using var slowLoadCts = new CancellationTokenSource();
        _ = ShowSlowLoadingNoticeAfterDelayAsync(slowLoadCts.Token);
        try
        {
            return await services.StartupService.RunAsync(CancellationToken.None);
        }
        finally
        {
            slowLoadCts.Cancel();
            viewModel.ShowSlowLoadingNotice = false;
        }
    }

    private async Task ShowSlowLoadingNoticeAfterDelayAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(2), ct);
            if (!ct.IsCancellationRequested && _viewModel is not null)
            {
                _viewModel.ShowSlowLoadingNotice = true;
            }
        }
        catch (OperationCanceledException)
        {
            // La carga terminó antes de 2 segundos o se canceló.
        }
    }

    private async Task<FirstRunResolution> ResolveFirstRunDecisionAsync(StartupNeedsUserDecision decision)
    {
        var choice = await ShowFirstRunChoiceDialogAsync(decision.LastKnownPath);
        if (_windowClosed)
        {
            return FirstRunResolution.Exit();
        }

        if (choice == FirstRunDialogChoice.StartFresh)
        {
            return await ResolveStartFreshAsync();
        }

        if (choice != FirstRunDialogChoice.Locate)
        {
            return FirstRunResolution.Exit();
        }

        var parentFolder = GetExistingParentFolder(decision.LastKnownPath);
        var opened = parentFolder is not null && _shellService.OpenFolder(parentFolder);
        var locateChoice = await ShowLocateDialogAsync(decision.LastKnownPath, opened);
        if (_windowClosed)
        {
            return FirstRunResolution.Exit();
        }

        if (locateChoice == LocateDialogChoice.Retry)
        {
            return FirstRunResolution.Continue(await RunStartupAttemptAsync());
        }

        if (locateChoice == LocateDialogChoice.StartFresh)
        {
            return await ResolveStartFreshAsync();
        }

        return FirstRunResolution.Exit();
    }

    private async Task<FirstRunResolution> ResolveStartFreshAsync()
    {
        var expectedPath = _services!.DataFolderLocator.Path;
        while (!_windowClosed)
        {
            try
            {
                await Task.Run(() => Directory.CreateDirectory(expectedPath));
                return FirstRunResolution.Continue(await RunStartupAttemptAsync());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException)
            {
                if (!await AskReadOnlyRetryAsync(UiText.Startup.DataFolderUnavailable))
                {
                    return FirstRunResolution.ReadOnly(UiText.Startup.DataFolderUnavailable);
                }
            }
        }

        return FirstRunResolution.Exit();
    }

    private static string? GetExistingParentFolder(string path)
    {
        try
        {
            var parent = Path.GetDirectoryName(path);
            return !string.IsNullOrWhiteSpace(parent) && Directory.Exists(parent) ? parent : null;
        }
        catch (Exception ex) when (ex is ArgumentException or PathTooLongException or NotSupportedException)
        {
            return null;
        }
    }

    private void EnterReadOnly(string reason)
    {
        if (_viewModel is null)
        {
            return;
        }

        _viewModel.IsLoading = false;
        _viewModel.ShowReadOnlyNotice = true;
        _viewModel.ReadOnlyNoticeText = string.Format(
            CultureInfo.InvariantCulture,
            UiText.Startup.ReadOnlyBannerFormat,
            reason);
    }

    private async Task<FirstRunDialogChoice> ShowFirstRunChoiceDialogAsync(string lastKnownPath)
    {
        var content = new StackPanel { Spacing = 8 };
        content.Children.Add(new TextBlock
        {
            Text = UiText.Startup.FirstRunMissingMessage,
            TextWrapping = TextWrapping.Wrap
        });
        content.Children.Add(new TextBlock
        {
            Text = string.Format(CultureInfo.InvariantCulture, UiText.Startup.LastKnownPathFormat, lastKnownPath),
            TextWrapping = TextWrapping.Wrap
        });

        var dialog = new ContentDialog
        {
            Title = UiText.Startup.FirstRunMissingTitle,
            Content = content,
            PrimaryButtonText = UiText.Startup.LocatePreviousFolder,
            SecondaryButtonText = UiText.Startup.StartFresh,
            DefaultButton = ContentDialogButton.Primary
        };

        var result = await ShowDialogAsync(dialog);
        return result switch
        {
            ContentDialogResult.Primary => FirstRunDialogChoice.Locate,
            ContentDialogResult.Secondary => FirstRunDialogChoice.StartFresh,
            _ => FirstRunDialogChoice.None
        };
    }

    private async Task<LocateDialogChoice> ShowLocateDialogAsync(string lastKnownPath, bool openedParent)
    {
        var content = new StackPanel { Spacing = 8 };
        content.Children.Add(new TextBlock
        {
            Text = openedParent ? UiText.Startup.ParentFolderOpened : UiText.Settings.ExplorerOpenFailed,
            TextWrapping = TextWrapping.Wrap
        });
        content.Children.Add(new TextBlock
        {
            Text = string.Format(CultureInfo.InvariantCulture, UiText.Startup.LastKnownPathFormat, lastKnownPath),
            TextWrapping = TextWrapping.Wrap
        });

        var dialog = new ContentDialog
        {
            Title = UiText.Startup.FirstRunMissingTitle,
            Content = content,
            PrimaryButtonText = UiText.Startup.Retry,
            SecondaryButtonText = UiText.Startup.StartFresh,
            CloseButtonText = UiText.Common.Close,
            DefaultButton = ContentDialogButton.Primary
        };

        var result = await ShowDialogAsync(dialog);
        return result switch
        {
            ContentDialogResult.Primary => LocateDialogChoice.Retry,
            ContentDialogResult.Secondary => LocateDialogChoice.StartFresh,
            _ => LocateDialogChoice.None
        };
    }

    private async Task<bool> AskReadOnlyRetryAsync(string reason)
    {
        var content = new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(reason) ? UiText.Startup.DataFolderNotWritable : reason,
            TextWrapping = TextWrapping.Wrap
        };
        var dialog = new ContentDialog
        {
            Title = UiText.Startup.ReadOnlyDialogTitle,
            Content = content,
            PrimaryButtonText = UiText.Startup.Retry,
            SecondaryButtonText = UiText.Startup.ContinueReadOnly,
            DefaultButton = ContentDialogButton.Primary
        };

        var result = await ShowDialogAsync(dialog);
        return result == ContentDialogResult.Primary;
    }

    private async Task ShowUnhandledErrorNoticeAsync(Exception exception)
    {
        if (_services is null)
        {
            TryShowMinimalStartupFailure(exception);
            return;
        }

        var decision = _services.UnhandledErrorHandler.Handle(exception);
        if (_dispatcher is null || _dispatcher.HasThreadAccess)
        {
            await ShowErrorDialogAsync(decision);
            return;
        }

        _ = _dispatcher.TryEnqueue(() => _ = ShowErrorDialogAsync(decision));
    }

    private async Task ShowErrorDialogAsync(ErrorDecision decision)
    {
        if (_errorNoticeShowing || _windowClosed || _window?.Content?.XamlRoot is null)
        {
            return;
        }

        _errorNoticeShowing = true;
        try
        {
            var content = new StackPanel { Spacing = 8 };
            content.Children.Add(new TextBlock
            {
                Text = decision.Message,
                TextWrapping = TextWrapping.Wrap
            });

            if (decision.LogWriteFailed && !string.IsNullOrWhiteSpace(decision.LogFailureDetail))
            {
                content.Children.Add(new TextBlock
                {
                    Text = string.Format(
                        CultureInfo.InvariantCulture,
                        UiText.Errors.LogWriteFailedFormat,
                        decision.LogFailureDetail),
                    TextWrapping = TextWrapping.Wrap
                });
            }

            content.Children.Add(new ScrollViewer
            {
                MaxHeight = 240,
                Content = new TextBlock
                {
                    Text = decision.Detail,
                    TextWrapping = TextWrapping.Wrap
                }
            });

            var dialog = new ContentDialog
            {
                Title = decision.Title,
                Content = content,
                PrimaryButtonText = decision.Options[0].Label,
                SecondaryButtonText = decision.Options[1].Label,
                DefaultButton = ContentDialogButton.Secondary
            };

            var result = await ShowDialogAsync(dialog);
            if (result == ContentDialogResult.Primary)
            {
                await RunDiagnosticsExportFromErrorNoticeAsync();
            }
        }
        finally
        {
            _errorNoticeShowing = false;
        }
    }

    private async Task RunDiagnosticsExportFromErrorNoticeAsync()
    {
        if (_services is null || _folderPicker is null || _windowClosed)
        {
            return;
        }

        string? destination;
        try
        {
            destination = await _folderPicker.PickFolderAsync();
        }
        catch (Exception)
        {
            await ShowExportResultDialogAsync(UiText.Settings.FolderPickerFailed);
            return;
        }

        if (_windowClosed || string.IsNullOrWhiteSpace(destination))
        {
            return;
        }

        if (DiagnosticsDestinationGuard.IsSameOrInside(destination, _services.DataFolderLocator.Path))
        {
            await ShowExportResultDialogAsync(UiText.Diagnostics.DataFolderRejected);
            return;
        }

        DiagnosticsResult result;
        try
        {
            result = await _services.DiagnosticsExporter.ExportAsync(destination, CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception)
        {
            result = new DiagnosticsResult(false, null, null);
        }

        var message = result.Succeeded && result.PackagePath is not null
            ? string.Format(CultureInfo.InvariantCulture, UiText.Diagnostics.Success, result.PackagePath)
            : UiText.Diagnostics.Error;
        await ShowExportResultDialogAsync(message);
    }

    private async Task ShowExportResultDialogAsync(string message)
    {
        var dialog = new ContentDialog
        {
            Title = UiText.Settings.ExportResultTitle,
            Content = new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap
            },
            CloseButtonText = UiText.Common.Close,
            DefaultButton = ContentDialogButton.Close
        };
        _ = await ShowDialogAsync(dialog);
    }

    private async Task<ContentDialogResult> ShowDialogAsync(ContentDialog dialog)
    {
        if (_windowClosed || _window?.Content?.XamlRoot is null)
        {
            return ContentDialogResult.None;
        }

        await _dialogGate.WaitAsync();
        try
        {
            if (_windowClosed || _window?.Content?.XamlRoot is null)
            {
                return ContentDialogResult.None;
            }

            dialog.XamlRoot = _window.Content.XamlRoot;
            return await dialog.ShowAsync();
        }
        finally
        {
            _dialogGate.Release();
        }
    }

    private void OnUiUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        HandleExceptionFromAnyThread(e.Exception);
    }

    private void OnAppDomainUnhandledException(object sender, System.UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            HandleExceptionFromAnyThread(exception);
        }
        else
        {
            HandleExceptionFromAnyThread(new InvalidOperationException());
        }

        // Ruta terminal: el proceso puede terminar sin ejecutar continuaciones de la interfaz.
        FlushLogBounded();
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        e.SetObserved();
        if (e.Exception is not null)
        {
            HandleExceptionFromAnyThread(e.Exception);
        }
    }

    private void HandleExceptionFromAnyThread(Exception exception)
    {
        if (_services is null)
        {
            TryShowMinimalStartupFailure(exception);
            return;
        }

        var decision = _services.UnhandledErrorHandler.Handle(exception);
        DispatchToUi(() => _ = ShowErrorDialogAsync(decision));
    }

    private void TryShowMinimalStartupFailure(Exception exception)
    {
        try
        {
            _services?.UnhandledErrorHandler.Handle(exception);
        }
        catch (Exception)
        {
            // El aviso mínimo no depende del registro.
        }

        FlushLogBounded();

        _ = NativeMethods.MessageBox(
            IntPtr.Zero,
            UiText.Startup.StartupFailureNotice,
            UiText.Product.Name,
            NativeMethods.MessageBoxOk | NativeMethods.MessageBoxIconWarning);

        if (_window is not null && !_windowClosed)
        {
            CloseMainWindow();
        }
        else
        {
            ShutdownServices();
            Exit();
        }
    }

    private void FlushLogBounded()
    {
        try
        {
            _ = _services?.LogWriter.TryFlush(TimeSpan.FromMilliseconds(500));
        }
        catch (Exception)
        {
            // La ruta de fallo no debe lanzar una segunda excepción.
        }
    }

    private void OnLogWriteFailed(Exception exception)
    {
        DispatchToUi(() =>
        {
            if (!_windowClosed && _viewModel is not null)
            {
                _viewModel.ShowLogWriteFailureNotice = true;
            }
        });
    }

    private void OnActivationRequested()
    {
        if (_secondInstanceLogGate.RegisterDetection())
        {
            LogSecondInstance();
        }

        var dispatcher = _dispatcher;
        if (dispatcher is null)
        {
            _windowActivationPending = true;
            return;
        }

        _ = dispatcher.TryEnqueue(() =>
        {
            if (_window is null || _windowClosed)
            {
                _windowActivationPending = true;
                return;
            }

            WindowActivation.RestoreAndFocus(_window);
        });
    }

    private void LogSecondInstance()
    {
        _services?.LogWriter.Write(
            AppLogLevel.Info,
            AppEventCode.SecondInstance,
            UiText.LogMessages.SecondInstance);
    }

    private void DispatchToUi(Action action)
    {
        var dispatcher = _dispatcher;
        if (dispatcher is null || dispatcher.HasThreadAccess)
        {
            action();
            return;
        }

        _ = dispatcher.TryEnqueue(() => action());
    }

    private void CloseMainWindow()
    {
        if (_window is not null && !_windowClosed)
        {
            _window.Close();
            return;
        }

        ShutdownServices();
        Exit();
    }

    private void OnMainWindowClosed(object sender, WindowEventArgs args)
    {
        _windowClosed = true;
        ShutdownServices();
    }

    private void ShutdownServices()
    {
        if (_shutdownFinished)
        {
            return;
        }

        _shutdownFinished = true;
        var services = _services;
        if (services is null)
        {
            return;
        }

        services.LogWriter.WriteFailed -= OnLogWriteFailed;
        if (_sessionStarted)
        {
            services.LogWriter.Write(AppLogLevel.Info, AppEventCode.AppStop, UiText.LogMessages.AppStop);
        }

        try
        {
            services.Dispose();
        }
        finally
        {
            _services = null;
            SingleInstance.ShutdownFallback();
        }
    }

    private enum FirstRunDialogChoice
    {
        None,
        Locate,
        StartFresh
    }

    private enum LocateDialogChoice
    {
        None,
        Retry,
        StartFresh
    }

    private sealed record FirstRunResolution(StartupOutcome? NextOutcome, string? ReadOnlyReason, bool ShouldExit)
    {
        public static FirstRunResolution Continue(StartupOutcome outcome) => new(outcome, null, false);

        public static FirstRunResolution ReadOnly(string reason) => new(null, reason, false);

        public static FirstRunResolution Exit() => new(null, null, true);
    }
}
