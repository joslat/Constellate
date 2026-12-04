using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>Switches between independently owned live windows during one desktop lifetime.</summary>
internal sealed class DesktopWorkspaces(LiveWorkspaceOptions launch, TextWriter errors, CancellationToken ct,
    Func<LiveCodingInputs, ILiveCodingOwner> codingFactory, Func<Window, string, Task<string?>>? pickFolder = null) : IDisposable
{
    private sealed class WorkspaceWindow(MainWindow window, LiveWorkspaceSession owner, Task<int> settlement)
    {
        public MainWindow Window { get; } = window;
        public LiveWorkspaceSession Owner { get; } = owner;
        public Task<int> Settlement { get; } = settlement;
        public bool Closed { get; set; }
        public WindowState RestoreState { get; set; } = window.WindowState;
    }

    private readonly CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(ct);
    private readonly List<WorkspaceWindow> windows = [];
    private readonly List<Task<int>> openings = [];
    private Window? chooser;

    internal async Task<int> RunWindowAsync(DesktopOpening opening, LiveWorkspaceOptions options)
    {
        var settlement = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var exit = 1;
        try
        {
            exit = await Program.RunLiveDesktopAsync(options, errors, codingFactory,
                (owner, _) => opening.PresentAsync(() => Attach(owner, settlement.Task)), action => Dispatcher.UIThread.Post(action),
                opening.Cancellation, opening.CompleteLiveFailure).ConfigureAwait(false);
            return exit;
        }
        finally { settlement.TrySetResult(exit); }
    }

    private MainWindow Attach(LiveWorkspaceSession owner, Task<int> settlement)
    {
        var window = App.CreateLiveWindow(owner);
        var entry = new WorkspaceWindow(window, owner, settlement);
        windows.Add(entry);
        window.WorkspaceChooser = () => OpenChooser(window);
        window.PropertyChanged += (_, args) =>
        {
            if (args.Property == Window.WindowStateProperty && window.WindowState != WindowState.Minimized)
                entry.RestoreState = window.WindowState;
        };
        window.Closed += (_, _) => entry.Closed = true;
        return window;
    }

    internal Window? OpenChooser(MainWindow? requester = null)
    {
        if (stopping.IsCancellationRequested) return null;
        if (chooser is { } current)
        {
            if (current.WindowState == WindowState.Minimized) current.WindowState = WindowState.Normal;
            current.Activate();
            return current;
        }

        windows.RemoveAll(Released);
        var transferring = false;
        var previousFocus = requester?.FocusManager?.GetFocusedElement() as Control;
        var opening = new DesktopOpening(live: true, stopping.Token, chooseWorkspace: true, closeWithWindow: true);
        var shell = opening.CreateWindow(window => transferring = window is MainWindow, pickFolder,
            (body, _) => AddOpenWorkspaces(body, opening, requester));
        chooser = shell;
        var dismissed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        shell.Closed += (_, _) =>
        {
            if (ReferenceEquals(chooser, shell)) chooser = null;
            dismissed.TrySetResult();
            if (!transferring && !stopping.IsCancellationRequested && requester is { IsVisible: true })
            {
                requester.Activate();
                if (previousFocus is { IsEffectivelyVisible: true, IsEffectivelyEnabled: true, Focusable: true })
                    previousFocus.Focus(NavigationMethod.Tab);
            }
        };
        try { shell.Show(); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            chooser = null;
            opening.CompletePreparation();
            opening.Dispose();
            errors.WriteLine("The workspace chooser could not be shown.");
            return null;
        }
        openings.Add(Task.Run(() => OpenSelectedAsync(opening, shell, dismissed.Task, () => transferring = true)));
        return shell;
    }

    private Button? AddOpenWorkspaces(StackPanel body, DesktopOpening opening, MainWindow? requester)
    {
        var open = windows.Where(entry => !entry.Closed).ToArray();
        if (open.Length == 0) return null;
        var choices = new StackPanel { Spacing = 5 };
        choices.Children.Add(new TextBlock { Text = "Open workspaces", Foreground = Night.Secondary });
        Button? first = null;
        Button? another = null;
        foreach (var entry in open)
        {
            var facts = entry.Owner.PresenceFacts;
            var label = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = facts.Name, TextTrimming = TextTrimming.CharacterEllipsis },
                    new TextBlock { Text = facts.Checkout, FontSize = 11, Foreground = Night.Secondary,
                        TextTrimming = TextTrimming.CharacterEllipsis }
                }
            };
            var button = new Button { Name = "SwitchToWorkspace", Content = label, HorizontalAlignment = HorizontalAlignment.Stretch };
            ToolTip.SetTip(button, facts.Checkout);
            AutomationProperties.SetName(button, "Switch to " + facts.Name + " · " + facts.Checkout);
            first ??= button;
            if (!ReferenceEquals(requester, entry.Window)) another ??= button;
            button.Click += async (_, _) =>
            {
                if (entry.Closed) { button.IsEnabled = false; return; }
                await opening.ChooseListedWorkspaceAsync(facts.Checkout);
            };
            choices.Children.Add(button);
        }
        body.Children.Add(choices);
        return another ?? (requester is null ? first : null);
    }

    private async Task<int> OpenSelectedAsync(DesktopOpening opening, Window shell, Task dismissed, Action switchStarted)
    {
        try
        {
            await opening.WaitForOpenAsync().ConfigureAwait(false);
            var selection = await opening.WaitForWorkspaceAsync().ConfigureAwait(false);
            if (await TryUseOpenWorkspaceAsync(opening, shell, selection, switchStarted).ConfigureAwait(false)) return 0;

            var options = launch with { WorkspacePath = selection.Checkout, DesktopSelection = selection };
            return await RunWindowAsync(opening, options).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (opening.Cancellation.IsCancellationRequested) { return 130; }
        finally
        {
            opening.CompletePreparation();
            await dismissed.ConfigureAwait(false);
            try { await opening.JoinDiscoveryAsync().ConfigureAwait(false); }
            finally { opening.Dispose(); }
        }
    }

    private async Task<bool> TryUseOpenWorkspaceAsync(DesktopOpening opening, Window shell, WorkspaceSelection selection, Action switchStarted)
    {
        if (selection.Original is not { } location) return false;
        var token = opening.Cancellation;
        var match = await Dispatcher.UIThread.InvokeAsync(() =>
        {
            windows.RemoveAll(Released);
            var entry = windows.FirstOrDefault(candidate => WorkspaceSelection.SameCheckout(candidate.Owner.CheckoutLocation.Checkout, location.Checkout) ||
                WorkspaceSelection.SameCheckout(candidate.Owner.CheckoutLocation.Home, location.Home));
            return (Entry: entry, WasOpen: entry is { Closed: false });
        }, DispatcherPriority.Normal, token);
        if (match.Entry is not { } existing) return false;

        if (match.WasOpen)
        {
            if (!WorkspaceSelection.SameCheckout(existing.Owner.CheckoutLocation.Checkout, location.Checkout))
            {
                opening.CompletePreparation("A linked checkout already owns this workspace store.");
                return true;
            }
            var matches = false;
            try { matches = await existing.Owner.MatchesCheckoutAsync(selection, token).ConfigureAwait(false); }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.DecoderFallbackException) { }
            if (!matches)
            {
                opening.CompletePreparation("The repository at that path changed while its workspace was open.");
                return true;
            }
            var activated = await Dispatcher.UIThread.InvokeAsync(() =>
            {
                token.ThrowIfCancellationRequested();
                if (existing.Closed) return false;
                switchStarted();
                shell.Close();
                Activate(existing);
                return true;
            }, DispatcherPriority.Normal, stopping.Token);
            if (activated) return true;
        }

        if (!existing.Settlement.IsCompleted)
            await Dispatcher.UIThread.InvokeAsync(() => opening.ReportChooserStatus("Finishing the previous workspace…"), DispatcherPriority.Normal, token);
        var result = await existing.Settlement.WaitAsync(token).ConfigureAwait(false);
        if (result == 0) return false;
        opening.CompletePreparation("The previous workspace owner has not confirmed closure.");
        return true;
    }

    private static bool Released(WorkspaceWindow entry) => entry.Closed && entry.Settlement.IsCompletedSuccessfully && entry.Settlement.Result == 0;

    private static void Activate(WorkspaceWindow entry)
    {
        if (entry.Window.WindowState == WindowState.Minimized) entry.Window.WindowState = entry.RestoreState;
        entry.Window.Activate();
    }

    internal async Task<bool> FinishDesktopAsync()
    {
        var confirmed = true;
        try { stopping.Cancel(); }
        catch (AggregateException) { confirmed = false; }
        var remaining = windows.Where(entry => !entry.Closed).Select(entry => (Window)entry.Window).ToList();
        if (chooser is { } shell) remaining.Add(shell);
        foreach (var window in remaining)
        {
            try { window.Close(); }
            catch (Exception error) when (error is not OutOfMemoryException) { confirmed = false; }
        }
        try
        {
            var exits = await Task.WhenAll(openings).ConfigureAwait(false);
            confirmed &= exits.All(exit => exit is 0 or 130);
        }
        catch (Exception error) when (error is not OutOfMemoryException) { confirmed = false; }
        if (!confirmed) errors.WriteLine("Workspace window cleanup or startup was not fully confirmed.");
        return confirmed;
    }

    public void Dispose() => stopping.Dispose();
}
