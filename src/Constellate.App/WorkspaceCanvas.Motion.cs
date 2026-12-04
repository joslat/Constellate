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
    static WorkspaceCanvas() => AffectsRender<WorkspaceCanvas>(SelectionEmphasisProperty);
    internal double SelectionEmphasis => GetValue(SelectionEmphasisProperty);
    private IBrush SelectionBrush => new SolidColorBrush(((ISolidColorBrush)Night.Text).Color, SelectionEmphasis);
    internal bool ReducedMotion
    {
        get => _reducedMotion;
        set { _reducedMotion = value; if (value) { StopSelectionMotion(); StopMarkMotion(); } }
    }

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
        if (visible)
            marks.UnionWith(scene.Rules.Values.Where(rule => rule.Key == "import.checkpoint").Select(rule => (rule.Id, (string?)rule.State)));
        if (sameScope && visible && animate && !ReducedMotion && _markScene?.Seq != scene.Seq)
        {
            foreach (var mark in _arrivingMarks.Keys.Where(mark => !marks.Contains(mark)).ToArray()) _arrivingMarks.Remove(mark);
            var now = Stopwatch.GetTimestamp();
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

    private DrawingContext.PushedState? FadeMark(DrawingContext context, string id, double x, double y, double radius, string? variant = null)
    {
        var opacity = MarkOpacity(id, variant);
        if (opacity >= 1) return null;
        InteractionVisuals.ArrivalGlow(context, new(x, y), radius, opacity);
        return context.PushOpacity(opacity);
    }

    private void AdvanceMarkMotion()
    {
        foreach (var mark in _arrivingMarks.Keys.Where(mark => Stopwatch.GetElapsedTime(_arrivingMarks[mark]) >= InteractionVisuals.MarkMotionDuration).ToArray())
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
        base.OnDetachedFromVisualTree(e);
    }
}
