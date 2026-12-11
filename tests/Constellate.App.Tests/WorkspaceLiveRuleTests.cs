using System.Text.Json;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// Issue 10 (11 December 2026): the Workspace canvas drew one rule, and its key was the recorded run's, so a live workspace
/// showed its sessions and never a rule or a delivery. Now it draws the recorded run's rule whenever the ledger holds it, and
/// otherwise the rule selected, else the rule changed most recently, captioned from its record.
/// </summary>
public sealed class WorkspaceLiveRuleTests
{
    [AvaloniaFact]
    public void AWorkspaceWithoutTheRecordedRunsRuleDrawsItsLatestRuleOrTheSelectedOneWithTheirDeliveries()
    {
        // The recorded story with its rule under another key: the same rules, revisions and deliveries, none of them the
        // recorded run's.
        var events = ReplayTests.Story().Events.Select(item => item with
        {
            Payload = JsonSerializer.Deserialize<JsonElement>(item.Payload.GetRawText().Replace("import.checkpoint", "importer.resume", StringComparison.Ordinal))
        }).ToList();
        var controller = new ReplayController(ReplayDocument.FromAuthoredEvents(events));
        controller.Seek(controller.Document.LastSequence);
        Assert.DoesNotContain(controller.Scene.Rules.Values, rule => rule.Key == WorkspaceCanvas.RecordedRunRule);
        var window = App.CreateWindow(controller);
        window.Height = 1200;
        window.Show();
        Settle();
        try
        {
            var canvas = Assert.Single(window.GetLogicalDescendants().OfType<WorkspaceCanvas>(), item => item.Name == "WorkspaceCanvas");
            // The rule changed most recently, the approved one, is drawn with both its revisions and the lines to the sessions
            // that received them.
            Assert.Equal("importer.resume", canvas.DrawnRuleKey);
            Assert.Contains("R1  replaced", canvas.VisibleRuleCaptions);
            Assert.Contains(canvas.VisibleRuleCaptions, caption => caption.StartsWith("R2  ", StringComparison.Ordinal));
            var received = controller.Scene.Deliveries.Where(delivery =>
                controller.Scene.Rules.TryGetValue(delivery.Revision, out var rule) && rule.Key == "importer.resume").ToArray();
            Assert.NotEmpty(received);
            Assert.NotEmpty(canvas.DeliveryLines);
            AssertCaptionsApart(canvas);
            Assert.All(received, delivery => Assert.Contains(canvas.KeyboardTargets, target => target.Id == delivery.Packet));

            // Selected, the other rule is the one drawn. It has one revision, an assumption, and its caption says so and when,
            // from its record.
            var other = controller.Scene.Rules.Values.Single(rule => rule.Key == "summary.format");
            controller.Select(other.Id);
            Settle();
            Assert.Equal("summary.format", canvas.DrawnRuleKey);
            var caption = Assert.Single(canvas.VisibleRuleCaptions);
            Assert.StartsWith("R1  ", caption, StringComparison.Ordinal);
            Assert.DoesNotContain("replaced", caption, StringComparison.Ordinal);
            Assert.Contains(ReplayTime.Short(other.At!.Value), caption, StringComparison.Ordinal);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void TheRecordedRunStillDrawsItsOwnRuleWhateverIsSelected()
    {
        var controller = new ReplayController(ReplayDocument.FromAuthoredEvents(ReplayTests.Story().Events));
        controller.Seek(controller.Document.LastSequence);
        var window = App.CreateWindow(controller);
        window.Height = 1200;
        window.Show();
        Settle();
        try
        {
            var canvas = Assert.Single(window.GetLogicalDescendants().OfType<WorkspaceCanvas>(), item => item.Name == "WorkspaceCanvas");
            Assert.Equal(WorkspaceCanvas.RecordedRunRule, canvas.DrawnRuleKey);
            AssertCaptionsApart(canvas);
            Assert.Equal(["R1  replaced"], canvas.VisibleRuleCaptions.Where(caption => caption.StartsWith("R1", StringComparison.Ordinal)));
            controller.Select(controller.Scene.Rules.Values.Single(rule => rule.Key == "summary.format").Id);
            Settle();
            Assert.Equal(WorkspaceCanvas.RecordedRunRule, canvas.DrawnRuleKey);
        }
        finally { window.Close(); }
    }

    [Fact]
    public void TwoDeliveriesOfOneRevisionKeepTheirCaptionsApart()
    {
        // Seen live on the Mac: one revision received by two neighbouring sessions. Both lines leave the rule at one point, every
        // place along one crosses the other, and both captions fell back to the middle, one over the other.
        var start = new Point(160, 119);
        const double clearY = 105 + WorkspaceCanvas.RuleWordsDepth;
        var size = new Size(170, 14);
        for (var first = 300; first <= 900; first += 40)
            for (var second = first + 120; second <= 1100; second += 40)
            {
                Point a = new(first, 276), b = new(second, 276);
                var atA = WorkspaceCanvas.CaptionPlace(start, a, clearY, size, [(start, b)], []);
                var captionA = new Rect(WorkspaceCanvas.PlanRuleLine(start, a, clearY, atA).Caption, size);
                var atB = WorkspaceCanvas.CaptionPlace(start, b, clearY, size, [(start, a)], [captionA]);
                var captionB = new Rect(WorkspaceCanvas.PlanRuleLine(start, b, clearY, atB).Caption, size);
                Assert.False(captionA.Intersects(captionB), $"Sessions at {first} and {second}: the captions overlap.");
            }
    }

    private static void AssertCaptionsApart(WorkspaceCanvas canvas)
    {
        var captions = canvas.DeliveryLines.Select(line => line.Caption).ToArray();
        for (var i = 0; i < captions.Length; i++)
            for (var j = i + 1; j < captions.Length; j++)
                Assert.False(captions[i].Intersects(captions[j]), "Two delivery captions overlap.");
    }

    private static void Settle()
    {
        for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    }
}
