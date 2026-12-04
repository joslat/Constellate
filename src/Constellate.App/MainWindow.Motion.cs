using Avalonia.Controls;
using Avalonia.Input;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly Dictionary<Control, SurfaceTransition> _surfaceTransitions = [];
    private bool _windowOpened;
    private Control? _focusedSurfaceBeforeRefresh;
    private (ReplayScene Scene, ReplayDocument Document, HarnessId? Harness, bool Live, bool Available)? _previousMotionFrame;

    private bool BeginSurfaceRefresh()
    {
        _focusedSurfaceBeforeRefresh = _surfaceTransitions.Keys.FirstOrDefault(surface => surface.IsKeyboardFocusWithin);
        var previous = _previousMotionFrame;
        var scene = _controller.Scene;
        var document = _controller.Document;
        var filter = _controller.HarnessFilter;
        var live = _controller.IsConnected && _controller.FollowingLive;
        var available = _controller.FeedAvailable;
        _previousMotionFrame = (scene, document, filter, live, available);
        if (previous is not { } prior) return true;
        if (prior.Harness != filter || prior.Available != available || prior.Document.Workspace != document.Workspace ||
            prior.Document.Origin != document.Origin || !ReferenceEquals(prior.Document.RecordingContext, document.RecordingContext)) return false;
        if (ReferenceEquals(prior.Scene, scene)) return true;
        if (_controller.IsReplayStepping && ReferenceEquals(prior.Document, document)) return true;
        return live && prior.Live && available && scene.Seq > prior.Scene.Seq &&
            !document.Records.Any(record => record.Event.Seq > prior.Scene.Seq && record.Event.Seq <= scene.Seq &&
                record.Metadata.Projection == ProjectionDisposition.Applied && record.Metadata.Late);
    }

    private void SetSurfaceVisible(Control surface, bool visible, bool animate = true, Action<bool>? reserveSpace = null)
    {
        if (!_surfaceTransitions.TryGetValue(surface, out var transition))
            _surfaceTransitions.Add(surface, transition = new SurfaceTransition(surface, reserveSpace));
        var moveFocus = !visible && (surface.IsKeyboardFocusWithin || (ReferenceEquals(_focusedSurfaceBeforeRefresh, surface) &&
            !UsableKeyboardFocus(FocusManager?.GetFocusedElement() as Control)));
        transition.SetVisible(visible, animate && _windowOpened && !_canvas.ReducedMotion);
        if (moveFocus) _views[_controller.View].Focus(NavigationMethod.Tab);
    }

    private void StartSurfaceMotion()
    {
        _windowOpened = true;
        if (_canvas.ReducedMotion) return;
        foreach (var transition in _surfaceTransitions.Values) transition.AnimateOpen(delayForWindow: true);
        _ = AnimateMemoryRouteAsync();
    }

    private void SettleSurfaces()
    {
        StopMemoryRoute();
        _detailsScroll.Transitions = null;
        foreach (var transition in _surfaceTransitions.Values) transition.Settle();
        SettleRailWidths();
    }
}
