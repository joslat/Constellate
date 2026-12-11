using Avalonia;
using Avalonia.Animation;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using System.Diagnostics;

namespace Constellate.App;

public sealed partial class WorkspaceCanvas
{
    internal static readonly StyledProperty<double> SelectionEmphasisProperty =
        AvaloniaProperty.Register<WorkspaceCanvas, double>("SelectionEmphasis", 1);
    private ReplayScene? _selectionScene;
    private (string? Id, ReplaySelectionKind Kind) _presentedSelection;
    private bool _reducedMotion;
    private ReplayScene? _markScene;
    private (bool Visible, HarnessId? Harness) _markScope;
    private HashSet<(string Id, string? Variant)> _visibleMarks = [];
    private readonly Dictionary<(string Id, string? Variant), long> _arrivingMarks = [];
    private DispatcherTimer? _markTimer;
    private long _frameTime;
    static WorkspaceCanvas() => AffectsRender<WorkspaceCanvas>(SelectionEmphasisProperty);
    internal double SelectionEmphasis => GetValue(SelectionEmphasisProperty);
    private IBrush SelectionBrush => new SolidColorBrush(((ISolidColorBrush)Night.Text).Color, SelectionEmphasis);
    internal bool ReducedMotion
    {
        get => _reducedMotion;
        set { _reducedMotion = value; if (value) { StopSelectionMotion(); StopMarkMotion(); StopWorkMotion(); } UpdateWorkTimer(); InvalidateVisual(); }
    }

    /// <summary>True only while an arriving mark is still moving.</summary>
    internal bool MarkMotionRunning => _markTimer?.IsEnabled == true;

    internal void PresentSelection()
    {
        var sameScene = ReferenceEquals(_selectionScene, controller.Scene);
        var selection = (controller.Selection, controller.SelectionKind);
        var changed = selection != _presentedSelection;
        _selectionScene = controller.Scene; _presentedSelection = selection;
        // A new clock/feed snapshot is data, never a fresh animation. Only selection within the
        // same visible scene gets a short emphasis transition; waiting has no animation or timer.
        if (!sameScene || controller.View != ReplayView.Workspace) { StopSelectionMotion(); return; }
        if (!changed || ReducedMotion) return;
        StopSelectionMotion();
        SetValue(SelectionEmphasisProperty, 0.55);
        Transitions = new Transitions { InteractionVisuals.EaseIn(SelectionEmphasisProperty) };
        SetValue(SelectionEmphasisProperty, 1);
    }

    private void StopSelectionMotion() { Transitions = null; SetValue(SelectionEmphasisProperty, 1); }

    internal void PresentMarks(bool visible, bool animate)
    {
        var scene = controller.Scene;
        var scope = (Visible: visible, Harness: controller.HarnessFilter);
        var sameScope = scope == _markScope;
        if (sameScope && ReferenceEquals(scene, _markScene)) return;
        var sessions = visible ? scene.Sessions.Values.Where(session => IsActiveSession(session) &&
            (scope.Harness is null || session.Harness == scope.Harness)).ToArray() : [];
        var sessionIds = sessions.Select(session => session.Id).ToHashSet(StringComparer.Ordinal);
        var files = scene.Artifacts.Values.Where(file => sessionIds.Contains(file.Session)).Select(file => file.Id).ToHashSet(StringComparer.Ordinal);
        var marks = sessions.Select(session => (session.Id, Variant: (string?)(session.Ended is null ? "live" : "ended")))
            .Concat(files.Select(id => (id, (string?)null)))
            .Concat(scene.Checks.Values.Where(check => files.Contains(check.Artifact)).Select(check => (check.Id, (string?)null)))
            .Concat(scene.Deliveries.Where(delivery => sessionIds.Contains(delivery.Session)).Select(delivery => (delivery.Packet, (string?)delivery.Revision)))
            .Concat(scene.Runs.Groups.Where(group => sessionIds.Contains(group.RootSession)).Select(group => (group.Id, (string?)null)))
            .ToHashSet();
        if (visible && FocusRuleKey(scene, controller.LedgerSelection) is { } drawnRule)
            marks.UnionWith(scene.Rules.Values.Where(rule => rule.Key == drawnRule).Select(rule => (rule.Id, (string?)rule.State)));
        // Play and live arrivals move; a seek, a History moment or a fresh window draws the still frame.
        if (sameScope && visible && animate && !ReducedMotion && _markScene?.Seq != scene.Seq)
        {
            var now = Stopwatch.GetTimestamp();
            foreach (var mark in _arrivingMarks.Keys.Where(mark => !marks.Contains(mark) ||
                Stopwatch.GetElapsedTime(_arrivingMarks[mark], now) >= ArrivalMotion.Duration).ToArray()) _arrivingMarks.Remove(mark);
            foreach (var mark in marks.Except(_visibleMarks)) _arrivingMarks[mark] = now;
            if (_arrivingMarks.Count > 0)
            {
                _markTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) => AdvanceMarkMotion());
                _markTimer.Start();
            }
            else _markTimer?.Stop();
        }
        else StopMarkMotion();
        _markScene = scene;
        _markScope = scope;
        _visibleMarks = marks;
    }

    internal double MarkOpacity(string id, string? variant = null) => _arrivingMarks.TryGetValue((id, variant), out var started)
        ? InteractionVisuals.MarkOpacity(started) : 1;

    /// <summary>How much of the line that arrives with this mark is drawn, eased in and out; 1 when still.</summary>
    internal double LineReveal(string id, string? variant = null) => _arrivingMarks.TryGetValue((id, variant), out var started)
        ? ArrivalMotion.EaseInOut(ArrivalMotion.Progress(started, FrameTime, ArrivalMotion.LineDuration)) : 1;

    /// <summary>Linear progress of this mark's halo; 1 when still.</summary>
    internal double GlowProgress(string id, string? variant = null) => _arrivingMarks.TryGetValue((id, variant), out var started)
        ? ArrivalMotion.Progress(started, FrameTime, ArrivalMotion.GlowDuration) : 1;

    // One timestamp per rendered frame keeps every arriving mark of a frame in step.
    private long FrameTime => _frameTime == 0 ? Stopwatch.GetTimestamp() : _frameTime;

    private DrawingContext.PushedState? FadeMark(DrawingContext context, string id, double x, double y, double radius, IBrush mark, string? variant = null) =>
        FadeMark(context, id, variant, (new Point(x, y), radius, mark));

    /// <summary>Fades an arriving mark in. With a halo, draws it first at its point; without one, the caller draws it.</summary>
    private DrawingContext.PushedState? FadeMark(DrawingContext context, string id, string? variant, (Point At, double Radius, IBrush Mark)? halo)
    {
        if (!_arrivingMarks.TryGetValue((id, variant), out var started)) return null;
        if (halo is { } glow) ArrivalMotion.Glow(context, glow.At, glow.Radius, glow.Mark, ArrivalMotion.Progress(started, FrameTime, ArrivalMotion.GlowDuration));
        var opacity = InteractionVisuals.MarkOpacityAt(ArrivalMotion.Progress(started, FrameTime, InteractionVisuals.MarkMotionDuration));
        return opacity >= 1 ? null : context.PushOpacity(opacity);
    }

    /// <summary>The halo of an arriving mark at one point, drawn on its own (for example over a panel). Nothing on a still frame.</summary>
    private void ArrivalHalo(DrawingContext context, string id, string? variant, Point at, double radius, IBrush mark)
    {
        if (_arrivingMarks.TryGetValue((id, variant), out var started))
            ArrivalMotion.Glow(context, at, radius, mark, ArrivalMotion.Progress(started, FrameTime, ArrivalMotion.GlowDuration));
    }

    /// <summary>A halo that lights where a growing line is: it starts when the line's tip reaches <paramref name="fraction"/>
    /// of the line and ends with the line. Nothing before the tip arrives, and nothing on a still frame.</summary>
    private void HaloAlongLine(DrawingContext context, double reveal, double fraction, Point at, double radius, IBrush mark)
    {
        if (reveal >= 1 || reveal < fraction) return;
        ArrivalMotion.Glow(context, at, radius, mark, fraction >= 1 ? 1 : (reveal - fraction) / (1 - fraction));
    }

    /// <summary>Hides a label until the arriving line reaches it. Pushes nothing on a still frame.</summary>
    private static DrawingContext.PushedState? RevealLabel(DrawingContext context, double reveal, double fraction)
    {
        var opacity = ArrivalMotion.LabelOpacity(reveal, fraction);
        return opacity >= 1 ? null : context.PushOpacity(opacity);
    }

    internal void AdvanceMarkMotion()
    {
        var now = Stopwatch.GetTimestamp();
        foreach (var mark in _arrivingMarks.Keys.Where(mark => Stopwatch.GetElapsedTime(_arrivingMarks[mark], now) >= ArrivalMotion.Duration).ToArray())
            _arrivingMarks.Remove(mark);
        if (_arrivingMarks.Count == 0) _markTimer?.Stop();
        InvalidateVisual();
    }

    private void StopMarkMotion()
    {
        _markTimer?.Stop();
        if (_arrivingMarks.Count == 0) return;
        _arrivingMarks.Clear();
        InvalidateVisual();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopSelectionMotion(); _selectionScene = null;
        StopMarkMotion(); _markScene = null; _visibleMarks.Clear();
        StopWorkMotion(); _workScene = null; _openCalls.Clear();
        base.OnDetachedFromVisualTree(e);
    }
}
