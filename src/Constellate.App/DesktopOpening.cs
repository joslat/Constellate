using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>One interactive handoff. The worker keeps the workspace owner until the desktop has closed.</summary>
internal sealed partial class DesktopOpening(bool live, CancellationToken ct, bool chooseWorkspace = false) : IDisposable
{
    private readonly CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct);
    private readonly TaskCompletionSource opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<Func<MainWindow>?> prepared = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<int> closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private MainWindow? readyWindow;
    private CancellationTokenRegistration closeOnCancel;
    private bool presentationFailed;

    internal CancellationToken Cancellation => cancellation.Token;
    internal Task WaitForOpenAsync() => opened.Task.WaitAsync(Cancellation);
    internal Task<int> PresentAsync(Func<MainWindow> makeWindow)
    {
        prepared.SetResult(makeWindow);
        return closed.Task;
    }

    internal void CompletePreparation() => prepared.TrySetResult(null);

    internal Window CreateWindow(Action<Window> adopt, Func<Window, string, Task<string?>>? pickFolder = null)
    {
        var status = new TextBlock { Name = "OpeningStatus", FontSize = 24, FontWeight = FontWeight.SemiBold,
            Text = chooseWorkspace ? "Choose a workspace" : live ? "Opening workspace…" : "Loading recording…",
            TextWrapping = TextWrapping.Wrap };
        var action = new Button { Name = "OpeningAction", Content = "Cancel", HorizontalAlignment = HorizontalAlignment.Left };
        var body = new StackPanel { Margin = new Thickness(35), Spacing = 16, VerticalAlignment = VerticalAlignment.Center };
        body.Children.Add(status);
        var shell = new Window
        {
            Title = "Constellate", Width = 500, Height = chooseWorkspace ? 340 : 220, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = body
        };
        var initialFocus = chooseWorkspace ? AddWorkspacePicker(body, shell, status, action, pickFolder ?? PickLocalFolderAsync) : action;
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
        shell.Opened += async (_, _) =>
        {
            initialFocus.Focus(NavigationMethod.Tab);
            closeOnCancel = Cancellation.Register(() => Dispatcher.UIThread.Post(() =>
            {
                if (active.IsVisible) active.Close();
            }));
            opened.TrySetResult();
            try
            {
                var makeWindow = await prepared.Task.WaitAsync(Cancellation);
                if (Cancellation.IsCancellationRequested || !shell.IsVisible) return;
                if (makeWindow is null)
                {
                    ShowFailure();
                    return;
                }
                var main = makeWindow();
                if (Cancellation.IsCancellationRequested || !shell.IsVisible)
                {
                    main.Close();
                    return;
                }
                readyWindow = main;
                adopt(main);
                active = main;
                main.Show();
                retired = true;
                shell.Close();
            }
            catch (OperationCanceledException) when (Cancellation.IsCancellationRequested) { }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                presentationFailed = true;
                active = shell;
                if (readyWindow is { } main)
                {
                    adopt(shell);
                    main.Close();
                }
                if (shell.IsVisible && !Cancellation.IsCancellationRequested) ShowFailure();
            }
        };
        return shell;

        void ShowFailure()
        {
            failed = true;
            status.Text = live ? "Workspace unavailable" : "Recording unavailable";
            action.Content = "Close";
        }
    }

    internal void FinishDesktop(int exit, TextWriter errors)
    {
        if (readyWindow is null && !(prepared.Task.IsCompletedSuccessfully && prepared.Task.Result is null)) Cancel();
        if (presentationFailed) exit = 1;
        try
        {
            if (readyWindow is { IsVisible: true } window) window.Close();
            readyWindow?.ConnectionShutdown.GetAwaiter().GetResult();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            errors.WriteLine("Window connection cleanup was not fully confirmed.");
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
