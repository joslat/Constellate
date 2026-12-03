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
using Xunit;

namespace Constellate.App.Tests;

public sealed class MemoryGraphTests
{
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
        Assert.Equal(MemoryGraphKind.Packet, graph.Edges.First(edge => edge.Type == "RECEIVED").To.Kind);
        Assert.Contains("Acknowledgement and model use are unreported", MemoryGraph.Describe("RECEIVED"), StringComparison.Ordinal);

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
            Click(Find<Button>(memory, "MemoryLayoutList"));
            Assert.False(canvas.IsEffectivelyVisible);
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
            window.MouseUp(origin + new Vector(31, 20), MouseButton.Left, RawInputModifiers.None);
            Settle();
            Assert.NotEqual(start, canvas.PositionOf(anchor));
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

    private static T Find<T>(Control control, string name) where T : Control =>
        control.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);

    private static void Click(Button button) { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); }
}
