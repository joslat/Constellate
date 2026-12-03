using Avalonia.Threading;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private Task _memoryActionTask = Task.CompletedTask;
    private bool _memoryPending;
    private (string Revision, RuleRetentionStatus Status)? _retentionStatus;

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
        if (_workspace is null || _actionPending || _memoryPending || _controller.View != ReplayView.Memory || !_memory.IsWorkspaceScope) return;
        _retentionStatus = null;
        BeginLiveAction("Saving rule retention…", async ct =>
        {
            var result = await _workspace.SetRuleRetentionAsync(revision, pinned, ct).ConfigureAwait(false);
            return () => _retentionStatus = (revision, result);
        });
    }

    private void BeginMemoryAction(string? question, bool retry)
    {
        if (_windowClosed || _actionPending || _memoryPending || _controller.View != ReplayView.Memory || !_memory.IsWorkspaceScope || _workspace is null || !_workspace.MemoryEnabled ||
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
        foreach (var rule in _controller.Scene.Rules.Values.Where(rule => rule.WordsId == source.InteractionId))
            Link("Recorded rule · " + rule.Key, rule.Id);
    }
}
