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
    private static readonly TimeSpan ReplayDuration = TimeSpan.FromSeconds(4);
    private static readonly Geometry PlayGlyph = Geometry.Parse("M 4,2 L 13,8 L 4,14 Z");
    private static readonly Geometry PauseGlyph = Geometry.Parse("M 4,3 H 7 V 13 H 4 Z M 9,3 H 12 V 13 H 9 Z");
    private readonly DispatcherTimer _replayTimer = new() { Interval = TimeSpan.FromMilliseconds(60) };
    private readonly StackPanel _replayTransport = new()
    {
        Name = "ReplayTransport", IsVisible = false, Orientation = Orientation.Horizontal,
        HorizontalAlignment = HorizontalAlignment.Center, Spacing = 4
    };
    private readonly Button _playPause = new() { Name = "ReplayPlayPause", Width = 44, MinHeight = 28, Padding = new Thickness(4, 1) };
    private readonly PathIcon _playPauseIcon = new() { Width = 13, Height = 13 };
    private ReplayDocument? _playingReplay;
    private int _replayStartPosition, _replayPosition;
    private long _replayStartedAt, _replayNavigationVersion;

    private bool CanPlayRecording => !_windowClosed && !_controller.IsConnected && _controller.Document.Events.Count > 0 &&
        _controller.View is ReplayView.Workspace or ReplayView.Timeline;

    private Control BuildReplayTransport()
    {
        var start = ReplayJumpButton("ReplayStart", "Go to start", "M 3,3 H 5 V 13 H 3 Z M 13,3 L 6,8 L 13,13 Z", false);
        var end = ReplayJumpButton("ReplayEnd", "Go to end", "M 11,3 H 13 V 13 H 11 Z M 3,3 L 10,8 L 3,13 Z", true);
        _playPause.Content = _playPauseIcon;
        _playPause.Click += (_, _) => ToggleReplayPlayback();
        _replayTimer.Tick += (_, _) => AdvanceReplayPlayback(Stopwatch.GetElapsedTime(_replayStartedAt));
        _replayTransport.Children.Add(start);
        _replayTransport.Children.Add(_playPause);
        _replayTransport.Children.Add(end);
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
        button.Width = 36;
        button.MinHeight = 28;
        button.Padding = new Thickness(4, 1);
        button.Content = new PathIcon { Width = 13, Height = 13, Data = Geometry.Parse(glyph) };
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
        var moveFocus = !available && _replayTransport.IsKeyboardFocusWithin;
        _replayTransport.IsVisible = available;
        if (moveFocus) _views[_controller.View].Focus(NavigationMethod.Tab);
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
