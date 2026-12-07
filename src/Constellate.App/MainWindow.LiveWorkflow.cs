using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly LiveWorkspaceSession? _workspace;
    private readonly CancellationTokenSource _windowLifetime = new();
    private bool _windowClosed;
    private bool _actionPending;
    private string? _actionNotice;
    private bool _inspectionUnavailable;
    private bool _showSourcePreview;
    private bool _showCheckFacts;
    private BaselineInspection? _baselineInspection;
    private FixedSourceInspection? _fixedInspection;
    internal Task ActionCompletion { get; private set; } = Task.CompletedTask;

    // The window retains its original wait, but the caller still owns the entire workspace.
    // Completion never needs a live dispatcher: queued control updates are guarded after close.
    private void BeginLiveAction(string notice, Func<CancellationToken, Task<Action?>> operation, bool allowPresence = false, bool allowArchive = false)
    {
        if (_windowClosed || _actionPending || _controller.IsReplay || !_controller.FeedAvailable ||
            !allowPresence && _controller.View == ReplayView.Presence || !allowArchive && BrowsingArchive) return;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ActionCompletion = completion.Task;
        _actionPending = true; _actionNotice = notice;
        Refresh(this, EventArgs.Empty);
        _ = CompleteLiveActionAsync(completion, operation);
    }

    private async Task CompleteLiveActionAsync(TaskCompletionSource completion, Func<CancellationToken, Task<Action?>> operation)
    {
        Action? update = null;
        string? errorNotice = null;
        try { update = await operation(_windowLifetime.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (_windowLifetime.IsCancellationRequested)
        { errorNotice = "Action interrupted. Its original outcome is retained."; }
        catch (Exception error) when (error is not OutOfMemoryException)
        { errorNotice = "Action not confirmed. No work was repeated. Your draft is kept."; }
        catch (Exception error) { completion.TrySetException(error); return; }
        try
        {
            if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
            {
                if (_windowClosed) return;
                update?.Invoke();
                _actionPending = false; _actionNotice = errorNotice;
                Refresh(this, EventArgs.Empty);
            });
            completion.TrySetResult();
        }
        catch (Exception error) { completion.TrySetException(error); }
    }

    private void CloseConnection()
    {
        _windowClosed = true;
        if (_workspace is not null) _workspace.OwnedBriefActivityChanged -= OnOwnedBriefActivityChanged;
        _allowanceClock?.Stop();
        Exception? failure = null;
        try { _windowLifetime.Cancel(); }
        catch (Exception error) when (error is not OutOfMemoryException) { failure = error; }
        // Both original tasks are obtained before any await, even if cancellation callbacks failed.
        var feed = _live?.DisposeAsync().AsTask() ?? Task.CompletedTask;
        ConnectionShutdown = DrainWindowAsync(feed, Task.WhenAll(ActionCompletion, _memoryActionTask, _endBriefAction, _briefAction, _sessionCommandAction), failure);
    }

    private async Task DrainWindowAsync(Task feed, Task action, Exception? cancellationFailure)
    {
        try
        {
            try { await Task.WhenAll(feed, action).ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException)
            { throw new IOException("Window connection cleanup was not fully confirmed.", cancellationFailure ?? error); }
            if (cancellationFailure is not null) throw new IOException("Window cancellation was not fully confirmed.", cancellationFailure);
        }
        finally { _windowLifetime.Dispose(); }
    }

    private void WorkflowButton(string name, string text, Action action, bool enabled = true, StackPanel? parent = null,
        bool allowPresence = false, bool allowArchive = false)
    {
        var button = ActionButton(text, () =>
        {
            if (!_windowClosed && !_actionPending && !_controller.IsReplay && _controller.FeedAvailable && enabled &&
                (allowPresence || _controller.View != ReplayView.Presence) && (allowArchive || !BrowsingArchive)) action();
        });
        button.Name = name;
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        button.IsEnabled = enabled && !_windowClosed && !_actionPending && !_controller.IsReplay && _controller.FeedAvailable &&
            (allowPresence || _controller.View != ReplayView.Presence) && (allowArchive || !BrowsingArchive);
        (parent ?? _details).Children.Add(button);
    }

    private (ReplayDocument Document, bool Recorded)? _recordedCheckpointDemo;

    /// <summary>
    /// Where the checkpoint demo's lines belong (its task, "Start checkpoint task", and the Control line): a live workspace the
    /// demo applies to (<see cref="LiveWorkspaceSession.CheckpointDemoApplies"/>), or a recording or borrowed ledger that holds
    /// one of the demo's rules. A decision for the workspace, not the selected time.
    /// </summary>
    private bool CheckpointDemoApplies => _workspace is { } owner ? owner.CheckpointDemoApplies : CheckpointDemoRecorded;

    /// <summary>
    /// Where the demo's story buttons ("1 Proposal waits", "2 Rule changed", "3 Fix passes") show: where the demo applies and
    /// its story is in the record, so there is a recorded moment to go to. A fresh workspace where the demo could still be
    /// started has none yet, and a workspace of the owner's own briefs never shows them (7 December walkthrough).
    /// </summary>
    private bool StoryMomentsShown => CheckpointDemoApplies && CheckpointDemoRecorded;

    /// <summary>The record (the ledger and the shared mind, through its latest event) holds one of the demo's rules.</summary>
    private bool CheckpointDemoRecorded
    {
        get
        {
            var document = _controller.Document;
            if (_recordedCheckpointDemo is { } known && ReferenceEquals(known.Document, document)) return known.Recorded;
            // Following live, the scene on screen is the record through its latest event already.
            var recorded = CheckpointDemo.Recorded(_controller.IsConnected && _controller.FollowingLive ? _controller.Scene : document.LiveAtFence());
            _recordedCheckpointDemo = (document, recorded);
            return recorded;
        }
    }

    private void RenderCheckpointStart(LiveWorkspaceSession workspace, StackPanel? parent = null) =>
        WorkflowButton(parent is null ? "StartTaskButton" : "StoryStartCheckpointTask", "Start checkpoint task",
            () =>
            {
                if (parent is not null) RevealInspector();
                BeginLiveAction("Generating the initial files\u2026", async ct =>
                { await workspace.GenerateBaselineOnceAsync(ct).ConfigureAwait(false); return null; });
            }, parent: parent);

    private void RenderLiveWorkflow()
    {
        if (_workspace is null) return; // A borrowed ledger keeps its composer, but has no generation/check authority.
        Section("CHECKPOINT TASK");
        if (_actionPending) Detail(_actionNotice ?? "Working…");
        else if (_actionNotice is not null) Detail(_actionNotice);
        if (_controller.IsReplay) Detail(_workspace.CheckpointHistoryOnly ? "Saved run · read-only; this run cannot resume here."
            : "History is read-only. Return to the latest connected record before acting.");
        else if (!_controller.FeedAvailable) Detail("The ledger connection is unavailable. Actions are disabled.");
        if (_workspace.CheckpointHistoryOnly)
        {
            Detail("Saved run; generation unavailable; history preserved.");
            FullDetail("Checkpoint history is preserved. This app instance cannot continue the earlier checkpoint run. Use a new workspace to start a new demo.");
        }
        var next = _workspace.NextWorkflowAction;
        switch (next)
        {
            case LiveWorkflowAction.Start:
                Detail("Generate the importer and control files, then stop for your review.");
                RenderCheckpointStart(_workspace);
                break;
            case LiveWorkflowAction.InspectBaseline:
                RenderSourceReview(fixedSource: false);
                break;
            case LiveWorkflowAction.Propose:
                WorkflowButton("ProposeRevisionButton", "Ask for a rule proposal", () => BeginLiveAction("Checking the failed result and preparing a proposal…", async ct =>
                { await _workspace.ProposeBaselineRevisionOnceAsync(ct).ConfigureAwait(false); return null; }));
                break;
            case LiveWorkflowAction.Fix:
                Detail("Your recorded sentence is the current rule. Continue with the original fresh chat using the task id.");
                WorkflowButton("GenerateFixedSourceButton", "Continue with the approved rule", () => BeginLiveAction("Generating the corrected importer…", async ct =>
                { await _workspace.GenerateFixedSourceOnceAsync(ct).ConfigureAwait(false); return null; }));
                break;
        }
        if (next == LiveWorkflowAction.InspectFixed) RenderSourceReview(fixedSource: true);
        var baseline = _workspace.BaselineStatus;
        var proposal = _workspace.BaselineProposalStatus;
        var fixedStatus = _workspace.FixedSourceStatus;
        if (fixedStatus.State == FixedSourceGenerationState.Unconfirmed)
            Detail("No corrected source was confirmed. This attempt has no corrected file to check.");
        else if (baseline.State == BaselineGenerationState.Unconfirmed || proposal.State == BaselineProposalState.Unconfirmed)
            Detail("Generation or its evidence is not confirmed. This original attempt will not be repeated.");
        if (proposal.State == BaselineProposalState.AwaitingHumanReview && next == LiveWorkflowAction.None &&
            fixedStatus.State == FixedSourceGenerationState.NotStarted)
            Detail("Review the proposal in Inspector. Approve rule saves your exact sentence.");
        var final = _workspace.FixedCheckStatus;
        var baselineCheck = _workspace.BaselineCheckStatus;
        if (baselineCheck.State != BaselineCheckState.NotStarted)
        {
            var toggle = ActionButton("", () => { _showCheckFacts = !_showCheckFacts; Refresh(this, EventArgs.Empty); });
            toggle.Name = "TaskCheckFactsButton"; toggle.HorizontalAlignment = HorizontalAlignment.Stretch;
            toggle.HorizontalContentAlignment = HorizontalAlignment.Left;
            toggle.Content = new TextBlock { Text = (_showCheckFacts ? "▾ " : "▸ ") + "Checks · baseline " + CheckSummary(baselineCheck) +
                (final.Recovery.State == BaselineCheckState.NotStarted ? "" : " · corrected " + CheckSummary(final.Recovery)), TextWrapping = TextWrapping.Wrap };
            _details.Children.Add(toggle);
            if (_showCheckFacts)
            {
                var facts = new StackPanel { Name = "TaskCheckFactsDetails", Spacing = 10 };
                RenderRecovery(facts, "BASELINE CHECK", baselineCheck, _workspace.BaselineCheckReceipt?.Event.Payload.GetProperty("Check").GetProperty("id").GetString());
                RenderRecovery(facts, "CORRECTED CHECK", final.Recovery, _workspace.FixedCheckReceipt?.Event.Payload.GetProperty("Check").GetProperty("id").GetString());
                if (final.Recovery.State != BaselineCheckState.NotStarted)
                    RecoveryText(facts, "Path to your sentence: " + Confirmation(final.TraceConfirmed) + ". Control and stale-holder audit: " + Confirmation(final.StaleConfirmed) + ".");
                _details.Children.Add(facts);
            }
        }
        if (!_controller.IsReplay && _controller.Tab == InspectorTab.Inspector)
        {
            var importer = _fixedInspection?.Importer ?? _baselineInspection?.Importer;
            var control = _fixedInspection?.Control ?? _baselineInspection?.Control;
            if (importer is not null && control is not null)
            {
                if (_showSourcePreview)
                {
                    Section(_fixedInspection is null ? "REVIEWED BASELINE FILES" : "REVIEWED CORRECTED FILES");
                    SourcePreview("ImportBatch.cs", "Importer · the recovery check tests this file.", "ImporterSourcePreview", importer);
                    SourcePreview("SummaryExport.cs", "Control · the independent exporter stays the same.", "ControlSourcePreview", control);
                    WorkflowButton("HideSourcePreviewButton", "Hide files", () => { _showSourcePreview = false; Refresh(this, EventArgs.Empty); });
                }
                else if (next is not LiveWorkflowAction.InspectBaseline and not LiveWorkflowAction.InspectFixed)
                    WorkflowButton("ShowReviewedFilesButton", "Show reviewed files", () => { _showSourcePreview = true; Refresh(this, EventArgs.Empty); });
            }
        }
        Divider();
    }

    private void RenderSourceReview(bool fixedSource)
    {
        var inspected = fixedSource ? _fixedInspection is not null : _baselineInspection is not null;
        Detail(fixedSource ? "The corrected ImportBatch.cs is ready. Review it with the original SummaryExport.cs." : "The initial importer and control await inspection.");
        WorkflowButton(fixedSource ? "ReviewFixedButton" : "ReviewBaselineButton", fixedSource ? "Review corrected files" : "Review immutable files", () =>
            BeginLiveAction("Verifying the immutable files…", async ct =>
            {
                try
                {
                    if (fixedSource) _fixedInspection = await _workspace!.GetFixedSourceInspectionAsync(ct).ConfigureAwait(false);
                    else _baselineInspection = await _workspace!.GetBaselineInspectionAsync(ct).ConfigureAwait(false);
                    return () => { _showSourcePreview = true; _controller.SetTab(InspectorTab.Inspector); };
                }
                catch
                {
                    _baselineInspection = null; _fixedInspection = null;
                    _inspectionUnavailable = true; throw;
                }
            }), !_inspectionUnavailable);
        if (_inspectionUnavailable) Detail("Source inspection is unavailable. These files cannot be run here.");
        if (!inspected || !_showSourcePreview || _controller.Tab != InspectorTab.Inspector || _inspectionUnavailable) return;
        Detail("The local check compiles these reviewed files, stops the importer before writing row 17, then resumes it and measures the recovered rows.");
        WorkflowButton(fixedSource ? "RunFixedCheckButton" : "RunBaselineCheckButton", "Run local recovery check", () =>
            BeginLiveAction("Running the inspected files locally and confirming the result…", async ct =>
            {
                if (fixedSource) await _workspace!.RunFixedCheckAfterInspectionOnceAsync(_fixedInspection!, ct).ConfigureAwait(false);
                else await _workspace!.RunBaselineCheckAfterInspectionOnceAsync(_baselineInspection!, ct).ConfigureAwait(false);
                return () => _showSourcePreview = false;
            }));
    }

    private void RenderRecovery(StackPanel panel, string title, BaselineCheckStatus check, string? id)
    {
        if (check.State == BaselineCheckState.NotStarted) return;
        RecoveryText(panel, title);
        RecoveryText(panel, check.MeasurementAvailable == true
            ? (check.Passed == true ? "Passed" : "Failed") + " · " + check.RowCount + " rows recovered. " +
                ReplayLabels.MissingRows(check.Missing)
            : "Measurement: not reported.");
        RecoveryText(panel, "Recording receipt: " + Confirmation(check.ReceiptConfirmed) + ". Canonical result: " + Confirmation(check.CanonicalConfirmed) +
            ". Displayed result: " + Confirmation(check.ProjectionConfirmed) + ".");
        if (check.State == BaselineCheckState.Unconfirmed) RecoveryText(panel, "Outcome not fully confirmed. This check will not be posted again.");
        if (id is not null && check.CanonicalConfirmed == true && check.ProjectionConfirmed == true)
            WorkflowButton(title == "BASELINE CHECK" ? "InspectBaselineCheckButton" : "InspectFixedCheckButton", "Inspect recorded result", () =>
            { _showCheckFacts = false; _controller.Select(id, InspectorTab.Inspector); }, parent: panel);
    }

    private static void RecoveryText(StackPanel panel, string text) => panel.Children.Add(new TextBlock
        { Text = text, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap, LineHeight = 20 });
    private static string CheckSummary(BaselineCheckStatus check) => (check.MeasurementAvailable == true
        ? (check.Passed == true ? "passed, " : "failed, ") + check.RowCount + " rows" : "measurement not reported") +
        (check.State == BaselineCheckState.Recorded ? "" : " · not fully confirmed");

    private void SourcePreview(string title, string role, string name, BaselineInspectionSource source)
    {
        Section(title);
        Detail(role);
        FullDetail("Artifact: " + source.ArtifactId);
        FullDetail("SHA-256: " + source.Digest);
        RenderSourceText(name, source.GetVerifiedBytes(), source.CanonicalSequence);
    }

    private void RenderSourceText(string name, ReadOnlySpan<byte> bytes, long? sequence, StackPanel? parent = null)
    {
        string text; var format = "UTF-8";
        try { text = new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException) { text = Convert.ToHexString(bytes); format = "hexadecimal"; Detail("This file is shown as hexadecimal because it is not valid UTF-8.", parent: parent); }
        Detail(bytes.Length + " verified bytes · " + format + (sequence is { } seq ? " · canonical sequence " + seq : ""),
            literal: true, fullOnly: true, parent: parent);
        var preview = new TextBox { Name = name, Text = text, IsReadOnly = true, AcceptsReturn = true, FontFamily = Night.Mono,
            FontSize = 11, MinHeight = 140, MaxHeight = 200, TextWrapping = TextWrapping.NoWrap };
        Avalonia.Automation.AutomationProperties.SetName(preview, "Recorded source code");
        ScrollViewer.SetHorizontalScrollBarVisibility(preview, ScrollBarVisibility.Auto);
        (parent ?? _details).Children.Add(preview);
    }

    private static string Confirmation(bool? fact) => fact == true ? "confirmed" : fact == false ? "not confirmed" : "not reported";
}
