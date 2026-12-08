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
    /// <summary>Why Go to end is greyed while following live work.</summary>
    internal const string FollowingLiveReason = "Following live work: this is already the latest moment.";
    /// <summary>Why Latest is greyed in a recording or a borrowed ledger already at its last recorded moment.</summary>
    internal const string AtLatestReason = "Already at the latest recorded moment.";
    /// <summary>Why the microphone beside Approve is greyed: this version has no dictation.</summary>
    internal const string DictationUnavailable = "Not available in this version: type your sentence.";
    /// <summary>What Go to start and Play do from live work: they are the way into replay, as moving the clock is.</summary>
    internal const string LeaveLiveStartHint = "Leaves live work and shows the run from its first recorded moment. Live returns to it.";
    internal const string LeaveLivePlayHint = "Leaves live work and plays the run from its first recorded moment. Live returns to it.";
    private const string OtherViewReason = "Replay works in the Workspace and Timeline views.";

    /// <summary>
    /// The playback pace (7 December walkthrough: 138 recorded steps went by in under 5 seconds). A full play of a recording
    /// gives each recorded step <see cref="ReplayStepPace"/>, and lasts at least <see cref="ShortestReplay"/> and at most
    /// <see cref="LongestReplay"/>, whatever the run's length: the 21 steps of the checkpoint story take 15 seconds, a run of
    /// 138 steps 40. Each step keeps the clock-step motion; with Less motion the steps come at the same pace, without it.
    /// </summary>
    internal static readonly TimeSpan ReplayStepPace = TimeSpan.FromMilliseconds(300);
    internal static readonly TimeSpan ShortestReplay = TimeSpan.FromSeconds(15), LongestReplay = TimeSpan.FromSeconds(40);

    /// <summary>How long a full play of a recording of this many steps lasts.</summary>
    internal static TimeSpan ReplayPlaybackDuration(int steps) =>
        TimeSpan.FromTicks(Math.Clamp(ReplayStepPace.Ticks * Math.Max(steps, 1), ShortestReplay.Ticks, LongestReplay.Ticks));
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

    /// <summary>The recording can be replayed here: from history, or from live work, which Go to start and Play leave.</summary>
    private bool CanPlayRecording => !_windowClosed && !BrowsingTasks && _controller.Document.Events.Count > 0 &&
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
        var button = ActionButton(label, () => GoToReplayEdge(end));
        button.Name = name;
        button.Width = 28;
        button.MinHeight = ReplayButtonHeight;
        button.Padding = new Thickness(3, 1);
        button.Content = new PathIcon { Width = ReplayIconSize, Height = ReplayIconSize, Data = Geometry.Parse(glyph) };
        PrepareTransportButton(button, label);
        return button;
    }

    /// <summary>Following live, Go to end has nowhere to go; Go to start leaves live work for the first recorded moment, as moving
    /// the clock there does.</summary>
    private void GoToReplayEdge(bool end)
    {
        if (!CanPlayRecording || (end ? AtReplayEnd || !_controller.IsReplay : AtReplayStart)) return;
        StopReplayPlayback();
        _controller.Seek(end ? _controller.Document.LastSequence : 0);
    }

    /// <summary>The keys each control names in its tooltip (7 December): Space plays or pauses and Home goes to the start, in
    /// replay only; End goes to Latest or Live, or to the end of a recording.</summary>
    internal const string PlayKey = "Space", StartKey = "Home", EndKey = "End";

    /// <summary>How the tooltips of Play and Go to start name their keys: those keys act in replay only.</summary>
    internal const string InReplay = " in replay";

    /// <summary>
    /// Space, Home and End in the window, with no modifier and the focus outside a text box: in replay, Space plays or pauses
    /// and Home goes to the start; while the window follows live work they do nothing, so a stray key does not leave live work
    /// (the buttons still do, as moving the clock does). End returns to Latest or Live in a connected window, or goes to the end
    /// of a recording. True when the key was one of them and did something.
    /// </summary>
    private bool ReplayKey(KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Space or Key.Home or Key.End) ||
            FocusManager?.GetFocusedElement() is TextBox) return false;
        switch (e.Key)
        {
            case Key.Space when CanPlayRecording && _controller.IsReplay: ToggleReplayPlayback(); break;
            case Key.Home when CanPlayRecording && _controller.IsReplay && !AtReplayStart: GoToReplayEdge(end: false); break;
            // As the Latest or Live button does, and only when it can.
            case Key.End when _liveButton.IsVisible && _liveButton.IsEnabled: StopReplayPlayback(); ReturnToLatest(); break;
            default: return false;
        }
        e.Handled = true;
        return true;
    }

    private static void PrepareTransportButton(Button button, string label)
    {
        // A greyed control still explains itself on hover.
        ToolTip.SetShowOnDisabled(button, true);
        SetTransportButton(button, label, null);
    }

    /// <summary>A greyed control says why; an available one may say what it does (<paramref name="hint"/>). The tooltip names
    /// its key (<paramref name="key"/>).</summary>
    private static void SetTransportButton(Button button, string label, string? unavailable, string? hint = null, string? key = null)
    {
        button.IsEnabled = unavailable is null;
        var help = unavailable ?? hint;
        AutomationProperties.SetName(button, label);
        AutomationProperties.SetHelpText(button, help);
        var title = key is null ? label : label + " (" + key + ")";
        ToolTip.SetTip(button, help is null ? title : title + "\n" + help);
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
            // From live work, or at the end, the run plays from its first recorded moment; leaving live as moving the clock does.
            if (!_controller.IsReplay || _controller.Scene.Seq == _controller.Document.LastSequence) _controller.Seek(0);
            _playingReplay = _controller.Document;
            _replayStartPosition = _replayPosition = _playingReplay.Events.TakeWhile(item => item.Seq <= _controller.Scene.Seq).Count();
            _replayNavigationVersion = _controller.NavigationVersion;
            _replayStartedAt = Stopwatch.GetTimestamp();
            _replayTimer.Start();
        }
        RefreshReplayTransport();
    }

    // Tests drive playback with AdvanceReplayPlayback. On a slow machine the real 60 ms timer, started by Play, could move
    // the position first and race them (a GitHub macOS run saw step 10 where 9 was expected); tests hold it.
    internal void HoldReplayTimerForTests() => _replayTimer.Stop();

    internal void AdvanceReplayPlayback(TimeSpan elapsed)
    {
        if (_playingReplay is not { } document) return;
        RefreshReplayTransport();
        if (_playingReplay is null) return;
        // Event position rather than sequence distance keeps sparse recordings at the same replay speed.
        var advanced = Math.Floor(elapsed / ReplayPlaybackDuration(document.Events.Count) * document.Events.Count);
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
        var live = !_controller.IsReplay;
        var focused = new[] { _replayStart, _playPause, _replayEnd }.FirstOrDefault(button => button.IsFocused);
        SetTransportButton(_replayStart, GoToStartLabel, unavailable ?? (AtReplayStart ? AtStartReason : null), live ? LeaveLiveStartHint : null,
            StartKey + InReplay);
        // End returns to Latest or Live in a connected window; in a recording it goes to the end, and this button says so.
        SetTransportButton(_replayEnd, GoToEndLabel, unavailable ?? (live ? FollowingLiveReason : AtReplayEnd ? AtEndReason : null),
            key: _controller.IsConnected ? null : EndKey);
        var playing = _playingReplay is not null;
        _playPauseIcon.Data = playing ? PauseGlyph : PlayGlyph;
        SetTransportButton(_playPause, playing ? PauseLabel : PlayLabel, unavailable, live ? LeaveLivePlayHint : null, PlayKey + InReplay);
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

    /// <summary>The clock slider's least width, beside the Live button and the story buttons.</summary>
    internal const double MinScrubberWidth = 200;
    private Grid _clockRow = null!;
    private StackPanel _momentsPanel = null!;
    private readonly List<(Button Button, TextBlock Text, string Label, string Number)> _storyMoments = [];
    private readonly Dictionary<Button, double> _storyMomentWidths = [];

    /// <summary>
    /// The story buttons show only where <see cref="StoryMomentsShown"/>; hidden, the slider takes their room. Shown in a row
    /// too short for their names beside a slider of <see cref="MinScrubberWidth"/>, they keep their step numbers only ("1",
    /// "2", "3"); the full names stay their accessible names and lead their tooltips.
    /// </summary>
    private void FitStoryMoments()
    {
        if (_storyMoments.Count == 0) return;
        var shown = StoryMomentsShown;
        var compact = false;
        if (shown && _clockRow.Bounds.Width > 0)
        {
            // Each button's width with its full name, measured once while it shows it.
            foreach (var moment in _storyMoments)
                if (moment.Button.IsVisible && moment.Text.Text == moment.Label && moment.Button.DesiredSize.Width > 0)
                    _storyMomentWidths[moment.Button] = moment.Button.DesiredSize.Width;
            if (_storyMoments.All(moment => _storyMomentWidths.ContainsKey(moment.Button)))
            {
                var named = _storyMoments.Sum(moment => _storyMomentWidths[moment.Button] + _momentsPanel.Spacing) +
                    (_liveButton.IsVisible ? _liveButton.DesiredSize.Width : -_momentsPanel.Spacing);
                compact = _clockRow.Bounds.Width - _clock.Width - _clockRow.ColumnSpacing * 2 - named < MinScrubberWidth;
            }
        }
        foreach (var moment in _storyMoments)
        {
            if (moment.Button.IsVisible != shown) moment.Button.IsVisible = shown;
            var text = compact ? moment.Number : moment.Label;
            if (moment.Text.Text != text) moment.Text.Text = text;
        }
    }
}
