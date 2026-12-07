using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private Task _memoryActionTask = Task.CompletedTask;
    private bool _memoryPending;
    private (string Revision, RuleRetentionStatus Status)? _retentionStatus;

    /// <summary>Offers the Memory Navigator's read-only "Git history" scope for one or more stores derived from Git, the first shown first.</summary>
    internal void AttachBuildHistory(params IBuildHistorySource[] sources) => _memory.SetBuildHistory(sources);

    // The header above the Memory view's Git history scope. Those stores are derived from Git commits and are not the
    // workspace ledger, so the ledger's heading, its importer explanation and "Recorded, not inferred" do not stand there.
    internal const string GitHistoryHeading = "Agent instructions in Git history";
    internal const string GitHistorySubtitle = "Read-only stores derived from Git commits. This is not the workspace ledger.";
    internal const string GitHistorySource = "Derived from Git. No session, agent or person is recorded in these stores.";
    internal const string GitHistoryHeadingTip = "Stores derived from Git commits, opened read-only. They are not this workspace's ledger.";
    private bool _gitHistoryHeader;
    private string? _ledgerSubtitle;
    private object? _ledgerHeadingTip;
    // The connection notice and a feed error as the ledger's source line appends them, at Full detail and at Essential.
    private string _sourceNoticesFull = "";
    private string _sourceNoticesEssential = "";

    // The header update keeps the subtitle and the heading's tooltip from one pass to the next at Full detail. So the
    // ledger's are put back before each pass and the Git history words are applied after it: leaving the scope shows
    // what stood before.
    private void RestoreLedgerHeader()
    {
        if (!_gitHistoryHeader) return;
        _gitHistoryHeader = false;
        _subtitle.Text = _ledgerSubtitle;
        ToolTip.SetTip(_heading, _ledgerHeadingTip);
    }

    private void ApplyGitHistoryHeader()
    {
        if (_controller.View != ReplayView.Memory || !_memory.IsBuildScope && !ApplyPersonalHeader()) return;
        if (!_memory.IsBuildScope) return;
        _ledgerSubtitle = _subtitle.Text;
        _ledgerHeadingTip = ToolTip.GetTip(_heading);
        _gitHistoryHeader = true;
        _heading.Text = GitHistoryHeading;
        ToolTip.SetTip(_heading, GitHistoryHeadingTip);
        _subtitle.Text = GitHistorySubtitle;
        // A live user still sees that the ledger connection failed: the same notice and error lines follow the Git sentence.
        _source.Text = GitHistorySource + (_fullDetails ? _sourceNoticesFull : _sourceNoticesEssential);
        _ruleMeaning.IsVisible = false;
    }

    private void UpdateRuleRetention()
    {
        var owned = !_windowClosed && _workspace is not null && !_controller.IsReplay && _controller.View == ReplayView.Memory;
        var attempt = owned ? _workspace!.UnconfirmedRuleRetention : null;
        var selection = _controller.LedgerSelection;
        var notice = _retentionStatus is { } result && result.Revision == selection ? result.Status switch
        {
            RuleRetentionStatus.Saved => "Retention change saved.",
            RuleRetentionStatus.FeedUnavailable when attempt is null => "Retention change saved.",
            RuleRetentionStatus.FeedUnavailable => "Retention change saved. Waiting for the ledger to refresh.",
            RuleRetentionStatus.Refused => "The workspace could not apply this retention change. Review the current rule.",
            _ => null
        } : null;
        if (attempt is not null && _controller.FeedAvailable && !_actionPending)
            notice = attempt.Revision == selection ? "Retention change is unconfirmed. Retry keeps the original action."
                : "Return to the revision with the unconfirmed retention change to retry.";
        _memory.SetRetention(owned, _actionPending || _memoryPending || !_controller.FeedAvailable, attempt?.Revision, attempt?.Pinned == true, notice);
    }

    private void BeginRuleRetention(string revision, bool pinned)
    {
        if (_workspace is null || _actionPending || _memoryPending || _controller.View != ReplayView.Memory || !_memory.IsWorkspaceList) return;
        _retentionStatus = null;
        BeginLiveAction("Saving rule retention…", async ct =>
        {
            var result = await _workspace.SetRuleRetentionAsync(revision, pinned, ct).ConfigureAwait(false);
            return () => _retentionStatus = (revision, result);
        });
    }

    private void RenderGiveRule(RuleNode rule)
    {
        if (BrowsingArchive || _workspace is not { } owner || owner.RuleDeliveryTarget(rule) is not { } recipient) return;
        var button = ActionButton("Give to session…", () => OpenGiveRule(owner, rule, recipient));
        button.Name = "GiveRuleToSession";
        button.Tag = rule.Id;
        button.IsEnabled = _sessionCommandAction.IsCompleted;
        _details.Children.Add(button);
    }

    private async void OpenGiveRule(LiveWorkspaceSession owner, RuleNode rule, SessionNode recipient)
    {
        if (_windowClosed || !_sessionCommandAction.IsCompleted || owner.RuleDeliveryTarget(rule)?.Id != recipient.Id) return;
        var confirm = new Button { Name = "ConfirmGiveRule", Content = "Give these words" };
        var cancel = new Button { Content = "Cancel" };
        var header = new StackPanel
        {
            Spacing = 8, Children =
            {
                Label("Give to session", 22),
                Label(ReplayLabels.Session(_controller.Scene, recipient.Id) + " · Claude Code · " +
                    ReplayTime.Format(recipient.Started, seconds: true), 13),
                Label(recipient.Id, 11, Night.Secondary),
                Label("This sends these exact words as a new turn.", 12, Night.Secondary),
                Label(rule.Key, 12, Night.Secondary)
            }
        };
        var words = new ScrollViewer
        {
            Focusable = true, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            Content = new SelectableTextBlock { Name = "RuleDeliveryWords", Text = rule.Text, TextWrapping = TextWrapping.Wrap }
        };
        Avalonia.Automation.AutomationProperties.SetName(words, "Exact rule words");
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { confirm, cancel } };
        var panel = new Grid { Margin = new Thickness(20), RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 12,
            Children = { header, words, actions } };
        Grid.SetRow(words, 1);
        Grid.SetRow(actions, 2);
        var dialog = new Window { Title = "Give to session", Name = "GiveRuleForm", Width = 520, Height = 400,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = panel };
        var submitted = false;
        dialog.Opened += (_, _) => cancel.Focus(NavigationMethod.Tab);
        dialog.KeyDown += (_, key) => { if (key.Key == Key.Escape) { key.Handled = true; dialog.Close(); } };
        confirm.Click += (_, _) => { submitted = true; dialog.Close(); };
        cancel.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(this);
        if (_windowClosed) return;
        if (!submitted)
        {
            var source = _details.Children.OfType<Button>().FirstOrDefault(button => button.Name == "GiveRuleToSession" && Equals(button.Tag, rule.Id));
            if (source is null || !UsableKeyboardFocus(source) || !source.Focus(NavigationMethod.Tab))
                _tabs[InspectorTab.Inspector].Focus(NavigationMethod.Tab);
            return;
        }
        _ = SubmitOwnedCommand(owner, recipient, rule.Text, false, rule);
        _controller.Select(recipient.Id, InspectorTab.Inspector);
    }

    private void BeginMemoryAction(string? question, bool retry)
    {
        if (_windowClosed || _actionPending || _memoryPending || _controller.View != ReplayView.Memory || !_memory.IsWorkspaceList || _workspace is null || !_workspace.MemoryEnabled ||
            !_controller.IsConnected || !_controller.FollowingLive || !_controller.FeedAvailable) return;
        var admission = new TaskCompletionSource<Task<MemorySearchSnapshot>>(TaskCreationOptions.RunContinuationsAsynchronously);
        // Publish the actual window workflow before the owner can invoke any supplied provider callback.
        _memoryActionTask = Task.Run(async () =>
        {
            try { await (await admission.Task.ConfigureAwait(false)).ConfigureAwait(false); }
            catch (OperationCanceledException) { /* Owner retains the cancelled outcome and exact question. */ }
            catch (Exception error) when (error is not OutOfMemoryException) { /* Owner retains a sanitized unavailable state. */ }
            if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
            {
                if (_windowClosed) return;
                _memoryPending = false; Refresh(this, EventArgs.Empty);
            });
        });
        ActionCompletion = _memoryActionTask;
        _memoryPending = true;
        try
        {
            // Admission reads the UI-owned clock here; the owner's original operation itself runs off UI.
            admission.SetResult(retry ? _workspace.RetryMemoryIndexAsync(_windowLifetime.Token)
                : _workspace.SearchMemoryAsync(question ?? "", _windowLifetime.Token));
        }
        catch (Exception error) { admission.SetException(error); }
        Refresh(this, EventArgs.Empty);
    }

    private void RenderRecordedTurn()
    {
        if (_controller.SelectedRecordedTurn is not { } source)
        {
            DetailTitle("Recorded words");
            if (_controller.Selection is { } id && _controller.Scene.Words.TryGetValue(id, out var words))
            {
                Detail(words.Text); FullDetail(words.Id); Detail(RecordedAuthorPrefix + words.Author + " · captured " + words.At.ToString("O"));
                Detail("Canonical source provenance: not reported. " + _controller.Document.OriginLabel);
            }
            else Detail("This source is not available at the current clock position.");
            return;
        }
        DetailTitle("Recorded source turn");
        Detail(source.Text);
        Detail(RecordedAuthorPrefix + source.Author + " · source basis: " + source.How);
        Detail("Captured: " + source.InteractionAt.ToString("O"));
        Detail("Workspace: " + source.Workspace);
        FullDetail("Session: " + (source.Session ?? "not reported"));
        FullDetail("Interaction: " + source.InteractionId);
        FullDetail("Source: " + source.SourceId + " · event " + source.Sequence);
        FullDetail((_controller.Document.RecordingContext is null ? "Receipt: " : "Replay receipt: ") + source.ReceiptId);
        var original = _controller.Document.SourceRecording?.FirstOrDefault(record => record.Event.SourceId == source.SourceId);
        if (original is not null) FullDetail("Original source receipt: " + original.Receipt.Id);
        Detail("A search result is not an approval or a delivery.");
        if (source.Kind == SceneKind.TurnEnded && source.Session is { } sessionId && _controller.Scene.Sessions.TryGetValue(sessionId, out var session))
        {
            // The chat opens at this turn, selected, wherever the turn was chosen: the Timeline, the Workspace, Memory or a link.
            var conversation = ActionButton("Open in Conversation", () => OpenConversation(session, (SceneKind.TurnEnded, source.InteractionId)));
            conversation.Name = "OpenRecordedTurnConversation";
            _details.Children.Add(conversation);
        }
        foreach (var rule in _controller.Scene.Rules.Values.Where(rule => rule.WordsId == source.InteractionId))
            Link("Recorded rule · " + rule.Key, rule.Id);
    }
}
