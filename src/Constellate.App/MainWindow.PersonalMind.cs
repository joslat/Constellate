using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>
/// The owner's acts on the personal mind: reading the home store for the Personal scope, keeping a rule after
/// confirming its exact words, and removing a personal rule after confirming. Each confirmation opens with Cancel
/// focused. Nothing here is reachable from a session, a tool or the mind host.
/// </summary>
public sealed partial class MainWindow
{
    private HomeSnapshot? _personalSnapshot;
    private bool _personalLoading;
    private string? _personalFailure;
    private bool _personalBusy;
    private string? _personalNotice;
    private (string Revision, string Text)? _personalKeepNotice;

    /// <summary>Completes when the latest read of, or write to, the home store has been handed to the window.</summary>
    internal Task PersonalMindCompletion { get; private set; } = Task.CompletedTask;

    private void UpdatePersonalMind()
    {
        if (_workspace is not { } owner) { _memory.SetPersonalMind(_live is null ? PersonalMindState.Recording : new(PersonalAvailability.NoHome)); return; }
        if (owner.HomeRoot is not { } root)
        {
            // A home folder that could not be used did not stop the workspace from opening. The view says why.
            _memory.SetPersonalMind(owner.HomeUnusable is { } unusable
                ? new(PersonalAvailability.Unusable, unusable.Root) { Reason = PersonalMindWords.NotOpened(unusable.Problem, unusable.Root) }
                : new(PersonalAvailability.NoHome));
            return;
        }
        _memory.SetPersonalMind(new(PersonalAvailability.Home, root, _personalSnapshot, _personalLoading, _personalFailure,
            Busy: _personalBusy || _actionPending || !_controller.FeedAvailable, Live: !_windowClosed && !_controller.IsReplay,
            Notice: _personalNotice, WorkspaceRecorded: owner.HomeRecordedWorkspace) { KeepNotice = _personalKeepNotice });
    }

    // The header above the Personal scope of a home store. That store is not the workspace ledger, so the ledger's
    // heading and source line do not stand there. The same restore as for Git history puts them back.
    private bool ApplyPersonalHeader()
    {
        if (!_memory.ShowsPersonalMind) return false;
        _ledgerSubtitle = _subtitle.Text;
        _ledgerHeadingTip = ToolTip.GetTip(_heading);
        _gitHistoryHeader = true;
        _heading.Text = PersonalMindWords.Heading;
        ToolTip.SetTip(_heading, PersonalMindWords.HeadingTip);
        _subtitle.Text = PersonalMindWords.Subtitle;
        _source.Text = PersonalMindWords.Source + (_fullDetails ? _sourceNoticesFull : _sourceNoticesEssential);
        _ruleMeaning.IsVisible = false;
        return true;
    }

    /// <summary>Reads the home store off the UI thread. The caller refreshes; this never does, because the Memory view
    /// asks for the first read while it is being refreshed.</summary>
    private void BeginPersonalRead()
    {
        if (_windowClosed || _personalLoading || _workspace is not { HomeRoot: not null } owner) return;
        Task<HomeSnapshot> read;
        try { read = owner.ReadPersonalMindAsync(_windowLifetime.Token); }
        catch (Exception error) when (error is InvalidOperationException or ObjectDisposedException)
        { _personalFailure = PersonalMindWords.ReadFailed; UpdatePersonalMind(); return; }
        _personalLoading = true; _personalFailure = null;
        UpdatePersonalMind();
        PersonalMindCompletion = CompletePersonalAsync(async () =>
        {
            HomeSnapshot? snapshot = null;
            try { snapshot = await read.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* Shown as one sentence; the store was not changed. */ }
            return () =>
            {
                _personalLoading = false;
                if (snapshot is not null) _personalSnapshot = snapshot;
                _personalFailure = snapshot is null ? PersonalMindWords.ReadFailed : null;
            };
        });
    }

    private async Task CompletePersonalAsync(Func<Task<Action>> work)
    {
        var update = await work().ConfigureAwait(false);
        if (Volatile.Read(ref _windowClosed)) return;
        Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed) return;
            update();
            Refresh(this, EventArgs.Empty);
        });
    }

    private async void OpenKeepPersonal(string revision)
    {
        if (_windowClosed || _personalBusy || _actionPending || _workspace is not { HomeRoot: { } root } owner || _controller.IsReplay ||
            !_controller.FeedAvailable || _controller.View != ReplayView.Memory || !_memory.IsWorkspaceList || !_controller.Scene.Rules.TryGetValue(revision, out var rule) ||
            LiveWorkspaceSession.PersonalIneligibility(_controller.Scene, rule) is not null) return;
        var words = rule.Text!;
        var submitted = await ConfirmPersonalAsync("KeepPersonalRuleForm", PersonalMindWords.KeepTitle, ReplayLabels.Rule(rule.Key), words,
            PersonalMindWords.KeepNotes(root, LiveWorkspaceSession.RetractedForFutureDelivery(_controller.Scene, rule.Id)),
            "ConfirmKeepPersonalRule", PersonalMindWords.KeepConfirm, PersonalMindWords.FolderTip(root));
        if (_windowClosed) return;
        if (!submitted) { RestorePersonalFocus("KeepPersonalRule"); return; }
        Task<PersonalKeepStatus> keep;
        try { keep = owner.KeepAsPersonalRuleAsync(rule.Id, words, _windowLifetime.Token); }
        catch (Exception error) when (error is InvalidOperationException or ObjectDisposedException)
        {
            // The workspace refuses for several reasons: it left the present, its feed stopped, the rule's current
            // revision moved or its words differ. The line names both, since the window does not know which.
            _personalKeepNotice = (rule.Id, PersonalMindWords.KeepRefused);
            Refresh(this, EventArgs.Empty);
            return;
        }
        _personalBusy = true; _personalKeepNotice = null;
        Refresh(this, EventArgs.Empty);
        PersonalMindCompletion = CompletePersonalAsync(async () =>
        {
            var status = PersonalKeepStatus.Unavailable;
            try { status = await keep.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* The line below says it was not kept. */ }
            return () =>
            {
                _personalBusy = false;
                _personalKeepNotice = (rule.Id, status switch
                {
                    PersonalKeepStatus.Kept => PersonalMindWords.Kept,
                    PersonalKeepStatus.InstanceAdded => PersonalMindWords.InstanceAdded,
                    PersonalKeepStatus.AlreadyKept => PersonalMindWords.AlreadyKept,
                    _ => PersonalMindWords.KeepFailed
                });
                // What the Personal scope shows is read again from the store, not assumed from this result.
                if (status is PersonalKeepStatus.Kept or PersonalKeepStatus.InstanceAdded)
                {
                    AnnounceWrite(new(RelateStore.PersonalStore, "a personal rule kept", DateTimeOffset.UtcNow, rule.Id, Source: RelateWriteSource.You));
                    BeginPersonalRead();
                }
            };
        });
    }

    private async void OpenRemovePersonal(PersonalItem item)
    {
        if (_windowClosed || _personalBusy || _actionPending || _workspace is not { HomeRoot: { } root } owner ||
            _controller.View != ReplayView.Memory || !_memory.ShowsPersonalMind) return;
        var submitted = await ConfirmPersonalAsync("RemovePersonalRuleForm", PersonalMindWords.RemoveTitle, null, item.Words,
            [PersonalMindWords.RemoveFrom(root), PersonalMindWords.RemoveLeavesWorkspace],
            "ConfirmRemovePersonalRule", PersonalMindWords.RemoveConfirm, PersonalMindWords.FolderTip(root));
        if (_windowClosed) return;
        if (!submitted) { RestorePersonalFocus("RemovePersonalRule", item.Id); return; }
        Task<bool> remove;
        try { remove = owner.RemovePersonalRuleAsync(item.Id, _windowLifetime.Token); }
        catch (Exception error) when (error is InvalidOperationException or ObjectDisposedException)
        {
            _personalNotice = PersonalMindWords.RemoveFailed;
            Refresh(this, EventArgs.Empty);
            return;
        }
        _personalBusy = true; _personalNotice = null;
        Refresh(this, EventArgs.Empty);
        PersonalMindCompletion = CompletePersonalAsync(async () =>
        {
            bool? removed = null;
            try { removed = await remove.ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* The line below says it was not removed. */ }
            return () =>
            {
                _personalBusy = false;
                _personalNotice = removed switch { true => PersonalMindWords.Removed, false => PersonalMindWords.RemoveMissing, _ => PersonalMindWords.RemoveFailed };
                if (removed == true) AnnounceWrite(new(RelateStore.PersonalStore, "a personal rule removed", DateTimeOffset.UtcNow, Source: RelateWriteSource.You));
                if (_personalKeepNotice is { } kept && item.Instances.Any(instance => instance.Revision == kept.Revision)) _personalKeepNotice = null;
                BeginPersonalRead();
            };
        });
    }

    /// <summary>One confirmation for an act on the personal mind: the exact words, what will happen and where, and two
    /// buttons. Cancel has the keyboard when it opens and is the default; Escape and closing the dialog cancel. The
    /// first line names the home folder as the screen writes it; <paramref name="folderTip"/> is the whole folder.</summary>
    private async Task<bool> ConfirmPersonalAsync(string name, string title, string? rule, string words, string[] lines, string confirmName,
        string confirmText, string folderTip)
    {
        var confirm = new Button { Name = confirmName, Content = confirmText };
        var cancel = new Button { Name = "CancelPersonalRule", Content = PersonalMindWords.Cancel, IsDefault = true };
        var header = new StackPanel { Spacing = 8, Children = { Label(title, 22) } };
        if (rule is not null) header.Children.Add(Label(rule, 12, Night.Secondary));
        var exact = new ScrollViewer
        {
            Focusable = true, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = new SelectableTextBlock { Name = "PersonalRuleExactWords", Text = words, TextWrapping = TextWrapping.Wrap }
        };
        Avalonia.Automation.AutomationProperties.SetName(exact, "Exact words");
        var notes = new StackPanel { Spacing = 6 };
        foreach (var line in lines)
        {
            var note = Label(line, 12, Night.Secondary);
            note.TextWrapping = TextWrapping.Wrap;
            if (notes.Children.Count == 0) { note.Name = "PersonalRuleHomeFolder"; ToolTip.SetTip(note, folderTip); }
            notes.Children.Add(note);
        }
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { confirm, cancel } };
        var panel = new Grid { Margin = new Thickness(20), RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto"), RowSpacing = 12,
            Children = { header, exact, notes, actions } };
        Grid.SetRow(exact, 1); Grid.SetRow(notes, 2); Grid.SetRow(actions, 3);
        var dialog = new Window { Title = title, Name = name, Width = 560, Height = 420, CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = panel };
        var submitted = false;
        dialog.Opened += (_, _) => cancel.Focus(NavigationMethod.Tab);
        dialog.KeyDown += (_, key) => { if (key.Key == Key.Escape) { key.Handled = true; dialog.Close(); } };
        confirm.Click += (_, _) => { submitted = true; dialog.Close(); };
        cancel.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(this);
        return submitted;
    }

    private void RestorePersonalFocus(string name, string? item = null)
    {
        var source = _memory.GetLogicalDescendants().OfType<Button>().FirstOrDefault(button => button.Name == name &&
            (item is null || button.Tag is PersonalItem tagged && tagged.Id == item));
        if (source is null || !UsableKeyboardFocus(source) || !source.Focus(NavigationMethod.Tab))
            _views[ReplayView.Memory].Focus(NavigationMethod.Tab);
    }
}
