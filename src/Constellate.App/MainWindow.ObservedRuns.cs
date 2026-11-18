using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private void RenderObservedSelection(string id)
    {
        var runs = _controller.Scene.Runs;
        if (_controller.SelectionKind == ReplaySelectionKind.ObservedMember)
        {
            if (!runs.Members.TryGetValue(id, out var member))
            { DetailTitle(id); Detail("This member has no applied start at this clock position."); return; }
            DetailTitle("Observed sub-agent member"); Detail(member.Id, true);
            Detail("Last reported type: " + (member.Role ?? "not reported"));
            Link("ROOT observation scope · " + member.RootSession, member.RootSession);
            Detail("Band follows the ROOT observation scope. Child working directory: not reported.");
            ObservedLink("Derived observation group", member.GroupId);
            Detail("Latest response activity: " + member.Activity);
            Detail("First observed start: " + ReplayTime.Format(member.FirstStarted));
            Detail("Last observed start: " + ReplayTime.Format(member.LastStarted));
            Detail("Last observed stop: " + ReplayTime.Format(member.LastStopped));
            Detail("Child Session end and task outcome: not reported.");
            Detail("Immediate spawner, task, purpose and model: not reported.");
            var group = runs.Groups.Single(item => item.Id == member.GroupId);
            Detail("Observer scope: " + (group.Closed is null ? "open" : "closed · this does not supply a missing member stop"));
            var deliveries = _controller.Scene.Deliveries.Where(delivery => delivery.Session == member.Id).ToArray();
            if (deliveries.Length == 0) Detail("Mind delivery: not reported for this member.");
            foreach (var delivery in deliveries) Link(delivery.Packet + " · " + delivery.Basis, delivery.Packet);
        }
        else
        {
            var group = runs.Groups.FirstOrDefault(item => item.Id == id);
            if (group is null) { DetailTitle(id); Detail("This group has no applied attachment at this clock position."); return; }
            DetailTitle(group.Members.Count == 0 ? "Observer scope · no child starts" : "Observed sub-agent group");
            Detail(group.Id, true); Detail("Derived ROOT-session observation grouping.");
            Link("ROOT observation scope · " + group.RootSession, group.RootSession);
            Detail("Observer attachment: " + ReplayTime.Format(group.Attached));
            Detail("Observer close: " + ReplayTime.Format(group.Closed));
            Detail(group.Counts);
            Detail("Latest starts/stops describe response activity. They do not report task success or child Session ends.");
            Detail("Immediate spawner: not reported.");
            Detail("Workflow, name, phase and purpose: not reported.");
            Detail("Model, plan owner, script and outcomes: not reported.");
            if (group.Members.Count == 0) Detail("No child starts observed. Attachment and closure do not assert spawned work.");
            if (group.Folded) Detail("Canvas/timeline folded above forty observed members. The observed members are listed here.");
            foreach (var member in group.Members)
                ObservedLink((member.Role ?? "type not reported") + " · " + member.Activity + " · " + member.Id, member.Id, member: true);
        }
        Detail("Read-only observations. Membership supplies no inherited Mind delivery, credentials or approval.");
    }

    private void ObservedLink(string text, string id, bool member = false)
    {
        var button = ActionButton(text, () => _controller.SelectObserved(id, member));
        button.HorizontalAlignment = HorizontalAlignment.Stretch; button.HorizontalContentAlignment = HorizontalAlignment.Left;
        button.Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Night.Secondary };
        _details.Children.Add(button);
    }
}
