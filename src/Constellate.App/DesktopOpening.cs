using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>One interactive handoff from the opening shell to a ready window.</summary>
internal sealed partial class DesktopOpening(bool live, CancellationToken ct, bool chooseWorkspace = false, bool closeWithWindow = false) : IDisposable
{
    private readonly CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct);
    private readonly TaskCompletionSource opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<Func<MainWindow>?> prepared = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<int> closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private MainWindow? readyWindow;
    private CancellationTokenRegistration closeOnCancel;
    private bool presentationFailed;
    private string? failureMessage;
    private TextBlock? chooserStatus;

    internal CancellationToken Cancellation => cancellation.Token;
    internal Task WaitForOpenAsync() => opened.Task.WaitAsync(Cancellation);
    internal Task<int> PresentAsync(Func<MainWindow> makeWindow)
    {
        prepared.SetResult(makeWindow);
        return closed.Task;
    }

    internal void CompletePreparation(string? message = null)
    {
        if (message is not null) failureMessage = message;
        prepared.TrySetResult(null);
    }

    internal void CompleteLiveFailure(LiveWorkspaceStartupException error)
    {
        var detail = error.Stage switch
        {
            LiveWorkspaceStage.Store => "Workspace storage preparation did not finish.",
            LiveWorkspaceStage.Host => "Local Mind host setup did not finish.",
            LiveWorkspaceStage.CodingCreation => "The coding harness could not create its sessions.",
            LiveWorkspaceStage.Recording => "The session recorder could not confirm startup.",
            LiveWorkspaceStage.Preparation => "The coding harness could not prepare its sessions.",
            LiveWorkspaceStage.Ledger => "The live workspace connection could not be verified.",
            _ => "The startup stage was not reported."
        };
        if (error.Failure == LiveStartupFailure.GitUnavailable) detail = GitCheck.WhatToDo;
        if (error.Failure == LiveStartupFailure.NotARepository) detail = GitCheck.NotARepository;
        if (error.Data["LiveCleanupConfirmed"] is false) detail += " Cleanup could not be confirmed.";
        CompletePreparation("Workspace unavailable. " + detail);
    }

    internal void ReportChooserStatus(string message)
    {
        if (chooserStatus is not null) chooserStatus.Text = message;
    }

    internal Window CreateWindow(Action<Window> adopt, Func<Window, string, Task<string?>>? pickFolder = null,
        Func<StackPanel, Window, Button?>? addOpenWorkspaces = null)
    {
        var status = new TextBlock { Name = "OpeningStatus", FontSize = 24, FontWeight = FontWeight.SemiBold,
            Text = chooseWorkspace ? "Choose a workspace" : live ? "Opening workspace…" : "Loading recording…",
            TextWrapping = TextWrapping.Wrap };
        chooserStatus = status;
        var token = Cancellation;
        var action = new Button { Name = "OpeningAction", Content = "Cancel", HorizontalAlignment = HorizontalAlignment.Left };
        var body = new StackPanel { Margin = new Thickness(35), Spacing = 16, VerticalAlignment = VerticalAlignment.Center };
        body.Children.Add(status);
        var content = addOpenWorkspaces is null ? (Control)body : new ScrollViewer { Content = body };
        var shell = new Window
        {
            Title = "Constellate", Width = 500, Height = addOpenWorkspaces is not null ? 420 : chooseWorkspace ? 340 : 220, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = content
        };
        var switchFocus = addOpenWorkspaces?.Invoke(body, shell);
        var pickerFocus = chooseWorkspace ? AddWorkspacePicker(body, shell, status, action, pickFolder ?? PickLocalFolderAsync) : action;
        body.Children.Add(action);
        var retired = false;
        var failed = false;
        Window active = shell;

        action.Click += (_, _) => shell.Close();
        shell.KeyDown += (_, key) =>
        {
            if (key.Key != Key.Escape) return;
            key.Handled = true;
            shell.Close();
        };
        shell.Closing += (_, _) =>
        {
            if (!retired && !failed) Cancel();
        };
        if (closeWithWindow)
            shell.Closed += (_, _) =>
            {
                if (!retired) closed.TrySetResult(presentationFailed ? 1 : 130);
            };
        shell.Opened += async (_, _) =>
        {
            (switchFocus ?? pickerFocus).Focus(NavigationMethod.Tab);
            closeOnCancel = token.Register(() => Dispatcher.UIThread.Post(() =>
            {
                if (active.IsVisible) active.Close();
            }));
            opened.TrySetResult();
            try
            {
                var makeWindow = await prepared.Task.WaitAsync(token);
                if (token.IsCancellationRequested || !shell.IsVisible) return;
                if (makeWindow is null)
                {
                    ShowFailure();
                    return;
                }
                var main = makeWindow();
                if (token.IsCancellationRequested || !shell.IsVisible)
                {
                    main.Close();
                    return;
                }
                readyWindow = main;
                if (closeWithWindow)
                    main.Closed += (_, _) =>
                    {
                        if (!presentationFailed) _ = CompleteOnWindowCloseAsync(main);
                    };
                adopt(main);
                active = main;
                main.Show();
                retired = true;
                shell.Close();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                presentationFailed = true;
                active = shell;
                if (readyWindow is { } main)
                {
                    adopt(shell);
                    main.Close();
                }
                if (shell.IsVisible && !token.IsCancellationRequested) ShowFailure();
            }
        };
        return shell;

        void ShowFailure()
        {
            failed = true;
            status.Text = failureMessage ?? (live ? "Workspace unavailable" : "Recording unavailable");
            action.Content = "Close";
            // A failure says what to do in a sentence or two (issue 7): it is set as body text, not as a heading, and the window grows
            // to hold it, so the Close button below it stays in view.
            if (status.Text.Length > 40) { status.FontSize = 16; status.FontWeight = FontWeight.Normal; }
            // The variant that lists open workspaces scrolls, its Close button with it, and keeps its size: it could grow off the screen.
            if (shell.Content is not ScrollViewer) shell.SizeToContent = SizeToContent.Height;
        }
    }

    private async Task CompleteOnWindowCloseAsync(MainWindow window)
    {
        try
        {
            await window.ConnectionShutdown.ConfigureAwait(false);
            closed.TrySetResult(0);
        }
        catch (Exception error) when (error is not OutOfMemoryException) { closed.TrySetException(error); }
    }

    internal void FinishDesktop(int exit, TextWriter errors)
    {
        if (readyWindow is null && !(prepared.Task.IsCompletedSuccessfully && prepared.Task.Result is null)) Cancel();
        if (presentationFailed) exit = 1;
        try
        {
            if (readyWindow is { IsVisible: true } window) window.Close();
            Task.WhenAll(readyWindow?.ConnectionShutdown ?? Task.CompletedTask, JoinDiscoveryAsync()).GetAwaiter().GetResult();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            errors.WriteLine("Desktop cleanup was not fully confirmed.");
            exit = 1;
        }
        finally { closed.TrySetResult(exit); }
    }

    private void Cancel()
    {
        try { cancellation.Cancel(); }
        catch (AggregateException) { /* The original startup still owns its cleanup. */ }
    }

    public void Dispose()
    {
        closeOnCancel.Dispose();
        cancellation.Dispose();
    }
}
