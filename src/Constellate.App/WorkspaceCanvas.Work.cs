using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

/// <summary>
/// A session at work: while one of its recorded tool calls is open (no return frame yet, and this app runs the process that
/// reported it), its hexagon carries a working ring and the tool's name beside it. The ring turns slowly only while this window
/// follows a live ledger; it is still in history and under Less motion. When the call's own return frame is recorded, the name
/// fades; a seek or a still frame shows no name. A delivery line is drawn from the delivery record and closes no call.
/// </summary>
public sealed partial class WorkspaceCanvas
{
    /// <summary>One revolution of the working ring takes this long: slow, so it reads as work and not as an alarm.</summary>
    internal static readonly TimeSpan WorkingTurn = TimeSpan.FromSeconds(8);
    internal const double WorkingRadius = 47;
    /// <summary>The ring is redrawn this often while it turns: 3.75 degrees a step, about eight frames a second.</summary>
    internal static readonly TimeSpan RingTick = TimeSpan.FromMilliseconds(125);
    /// <summary>A returned call's name fades over the time a delivery line takes to draw, and is redrawn as often as that line.</summary>
    internal static readonly TimeSpan FadeTick = TimeSpan.FromMilliseconds(40);
    private Dictionary<string, ToolCallNode> _openCalls = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (ToolCallNode Call, long Started)> _closingCalls = new(StringComparer.Ordinal);
    private ReplayScene? _workScene;
    private ToolCallProjection? _workCalls;
    private bool _workVisible;
    private DispatcherTimer? _workTimer;
    private long _workEpoch;
    private readonly List<string> _workLabels = [];
    private readonly HashSet<string> _workingSessions = new(StringComparer.Ordinal);
    private int _callTicks;
    /// <summary>Full detail: the call ticks drawn on session stems in the last frame.</summary>
    internal int VisibleCallTicks => _callTicks;

    /// <summary>The tool names beside the hexagons in the last frame, including one that is fading.</summary>
    internal IReadOnlyList<string> VisibleWorkLabels => _workLabels;
    /// <summary>The sessions drawn with a working ring in the last frame.</summary>
    internal IReadOnlyCollection<string> WorkingSessions => _workingSessions;
    /// <summary>True while the working ring turns or a returned call's name is fading.</summary>
    internal bool WorkMotionRunning => _workTimer?.IsEnabled == true;
    /// <summary>How often the work motion redraws now, or null while it is still.</summary>
    internal TimeSpan? WorkTick => _workTimer?.IsEnabled == true ? _workTimer.Interval : null;
    /// <summary>The ring turns only for a live ledger this window follows, never in history and never under Less motion.</summary>
    internal bool WorkRingTurns => !ReducedMotion && _workVisible && _openCalls.Count > 0 &&
        controller.IsConnected && controller.FollowingLive && controller.FeedAvailable;

    internal void PresentWork(bool visible, bool animate)
    {
        var scene = controller.Scene;
        var calls = controller.ToolCalls;
        if (!ReferenceEquals(calls, _workCalls) || !ReferenceEquals(scene, _workScene) || visible != _workVisible)
        {
            var open = visible ? calls.Calls.Where(call => call.State == ToolCallState.Open)
                .ToDictionary(call => call.Id, StringComparer.Ordinal) : new Dictionary<string, ToolCallNode>(StringComparer.Ordinal);
            // Only a call seen open in the previous frame and returned in this later one fades. A seek draws the still frame.
            // In the same frame only what is known of a process changed: a call no longer known to run loses its ring at once.
            var sameFrame = ReferenceEquals(scene, _workScene) && visible == _workVisible;
            if (sameFrame) { /* A fade in progress continues. */ }
            else if (visible && _workVisible && animate && !ReducedMotion && _workScene is { } prior && scene.Seq > prior.Seq)
            {
                var now = Stopwatch.GetTimestamp();
                foreach (var stale in _closingCalls.Where(item => Stopwatch.GetElapsedTime(item.Value.Started, now) >= ArrivalMotion.LineDuration)
                    .Select(item => item.Key).ToArray()) _closingCalls.Remove(stale);
                foreach (var (id, call) in _openCalls)
                    if (!open.ContainsKey(id) && calls.Calls.FirstOrDefault(item => item.Id == id) is { State: ToolCallState.Returned } returned)
                        _closingCalls[id] = (returned, now);
            }
            else _closingCalls.Clear();
            _openCalls = open;
            _workCalls = calls;
            _workScene = scene;
            _workVisible = visible;
        }
        UpdateWorkTimer();
    }

    private void UpdateWorkTimer()
    {
        if (WorkRingTurns || _closingCalls.Count > 0)
        {
            if (_workEpoch == 0) _workEpoch = Stopwatch.GetTimestamp();
            _workTimer ??= new DispatcherTimer(RingTick, DispatcherPriority.Render, (_, _) => AdvanceWork());
            var tick = _closingCalls.Count > 0 ? FadeTick : RingTick;
            if (_workTimer.Interval != tick) _workTimer.Interval = tick;
            if (!_workTimer.IsEnabled) _workTimer.Start();
        }
        else StopWorkMotion();
    }

    internal void AdvanceWork()
    {
        var now = Stopwatch.GetTimestamp();
        foreach (var done in _closingCalls.Where(item => Stopwatch.GetElapsedTime(item.Value.Started, now) >= ArrivalMotion.LineDuration)
            .Select(item => item.Key).ToArray()) _closingCalls.Remove(done);
        if (!WorkRingTurns && _closingCalls.Count == 0) StopWorkMotion();
        else UpdateWorkTimer();
        InvalidateVisual();
    }

    private void StopWorkMotion()
    {
        _workTimer?.Stop();
        _workEpoch = 0;
        if (_closingCalls.Count == 0) return;
        _closingCalls.Clear();
        InvalidateVisual();
    }

    internal double WorkingPhase => WorkRingTurns && _workEpoch != 0
        ? Stopwatch.GetElapsedTime(_workEpoch, FrameTime).TotalSeconds / WorkingTurn.TotalSeconds % 1 * 360 : 0;

    /// <summary>The session's working state, its open call's name, and in Full detail one tick per recorded call on its stem.</summary>
    private void DrawWork(DrawingContext context, SessionNode session, double x, double y, IBrush identity, double stemTop, double stemBottom,
        bool hasStem, double labelScale)
    {
        var calls = controller.ToolCalls.For(session.Id);
        if (calls.Count == 0) return;
        if (FullDetails) CallTicks(context, calls, x, stemTop, stemBottom, hasStem, identity);
        var open = calls.Where(call => call.State == ToolCallState.Open).ToArray();
        if (open.Length > 0)
        {
            _workingSessions.Add(session.Id);
            WorkingRing(context, new Point(x, y), WorkingRadius, identity, WorkingPhase);
            WorkLabel(context, open[^1].Label + (open.Length > 1 ? " +" + (open.Length - 1).ToString(CultureInfo.InvariantCulture) : ""), x, y, identity, 1, labelScale);
            return;
        }
        var now = FrameTime;
        var fading = _closingCalls.Values.Where(item => item.Call.Session == session.Id).OrderBy(item => item.Started).LastOrDefault();
        if (fading.Call is null) return;
        var progress = ArrivalMotion.Progress(fading.Started, now, ArrivalMotion.LineDuration);
        if (progress >= 1) return;
        var label = controller.ToolCalls.Calls.FirstOrDefault(call => call.Id == fading.Call.Id)?.Label ?? fading.Call.Label;
        WorkLabel(context, label, x, y, identity, 1 - ArrivalMotion.EaseInOut(progress), labelScale);
    }

    private void WorkLabel(DrawingContext context, string label, double x, double y, IBrush identity, double opacity, double labelScale)
    {
        _workLabels.Add(label);
        using var fade = opacity < 1 ? context.PushOpacity(Math.Max(0, opacity)) : (DrawingContext.PushedState?)null;
        // Beside the hexagon, under the trail line and clear of the ring, the delivery lines above and the role below. It keeps
        // the role's legibility when the Inspector narrows the canvas.
        var text = LargerLabel(label, 12, labelScale, identity, 118, mono: true) ?? FormatText(label, 12, identity, mono: true, width: 118, singleLine: true);
        context.DrawText(text, new Point(x + WorkingRadius + 5, y + 6));
    }

    internal static void WorkingRing(DrawingContext context, Point center, double radius, IBrush brush, double phase)
    {
        var pen = new Pen(brush, 2) { LineCap = PenLineCap.Round };
        for (var arc = 0; arc < 3; arc++)
        {
            var start = (phase + arc * 120) * Math.PI / 180;
            var end = start + 70 * Math.PI / 180;
            var geometry = new StreamGeometry();
            using (var path = geometry.Open())
            {
                path.BeginFigure(center + new Vector(Math.Cos(start), Math.Sin(start)) * radius, false);
                path.ArcTo(center + new Vector(Math.Cos(end), Math.Sin(end)) * radius, new Size(radius, radius), 0, false, SweepDirection.Clockwise);
                path.EndFigure(false);
            }
            context.DrawGeometry(null, pen, geometry);
        }
    }

    /// <summary>Full detail: one tick per recorded call, in order, in a row off the top of the session's stem. Returned ticks
    /// take the harness colour, an open one is white, and one whose return was not reported is muted.</summary>
    private void CallTicks(DrawingContext context, IReadOnlyList<ToolCallNode> calls, double x, double top, double bottom, bool hasStem, IBrush identity)
    {
        const int MaxTicks = 28;
        if (bottom - top < 6) return;
        var height = Math.Min(7, bottom - top);
        if (!hasStem) Line(context, new Point(x, top), new Point(x, top + height), Night.Line);
        var shown = Math.Min(calls.Count, MaxTicks);
        for (var index = 0; index < shown; index++)
        {
            var brush = calls[index].State switch
            {
                ToolCallState.Returned => identity,
                ToolCallState.Open => Night.Text,
                _ => Night.Muted
            };
            var tickX = x + 6 + index * 4;
            Line(context, new Point(tickX, top), new Point(tickX, top + height), brush, 1.5);
            _callTicks++;
        }
        if (shown < calls.Count)
            Text(context, "+" + (calls.Count - shown).ToString(CultureInfo.InvariantCulture), x + 8 + shown * 4, top - 3, 9, Night.Muted);
        // Keeps an observed sub-agent tray off the ticks.
        _trayBounds.Add(new Rect(x - 2, top, 12 + MaxTicks * 4 + 24, height));
    }
}
