using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using System.Text.Json;
using Xunit;

namespace Constellate.App.Tests;

public sealed class MemoryGraphTests
{
    [AvaloniaFact]
    public void OwnedTaskKeepsItsClockAndEvidenceAcrossTimelineAndMemory()
    {
        const string task = "task:controlled";
        const string brief = "  Write the résumé.\r\nKeep the exact lines.  ";
        const string outcome = "  I reviewed the exact file.\r\nKeep the outcome.  ";
        const string session = "session:controlled";
        var start = DateTimeOffset.UnixEpoch.AddDays(1);
        var digest = "sha256:" + new string('a', 64);
        var document = ReplayDocument.FromRecordedEvents([
            Row(1, SceneKind.SettingsChanged, null, new { Decision = new { key = "test-rule" },
                Revision = new { id = "test-revision", text = "Use consistent line endings.", basis = "agent-inferred", at = start.AddSeconds(1) } }),
            Row(2, SceneKind.TaskCreated, null, new { Task = new { id = task, goal = brief } }, HarnessId.None),
            Row(3, SceneKind.SessionStarted, session, new { role = "Coding", Task = new { id = task } }),
            Row(4, SceneKind.ToolReturned, session, new { tool = "read_decision", key = "test-rule", Packet = new { id = "test-packet" },
                Revision = new { id = "test-revision" }, basis = "tool returned" }),
            Row(5, SceneKind.FileWritten, session, new { Artifact = new { id = "test-file", path = "proof.txt", digest } }),
            Row(6, SceneKind.CheckRecorded, null, new { Check = new { id = "test-check", passed = true, at = start.AddSeconds(6),
                kind = Check.FileDigestKind, observedDigest = digest },
                Artifact = new { id = "test-file" } }),
            Row(7, SceneKind.SessionEndRequested, null, new { Task = new { id = task }, Session = new { id = session }, reason = "user-request" }, HarnessId.None),
            Row(8, SceneKind.SessionEnded, session, new { origin = "owned-cli-exit", exitCode = 1 }),
            Row(9, SceneKind.TaskFinished, null, new { Task = new { id = task }, outcome,
                Evidence = new[] { new { kind = TaskLifecycleEvent.CheckEvidence, id = "test-check" } } }, HarnessId.None),
            Row(10, SceneKind.TaskArchiveChanged, null, new { Task = new { id = task }, archived = true, previous = (string?)null }, HarnessId.None),
            Row(11, SceneKind.TaskArchiveChanged, null, new { Task = new { id = task }, archived = false,
                previous = TaskLifecycleEvent.ArchiveSourcePrefix + "10" }, HarnessId.None)
        ]);
        var taskKey = new MemoryGraphKey(MemoryGraphKind.Task, task);
        Assert.Empty(MemoryGraph.At(document.At(1), document, MemoryScope.Task, task, null).Nodes);
        var requested = MemoryGraph.At(document.At(2), document, MemoryScope.Workspace, null, null);
        Assert.Equal(brief, requested.Nodes[taskKey].Words);
        Assert.Contains(requested.Edges, edge => edge.Type == "HAS_TASK" && edge.To == taskKey);
        Assert.DoesNotContain(requested.Edges, edge => edge.Type == "WORKS_ON");

        var scene = document.At(6);
        var graph = MemoryGraph.At(scene, document, MemoryScope.Task, task, HarnessId.ClaudeCode);
        Assert.Contains(graph.Edges, edge => edge.Type == "WORKS_ON" && edge.From.Id == session && edge.To == taskKey);
        Assert.Contains(graph.Edges, edge => edge.Type == "RECEIVED" && edge.To.Id == "test-packet");
        Assert.Contains(graph.Edges, edge => edge.Type == "PRODUCED" && edge.To.Id == "test-file");
        Assert.Contains(graph.Edges, edge => edge.Type == "CHECKED_AGAINST" && edge.From.Id == "test-check" && edge.To.Id == "test-file");
        Assert.Equal(taskKey, Assert.Single(MemoryGraph.At(scene, document, MemoryScope.Task, task, HarnessId.Codex).Nodes.Keys));
        Assert.DoesNotContain("recovery check passes", ReplayNarrative.For(scene).Summary, StringComparison.OrdinalIgnoreCase);
        var projection = TimelineProjection.Create(document, scene);
        var marker = Assert.Single(projection.Marks, mark => mark.Kind == TimelineMarkKind.Task);
        Assert.Equal((task, start.AddSeconds(2)), (marker.Id, marker.At!.Value));
        Assert.Equal(5, projection.AxisTickSeconds);
        Assert.Equal("File digest matches", Assert.Single(projection.Marks, mark => mark.Kind == TimelineMarkKind.Check).Label);

        var controller = new ReplayController(document);
        controller.SetView(ReplayView.Timeline);
        controller.Seek(6);
        controller.Select(session, InspectorTab.Inspector);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            Click(Find<Button>(window, "OpenTaskInMemory"));
            Assert.Equal(ReplayView.Memory, controller.View);
            Assert.Equal(task, controller.Selection);
            Assert.Equal(6, controller.Scene.Seq);
            Assert.True(Find<Button>(window, "MemoryViewButton").IsFocused);
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            Click(Find<Button>(memory, "MemoryLayoutMixed"));
            Settle();
            Assert.Contains(memory.GetLogicalDescendants().OfType<SelectableTextBlock>(), row => row.Text == brief && row.IsEffectivelyVisible);
            var timeline = Assert.Single(memory.GetLogicalDescendants().OfType<Button>(), row => row.Name == "TaskMemoryOpenTimeline" && row.IsEffectivelyVisible);
            Assert.True(timeline.Focus(NavigationMethod.Tab));
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Assert.Equal(ReplayView.Timeline, controller.View);
            Assert.Equal(task, controller.Selection);
            Assert.Equal(6, controller.Scene.Seq);
            Assert.True(Find<Button>(window, "TimelineViewButton").IsFocused);
            Assert.Equal(brief, Find<TextBlock>(window, "RecordedTaskBrief").Text);
            controller.Seek(7);
            controller.Select(session, InspectorTab.Inspector);
            Assert.Null(controller.Scene.Sessions[session].Ended);
            Assert.Contains("End requested", Find<TextBlock>(window, "RecordedSessionEndRequest").Text, StringComparison.Ordinal);
            Assert.DoesNotContain(window.GetLogicalDescendants(), node => node is Button { Name: "EndOwnedSession" });
            Assert.Single(TimelineProjection.Create(document, controller.Scene).Marks, mark => mark.Kind == TimelineMarkKind.SessionEndRequest);
            controller.Seek(8);
            Assert.NotNull(controller.Scene.Sessions[session].Ended);
            Assert.DoesNotContain(window.GetLogicalDescendants(), node => node is TextBlock { Name: "RecordedTaskOutcome" });
            controller.Seek(9);
            Assert.Equal(outcome, Find<TextBlock>(window, "RecordedTaskOutcome").Text);
            Assert.DoesNotContain(window.GetLogicalDescendants(), node => node is Button { Name: "FinishTask" });
            var completed = MemoryGraph.At(controller.Scene, document, MemoryScope.Task, task, null);
            Assert.Contains(completed.Edges, edge => edge.Type == "COMPLETION_EVIDENCE" && edge.From.Id == task && edge.To.Id == "test-check");
            Assert.Single(TimelineProjection.Create(document, controller.Scene).Marks, mark => mark.Kind == TimelineMarkKind.TaskFinished);
            controller.Seek(10);
            Assert.True(controller.Scene.IsArchivedTask(task));
            Assert.Single(TimelineProjection.Create(document, controller.Scene).Marks, mark => mark.Kind == TimelineMarkKind.TaskArchived);
            controller.SetView(ReplayView.Workspace);
            Click(Find<Button>(window, "WorkspaceTasks"));
            Assert.DoesNotContain(window.GetLogicalDescendants(), node => node is Button { Name: "WorkspaceTaskRow" });
            Assert.DoesNotContain(window.GetLogicalDescendants(), node => node is TextBlock { Name: "RecordedTaskOutcome" });
            Click(Find<Button>(window, "WorkspaceArchive"));
            Assert.False(Find<Grid>(window, "ReplayTransport").IsEnabled);
            Click(Find<Button>(window, "WorkspaceTaskRow"));
            Assert.Equal(outcome, Find<TextBlock>(window, "RecordedTaskOutcome").Text);
            Assert.Contains("Archived", Find<TextBlock>(window, "RecordedTaskArchiveState").Text, StringComparison.Ordinal);
            Assert.DoesNotContain(window.GetLogicalDescendants(), node => node is Button { Name: "ArchiveTask" or "RestoreTask" });
            Click(InspectorLink(session));
            Click(InspectorLink("test-packet"));
            Assert.Equal("test-packet", controller.LedgerSelection);
            Click(InspectorLink("test-revision"));
            Assert.Equal("test-revision", controller.LedgerSelection);
            Assert.Equal(ReplayView.Workspace, controller.View);
            Assert.Equal(10, controller.Scene.Seq);
            controller.Select("test-packet", InspectorTab.Inspector);
            Click(Find<Button>(window, "WorkspaceTasks"));
            Assert.Null(controller.LedgerSelection);
            Click(Find<Button>(window, "WorkspaceArchive"));
            Click(Find<Button>(window, "WorkspaceTaskRow"));
            controller.Seek(11);
            Assert.False(controller.Scene.IsArchivedTask(task));
            Assert.DoesNotContain(window.GetLogicalDescendants(), node => node is Button { Name: "WorkspaceTaskRow" });
            Assert.DoesNotContain(window.GetLogicalDescendants(), node => node is TextBlock { Name: "RecordedTaskOutcome" });
            Click(Find<Button>(window, "WorkspaceTasks"));
            Assert.Equal(task, Find<Button>(window, "WorkspaceTaskRow").Tag);
            Click(Find<Button>(window, "WorkspaceTaskRow"));
            Assert.Contains("Restored", Find<TextBlock>(window, "RecordedTaskArchiveState").Text, StringComparison.Ordinal);
            Assert.Single(TimelineProjection.Create(document, controller.Scene).Marks, mark => mark.Kind == TimelineMarkKind.TaskRestored);
            controller.Seek(1);
            Assert.DoesNotContain(window.GetLogicalDescendants(), node => node is TextBlock { Name: "RecordedTaskBrief" });
            controller.ShowMoment(StoryMoment.Passing);
            Assert.Null(controller.Selection);

            Click(Find<Button>(window, "ReplayPlayPause"));
            window.AdvanceReplayPlayback(WalkthroughFixesTests.Playback(document, 4.125));
            Assert.Equal(4, controller.Scene.Seq);
            Assert.True(Find<WorkspaceCanvas>(window, "WorkspaceCanvas").IsEnabled);
            Assert.False(Find<ScrollViewer>(window, "WorkspaceTaskBrowser").IsEnabled);
            Assert.Equal("Pause recording", Avalonia.Automation.AutomationProperties.GetName(Find<Button>(window, "ReplayPlayPause")));

            Button InspectorLink(string id) => window.GetLogicalDescendants().OfType<Button>()
                .First(item => Equals(item.Tag, id) && item.IsEffectivelyVisible);
        }
        finally { window.Close(); }

        RecordedEvent Row(long sequence, SceneKind kind, string? caller, object payload, HarnessId harness = HarnessId.ClaudeCode)
        {
            var sourceId = (kind switch
            {
                SceneKind.TaskCreated => TaskCreationEvent.SourcePrefix,
                SceneKind.TaskFinished => TaskLifecycleEvent.FinishSourcePrefix,
                SceneKind.SessionEndRequested => TaskLifecycleEvent.EndRequestSourcePrefix,
                SceneKind.TaskArchiveChanged => TaskLifecycleEvent.ArchiveSourcePrefix,
                _ => "controlled:"
            }) + sequence;
            var item = new SceneEvent(sequence, sourceId, start.AddSeconds(sequence), "workspace", caller, harness,
                kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
            return new(item, new("receipt:" + sequence, item.Workspace, sourceId, sequence),
                new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
        }
    }

    [Fact]
    public async Task PublicSnapshotMatchesRelateGraphCountsAndDoesNotRevealFutureTasks()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Story", "recordings", "first-live-claude", "manifest.json");
        var package = await RecordedReplayPackage.LoadAsync(path, TestContext.Current.CancellationToken);
        var document = ReplayDocument.FromPackage(package.Records.ToArray(), package.Context, package.Records);
        var replay = MemoryGraph.At(document.At(132), document, MemoryScope.Workspace, null, null);
        Assert.Equal(22, replay.Nodes.Count);
        Assert.Equal(33, replay.Edges.Count);
        Assert.Equal(13, replay.Edges.Select(edge => edge.Type).Distinct().Count());
        var workspaceTask = Assert.Single(replay.Edges, edge => edge.Type == "HAS_TASK");
        Assert.Equal(new MemoryGraphKey(MemoryGraphKind.Task, "resume-import"), workspaceTask.To);
        Assert.Equal(package.Context.Tasks.Single().Goal, replay.Nodes[workspaceTask.To].Label);
        Assert.DoesNotContain(MemoryGraph.At(document.At(0), document, MemoryScope.Workspace, null, null).Edges, edge => edge.Type == "HAS_TASK");
        Assert.DoesNotContain(MemoryGraph.At(document.At(0), document, MemoryScope.Task, workspaceTask.To.Id, null).Nodes.Keys,
            key => key.Kind == MemoryGraphKind.Task);
    }

    [Fact]
    public void PrefixAndScopeKeepRecordedEdgesAndNeverPromoteRawDeliveries()
    {
        var document = ReplayTests.Story();
        var final = document.At(21);
        var graph = MemoryGraph.At(final, document, MemoryScope.Workspace, null, null);
        var approved = new MemoryGraphKey(MemoryGraphKind.Revision, "checkpoint-r2");
        var previous = new MemoryGraphKey(MemoryGraphKind.Revision, "checkpoint-r1");
        Assert.Equal(final.Rules[approved.Id].Text, graph.Nodes[approved].Words);
        Assert.Contains(graph.Edges, edge => edge.Type == "HEAD" && edge.To == approved);
        Assert.Contains(graph.Edges, edge => edge.Type == "SUPERSEDES" && edge.From == approved && edge.To == previous);
        Assert.Contains(graph.Edges, edge => edge.Type == "DERIVED_FROM" && edge.From == approved && edge.To.Kind == MemoryGraphKind.Interaction);
        Assert.Contains(graph.Edges, edge => edge.Type == "RECEIVED" && edge.From.Id == "chat-4" && edge.At is not null);
        Assert.Contains(graph.Edges, edge => edge.Type == "RUN_ON" && edge.To == new MemoryGraphKey(MemoryGraphKind.Harness, "copilot"));
        Assert.All(graph.Edges, edge => { Assert.Contains(edge.From, graph.Nodes.Keys); Assert.Contains(edge.To, graph.Nodes.Keys); });
        var delivery = graph.Edges.First(edge => edge.Type == "RECEIVED");
        Assert.Equal(MemoryGraphKind.Packet, delivery.To.Kind);
        Assert.Contains("Acknowledgement and model use are unreported", MemoryGraph.Describe(delivery), StringComparison.Ordinal);

        var task = MemoryGraph.At(final, document, MemoryScope.Task, final.Task, null);
        Assert.Contains(task.Nodes.Keys, key => key.Kind == MemoryGraphKind.Session && key.Id == "chat-4");
        Assert.DoesNotContain(task.Nodes.Keys, key => key.Kind == MemoryGraphKind.Session && key.Id == "chat-2");
        Assert.Empty(MemoryGraph.At(document.At(0), document, MemoryScope.Task, final.Task, null).Nodes);
        var control = MemoryGraph.At(final, document, MemoryScope.Session, "chat-2", null);
        Assert.Single(control.Nodes.Keys, key => key.Kind == MemoryGraphKind.Session);
        Assert.DoesNotContain(approved, control.Nodes.Keys);
        Assert.Empty(MemoryGraph.At(final, document, MemoryScope.Personal, null, null).Nodes);

        var withoutObserver = MemoryGraph.At(final, document, MemoryScope.Workspace, null, HarnessId.Codex);
        Assert.Contains(withoutObserver.Nodes.Keys, key => key.Kind == MemoryGraphKind.Workspace);
        Assert.Contains(withoutObserver.Edges, edge => edge.Type == "HEAD" && edge.To == approved);
        Assert.DoesNotContain(withoutObserver.Nodes.Keys, key => key.Kind == MemoryGraphKind.Session);
        Assert.DoesNotContain(withoutObserver.Edges, edge => edge.Type == "RECEIVED");

        var canonical = ReplayDocument.FromRecordedEvents(document.Events.Select(item => new RecordedEvent(item,
            new EventReceipt("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq),
            new EventMetadata(item.Kind == SceneKind.ToolReturned ? ProjectionDisposition.RawOnly : ProjectionDisposition.Applied,
                ExportStatus.NotApplicable, false))));
        var rawExcluded = MemoryGraph.At(canonical.At(21), canonical, MemoryScope.Workspace, null, null);
        Assert.DoesNotContain(rawExcluded.Nodes.Keys, key => key.Kind == MemoryGraphKind.Packet && key.Id == "ctx-import-01");
    }

    [AvaloniaFact]
    public void RelationshipCaptionsFitTheirMidpointsAndBothLegendsFitAtTheMinimumSize()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Memory);
        var selection = controller.Selection;
        var clock = controller.Scene.Seq;
        var window = App.CreateWindow(controller);
        window.Width = 1100;
        window.Height = 760;
        window.Show();
        try
        {
            Settle();
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            memory.ReducedMotion = true;
            var canvas = Find<MemoryGraphCanvas>(memory, "MemoryGraphCanvas");
            Click(Find<Button>(memory, "MemoryLayoutMixed"));
            var left = canvas.TranslatePoint(default, window)!.Value.X;
            foreach (var (name, title) in new[] { ("MemoryGraphNodeLegendHeading", "Node legend"),
                ("MemoryGraphRelationshipLegendHeading", "Relationship legend") })
            {
                var heading = Find<TextBlock>(memory, name);
                Assert.Equal(title, heading.Text);
                Assert.True(heading.IsEffectivelyVisible);
                Assert.True(heading.Bounds.Width > 0 && heading.Bounds.Height > 0);
                var topLeft = heading.TranslatePoint(default, window)!.Value;
                var bottomRight = heading.TranslatePoint(new Point(heading.Bounds.Width, heading.Bounds.Height), window)!.Value;
                Assert.InRange(topLeft.X, left, left + canvas.Bounds.Width);
                Assert.InRange(bottomRight.X, left, left + canvas.Bounds.Width);
            }

            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Click(Find<Button>(memory, "MemoryGraphCloseCard"));
            Click(Find<Button>(memory, "MemoryGraphFit"));
            Assert.True(canvas.EdgeCaptions.Count > 1);
            var viewport = new Rect(canvas.Bounds.Size);
            var fitted = canvas.EdgeCaptions.ToDictionary(caption => caption.Edge);
            var covered = canvas.EdgeCaptions[^1];
            var card = Find<Border>(memory, "MemoryGraphCard");
            var margin = card.Margin;
            var alignment = card.HorizontalAlignment;
            card.HorizontalAlignment = HorizontalAlignment.Left;
            card.Width = 36; card.Height = 28;
            card.Margin = new Thickness(covered.Bounds.Center.X - 18, covered.Bounds.Center.Y - 14, 0, 0);
            card.IsVisible = true;
            Settle();
            Assert.True(new Rect(card.TranslatePoint(default, canvas)!.Value, card.Bounds.Size).Contains(covered.Bounds.Center));
            Assert.DoesNotContain(canvas.EdgeCaptions, caption => caption.Edge == covered.Edge);
            card.IsVisible = false;
            card.HorizontalAlignment = alignment;
            card.Margin = margin;
            card.ClearValue(Layoutable.WidthProperty);
            card.ClearValue(Layoutable.HeightProperty);
            Settle();
            Assert.Contains(canvas.EdgeCaptions, caption => caption.Edge == covered.Edge);
            var zoom = Find<Button>(memory, "MemoryGraphZoomIn");
            // At fit some labels are already on the readable floor. Zoom past it before comparing the same recorded edge.
            for (var step = 0; step < 3; step++) Click(zoom);
            var grown = Assert.Single(canvas.EdgeCaptions.Where(caption => fitted.TryGetValue(caption.Edge, out var before) &&
                caption.FontSize > before.FontSize).Take(1));
            canvas.SetSelection(new(null, grown.Edge));
            Settle();
            Assert.Equal(grown.Edge, canvas.EdgeCaptions[0].Edge);
            foreach (var caption in canvas.EdgeCaptions)
            {
                var from = canvas.PositionOf(caption.Edge.From)!.Value;
                var to = canvas.PositionOf(caption.Edge.To)!.Value;
                Assert.Equal((from.X + to.X) / 2, caption.Bounds.Center.X, 5);
                Assert.Equal((from.Y + to.Y) / 2, caption.Bounds.Center.Y, 5);
                Assert.Equal(caption.Edge.Type.Replace('_', ' ').ToLowerInvariant(), caption.Title);
                Assert.True(viewport.Contains(caption.Bounds.TopLeft) && viewport.Contains(caption.Bounds.BottomRight));
                Assert.DoesNotContain(canvas.EdgeCaptions, other => other.Edge != caption.Edge && other.Bounds.Intersects(caption.Bounds));
            }
            var labelPoint = canvas.TranslatePoint(canvas.EdgeCaptions[0].Bounds.TopLeft + new Vector(3, 3), window)!.Value;
            window.MouseDown(labelPoint, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(labelPoint, MouseButton.Left, RawInputModifiers.None);
            Settle();
            Assert.True(card.IsEffectivelyVisible);
            Assert.Contains(card.GetLogicalDescendants().OfType<TextBlock>(), label => label.Text == grown.Edge.Type);
            var cardBounds = new Rect(card.TranslatePoint(default, canvas)!.Value, card.Bounds.Size);
            Assert.Contains(canvas.EdgeCaptions, caption => caption.Edge == grown.Edge);
            Assert.DoesNotContain(canvas.EdgeCaptions, caption => cardBounds.Intersects(caption.Bounds));
            Assert.Equal(selection, controller.Selection);
            Assert.Equal(clock, controller.Scene.Seq);
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task LayoutsShareReadOnlyGraphSelectionAndInvalidateHeldGesturesWhenScopeChanges()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Memory);
        var selection = controller.Selection;
        var sequence = controller.Scene.Seq;
        var window = App.CreateWindow(controller);
        window.Width = 1440;
        window.Height = 900;
        window.Show();
        try
        {
            Settle();
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            memory.ReducedMotion = true;
            Assert.True(Find<Button>(memory, "MemoryDecision0").IsEffectivelyVisible);
            var canvas = Find<MemoryGraphCanvas>(memory, "MemoryGraphCanvas");
            Assert.False(canvas.IsEffectivelyVisible);
            Click(Find<Button>(memory, "MemoryLayoutMixed"));
            Assert.True(canvas.IsEffectivelyVisible);
            Assert.False(Find<StackPanel>(memory, "MemorySearchPanel").IsEffectivelyVisible);
            var mixed = Find<StackPanel>(memory, "MemoryGraphRecords");
            var selected = new MemoryGraphSelection(new(MemoryGraphKind.Revision, "checkpoint-r2"), null);
            var row = Assert.Single(mixed.Children.OfType<Button>(), button => Equals(button.Tag, selected));
            Assert.True(row.Focus(NavigationMethod.Tab));
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Settle();
            Assert.Contains(memory.GetLogicalDescendants().OfType<SelectableTextBlock>(), item => item.IsEffectivelyVisible &&
                item.Name == "MemoryGraphExactWords" && item.Text == controller.Scene.Rules["checkpoint-r2"].Text);

            Click(Find<Button>(memory, "MemoryGraphRelationships"));
            var received = mixed.Children.OfType<Button>().First(button => button.Tag is MemoryGraphSelection { Edge.Type: "RECEIVED" });
            Click(received);
            // The List layout opens on the rules whatever the graph has selected (8 December); Records lists the selection's record.
            Click(Find<Button>(memory, "MemoryLayoutList"));
            Assert.False(canvas.IsEffectivelyVisible);
            Assert.True(memory.IsWorkspaceList);
            Assert.Equal("Records", Find<Button>(memory, "MemoryListContent").Content);
            Click(Find<Button>(memory, "MemoryListContent"));
            Assert.False(memory.IsWorkspaceList);
            Assert.Equal("Rules", Find<Button>(memory, "MemoryListContent").Content);
            Assert.Contains(Find<StackPanel>(memory, "MemoryGraphDetails").GetLogicalDescendants().OfType<TextBlock>(), item => item.IsEffectivelyVisible &&
                item.Text!.Contains("Acknowledgement and model use are unreported", StringComparison.Ordinal));
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            var card = Find<Border>(memory, "MemoryGraphCard");
            Assert.True(card.IsEffectivelyVisible);
            Assert.Contains(card.GetLogicalDescendants().OfType<TextBlock>(), item => item.IsEffectivelyVisible &&
                item.Text!.Contains("Acknowledgement and model use are unreported", StringComparison.Ordinal));
            Click(Find<Button>(memory, "MemoryGraphCloseCard"));
            Assert.False(card.IsEffectivelyVisible);
            var nodeLegend = Find<Expander>(memory, "MemoryGraphNodeLegend");
            var edgeLegend = Find<Expander>(memory, "MemoryGraphRelationshipLegend");
            nodeLegend.IsExpanded = edgeLegend.IsExpanded = true;
            Settle();
            Assert.Contains(nodeLegend.GetLogicalDescendants().OfType<TextBlock>(), item => item.IsEffectivelyVisible && item.Text == "Harness · CP, CC or CX");
            foreach (var relationship in MemoryGraph.Relationships.Keys)
                Assert.Contains(edgeLegend.GetLogicalDescendants().OfType<TextBlock>(), item => item.IsEffectivelyVisible && item.Text!.StartsWith(relationship + " ·", StringComparison.Ordinal));
            nodeLegend.IsExpanded = edgeLegend.IsExpanded = false;
            Settle();

            Click(Find<Button>(memory, "MemoryGraphFit"));
            var anchor = new MemoryGraphKey(MemoryGraphKind.Workspace, controller.Scene.Workspace);
            var start = Assert.IsType<Point>(canvas.PositionOf(anchor));
            var origin = Assert.IsType<Point>(canvas.TranslatePoint(start, window));
            window.MouseDown(origin, MouseButton.Left, RawInputModifiers.None);
            window.MouseMove(origin + new Vector(31, 20), RawInputModifiers.LeftMouseButton);
            Settle();
            Assert.NotEqual(start, canvas.PositionOf(anchor));
            window.MouseUp(origin + new Vector(31, 20), MouseButton.Left, RawInputModifiers.None);
            Settle();
            Assert.Equal(start, canvas.PositionOf(anchor));

            memory.ReducedMotion = false;
            window.MouseDown(origin, MouseButton.Left, RawInputModifiers.None);
            window.MouseMove(origin + new Vector(31, 20), RawInputModifiers.LeftMouseButton);
            Settle();
            var dragged = canvas.PositionOf(anchor);
            Assert.NotEqual(start, dragged);
            Point? atRelease = null;
            void CaptureRelease(object? sender, PointerReleasedEventArgs e) => atRelease = canvas.PositionOf(anchor);
            canvas.AddHandler(InputElement.PointerReleasedEvent, CaptureRelease, RoutingStrategies.Bubble, handledEventsToo: true);
            window.MouseUp(origin + new Vector(31, 20), MouseButton.Left, RawInputModifiers.None);
            canvas.RemoveHandler(InputElement.PointerReleasedEvent, CaptureRelease);
            Assert.Equal(dragged, atRelease);
            await Task.Delay(520);
            Settle();
            Assert.Equal(start, canvas.PositionOf(anchor));
            memory.ReducedMotion = true;

            window.MouseDown(origin, MouseButton.Left, RawInputModifiers.None);
            Find<ComboBox>(memory, "MemoryScopeChoice").SelectedItem = "Personal";
            Settle();
            window.MouseUp(origin, MouseButton.Left, RawInputModifiers.None);
            Settle();
            Assert.True(Find<TextBlock>(memory, "MemoryGraphEmpty").IsEffectivelyVisible);
            Assert.False(card.IsEffectivelyVisible);
            Assert.Null(canvas.PositionOf(anchor));
            var scope = Find<ComboBox>(memory, "MemoryScopeChoice");
            scope.SelectedItem = "Workspace";
            Click(Find<Button>(memory, "MemoryLayoutMixed"));
            var focusedRecord = mixed.Children.OfType<Button>().First();
            Assert.True(focusedRecord.Focus(NavigationMethod.Tab));
            scope.SelectedItem = "Personal";
            Settle();
            Assert.True(scope.IsFocused);
            Assert.Equal(selection, controller.Selection);
            Assert.Equal(sequence, controller.Scene.Seq);
            Assert.False(controller.CanCompose);

            Find<ComboBox>(memory, "MemoryScopeChoice").SelectedItem = "Workspace";
            Click(Find<Button>(memory, "MemoryLayoutList"));
            Click(Find<Button>(memory, "MemoryListContent"));
            Assert.True(Find<Button>(memory, "MemoryDecision0").IsEffectivelyVisible);
            Assert.True(memory.IsWorkspaceList);
            Click(Find<Button>(memory, "MemoryDecision0"));
            Assert.Equal("checkpoint-r2", controller.Selection);
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Assert.Contains(card.GetLogicalDescendants().OfType<SelectableTextBlock>(), item => item.IsEffectivelyVisible &&
                item.Text == controller.Scene.Rules["checkpoint-r2"].Text);
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// The fresh-install walkthrough found the Memory list on its records (8 December), so its rule cards, where Keep as a personal
    /// rule… is, were not there. It opens on the rules, also after a selection made in the graph, and saves nothing until you
    /// choose; the Rules and Records button saves your choice, a window opened on the same settings opens on it, and a variable
    /// that fixes the setting wins.
    /// </summary>
    [AvaloniaFact]
    public void TheMemoryListOpensOnTheRulesUnlessYouChoseTheRecordsAndKeepsYourChoice()
    {
        using var folder = new RunLogTests.Folder();
        var path = Path.Combine(folder.Root, "settings.json");
        var settings = new AppSettings(path, _ => null);
        Assert.Equal(SettingsCatalog.Rules, settings.Value(SettingsCatalog.MemoryList));
        var (window, memory) = OpenMemory(settings);
        try
        {
            Assert.True(memory.IsWorkspaceList);
            Assert.Equal("Records", Find<Button>(memory, "MemoryListContent").Content);
            Assert.True(Find<Button>(memory, "MemoryDecision0").IsEffectivelyVisible);
            // A record selected in the graph does not turn the list to the records.
            Click(Find<Button>(memory, "MemoryLayoutMixed"));
            Click(Find<StackPanel>(memory, "MemoryGraphRecords").Children.OfType<Button>().First());
            Assert.NotEqual(default(MemoryGraphSelection), memory.CurrentGraphSelection);
            Click(Find<Button>(memory, "MemoryLayoutList"));
            Assert.True(memory.IsWorkspaceList);
            Assert.True(Find<Button>(memory, "MemoryDecision0").IsEffectivelyVisible);
            Assert.False(File.Exists(path));

            // Your choice is saved, in its saved form.
            Click(Find<Button>(memory, "MemoryListContent"));
            Assert.False(memory.IsWorkspaceList);
            Assert.Equal("Rules", Find<Button>(memory, "MemoryListContent").Content);
            Assert.Equal(SettingsCatalog.Records, settings.Value(SettingsCatalog.MemoryList));
            using var saved = JsonDocument.Parse(File.ReadAllText(path));
            Assert.Equal(SettingsCatalog.Records, saved.RootElement.GetProperty(SettingsCatalog.MemoryList).GetString());
        }
        finally { window.Close(); }

        // A window opened on the same settings opens on your choice; the button takes it back to the rules, and that is saved.
        var again = new AppSettings(path, _ => null);
        (window, memory) = OpenMemory(again);
        try
        {
            Assert.False(memory.IsWorkspaceList);
            Assert.Equal("Rules", Find<Button>(memory, "MemoryListContent").Content);
            Click(Find<Button>(memory, "MemoryListContent"));
            Assert.True(memory.IsWorkspaceList);
            Assert.Equal(SettingsCatalog.Rules, new AppSettings(path, _ => null).Value(SettingsCatalog.MemoryList));
        }
        finally { window.Close(); }

        // CONSTELLATE_MEMORY_LIST fixes it: the list opens on it, and the button changes this window only.
        var fixedHere = new AppSettings(path, name => name == "CONSTELLATE_MEMORY_LIST" ? "Records" : null);
        (window, memory) = OpenMemory(fixedHere);
        try
        {
            Assert.False(memory.IsWorkspaceList);
            Click(Find<Button>(memory, "MemoryListContent"));
            Assert.True(memory.IsWorkspaceList);
            Assert.Equal(SettingsCatalog.Rules, new AppSettings(path, _ => null).Value(SettingsCatalog.MemoryList));
        }
        finally { window.Close(); }

        static (Window Window, MemoryView Memory) OpenMemory(AppSettings settings)
        {
            var controller = new ReplayController(ReplayTests.Story());
            controller.ShowMoment(StoryMoment.Passing);
            controller.SetView(ReplayView.Memory);
            var window = new MainWindow(controller, null, settings) { Width = 1440, Height = 900 };
            window.Show();
            Settle();
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            memory.ReducedMotion = true;
            return (window, memory);
        }
    }

    private static T Find<T>(Control control, string name) where T : Control =>
        control.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);

    private static void Click(Button button) { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); }
}
