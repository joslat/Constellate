using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MemoryView
{
    private sealed record ScopeTarget(string Id, string Label)
    {
        public override string ToString() => Label;
    }

    private readonly ComboBox scopeChoice = new() { Name = "MemoryScopeChoice", MinWidth = 132 };
    private readonly ComboBox scopeTarget = new() { Name = "MemoryScopeTarget", IsVisible = false, MinWidth = 140, MaxWidth = 320 };
    private MemoryScope memoryScope;
    private string? selectedTask;
    private string? selectedSession;
    private bool updatingScopeTarget;
    internal bool IsWorkspaceScope => memoryScope == MemoryScope.Workspace;
    internal bool IsBuildScope => memoryScope == MemoryScope.BuildHistory;
    internal event Action? TaskTimelineOpened;
    /// <summary>Raised after the scope crosses into or out of Git history, so the page around the view can say what is shown.</summary>
    internal event Action? BuildScopeChanged;

    internal void ChooseRecordedTask(string id)
    {
        selectedTask = id;
        scopeChoice.SelectedIndex = (int)MemoryScope.Task;
        syncGraphSelection = true;
    }

    /// <summary>The chooser's entries, in the order of <see cref="MemoryScope"/>. "Git history" is offered only when a store derived from Git was supplied.</summary>
    private string[] ScopeNames() => buildSources.Count == 0
        ? ["Workspace", "Task", "Session", "Personal"]
        : ["Workspace", "Task", "Session", "Personal", BuildHistoryScopeName];

    private Control CreateMemoryScopeBar()
    {
        scopeChoice.ItemsSource = ScopeNames();
        scopeChoice.SelectedIndex = (int)memoryScope;
        scopeChoice.SelectionChanged += (_, _) =>
        {
            if (scopeChoice.SelectedIndex < 0) return;
            var next = (MemoryScope)scopeChoice.SelectedIndex;
            var crossing = (next == MemoryScope.BuildHistory) != IsBuildScope;
            // With a home store, the Personal scope has its own legends and the page around the view says what is shown.
            var personalCrossing = personal.Availability == PersonalAvailability.Home && (next == MemoryScope.Personal) != IsPersonalScope;
            if (crossing && next == MemoryScope.BuildHistory) EnterBuildHistory();
            else if (crossing) LeaveBuildHistory();
            memoryScope = next;
            scroll.Offset = default;
            if (crossing) { FillGraphLegends(IsBuildScope); ApplyMemoryLayout(); BuildScopeChanged?.Invoke(); }
            else if (personalCrossing) { FillGraphLegends(false); Refresh(); BuildScopeChanged?.Invoke(); }
            else Refresh();
        };
        scopeTarget.SelectionChanged += (_, _) =>
        {
            if (updatingScopeTarget || scopeTarget.SelectedItem is not ScopeTarget target) return;
            if (memoryScope == MemoryScope.Task) selectedTask = target.Id;
            else selectedSession = target.Id;
            scroll.Offset = default;
            Refresh();
        };
        AutomationProperties.SetName(scopeChoice, "Memory scope");
        return new WrapPanel { Name = "MemoryScopes", ItemSpacing = 8, LineSpacing = 8, Margin = new Thickness(0,0,0,4),
            Children = { new TextBlock { Text = "Memory scope", Foreground = Night.Secondary, VerticalAlignment = VerticalAlignment.Center },
                scopeChoice, scopeTarget, CreateMemoryLayoutChooser() } };
    }

    private void RenderMemoryScope(ReplayScene scene, HarnessId? harness, Control? focusedControl)
    {
        if (memoryScope == MemoryScope.Personal)
        {
            RenderPersonalScope(focusedControl);
            return;
        }

        var (group, hasTargets) = ResolveScope(scene, harness);
        if (memoryScope == MemoryScope.Task && scopeTarget.SelectedItem is ScopeTarget task && scene.TaskBriefs.TryGetValue(task.Id, out var brief))
        {
            content.Children.Add(Text("Task brief", 15, Night.Text));
            content.Children.Add(new SelectableTextBlock { Name = "ScopedTaskBrief", Text = brief,
                Foreground = Night.Text, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            var timeline = new Button { Name = "TaskMemoryOpenTimeline", Content = "Show in Timeline" };
            timeline.Click += (_, _) => OpenTaskTimeline(task.Id);
            content.Children.Add(timeline);
        }
        // The task's own rung (W5): the items kept for it.
        if (memoryScope == MemoryScope.Task && scopeTarget.SelectedItem is ScopeTarget chosen) RenderTaskItems(scene, chosen.Id);
        if (group.Length == 0)
        {
            var kind = memoryScope == MemoryScope.Task ? "task" : "session";
            var message = !hasTargets ? $"No {kind} observations at this clock position and harness filter."
                : scopeTarget.SelectedItem is null ? $"Choose a recorded {kind} to see its rule delivery records."
                : "There are no attached sessions at this clock position and harness filter.";
            content.Children.Add(Text(message, 13, Night.Secondary));
            RestoreScopeFocus(focusedControl);
            return;
        }

        var recipients = group.Select(session => session.Id).ToHashSet(StringComparer.Ordinal);
        var revisions = scene.Deliveries.Where(delivery => recipients.Contains(delivery.Session))
            .OrderByDescending(delivery => delivery.At).GroupBy(delivery => delivery.Revision, StringComparer.Ordinal).ToArray();
        content.Children.Add(Text("Rule revisions in recorded packets", 15, Night.Text));
        if (revisions.Length == 0) content.Children.Add(Text("No rule deliveries were recorded for this scope at this clock position.", 13, Night.Secondary));
        foreach (var deliveries in revisions)
        {
            var rule = scene.RevisionOf(deliveries.Key);
            var card = new StackPanel { Spacing = 6 };
            card.Children.Add(Text(rule is null ? "Rule name not reported" : ReplayLabels.Rule(rule.Key), 13, Night.Text));
            // Where it came from (W5): "from your personal memory" or "for this task".
            if (MemoryProjection.ScopeOrigin(rule) is { } origin)
            {
                var from = Text(MemoryProjection.KindName(rule!.Kind) + " · " + origin, 11, Night.Secondary);
                from.Name = "ScopedMemoryOrigin";
                card.Children.Add(from);
            }
            if (rule is not null)
            {
                var state = RuleStatus(scene, rule, scene.PendingProposals.Any(item => item.Id == rule.Id));
                var label = state switch
                {
                    "the current head" => "Current rule at this clock",
                    "superseded" => "Superseded revision",
                    _ => state
                };
                card.Children.Add(Text(MemoryProjection.Basis(rule, controller.Document.RecordingContext is not null) + " · " + label, 11, Night.Secondary));
            }
            card.Children.Add(new SelectableTextBlock { Name = "ScopedMemoryWords", Text = rule?.Text ?? "Revision wording not reported",
                Foreground = Night.Text, TextWrapping = Avalonia.Media.TextWrapping.Wrap });
            foreach (var delivery in deliveries)
            {
                var session = scene.Sessions[delivery.Session];
                var link = Link((session.Role ?? "Unnamed session") + " · " + ReplayTime.Short(delivery.At) + " · " + delivery.Basis, delivery.Packet);
                link.Tag = delivery;
                card.Children.Add(link);
            }
            content.Children.Add(new Border { Child = card, Background = Night.Panel, BorderBrush = Night.Strong,
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(12) });
        }
        if (revisions.Length != 0)
            content.Children.Add(Text("Select a packet to see its available acknowledgement evidence. Model use is unreported.", 11, Night.Muted));
        RestoreScopeFocus(focusedControl);
    }

    private (SessionNode[] Group, bool HasTargets) ResolveScope(ReplayScene scene, HarnessId? harness)
    {
        if (memoryScope is MemoryScope.Workspace or MemoryScope.Personal or MemoryScope.BuildHistory)
        {
            scopeTarget.IsVisible = false;
            return ([], false);
        }
        var sessions = scene.Sessions.Values.Where(session => harness is null || session.Harness == harness)
            .OrderBy(session => session.Started).ThenBy(session => session.Id, StringComparer.Ordinal).ToArray();
        var taskScope = memoryScope == MemoryScope.Task;
        var targets = taskScope ? TaskTargets(scene, sessions) : SessionTargets(scene, sessions);
        var selectedId = taskScope ? selectedTask : selectedSession;
        if (selectedId is null)
        {
            selectedId = taskScope ? TaskOfSelection(scene) ?? scene.Task : controller.LedgerSelection;
            if (!targets.Any(target => target.Id == selectedId)) selectedId = targets.Length == 1 ? targets[0].Id : null;
            if (taskScope) selectedTask = selectedId;
            else selectedSession = selectedId;
        }
        UpdateScopeTarget(targets, selectedId, taskScope);
        return (scopeTarget.SelectedItem is ScopeTarget ? sessions.Where(session => (taskScope ? session.Task : session.Id) == selectedId).ToArray() : [],
            targets.Length != 0);
    }

    private ScopeTarget[] TaskTargets(ReplayScene scene, IReadOnlyList<SessionNode> sessions) =>
        sessions.Select(session => session.Task).Append(scene.Task).OfType<string>().Concat(scene.TaskBriefs.Keys).Distinct(StringComparer.Ordinal)
            .Select(id => new ScopeTarget(id, scene.TaskBriefs.TryGetValue(id, out var brief)
                ? ReplayLabels.TaskBrief(brief) + (scene.IsArchivedTask(id) ? " · archived" : "") :
                controller.Document.RecordingContext?.Tasks.FirstOrDefault(task => task.Id == id)?.Goal ?? (id == scene.Task ? scene.Goal : null) ?? id)).ToArray();

    private string? TaskOfSelection(ReplayScene scene) => controller.LedgerSelection is { } selected
        ? scene.TaskBriefs.ContainsKey(selected) ? selected : scene.Sessions.GetValueOrDefault(selected)?.Task
        : null;

    private void OpenTaskTimeline(string id)
    {
        if (!controller.Scene.TaskBriefs.ContainsKey(id)) return;
        controller.Select(id, InspectorTab.Inspector);
        controller.SetView(ReplayView.Timeline);
        TaskTimelineOpened?.Invoke();
    }

    private static ScopeTarget[] SessionTargets(ReplayScene scene, IReadOnlyList<SessionNode> sessions) => sessions.Select(session => new ScopeTarget(session.Id,
        ReplayLabels.Session(scene, session.Id) + " · " + HarnessPresentation.Name(session.Harness) + " · " + ReplayTime.Format(session.Started, seconds: true))).ToArray();

    private void UpdateScopeTarget(ScopeTarget[] targets, string? selectedId, bool taskScope)
    {
        var label = taskScope ? "Task" : "Session";
        AutomationProperties.SetName(scopeTarget, label);
        scopeTarget.PlaceholderText = "Choose " + label.ToLowerInvariant();
        scopeTarget.IsVisible = true;
        scopeTarget.IsEnabled = targets.Length != 0;
        updatingScopeTarget = true;
        try
        {
            if (scopeTarget.ItemsSource is not ScopeTarget[] previous || !targets.SequenceEqual(previous)) scopeTarget.ItemsSource = targets;
            scopeTarget.SelectedIndex = Array.FindIndex(targets, target => target.Id == selectedId);
        }
        finally { updatingScopeTarget = false; }
    }

    private void RestoreScopeFocus(Control? previous)
    {
        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        if (controller.View != ReplayView.Memory || focused is Control { Focusable: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true } and not TopLevel) return;
        if (previous is Button { Tag: DeliveryNode delivery })
        {
            var replacement = content.GetLogicalDescendants().OfType<Button>().FirstOrDefault(button => Equals(button.Tag, delivery));
            (replacement ?? (Control)scopeChoice).Focus(NavigationMethod.Tab);
        }
        else if (ReferenceEquals(previous, scopeTarget)) scopeChoice.Focus(NavigationMethod.Tab);
    }
}
