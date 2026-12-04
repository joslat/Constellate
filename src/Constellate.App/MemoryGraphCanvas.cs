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
    private readonly record struct Camera(Point Center, double Scale);
    private sealed record Gesture(IPointer Pointer, Point Start, Point Last, MemoryGraphSelection Hit, Vector InitialOffset, bool Moved = false);
    private sealed record CameraMotion(Camera From, Camera To, long Started);
    private sealed record NodeMotion(Dictionary<MemoryGraphKey, Vector> From, long Started);
    private readonly Dictionary<MemoryGraphKey, Point> anchors = [];
    private readonly Dictionary<MemoryGraphKey, Vector> offsets = [];
    private readonly Dictionary<MemoryGraphKey, (IBrush Brush, string Mark)> harnessMarks = [];
    private readonly List<MemoryGraphEdgeCaption> edgeCaptions = [];
    private readonly DispatcherTimer timer;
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
    internal IReadOnlyList<MemoryGraphEdgeCaption> EdgeCaptions => edgeCaptions;

    internal MemoryGraphCanvas()
    {
        Name = "MemoryGraphCanvas";
        ClipToBounds = true;
        AutomationProperties.SetName(this, "Recorded memory graph");
        AutomationProperties.SetHelpText(this, "Arrow keys select nodes and relationships. Plus, minus and zero control the camera.");
        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        timer.Tick += (_, _) => Tick();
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
            cameraMotion = null; nodeMotion = null;
            if (drag is null) offsets.Clear();
            timer.Stop(); InvalidateVisual();
        }
    }

    internal void SetGraph(MemoryGraph value, ReplayScene scene)
    {
        if (ReferenceEquals(value, graph)) return;
        CancelGesture();
        graph = value;
        Focusable = graph.Nodes.Count > 0;
        anchors.Clear();
        harnessMarks.Clear();
        foreach (var group in scene.Sessions.Values.GroupBy(session => session.Harness))
        {
            if (MemoryGraph.HarnessKey(group.Key) is not { } key) continue;
            var mark = (HarnessPresentation.Brush(group.Key, scene), HarnessPresentation.Monogram(group.Key));
            harnessMarks[new(MemoryGraphKind.Harness, key)] = mark;
            foreach (var session in group)
                harnessMarks[new(MemoryGraphKind.Session, session.Id)] = mark;
        }
        foreach (var column in graph.Nodes.Keys.GroupBy(key => Column(key.Kind)))
        {
            var keys = column.OrderBy(key => key.Kind).ToArray();
            for (var index = 0; index < keys.Length; index++)
                anchors[keys[index]] = new Point(column.Key * 158 + (keys[index].Kind == MemoryGraphKind.Interaction ? 30 : 0),
                    (index - (keys.Length - 1) / 2d) * 103 + column.Key % 2 * 22);
        }
        needsFit = true;
        Fit();
    }

    internal void SetSelection(MemoryGraphSelection next) { selection = next; InvalidateVisual(); }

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
        cameraMotion = null; nodeMotion = null; offsets.Clear(); timer.Stop();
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
        camera = new(new((left + right) / 2, (top + bottom) / 2),
            Math.Clamp(Math.Min((Bounds.Width - 135) / Math.Max(1, right - left), (Bounds.Height - 76) / Math.Max(1, bottom - top)), .02, 1.18));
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
        if (graph.Nodes.Count == 0) return;
        if (needsFit || Math.Abs(lastFitBounds.Width - Bounds.Width) > 40 || Math.Abs(lastFitBounds.Height - Bounds.Height) > 40)
            FitCamera();
        var adjacent = new HashSet<MemoryGraphKey>();
        foreach (var edge in graph.Edges)
        {
            var selected = selection.Edge == edge;
            var related = selected || edge.From == selection.Node || edge.To == selection.Node;
            if (related) { adjacent.Add(edge.From); adjacent.Add(edge.To); }
            DrawEdge(context, edge, related, selected);
        }
        var viewport = new Rect(Bounds.Size);
        var visibleNodes = viewport.Inflate(95);
        var occupied = new List<Rect>();
        if (cardOcclusion is { } card) occupied.Add(card.Inflate(3));
        foreach (var node in graph.Nodes.Values)
        {
            var center = Screen(PointOf(node.Key));
            if (visibleNodes.Contains(center)) DrawNode(context, node, center, selection.Node == node.Key, adjacent.Contains(node.Key), occupied);
        }
        foreach (var edge in graph.Edges.OrderBy(CaptionPriority)) DrawEdgeCaption(context, edge, viewport, occupied);
    }

    private void DrawEdge(DrawingContext context, MemoryGraphEdge edge, bool related, bool selected)
    {
        var from = Screen(PointOf(edge.From)); var to = Screen(PointOf(edge.To));
        var vector = Delta(to, from); var length = vector.Length;
        if (length < 2 * Radius + 2) return;
        var unit = vector / length;
        var end = to - unit * (Radius + 1);
        var pen = new Pen(related ? Night.Copilot : Night.Strong, selected ? 2.6 : related ? 1.8 : 1,
            edge.Type == "SUPERSEDES" ? new DashStyle([5, 3], 0) : null);
        context.DrawLine(pen, from + unit * Radius, end);
        var side = new Vector(-unit.Y, unit.X);
        var arrow = new Pen(pen.Brush, related ? 1.65 : 1);
        context.DrawLine(arrow, end - unit * 7 - side * 3.4, end);
        context.DrawLine(arrow, end - unit * 7 + side * 3.4, end);
    }

    private int CaptionPriority(MemoryGraphEdge edge)
    {
        if (selection.Edge == edge) return 0;
        if (edge.From == selection.Node || edge.To == selection.Node) return 1;
        return selection.Edge is { } selected && (edge.From == selected.From || edge.To == selected.From ||
            edge.From == selected.To || edge.To == selected.To) ? 1 : 2;
    }

    private void DrawEdgeCaption(DrawingContext context, MemoryGraphEdge edge, Rect viewport, List<Rect> occupied)
    {
        const double minFont = 9.5;
        const double padding = 3;
        var from = Screen(PointOf(edge.From)); var to = Screen(PointOf(edge.To));
        var vector = Delta(to, from);
        var midpoint = from + vector * .5;
        if (!viewport.Contains(midpoint) || occupied.Any(box => box.Contains(midpoint))) return;
        var available = Math.Min(vector.Length - 2 * Radius - 14, 2 * Math.Min(midpoint.X, viewport.Right - midpoint.X)) - 2 * padding;
        if (available <= 0) return;
        var title = edge.Type.Replace('_', ' ').ToLowerInvariant();
        var selected = selection.Edge == edge;
        var brush = selected ? Night.Text : Night.Secondary;
        var preferredSize = Math.Clamp(3.4 + 8 * Math.Sqrt(camera.Scale), minFont, 15);
        for (var font = Math.Floor(preferredSize * 2) / 2; font >= minFont; font -= .5)
        {
            var text = FormatLabel(title, brush, font);
            if (text.Width > available) continue;
            var textBounds = CenteredBounds(text, midpoint);
            var bounds = textBounds.Inflate(new Thickness(padding, 1));
            if (!viewport.Contains(bounds.TopLeft) || !viewport.Contains(bounds.BottomRight) || occupied.Any(other => other.Intersects(bounds))) continue;
            context.DrawRectangle(Night.Ground, selected ? new Pen(Night.Copilot, 1) : null, bounds, 3, 3);
            context.DrawText(text, textBounds.TopLeft);
            occupied.Add(bounds.Inflate(1));
            edgeCaptions.Add(new(edge, title, bounds, font));
            break;
        }
    }

    private void DrawNode(DrawingContext context, MemoryGraphNode node, Point at, bool selected, bool related, List<Rect> occupied)
    {
        var radius = Radius;
        var kind = node.Key.Kind;
        var failed = kind == MemoryGraphKind.Check && node.Facts.Contains(("Result", "Failed"));
        var mark = harnessMarks.GetValueOrDefault(node.Key);
        var brush = mark.Brush ?? NodeTone(kind, failed);
        var pen = new Pen(selected ? Night.Text : brush, selected ? 2.5 : 1.35);
        var fill = selected || related ? Night.Raised : Night.Panel;
        context.DrawEllipse(fill, pen, at, radius, radius);
        occupied.Add(new Rect(at.X - radius - 2, at.Y - radius - 2, (radius + 2) * 2, (radius + 2) * 2));
        var glyph = kind == MemoryGraphKind.Harness ? mark.Mark ?? Mark(kind) : Mark(kind, failed);
        if (camera.Scale > .28 || selected) Label(context, glyph, at, brush, 9, 25);
        if (selected || related || camera.Scale > .57)
            occupied.Add(Label(context, node.Label, at + new Vector(0, radius + 11), selected ? Night.Text : Night.Secondary,
                10.5, 130, backing: selected).Inflate(1));
    }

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
        var hit = Hit(point);
        cameraMotion = null; nodeMotion = null;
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
    { CancelGesture(); base.OnDetachedFromVisualTree(e); }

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
        if (cameraMotion is null && nodeMotion is null) timer.Stop();
        InvalidateVisual();
    }

    private static double Ease(long start) => 1 - Math.Pow(1 - Math.Min(1, Stopwatch.GetElapsedTime(start).TotalMilliseconds / 220), 3);
    private static Vector Delta(Point first, Point second) => new(first.X - second.X, first.Y - second.Y);
    private double Radius => Math.Clamp(camera.Scale * 14, 6, 22);
    private Point PointOf(MemoryGraphKey key) => anchors[key] + offsets.GetValueOrDefault(key);
    internal Point? PositionOf(MemoryGraphKey key) => anchors.ContainsKey(key) ? Screen(PointOf(key)) : null;
    private Point Screen(Point p) => new Point(Bounds.Width / 2, Bounds.Height / 2) + Delta(p, camera.Center) * camera.Scale;
    private Point World(Point p) => camera.Center + Delta(p, new Point(Bounds.Width / 2, Bounds.Height / 2)) / camera.Scale;
    private MemoryGraphSelection Hit(Point p)
    {
        foreach (var caption in edgeCaptions)
            if (caption.Bounds.Contains(p)) return new(null, caption.Edge);
        MemoryGraphKey? node = null;
        var best = Radius + 5;
        foreach (var key in anchors.Keys)
        {
            var distance = Delta(Screen(PointOf(key)), p).Length;
            if (distance < best) { best = distance; node = key; }
        }
        if (node is not null) return new(node, null);
        MemoryGraphEdge? selectedEdge = null;
        best = 8;
        foreach (var edge in graph.Edges)
        {
            var from = Screen(PointOf(edge.From)); var vector = Delta(Screen(PointOf(edge.To)), from);
            if (vector.Length < 2 * Radius + 2) continue;
            var ahead = Delta(p, from);
            var fraction = Math.Clamp((ahead.X * vector.X + ahead.Y * vector.Y) / (vector.X * vector.X + vector.Y * vector.Y), 0, 1);
            var distance = (ahead - vector * fraction).Length;
            if (distance < best) { best = distance; selectedEdge = edge; }
        }
        return new(null, selectedEdge);
    }

    private static int Column(MemoryGraphKind kind) => kind switch
    {
        MemoryGraphKind.Workspace or MemoryGraphKind.Decision or MemoryGraphKind.Interaction => 0,
        MemoryGraphKind.Task or MemoryGraphKind.Revision => 1,
        MemoryGraphKind.Packet => 2,
        MemoryGraphKind.Session => 3,
        MemoryGraphKind.Artifact or MemoryGraphKind.Harness => 4,
        _ => 5
    };

    internal static IBrush NodeTone(MemoryGraphKind kind, bool failed = false) => kind switch
    {
        MemoryGraphKind.Decision or MemoryGraphKind.Revision => Night.Amber,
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
