using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly StackPanel _harnessChoices = new()
    {
        Name = "HarnessFilters", Orientation = Orientation.Horizontal, Spacing = 5, VerticalAlignment = VerticalAlignment.Center
    };
    private readonly List<(HarnessId? Filter, ToggleButton Button)> _harnessButtons = [];
    private readonly HashSet<HarnessId> _seenHarnesses = [];
    private readonly TextBlock _harnessSelectionNote = new()
    {
        Name = "HarnessSelectionNote", FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap
    };

    private Control HarnessChoices()
    {
        _harnessChoices.Children.Add(new TextBlock
        {
            Text = "Harness", FontSize = 11, Foreground = Night.Secondary, VerticalAlignment = VerticalAlignment.Center
        });
        Add(null, "All", "All harnesses");
        foreach (var harness in PresenceProjection.SupportedReaders)
            Add(harness, HarnessPresentation.Monogram(harness), HarnessPresentation.Name(harness));
        return _harnessChoices;

        void Add(HarnessId? filter, string label, string name)
        {
            var button = new ToggleButton { Name = "HarnessFilter" + (filter?.ToString() ?? "All"),
                Content = new TextBlock { Text = label }, FontSize = 11, Padding = new Thickness(8, 4), MinHeight = 26 };
            AutomationProperties.SetName(button, name);
            WindowDecorationProperties.SetElementRole(button, WindowDecorationsElementRole.User);
            ToolTip.SetTip(button, filter is null ? "Show activity from all harnesses."
                : "Show " + name + " activity. Select again to show all harnesses.");
            button.Click += (_, _) =>
            {
                _controller.SetHarnessFilter(_controller.HarnessFilter == filter ? null : filter);
                button.IsChecked = _controller.HarnessFilter == filter;
            };
            _harnessButtons.Add((filter, button)); _harnessChoices.Children.Add(button);
        }
    }

    private void RefreshHarnessChoices()
    {
        var scene = _controller.Scene;
        // Once a harness has been seen, its control stays reachable in earlier history.
        _seenHarnesses.UnionWith(scene.Sessions.Values.Select(item => item.Harness).Where(item => item != HarnessId.None));
        var filter = _controller.HarnessFilter;
        _harnessChoices.IsVisible = _seenHarnesses.Count > 1 || filter is not null;
        _unreportedHarness.IsVisible = !_harnessChoices.IsVisible && (_workspace is null || _controller.IsReplay);
        foreach (var (value, button) in _harnessButtons)
        {
            var active = value == filter;
            button.IsVisible = value is null || active || _seenHarnesses.Contains(value.Value);
            button.IsChecked = active;
            button.Background = active ? Night.Text : Night.Raised;
            button.Foreground = active ? Night.Ground : Night.Text;
            ((TextBlock)button.Content!).Foreground = button.Foreground;
            button.BorderBrush = active ? Night.Text : Night.Line;
        }

        var selection = _controller.Selection;
        var selectedHarness = selection is null || filter is null ? null : _controller.SelectionKind switch
        {
            ReplaySelectionKind.ObservedRun => scene.Runs.Groups.FirstOrDefault(group => group.Id == selection)?.Harness,
            ReplaySelectionKind.ObservedMember => scene.Runs.Members.GetValueOrDefault(selection) is { } member
                ? scene.Sessions.GetValueOrDefault(member.RootSession)?.Harness : null,
            ReplaySelectionKind.RecordedTurn => MemorySearchPresentation.SessionHarness(scene, _controller.SelectedRecordedTurn),
            ReplaySelectionKind.LedgerItem => SelectionHarness(scene, selection),
            _ => null
        };
        _harnessSelectionNote.IsVisible = _controller.View != ReplayView.Presence && selectedHarness is not (null or HarnessId.None) && selectedHarness != filter;
        _harnessSelectionNote.Text = _harnessSelectionNote.IsVisible
            ? "Selected evidence is outside the " + HarnessPresentation.Name(filter!.Value) + " filter." : null;
    }

    private static HarnessId? SelectionHarness(ReplayScene scene, string id)
    {
        if (scene.Sessions.GetValueOrDefault(id) is { } session) return session.Harness;
        var artifact = scene.Checks.GetValueOrDefault(id) is { } check ? scene.Artifacts.GetValueOrDefault(check.Artifact) : scene.Artifacts.GetValueOrDefault(id);
        if (artifact is not null) return scene.Sessions.GetValueOrDefault(artifact.Session)?.Harness;
        var recipients = scene.Deliveries.Where(delivery => delivery.Packet == id)
            .Select(delivery => scene.Sessions.GetValueOrDefault(delivery.Session)?.Harness).Distinct().ToArray();
        return recipients.Length == 1 ? recipients[0] : null;
    }
}
