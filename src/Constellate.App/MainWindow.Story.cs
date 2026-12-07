using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly Grid _storyContent = new() { ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("Auto,Auto"),
        ColumnSpacing = 14, RowSpacing = 14, Margin = new Thickness(24,12,24,20), MaxWidth = 960, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ScrollViewer _storyView = new() { Name = "WorkspaceStory", HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    internal const string ShowSummaryLabel = "Show summary", ShowGraphLabel = "Show the graph";
    /// <summary>A fresh workspace's line: its own, with nothing of the checkpoint demo's.</summary>
    internal const string FreshSubtitle = "No sessions yet · Start a session to begin.";
    private readonly Button _connections = new() { Name = "ShowConnections", Content = ShowSummaryLabel, HorizontalAlignment = HorizontalAlignment.Left };
    private readonly Button _returnToCheckpoint = new() { Name = "ReturnToCheckpoint", Content = "Back to checkpoint task", IsVisible = false };
    // The Workspace opens on the graph; the three summary cards are one click away.
    private bool _showConnections = true;
    private bool _storyInspecting;
    private ReplayScene? _storyScene;
    private string? _storyState;
    private ReplayView? _lastStoryView;
    // Review context keeps drafts/feedback visible; it never grants permission to Send or retry.
    private bool ConnectedFileReview => !_controller.IsReplay && _controller.View != ReplayView.Presence &&
        _controller.SelectionKind == ReplaySelectionKind.FileCandidate;
    // Fresh: nothing recorded here yet but the copies of the owner's personal memory, which every opened workspace receives.
    private bool FreshOwnedWorkspace => _workspace?.SupportsBriefs == true && !_controller.IsReplay &&
        _controller.View == ReplayView.Workspace && !CheckpointDemo.HasActivity(_controller.Document);
    private bool CanReturnToCheckpoint => _workspace is { CheckpointHistoryOnly: false } owner &&
        owner.BaselineStatus.State != BaselineGenerationState.NotStarted && _controller.IsConnected && !BrowsingArchive;

    private void ReturnToCheckpoint()
    {
        if (!CanReturnToCheckpoint) return;
        _showConnections = true;
        _storyInspecting = false;
        _workspaceMode = WorkspaceMode.Activity;
        if (_fullDetails) SetDetailLevel(false);
        _controller.ReturnToLiveWorkspace();
        _views[ReplayView.Workspace].Focus(NavigationMethod.Tab);
    }

    private void InspectStory(string id, bool words = false)
    {
        RevealInspector();
        if (words) _controller.SelectWords(id); else _controller.Select(id, InspectorTab.Inspector);
    }

    private void RefreshStory(bool animate = true)
    {
        var workspace = _controller.View == ReplayView.Workspace;
        var fresh = FreshOwnedWorkspace;
        if (workspace && _lastStoryView is { } previous && previous != ReplayView.Workspace && _controller.Selection is not null) _storyInspecting = true;
        _lastStoryView = _controller.View;
        // A fresh owned workspace has no graph yet; its start card stays the first screen.
        var story = workspace && !BrowsingTasks && !_fullDetails && (fresh || !_showConnections);
        SetSurfaceVisible(_storyView, story, animate);
        SetSurfaceVisible(_workspaceScroll, workspace && !story && !BrowsingTasks, animate);
        SetSurfaceVisible(_timeline, _controller.View == ReplayView.Timeline, animate);
        SetSurfaceVisible(_memory, _controller.View == ReplayView.Memory, animate);
        SetSurfaceVisible(_presence, _controller.View == ReplayView.Presence, animate);
        _connections.IsVisible = workspace && !BrowsingTasks && !_fullDetails && !fresh;
        // Each state names what the click gives.
        _connections.Content = _showConnections ? ShowSummaryLabel : ShowGraphLabel;
        // The graph at Essential is where "Back to checkpoint task" lands, so the button shows only away from it.
        var home = workspace && !BrowsingTasks && !_fullDetails && _showConnections;
        _returnToCheckpoint.IsVisible = CanReturnToCheckpoint && (!home || _controller.IsReplay ||
            _controller.LedgerSelection is { } selected && _controller.Scene.Artifacts.ContainsKey(selected));
        _footer.IsVisible = workspace && !story && !BrowsingTasks;
        _stage.RowDefinitions[2].Height = _footer.IsVisible ? GridLength.Auto : new GridLength(0);
        var readOnly = _controller.IsReplay || BrowsingArchive || (_workspace?.CheckpointHistoryOnly == true && !ConnectedFileReview);
        var unconfirmedCheck = _workspace?.BaselineCheckStatus.State == BaselineCheckState.Unconfirmed ||
            _workspace?.FixedCheckStatus.Recovery.State == BaselineCheckState.Unconfirmed;
        var unconfirmedWorkflow = _workspace?.BaselineStatus.State == BaselineGenerationState.Unconfirmed ||
            _workspace?.BaselineProposalStatus.State == BaselineProposalState.Unconfirmed ||
            _workspace?.FixedSourceStatus.State == FixedSourceGenerationState.Unconfirmed;
        var retainedDraft = !readOnly && !_controller.FeedAvailable && !string.IsNullOrEmpty(_input?.Text);
        var inspect = !story || _storyInspecting || _showAllowance || ConnectedFileReview || _input?.IsEnabled == true || retainedDraft;
        RefreshInspectorRail(inspect, animate);
        if (_input is not null) _input.IsVisible = !readOnly;
        if (_send is not null) _send.IsVisible = !readOnly;
        if (_dictation is not null) _dictation.IsVisible = !readOnly;
        _ruleMeaning.IsVisible = !story && !BrowsingTasks && _controller.View != ReplayView.Presence && _controller.Scene.Rules.Values.Any(rule => rule.Key == "import.checkpoint");
        _reviewHandover.IsVisible = _controller.View != ReplayView.Presence && !story && !BrowsingArchive;
        _ruleExplanation.IsVisible = _fullDetails && _ruleMeaning.IsVisible && _ruleMeaningIsPitch && _controller.Tab != InspectorTab.Conversation;
        var pitch = !fresh && !_fullDetails && workspace && story ? RuleChangePitch() : null;
        Avalonia.Automation.AutomationProperties.SetHelpText(_subtitle, pitch is null ? null : RuleExplanationText);
        _subtitle.Foreground = pitch is null ? Night.Secondary : Night.Text;
        _subtitle.FontWeight = pitch is null ? FontWeight.Normal : FontWeight.SemiBold;
        if (fresh)
            _subtitle.Text = _controller.FeedAvailable ? FreshSubtitle : "The ledger connection is unavailable. Session actions are disabled.";
        else if (!_fullDetails && (!workspace || story))
        {
            _subtitle.Text = workspace ? pitch ?? "What happened · what changed · what next" : _controller.View == ReplayView.Timeline
                ? "Recorded work in time. Select an item to inspect its evidence." : _controller.View == ReplayView.Memory
                ? "Rules and their recorded history." : _subtitle.Text;
        }
        if (!story) return;
        var state = string.Join("|", fresh, _workspace?.CheckpointHistoryOnly, _actionPending, _controller.CanCompose, _workspace?.NextWorkflowAction,
            _workspace?.ProposalReadyForComposer, _controller.IsReplay, _controller.FeedAvailable, _controller.IsSending, _actionNotice,
            ConnectedFileReview, unconfirmedCheck, _controller.HarnessFilter, _controller.SelectionKind, _controller.Selection, _live?.CanRetryFileAcknowledgement, _controller.ComposerReason,
            _workspace?.BaselineStatus.State, _workspace?.BaselineProposalStatus.State, _workspace?.FixedSourceStatus.State,
            string.Join(";", _controller.Scene.PendingProposals.Select(item => item.Id + ":" + item.State)),
            string.Join(";", _controller.Scene.FileCandidates.Values.Select(item => item.Id + ":" + item.Candidate.State + ":" + item.IsCurrentNote)));
        if (ReferenceEquals(_storyScene, _controller.Scene) && _storyState == state) return;
        _storyScene = _controller.Scene; _storyState = state;
        _storyContent.Children.Clear();
        var scene = _controller.Scene;
        var cardIndex = 0;
        StackPanel Card(string title)
        {
            var content = new StackPanel { Spacing = 9 };
            content.Children.Add(new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeight.SemiBold });
            var border = new Border { Background = Night.Panel, BorderBrush = Night.Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(18), Child = content };
            if (cardIndex < 2) Grid.SetColumn(border, cardIndex); else { Grid.SetRow(border, 1); Grid.SetColumnSpan(border, 2); }
            cardIndex++; _storyContent.Children.Add(border);
            return content;
        }
        void Text(StackPanel card, string text, bool strong = false) => card.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = strong ? Night.Text : Night.Secondary, FontWeight = strong ? FontWeight.SemiBold : FontWeight.Normal, FontSize = 14 });
        void ShowUnconfirmedTask(StackPanel card)
        {
            Text(card, "An attempt or its evidence is unconfirmed. Inspect the retained state; it will not be repeated automatically.");
            card.Children.Add(ActionButton("Inspect the unconfirmed task", () => { RevealInspector(); RefreshStory(); }));
        }
        if (fresh && _workspace is { } owner)
        {
            var demo = Card("Checkpoint demo");
            if (unconfirmedWorkflow) ShowUnconfirmedTask(demo);
            else
            {
                Text(demo, _actionNotice ?? "Try the importer recovery example to see a shared rule, coding sessions and their recorded checks.");
                if (owner.NextWorkflowAction == LiveWorkflowAction.Start) RenderCheckpointStart(owner, demo);
            }
            return;
        }
        var model = WorkspaceStory.Read(_controller.Document, scene, _controller.HarnessFilter);
        void Link(StackPanel card, string text, string id)
        {
            var button = ActionButton(text, () => InspectStory(id)); button.HorizontalAlignment = HorizontalAlignment.Left;
            ToolTip.SetTip(button, ReplayLabels.Tip(scene, id, false)); card.Children.Add(button);
        }
        var happened = Card("1  What happened");
        if (model.EarlierFailure is { } failure) Text(happened, "Earlier recorded importer check: " + ReplayLabels.Result(failure) + ". " + ReplayLabels.MissingRows(failure.Missing) + ".");
        if (model.Latest is { } result)
        {
            Text(happened, (model.CurrentInstructionChecked ? "Latest check linked to the current rule: " : "Recorded check of ImportBatch.cs: ") + ReplayLabels.Result(result) + ".", true);
            var recent = model.ObservedChecks.LastOrDefault();
            if (recent is not null && recent.Id != result.Id) Text(happened, "A more recently recorded file check also exists: " + ReplayLabels.Result(recent) + ". Inspect separately; it is not evidence that the current rule passed.");
            Text(happened, ReplayLabels.MissingRows(result.Missing) + ".");
        }
        else
        {
            foreach (var observed in model.ObservedChecks) { Text(happened, "Recorded check of ImportBatch.cs: " + ReplayLabels.Result(observed) + ". " + ReplayLabels.MissingRows(observed.Missing) + ".", true); Link(happened, "Inspect this recorded check", observed.Id); }
            Text(happened, model.Notice);
        }
        var changed = Card("2  What changed");
        if (model.Instruction is { } rule)
        {
            // R1 and R2 name the revisions only when the record holds exactly these two.
            var twoRevisions = model.EarlierInstruction is not null && scene.Ancestors(rule.Id).Count == 1;
            Text(changed, twoRevisions ? "Current rule · R2" : "Current rule", true); Text(changed, rule.Text ?? "Rule words are not reported.");
            var actualWords = rule.Basis == "user-stated" && rule.WordsId is { } wordId && scene.Words.TryGetValue(wordId, out var human) && human.Author == "you" && human.Text == rule.Text;
            Text(changed, actualWords ? SentenceCaption(scene.Words.GetValueOrDefault(rule.WordsId!)) + "." : rule.Basis == "agent-inferred" ? "An assumption, not a recorded human correction." : "Recorded basis: " + (rule.Basis ?? "not reported") + ". A matching human interaction is not reported.");
            if (rule.ImportedOrigins is { Count: > 0 }) Text(changed, "Imported history is also present; original imported states are source claims.");
            if (model.EarlierInstruction is { } earlier)
            {
                var holderCount = model.EarlierHolders.Count;
                if (holderCount > 0)
                    Text(changed, $"{holderCount} recorded session{(holderCount == 1 ? "" : "s")} received " + (twoRevisions ? "R1, the replaced rule." : "an earlier revision of this rule."));
                Link(changed, twoRevisions ? "Inspect R1" : "Inspect the earlier rule", earlier.Id);
            }
        }
        else Text(changed, "No current importer rule is reported in this selected record.");
        var next = Card("3  What next");
        if (_controller.HarnessFilter is not null) Text(next, "The filter changes which activity is shown. Existing task and approval permissions still apply.");
        var saved = _workspace?.CheckpointHistoryOnly == true;
        var pendingFiles = scene.FileCandidates.Values.Where(item => item.IsPending && item.IsCurrentNote).ToArray();
        var proposals = scene.PendingProposals.Where(item => item.Key == "import.checkpoint").ToArray();
        if (_controller.IsConnected && !_controller.FeedAvailable)
        {
            Text(next, "The ledger connection is unavailable. Actions remain disabled; your draft is kept.");
            if (model.Instruction is { } retained) Link(next, "Inspect the retained rule", retained.Id);
        }
        else if (_actionPending || _controller.IsSending) Text(next, "The current action is still in progress. Wait for its recorded outcome.");
        else if (unconfirmedWorkflow) ShowUnconfirmedTask(next);
        else if (_actionNotice is not null)
        {
            Text(next, _actionNotice);
            next.Children.Add(ActionButton("Inspect the retained task state", () => { RevealInspector(); RefreshStory(); }));
        }
        else if (ConnectedFileReview && _live?.CanRetryFileAcknowledgement == true)
        {
            Text(next, "The file approval acknowledgement is unconfirmed. Keep the original sentence; only explicit Retry repeats its retained acknowledgement.");
            next.Children.Add(ActionButton("Review the retained acknowledgement", () => { RevealInspector(); RefreshStory(); }));
        }
        else if (!_controller.IsReplay && pendingFiles.Length == 1)
        {
            var file = pendingFiles[0]; Text(next, "Review the current file edit. Its source and permission checks determine whether you may answer.");
            Text(next, _controller.FileCandidateReason(file));
            next.Children.Add(ActionButton("Review the file edit", () => { RevealInspector(); _controller.SelectFileCandidate(file.Id, InspectorTab.Inspector); }));
        }
        else if ((saved || _controller.IsReplay) && (pendingFiles.Length > 0 || proposals.Length > 0))
        {
            Text(next, _controller.IsReplay ? "A proposal or file edit is recorded. This saved/history view is read-only." : "A checkpoint proposal is recorded. This run cannot resume or approve it here.");
            if (pendingFiles.Length == 1) { var file = pendingFiles[0]; next.Children.Add(ActionButton("Inspect the recorded file edit", () => { RevealInspector(); _controller.SelectFileCandidate(file.Id, InspectorTab.Inspector); })); }
            else if (proposals.Length == 1) Link(next, "Inspect the recorded proposal", proposals[0].Id);
            else Text(next, "Several items need separate review in the recorded evidence.");
        }
        else if (saved || _controller.IsReplay)
        {
            // The read-only caveat for recorded history is kept at Full detail, under the header.
            Text(next, saved ? "Saved checkpoint generation cannot resume here. Inspect its recorded result." : model.Latest is not null ? "Follow the recorded result back to where it came from." : "Inspect the recorded evidence.");
            if (model.Latest is { } latest) Link(next, model.HumanSentence is not null
                ? PackagedRecording ? "Inspect result → recorded sentence" : "Inspect result → " + ReplayLabels.OwnerSentence(model.HumanSentence)
                : "Inspect the importer check", latest.Id);
            else if (model.ObservedChecks.Count > 0) next.Children.Add(ActionButton("Inspect recorded checks", () => _controller.SetView(ReplayView.Timeline)));
            else if (model.Instruction is { } instruction) Link(next, "Inspect the rule", instruction.Id);
        }
        else if (_workspace?.ProposalReadyForComposer == true && proposals.Length == 1 && proposals[0] is { } proposal)
        {
            Text(next, "Review the proposal in Inspector. Approve rule saves your exact sentence.");
            var answer = ActionButton("Review and answer the proposal", () => { RevealInspector(); _controller.Select(proposal.Id, InspectorTab.Inspector); if (_input is { IsEnabled: true } input) input.Focus(); }); next.Children.Add(answer);
        }
        else if (pendingFiles.Length > 0 || proposals.Length > 0)
        {
            Text(next, "A pending item is recorded. Review its evidence; permission to approve is not established by this view.");
            if (proposals.Length == 1) Link(next, "Inspect the proposal", proposals[0].Id);
        }
        else if (unconfirmedCheck)
        {
            Text(next, "The check outcome is unconfirmed. Review its details and receipt status.");
            var details = ActionButton("Review check details", () =>
            {
                RevealInspector();
                _showCheckFacts = true;
                _controller.SetTab(InspectorTab.Inspector);
            });
            details.Name = "ReviewUnconfirmedCheckButton";
            next.Children.Add(details);
        }
        else
        {
            var action = _workspace?.NextWorkflowAction;
            var name = action switch { LiveWorkflowAction.Start => "StartTaskButton", LiveWorkflowAction.InspectBaseline => "ReviewBaselineButton", LiveWorkflowAction.InspectFixed => "ReviewFixedButton", LiveWorkflowAction.Propose => "ProposeRevisionButton", LiveWorkflowAction.Fix => "GenerateFixedSourceButton", _ => null };
            var existing = name is null ? null : _details.GetLogicalDescendants().OfType<Button>().FirstOrDefault(button => button.Name == name && button.IsEnabled);
            if (existing is not null)
            {
                Text(next, "Continue the current task through its existing review and permission checks.");
                var button = ActionButton(existing.Content is TextBlock label ? label.Text ?? "Review the next task step" : existing.Content as string ?? "Review the next task step", () =>
                {
                    var current = _details.GetLogicalDescendants().OfType<Button>().FirstOrDefault(item => item.Name == name && item.IsEnabled);
                    if (current is not null) { RevealInspector(); current.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); }
                }); next.Children.Add(button);
            }
            else if (model.Latest is { } latest) { Text(next, "Inspect the recorded result. Further task readiness is not established by this check alone."); Link(next, "Inspect the importer check", latest.Id); }
            else Text(next, "A next task action is not reported. Inspect the rule or the graph; no approval or success is inferred.");
        }
        // The limits of a linked, current check are a caveat: Essential leaves them to Full detail, under the header.
        // A notice that explains missing or earlier evidence is the story itself and stays.
        var caveatOnly = model.Latest is not null && model.CurrentInstructionChecked;
        if ((_controller.HarnessFilter is null || model.Latest is not null) && !caveatOnly) Text(next, model.Notice);
    }
}
