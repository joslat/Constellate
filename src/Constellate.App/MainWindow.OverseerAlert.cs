using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

/// <summary>
/// No limit on the Overseer's messages (the owner, 8 December, after the final take: "no limit on messages. and if a lot are
/// needed we can raise an alert with the user"). Under "Keep going", a Continue or the workspace permission the Overseer keeps a
/// session going while steps get ticked. It stops sending to that session and asks the owner when <see cref="NoProgressFollowUps"/>
/// follow-ups in a row brought no new tick in PLAN.md, and when it has sent the most follow-ups the ledger records under one
/// permission (<see cref="OverseerPlanFollowUp.MaxCap"/>). It says so in the session's Conversation and under the header, with
/// Continue, the owner's click, which gives the session a new permission as Keep going does, and Take over, which leaves the next
/// message to the owner. The run log has the stop, with its reason, and the alert. Nothing here sends a word of its own.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>Follow-ups in a row with no new tick in PLAN.md, after which the Overseer stops and asks.</summary>
    internal const int NoProgressFollowUps = 3;
    internal const string NoProgress = "no progress";
    internal const string ManyFollowUps = "many follow-ups";
    /// <summary>
    /// The session's file recording stopped (issue 2, 11 December 2026): its PLAN.md as recorded may be older than the one on
    /// disk, so the Overseer cannot see the plan and does not send. Continue cannot change that; Take over can.
    /// </summary>
    internal const string CaptureStopped = "file recording stopped";
    internal const string CaptureStoppedText = "The Overseer stopped: file recording stopped for this session, so it can't see the plan.";

    /// <summary>
    /// What an Overseer permission does when it asks, in the window's words, for the follow-ups it carries before it asks: a
    /// grant shown says its own (one recorded before 8 December carries five), a permission not yet given the window's.
    /// </summary>
    private static string AsksYou(int followUps) => "It stops and asks you, with Continue or Take over, when " + NoProgressFollowUps +
        " follow-ups in a row bring no new tick in PLAN.md, and after every " + followUps + " follow-ups.";

    /// <summary>
    /// The follow-ups a new permission carries before the Overseer asks the owner to continue: the most the ledger records under
    /// one permission (its contract admits a cap of 1 to 10). Tests make it smaller.
    /// </summary>
    internal int OverseerFollowUpsBeforeAsking { get; set; } = OverseerPlanFollowUp.MaxCap;

    /// <summary>One stop that asks the owner: which session, why, and whether it is still shown under the header and in the chat
    /// (Take over hides it there; the Inspector keeps Continue while the session stays at that stop).</summary>
    private sealed class OverseerAlert(string session, string reason, string text)
    {
        internal string Session { get; } = session;
        internal string Reason { get; } = reason;
        internal string Text { get; } = text;
        internal bool Shown { get; set; } = true;
    }

    private readonly Dictionary<string, OverseerAlert> _overseerAlerts = new(StringComparer.Ordinal);
    private readonly TextBlock _overseerAlertText = new() { Name = "OverseerAlertLine", FontSize = 11, Foreground = Night.Amber,
        VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly Button _overseerAlertContinue = new() { Name = "OverseerAlertContinue", Content = "Continue", FontSize = 11, Padding = new Thickness(8,2), MinHeight = 24 };
    private readonly Button _overseerAlertTakeOver = new() { Name = "OverseerAlertTakeOver", Content = "Take over", FontSize = 11, Padding = new Thickness(8,2), MinHeight = 24 };
    private readonly StackPanel _overseerAlertRow = new() { Name = "OverseerAlertRow", Orientation = Orientation.Horizontal, Spacing = 6, IsVisible = false };
    // The line under the header that says a session's file recording stopped (issue 2), with or without the Overseer.
    private readonly TextBlock _captureStoppedLine = new() { Name = "CaptureStoppedLine", FontSize = 11, Foreground = Night.Amber,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TextBlock _conversationAlertText = new() { Name = "ConversationOverseerAlert", FontSize = 12, Foreground = Night.Amber, TextWrapping = TextWrapping.Wrap };
    private readonly Button _conversationAlertContinue = new() { Name = "ConversationOverseerContinue", Content = "Continue" };
    private readonly Button _conversationAlertTakeOver = new() { Name = "ConversationOverseerTakeOver", Content = "Take over" };
    private readonly StackPanel _conversationAlertRow = new() { Name = "ConversationOverseerAlertRow", Spacing = 6, IsVisible = false };
    private string? _overseerAlertSession;

    private void BuildOverseerAlert(StackPanel header)
    {
        _overseerAlertRow.Children.Add(_overseerAlertText);
        _overseerAlertRow.Children.Add(_overseerAlertContinue);
        _overseerAlertRow.Children.Add(_overseerAlertTakeOver);
        AutomationProperties.SetName(_overseerAlertContinue, "Continue: let the Overseer keep this session going");
        AutomationProperties.SetName(_overseerAlertTakeOver, "Take over: write the next message yourself");
        _overseerAlertContinue.Click += (_, _) => { if (_overseerAlertSession is { } id) ContinueOverseer(id); };
        _overseerAlertTakeOver.Click += (_, _) => { if (_overseerAlertSession is { } id) TakeOverFromOverseer(id); };
        header.Children.Add(_overseerAlertRow);
        header.Children.Add(_captureStoppedLine);
    }

    /// <summary>What the window says when a session's file recording stopped, with its name, the time and why (issue 2).</summary>
    internal static string CaptureStoppedLine(string? name, ClaudeFileCaptureStop stop) =>
        "File recording stopped for " + (name ?? "a session") + " at " + ReplayTime.Format(stop.At, seconds: true) + ": " + stop.Why +
        ". Files written after this are not in the ledger.";

    /// <summary>A stop the ledger holds: said of the process that was running then, since a resumed chat records its files again.</summary>
    internal static string RecordedCaptureStopLine(ClaudeFileCaptureStop stop) =>
        "File recording stopped at " + ReplayTime.Format(stop.At, seconds: true) + ": " + stop.Why +
        ". Files the process wrote after this are not in the ledger.";

    /// <summary>The alert above the message box of the Conversation, for the session it shows.</summary>
    private StackPanel BuildConversationAlert()
    {
        _conversationAlertContinue.Click += (_, _) => { if (_conversationSession is { } id) ContinueOverseer(id); };
        _conversationAlertTakeOver.Click += (_, _) => { if (_conversationSession is { } id) TakeOverFromOverseer(id); };
        _conversationAlertRow.Children.Add(_conversationAlertText);
        _conversationAlertRow.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6,
            Children = { _conversationAlertContinue, _conversationAlertTakeOver } });
        return _conversationAlertRow;
    }

    /// <summary>
    /// Why the Overseer stops at this stop and asks the owner, or null when it may send: <see cref="NoProgressFollowUps"/>
    /// follow-ups under this permission since the latest tick in PLAN.md, or the follow-ups it carries are used.
    /// </summary>
    private (string Reason, string Text)? OverseerHold(string session, Guid permission, WorkPlan plan, int sent, int cap)
    {
        // Never "no step was ticked" when the ticks could not be seen (issue 2).
        if (_workspace?.FileCaptureStopped(session) is not null) return (CaptureStopped, CaptureStoppedText);
        var withoutTick = FollowUpsWithoutTick(session, permission, plan);
        if (withoutTick >= NoProgressFollowUps)
            return (NoProgress, "The Overseer sent " + withoutTick + " follow-ups and no step was ticked, so it stopped.");
        return sent >= cap
            ? (ManyFollowUps, "The Overseer sent " + sent + (sent == 1 ? " follow-up" : " follow-ups") + " and steps remain, so it stopped to ask you.")
            : null;
    }

    /// <summary>
    /// The follow-ups the Overseer sent this session by itself under one permission after the latest tick in PLAN.md: the
    /// recorded version from which a ticked step has stood ticked (WorkPlan). A tick is what a session wrote; it is not checked.
    /// </summary>
    private int FollowUpsWithoutTick(string session, Guid permission, WorkPlan plan)
    {
        var tick = plan.Steps.Where(step => step.TickedIn is not null).Select(step => step.TickedIn!.ObservationSequence).DefaultIfEmpty(0).Max();
        return _controller.Scene.SessionCommands.Values.Count(command => command.Session == session &&
            command.OverseerPlan?.Permission == permission && command.Sequence > tick);
    }

    private void RaiseOverseerAlert(string session, (string Reason, string Text) hold, string permission, int sent, int cap)
    {
        _overseerAlerts[session] = new(session, hold.Reason, hold.Text);
        LogOverseerStop(session, hold.Reason, permission, sent, cap);
        RunLog.Info("overseer", "alert", "The Overseer stopped and asks you to continue or take over.", ("session", session),
            ("reason", hold.Reason), ("sent", sent), ("withoutTick", hold.Reason == NoProgress ? NoProgressFollowUps : (int?)null));
    }

    /// <summary>
    /// Continue, the owner's click: a new permission for this one session, as "Keep going" is, with its own count. Its messages
    /// carry it, as standing messages sent on the owner's behalf; the run log records the click. The Overseer answers the stop it
    /// asked at.
    /// </summary>
    private void ContinueOverseer(string session)
    {
        if (_windowClosed || !_overseerAlerts.Remove(session) || !_controller.Scene.Sessions.ContainsKey(session)) return;
        _overseerPlanGrant = new(session, OverseerFollowUpsBeforeAsking);
        _overseerPlanNotice = null;
        RunLog.Info("overseer", "continue", "You let the Overseer continue with a session.", ("session", session),
            ("permission", "continue"));
        Refresh(this, EventArgs.Empty);
    }

    /// <summary>Take over: the alert leaves the header and the chat, the session's chat opens at its message box, and the
    /// Overseer stays stopped for this session; Continue stays in its Inspector.</summary>
    private void TakeOverFromOverseer(string session)
    {
        if (_windowClosed || !_overseerAlerts.TryGetValue(session, out var alert)) return;
        alert.Shown = false;
        RunLog.Info("overseer", "take-over", "You took the session over from the Overseer.", ("session", session));
        if (_controller.Scene.Sessions.TryGetValue(session, out var node))
        {
            if (_controller.Tab != InspectorTab.Conversation || _conversationSession != session) OpenConversation(node);
            else Refresh(this, EventArgs.Empty);
            _conversationInput.Focus(NavigationMethod.Tab);
        }
        else Refresh(this, EventArgs.Empty);
    }

    /// <summary>The line under the header: the latest alert still shown, for a live workspace this window owns.</summary>
    private void RefreshOverseerAlert()
    {
        var scene = _controller.Scene;
        // A session that ended asks nothing more.
        foreach (var gone in _overseerAlerts.Keys.Where(id => scene.Sessions.GetValueOrDefault(id)?.Ended is not null).ToArray())
            _overseerAlerts.Remove(gone);
        var live = _workspace is not null && !_controller.IsReplay && !BrowsingArchive;
        var shown = live ? _overseerAlerts.Values.LastOrDefault(alert => alert.Shown && scene.Sessions.ContainsKey(alert.Session)) : null;
        _overseerAlertSession = shown?.Session;
        _overseerAlertRow.IsVisible = shown is not null;
        _overseerAlertContinue.IsVisible = shown?.Reason != CaptureStopped;
        // The newest stopped recording of a session still open in this live workspace.
        var stopped = live ? scene.Sessions.Values.Where(item => item.Ended is null)
            .Select(item => (Session: item, Stop: _workspace!.FileCaptureStopped(item.Id))).Where(item => item.Stop is not null)
            .OrderBy(item => item.Stop!.At).LastOrDefault() : default;
        _captureStoppedLine.IsVisible = stopped.Stop is not null;
        if (stopped.Stop is not null) _captureStoppedLine.Text = CaptureStoppedLine(stopped.Session.Name, stopped.Stop);
        if (shown is not null)
            _overseerAlertText.Text = (scene.Sessions[shown.Session].Name ?? "A session") + ": " + shown.Text;
        var enabled = _sessionCommandAction.IsCompleted;
        _overseerAlertContinue.IsEnabled = enabled;
        var chat = live && _conversationSession is { } id && _overseerAlerts.GetValueOrDefault(id) is { Shown: true } here ? here : null;
        _conversationAlertRow.IsVisible = chat is not null;
        _conversationAlertContinue.IsVisible = chat?.Reason != CaptureStopped;
        if (chat is not null) _conversationAlertText.Text = chat.Text;
        _conversationAlertContinue.IsEnabled = enabled;
    }
}
