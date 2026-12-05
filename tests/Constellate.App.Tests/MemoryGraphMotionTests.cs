using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Xunit;

namespace Constellate.App.Tests;

public sealed class MemoryGraphMotionTests
{
    private static MemoryGraphKey Key(MemoryGraphKind kind, string id) => new(kind, id);
    private static MemoryGraphEdge Edge(MemoryGraphKey from, MemoryGraphKey to) => new("TEST", from, to);

    [Fact]
    public void WaveLevelsFollowGraphDistanceFromNodesWithoutIncomingRelationships()
    {
        var a = Key(MemoryGraphKind.Task, "a"); var b = Key(MemoryGraphKind.Revision, "b");
        var c = Key(MemoryGraphKind.Packet, "c"); var d = Key(MemoryGraphKind.Decision, "d");
        var levels = MemoryGraphMotion.Levels([a, b, c, d], [Edge(a, b), Edge(b, c), Edge(d, b)], MemoryGraphCanvas.Column);
        Assert.Equal(0, levels[a]); Assert.Equal(0, levels[d]); Assert.Equal(1, levels[b]); Assert.Equal(2, levels[c]);

        // With no start node the first column starts the wave.
        var session = Key(MemoryGraphKind.Session, "s"); var file = Key(MemoryGraphKind.Artifact, "f");
        var cycle = MemoryGraphMotion.Levels([file, session], [Edge(session, file), Edge(file, session)], MemoryGraphCanvas.Column);
        Assert.Equal(0, cycle[session]); Assert.Equal(1, cycle[file]);

        // A part the first walk cannot reach starts its own walk by the same rule, so every node has a level.
        var packet = Key(MemoryGraphKind.Packet, "p");
        var parts = MemoryGraphMotion.Levels([a, b, packet, session], [Edge(a, b), Edge(packet, session), Edge(session, packet)], MemoryGraphCanvas.Column);
        Assert.Equal([0, 1, 0, 1], new[] { parts[a], parts[b], parts[packet], parts[session] });

        // Nodes already on screen are the start when only the clock moved.
        var shown = MemoryGraphMotion.Levels([a, b, c], [Edge(a, b), Edge(b, c)], MemoryGraphCanvas.Column, new HashSet<MemoryGraphKey> { a, b });
        Assert.Equal([0, 0, 1], new[] { shown[a], shown[b], shown[c] });
    }

    [Fact]
    public void RecordedStoryGraphGetsALevelForEveryNodeAndNoRelationshipSkipsALevel()
    {
        var document = ReplayTests.Story();
        var graph = MemoryGraph.At(document.At(21), document, MemoryScope.Workspace, null, null);
        var levels = MemoryGraphMotion.Levels(graph.Nodes.Keys, graph.Edges, MemoryGraphCanvas.Column);
        Assert.Equal(graph.Nodes.Count, levels.Count);
        var targets = graph.Edges.Where(edge => edge.From != edge.To).Select(edge => edge.To).ToHashSet();
        Assert.All(graph.Nodes.Keys.Where(key => !targets.Contains(key)), key => Assert.Equal(0, levels[key]));
        Assert.All(graph.Edges, edge => Assert.True(levels[edge.To] <= levels[edge.From] + 1));
        Assert.True(MemoryGraphMotion.RevealDuration(levels.Values.Max()) <= MemoryGraphMotion.MaxRevealSeconds + 1e-9);
        // Every line starts after its source appears and never arrives before its target appears.
        Assert.All(graph.Edges, edge =>
        {
            var level = MemoryGraphMotion.EdgeLevel(levels[edge.From], levels[edge.To]);
            Assert.True(level >= levels[edge.From] && level + 1 >= levels[edge.To]);
        });
    }

    [Fact]
    public void ALineFromALaterWalkArrivesAsItsTargetAppears()
    {
        // a → b → c is the first walk. x and y form a cycle with no start node, so x starts a second walk at level 0,
        // while its relationship x → c points at a node the first walk reached at level 2.
        var a = Key(MemoryGraphKind.Task, "a"); var b = Key(MemoryGraphKind.Revision, "b"); var c = Key(MemoryGraphKind.Packet, "c");
        var x = Key(MemoryGraphKind.Decision, "x"); var y = Key(MemoryGraphKind.Revision, "y");
        var levels = MemoryGraphMotion.Levels([a, b, c, x, y], [Edge(a, b), Edge(b, c), Edge(x, y), Edge(y, x), Edge(x, c)], MemoryGraphCanvas.Column);
        Assert.Equal([0, 1, 2, 0, 1], new[] { levels[a], levels[b], levels[c], levels[x], levels[y] });

        var level = MemoryGraphMotion.EdgeLevel(levels[x], levels[c]);
        Assert.Equal(1, level);
        var step = MemoryGraphMotion.RevealStep(2);
        var appears = MemoryGraphMotion.NodeStart(levels[c], step);
        Assert.True(MemoryGraphMotion.EdgeProgress(level, step, appears - .02) < 1);
        Assert.Equal(1, MemoryGraphMotion.EdgeProgress(level, step, appears), 9);
        Assert.Equal(0, MemoryGraphMotion.EdgeProgress(level, step, MemoryGraphMotion.NodeStart(levels[x], step) + step / 4));
        // A relationship back to a node already shown keeps its source's level.
        Assert.Equal(1, MemoryGraphMotion.EdgeLevel(1, 0));
    }

    [Fact]
    public void AReplacedWaveCarriesOnAndARelationshipIsItsTypeAndEnds()
    {
        Assert.Equal(.4, MemoryGraphMotion.Resume(.4, 0), 9);
        Assert.Equal(1, MemoryGraphMotion.Resume(.4, 1), 9);
        Assert.Equal(.7, MemoryGraphMotion.Resume(.4, .5), 9);
        Assert.Equal(.5, MemoryGraphMotion.Resume(0, .5), 9);
        for (var part = 0d; part < 1; part += .05)
            Assert.True(MemoryGraphMotion.Resume(.3, part + .05) >= MemoryGraphMotion.Resume(.3, part));

        var from = Key(MemoryGraphKind.Packet, "p"); var to = Key(MemoryGraphKind.Session, "s");
        var received = new MemoryGraphEdge("RECEIVED", from, to, "tool returned", DateTimeOffset.UnixEpoch);
        var acknowledged = new MemoryGraphEdge("RECEIVED", from, to, "tool returned", DateTimeOffset.UnixEpoch.AddMinutes(3)) { InputAcknowledged = true };
        Assert.NotEqual(received, acknowledged);
        Assert.Equal(MemoryGraphEdgeId.Of(received), MemoryGraphEdgeId.Of(acknowledged));
        Assert.NotEqual(MemoryGraphEdgeId.Of(received), MemoryGraphEdgeId.Of(new MemoryGraphEdge("DELIVERED", from, to)));
    }

    [AvaloniaFact]
    public void LiveUpdatesPaintOnlyTheNewNodesAndKeepTheRestOnScreen()
    {
        var story = ReplayTests.Story();
        var controller = new ReplayController(ReplayDocument.FromAuthoredEvents(story.Events.Take(12)));
        controller.Connect(null);
        controller.SetView(ReplayView.Memory);
        var window = App.CreateWindow(controller);
        window.Width = 1440; window.Height = 900;
        window.Show();
        Settle();
        var memory = Find<MemoryView>(window, "LedgerMemoryView");
        var canvas = Find<MemoryGraphCanvas>(memory, "MemoryGraphCanvas");
        try
        {
            Assert.True(controller.FollowingLive);
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            // Let the first wave finish at once, then allow motion again.
            memory.ReducedMotion = true; memory.ReducedMotion = false;
            Assert.False(canvas.IsRevealing);
            var before = MemoryGraph.At(controller.Scene, controller.Document, MemoryScope.Workspace, null, controller.HarnessFilter);
            var started = canvas.RevealsStarted;

            // Each live update is a new document for the same workspace.
            controller.Receive(ReplayDocument.FromAuthoredEvents(story.Events.Take(21)));
            Settle();
            var after = MemoryGraph.At(controller.Scene, controller.Document, MemoryScope.Workspace, null, controller.HarnessFilter);
            var added = after.Nodes.Keys.Where(key => !before.Nodes.ContainsKey(key)).ToHashSet();
            Assert.NotEmpty(added);
            Assert.NotEmpty(before.Nodes);
            Assert.Equal(started + 1, canvas.RevealsStarted);
            Assert.Equal(added, canvas.RevealingNodeKeys.ToHashSet());

            // The same snapshot again changes nothing on screen and starts no wave.
            memory.ReducedMotion = true; memory.ReducedMotion = false;
            controller.Receive(ReplayDocument.FromAuthoredEvents(story.Events.Take(21)));
            Settle();
            Assert.Equal(started + 1, canvas.RevealsStarted);
            Assert.False(canvas.IsRevealing);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void WhatTheWaveHasNotShownYetTakesNoPointerInput()
    {
        var (controller, window, memory, canvas) = Open();
        try
        {
            memory.ReducedMotion = true;
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Click(Find<Button>(memory, "MemoryGraphCloseCard"));
            var scene = controller.Scene;
            var graph = MemoryGraph.At(scene, controller.Document, MemoryScope.Session, "chat-2", null);
            canvas.SetGraph(graph, scene);
            Settle();
            var node = graph.Nodes.Keys.First();
            var at = canvas.PositionOf(node)!.Value;
            Assert.Equal(node, canvas.HitAt(at).Node);

            // A new wave is planned and has not reached the screen: nothing in it is visible, so nothing in it is hit.
            memory.ReducedMotion = false;
            canvas.SetGraph(MemoryGraph.At(scene, controller.Document, MemoryScope.Workspace, null, null), scene);
            Assert.True(canvas.IsRevealing);
            var position = canvas.PositionOf(node)!.Value;
            Assert.Equal(default, canvas.HitAt(position));
            // Less motion shows the final state, and every node takes the pointer again.
            memory.ReducedMotion = true;
            Assert.Equal(node, canvas.HitAt(position).Node);
        }
        finally { window.Close(); }
    }

    [Fact]
    public void RadiusGrowsWithTheSquareRootOfRelationshipsAndStaysClamped()
    {
        Assert.Equal(MemoryGraphMotion.MinRadiusScale, MemoryGraphMotion.RadiusScale(0));
        Assert.Equal(MemoryGraphMotion.MinRadiusScale, MemoryGraphMotion.RadiusScale(1));
        Assert.Equal(1, MemoryGraphMotion.RadiusScale(3), 9);
        Assert.Equal(Math.Sqrt(5 / 3d), MemoryGraphMotion.RadiusScale(5), 9);
        Assert.Equal(MemoryGraphMotion.MaxRadiusScale, MemoryGraphMotion.RadiusScale(40));
        for (var count = 0; count < 60; count++)
        {
            var scale = MemoryGraphMotion.RadiusScale(count);
            Assert.InRange(scale, .85, 1.6);
            Assert.True(MemoryGraphMotion.RadiusScale(count + 1) >= scale);
        }

        var document = ReplayTests.Story();
        var graph = MemoryGraph.At(document.At(21), document, MemoryScope.Workspace, null, null);
        var counts = MemoryGraphMotion.Relationships(graph);
        Assert.Equal(graph.Nodes.Count, counts.Count);
        Assert.Equal(graph.Edges.Count * 2 - graph.Edges.Count(edge => edge.From == edge.To), counts.Values.Sum());
        Assert.All(counts, pair => Assert.Equal(graph.Edges.Count(edge => edge.From == pair.Key || edge.To == pair.Key), pair.Value));
    }

    [Fact]
    public void WaveTimingStaysUnderTheCapAndEndsAtTheSameFaintGlowForEveryNode()
    {
        Assert.InRange(MemoryGraphMotion.RestGlow, .1, .2);
        for (var deepest = 0; deepest <= 400; deepest++)
        {
            var step = MemoryGraphMotion.RevealStep(deepest);
            var duration = MemoryGraphMotion.RevealDuration(deepest);
            Assert.True(step > 0);
            Assert.True(duration <= MemoryGraphMotion.MaxRevealSeconds + 1e-9, $"{deepest} levels take {duration}s");
            foreach (var level in new[] { 0, deepest / 2, deepest })
            {
                var start = level * step;
                Assert.Equal(0, MemoryGraphMotion.NodeAppearance(level, step, start - .001));
                Assert.Equal(1, MemoryGraphMotion.NodeAppearance(level, step, start + step / 2), 9);
                Assert.Equal(1, MemoryGraphMotion.NodeGlow(level, step, start + step / 2), 9);
                Assert.Equal(MemoryGraphMotion.RestGlow, MemoryGraphMotion.NodeGlow(level, step, duration), 9);
                // A relationship starts after its source appears and reaches its target as the next level starts.
                Assert.Equal(0, MemoryGraphMotion.EdgeProgress(level, step, start + step / 4));
                Assert.Equal(1, MemoryGraphMotion.EdgeProgress(level, step, (level + 1) * step), 9);
            }
            // The deepest source's relationships finish inside the wave too.
            Assert.True((deepest + 1) * step <= duration + 1e-9);
        }
        Assert.Equal(0, MemoryGraphMotion.EaseInOut(0)); Assert.Equal(.5, MemoryGraphMotion.EaseInOut(.5), 9); Assert.Equal(1, MemoryGraphMotion.EaseInOut(1));
        for (var part = 0d; part < 1; part += .01)
            Assert.True(MemoryGraphMotion.EaseInOut(part + .01) >= MemoryGraphMotion.EaseInOut(part));
        // Ease in and out: slow at both ends, fast in the middle.
        Assert.True(MemoryGraphMotion.EaseInOut(.1) < .1 && MemoryGraphMotion.EaseInOut(.9) > .9);
    }

    [Fact]
    public void SelectionLightRunsInTheRelationshipDirectionThenRestsUntilTheNextCycle()
    {
        Assert.Equal(0, MemoryGraphMotion.HaloOpacity(0));
        Assert.Equal(1, MemoryGraphMotion.HaloOpacity(MemoryGraphMotion.HaloSeconds), 9);
        Assert.NotNull(MemoryGraphMotion.Ring(0, .1));
        Assert.Null(MemoryGraphMotion.Ring(1, .1));
        Assert.NotNull(MemoryGraphMotion.Ring(1, MemoryGraphMotion.RingStagger + .1));
        Assert.Null(MemoryGraphMotion.Ring(0, MemoryGraphMotion.RingSeconds));
        Assert.Null(MemoryGraphMotion.Ring(MemoryGraphMotion.RingCount, .5));
        // Rings belong to the first pass only.
        Assert.Null(MemoryGraphMotion.Ring(0, MemoryGraphMotion.CycleSeconds + .1));

        Assert.Null(MemoryGraphMotion.LightProgress(MemoryGraphMotion.DepartureTime - .01));
        Assert.Equal(0, MemoryGraphMotion.LightProgress(MemoryGraphMotion.DepartureTime));
        Assert.Equal(1, MemoryGraphMotion.LightProgress(MemoryGraphMotion.ArrivalTime)!.Value, 9);
        Assert.Null(MemoryGraphMotion.LightProgress(MemoryGraphMotion.ArrivalTime + .01));
        Assert.Equal(0, MemoryGraphMotion.TrailOpacity(MemoryGraphMotion.ArrivalTime + MemoryGraphMotion.TrailFadeSeconds), 9);
        Assert.Equal(1, MemoryGraphMotion.Pulse(MemoryGraphMotion.ArrivalTime + MemoryGraphMotion.PulseRiseSeconds, MemoryGraphMotion.ArrivalTime), 9);
        Assert.Equal(0, MemoryGraphMotion.Pulse(MemoryGraphMotion.ArrivalTime - .01, MemoryGraphMotion.ArrivalTime));
        Assert.Equal(0, MemoryGraphMotion.Pulse(MemoryGraphMotion.ActiveSeconds, MemoryGraphMotion.ArrivalTime), 9);

        Assert.True(MemoryGraphMotion.ActiveSeconds < MemoryGraphMotion.CycleSeconds);
        Assert.True(MemoryGraphMotion.SelectionMoving(.5));
        Assert.False(MemoryGraphMotion.SelectionMoving(MemoryGraphMotion.ActiveSeconds + .01));
        Assert.True(MemoryGraphMotion.SelectionMoving(MemoryGraphMotion.CycleSeconds + .1));
        Assert.Equal(MemoryGraphMotion.CycleSeconds - 1.7, MemoryGraphMotion.NextCycleDelay(1.7), 9);
        Assert.Equal(MemoryGraphMotion.CycleSeconds - 1.7, MemoryGraphMotion.NextCycleDelay(MemoryGraphMotion.CycleSeconds * 3 + 1.7), 9);
    }

    [AvaloniaFact]
    public void RevealPlaysOnceForANewGraphAndLessMotionShowsTheFinalStateWithNoTimer()
    {
        var (controller, window, memory, canvas) = Open();
        try
        {
            Assert.Equal(0, canvas.RevealsStarted);
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Assert.Equal(1, canvas.RevealsStarted);
            Assert.True(canvas.IsRevealing);
            Assert.True(canvas.MotionRunning);

            // A refresh that rebuilds the same nodes and relationships keeps the running wave and does not replay it.
            var scene = controller.Scene;
            var same = MemoryGraph.At(scene, controller.Document, MemoryScope.Workspace, null, controller.HarnessFilter);
            canvas.SetGraph(same, scene);
            canvas.SetGraph(MemoryGraph.At(scene, controller.Document, MemoryScope.Workspace, null, controller.HarnessFilter), scene, continuing: true);
            Settle();
            Assert.Equal(1, canvas.RevealsStarted);

            // A different set of nodes is painted again.
            var control = MemoryGraph.At(scene, controller.Document, MemoryScope.Session, "chat-2", null);
            canvas.SetGraph(control, scene);
            Assert.Equal(2, canvas.RevealsStarted);
            Assert.Equal(control.Nodes.Count, canvas.RevealingNodes);
            // Not yet drawn: the same set again keeps the planned wave.
            canvas.SetGraph(MemoryGraph.At(scene, controller.Document, MemoryScope.Session, "chat-2", null), scene, continuing: true);
            Assert.Equal(2, canvas.RevealsStarted);
            Settle();
            // Same scope, clock moved while the wave still runs: the new nodes join it, and the control graph's nodes
            // that were still fading in carry on from the opacity they had reached instead of jumping to full.
            canvas.SetGraph(same, scene, continuing: true);
            Assert.Equal(3, canvas.RevealsStarted);
            Assert.All(same.Nodes.Keys.Where(key => !control.Nodes.ContainsKey(key)), key => Assert.Contains(key, canvas.RevealingNodeKeys));
            Assert.Contains(canvas.RevealingNodeKeys, control.Nodes.ContainsKey);
            Assert.All(canvas.RevealingNodeKeys, key => Assert.InRange(canvas.RevealFloor(key), 0, .999));
            // Once a wave has finished, a continuing step paints only the new nodes.
            memory.ReducedMotion = true;
            canvas.SetGraph(control, scene);
            memory.ReducedMotion = false;
            Assert.False(canvas.IsRevealing);
            Assert.Equal(3, canvas.RevealsStarted);
            canvas.SetGraph(same, scene, continuing: true);
            Assert.Equal(4, canvas.RevealsStarted);
            Assert.Equal(same.Nodes.Keys.Where(key => !control.Nodes.ContainsKey(key)).ToHashSet(), canvas.RevealingNodeKeys.ToHashSet());
            Assert.True(canvas.RevealingNodes < same.Nodes.Count);
            Settle();
            // A different scope paints the whole graph.
            canvas.SetGraph(control, scene);
            Assert.Equal(control.Nodes.Count, canvas.RevealingNodes);
            Assert.Equal(5, canvas.RevealsStarted);
            canvas.SetGraph(same, scene);
            Assert.Equal(same.Nodes.Count, canvas.RevealingNodes);
            Assert.Equal(6, canvas.RevealsStarted);

            memory.ReducedMotion = true;
            Assert.False(canvas.IsRevealing);
            Assert.False(canvas.MotionRunning);
            Settle();
            Assert.False(canvas.MotionRunning);
            canvas.SetGraph(control, scene);
            canvas.SetSelection(new(Assert.Single(control.Nodes.Keys, key => key.Kind == MemoryGraphKind.Session), null));
            Settle();
            Assert.Equal(6, canvas.RevealsStarted);
            Assert.False(canvas.IsRevealing);
            Assert.False(canvas.MotionRunning);
        }
        finally { window.Close(); }
        Assert.False(canvas.MotionRunning);
    }

    [AvaloniaFact]
    public void SelectionLightRunsOnlyWhileANodeIsSelected()
    {
        var (_, window, memory, canvas) = Open();
        try
        {
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Click(Find<Button>(memory, "MemoryGraphCloseCard"));
            // Finish the wave and any camera move at once, then allow motion again.
            memory.ReducedMotion = true;
            memory.ReducedMotion = false;
            canvas.SetSelection(default);
            Settle();
            Assert.False(canvas.MotionRunning);

            var node = new MemoryGraphKey(MemoryGraphKind.Revision, "checkpoint-r2");
            canvas.SetSelection(new(node, null));
            Assert.True(canvas.MotionRunning);
            Settle();
            Assert.True(canvas.MotionRunning);
            canvas.SetSelection(default);
            Assert.False(canvas.MotionRunning);
            Settle();
            Assert.False(canvas.MotionRunning);

            canvas.SetSelection(new(node, null));
            memory.ReducedMotion = true;
            Assert.False(canvas.MotionRunning);
            Settle();
            Assert.False(canvas.MotionRunning);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void LargerNodesTakeHitsAcrossTheirWholeRadiusAndTheCardSaysWhy()
    {
        var (controller, window, memory, canvas) = Open();
        try
        {
            memory.ReducedMotion = true;
            Click(Find<Button>(memory, "MemoryLayoutGraph"));
            Click(Find<Button>(memory, "MemoryGraphCloseCard"));
            Click(Find<Button>(memory, "MemoryGraphFit"));
            Assert.False(canvas.MotionRunning);
            Assert.Equal(MemoryView.NodeSizeLegend,Find<TextBlock>(memory, "MemoryGraphNodeSizeLegend").Text);

            var nodes = MemoryGraph.At(controller.Scene, controller.Document, MemoryScope.Workspace, null, controller.HarnessFilter).Nodes.Keys.ToArray();
            Assert.All(nodes, key => Assert.NotNull(canvas.PositionOf(key)));
            var large = nodes.MaxBy(canvas.RelationshipCount);
            var small = nodes.MinBy(canvas.RelationshipCount);
            var baseRadius = canvas.NodeRadius(large) / MemoryGraphMotion.RadiusScale(canvas.RelationshipCount(large));
            Assert.Equal(MemoryGraphMotion.RadiusScale(canvas.RelationshipCount(small)) * baseRadius, canvas.NodeRadius(small), 9);
            Assert.True(canvas.NodeRadius(large) - baseRadius > 2, "The busiest node must be visibly larger.");
            Assert.True(baseRadius * (1 - MemoryGraphMotion.RadiusScale(canvas.RelationshipCount(small))) > 1, "The quietest node must be visibly smaller.");

            // Outside the old fixed radius but inside the larger one: the busiest node takes the hit.
            var outside = Clear(large, canvas.NodeRadius(large) + 3);
            Assert.True(canvas.NodeRadius(large) + 3 > baseRadius + 5);
            Assert.Equal(large, canvas.HitAt(outside).Node);
            // Inside the old fixed radius but outside the smaller one: the quietest node does not.
            var beyond = Clear(small, baseRadius + 4);
            Assert.True(baseRadius + 4 > canvas.NodeRadius(small) + 5);
            Assert.NotEqual(small, canvas.HitAt(beyond).Node);

            var target = canvas.TranslatePoint(outside, window)!.Value;
            window.MouseDown(target, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(target, MouseButton.Left, RawInputModifiers.None);
            Settle();
            var card = Find<Border>(memory, "MemoryGraphCard");
            Assert.True(card.IsEffectivelyVisible);
            var count = Assert.Single(card.GetLogicalDescendants().OfType<TextBlock>(), item => item.Name == "MemoryGraphRelationshipCount");
            Assert.Equal(MemoryView.RelationshipCountText(canvas.RelationshipCount(large)), count.Text);
            Assert.False(canvas.MotionRunning);

            Point Clear(MemoryGraphKey key, double distance)
            {
                var center = canvas.PositionOf(key)!.Value;
                var viewport = new Rect(canvas.Bounds.Size).Deflate(4);
                foreach (var angle in Enumerable.Range(0, 24).Select(step => step * Math.PI / 12))
                {
                    var point = center + new Vector(Math.Cos(angle), Math.Sin(angle)) * distance;
                    if (!viewport.Contains(point) || canvas.EdgeCaptions.Any(caption => caption.Bounds.Contains(point))) continue;
                    if (nodes.Where(other => other != key).All(other =>
                        Distance(canvas.PositionOf(other)!.Value, point) > canvas.NodeRadius(other) + 6)) return point;
                }
                throw new Xunit.Sdk.XunitException("No clear point around " + key);
            }
        }
        finally { window.Close(); }
    }

    private static (ReplayController Controller, Window Window, MemoryView Memory, MemoryGraphCanvas Canvas) Open()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Memory);
        var window = App.CreateWindow(controller);
        window.Width = 1440;
        window.Height = 900;
        window.Show();
        Settle();
        var memory = Find<MemoryView>(window, "LedgerMemoryView");
        return (controller, window, memory, Find<MemoryGraphCanvas>(memory, "MemoryGraphCanvas"));
    }

    private static double Distance(Point first, Point second) => Math.Sqrt((first.X - second.X) * (first.X - second.X) + (first.Y - second.Y) * (first.Y - second.Y));

    private static T Find<T>(Control control, string name) where T : Control =>
        control.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);

    private static void Click(Button button) { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); }
}
