using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

internal readonly record struct MemoryGraphSelection(MemoryGraphKey? Node, MemoryGraphEdge? Edge);
internal readonly record struct MemoryGraphEdgeCaption(MemoryGraphEdge Edge, string Title, Rect Bounds, double FontSize);

internal sealed class MemoryGraphCanvas : Control
{
    internal const double MinimumSideCardWidth = 500;
    internal const double MaxCardHeight = 320;
    private const double MaxFitScale = 1.18;
    private readonly record struct Camera(Point Center, double Scale);
    private sealed record Gesture(IPointer Pointer, Point Start, Point Last, MemoryGraphSelection Hit, Vector InitialOffset, bool Moved = false);
    private sealed record CameraMotion(Camera From, Camera To, long Started);
    private sealed record NodeMotion(Dictionary<MemoryGraphKey, Vector> From, long Started);
    /// <summary>The wave that paints new nodes and relationships. It starts at the first frame drawn after it is planned.
    /// Floors hold the opacity or drawn share a replaced wave had already reached, so its unfinished items carry on from there.</summary>
    private sealed record Reveal(IReadOnlyDictionary<MemoryGraphKey, int> Levels, HashSet<MemoryGraphKey> Nodes,
        HashSet<MemoryGraphEdgeId> Edges, IReadOnlyDictionary<MemoryGraphKey, double> NodeFloors,
        IReadOnlyDictionary<MemoryGraphEdgeId, double> EdgeFloors, double Step, double Duration, long? Started);
    /// <summary>What a still frame placed: captions and the rectangles they avoid. Motion frames reuse it while nothing that places them changed.</summary>
    private sealed record CaptionLayout(Camera Camera, Size Size, MemoryGraphSelection Selection, Rect? Card, MemoryGraph Graph,
        List<(MemoryGraphEdge Edge, FormattedText Text, Rect TextBounds, MemoryGraphEdgeCaption Caption)> Captions);
    /// <summary>The selection's halo, rings and travelling light. It waits for a running wave to end.</summary>
    private sealed record SelectionPulse(MemoryGraphSelection Target, long? Started);
    private readonly Dictionary<MemoryGraphKey, Point> anchors = [];
    private readonly Dictionary<MemoryGraphKey, Vector> offsets = [];
    private readonly Dictionary<MemoryGraphKey, (IBrush Brush, string Mark)> harnessMarks = [];
    private readonly List<MemoryGraphEdgeCaption> edgeCaptions = [];
    private readonly Dictionary<MemoryGraphKey, double> framePulses = [];
    private readonly HashSet<MemoryGraphKey> frameAdjacent = [];
    private CaptionLayout? captionLayout;
    private readonly DispatcherTimer timer;
    private readonly DispatcherTimer repeatTimer;
    private IReadOnlyDictionary<MemoryGraphKey, int> relationships = new Dictionary<MemoryGraphKey, int>();
    private Reveal? reveal;
    private SelectionPulse? pulse;
    private MemoryGraph graph = MemoryGraph.Empty;
    private MemoryGraphSelection selection;
    private Camera camera = new(default, 1);
    private Gesture? drag;
    private CameraMotion? cameraMotion;
    private NodeMotion? nodeMotion;
    private bool reducedMotion;
    private bool needsFit = true;
    private Size lastFitBounds;
    private Rect? cardOcclusion;
    internal event Action<MemoryGraphSelection>? Selected;
    /// <summary>Relationships whose caption carries a value and found no room in the last frame.</summary>
    internal int HiddenCaptions { get; private set; }
    internal event Action? HiddenCaptionsChanged;
    internal IReadOnlyList<MemoryGraphEdgeCaption> EdgeCaptions => edgeCaptions;
    /// <summary>True while a frame timer or the wait for the next travelling light is running.</summary>
    internal bool MotionRunning => timer.IsEnabled || repeatTimer.IsEnabled;
    internal bool IsRevealing => reveal is not null;
    internal int RevealsStarted { get; private set; }
    internal int RevealingNodes => reveal?.Nodes.Count ?? 0;
    internal IReadOnlyCollection<MemoryGraphKey> RevealingNodeKeys => reveal?.Nodes ?? [];
    /// <summary>The opacity a node in the current wave carries on from, or 0 when it starts from nothing.</summary>
    internal double RevealFloor(MemoryGraphKey key) => reveal?.NodeFloors.GetValueOrDefault(key) ?? 0;

    internal MemoryGraphCanvas()
    {
        Name = "MemoryGraphCanvas";
        ClipToBounds = true;
        AutomationProperties.SetName(this, "Recorded memory graph");
        AutomationProperties.SetHelpText(this, "Arrow keys select nodes and relationships. Plus, minus and zero control the camera.");
        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        timer.Tick += (_, _) => Tick();
        repeatTimer = new DispatcherTimer();
        repeatTimer.Tick += (_, _) =>
        {
            repeatTimer.Stop();
            if (pulse is not null && !ReducedMotion && IsEffectivelyVisible) timer.Start();
            InvalidateVisual();
        };
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ControlAutomationPeer(this);

    internal bool ReducedMotion
    {
        get => reducedMotion;
        set
        {
            reducedMotion = value;
            if (!value) return;
            if (cameraMotion is { } motion) camera = motion.To;
            cameraMotion = null; nodeMotion = null; reveal = null; pulse = null;
            if (drag is null) offsets.Clear();
            timer.Stop(); repeatTimer.Stop(); InvalidateVisual();
        }
    }

    /// <param name="continuing">True when the scope is the same and only the clock moved: nodes and relationships
    /// already on screen stay, and only the new ones are painted by the wave.</param>
    /// <param name="keepCamera">True when a graph with its own fixed layout changes only which lines it draws: the camera stays.</param>
    internal void SetGraph(MemoryGraph value, ReplayScene? scene, bool continuing = false, bool keepCamera = false)
    {
        if (ReferenceEquals(value, graph)) return;
        var previous = graph;
        CancelGesture();
        graph = value;
        relationships = MemoryGraphMotion.Relationships(graph);
        PlanReveal(previous, continuing);
        Focusable = graph.Nodes.Count > 0;
        anchors.Clear();
        harnessMarks.Clear();
        foreach (var group in scene?.Sessions.Values.GroupBy(session => session.Harness) ?? [])
        {
            if (MemoryGraph.HarnessKey(group.Key) is not { } key) continue;
            var mark = (HarnessPresentation.Brush(group.Key), HarnessPresentation.Monogram(group.Key));
            harnessMarks[new(MemoryGraphKind.Harness, key)] = mark;
            foreach (var session in group)
                harnessMarks[new(MemoryGraphKind.Session, session.Id)] = mark;
        }
        if (graph.Layout is { } layout)
            foreach (var key in graph.Nodes.Keys)
                anchors[key] = layout.Positions.GetValueOrDefault(key);
        else
            foreach (var column in graph.Nodes.Keys.GroupBy(key => Column(key.Kind)))
            {
                var keys = column.OrderBy(key => key.Kind).ToArray();
                for (var index = 0; index < keys.Length; index++)
                    anchors[keys[index]] = new Point(column.Key * 158 + (keys[index].Kind == MemoryGraphKind.Interaction ? 30 : 0),
                        (index - (keys.Length - 1) / 2d) * 103 + column.Key % 2 * 22);
            }
        if (keepCamera && graph.Layout is not null && previous.Layout is not null && !needsFit) { InvalidateVisual(); return; }
        needsFit = true;
        Fit();
    }

    private void PlanReveal(MemoryGraph previous, bool continuing)
    {
        // Relationships compare by type and ends: a fact that changes later, such as an acknowledgement, is not a new relationship.
        var previousEdges = previous.Edges.Select(MemoryGraphEdgeId.Of).ToHashSet();
        var sameNodes = previous.Nodes.Count == graph.Nodes.Count && graph.Nodes.Keys.All(previous.Nodes.ContainsKey);
        if (sameNodes && graph.Edges.Select(MemoryGraphEdgeId.Of).ToHashSet().SetEquals(previousEdges)) return;
        // A wave that never reached the screen has shown nothing yet, so the whole new graph is new.
        if (reveal is { Started: null }) continuing = false;
        var wave = WaveSeconds(Stopwatch.GetTimestamp());
        var nodes = new HashSet<MemoryGraphKey>(); var nodeFloors = new Dictionary<MemoryGraphKey, double>();
        foreach (var key in graph.Nodes.Keys)
        {
            // In a continuing scope a node keeps what it already shows; one still fading in carries on from there.
            var shown = continuing && previous.Nodes.ContainsKey(key) ? Appearance(key, wave) : 0;
            if (shown >= 1) continue;
            nodes.Add(key);
            if (shown > 0) nodeFloors[key] = shown;
        }
        var edges = new HashSet<MemoryGraphEdgeId>(); var edgeFloors = new Dictionary<MemoryGraphEdgeId, double>();
        foreach (var id in graph.Edges.Select(MemoryGraphEdgeId.Of))
        {
            var shown = continuing && previousEdges.Contains(id) ? Drawn(id, wave) : 0;
            if (shown >= 1) continue;
            edges.Add(id);
            if (shown > 0) edgeFloors[id] = shown;
        }
        if (ReducedMotion || nodes.Count + edges.Count == 0) { reveal = null; StartPendingPulse(); return; }
        var shownNodes = graph.Nodes.Keys.Where(key => !nodes.Contains(key)).ToHashSet();
        var levels = MemoryGraphMotion.Levels(graph.Nodes.Keys, graph.Edges, Column, shownNodes);
        var deepest = nodes.Select(key => levels[key]).Concat(edges.Select(edge => EdgeLevel(levels, edge))).DefaultIfEmpty(0).Max();
        reveal = new(levels, nodes, edges, nodeFloors, edgeFloors, MemoryGraphMotion.RevealStep(deepest), MemoryGraphMotion.RevealDuration(deepest), null);
        RevealsStarted++;
    }

    private static int EdgeLevel(IReadOnlyDictionary<MemoryGraphKey, int> levels, MemoryGraphEdgeId edge) =>
        MemoryGraphMotion.EdgeLevel(levels.GetValueOrDefault(edge.From), levels.GetValueOrDefault(edge.To));

    private double WaveSeconds(long now) => reveal is { Started: { } began } ? Seconds(began, now) : 0;

    /// <summary>A node's opacity in the wave at <paramref name="wave"/> seconds; 1 when it is not part of a wave.</summary>
    private double Appearance(MemoryGraphKey key, double wave) => reveal is { } r && r.Nodes.Contains(key)
        ? MemoryGraphMotion.Resume(r.NodeFloors.GetValueOrDefault(key), MemoryGraphMotion.NodeAppearance(r.Levels.GetValueOrDefault(key), r.Step, wave)) : 1;

    /// <summary>A relationship's drawn share in the wave at <paramref name="wave"/> seconds; 1 when it is not part of a wave.</summary>
    private double Drawn(MemoryGraphEdgeId edge, double wave) => reveal is { } r && r.Edges.Contains(edge)
        ? MemoryGraphMotion.Resume(r.EdgeFloors.GetValueOrDefault(edge), MemoryGraphMotion.EdgeProgress(EdgeLevel(r.Levels, edge), r.Step, wave)) : 1;

    internal void SetSelection(MemoryGraphSelection next)
    {
        if (next != selection)
        {
            selection = next;
            repeatTimer.Stop();
            pulse = next != default && !ReducedMotion ? new(next, reveal is null ? Stopwatch.GetTimestamp() : null) : null;
            UpdateTimer();
        }
        InvalidateVisual();
    }

    internal void SetCardOcclusion(Rect? bounds)
    {
        if (cardOcclusion == bounds) return;
        cardOcclusion = bounds;
        InvalidateVisual();
    }

    internal void CancelGesture()
    {
        var pointer = drag?.Pointer;
        drag = null;
        if (pointer?.Captured == this) pointer.Capture(null);
        cameraMotion = null; nodeMotion = null; offsets.Clear();
        UpdateTimer();
        edgeCaptions.Clear();
        ToolTip.SetTip(this, null);
        InvalidateVisual();
    }

    internal void Fit()
    {
        FitCamera();
        InvalidateVisual();
    }

    private void FitCamera()
    {
        cameraMotion = null;
        if (Bounds.Width <= 0 || Bounds.Height <= 0 || anchors.Count == 0) return;
        var left = anchors.Values.Min(point => point.X); var right = anchors.Values.Max(point => point.X);
        var top = anchors.Values.Min(point => point.Y); var bottom = anchors.Values.Max(point => point.Y);
        // The largest node's extra radius, at the largest fit, widens the room kept above and below for its name label.
        var grow = Math.Max(0, MemoryGraphMotion.RadiusScale(relationships.Values.DefaultIfEmpty(0).Max()) - 1) * Math.Clamp(MaxFitScale * 14, 6, 22);
        // A graph with names beside its nodes keeps room for them on both sides; names below nodes need less room.
        var sides = graph.Layout is { } layout ? 2 * (layout.SideLabelWidth + 30) : 135;
        var ends = graph.Layout is null ? 76 : 44;
        camera = new(new((left + right) / 2, (top + bottom) / 2),
            Math.Clamp(Math.Min((Bounds.Width - sides) / Math.Max(1, right - left), (Bounds.Height - ends - 2 * grow) / Math.Max(1, bottom - top)), .02, MaxFitScale));
        needsFit = false; lastFitBounds = Bounds.Size;
    }

    internal void Zoom(double factor) => Zoom(factor, new Point(Bounds.Width / 2, Bounds.Height / 2));

    private void Zoom(double factor, Point center)
    {
        if (anchors.Count == 0) return;
        cameraMotion = null;
        var fixedPoint = World(center);
        camera = camera with { Scale = Math.Clamp(camera.Scale * factor, .02, 3) };
        camera = camera with { Center = camera.Center + Delta(fixedPoint, World(center)) };
        InvalidateVisual();
    }

    internal void Locate(bool leaveRoomForCard)
    {
        if (needsFit) Fit();
        if (selection.Node is { } node && anchors.ContainsKey(node)) Move(PointOf(node));
        else if (selection.Edge is { } edge && anchors.ContainsKey(edge.From) && anchors.ContainsKey(edge.To))
            Move(PointOf(edge.From) + Delta(PointOf(edge.To), PointOf(edge.From)) * .5);

        void Move(Point point)
        {
            var scale = Math.Max(camera.Scale, Math.Min(1, Bounds.Width / 650));
            var inset = !leaveRoomForCard ? default : Bounds.Width >= MinimumSideCardWidth ? new Vector(125 / scale, 0)
                : new Vector(0, Math.Min(MaxCardHeight, Bounds.Height * .55) / (2 * scale));
            var target = new Camera(point + inset, scale);
            if (ReducedMotion) camera = target;
            else { cameraMotion = new(camera, target, Stopwatch.GetTimestamp()); timer.Start(); }
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(Night.Ground, new Rect(Bounds.Size));
        edgeCaptions.Clear();
        labelBounds.Clear();
        if (graph.Nodes.Count == 0) return;
        if (needsFit || Math.Abs(lastFitBounds.Width - Bounds.Width) > 40 || Math.Abs(lastFitBounds.Height - Bounds.Height) > 40)
            FitCamera();
        var now = Stopwatch.GetTimestamp();
        EnsureMotion(now);
        var wave = WaveSeconds(now);
        double? lit = pulse is { Started: { } lightFrom } ? Seconds(lightFrom, now) : null;
        var phase = lit is { } litFor ? MemoryGraphMotion.CyclePhase(litFor) : 0;
        var pulses = framePulses; pulses.Clear();
        var adjacent = frameAdjacent; adjacent.Clear();
        foreach (var edge in graph.Edges)
        {
            var selected = selection.Edge == edge;
            var related = selected || edge.From == selection.Node || edge.To == selection.Node;
            if (related) { adjacent.Add(edge.From); adjacent.Add(edge.To); }
            var drawn = Drawn(MemoryGraphEdgeId.Of(edge), wave);
            double? light = lit is not null && related ? phase : null;
            if (light is not null)
            {
                // The light runs in the relationship's own direction; each end glows as the light passes it.
                Glow(edge.From, MemoryGraphMotion.Pulse(phase, MemoryGraphMotion.DepartureTime));
                Glow(edge.To, MemoryGraphMotion.Pulse(phase, MemoryGraphMotion.ArrivalTime));
            }
            DrawEdge(context, edge, related, selected, drawn, light);
        }
        if (lit is not null && selection.Node is { } chosen) Glow(chosen, MemoryGraphMotion.Pulse(phase, 0));
        var viewport = new Rect(Bounds.Size);
        var visibleNodes = viewport.Inflate(95);
        var occupied = new List<Rect>();
        if (cardOcclusion is { } card) occupied.Add(card.Inflate(3));
        var placedLabels = graph.Layout is null ? null : new List<(MemoryGraphNode Node, Point At, double Appear, bool Selected)>();
        foreach (var node in graph.Nodes.Values)
        {
            var center = Screen(PointOf(node.Key));
            if (!visibleNodes.Contains(center)) continue;
            var appear = Appearance(node.Key, wave);
            var glow = MemoryGraphMotion.RestGlow;
            if (reveal is { } arriving && arriving.Nodes.Contains(node.Key))
                glow = MemoryGraphMotion.NodeGlow(arriving.Levels.GetValueOrDefault(node.Key), arriving.Step, wave);
            if (pulses.TryGetValue(node.Key, out var passing))
                glow = Math.Max(glow, MemoryGraphMotion.RestGlow + (1 - MemoryGraphMotion.RestGlow) * passing);
            var isSelected = selection.Node == node.Key;
            var halo = !isSelected ? 0 : lit is { } since ? MemoryGraphMotion.HaloOpacity(since) : pulse is { Started: null } ? 0 : 1;
            DrawNode(context, node, center, isSelected, adjacent.Contains(node.Key), occupied, appear, glow, halo, isSelected ? lit : null);
            if (placedLabels is not null && (isSelected || adjacent.Contains(node.Key) || graph.Layout!.SideLabels.ContainsKey(node.Key)))
                placedLabels.Add((node, center, appear, isSelected));
        }
        if (placedLabels is not null) DrawLayoutLabels(context, placedLabels, occupied);
        // Placement depends only on the graph, camera, size, selection and card, never on motion; reuse it while those hold.
        if (captionLayout is not { } layout || layout.Camera != camera || layout.Size != Bounds.Size || layout.Selection != selection ||
            layout.Card != cardOcclusion || !ReferenceEquals(layout.Graph, graph) || offsets.Count != 0)
        {
            layout = new(camera, Bounds.Size, selection, cardOcclusion, graph, []);
            foreach (var edge in graph.Edges.OrderBy(CaptionPriority))
                if (PlaceEdgeCaption(edge, viewport, occupied) is { } placed) layout.Captions.Add(placed);
            captionLayout = offsets.Count == 0 ? layout : null;
        }
        // Counts carried by captions are data: when some do not fit, the view says how many.
        var hidden = graph.Edges.Count(edge => edge.Caption is not null) - layout.Captions.Count(item => item.Edge.Caption is not null);
        if (hidden != HiddenCaptions)
        {
            HiddenCaptions = hidden;
            Dispatcher.UIThread.Post(() => HiddenCaptionsChanged?.Invoke());
        }
        foreach (var (edge, text, textBounds, caption) in layout.Captions)
        {
            // A caption keeps its place during the wave and becomes visible as its line completes.
            var drawn = Drawn(MemoryGraphEdgeId.Of(edge), wave);
            using (Fade(context, drawn * drawn))
            {
                context.DrawRectangle(Night.Ground, selection.Edge == edge ? new Pen(Night.Copilot, 1) : null, caption.Bounds, 3, 3);
                context.DrawText(text, textBounds.TopLeft);
            }
            edgeCaptions.Add(caption);
        }

        void Glow(MemoryGraphKey key, double value)
        {
            if (value > pulses.GetValueOrDefault(key)) pulses[key] = value;
        }
    }

    private void DrawEdge(DrawingContext context, MemoryGraphEdge edge, bool related, bool selected, double drawn, double? lightPhase)
    {
        var from = Screen(PointOf(edge.From)); var to = Screen(PointOf(edge.To));
        var vector = Delta(to, from); var length = vector.Length;
        var fromRadius = NodeRadius(edge.From); var toRadius = NodeRadius(edge.To);
        if (length < fromRadius + toRadius + 2 || drawn <= 0) return;
        var unit = vector / length;
        var start = from + unit * fromRadius;
        var end = to - unit * (toRadius + 1);
        var pen = new Pen(related ? Night.Copilot : Night.Strong, selected ? 2.6 : related ? 1.8 : 1,
            edge.Type == "SUPERSEDES" ? new DashStyle([5, 3], 0) : null);
        var line = Delta(end, start);
        if (drawn < 1)
        {
            // The wave draws the line from its source; a small light travels ahead of it.
            var tip = start + line * drawn;
            context.DrawLine(pen, start, tip);
            DrawLight(context, tip, Night.Text);
            return;
        }
        context.DrawLine(pen, start, end);
        var side = new Vector(-unit.Y, unit.X);
        var arrow = new Pen(pen.Brush, related ? 1.65 : 1);
        context.DrawLine(arrow, end - unit * 7 - side * 3.4, end);
        context.DrawLine(arrow, end - unit * 7 + side * 3.4, end);
        if (lightPhase is not { } phase) return;
        var trail = MemoryGraphMotion.TrailOpacity(phase);
        var at = MemoryGraphMotion.LightProgress(phase);
        if (trail > 0)
            context.DrawLine(new Pen(Tint(Night.Text, .55 * trail), selected ? 2.6 : 2) { LineCap = PenLineCap.Round }, start, start + line * (at ?? 1));
        if (at is { } travelled) DrawLight(context, start + line * travelled, Night.Text);
    }

    private static void DrawLight(DrawingContext context, Point at, IBrush tone)
    {
        var color = ColorOf(tone);
        context.DrawEllipse(new RadialGradientBrush
        {
            GradientStops = { new GradientStop(Alpha(color, .9), 0), new GradientStop(Alpha(color, .35), .3), new GradientStop(Alpha(color, 0), 1) }
        }, null, at, 7, 7);
    }

    private static void DrawGlow(DrawingContext context, Point at, double radius, Color color, double intensity, double reach = 2.4)
    {
        if (intensity <= 0) return;
        var outer = radius * reach;
        context.DrawEllipse(new RadialGradientBrush
        {
            GradientStops = { new GradientStop(Alpha(color, .55 * intensity), 0), new GradientStop(Alpha(color, .55 * intensity), radius / outer),
                new GradientStop(Alpha(color, 0), 1) }
        }, null, at, outer, outer);
    }

    private static Color ColorOf(IBrush brush) => brush is ISolidColorBrush solid ? solid.Color : Colors.White;
    private static Color Alpha(Color color, double share) => Color.FromArgb((byte)Math.Round(color.A * Math.Clamp(share, 0, 1)), color.R, color.G, color.B);
    private static IBrush Tint(IBrush brush, double share) => new SolidColorBrush(Alpha(ColorOf(brush), share));

    private int CaptionPriority(MemoryGraphEdge edge)
    {
        if (selection.Edge == edge) return 0;
        if (edge.From == selection.Node || edge.To == selection.Node) return 1;
        return selection.Edge is { } selected && (edge.From == selected.From || edge.To == selected.From ||
            edge.From == selected.To || edge.To == selected.To) ? 1 : 2;
    }

    private (MemoryGraphEdge Edge, FormattedText Text, Rect TextBounds, MemoryGraphEdgeCaption Caption)? PlaceEdgeCaption(
        MemoryGraphEdge edge, Rect viewport, List<Rect> occupied)
    {
        const double minFont = 9.5;
        const double padding = 3;
        var from = Screen(PointOf(edge.From)); var to = Screen(PointOf(edge.To));
        var vector = Delta(to, from);
        var midpoint = from + vector * edge.CaptionPosition;
        if (!edge.CaptionAtTarget && (!viewport.Contains(midpoint) || occupied.Any(box => box.Contains(midpoint)))) return null;
        var unit = vector.Length > 0 ? vector / vector.Length : default;
        var available = Math.Min(vector.Length - NodeRadius(edge.From) - NodeRadius(edge.To) - 14,
            2 * Math.Min(midpoint.X, viewport.Right - midpoint.X)) - 2 * padding;
        if (available <= 0) return null;
        var title = edge.Caption ?? edge.Type.Replace('_', ' ').ToLowerInvariant();
        var selected = selection.Edge == edge;
        var brush = selected ? Night.Text : Night.Secondary;
        var preferredSize = Math.Clamp(3.4 + 8 * Math.Sqrt(camera.Scale), minFont, 15);
        for (var font = Math.Floor(preferredSize * 2) / 2; font >= minFont; font -= .5)
        {
            var text = FormatLabel(title, brush, font);
            if (text.Width > available) continue;
            foreach (var center in CaptionCenters(text.Width))
            {
                var textBounds = CenteredBounds(text, center);
                var bounds = textBounds.Inflate(new Thickness(padding, 1));
                if (!viewport.Contains(bounds.TopLeft) || !viewport.Contains(bounds.BottomRight) || occupied.Any(other => other.Intersects(bounds))) continue;
                occupied.Add(bounds.Inflate(1));
                return (edge, text, textBounds, new(edge, title, bounds, font));
            }
        }
        return null;

        // A caption kept at its target sits first beside the target, level with it, on the side the line comes from;
        // then on the line just before the target; then further back along the line. Other captions sit at their one place.
        IEnumerable<Point> CaptionCenters(double width)
        {
            if (!edge.CaptionAtTarget) { yield return midpoint; yield break; }
            var reach = NodeRadius(edge.To) + 9 + padding + width / 2;
            yield return new Point(to.X - Math.Sign(vector.X == 0 ? 1 : vector.X) * reach, to.Y);
            yield return to - unit * reach;
            foreach (var share in new[] { .75, .6, .45, .3 }) yield return from + vector * share;
        }
    }

    private void DrawNode(DrawingContext context, MemoryGraphNode node, Point at, bool selected, bool related, List<Rect> occupied,
        double appear, double glow, double halo, double? selectedFor)
    {
        var radius = NodeRadius(node.Key);
        var kind = node.Key.Kind;
        var failed = kind == MemoryGraphKind.Check && node.Facts.Contains(("Result", "Failed"));
        var mark = harnessMarks.GetValueOrDefault(node.Key);
        var attention = kind == MemoryGraphKind.Revision && (node.Facts.Contains(("State", "superseded")) || node.Facts.Contains(("State", "proposed")) ||
            node.Facts.Contains(("State", "replaced")));
        var brush = mark.Brush ?? NodeTone(kind, failed, attention);
        var pen = new Pen(selected ? Night.Text : brush, selected ? 2.5 : 1.35);
        var fill = selected || related ? Night.Raised : Night.Panel;
        // Placement is the same before and after the wave, so labels and captions never jump.
        occupied.Add(new Rect(at.X - radius - 2, at.Y - radius - 2, (radius + 2) * 2, (radius + 2) * 2));
        using (Fade(context, appear))
        {
            DrawGlow(context, at, radius, ColorOf(brush), glow);
            if (halo > 0)
            {
                // Drawn only: the halo and its rings never take pointer input.
                DrawGlow(context, at, radius, ColorOf(Night.Copilot), .7 * halo, 2.9);
                context.DrawEllipse(null, new Pen(Tint(Night.Copilot, .6 * halo), 1.2), at, radius + 5, radius + 5);
            }
            for (var index = 0; selectedFor is { } since && index < MemoryGraphMotion.RingCount; index++)
            {
                if (MemoryGraphMotion.Ring(index, since) is not { } ring) continue;
                var reach = radius + 5 + ring.Growth * 30;
                context.DrawEllipse(null, new Pen(Tint(Night.Copilot, .35 * ring.Opacity), 6), at, reach, reach);
                context.DrawEllipse(null, new Pen(Tint(Night.Text, ring.Opacity), 1.2), at, reach, reach);
            }
            context.DrawEllipse(fill, pen, at, radius, radius);
            var glyph = kind == MemoryGraphKind.Harness ? mark.Mark ?? Mark(kind) : Mark(kind, failed);
            if (camera.Scale > .28 || selected) Label(context, glyph, at, brush, 9, 25);
            if (graph.Layout is null && (selected || related || camera.Scale > .57))
                occupied.Add(Label(context, node.Label, at + new Vector(0, radius + 11), selected ? Night.Text : Night.Secondary,
                    10.5, 130, backing: selected).Inflate(1));
        }
    }

    /// <summary>
    /// Names for a graph with its own layout. Names beside nodes are always drawn; the selection's name is drawn on a
    /// backing; a neighbour's name that would cover a name already drawn is left out, and stays in the tooltip, the card and the list.
    /// </summary>
    private void DrawLayoutLabels(DrawingContext context, List<(MemoryGraphNode Node, Point At, double Appear, bool Selected)> labels, List<Rect> occupied)
    {
        var layout = graph.Layout!;
        var placed = new List<Rect>();
        foreach (var (node, at, appear, selected) in labels.OrderBy(item => item.Selected ? 0 : layout.SideLabels.ContainsKey(item.Node.Key) ? 1 : 2))
        {
            var radius = NodeRadius(node.Key);
            var strong = selected || frameAdjacent.Contains(node.Key);
            var brush = strong ? Night.Text : Night.Secondary;
            var text = FormatLabel(node.Label, brush, 10.5);
            text.MaxLineCount = 1; text.Trimming = TextTrimming.CharacterEllipsis;
            Rect bounds;
            if (layout.SideLabels.TryGetValue(node.Key, out var side))
            {
                text.MaxTextWidth = layout.SideLabelWidth;
                var left = side < 0 ? at.X - radius - 6 - text.Width : at.X + radius + 6;
                bounds = new Rect(left, at.Y - text.Height / 2, text.Width, text.Height);
            }
            else
            {
                text.MaxTextWidth = 130;
                bounds = CenteredBounds(text, at + new Vector(0, radius + 11));
            }
            // When the graph is drawn small, names that would cover another name wait for the camera to come closer.
            if (!selected && placed.Any(other => other.Intersects(bounds))) continue;
            using (Fade(context, appear))
            {
                if (selected) context.FillRectangle(Night.Ground, bounds.Inflate(2));
                context.DrawText(text, bounds.TopLeft);
            }
            placed.Add(bounds.Inflate(1));
            occupied.Add(bounds.Inflate(1));
            labelBounds.Add((node.Key, bounds));
        }
    }

    private readonly List<(MemoryGraphKey Node, Rect Bounds)> labelBounds = [];
    /// <summary>The names drawn in the last frame of a graph with its own layout.</summary>
    internal IReadOnlyList<(MemoryGraphKey Node, Rect Bounds)> LabelBounds => labelBounds;

    private static IDisposable? Fade(DrawingContext context, double opacity) => opacity < 1 ? context.PushOpacity(Math.Max(0, opacity)) : null;

    private static Rect Label(DrawingContext context, string label, Point center, IBrush brush, double size, double maxWidth, bool backing = false)
    {
        var text = FormatLabel(label, brush, size);
        text.MaxTextWidth = maxWidth; text.MaxLineCount = 1; text.Trimming = TextTrimming.CharacterEllipsis;
        var bounds = CenteredBounds(text, center);
        if (backing) context.FillRectangle(Night.Ground, bounds.Inflate(2));
        context.DrawText(text, bounds.TopLeft);
        return backing ? bounds.Inflate(2) : bounds;
    }

    private static FormattedText FormatLabel(string label, IBrush brush, double font) =>
        new(label.Replace('\n', ' ').Replace('\r', ' '), CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Night.Inter), font, brush);

    private static Rect CenteredBounds(FormattedText text, Point center) =>
        new(center - new Vector(text.Width / 2, text.Height / 2), new Size(text.Width, text.Height));

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || drag is not null) return;
        var point = e.GetPosition(this);
        // The hit sees only what is already visible; then touching the graph completes the wave.
        var hit = Hit(point);
        cameraMotion = null; nodeMotion = null;
        if (reveal is not null) { reveal = null; StartPendingPulse(); InvalidateVisual(); }
        drag = new(e.Pointer, point, point, hit, hit.Node is { } node ? offsets.GetValueOrDefault(node) : default);
        Focus(); e.Pointer.Capture(this); e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (drag is not { } gesture)
        {
            var hit = Hit(e.GetPosition(this));
            var title = hit.Node is { } node ? graph.Nodes[node].Label : hit.Edge?.Type;
            if (!Equals(ToolTip.GetTip(this), title)) ToolTip.SetTip(this, title);
            return;
        }
        if (e.Pointer != gesture.Pointer) return;
        var point = e.GetPosition(this);
        if (!gesture.Moved && Delta(point, gesture.Start).Length < 4) return;
        if (gesture.Hit.Node is { } key)
        {
            var offset = gesture.InitialOffset + Delta(point, gesture.Start) / camera.Scale;
            offsets[key] = offset;
            foreach (var edge in graph.Edges)
            {
                if (edge.From == key) offsets[edge.To] = offset * .14;
                if (edge.To == key) offsets[edge.From] = offset * .14;
            }
        }
        else camera = camera with { Center = camera.Center - Delta(point, gesture.Last) / camera.Scale };
        drag = gesture with { Last = point, Moved = true };
        e.Handled = true; InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (drag is not { } gesture || e.Pointer != gesture.Pointer) return;
        EndGesture(); e.Pointer.Capture(null); e.Handled = true;
        if (!gesture.Moved) Selected?.Invoke(gesture.Hit);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (drag?.Pointer == e.Pointer) EndGesture();
    }

    protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); ToolTip.SetTip(this, null); }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (graph.Nodes.Count == 0 || drag is not null) return;
        Zoom(Math.Pow(1.22, e.Delta.Y), e.GetPosition(this)); e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return;
        switch (e.Key)
        {
            case Key.OemPlus or Key.Add: Zoom(1.22); break;
            case Key.OemMinus or Key.Subtract: Zoom(1 / 1.22); break;
            case Key.D0 or Key.NumPad0: Fit(); break;
            case Key.Up or Key.Left or Key.Down or Key.Right:
                var items = graph.Nodes.Keys.Select(key => new MemoryGraphSelection(key, null))
                    .Concat(graph.Edges.Select(edge => new MemoryGraphSelection(null, edge))).ToArray();
                if (items.Length == 0) return;
                var index = Array.IndexOf(items, selection);
                var next = e.Key is Key.Down or Key.Right ? (index + 1) % items.Length
                    : index <= 0 ? items.Length - 1 : index - 1;
                Selected?.Invoke(items[next]);
                break;
            default: return;
        }
        e.Handled = true;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        CancelGesture();
        if (reveal is { Started: not null }) reveal = null;
        timer.Stop(); repeatTimer.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    private void EndGesture()
    {
        drag = null;
        if (ReducedMotion) offsets.Clear();
        else if (offsets.Count != 0) { nodeMotion = new(new(offsets), Stopwatch.GetTimestamp()); timer.Start(); }
        InvalidateVisual();
    }

    private void Tick()
    {
        if (cameraMotion is { } move)
        {
            var part = Ease(move.Started);
            camera = part >= 1 ? move.To : new(move.From.Center + Delta(move.To.Center, move.From.Center) * part,
                move.From.Scale + (move.To.Scale - move.From.Scale) * part);
            if (part >= 1) cameraMotion = null;
        }
        if (nodeMotion is { } settle)
        {
            var seconds = Stopwatch.GetElapsedTime(settle.Started).TotalSeconds;
            if (seconds >= .42) { nodeMotion = null; offsets.Clear(); }
            else
            {
                // Damped spring released from rest. The same return applies to any displaced neighbors.
                const double damping = 19;
                const double frequency = 22;
                var angle = frequency * seconds;
                var displacement = Math.Exp(-damping * seconds) * (Math.Cos(angle) + damping / frequency * Math.Sin(angle));
                foreach (var (key, offset) in settle.From) offsets[key] = offset * displacement;
            }
        }
        var now = Stopwatch.GetTimestamp();
        if (reveal is { Started: { } began } wave && Seconds(began, now) >= wave.Duration) { reveal = null; StartPendingPulse(); }
        if (!IsEffectivelyVisible) { timer.Stop(); repeatTimer.Stop(); return; }
        if (!Moving(now)) { timer.Stop(); ScheduleRepeat(now); }
        InvalidateVisual();
    }

    private void StartPendingPulse()
    {
        if (reveal is null && pulse is { Started: null } waiting) pulse = waiting with { Started = Stopwatch.GetTimestamp() };
    }

    private bool Moving(long now) => cameraMotion is not null || nodeMotion is not null || reveal is { Started: not null } ||
        pulse is { Started: { } began } && MemoryGraphMotion.SelectionMoving(Seconds(began, now));

    private void UpdateTimer()
    {
        if (Moving(Stopwatch.GetTimestamp())) { repeatTimer.Stop(); timer.Start(); }
        else timer.Stop();
    }

    /// <summary>Called from Render: starts a planned wave on its first frame and resumes a selection's light after the canvas was hidden.</summary>
    private void EnsureMotion(long now)
    {
        if (ReducedMotion) return;
        if (reveal is { Started: null } planned && Bounds.Width > 0 && Bounds.Height > 0) reveal = planned with { Started = now };
        StartPendingPulse();
        if (Moving(now)) { if (!timer.IsEnabled) { repeatTimer.Stop(); timer.Start(); } }
        else if (!timer.IsEnabled && !repeatTimer.IsEnabled) ScheduleRepeat(now);
    }

    /// <summary>Between two passes of the travelling light nothing moves, so only a one-shot wait runs.</summary>
    private void ScheduleRepeat(long now)
    {
        repeatTimer.Stop();
        if (pulse is not { Started: { } began } || ReducedMotion || !IsEffectivelyVisible) return;
        repeatTimer.Interval = TimeSpan.FromSeconds(Math.Max(.016, MemoryGraphMotion.NextCycleDelay(Seconds(began, now))));
        repeatTimer.Start();
    }

    private static double Seconds(long from, long now) => Stopwatch.GetElapsedTime(from, now).TotalSeconds;

    private static double Ease(long start) => 1 - Math.Pow(1 - Math.Min(1, Stopwatch.GetElapsedTime(start).TotalMilliseconds / 220), 3);
    private static Vector Delta(Point first, Point second) => new(first.X - second.X, first.Y - second.Y);
    private double Radius => Math.Clamp(camera.Scale * 14, 6, 22);
    /// <summary>Each drawn node is one recorded node, sized by its relationships in this graph. Used for drawing, hits, lines and labels.</summary>
    internal double NodeRadius(MemoryGraphKey key) => Radius * MemoryGraphMotion.RadiusScale(relationships.GetValueOrDefault(key));
    internal int RelationshipCount(MemoryGraphKey key) => relationships.GetValueOrDefault(key);
    internal MemoryGraphSelection HitAt(Point point) => Hit(point);
    private Point PointOf(MemoryGraphKey key) => anchors[key] + offsets.GetValueOrDefault(key);
    internal Point? PositionOf(MemoryGraphKey key) => anchors.ContainsKey(key) ? Screen(PointOf(key)) : null;
    private Point Screen(Point p) => new Point(Bounds.Width / 2, Bounds.Height / 2) + Delta(p, camera.Center) * camera.Scale;
    private Point World(Point p) => camera.Center + Delta(p, new Point(Bounds.Width / 2, Bounds.Height / 2)) / camera.Scale;
    private MemoryGraphSelection Hit(Point p)
    {
        // During the wave, what has not yet appeared takes no pointer input and names nothing in a tooltip.
        var wave = WaveSeconds(Stopwatch.GetTimestamp());
        bool Shown(MemoryGraphEdge edge, bool caption) =>
            (caption ? Math.Pow(Drawn(MemoryGraphEdgeId.Of(edge), wave), 2) : Drawn(MemoryGraphEdgeId.Of(edge), wave)) >= MemoryGraphMotion.HitOpacity;
        foreach (var caption in edgeCaptions)
            if (caption.Bounds.Contains(p) && Shown(caption.Edge, caption: true)) return new(null, caption.Edge);
        MemoryGraphKey? node = null;
        var best = double.MaxValue;
        foreach (var key in anchors.Keys)
        {
            if (Appearance(key, wave) < MemoryGraphMotion.HitOpacity) continue;
            var distance = Delta(Screen(PointOf(key)), p).Length;
            if (distance < NodeRadius(key) + 5 && distance < best) { best = distance; node = key; }
        }
        if (node is not null) return new(node, null);
        MemoryGraphEdge? selectedEdge = null;
        best = 8;
        foreach (var edge in graph.Edges)
        {
            var from = Screen(PointOf(edge.From)); var vector = Delta(Screen(PointOf(edge.To)), from);
            if (vector.Length < NodeRadius(edge.From) + NodeRadius(edge.To) + 2 || !Shown(edge, caption: false)) continue;
            var ahead = Delta(p, from);
            var fraction = Math.Clamp((ahead.X * vector.X + ahead.Y * vector.Y) / (vector.X * vector.X + vector.Y * vector.Y), 0, 1);
            var distance = (ahead - vector * fraction).Length;
            if (distance < best) { best = distance; selectedEdge = edge; }
        }
        return new(null, selectedEdge);
    }

    internal static int Column(MemoryGraphKind kind) => kind switch
    {
        MemoryGraphKind.Workspace or MemoryGraphKind.Decision or MemoryGraphKind.Interaction => 0,
        MemoryGraphKind.Task or MemoryGraphKind.Revision or MemoryGraphKind.Instance => 1,
        MemoryGraphKind.Packet or MemoryGraphKind.PersonalItem => 2,
        MemoryGraphKind.Session => 3,
        MemoryGraphKind.Artifact or MemoryGraphKind.Harness => 4,
        _ => 5
    };

    // Amber is kept for what needs your eye: a revision that was replaced or a proposal that waits.
    internal static IBrush NodeTone(MemoryGraphKind kind, bool failed = false, bool attention = false) => kind switch
    {
        MemoryGraphKind.Revision when attention => Night.Amber,
        MemoryGraphKind.Decision or MemoryGraphKind.Revision or MemoryGraphKind.PersonalItem => Night.Text,
        MemoryGraphKind.Packet => Night.Green,
        MemoryGraphKind.Check => failed ? Night.Red : Night.Green,
        MemoryGraphKind.Session or MemoryGraphKind.Harness => Night.Copilot,
        _ => Night.Secondary
    };

    internal static string Mark(MemoryGraphKind kind, bool failed = false) => kind switch
    {
        MemoryGraphKind.Interaction => "“",
        MemoryGraphKind.Harness => "H",
        MemoryGraphKind.Check => failed ? "×" : "✓",
        _ => kind.ToString()[..1]
    };
}
