using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private const double ReplayButtonHeight = 24;
    private const double ReplayIconSize = 11;
    private static readonly TimeSpan ReplayDuration = TimeSpan.FromSeconds(4);
    private static readonly Geometry PlayGlyph = Geometry.Parse("M 4,2 L 13,8 L 4,14 Z");
    private static readonly Geometry PauseGlyph = Geometry.Parse("M 4,3 H 7 V 13 H 4 Z M 9,3 H 12 V 13 H 9 Z");
    private readonly DispatcherTimer _replayTimer = new() { Interval = TimeSpan.FromMilliseconds(60) };
    private readonly Grid _replayTransport = new()
    {
        Name = "ReplayTransport", IsVisible = false, HorizontalAlignment = HorizontalAlignment.Center,
        Margin = new Thickness(0, 6, 0, 8)
    };
    private readonly Button _playPause = new() { Name = "ReplayPlayPause", Width = 34, MinHeight = ReplayButtonHeight, Padding = new Thickness(3, 1) };
    private readonly PathIcon _playPauseIcon = new() { Width = ReplayIconSize, Height = ReplayIconSize };
    private ReplayDocument? _playingReplay;
    private ReplayView? _transportView;
    private int _replayStartPosition, _replayPosition;
    private long _replayStartedAt, _replayNavigationVersion;

    private bool CanPlayRecording => !_windowClosed && _controller.IsReplay && !BrowsingTasks && _controller.Document.Events.Count > 0 &&
        _controller.View is ReplayView.Workspace or ReplayView.Timeline;

    private Control BuildReplayTransport(Action<bool> reserveSpace)
    {
        var start = ReplayJumpButton("ReplayStart", "Go to start", "M 3,3 H 5 V 13 H 3 Z M 13,3 L 6,8 L 13,13 Z", false);
        var end = ReplayJumpButton("ReplayEnd", "Go to end", "M 11,3 H 13 V 13 H 11 Z M 3,3 L 10,8 L 3,13 Z", true);
        _playPause.Content = _playPauseIcon;
        _playPause.Click += (_, _) => ToggleReplayPlayback();
        _replayTimer.Tick += (_, _) => AdvanceReplayPlayback(Stopwatch.GetElapsedTime(_replayStartedAt));
        var glow = new Border
        {
            Name = "ReplayEntranceGlow", IsVisible = false, IsHitTestVisible = false, Opacity = 0,
            Background = Night.Panel, Margin = new Thickness(-2, -1),
            CornerRadius = new CornerRadius(7), BoxShadow = BoxShadows.Parse("0 0 7 1 #AAC3C2B7")
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        buttons.Children.Add(start);
        buttons.Children.Add(_playPause);
        buttons.Children.Add(end);
        _replayTransport.Children.Add(glow);
        _replayTransport.Children.Add(buttons);
        _surfaceTransitions.Add(_replayTransport, new SurfaceTransition(_replayTransport, reserveSpace, glow));
        return _replayTransport;
    }

    private Button ReplayJumpButton(string name, string label, string glyph, bool end)
    {
        var button = ActionButton(label, () =>
        {
            if (!CanPlayRecording) return;
            StopReplayPlayback();
            _controller.Seek(end ? _controller.Document.LastSequence : 0);
        });
        button.Name = name;
        button.Width = 28;
        button.MinHeight = ReplayButtonHeight;
        button.Padding = new Thickness(3, 1);
        button.Content = new PathIcon { Width = ReplayIconSize, Height = ReplayIconSize, Data = Geometry.Parse(glyph) };
        AutomationProperties.SetName(button, label);
        ToolTip.SetTip(button, label);
        return button;
    }

    private void ToggleReplayPlayback()
    {
        if (!CanPlayRecording) return;
        if (_playingReplay is not null)
        {
            StopReplayPlayback();
        }
        else
        {
            if (_controller.View == ReplayView.Workspace)
            {
                _workspaceMode = WorkspaceMode.Activity;
                if (!_fullDetails && !_showConnections)
                {
                    _showConnections = true;
                    Refresh(this, EventArgs.Empty);
                }
            }
            if (_controller.Scene.Seq == _controller.Document.LastSequence) _controller.Seek(0);
            _playingReplay = _controller.Document;
            _replayStartPosition = _replayPosition = _playingReplay.Events.TakeWhile(item => item.Seq <= _controller.Scene.Seq).Count();
            _replayNavigationVersion = _controller.NavigationVersion;
            _replayStartedAt = Stopwatch.GetTimestamp();
            _replayTimer.Start();
        }
        RefreshReplayTransport();
    }

    internal void AdvanceReplayPlayback(TimeSpan elapsed)
    {
        if (_playingReplay is not { } document) return;
        RefreshReplayTransport();
        if (_playingReplay is null) return;
        // Event position rather than sequence distance keeps sparse recordings at the same replay speed.
        var advanced = Math.Floor(elapsed / ReplayDuration * document.Events.Count);
        var next = _replayStartPosition + (int)Math.Clamp(advanced, 0, document.Events.Count - _replayStartPosition);
        if (next <= _replayPosition) return;
        _replayPosition = next;
        _replayNavigationVersion = _controller.NavigationVersion + 1;
        if (next == document.Events.Count) StopReplayPlayback();
        _controller.SeekWithReplayMotion(document.Events[next - 1].Seq);
    }

    private void RefreshReplayTransport()
    {
        var available = CanPlayRecording;
        if (_playingReplay is not null && (!available || !ReferenceEquals(_playingReplay, _controller.Document) ||
            _replayNavigationVersion != _controller.NavigationVersion)) StopReplayPlayback();
        var enteringTimeline = _transportView == ReplayView.Workspace && _controller.View == ReplayView.Timeline &&
            available && _replayTransport.IsEnabled;
        _transportView = _controller.View;
        SetSurfaceVisible(_replayTransport, available);
        if (enteringTimeline && _windowOpened && !_canvas.ReducedMotion) _surfaceTransitions[_replayTransport].AnimateOpen();
        var glyph = _playingReplay is null ? PlayGlyph : PauseGlyph;
        if (ReferenceEquals(_playPauseIcon.Data, glyph)) return;
        var label = _playingReplay is null ? "Play recording" : "Pause recording";
        _playPauseIcon.Data = glyph;
        AutomationProperties.SetName(_playPause, label);
        ToolTip.SetTip(_playPause, label);
    }

    private void StopReplayPlayback()
    {
        _playingReplay = null;
        _replayTimer.Stop();
    }
}
