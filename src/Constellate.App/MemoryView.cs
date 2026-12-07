using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Constellate.App;

/// <summary>Browse rule history and offer retention only in the owned live view.</summary>
public sealed partial class MemoryView : Grid
{
    private readonly ReplayController controller;
    private readonly StackPanel content = new() { Spacing = 14 };
    private readonly TextBlock count = new() { Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap };
    private readonly Grid decisionControls;
    private readonly Control workspaceSearch;
    private readonly CheckBox showReplacedControl = new() { Name = "ShowReplacedRevisions", Content = "Show replaced", IsChecked = true, FontSize = 12 };
    private readonly Button retention = new() { Name = "RuleRetention", IsVisible = false, FontSize = 12 };
    private readonly TextBlock retentionNotice = new() { FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private bool showReplaced = true;
    private bool fullDetails;
    private readonly List<(TextBlock Row, string Essential, string Full)> labels = [];
    private readonly List<(Control Control, bool Full)> layouts = [];
    private readonly ScrollViewer scroll = new() { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    internal event Action<string, bool>? RetentionRequested;
    private (bool Owned, bool Busy, string? PendingRevision, bool PendingPin) retentionState;
    private (string Revision, bool Pinned)? retentionTarget;
    internal bool FullDetails
    {
        get => fullDetails;
        set
        {
            fullDetails = value;
            foreach (var label in labels) label.Row.Text = value ? label.Full : label.Essential;
            foreach (var layout in layouts) layout.Control.IsVisible = value == layout.Full;
            scroll.HorizontalScrollBarVisibility = value ? Avalonia.Controls.Primitives.ScrollBarVisibility.Auto : Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
        }
    }
    private void DetailLayout(Control control, bool full)
    { control.IsVisible = fullDetails == full; layouts.Add((control, full)); }
    private TextBlock Caption(string essential, string full, double size, IBrush brush, bool mono = false)
    {
        var row = Text(fullDetails ? full : essential, size, brush, mono); labels.Add((row, essential, full)); return row;
    }

    public MemoryView(ReplayController controller)
    {
        this.controller = controller;
        Name = "LedgerMemoryView";
        RowDefinitions = new RowDefinitions("Auto,*,Auto");
        Margin = new Thickness(24,0,24,12);
        var filters = decisionControls = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto"),
            ColumnSpacing = 10, Margin = new Thickness(0,0,0,10) };
        filters.Children.Add(count);
        showReplacedControl.IsCheckedChanged += (_, _) => { showReplaced = showReplacedControl.IsChecked == true; Refresh(); };
        Grid.SetColumn(showReplacedControl, 1); filters.Children.Add(showReplacedControl);
        retention.Click += (_, _) =>
        {
            if (IsWorkspaceList && retention.IsEnabled && retentionTarget is { } target)
                RetentionRequested?.Invoke(target.Revision, target.Pinned);
        };
        Grid.SetColumn(retention, 2); filters.Children.Add(retention);
        Grid.SetRow(retentionNotice, 1); Grid.SetColumnSpan(retentionNotice, 3); filters.Children.Add(retentionNotice);
        AddPersonalPromotion(filters);
        Children.Add(new StackPanel { Spacing = 10, Children = { CreateMemoryScopeBar(), filters, CreateBuildHistoryPanel(), CreatePersonalPanel() } });
        scroll.Content = content;
        Grid.SetRow(scroll, 1); Children.Add(scroll);
        Grid.SetRow(memoryGraphPanel, 1); Children.Add(memoryGraphPanel);
        CreateMemoryGraph();
        workspaceSearch = CreateSearch();
        Grid.SetRow(workspaceSearch, 2); Children.Add(workspaceSearch);
    }

    internal void SetRetention(bool ownedLive, bool busy, string? pendingRevision, bool pendingPin, string? notice)
    {
        retentionState = (ownedLive, busy, pendingRevision, pendingPin);
        retentionNotice.IsVisible = ownedLive && !string.IsNullOrEmpty(notice);
        retentionNotice.Text = notice;
    }

    private void PresentRetention(MemoryDecision? selectedDecision)
    {
        PresentPersonalPromotion(selectedDecision);
        var (owned, busy, pendingRevision, pendingPin) = retentionState;
        retentionTarget = null;
        var selected = controller.LedgerSelection;
        var exactCard = selectedDecision?.Revisions.FirstOrDefault(rule => rule.Id == selected && (showReplaced || rule.State != "superseded"));
        var visible = owned && exactCard is not null && controller.Scene.CanRetainRule(exactCard.Id);
        var retry = exactCard is not null && pendingRevision == exactCard.Id;
        var enabled = visible && !busy && (pendingRevision is null || retry);
        if (!enabled && retention.IsFocused && controller.View == ReplayView.Memory)
            showReplacedControl.Focus(NavigationMethod.Tab);
        retention.IsVisible = visible;
        retention.IsEnabled = enabled;
        if (!visible || exactCard is null) return;
        var pinned = retry ? pendingPin : !controller.Scene.IsRulePinned(exactCard.Id);
        var label = pinned ? "Pin rule" : "Remove pin";
        retention.Content = retry && !busy ? "Retry · " + label : label;
        retentionTarget = (exactCard.Id, pinned);
        ToolTip.SetTip(retention, "Change retention for the selected revision of " + ReplayLabels.Rule(exactCard.Key) + ".");
    }

    /// <summary>True when this view shows its list of workspace rules and that list holds the rule this revision or
    /// proposal belongs to, at the current clock and harness filter.</summary>
    internal bool ListsRule(string revision) => IsEffectivelyVisible && IsWorkspaceList &&
        MemoryProjection.Decisions(controller.Scene, controller.HarnessFilter)
            .Any(decision => decision.Revisions.Any(rule => rule.Id == revision) || decision.Pending.Any(rule => rule.Id == revision));

    public void Refresh()
    {
        scroll.IsVisible = ShowsRuleList;
        memoryGraphPanel.IsVisible = !scroll.IsVisible;
        buildPanel.IsVisible = IsBuildScope;
        PresentPersonalPanel();
        if (!scroll.IsVisible)
        {
            decisionControls.IsVisible = workspaceSearch.IsVisible = false;
            PresentRetention(null);
            EnableSearchActions();
            // Build history is not tied to the replay clock, the harness filter or the workspace's selection.
            if (IsBuildScope) { scopeTarget.IsVisible = false; RefreshBuildHistory(); return; }
            var graphScene = controller.Scene;
            var graphFilter = controller.HarnessFilter;
            ResolveScope(graphScene, graphFilter);
            RefreshMemoryGraph(graphScene, graphFilter);
            return;
        }
        var focusManager = TopLevel.GetTopLevel(this)?.FocusManager;
        var focusedControl = focusManager?.GetFocusedElement() as Control;
        var focusedKey = focusedControl is Button { Tag: string key, Name: string name } focused &&
            content.Children.Contains(focused) && name.StartsWith("MemoryDecision", StringComparison.Ordinal) ? key : null;
        Button? replacement = null;
        content.Children.Clear(); this.labels.Clear(); layouts.Clear();
        var scene = controller.Scene;
        var filter = controller.HarnessFilter;
        decisionControls.IsVisible = workspaceSearch.IsVisible = IsWorkspaceScope;
        if (!IsWorkspaceScope)
        {
            PresentRetention(null);
            EnableSearchActions();
            RenderMemoryScope(scene, filter, focusedControl);
            return;
        }
        scopeTarget.IsVisible = false;
        RefreshSearch();
        var decisions = MemoryProjection.Decisions(scene, filter);
        var checks = scene.Checks.Values.Count(check => HarnessPresentation.IncludesCheck(scene, filter, check));
        count.Text = $"{decisions.Count} ledger decisions · {scene.Rules.Count} recorded revisions · {checks} {(checks == 1 ? "check" : "checks")}" +
            (filter is { } harness ? " for " + HarnessPresentation.Name(harness) : "") +
            (scene.FileCandidates.Count == 0 ? "" : $" · {scene.FileCandidates.Count} current file edits");
        var headings = DecisionColumns();
        var labels = new[] { "RULE", "RULE AT SELECTED TIME", "BASIS", "GIVEN TO", "CHECK", "SINCE" };
        for (var column = 0; column < labels.Length; column++)
        {
            var heading = Text(labels[column], 9, Night.Muted);
            Grid.SetColumn(heading, column); headings.Children.Add(heading);
        }
        headings.Margin = new Thickness(12,0);
        DetailLayout(headings, true); content.Children.Add(headings);
        var selectedKey = controller.SelectedFileCandidate?.Key ?? MemoryProjection.SelectedKey(scene, controller.LedgerSelection);
        var decisionIndex = 0;
        foreach (var decision in decisions)
        {
            var stack = new StackPanel { Spacing = 6 };
            var row = DecisionColumns();
            var keyLabel = Caption("◇ " + ReplayLabels.Rule(decision.Key), "◇ " + decision.Key, 11, Night.Text);
            ToolTip.SetTip(keyLabel, "Select this row to read the exact words and revision history of the " + ReplayLabels.Rule(decision.Key) + ".");
            keyLabel.MaxHeight = 44; keyLabel.TextTrimming = TextTrimming.CharacterEllipsis;
            row.Children.Add(keyLabel);
            // A key that only holds proposals keeps nothing until the owner approves one (W4).
            var headWords = decision.Head?.Text ?? (decision.Pending.Count > 0 ? "Not kept · awaiting your approval" : "Head wording not reported");
            var words = Text(headWords, 13, Night.Text);
            Grid.SetColumn(words, 1); row.Children.Add(words);
            var check = decision.Checks.Count == 0 ? filter is null ? "check not reported" : "no checks shown"
                : string.Join(", ", decision.Checks.Select(item => item.IsFileDigest ? ReplayLabels.Result(item) : item.Passed ? "passed" : "failed").Distinct());
            var values = new[] { MemoryProjection.Basis(decision.Head, controller.Document.RecordingContext is not null), decision.Recipients + " sessions", check,
                decision.Head?.At is { } at ? ReplayTime.Short(at) : "not reported" };
            for (var column = 0; column < values.Length; column++)
            {
                var value = Text(values[column], 11, Night.Secondary);
                Grid.SetColumn(value, column + 2); row.Children.Add(value);
            }
            var essential = new StackPanel { Spacing = 6 };
            essential.Children.Add(Text("◇ " + ReplayLabels.Rule(decision.Key), 13, Night.Text));
            essential.Children.Add(Text(values[0], 11, Night.Secondary));
            essential.Children.Add(Text(headWords, 13, Night.Text));
            essential.Children.Add(Text(values[1] + " · " + values[2] + " · since " + values[3], 11, Night.Secondary));
            DetailLayout(essential, false); DetailLayout(row, true);
            // Every item says what it is: a rule, a preference or a practice (W4).
            var kind = Text(MemoryProjection.KindName(scene.KindOf(decision.Key)), 10, Night.Muted);
            kind.Name = "MemoryDecisionKind" + decisionIndex;
            // And where it is kept (W5): the workspace's, or one task's only.
            var scope = Text(MemoryProjection.ScopeLine(scene, decision.Head ?? decision.Revisions.LastOrDefault()), 10, Night.Muted);
            scope.Name = "MemoryDecisionScope" + decisionIndex;
            stack.Children.Add(kind); stack.Children.Add(scope); stack.Children.Add(essential); stack.Children.Add(row);
            if (decision.Pending.Count > 0)
            {
                var count = decision.Pending.Count;
                var label = $"{count} pending proposal{(count == 1 ? "" : "s")}";
                stack.Children.Add(Text(controller.IsReplay ? label + " at the selected time" : label + " awaiting review", 11, Night.Amber));
            }
            var button = new Button { Name = "MemoryDecision" + decisionIndex++, Tag = decision.Key, Content = stack,
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(12), Background = selectedKey == decision.Key ? Night.Raised : Night.Panel,
                BorderBrush = selectedKey == decision.Key ? Night.Text : Night.Line, BorderThickness = new Thickness(1) };
            button.Click += (_, _) => controller.SelectVisual(decision.Head?.Id ?? decision.Revisions.Last().Id, ReplaySelectionKind.LedgerItem, null);
            content.Children.Add(button);
            if (decision.Key == focusedKey) replacement = button;
        }
        if (decisions.Count == 0) content.Children.Add(Text("No decision observations at this clock position.", 13, Night.Muted));
        RenderPersonalCopies(scene, filter);
        var selected = decisions.FirstOrDefault(item => item.Key == selectedKey);
        PresentRetention(selected);
        if (selected is null) content.Children.Add(Text("Select a decision or an unambiguous recorded path to inspect revision history.", 12, Night.Muted));
        else
        {
            content.Children.Add(Caption(ReplayLabels.Rule(selected.Key) + " · REVISION HISTORY", selected.Key.ToUpperInvariant() + " · REVISION HISTORY", 11, Night.Muted));
            var revisions = selected.Revisions.Where(rule => showReplaced || rule.State != "superseded").ToArray();
            var cards = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 12, RowSpacing = 12,
                RowDefinitions = new RowDefinitions(string.Join(',', Enumerable.Repeat("Auto", Math.Max(1, (revisions.Length + 1) / 2)))) };
            for (var index = 0; index < revisions.Length; index++)
            {
                var card = RevisionCard(scene, MemoryProjection.Associations(scene, revisions[index], filter));
                Grid.SetColumn(card, index % 2); Grid.SetRow(card, index / 2); cards.Children.Add(card);
            }
            content.Children.Add(cards);
        }
        if (scene.FileCandidates.Count > 0)
        {
            content.Children.Add(Text("FILE EDITS · CURRENT OBSERVATIONS", 11, Night.Muted));
            var index = 0;
            foreach (var file in scene.FileCandidates.Values.OrderBy(item => item.SourceId, StringComparer.Ordinal)
                .ThenBy(item => item.Candidate.NoteIdentity, StringComparer.Ordinal).ThenBy(item => item.Id, StringComparer.Ordinal))
            {
                var stack = new StackPanel { Spacing = 6 };
                stack.Children.Add(Text("Edited shared file · " + (file.Key ?? "rule not reported"), 13, Night.Text));
                stack.Children.Add(Text(file.Candidate.ProposedText, 12, Night.Text));
                stack.Children.Add(Caption("Source details available in Full detail", "Source " + file.SourceId + " · note " + file.Candidate.NoteIdentity + " · generation " + file.Candidate.NoteGeneration, 11, Night.Secondary));
                stack.Children.Add(Text("State: " + file.Candidate.State + " · " + controller.FileCandidateReason(file), 11, Night.Secondary));
                var selectedFile = controller.SelectionKind == ReplaySelectionKind.FileCandidate && controller.Selection == file.Id;
                var button = new Button { Name = "MemoryFileCandidate" + index++, Tag = file.Id, Content = stack,
                    HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Padding = new Thickness(12), Background = selectedFile ? Night.Raised : Night.Panel,
                    BorderBrush = selectedFile ? Night.Text : Night.Strong, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6) };
                button.Click += (_, _) => controller.SelectFileCandidate(file.Id, InspectorTab.Inspector);
                content.Children.Add(button);
            }
        }
        content.Children.Add(Text("Recipients, files and checks are recorded associations; they do not prove model use. Shared-mind file path and Git review are not reported.", 11, Night.Muted));
        if (replacement is not null && controller.View == ReplayView.Memory && focusManager?.GetFocusedElement() is null or TopLevel)
            replacement.Focus(NavigationMethod.Tab);
    }

    private Border RevisionCard(ReplayScene scene, RevisionAssociations links)
    {
        var rule = links.Revision;
        var stack = new StackPanel { Spacing = 8 };
        var pending = scene.PendingProposals.Any(item => item.Id == rule.Id);
        var status = RuleStatus(scene, rule, pending);
        stack.Children.Add(Link(ReplayLabels.Rule(rule.Key) + " · " + (pending ? "Proposal" : "Revision"), rule.Id, rule.Id));
        var basis = MemoryProjection.Basis(rule, controller.Document.RecordingContext is not null);
        stack.Children.Add(Caption(basis + " · " + (status == "the current head" ? "rule at selected time" : status),
            basis + " · " + status + " · " + ReplayTime.Format(rule.At), 11, Night.Secondary));
        if (scene.IsRulePinned(rule.Id)) stack.Children.Add(Text("◎ Pinned in this workspace", 11, Night.Text));
        stack.Children.Add(Text(rule.Text ?? "Proposal wording not reported", 12, Night.Text));
        foreach (var older in scene.Predecessors(rule.Id)) stack.Children.Add(Link("Earlier revision", older, "Replaces " + older));
        stack.Children.Add(new Border { Height = 1, Background = Night.Line, Margin = new Thickness(0,4) });
        stack.Children.Add(Text("RECEIVED BY", 10, Night.Muted));
        foreach (var delivery in links.Deliveries)
            stack.Children.Add(Link("Given to " + ReplayLabels.Session(scene, delivery.Session) + " · " + delivery.Basis, delivery.Packet,
                delivery.Session + " · " + delivery.Basis + " · " + ReplayTime.Format(delivery.At)));
        if (links.Deliveries.Count == 0)
            stack.Children.Add(Text(controller.HarnessFilter is null ? "Delivery not reported" : "No deliveries shown for this harness", 11, Night.Muted));
        stack.Children.Add(Text("ASSOCIATED FILES AND CHECKS", 10, Night.Muted));
        foreach (var file in links.Artifacts)
        {
            stack.Children.Add(Link("File · " + ReplayLabels.Item(scene, file.Id), file.Id, "○ " + file.Id));
            foreach (var check in links.Checks.Where(item => item.Artifact == file.Id))
                stack.Children.Add(Link(ReplayLabels.Result(check), check.Id, (check.Passed ? "✓ " : "× ") + check.Id +
                    (check.IsFileDigest ? " · " + ReplayLabels.Result(check) : check.Rows is null ? " · rows not reported" : $" · {check.Rows} rows")));
        }
        if (links.Artifacts.Count == 0)
            stack.Children.Add(Text(controller.HarnessFilter is null ? "File association not reported" : "No associated files shown for this harness", 11, Night.Muted));
        return new Border { Child = stack, Background = Night.Panel, BorderBrush = pending ? Night.Amber : controller.LedgerSelection == rule.Id ? Night.Text : Night.Strong,
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7), Padding = new Thickness(14) };
    }

    private string RuleStatus(ReplayScene scene, RuleNode rule, bool pending) => pending
        ? controller.IsReplay ? "pending at the selected time" : "awaiting review"
        : scene.Heads.GetValueOrDefault(rule.Key) == rule.Id ? "the current head" : rule.State;

    private Button Link(string label, string id, string? full = null)
    {
        var audit = full ?? label;
        if (!audit.Contains(id, StringComparison.Ordinal)) audit += " · " + id;
        var button = new Button { Content = Caption(label, audit, 11, Night.Text), Padding = new Thickness(0,1), MinHeight = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
        ToolTip.SetTip(button, "Select to inspect " + label + "; this is read-only navigation.");
        button.Classes.Add("quiet"); button.Click += (_, _) => controller.SelectVisual(id, ReplaySelectionKind.LedgerItem, null); return button;
    }
    private static Grid DecisionColumns() => new() { Width = 820, HorizontalAlignment = HorizontalAlignment.Left,
        ColumnDefinitions = new ColumnDefinitions("160,*,96,68,82,50"), ColumnSpacing = 10 };
    private static TextBlock Text(string value, double size, IBrush brush, bool mono = false) => new()
    { Text = value, FontSize = size, Foreground = brush, FontFamily = mono ? Night.Mono : Night.Inter,
        TextWrapping = TextWrapping.Wrap, LineHeight = size + 6 };
}
