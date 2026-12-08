using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly TextBlock _ruleMeaning = new() { Name = "RuleMeaning", FontSize = 12, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap };
    // Full-detail copy of the explanation, in the Inspector, so the header height does not change with the level.
    private readonly TextBlock _ruleExplanation = new() { Name = "RuleExplanation", FontSize = 12, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private const string RuleExplanationText = "Explanation: the importer writes rows and saves its position. If the position is saved before its row, a restart can skip that row. The exact rule is shown separately.";
    private bool _ruleMeaningIsPitch;
    // Caveats that Essential leaves out of the header and footer, listed in the Inspector at Full detail.
    private readonly TextBlock _fullCaveats = new() { Name = "FullDetailCaveats", FontSize = 12, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TextBlock _historyState = new() { Name = "HistoryState", FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap };
    private readonly Button _resultAction = new() { Name = "InspectPassingResult", HorizontalAlignment = HorizontalAlignment.Left };
    private readonly Border _selectionLead = new() { Name = "SelectedEvidenceFirst", IsVisible = false, Padding = new Thickness(12), Background = Night.Raised,
        BorderBrush = Night.Strong, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6) };
    private (ReplayScene? Scene, string? Selection, ReplaySelectionKind Kind, SceneKind? Observation, bool Comparison) _leadKey;
    private bool _showComparison;
    private string _sourceFull = "";
    private string _sourceEssential = "";
    private bool PackagedRecording => _controller.Document.RecordingContext is not null;
    private string SentenceCaption(WordsNode? words) => PackagedRecording ? "Recorded sentence" : ReplayLabels.OwnerSentenceTitle(words);
    private string RecordedAuthorPrefix => PackagedRecording ? "Source author label: " : "Author: ";

    private void ReturnToLatest()
    {
        if (_controller.IsConnected) _controller.ReturnToLive();
        else _controller.Seek(_controller.Document.LastSequence); // Latest loaded record, never live authority.
    }

    private void RefreshComprehension(bool animate = true)
    {
        RestoreLedgerHeader();
        var scene = _controller.Scene;
        var newer = _controller.Document.Events.Count(item => item.Seq > scene.Seq);
        var latest = _controller.IsConnected && _controller.FollowingLive;
        var savedRun = _workspace?.CheckpointHistoryOnly == true;
        var resumeLive = _controller.IsConnected && !latest && !savedRun;
        _historyState.Text = savedRun ? (ConnectedFileReview ? "Checkpoint history · current file review · " : "Checkpoint history · generation unavailable · ") +
            (latest || newer == 0 ? "viewing latest recorded moment" : "viewing an earlier recorded moment · read-only")
            : latest ? "Latest observed ledger" : newer > 0 ? "History · earlier recorded moment · read-only" : "History · latest recorded moment · read-only";
        if (savedRun) _mode.Text = !_controller.FeedAvailable ? "Checkpoint history · connection unavailable"
            : ConnectedFileReview ? "Checkpoint history · file review" : "Checkpoint history · generation unavailable";
        _liveButton.IsVisible = true;
        _liveButton.IsEnabled = _controller.IsConnected ? !latest : newer > 0;
        _liveButton.Content = resumeLive ? "Live" : _controller.IsReplay && CanPlayRecording ? "Latest"
            : latest ? savedRun ? "Latest recorded" : "Latest"
            : newer > 0 ? _fullDetails ? "Return to latest · " + newer + " newer" : "Return to latest"
            : "Latest recorded";
        // Greyed at the latest moment, it says why (U1).
        ToolTip.SetTip(_liveButton, (!_liveButton.IsEnabled ? latest ? FollowingLiveReason : AtLatestReason
            : resumeLive ? "Follow live work again (" + newer + " newer recorded events)."
            : "Jump to the latest loaded moment (" + newer + " newer recorded events); this starts no work and approves nothing.") + "\nKey: " + EndKey);
        var importer = scene.Rules.Values.Any(rule => rule.Key == "import.checkpoint");
        _ruleMeaning.IsVisible = importer && _controller.View != ReplayView.Presence;
        // Same text at both detail levels: the header height, and so the canvas geometry, must not change with the level.
        // The pitch points at the rule-to-session canvas, so it shows only in Workspace. When it shows, the explanation stays
        // reachable: help text for screen readers, a tooltip, and visible text in the Inspector at Full detail.
        var pitch = _controller.View == ReplayView.Workspace ? RuleChangePitch() : null;
        _ruleMeaningIsPitch = pitch is not null;
        _ruleMeaning.Text = pitch ?? RuleExplanationText;
        ToolTip.SetTip(_ruleMeaning, pitch is null ? null : RuleExplanationText);
        AutomationProperties.SetHelpText(_ruleMeaning, pitch is null ? null : RuleExplanationText);
        _ruleExplanation.Text = RuleExplanationText;
        _ruleMeaning.Foreground = pitch is null ? Night.Secondary : Night.Text;
        _ruleMeaning.FontWeight = pitch is null ? FontWeight.Normal : FontWeight.SemiBold;
        _footerNote.Text = "Above: what a session was given. Below: what it made." + (_fullDetails ? " Issuance is not proof of model use." : "");
        if (_controller.View == ReplayView.Timeline && scene.TaskBriefs.Count > 0)
        {
            var workspaceName = _workspace?.ConfiguredWorkspaceName ?? _controller.Document.RecordingContext?.WorkspaceName ?? scene.WorkspaceName;
            var owned = _controller.LedgerSelection is { } selected && scene.Sessions.GetValueOrDefault(selected)?.Task is { } task &&
                scene.TaskBriefs.ContainsKey(task);
            _heading.Text = owned ? "Coding session" : workspaceName;
            _breadcrumb.Text = "Constellate  ›  " + workspaceName + (owned ? "  ›  Coding session" : "");
            ToolTip.SetTip(_heading, "Inspect the brief, session and evidence at the selected time.");
            ToolTip.SetTip(_breadcrumb, "Shows the selected workspace and session.");
        }
        else if (FreshOwnedWorkspace && _workspace is { } owner)
        {
            _heading.Text = owner.ConfiguredWorkspaceName;
            _breadcrumb.Text = "Constellate  \u203a  " + owner.ConfiguredWorkspaceName;
            ToolTip.SetTip(_heading, "The selected local workspace.");
            ToolTip.SetTip(_breadcrumb, "Shows the selected workspace.");
        }
        else if (!_fullDetails && _controller.View != ReplayView.Presence)
        {
            ToolTip.SetTip(_heading, "This task at a glance: the rule, its result and the next step; Full detail adds the recorded identifiers.");
            ToolTip.SetTip(_breadcrumb, "The loaded record you are viewing; this does not switch workspace or grant any authority.");
            // A workspace of the owner's own, where the checkpoint demo does not apply, goes by its folder's name (7 December).
            var own = _workspace is { } local && !CheckpointDemoApplies ? local.ConfiguredWorkspaceName : null;
            _heading.Text = _controller.View == ReplayView.Memory ? "Shared rules and revision history"
                : _controller.View == ReplayView.Timeline ? "Recorded work in time" : importer ? "Importer recovery" : own ?? "Recorded workspace";
            _breadcrumb.Text = "Constellate  ›  " + (importer ? "Importer recovery" : own ?? "Recorded workspace");
        }
        else if (_controller.View != ReplayView.Presence)
        {
            // A live workspace goes by its configured name, in replay too: the recorded name of its ledger is its id ("live:…"),
            // which names no workspace a person would know (8 December, as Essential and the window title already do).
            var workspaceName = _workspace?.ConfiguredWorkspaceName ?? scene.WorkspaceName;
            _heading.Text = scene.Task ?? workspaceName;
            _breadcrumb.Text = "Constellate  ›  " + workspaceName + (scene.Task is null ? "" : "  ›  " + scene.Task);
        }
        _source.Text = _fullDetails ? _sourceFull : _sourceEssential;
        // Essential keeps one caveat line under the header. The Control line's caveat, a recording's history state and the
        // story's limits are listed in the Inspector at Full detail. The header and footer keep the same text at both levels,
        // so the graph's geometry does not change with the level.
        var control = ReplayNarrative.For(scene, PackagedRecording, _controller.HarnessFilter);
        _control.Text = control.ControlHeadline;
        var historyInHeader = _controller.IsConnected || savedRun;
        _historyState.IsVisible = historyInHeader;
        var caveats = new List<string>();
        if (!historyInHeader) caveats.Add(_historyState.Text);
        if (_controller.View == ReplayView.Workspace)
        {
            if (_controller.IsReplay && !savedRun) caveats.Add("Recorded history · read-only. Inspecting does not approve or start work.");
            var story = WorkspaceStory.Read(_controller.Document, scene, _controller.HarnessFilter);
            if (story.Latest is not null && story.CurrentInstructionChecked) caveats.Add(story.Notice);
            if (control.ControlSummary != control.ControlHeadline) caveats.Add(control.ControlSummary);
        }
        _fullCaveats.Text = string.Join("\n", caveats);
        _fullCaveats.IsVisible = _fullDetails && caveats.Count > 0 && _controller.View != ReplayView.Presence && _controller.Tab != InspectorTab.Conversation;
        _unreportedHarness.Text = UnreportedHarnessText();
        var passed = WorkspaceStory.Read(_controller.Document, scene, _controller.HarnessFilter).Latest is { Passed: true } importerResult ? importerResult : null;
        if (passed is not null)
            _resultAction.Content = ReplayLabels.Result(passed) +
                (HumanSentence(passed) is not { } passedWords ? " · inspect result · sentence path unavailable"
                    : PackagedRecording ? " · Trace this result to the recorded sentence" : " · Trace this result to " + ReplayLabels.OwnerSentence(passedWords));
        else _resultAction.Content = "Passing result unavailable at this position";
        SetSurfaceVisible(_resultAction, _controller.View == ReplayView.Workspace && !BrowsingTasks && passed is not null && (_fullDetails || _showConnections), animate);
        ToolTip.SetTip(_resultAction, "Select the passing check and follow its recorded path to the sentence, when that path is unique; recorded links do not prove model causality.");
        if (_enteredBalancesHost.Child is not null) _enteredBalancesHost.IsVisible = EnteredBalancesVisible;
        RefreshSelectionLead();
        RefreshStory(animate);
        RefreshTaskBrowser(animate);
        ApplyGitHistoryHeader();
    }

    // Essential pitch, only when exactly one rule's current revision is a non-imported human statement that
    // replaced an earlier revision and at least one session is recorded with that earlier revision.
    private string? RuleChangePitch()
    {
        var scene = _controller.Scene;
        var changed = scene.Heads.Where(head => scene.Rules.GetValueOrDefault(head.Value) is { Basis: "user-stated", ImportedOrigins: null or { Count: 0 } } &&
            scene.Ancestors(head.Value).Count > 0).Select(head => head.Key).Take(2).ToArray();
        return changed.Length != 1 || scene.StaleHolders(changed[0]).Count == 0 ? null
            : (PackagedRecording ? "A recorded approval changed one rule." : "You changed one rule.") + " Here is who still holds the old one, and what they made.";
    }

    // Chain text and hop count both come from the same path, so they cannot disagree.
    private string PathChain(IReadOnlyList<string> path)
    {
        var scene = _controller.Scene;
        string Step(string id) => scene.Checks.ContainsKey(id) ? "check" : scene.Artifacts.ContainsKey(id) ? "file" : scene.Sessions.ContainsKey(id) ? "session"
            : scene.Words.TryGetValue(id, out var sentence) ? (PackagedRecording ? "recorded sentence" : ReplayLabels.OwnerSentence(sentence)) : scene.Rules.ContainsKey(id) ? "rule"
            : scene.Deliveries.Any(item => item.Packet == id) ? "delivery" : "step not reported";
        if (path.Count == 0) return "Recorded path not reported.";
        var chain = string.Join(" → ", path.Select(Step));
        var hops = Math.Max(path.Count - 1, 0);
        string[] counts = ["No", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine"];
        return char.ToUpperInvariant(chain[0]) + chain[1..] + ". " + (hops < counts.Length ? counts[hops] : hops.ToString(System.Globalization.CultureInfo.InvariantCulture)) +
            (hops == 1 ? " hop." : " hops.");
    }

    private WordsNode? HumanSentence(CheckNode check)
    {
        var scene = _controller.Scene; var path = scene.Trace(check.Id);
        return path.Count > 0 && scene.Words.TryGetValue(path[^1], out var words) && words.Author == "you" ? words : null;
    }

    private string RuleTimeCaption(RuleNode rule)
    {
        var scene = _controller.Scene;
        var pendingHere = scene.PendingProposals.Any(item => item.Id == rule.Id);
        var earlier = _controller.Document.Events.Any(item => item.Seq > scene.Seq);
        var selected = pendingHere ? "Proposal at the selected time · not approved"
            : scene.Heads.GetValueOrDefault(rule.Key) == rule.Id ? "Rule at the selected time" : "Earlier revision at the selected time";
        var latestScene = _controller.Document.LiveAtFence();
        var latest = latestScene.Heads.GetValueOrDefault(rule.Key);
        if (latest == rule.Id && pendingHere && !latestScene.PendingProposals.Any(item => item.Id == rule.Id))
            return selected + (earlier ? ". Later in the loaded record, this revision becomes the current rule. Return to latest to inspect that change."
                : ". The loaded latest state of this revision differs.");
        return selected + (latest == rule.Id ? " · also latest in the loaded record."
            : latest is null ? " · latest rule not reported." : earlier ? " · a different rule is latest in the loaded record. Return to latest to inspect it."
                : pendingHere ? ". This proposal has not replaced the current rule." : ". A different revision is the current rule in this loaded moment.");
    }

    private RuleNode? SelectedRuleForLead => _controller.View != ReplayView.Presence &&
        _controller.SelectionKind == ReplaySelectionKind.LedgerItem && _controller.SelectedLedgerObservation is null && _controller.Selection is { } id
            ? _controller.Scene.Rules.GetValueOrDefault(id) : null;

    private void RefreshSelectionLead()
    {
        if (_controller.Selection is not null || _controller.View != ReplayView.Workspace) _showComparison = false;
        var scene = _controller.Scene;
        var observation = _controller.SelectedLedgerObservation;
        var check = observation is null or SceneKind.CheckRecorded && _controller.LedgerSelection is { } selected
            ? scene.Checks.GetValueOrDefault(selected) : null;
        var selectionRule = SelectedRuleForLead;
        var showEvidence = _controller.Tab == InspectorTab.Inspector;
        _selectionLead.IsVisible = showEvidence && _controller.View != ReplayView.Presence && !BrowsingTasks && (_showComparison ||
            _controller.Selection is { } id && (check is { IsFileDigest: false } || selectionRule is not null ||
                _controller.SelectionKind == ReplaySelectionKind.RecordedTurn && (_controller.SelectedRecordedTurn is not null || scene.Words.ContainsKey(id))));
        if (!_selectionLead.IsVisible) return;
        var key = (scene, _controller.Selection, _controller.SelectionKind, observation, _showComparison);
        if (key == _leadKey) return;
        _leadKey = key;
        var panel = new StackPanel { Spacing = 9 };
        void Text(string text, bool strong = false) => panel.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap,
            FontWeight = strong ? FontWeight.SemiBold : FontWeight.Normal, Foreground = Night.Text });
        void Link(string text, string id)
        {
            var button = ActionButton(text, () => _controller.Select(id, InspectorTab.Inspector));
            button.Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
            button.HorizontalAlignment = HorizontalAlignment.Stretch; button.HorizontalContentAlignment = HorizontalAlignment.Left;
            button.Tag = id; button.Classes.Add("quiet"); ToolTip.SetTip(button, ReplayLabels.Tip(_controller.Scene, id, _fullDetails)); panel.Children.Add(button);
        }
        if (!_showComparison && selectionRule is null && check is not null)
        {
            Text("SELECTED RESULT · " + ReplayLabels.Result(check), true);
            Text(ReplayLabels.InjectedStop(check, boundary: true) + ". " + ReplayLabels.MissingRows(check.Missing) + ".");
            var path = scene.Trace(check.Id);
            if (HumanSentence(check) is { } words)
            {
                Text(SentenceCaption(words).ToUpperInvariant(), true); Text(words.Text);
                Text(PathChain(path));
                panel.Children.Add(new Expander { Name = "ResultPathLimits", Header = "What this does not prove", Content = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Night.Text,
                    Text = "One unique recorded path connects this result to the sentence. Associations and issuance do not prove model causality." } });
                var sentence = ActionButton(PackagedRecording ? "Inspect recorded sentence" : "Inspect " + ReplayLabels.OwnerSentence(words), () => InspectStory(words.Id, words: true));
                sentence.Name = "InspectResultSentence"; panel.Children.Add(sentence);
            }
            else Text("A unique path to a human sentence is not reported. No sentence is inferred.");
            if (path.Count > 4 && scene.Rules.GetValueOrDefault(path[4])?.ImportedOrigins is { Count: > 0 })
                Text("Imported history is also present; original imported states are source claims.");
            Link("File · " + ReplayLabels.Item(scene, check.Artifact), check.Artifact);
            Text("Full detail shows the recorded audit path. Approval remains an explicit composer action.");
        }
        else if (!_showComparison && selectionRule is { } selectedRule)
        {
            Text(ReplayLabels.Rule(selectedRule.Key), true); Text(RuleTimeCaption(selectedRule));
            Text(selectedRule.Text ?? "Proposal wording not reported");
            Text(selectedRule.ImportedOrigins is { Count: > 0 } ? "Imported history · original state is a source claim."
                : selectedRule.Basis == "user-stated" ? MemoryProjection.Basis(selectedRule, PackagedRecording) + " · " + ReplayTime.Format(selectedRule.At)
                : "Basis: " + (selectedRule.Basis ?? "not reported"));
            Text("Only an explicit answer in the eligible live composer can approve. Viewing a proposal or history does not approve it.");
        }
        else if (!_showComparison)
        {
            var recorded = _controller.SelectedRecordedTurn;
            var words = scene.Words.GetValueOrDefault(_controller.Selection!);
            Text("EXACT RECORDED WORDS", true); Text(recorded?.Text ?? words?.Text ?? "Words not reported");
            Text(RecordedAuthorPrefix + (recorded?.Author ?? words?.Author ?? "not reported") + ". Recorded words are read-only; a search result is not an approval.");
        }
        else
        {
            Text("WHY A CONTROL? · WHOLE WORKSPACE", true);
            Text("The importer writes rows and a saved position. The Control session writes the summary. Its summary-format rule is separate; an importer-rule change does not itself edit that rule. This is a comparison, not proof of isolation or model use.");
            Text(ReplayNarrative.For(scene).ControlSummary);
            foreach (var group in scene.Deliveries.Where(item => scene.Rules.GetValueOrDefault(item.Revision)?.Key == "summary.format")
                .GroupBy(item => (item.Session, item.Revision)))
            {
                var rule = scene.Rules[group.Key.Revision];
                Text("SESSION GIVEN SUMMARY RULE · " + ReplayLabels.Session(scene, group.Key.Session), true);
                Text(rule.Text ?? "Summary-rule words not reported"); Link("Inspect summary-format rule", rule.Id);
                foreach (var packet in group.Select(item => item.Packet).Distinct(StringComparer.Ordinal)) Link("Inspect the delivery", packet);
                foreach (var file in scene.Artifacts.Values.Where(item => item.Session == group.Key.Session)) Link("Associated file · " + ReplayLabels.Item(scene, file.Id), file.Id);
                if (!scene.Artifacts.Values.Any(item => item.Session == group.Key.Session)) Text("Associated file not reported.");
            }
        }
        _selectionLead.Child = panel;
    }
}
