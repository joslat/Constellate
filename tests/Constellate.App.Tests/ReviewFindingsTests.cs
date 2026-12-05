using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Xunit;

namespace Constellate.App.Tests;

// Headless checks for the findings of the 5 December in-depth review of the desktop app.
public sealed class ReviewFindingsTests
{
    [Fact]
    public void InjectedStopSaysWhatTheRecordedFaultRowMeansFromRecordedValuesOnly()
    {
        var at = DateTimeOffset.UnixEpoch;
        Assert.Equal("Stop injected at row 17 · row 17 lost", ReplayLabels.InjectedStop(new("c", "a", false, 23, [17], 17, "before", at)));
        Assert.Equal("Stop injected at row 17 · recovered", ReplayLabels.InjectedStop(new("c", "a", true, 24, [], 17, "before", at)));
        Assert.Equal("Stop injected at row 5 · rows 5, 6 lost", ReplayLabels.InjectedStop(new("c", "a", false, 22, [5, 6], 5, "before", at)));
        Assert.Equal("Stop injected at row 9 · lost rows not reported", ReplayLabels.InjectedStop(new("c", "a", false, null, null, 9, null, at)));
        // A pass that does not report its missing rows claims no recovery.
        Assert.Equal("Stop injected at row 9 · lost rows not reported", ReplayLabels.InjectedStop(new("c", "a", true, 24, null, 9, "before", at)));
        Assert.Equal("Stop injected at row 9, after its write · no rows lost", ReplayLabels.InjectedStop(new("c", "a", false, 24, [], 9, "after", at), boundary: true));
        Assert.Equal("Fault location not reported", ReplayLabels.InjectedStop(new("c", "a", true, 24, [], null, null, at)));
        Assert.Equal("Fault location: not reported", ReplayLabels.InjectedStop(new("c", "a", true, 24, [], null, null, at), boundary: true));
    }

    [AvaloniaTheory]
    [InlineData(StoryMoment.Waiting, false)]
    [InlineData(StoryMoment.Impact, false)]
    [InlineData(StoryMoment.Passing, false)]
    [InlineData(StoryMoment.Passing, true)]
    public void DeliveryLinesKeepClearOfTheRulesWordsAndOfTheirOwnCaptions(StoryMoment moment, bool full)
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(moment);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            if (full) Click(window, "FullDetail");
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            Assert.True(canvas.IsEffectivelyVisible);
            Assert.NotEmpty(canvas.RuleWordBounds);
            Assert.NotEmpty(canvas.DeliveryLines);
            foreach (var (start, bend, end, caption) in canvas.DeliveryLines)
            {
                foreach (var words in canvas.RuleWordBounds)
                {
                    Assert.False(Crosses(start, bend, words), "A delivery line leaves its rule through the rule's words.");
                    Assert.False(Crosses(bend, end, words), "A delivery line crosses a rule's words.");
                }
                // A caption sits clear of its own line and of every other delivery line.
                foreach (var (otherStart, otherBend, otherEnd, _) in canvas.DeliveryLines)
                    Assert.False(Crosses(otherStart, otherBend, caption) || Crosses(otherBend, otherEnd, caption), "A delivery line runs through a delivery caption.");
            }
        }
        finally { window.Close(); }
    }

    [Fact]
    public void RuleLinesBendBelowTheWordsAndPutTheCaptionOnTheOpenSide()
    {
        var start = new Point(160, 119); const double clear = 157;
        foreach (var end in new[] { new Point(690, 256), new Point(40, 256), new Point(160, 256), new Point(1200, 330) })
        {
            var path = WorkspaceCanvas.PlanRuleLine(start, end, clear);
            Assert.Equal(new Point(160, clear), path.Bend);
            var caption = new Rect(path.Caption, new Size(60, 13));
            Assert.False(Crosses(path.Bend, end, caption));
            Assert.InRange(path.CaptionFraction, 0, 1);
        }
    }

    [Fact]
    public void MemoryGraphRevisionLabelsLeadWithTheRevisionAndItsState()
    {
        var document = ReplayTests.Story();
        var graph = MemoryGraph.At(document.At(document.LastSequence), document, MemoryScope.Workspace, null, null);
        var revisions = graph.Nodes.Values.Where(node => node.Key.Kind == MemoryGraphKind.Revision && node.Key.Id.StartsWith("checkpoint-", StringComparison.Ordinal))
            .ToDictionary(node => node.Key.Id, node => node);
        Assert.Equal("R1 · replaced", revisions["checkpoint-r1"].Label);
        Assert.Equal("R2 · current", revisions["checkpoint-r2"].Label);
        // The rule's name stays in the node card.
        Assert.Contains(revisions["checkpoint-r2"].Facts, fact => fact.Label == "Rule" && fact.Value == "Importer recovery rule · import.checkpoint");

        // While the proposal waits, it has no recorded predecessor yet. It still takes the number after the current rule.
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Waiting);
        var waiting = MemoryGraph.At(controller.Scene, controller.Document, MemoryScope.Workspace, null, null).Nodes.Values
            .Where(node => node.Key.Kind == MemoryGraphKind.Revision && node.Key.Id.StartsWith("checkpoint-", StringComparison.Ordinal))
            .ToDictionary(node => node.Key.Id, node => node.Label);
        Assert.Equal("R1 · current", waiting["checkpoint-r1"]);
        Assert.Equal("R2 · proposed", waiting["checkpoint-r2"]);
    }

    [AvaloniaFact]
    public void MemoryGraphKeepsAmberForRevisionsThatNeedYourEye()
    {
        Assert.NotEqual(Night.Amber, MemoryGraphCanvas.NodeTone(MemoryGraphKind.Revision));
        Assert.NotEqual(Night.Amber, MemoryGraphCanvas.NodeTone(MemoryGraphKind.Decision));
        Assert.Equal(Night.Amber, MemoryGraphCanvas.NodeTone(MemoryGraphKind.Revision, attention: true));
    }

    [Fact]
    public void VerifySummaryNamesTheRevisionTheStoreLinksToTheFailedFileAndWhoSaidTheWords()
    {
        var scene = ReplayTests.Story().At(ReplayTests.Story().LastSequence);
        var failed = new Constellate.Contracts.Evidence(new("c1", false, 17, "before", 23, [17]), new("a1"));
        var passed = new Constellate.Contracts.Evidence(new("c2", true, 17, "before", 24, []), new("a2"));
        var path = new Constellate.Contracts.Provenance(true, "a2", "chat-4", "p", "checkpoint-r2", "you", "The words.", null, null);
        // No session still holds the replaced revision: the line still names the revision the store linked to the file.
        var lines = ReplayVerification.Summarize(scene, failed, "checkpoint-r1", passed, [], [path]);
        Assert.EndsWith("rule checkpoint-r1 (R1)).", lines[1], StringComparison.Ordinal);
        Assert.EndsWith("rule checkpoint-r2 (R2)).", lines[2], StringComparison.Ordinal);
        Assert.Equal("Rule: \"The words.\", said by you.", lines[3]);
        Assert.EndsWith("rule revision not reported).", ReplayVerification.Summarize(scene, failed, null, passed, [], [path])[1], StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void TimelineLegendKeepsTheDiamondForProposalsAndGivesDeliveriesTheirOwnMark()
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Passing); controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            var legend = Assert.Single(window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text?.Contains("file observation", StringComparison.Ordinal) == true).Text!;
            Assert.Contains("▽ delivery", legend, StringComparison.Ordinal);
            Assert.Contains("◇ proposal (dashed)", legend, StringComparison.Ordinal);
            Assert.Equal(1, legend.Split('◇').Length - 1);
            Assert.Contains("◎ your sentence", legend, StringComparison.Ordinal);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TooltipsAreOnePlainSentenceWithoutTheDeveloperSchema()
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            foreach (var view in new[] { ReplayView.Workspace, ReplayView.Memory, ReplayView.Timeline })
            {
                controller.SetView(view); Settle();
                Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Control>(), control => ToolTip.GetTip(control) is string tip &&
                    (tip.Contains("TYPE:", StringComparison.Ordinal) || tip.Contains("NAME:", StringComparison.Ordinal) || tip.Contains("USE:", StringComparison.Ordinal)));
            }
            Assert.StartsWith("Select to see the evidence for this check result, Passed · 24 rows;", ReplayLabels.Tip(controller.Scene, "r2-17-before", false), StringComparison.Ordinal);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void WorkspaceGraphIsReachableByKeyboardAndNamesItsMarksToAScreenReader()
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Passing);
        var sequence = controller.Scene.Seq;
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            Assert.True(canvas.Focusable);
            Assert.Equal(WorkspaceCanvas.AccessibleName, Avalonia.Automation.AutomationProperties.GetName(canvas));
            Assert.True(canvas.Focus(Avalonia.Input.NavigationMethod.Tab)); Settle();
            var targets = canvas.KeyboardTargets;
            Assert.True(targets.Count > 5);
            Assert.Equal(targets[0].Id, canvas.KeyboardTargetId);
            Press(Avalonia.Input.Key.Down); Press(Avalonia.Input.Key.Down); Press(Avalonia.Input.Key.Up);
            var chosen = targets[1].Id;
            Assert.Equal(chosen, canvas.KeyboardTargetId);
            Assert.StartsWith(ReplayLabels.Item(controller.Scene, chosen) + ". Enter selects it.", Avalonia.Automation.AutomationProperties.GetHelpText(canvas), StringComparison.Ordinal);
            Press(Avalonia.Input.Key.Enter);
            Assert.Equal(chosen, controller.Selection);
            // The arrows move through the graph, not the clock; Enter selects, it does not approve.
            Assert.Equal(sequence, controller.Scene.Seq); Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }

        void Press(Avalonia.Input.Key key)
        {
            window.KeyPress(key, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.None, null);
            window.KeyRelease(key, Avalonia.Input.RawInputModifiers.None, Avalonia.Input.PhysicalKey.None, null); Settle();
        }
    }

    // True when any point of the segment lies inside the rectangle (sampled every half unit).
    private static bool Crosses(Point a, Point b, Rect area)
    {
        var length = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
        var steps = Math.Max(1, (int)Math.Ceiling(length * 2));
        for (var i = 0; i <= steps; i++)
        {
            var t = (double)i / steps;
            if (area.Contains(new Point(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t))) return true;
        }
        return false;
    }

    private static T Find<T>(Window window, string name) where T : Control => Assert.Single(window.GetLogicalDescendants().OfType<T>(), item => item.Name == name);
    private static void Click(Window window, string name) { Find<ToggleButton>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
}
