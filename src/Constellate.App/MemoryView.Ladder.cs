using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>
/// The memory ladder in Memory (W5). The Workspace list names each item's scope and lists the read-only copies of your personal
/// items, with whom they were given to here or the workspace's item that overrides them. The Task scope lists the items kept for
/// that task. The Personal scope says, for each personal item, which sessions were given it here and what other workspaces
/// recorded. Only what the ledger and the home store recorded is drawn.
/// </summary>
public sealed partial class MemoryView
{
    /// <summary>The personal copies in this workspace, after the workspace's own items.</summary>
    private void RenderPersonalCopies(ReplayScene scene, HarnessId? filter)
    {
        var copies = scene.PersonalHeads.Select(pair => scene.PersonalRevisions.GetValueOrDefault(pair.Value)).OfType<RuleNode>()
            .OrderBy(copy => copy.Key, StringComparer.Ordinal).ToArray();
        if (copies.Length == 0) return;
        var heading = Text("FROM YOUR PERSONAL MEMORY · " + copies.Length + " · READ-ONLY COPIES, NEVER WRITTEN TO .mind/", 11, Night.Muted);
        heading.Name = "MemoryPersonalHeading";
        content.Children.Add(heading);
        var index = 0;
        foreach (var copy in copies)
        {
            var stack = new StackPanel { Spacing = 6 };
            var kind = Text(MemoryProjection.KindName(copy.Kind), 10, Night.Muted);
            kind.Name = "MemoryPersonalKind" + index;
            var scope = Text(MemoryProjection.ScopeLine(scene, copy), 10, Night.Muted);
            scope.Name = "MemoryPersonalScope" + index;
            stack.Children.Add(kind); stack.Children.Add(scope);
            stack.Children.Add(Text("◇ " + ReplayLabels.Rule(copy.Key), 13, Night.Text));
            stack.Children.Add(Text(copy.Text ?? "Wording not reported", 13, Night.Text));
            var overriding = scene.OverriddenBy(copy.Key, null);
            var sessions = scene.Deliveries.Where(delivery => delivery.Revision == copy.Id && HarnessPresentation.IncludesSession(scene, filter, delivery.Session))
                .Select(delivery => delivery.Session).Distinct(StringComparer.Ordinal).Count();
            // Local beats general: the workspace's item of the same key is given in its place (the design's notched ring, said in words).
            var status = Text(overriding is not null ? "Overridden by the workspace's " + overriding + " · not given here"
                : sessions + (sessions == 1 ? " session" : " sessions") + " given it here" + (filter is null ? "" : " for this harness"),
                11, overriding is null ? Night.Secondary : Night.Amber);
            status.Name = "MemoryPersonalStatus" + index;
            stack.Children.Add(status);
            var selected = controller.LedgerSelection == copy.Id;
            var button = new Button { Name = "MemoryPersonal" + index++, Tag = copy.Id, Content = stack,
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(12), Background = selected ? Night.Raised : Night.Panel,
                BorderBrush = selected ? Night.Text : Night.Line, BorderThickness = new Thickness(1) };
            button.Click += (_, _) => controller.SelectVisual(copy.Id, ReplaySelectionKind.LedgerItem, null);
            content.Children.Add(button);
        }
    }

    /// <summary>The items kept for the chosen task: its own rung of the ladder.</summary>
    private void RenderTaskItems(ReplayScene scene, string task)
    {
        var items = scene.Rules.Values.Where(rule => rule.Scope == DecisionScope.Task && rule.Task == task)
            .GroupBy(rule => rule.Key, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal).ToArray();
        var heading = Text("Kept for this task · " + items.Length, 15, Night.Text);
        heading.Name = "TaskItemsHeading";
        content.Children.Add(heading);
        if (items.Length == 0)
        {
            content.Children.Add(Text("No item is kept for this task. A session of this task may propose one with scope task; it is kept only when you approve it.",
                12, Night.Secondary));
            return;
        }
        var index = 0;
        foreach (var group in items)
        {
            var head = scene.Heads.TryGetValue(group.Key, out var id) ? scene.Rules.GetValueOrDefault(id) : null;
            var shown = head ?? group.OrderBy(rule => rule.At ?? DateTimeOffset.MaxValue).Last();
            var card = new StackPanel { Spacing = 6 };
            card.Children.Add(Text(MemoryProjection.KindName(shown.Kind) + " · for this task only", 10, Night.Muted));
            card.Children.Add(Text("◇ " + ReplayLabels.Rule(group.Key), 13, Night.Text));
            var words = new SelectableTextBlock { Name = "TaskItemWords", Text = head?.Text ?? "Not kept · awaiting your approval",
                Foreground = Night.Text, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
            card.Children.Add(words);
            var given = head is null ? 0 : scene.Deliveries.Where(delivery => delivery.Revision == head.Id).Select(delivery => delivery.Session)
                .Distinct(StringComparer.Ordinal).Count();
            card.Children.Add(Text(head is null ? "Proposed · waits for your approval in the composer"
                : MemoryProjection.Basis(head, controller.Document.RecordingContext is not null) + " · " + given + (given == 1 ? " session" : " sessions") +
                  " of this task given it", 11, head is null ? Night.Amber : Night.Secondary));
            var button = new Button { Name = "TaskItem" + index++, Tag = shown.Id, Content = card,
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(12), Background = controller.LedgerSelection == shown.Id ? Night.Raised : Night.Panel,
                BorderBrush = Night.Line, BorderThickness = new Thickness(1) };
            button.Click += (_, _) => controller.SelectVisual(shown.Id, ReplaySelectionKind.LedgerItem, null);
            content.Children.Add(button);
        }
    }

    /// <summary>For one personal item in the Personal scope: whom it was given to in this workspace, live from this workspace's
    /// ledger; whether a workspace item overrides it here; and what other workspaces recorded when they last brought their
    /// overlay up to date.</summary>
    private void AddPersonalGiven(StackPanel card, PersonalItem item)
    {
        var scene = controller.Scene;
        var copies = scene.PersonalRevisions.Values.Where(copy => copy.PersonalItem == item.Id).Select(copy => copy.Id).ToHashSet(StringComparer.Ordinal);
        var sessions = scene.Deliveries.Where(delivery => copies.Contains(delivery.Revision)).Select(delivery => delivery.Session)
            .Distinct(StringComparer.Ordinal).Select(session => ReplayLabels.Session(scene, session)).ToArray();
        // Only what was recorded is said: a line appears once this workspace's ledger holds a delivery of it.
        if (sessions.Length > 0)
        {
            var here = Text("Given in this workspace to " + sessions.Length + (sessions.Length == 1 ? " session: " : " sessions: ") +
                string.Join(", ", sessions) + ".", 11, Night.Secondary);
            here.Name = "PersonalRuleGivenHere";
            card.Children.Add(here);
        }
        if (item.Key is { } key && scene.PersonalHeads.TryGetValue(key, out var head) && copies.Contains(head) && scene.OverriddenBy(key, null) is { } local)
        {
            var overridden = Text("Overridden in this workspace by the workspace's " + local + ": its own item is given instead.", 11, Night.Amber);
            overridden.Name = "PersonalRuleOverriddenHere";
            card.Children.Add(overridden);
        }
        foreach (var elsewhere in item.Given.Where(given => given.Workspace != scene.Workspace))
        {
            var line = Text("Given in " + (elsewhere.WorkspaceName ?? "a workspace whose name is not reported") + " to " + elsewhere.Sessions +
                (elsewhere.Sessions == 1 ? " session" : " sessions") + " · as recorded there " + PersonalMindWords.Time(elsewhere.RecordedAt), 11, Night.Secondary);
            line.Name = "PersonalRuleGivenElsewhere";
            card.Children.Add(line);
        }
    }
}
