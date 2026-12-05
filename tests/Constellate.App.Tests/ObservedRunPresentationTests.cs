using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.Input;
using Avalonia.Interactivity;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class ObservedRunPresentationTests
{
    [AvaloniaFact]
    public void AppliedObservedMembersHaveARootAnchoredTrayWithoutInventedSessionHistory()
    {
        var document = Recording();
        var controller = new ReplayController(document); controller.Seek(document.LastSequence);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            ShowConnections(window);
            var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
            Assert.Equal(2, controller.Scene.Sessions.Count);
            Assert.Empty(controller.Scene.Deliveries); Assert.Empty(controller.Scene.Words);
            Assert.Contains("root", canvas.VisibleNodeIds); Assert.Contains("unrelated", canvas.VisibleNodeIds);
            Assert.Contains("group-a", canvas.VisibleNodeIds);
            Assert.Contains("child-a", canvas.VisibleNodeIds); Assert.Contains("child-b", canvas.VisibleNodeIds);
            controller.SelectObserved("group-a"); Settle();
            Assert.Contains("Derived ROOT-session observation grouping.", Labels(window));
            Assert.Contains("Immediate spawner: not reported.", Labels(window));
            Assert.Contains("Workflow, name, phase and purpose: not reported.", Labels(window));
            Assert.Contains("Model, plan owner, script and outcomes: not reported.", Labels(window));
            Assert.False(controller.CanCompose);
            Capture(window, "observed-group-canvas-controlled-preview.png");
            controller.SetView(ReplayView.Timeline); Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            Assert.Contains("group-a", timeline.VisibleNodeIds); Assert.Contains("child-a", timeline.VisibleNodeIds);
            var point = timeline.PositionOf("child-a")!.Value;
            Click(window, timeline.TranslatePoint(point, window)!.Value);
            Assert.Equal(ReplaySelectionKind.ObservedMember, controller.SelectionKind); Assert.Equal("child-a", controller.Selection);
            Assert.Contains("Last reported type: explore", Labels(window));
            Assert.Contains("Mind delivery: not reported for this member.", Labels(window));
            Capture(window, "observed-group-timeline-controlled-preview.png");
        }
        finally { window.Close(); }
    }

    [Fact]
    public void OnlyAppliedMarkedRecordsAtTheSequenceFenceCanSupplyGroupsOrMembers()
    {
        var document = Recording();
        Assert.Empty(document.At(2).Runs.Groups); Assert.Empty(document.At(3).Runs.Members);
        Assert.Single(document.At(4).Runs.Members); Assert.True(document.At(4).Runs.Members["child-a"].LatestIsStart);
        Assert.False(document.At(5).Runs.Members["child-a"].LatestIsStart);
        var rawStart = document.Records.Select(record => record.Event.Seq == 4 ? record with { Metadata = record.Metadata with { Projection = ProjectionDisposition.RawOnly } } : record);
        var raw = ReplayDocument.FromRecordedEvents(rawStart).At(6);
        Assert.False(raw.Runs.Members.ContainsKey("child-a")); Assert.Single(raw.Runs.Members);
        var rawGroup = document.Records.Select(record => record.Event.Seq == 3 ? record with { Metadata = record.Metadata with { Projection = ProjectionDisposition.RawOnly } } : record);
        Assert.Empty(ReplayDocument.FromRecordedEvents(rawGroup).At(6).Runs.Groups);
        var rawRoot = document.Records.Select(record => record.Event.Seq == 1 ? record with { Metadata = record.Metadata with { Projection = ProjectionDisposition.RawOnly } } : record);
        Assert.Empty(ReplayDocument.FromRecordedEvents(rawRoot).At(6).Runs.Groups);
        var legacy = document.Records.Select(record => record.Event.Seq == 3 ? record with { Event = record.Event with
            { Payload = JsonSerializer.SerializeToElement(new { Run = new { id = "group-a", origin = "derived-session-group" } }) } } : record);
        Assert.Empty(ReplayDocument.FromRecordedEvents(legacy).At(6).Runs.Groups);
        Assert.Empty(ReplayDocument.FromAuthoredEvents(document.Events).At(6).Runs.Groups);
        var scene = document.At(6); Assert.Same(scene.Runs, TimelineProjection.Create(document, scene).Runs);
    }

    [AvaloniaFact]
    public void LatestCanonicalResponseObservationWinsEvenWhenItsTimestampIsLateAndClosureLeavesMissingStopsMissing()
    {
        var late = Record(7, SceneKind.RunMemberStarted, "root", new { runProtocol = "observed-subagents-v1", Run = new { id = "group-a" }, Member = new { id = "child-a" } },
            at: DateTimeOffset.UnixEpoch.AddMinutes(1));
        var closed = Record(8, SceneKind.RunEnded, "root", new { runProtocol = "observed-subagents-v1", Run = new { id = "group-a" } });
        var document = ReplayDocument.FromRecordedEvents(Recording().Records.Concat([late, closed]));
        var scene = document.At(8); var group = Assert.Single(scene.Runs.Groups); var child = scene.Runs.Members["child-a"];
        Assert.Equal(2, group.Members.Count); Assert.NotNull(group.Closed);
        Assert.True(child.LatestIsStart); Assert.Equal(late.Event.At, child.LastStarted); Assert.Equal("explore", child.Role);
        Assert.Equal(DateTimeOffset.UnixEpoch.AddMinutes(5), child.LastStopped);
        Assert.Contains("stop not reported", child.Activity, StringComparison.Ordinal);
        Assert.Equal(2, scene.Sessions.Count); Assert.All(scene.Sessions.Values, session => Assert.Null(session.Ended));
        Assert.Empty(scene.Deliveries); Assert.Empty(scene.Artifacts); Assert.Empty(scene.Checks);
        Assert.Same(scene.Runs, TimelineProjection.Create(document, scene).Runs);
        var controller = new ReplayController(document); controller.Seek(8); controller.SelectObserved("child-a", member: true);
        var window = App.CreateWindow(controller); window.Show();
        try { Settle(); Assert.Contains("Observer scope: closed · this does not supply a missing member stop", Labels(window)); Assert.Contains("Child Session end and task outcome: not reported.", Labels(window)); }
        finally { window.Close(); }
    }

    [Theory]
    [InlineData("orphan-group")]
    [InlineData("unknown-stop")]
    [InlineData("wrong-root")]
    [InlineData("standalone-child")]
    [InlineData("cross-group")]
    [InlineData("self-child")]
    [InlineData("group-as-child")]
    public void OrphanAndConflictingAncestryNeverCreatesOrAdoptsAMember(string condition)
    {
        var records = Recording().Records.ToList();
        var root = condition == "wrong-root" ? "unrelated" : "root";
        var group = condition == "orphan-group" ? "missing" : "group-a";
        var child = condition switch { "standalone-child" => "unrelated", "self-child" => "root", "group-as-child" => "group-a", _ => "unknown" };
        var kind = condition == "unknown-stop" ? SceneKind.RunMemberEnded : SceneKind.RunMemberStarted;
        if (condition == "cross-group")
        {
            records.Add(Record(7, SceneKind.RunStarted, "unrelated", new { runProtocol = "observed-subagents-v1", Run = new { id = "group-b", origin = "derived-session-group" } }));
            root = "unrelated"; group = "group-b"; child = "child-a";
        }
        records.Add(Record(records[^1].Event.Seq + 1, kind, root, new { runProtocol = "observed-subagents-v1", Run = new { id = group }, Member = new { id = child } }));
        if (condition is "self-child" or "group-as-child")
        { Assert.Throws<MindStoreException>(() => ReplayDocument.FromRecordedEvents(records)); return; }
        var scene = ReplayDocument.FromRecordedEvents(records).At(records[^1].Event.Seq);
        Assert.Equal(2, scene.Runs.Members.Count); Assert.Equal("group-a", scene.Runs.Members["child-a"].GroupId);
        Assert.DoesNotContain(scene.Runs.Groups.SelectMany(item => item.Members), member => member.Id == "unknown");
        if (condition == "cross-group") Assert.Empty(scene.Runs.Groups.Single(item => item.Id == "group-b").Members);
    }

    [Fact]
    public void RootEndAndZeroActiveMembersDoNotInventAnObserverEndAndUnknownStopsDoNotCreateMembers()
    {
        var prefix = Recording().Records.Take(5).ToList();
        prefix.Add(Record(6, SceneKind.SessionEnded, "root", new { }));
        var scene = ReplayDocument.FromRecordedEvents(prefix).At(6);
        Assert.Null(Assert.Single(scene.Runs.Groups).Closed); Assert.Equal(0, scene.Runs.Groups[0].LatestStarts);
        prefix.Add(Record(7, SceneKind.RunEnded, "root", new { runProtocol = "observed-subagents-v1", Run = new { id = "group-a" } }));
        prefix.Add(Record(8, SceneKind.RunMemberStarted, "root", new { runProtocol = "observed-subagents-v1", Run = new { id = "group-a" }, Member = new { id = "post-close" } }));
        Assert.Single(ReplayDocument.FromRecordedEvents(prefix).At(8).Runs.Members);
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(40)]
    [InlineData(41)]
    public void CountsAndFoldingUseDistinctObservedMembersWithoutInventingPlannedAgents(int count)
    {
        var records = Recording().Records.Take(3).ToList();
        for (var i = 0; i < count; i++) records.Add(Record(i + 4, SceneKind.RunMemberStarted, "root",
            new { runProtocol = "observed-subagents-v1", Run = new { id = "group-a" }, Member = new { id = "member-" + i } }));
        records.Add(Record(count + 4, SceneKind.RunEnded, "root", new { runProtocol = "observed-subagents-v1", Run = new { id = "group-a" } }));
        var document = ReplayDocument.FromRecordedEvents(records); var controller = new ReplayController(document); controller.Seek(document.LastSequence);
        var group = Assert.Single(controller.Scene.Runs.Groups);
        Assert.Equal(count, group.Members.Count); Assert.Equal(count > 40, group.Folded); Assert.Equal(count, group.LatestStarts);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            ShowConnections(window);
            var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
            Assert.Equal(count > 40 ? 0 : count, canvas.VisibleNodeIds.Count(id => id.StartsWith("member-", StringComparison.Ordinal)));
            controller.SelectObserved("group-a"); Settle();
            if (count == 0) Assert.Contains("Observer scope · no child starts", Labels(window));
            if (count >= 40) Capture(window, "observed-group-canvas-" + count + "-controlled-preview.png");
            controller.SetView(ReplayView.Timeline); Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            Assert.Equal(count > 40 ? 0 : count, timeline.VisibleNodeIds.Count(id => id.StartsWith("member-", StringComparison.Ordinal)));
            if (count > 0) { controller.SelectObserved("member-" + (count - 1), member: true); Settle(); Assert.Contains("Observed sub-agent member", Labels(window)); }
            if (count >= 40) Capture(window, "observed-group-" + count + "-controlled-preview.png");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void AddingMembersKeepsRootAndUnrelatedCanvasPositionsAndSelectionSurvivesClockAndViewChanges()
    {
        var controller = new ReplayController(Recording()); controller.Seek(2);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            ShowConnections(window);
            var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
            var root = canvas.PositionOf("root"); var unrelated = canvas.PositionOf("unrelated");
            controller.Seek(6); Settle(); Assert.Equal(root, canvas.PositionOf("root")); Assert.Equal(unrelated, canvas.PositionOf("unrelated"));
            Click(window, canvas.TranslatePoint(canvas.PositionOf("child-b")!.Value, window)!.Value);
            Assert.Equal(ReplaySelectionKind.ObservedMember, controller.SelectionKind); Assert.Equal("child-b", controller.Selection);
            controller.SetView(ReplayView.Timeline); controller.Seek(3); Settle();
            Assert.Equal("child-b", controller.Selection); Assert.Contains("This member has no applied start at this clock position.", Labels(window));
            Assert.False(controller.CanCompose); controller.Seek(6); Settle(); Assert.Contains("Observed sub-agent member", Labels(window));
            var sibling = Record(7, SceneKind.RunStarted, "root", new { runProtocol = "observed-subagents-v1", Run = new { id = "empty-scope", origin = "derived-session-group" } });
            controller.Receive(ReplayDocument.FromRecordedEvents(Recording().Records.Append(sibling))); controller.Seek(7); controller.SetView(ReplayView.Workspace);
            controller.SelectObserved("empty-scope"); Settle();
            Assert.Equal(root, canvas.PositionOf("root")); Assert.Equal(unrelated, canvas.PositionOf("unrelated"));
            Assert.DoesNotContain("child-b", canvas.VisibleNodeIds); Assert.Contains("Observer scope · no child starts", Labels(window));
            Click(window, canvas.TranslatePoint(canvas.PositionOf("group-a")!.Value, window)!.Value);
            Assert.Equal("group-a", controller.Selection); Assert.Contains("child-b", canvas.VisibleNodeIds);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ExistingAuthoredCheckpointRemainsTwentyOneEventsAndGroupsSupplyNoInheritedRuleOrDelivery()
    {
        var story = ReplayTests.Story(); Assert.Equal(21, story.Events.Count); Assert.Empty(story.At(21).Runs.Groups);
        var records = story.Events.Select(item => new RecordedEvent(item, new("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))).ToList();
        var root = story.Events.Single(item => item.Kind == SceneKind.SessionStarted && item.Session == "chat-1");
        SceneEvent Run(long seq, SceneKind kind, object payload) => root with { Seq = seq, SourceId = "group-source-" + seq, Kind = kind, How = Observed.Observed, Payload = JsonSerializer.SerializeToElement(payload) };
        foreach (var item in new[] {
            Run(22, SceneKind.RunStarted, new { runProtocol = "observed-subagents-v1", Run = new { id = "checkpoint-r1", origin = "derived-session-group" } }),
            Run(23, SceneKind.RunMemberStarted, new { runProtocol = "observed-subagents-v1", Run = new { id = "checkpoint-r1" }, Member = new { id = "observed-child" } }) })
            records.Add(new(item, new("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
        var scene = ReplayDocument.FromRecordedEvents(records).At(23);
        Assert.Equal(story.At(21).Deliveries, scene.Deliveries); Assert.Equal(story.At(21).Trace("r2-17-before"), scene.Trace("r2-17-before"));
        Assert.DoesNotContain("observed-child", scene.Sessions.Keys); Assert.DoesNotContain(scene.Deliveries, delivery => delivery.Session == "observed-child");
        Assert.Equal(4, scene.Sessions.Count); Assert.Single(scene.Runs.Members);
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records)); controller.Seek(23); controller.SelectObserved("checkpoint-r1");
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            Settle(); Assert.Contains("Derived ROOT-session observation grouping.", Labels(window));
            controller.Select("checkpoint-r1"); Settle();
            Assert.Equal(ReplaySelectionKind.LedgerItem, controller.SelectionKind); Assert.DoesNotContain("Derived ROOT-session observation grouping.", Labels(window));
        }
        finally { window.Close(); }
    }

    private static string[] Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text ?? "").ToArray();

    [AvaloniaFact]
    public void ObservedTrayCannotCoverCheckpointArtifactOrCheckPixelsAndOriginalPointerCenters()
    {
        var story = ReplayTests.Story();
        var records = story.Events.Select(item => new RecordedEvent(item, new("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))).ToList();
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records)); controller.Seek(21); controller.Select(null);
        var window = App.CreateWindow(controller); window.Show();
        try
        {
            ShowConnections(window);
            window.GetLogicalDescendants().OfType<CheckBox>().Single(button => button.Name == "ReducedMotion").IsChecked = true;
            Settle();
            var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
            var root = canvas.PositionOf("chat-1"); var unrelated = canvas.PositionOf("chat-2");
            var before = new[] { 140d, 360d, 800d }.Select(x => TrailDigest(window, canvas, x)).ToArray();
            var scope = story.Events.Single(item => item.Kind == SceneKind.SessionStarted && item.Session == "chat-1");
            foreach (var item in new[] {
                scope with { Seq = 22, SourceId = "composite-run", Kind = SceneKind.RunStarted, How = Observed.Observed, At = story.Events[^1].At.AddMinutes(1),
                    Payload = JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = "composite-group", origin = "derived-session-group" } }) },
                scope with { Seq = 23, SourceId = "composite-member", Kind = SceneKind.RunMemberStarted, How = Observed.Observed, At = story.Events[^1].At.AddMinutes(2),
                    Payload = JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = "composite-group" }, Member = new { id = "composite-child" } }) } })
                records.Add(new(item, new("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
            controller.Receive(ReplayDocument.FromRecordedEvents(records)); controller.Seek(23); Settle();
            Assert.Equal(root, canvas.PositionOf("chat-1")); Assert.Equal(unrelated, canvas.PositionOf("chat-2"));
            Assert.Equal(before, new[] { 140d, 360d, 800d }.Select(x => TrailDigest(window, canvas, x)).ToArray());
            Capture(window, "observed-group-checkpoint-composite-controlled-preview.png");
            Point OriginalCenter(double y) => canvas.TranslatePoint(new Point(140, y).Transform(canvas.SceneToCanvas), window)!.Value;
            Click(window, OriginalCenter(427)); Assert.Equal("ImportBatch.cs@1", controller.Selection); Assert.Equal(ReplaySelectionKind.LedgerItem, controller.SelectionKind);
            Click(window, OriginalCenter(497)); Assert.Equal("r1-17-before", controller.Selection); Assert.Equal(ReplaySelectionKind.LedgerItem, controller.SelectionKind);
            Assert.Contains("23 rows", Labels(window).First(text => text.StartsWith("× Failed", StringComparison.Ordinal)), StringComparison.Ordinal);
            Assert.Contains("composite-child", canvas.VisibleNodeIds);
            window.MouseMove(new Point(80, 35));
            var reviewer = story.Events.Single(item => item.Kind == SceneKind.SessionStarted && item.Session == "chat-3");
            var extra = reviewer with { Seq = 24, SourceId = "composite-dense-artifact", Kind = SceneKind.FileWritten, At = story.Events[^1].At.AddMinutes(3),
                Payload = JsonSerializer.SerializeToElement(new { Artifact = new { id = "composite-reviewer-file", path = "review.txt", digest = "controlled-composite-version" } }) };
            records.Add(new(extra, new("receipt-24", extra.Workspace, extra.SourceId, 24), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)));
            // Omit the group records so the raw-only warning cannot change the viewport between renders.
            var withoutGroup = records.Where(record => record.Event.Seq is not (22 or 23));
            controller.Receive(ReplayDocument.FromRecordedEvents(withoutGroup)); controller.Seek(24); controller.Select(null); Settle();
            var denseBounds = canvas.Bounds;
            var denseBefore = new[] { 140d, 360d, 580d, 800d }.Select(x => TrailDigest(window, canvas, x)).ToArray();
            controller.Receive(ReplayDocument.FromRecordedEvents(records)); controller.Seek(24); Settle();
            Assert.Equal(denseBounds, canvas.Bounds);
            Assert.Equal(denseBefore, new[] { 140d, 360d, 580d, 800d }.Select(x => TrailDigest(window, canvas, x)).ToArray());
            Assert.DoesNotContain("composite-child", canvas.VisibleNodeIds); // No free panel rectangle: preserve every core trail.
            controller.Select("chat-1", InspectorTab.Inspector); Settle();
            var groupLink = window.GetLogicalDescendants().OfType<Button>().Single(button =>
                button.GetLogicalDescendants().OfType<TextBlock>().Any(block => block.Text?.Contains("derived ROOT grouping", StringComparison.Ordinal) == true));
            groupLink.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            Assert.Equal(ReplaySelectionKind.ObservedRun, controller.SelectionKind); Assert.Equal("composite-group", controller.Selection);
            Assert.Contains("1 observed members · 1 latest start · 0 latest stop", Labels(window));
            Capture(window, "observed-group-dense-core-controlled-preview.png");
        }
        finally { window.Close(); }
    }

    private static string TrailDigest(Window window, WorkspaceCanvas canvas, double rootX)
    {
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        using var stream = new MemoryStream(); frame.Save(stream, Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
        using var bitmap = SkiaSharp.SKBitmap.Decode(stream.ToArray());
        var scale = frame.PixelSize.Width / window.ClientSize.Width;
        var top = canvas.TranslatePoint(new Point(rootX - 20, 405).Transform(canvas.SceneToCanvas), window)!.Value;
        var bottom = canvas.TranslatePoint(new Point(rootX + 200, 533).Transform(canvas.SceneToCanvas), window)!.Value;
        var bytes = new List<byte>();
        for (var y = (int)(top.Y * scale); y < (int)(bottom.Y * scale); y++)
        for (var x = (int)(top.X * scale); x < (int)(bottom.X * scale); x++)
        { var pixel = bitmap.GetPixel(x, y); bytes.Add(pixel.Red); bytes.Add(pixel.Green); bytes.Add(pixel.Blue); bytes.Add(pixel.Alpha); }
        Assert.True(bytes.Count > 0);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes.ToArray()));
    }

    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static void ShowConnections(Window window)
    {
        // The Workspace opens on the graph; the toggle then offers the summary cards.
        Settle();
        var toggle = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ShowConnections");
        Assert.Equal(MainWindow.ShowSummaryLabel, toggle.Content);
    }

    private static void Click(Window window, Point point) { window.MouseMove(point); window.MouseDown(point, MouseButton.Left); window.MouseUp(point, MouseButton.Left); Settle(); }
    private static void Capture(Window window, string name)
    {
        Settle(); using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static ReplayDocument Recording() => ReplayDocument.FromRecordedEvents([
        Record(1, SceneKind.SessionStarted, "root", new { role = "controlled root" }),
        Record(2, SceneKind.SessionStarted, "unrelated", new { role = "unrelated" }),
        Record(3, SceneKind.RunStarted, "root", new { runProtocol = "observed-subagents-v1", Run = new { id = "group-a", origin = "derived-session-group" } }),
        Record(4, SceneKind.RunMemberStarted, "root", new { runProtocol = "observed-subagents-v1", Run = new { id = "group-a" }, Member = new { id = "child-a", role = "explore" } }),
        Record(5, SceneKind.RunMemberEnded, "root", new { runProtocol = "observed-subagents-v1", Run = new { id = "group-a" }, Member = new { id = "child-a" } }),
        Record(6, SceneKind.RunMemberStarted, "root", new { runProtocol = "observed-subagents-v1", Run = new { id = "group-a" }, Member = new { id = "child-b" } })
    ]);

    private static RecordedEvent Record(long seq, SceneKind kind, string session, object payload,
        ProjectionDisposition projection = ProjectionDisposition.Applied, DateTimeOffset? at = null)
    {
        var observed = new SceneEvent(seq, "controlled-" + seq, at ?? DateTimeOffset.UnixEpoch.AddMinutes(seq), "workspace", session,
            HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        return new(observed, new("controlled-receipt-" + seq, "workspace", observed.SourceId, seq), new(projection, ExportStatus.NotApplicable, false));
    }
}
