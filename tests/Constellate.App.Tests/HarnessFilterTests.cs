using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class HarnessFilterTests
{
    [AvaloniaFact]
    public void HarnessScopeFollowsTheFrameAndRetainsTheSelectedEvidenceAndClock()
    {
        var document = MixedStory();
        var controller = new ReplayController(document);
        controller.ShowMoment(StoryMoment.Passing);
        var scene = controller.Scene;
        var selection = controller.Selection!;
        var path = scene.Trace(selection);
        Assert.Equal(6, path.Count);
        var exactWords = scene.Words[path[^1]].Text;
        var window = App.CreateWindow(controller);
        window.Show();
        Settle();
        try
        {
            Click(window, "ShowConnections");
            var inspect = Find<ScrollViewer>(window, "WorkspaceStory").GetLogicalDescendants().OfType<Button>()
                .Single(button => button.Content is string caption && caption.StartsWith("Inspect result", StringComparison.Ordinal));
            inspect.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            Click(window, "HarnessFilterCopilot");
            var story = Find<ScrollViewer>(window, "WorkspaceStory");
            Assert.DoesNotContain(Labels(story), text => text.Contains("24 rows", StringComparison.Ordinal));
            Assert.Single(Labels(story), text => text.Contains("23 rows", StringComparison.Ordinal));
            var active = Find<ToggleButton>(window, "HarnessFilterCopilot");
            Assert.Same(Night.Ground, Assert.IsType<TextBlock>(active.Content).Foreground);
            Assert.Contains(exactWords, Labels(Find<Border>(window, "SelectedEvidenceFirst")));
            Assert.True(Find<TextBlock>(window, "HarnessSelectionNote").IsEffectivelyVisible);

            Click(window, "FullDetail");
            var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
            Assert.Contains("chat-1", canvas.VisibleNodeIds);
            Assert.DoesNotContain("chat-4", canvas.VisibleNodeIds);
            Assert.Contains(scene.Heads["import.checkpoint"], canvas.VisibleNodeIds);

            controller.SetView(ReplayView.Timeline);
            Settle();
            var timeline = Find<TimelineView>(window, "TimelineView");
            var scoped = timeline.Projection;
            var all = TimelineProjection.Create(document, scene);
            Assert.Equal((all.From, all.Through, all.Clock, all.ObservedThrough), (scoped.From, scoped.Through, scoped.Clock, scoped.ObservedThrough));
            Assert.Equal(new[] { "chat-1", "chat-3" }, scoped.Lanes.Select(lane => lane.SessionId).OfType<string>());
            Assert.Contains(scoped.Marks, mark => mark.Id == path[^1]);
            Assert.DoesNotContain(scoped.Marks, mark => mark.Id == selection);
            var replaced = Find<CheckBox>(window, "ReplacedDeliveriesFilter");
            replaced.IsChecked = true;
            Assert.All(timeline.Projection.Marks.Where(mark => mark.Kind == TimelineMarkKind.Delivery),
                mark => Assert.Contains(mark.Revisions, id => scene.Rules[id].State == "superseded"));
            replaced.IsChecked = false;
            Click(window, "TimelineDeliveriesButton");
            Assert.DoesNotContain(Labels(window), text => text.StartsWith("Session: chat-4 · packet:", StringComparison.Ordinal));
            Assert.Contains(Labels(window), text => text.StartsWith("Session: chat-1 · packet:", StringComparison.Ordinal));
            controller.Select(selection, InspectorTab.Inspector);

            controller.SetView(ReplayView.Memory);
            Settle();
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            Assert.Contains(exactWords, Labels(memory));
            Assert.DoesNotContain(Labels(memory), text => text.Contains("24 rows", StringComparison.Ordinal));
            Assert.Contains(exactWords, Labels(Find<Border>(window, "SelectedEvidenceFirst")));

            controller.SetView(ReplayView.Presence);
            Settle();
            Assert.Equal(1, Find<Button>(window, "PresenceHarnessCopilot").Opacity);
            Assert.True(Find<Button>(window, "PresenceHarnessClaudeCode").Opacity < 1);

            controller.SetView(ReplayView.Workspace);
            Click(window, "HarnessFilterClaudeCode");
            Assert.Contains("chat-4", canvas.VisibleNodeIds);
            Assert.DoesNotContain("chat-1", canvas.VisibleNodeIds);
            Click(window, "HarnessFilterClaudeCode");
            Assert.Contains("chat-1", canvas.VisibleNodeIds);
            Assert.Contains("chat-4", canvas.VisibleNodeIds);
            Assert.Equal(true, Find<ToggleButton>(window, "HarnessFilterAll").IsChecked);
            Assert.Same(scene, controller.Scene);
            Assert.Equal(selection, controller.Selection);
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
            Assert.Equal(path, scene.Trace(selection));
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void AFilterBeforeItsFirstObservationRetainsItsResetAndNeverGrantsApproval()
    {
        var document = MixedStory();
        var controller = new ReplayController(document);
        controller.Connect(null);
        var window = App.CreateWindow(controller);
        window.Show();
        Settle();
        try
        {
            var navigation = controller.NavigationVersion;
            Click(window, "HarnessFilterCodex");
            // Invalidate pending Overseer consent while keeping the live clock and selection.
            Assert.Equal(navigation + 1, controller.NavigationVersion);
            Assert.True(controller.FollowingLive);
            Assert.Equal(document.LastSequence, controller.Scene.Seq);
            var waiting = document.At(14).PendingProposals.Single();
            controller.ShowMoment(StoryMoment.Waiting);
            controller.SetView(ReplayView.Timeline);
            Settle();
            var codex = Find<ToggleButton>(window, "HarnessFilterCodex");
            Assert.True(codex.IsEffectivelyVisible);
            Assert.Equal(true, codex.IsChecked);
            Assert.DoesNotContain(Find<TimelineView>(window, "TimelineView").Projection.Lanes, lane => lane.SessionId is not null);
            Assert.Equal(waiting.Id, controller.Selection);
            Assert.False(controller.CanCompose);
            Assert.False(Find<Button>(window, "SendButton").IsEnabled);
            var all = Find<ToggleButton>(window, "HarnessFilterAll");
            all.Focus(NavigationMethod.Tab);
            window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.None, null);
            window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.None, null);
            Settle();
            Assert.True(all.IsFocused);
            Assert.True(all.IsChecked);
            Assert.Equal(14, controller.Scene.Seq);
            Assert.Equal(waiting.Id, controller.Selection);
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
            Assert.Equal(3, Find<TimelineView>(window, "TimelineView").Projection.Lanes.Count(lane => lane.SessionId is not null));
            controller.Seek(1);
            Settle();
            Assert.True(all.IsEffectivelyVisible);
            Assert.True(all.IsFocused);
        }
        finally { window.Close(); }
    }

    [Fact]
    public void ScopedTimelineRetainsHumanAndUnattributedWordsAndNarrowsKnownSessionTurns()
    {
        var story = MixedStory();
        var original = story.Events[^1];
        var copilot = Turn(23, "copilot-turn", "chat-1", HarnessId.Copilot);
        var claude = Turn(24, "claude-turn", "chat-2", HarnessId.ClaudeCode);
        var unknown = Turn(25, "unknown-turn", null, HarnessId.Copilot);
        var records = story.Events.Concat([copilot, claude, unknown]).Select(item => new RecordedEvent(item,
            new("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
        var document = ReplayDocument.FromRecordedEvents(records);
        var scene = document.At(25);
        var approval = scene.Words.Values.Single(words => words.Author == "you");
        var scoped = TimelineProjection.Create(document, scene, replacedDeliveriesOnly: false, filter: HarnessId.ClaudeCode);
        var marks = scoped.Marks.Where(mark => mark.Kind == TimelineMarkKind.Words).Select(mark => mark.Id).ToArray();
        Assert.Equal(new[] { approval.Id, "claude-turn", "unknown-turn" }, marks);
        Assert.Null(MemorySearchPresentation.SessionHarness(scene, MemorySearchPresentation.Find(document, scene.Seq, approval.Id)));

        SceneEvent Turn(long seq, string id, string? session, HarnessId harness)
        {
            var at = original.At.AddSeconds(seq);
            return new(seq, id, at, original.Workspace, session, harness, SceneKind.TurnEnded, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Interaction = new { id, author = "assistant", text = "Controlled recorded words.", at } }));
        }
    }

    private static ReplayDocument MixedStory()
    {
        var events = ReplayTests.Story().Events;
        var mixed = events.Select(item => item.Session is "chat-2" or "chat-4" ? item with { Harness = HarnessId.ClaudeCode } : item);
        var codex = events[^1] with { Seq = 22, SourceId = "filter-codex-start", At = events[^1].At.AddMinutes(1),
            Session = "codex-session", Harness = HarnessId.Codex, Kind = SceneKind.SessionStarted,
            Payload = JsonSerializer.SerializeToElement(new { role = "Additional observed session" }) };
        return ReplayDocument.FromAuthoredEvents(mixed.Append(codex));
    }

    private static string[] Labels(Control root) => root.GetLogicalDescendants().OfType<TextBlock>()
        .Where(item => item.IsEffectivelyVisible).Select(item => item.Text).OfType<string>().ToArray();
    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);
    private static void Click(Window window, string name)
    {
        var button = Find<Button>(window, name);
        Assert.True(button.IsEffectivelyVisible);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }
    private static void Settle()
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }
}
