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
    internal const string GoToStartLabel = "Go to start", GoToEndLabel = "Go to end";
    internal const string PlayLabel = "Play recording", PauseLabel = "Pause recording";
    internal const string AtStartReason = "Already at the start of the recording.";
    internal const string AtEndReason = "Already at the end of the recording.";
    internal const string NoEventsReason = "Nothing to replay: no events are recorded yet.";
    internal const string BrowsingTasksReason = "Nothing to replay in the task list. Choose Activity to replay the recording.";
    internal const string FollowingLiveReason = "Following live work. Move the clock or choose a History moment to replay.";
    private const string OtherViewReason = "Replay works in the Workspace and Timeline views.";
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
    private Button _replayStart = null!, _replayEnd = null!;
    private ReplayDocument? _playingReplay;
    private ReplayView? _transportView;
    private int _replayStartPosition, _replayPosition;
    private long _replayStartedAt, _replayNavigationVersion;

    private bool CanPlayRecording => !_windowClosed && _controller.IsReplay && !BrowsingTasks && _controller.Document.Events.Count > 0 &&
        _controller.View is ReplayView.Workspace or ReplayView.Timeline;

    /// <summary>The controls stay in place in the views that replay; elsewhere the strip leaves.</summary>
    private bool ReplayTransportShown => !_windowClosed && _controller.View is ReplayView.Workspace or ReplayView.Timeline;
    private bool AtReplayStart => _controller.Scene.Seq <= 0;
    private bool AtReplayEnd => _controller.Scene.Seq >= _controller.Document.LastSequence;

    /// <summary>Why nothing can be replayed now, in plain words; null when the recording can play.</summary>
    internal string? ReplayUnavailableReason =>
        _controller.View is not (ReplayView.Workspace or ReplayView.Timeline) ? OtherViewReason
        : _controller.Document.Events.Count == 0 ? NoEventsReason
        : BrowsingTasks ? BrowsingTasksReason
        : !_controller.IsReplay ? FollowingLiveReason
        : _windowClosed ? OtherViewReason
        : null;

    private Control BuildReplayTransport(Action<bool> reserveSpace)
    {
        _replayStart = ReplayJumpButton("ReplayStart", GoToStartLabel, "M 3,3 H 5 V 13 H 3 Z M 13,3 L 6,8 L 13,13 Z", false);
        _replayEnd = ReplayJumpButton("ReplayEnd", GoToEndLabel, "M 11,3 H 13 V 13 H 11 Z M 3,3 L 10,8 L 3,13 Z", true);
        _playPause.Content = _playPauseIcon;
        _playPauseIcon.Data = PlayGlyph;
        PrepareTransportButton(_playPause, PlayLabel);
        _playPause.Click += (_, _) => ToggleReplayPlayback();
        _replayTimer.Tick += (_, _) => AdvanceReplayPlayback(Stopwatch.GetElapsedTime(_replayStartedAt));
        var glow = new Border
        {
            Name = "ReplayEntranceGlow", IsVisible = false, IsHitTestVisible = false, Opacity = 0,
            Background = Night.Panel, Margin = new Thickness(-2, -1),
            CornerRadius = new CornerRadius(7), BoxShadow = BoxShadows.Parse("0 0 7 1 #AAC3C2B7")
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        buttons.Children.Add(_replayStart);
        buttons.Children.Add(_playPause);
        buttons.Children.Add(_replayEnd);
        _replayTransport.Children.Add(glow);
        _replayTransport.Children.Add(buttons);
        _surfaceTransitions.Add(_replayTransport, new SurfaceTransition(_replayTransport, reserveSpace, glow));
        return _replayTransport;
    }

    private Button ReplayJumpButton(string name, string label, string glyph, bool end)
    {
        var button = ActionButton(label, () =>
        {
            if (!CanPlayRecording || (end ? AtReplayEnd : AtReplayStart)) return;
            StopReplayPlayback();
            _controller.Seek(end ? _controller.Document.LastSequence : 0);
        });
        button.Name = name;
        button.Width = 28;
        button.MinHeight = ReplayButtonHeight;
        button.Padding = new Thickness(3, 1);
        button.Content = new PathIcon { Width = ReplayIconSize, Height = ReplayIconSize, Data = Geometry.Parse(glyph) };
        PrepareTransportButton(button, label);
        return button;
    }

    private static void PrepareTransportButton(Button button, string label)
    {
        // A greyed control still explains itself on hover.
        ToolTip.SetShowOnDisabled(button, true);
        SetTransportButton(button, label, null);
    }

    private static void SetTransportButton(Button button, string label, string? unavailable)
    {
        button.IsEnabled = unavailable is null;
        AutomationProperties.SetName(button, label);
        AutomationProperties.SetHelpText(button, unavailable);
        ToolTip.SetTip(button, unavailable is null ? label : label + "\n" + unavailable);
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
        SetSurfaceVisible(_replayTransport, ReplayTransportShown);
        // The strip stays in place; when nothing can be replayed its controls are greyed, not hidden.
        _replayTransport.IsEnabled = ReplayTransportShown && available;
        if (enteringTimeline && _windowOpened && !_canvas.ReducedMotion) _surfaceTransitions[_replayTransport].AnimateOpen();
        var unavailable = ReplayUnavailableReason;
        var focused = new[] { _replayStart, _playPause, _replayEnd }.FirstOrDefault(button => button.IsFocused);
        SetTransportButton(_replayStart, GoToStartLabel, unavailable ?? (AtReplayStart ? AtStartReason : null));
        SetTransportButton(_replayEnd, GoToEndLabel, unavailable ?? (AtReplayEnd ? AtEndReason : null));
        var playing = _playingReplay is not null;
        _playPauseIcon.Data = playing ? PauseGlyph : PlayGlyph;
        SetTransportButton(_playPause, playing ? PauseLabel : PlayLabel, unavailable);
        // A control that greys out under the keyboard hands focus to Play, or to the current view.
        if (focused is not null && !(focused.IsEnabled && _replayTransport.IsEnabled))
        {
            if (_playPause.IsEnabled && _replayTransport.IsEnabled) _playPause.Focus(NavigationMethod.Tab);
            else if (_replayTransport.IsVisible) _views[_controller.View].Focus(NavigationMethod.Tab);
        }
    }

    private void StopReplayPlayback()
    {
        _playingReplay = null;
        _replayTimer.Stop();
    }
}
