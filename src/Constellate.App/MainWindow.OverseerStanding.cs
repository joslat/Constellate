using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>
/// The Overseer's standing permission in this workspace (7 December 2026; docs/design/overseer-permissions.md, permission 1 at
/// the workspace and general levels). Given in Settings or on the Overseer card, and by the general setting once when a
/// workspace opens, it is recorded in the workspace's ledger. While it is in force, a line under the header says so with Take
/// back beside it, and when a session Constellate started stops with plan steps open, the Overseer sends its draft by itself,
/// under the same stop rules as "Keep going": a failed or interrupted turn, every step ticked, the owner taking it back. There is
/// no limit on messages (8 December); it stops and asks the owner, with Continue and Take over, when follow-ups bring no new tick
/// or the grant's follow-ups for a session are used (MainWindow.OverseerAlert.cs).
/// The owner's narrower word wins: "Stop for this session", or revoking "Keep going" for a session, keeps one session stopped.
/// It asks; it approves nothing.
/// </summary>
public sealed partial class MainWindow
{
    private const string WorkspacePermission = "Let the Overseer keep sessions going in this workspace";

    /// <summary>One session under the workspace grant: the permission its messages carry, the stop answered last, and why the
    /// Overseer stopped sending to it by itself, or what it did not send at the last stop.</summary>
    private sealed class WorkspaceRun(Guid permission)
    {
        internal Guid Permission { get; } = permission;
        internal string? AnsweredStop { get; set; }
        internal string? Ended { get; set; }
        internal string? Notice { get; set; }
    }

    private readonly Dictionary<(string Session, string Grant), WorkspaceRun> _workspaceRuns = [];
    private readonly TextBlock _overseerStandingText = new() { Name = "OverseerStandingLine", FontSize = 11, Foreground = Night.Text,
        VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly Button _overseerStandingTakeBack = new() { Name = "OverseerStandingTakeBack", Content = "Take back", FontSize = 11,
        Padding = new Thickness(8,2), MinHeight = 24 };
    private readonly StackPanel _overseerStandingRow = new() { Name = "OverseerStandingRow", Orientation = Orientation.Horizontal, Spacing = 6, IsVisible = false };
    private readonly StackPanel _settingsWorkspace = new() { Name = "SettingsOverseerWorkspace", Spacing = 6, Margin = new Thickness(0,4,0,8) };
    private StackPanel _header = null!;
    private Task _overseerPermissionAction = Task.CompletedTask;
    private string? _overseerPermissionNotice;

    private void BuildOverseerStanding(StackPanel header)
    {
        _overseerStandingRow.Children.Add(_overseerStandingText);
        _overseerStandingRow.Children.Add(_overseerStandingTakeBack);
        Avalonia.Automation.AutomationProperties.SetName(_overseerStandingTakeBack, "Take back the Overseer's permission in this workspace");
        _overseerStandingTakeBack.Click += (_, _) => ChangeOverseerPermission(workspace => workspace.TakeBackOverseerPermissionAsync(_windowLifetime.Token));
        header.Children.Add(_overseerStandingRow);
    }

    /// <summary>The workspace grant in force, as the ledger holds it now, for a live workspace this window owns.</summary>
    private OverseerPermissionFact? WorkspaceGrantInForce() =>
        _workspace is not null && !_controller.IsReplay && !BrowsingArchive ? _controller.Scene.OverseerWorkspaceGrant : null;

    private static string Origin(OverseerPermissionFact grant) =>
        grant.Origin == OverseerPermissionEvent.General ? "from your general settings" : "given here";

    private static int CapOf(OverseerPermissionFact grant) => grant.Cap ?? OverseerPermissionEvent.DefaultCap;

    /// <summary>The line under the header and the section in Settings, as the ledger and the settings say now.</summary>
    private void RefreshOverseerStanding()
    {
        var grant = WorkspaceGrantInForce();
        _overseerStandingRow.IsVisible = grant is not null;
        if (grant is not null)
        {
            _overseerStandingText.Text = "Overseer · keeps sessions going in this workspace · " + Origin(grant) + " ·";
            ToolTip.SetTip(_overseerStandingRow, "Follow-ups to each session Constellate starts here, sent when it stops with plan steps open, " +
                "with no limit on messages. " + AsksYou(CapOf(grant)) + " Recorded in this workspace's ledger at " + ReplayTime.Format(grant.At, seconds: true) +
                ". Only you can give or take it back.");
            _overseerStandingTakeBack.IsEnabled = _overseerPermissionAction.IsCompleted;
        }
        RenderSettingsWorkspace();
    }

    /// <summary>"In this workspace", under The Overseer in Settings: the permission recorded here, and the one act that changes it.</summary>
    private Control? SettingsWorkspaceSection()
    {
        RenderSettingsWorkspace();
        return _settingsWorkspace;
    }

    private string? _settingsWorkspaceShown;

    private void RenderSettingsWorkspace()
    {
        // Rebuilt only when what it shows changed, so a refresh of the ledger keeps the keyboard focus where it is.
        var shown = string.Join('|', _workspace?.SupportsBriefs, _controller.IsReplay, BrowsingArchive, _controller.FeedAvailable,
            _controller.Scene.LatestOverseerPermission?.Source, _overseerPermissionAction.IsCompleted, _overseerPermissionNotice,
            OverseerFollowUpsBeforeAsking);
        if (shown == _settingsWorkspaceShown) return;
        _settingsWorkspaceShown = shown;
        _settingsWorkspace.Children.Clear();
        _settingsWorkspace.Children.Add(new TextBlock { Text = "In this workspace", FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = Night.Text });
        if (_workspace is not { SupportsBriefs: true } || _controller.IsReplay || BrowsingArchive || !_controller.FeedAvailable)
        {
            _settingsWorkspace.Children.Add(Note(_workspace is { SupportsBriefs: true }
                ? "Return to the live workspace to give or take back the Overseer's permission here."
                : "Open a workspace where you start Claude Code sessions to give the Overseer a permission there.", "SettingsOverseerWorkspaceState"));
            return;
        }
        var scene = _controller.Scene;
        var latest = scene.LatestOverseerPermission;
        var grant = scene.OverseerWorkspaceGrant;
        _settingsWorkspace.Children.Add(Note(grant is not null
            ? "In force · " + Origin(grant) + " · no limit on messages · since " + ReplayTime.Format(grant.At, seconds: true)
            : latest is not null ? "Taken back here at " + ReplayTime.Format(latest.At, seconds: true) + ". Your general setting is not applied here again."
            : "Not given here. The Overseer sends only when you press Send or Keep going.", "SettingsOverseerWorkspaceState"));
        var action = grant is null
            ? ActionButton(WorkspacePermission, () => ChangeOverseerPermission(workspace =>
                workspace.GiveOverseerPermissionAsync(OverseerFollowUpsBeforeAsking, _windowLifetime.Token)))
            : null;
        if (action is not null)
        {
            action.Name = "SettingsOverseerGive";
            action.IsEnabled = _overseerPermissionAction.IsCompleted;
            _settingsWorkspace.Children.Add(action);
        }
        // A grant recorded before 8 December keeps what it was given with: it asks you after every five follow-ups. Giving it
        // again records today's permission in its place, as your own act; the old one stands until you do.
        if (grant is not null && CapOf(grant) < OverseerFollowUpsBeforeAsking)
        {
            _settingsWorkspace.Children.Add(Note("This permission was given to ask you after every " + CapOf(grant) +
                " follow-ups. Give it again to be asked after every " + OverseerFollowUpsBeforeAsking + ".", "SettingsOverseerOlder", Night.Secondary));
            var again = ActionButton("Give it again", () => ChangeOverseerPermission(workspace =>
                workspace.GiveOverseerPermissionAsync(OverseerFollowUpsBeforeAsking, _windowLifetime.Token)));
            again.Name = "SettingsOverseerGiveAgain";
            again.IsEnabled = _overseerPermissionAction.IsCompleted;
            _settingsWorkspace.Children.Add(again);
        }
        if (grant is not null)
        {
            var takeBack = ActionButton("Take back", () => ChangeOverseerPermission(workspace => workspace.TakeBackOverseerPermissionAsync(_windowLifetime.Token)));
            takeBack.Name = "SettingsOverseerTakeBack";
            takeBack.IsEnabled = _overseerPermissionAction.IsCompleted;
            _settingsWorkspace.Children.Add(takeBack);
        }
        _settingsWorkspace.Children.Add(Note("When a session Constellate started stops with plan steps open, the Overseer sends its drafted " +
            "follow-up by itself, with no limit on messages, and stops after a failed or interrupted turn or when every step is ticked. " +
            AsksYou(grant is not null ? CapOf(grant) : OverseerFollowUpsBeforeAsking) + " It never approves a rule, never answers a permission prompt and never writes to a session Constellate did not " +
            "start. Recorded in this workspace's ledger; only you can change it.", null, Night.Secondary));
        if (_overseerPermissionNotice is { } notice) _settingsWorkspace.Children.Add(Note(notice, "SettingsOverseerNotice", Night.Amber));

        static TextBlock Note(string text, string? name, IBrush? brush = null) =>
            new() { Name = name, Text = text, FontSize = 11, Foreground = brush ?? Night.Text, TextWrapping = TextWrapping.Wrap };
    }

    /// <summary>Records one act of the owner on the permission, then shows what the ledger holds.</summary>
    private void ChangeOverseerPermission(Func<LiveWorkspaceSession, Task<OverseerPermissionStatus>> act)
    {
        if (_windowClosed || _workspace is not { } workspace || !_overseerPermissionAction.IsCompleted) return;
        Task<OverseerPermissionStatus> recording;
        try { recording = act(workspace); }
        catch (Exception error) when (error is InvalidOperationException or ObjectDisposedException or MindStoreException)
        {
            _overseerPermissionNotice = "The permission was not changed: the live workspace is not available.";
            Refresh(this, EventArgs.Empty);
            return;
        }
        _overseerPermissionNotice = null;
        _overseerPermissionAction = PresentOverseerPermissionAsync(recording);
        Refresh(this, EventArgs.Empty);
    }

    private async Task PresentOverseerPermissionAsync(Task<OverseerPermissionStatus> recording)
    {
        var status = OverseerPermissionStatus.Unconfirmed;
        try { status = await recording.ConfigureAwait(false); }
        catch (Exception error) when (error is not OutOfMemoryException) { /* What the ledger holds is shown as it is. */ }
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed) return;
            _overseerPermissionNotice = status switch
            {
                OverseerPermissionStatus.Refused => "The ledger did not take this change: the permission changed since it was shown. What it holds is shown above.",
                OverseerPermissionStatus.Unconfirmed => "The change is unconfirmed. What the ledger holds is shown above.",
                _ => null
            };
            Refresh(this, EventArgs.Empty);
        });
    }

    /// <summary>
    /// The owner's general setting, applied once when a live workspace opens: a grant "from your general settings" when this
    /// workspace has no permission fact of its own. The store keeps it to once, and never after a revocation here.
    /// </summary>
    private void ApplyGeneralOverseerPermission()
    {
        if (_workspace is not { SupportsBriefs: true } || !_settings.IsOn(SettingsCatalog.OverseerEveryWorkspace) ||
            _controller.Scene.LatestOverseerPermission is not null) return;
        var cap = OverseerFollowUpsBeforeAsking;
        ChangeOverseerPermission(workspace => workspace.ApplyGeneralOverseerPermissionAsync(cap, _windowLifetime.Token));
    }

    private WorkspaceRun RunFor(string session, string grant)
    {
        if (_workspaceRuns.TryGetValue((session, grant), out var run)) return run;
        // A session that already has messages under this grant keeps their permission, so the cap counts across a reopened window.
        var earlier = _controller.Scene.SessionCommands.Values.FirstOrDefault(command => command.Session == session && command.OverseerPlan?.Grant == grant);
        return _workspaceRuns[(session, grant)] = new(earlier?.OverseerPlan?.Permission ?? Guid.NewGuid());
    }

    private int SentUnderGrant(string session, string grant) =>
        _controller.Scene.SessionCommands.Values.Count(command => command.Session == session && command.OverseerPlan?.Grant == grant);

    /// <summary>
    /// One count per session (7 December): the messages the Overseer sent to this session by itself, under its own "Keep going"
    /// and under the workspace permission alike, as the ledger records them. The workspace permission counts them all against
    /// the follow-ups its grant carries, after which it stops and asks the owner (8 December; before, it stopped at its cap), so
    /// a session whose "Keep going" used them is not given a fresh count by it. A message the owner sent with Send is the owner's
    /// own and is not counted; and a "Keep going" or a Continue the owner gives for one session is the owner's own new word, with
    /// its own count (MainWindow.OverseerPlan.cs).
    /// </summary>
    private int SentByOverseer(string session) => _controller.Scene.OverseerSentByItself(session);

    /// <summary>
    /// Under the workspace grant, answers each new stop of a session Constellate started once, with no click: its draft is sent
    /// while steps are open. A failed or interrupted turn, every step ticked or a plan whose text is not available ends the run
    /// for that session, as "Keep going" ends; follow-ups that bring no new tick, or the grant's follow-ups used, end it with an
    /// alert that asks the owner to continue or take over (8 December); a plan written by a session Constellate did not start,
    /// no recorded plan or no draft sends nothing at that stop. A session the owner stopped, or one under a permission given in
    /// the window, is left to the owner's narrower word.
    /// </summary>
    private void AdvanceOverseerWorkspace()
    {
        if (_windowClosed || _workspace is not { } workspace || _controller.IsReplay || BrowsingArchive || !_sessionCommandAction.IsCompleted ||
            WorkspaceGrantInForce() is not { } grant) return;
        var scene = _controller.Scene;
        foreach (var session in scene.Sessions.Values)
        {
            if (_overseerPlanGrant?.Session == session.Id || scene.OverseerStopped(session.Id, grant.Source) ||
                !workspace.CanSendOverseerPlan(session) || PlanStop(session) is not { } stop) continue;
            var run = RunFor(session.Id, grant.Source);
            if (run.Ended is not null || stop.Id == run.AnsweredStop) continue;
            if (stop.Failure is not null)
            {
                run.AnsweredStop = stop.Id;
                run.Ended = "The Overseer stopped after a failed or interrupted turn. Nothing more is sent to this session by itself.";
                LogOverseerStop(session.Id, "failed or interrupted turn", "workspace");
                continue;
            }
            var (plan, reading) = CurrentPlan();
            if (reading) return;
            run.AnsweredStop = stop.Id;
            // The message's place under this permission, and the session's count under the one cap.
            var sent = SentUnderGrant(session.Id, grant.Source);
            var counted = SentByOverseer(session.Id);
            var cap = CapOf(grant);
            // Before the plan is read: with the session's file recording stopped, the recorded plan may be older (issue 2).
            if (_workspace?.FileCaptureStopped(session.Id) is not null)
            {
                run.Ended = CaptureStoppedText;
                RaiseOverseerAlert(session.Id, (CaptureStopped, CaptureStoppedText), "workspace", counted, cap);
                continue;
            }
            if (plan is null)
            {
                // No plan yet is not an end: a later turn may write one. A recorded plan that cannot be read leaves nothing to quote.
                if (WorkPlan.Versions(scene).Count == 0) run.Notice = "No PLAN.md is recorded. Nothing was sent at this stop.";
                else
                {
                    run.Ended = "The recorded plan's text is not available. The Overseer stopped; nothing more is sent to this session by itself.";
                    LogOverseerStop(session.Id, "plan text not available", "workspace");
                }
                continue;
            }
            if (plan.Open.Count == 0)
            {
                run.Ended = "Every step in PLAN.md is ticked. The Overseer stopped; nothing more is sent to this session by itself.";
                LogOverseerStop(session.Id, "every step ticked", "workspace", sent, cap);
                continue;
            }
            if (plan.WrittenOutside)
            {
                run.Notice = "The latest PLAN.md was written by a session Constellate did not start. The Overseer does not send it by itself; Send is yours.";
                continue;
            }
            // No limit on messages (8 December): the Overseer stops and asks you when follow-ups bring no new tick, or when the
            // follow-ups the grant carries for this session are used.
            if (OverseerHold(session.Id, run.Permission, plan, counted, cap) is { } hold)
            {
                run.Ended = hold.Text;
                RaiseOverseerAlert(session.Id, hold, "workspace", counted, cap);
                continue;
            }
            if (plan.Draft(scene, session.Id, run.Permission, standing: true, sent + 1, out var unavailable) is not { } draft)
            {
                run.Notice = (unavailable ?? "No draft.") + " Nothing was sent at this stop.";
                continue;
            }
            draft = draft with { Cap = cap, Grant = grant.Source };
            run.Notice = null;
            // Sending again under the grant answers what an earlier permission asked of you for this session.
            _overseerAlerts.Remove(session.Id);
            var source = grant.Source;
            Dispatcher.UIThread.Post(() =>
            {
                if (_windowClosed || run.Ended is not null || WorkspaceGrantInForce()?.Source != source ||
                    _controller.Scene.OverseerStopped(session.Id, source)) return;
                var sending = _sessionCommandAction.IsCompleted && workspace.CanSendOverseerPlan(session)
                    ? SubmitOwnedCommand(workspace, session, draft.Prompt, retry: false, plan: draft, keepChatFocus: true) : null;
                if (sending is null)
                {
                    // Your Start came first: the session's idle process was stopped for the new session (8 December).
                    var released = workspace.StoppedForAnother(session.Id);
                    LogOverseerStop(session.Id, released ? StoppedForAnotherReason : "next message could not be sent", "workspace");
                    EndWorkspaceRun(run, "The Overseer stopped: " + (released ? StoppedForAnotherWords : "the next message could not be sent."));
                    return;
                }
                // A message the ledger or the session did not take ends the run for this session. Nothing is sent again on a guess.
                _ = sending.ContinueWith(original =>
                {
                    if (!original.IsCompletedSuccessfully && !Volatile.Read(ref _windowClosed))
                    {
                        LogOverseerStop(session.Id, "last message not confirmed", "workspace");
                        Dispatcher.UIThread.Post(() => EndWorkspaceRun(run, "The Overseer stopped: the last message was not confirmed."));
                    }
                }, TaskScheduler.Default);
            });
            return;
        }
    }

    /// <summary>
    /// The owner revokes "Keep going" for one session. The narrowest word wins: while a workspace grant is in force, the
    /// revocation is also recorded as the owner's "Stop for this session" under it, so the grant does not take the session over
    /// with no click. The window holds the stop at once, before the ledger confirms it.
    /// </summary>
    private void RevokeOverseerPlan(SessionNode session)
    {
        if (_overseerPlanGrant?.Session == session.Id) LogOverseerStop(session.Id, "you revoked Keep going", "keep going");
        _overseerPlanGrant = null;
        if (WorkspaceGrantInForce() is { } grant && !_controller.Scene.OverseerStopped(session.Id, grant.Source))
        {
            RunFor(session.Id, grant.Source).Ended = StoppedForSession;
            LogOverseerStop(session.Id, "you stopped it for this session", "workspace");
            ChangeOverseerPermission(workspace => workspace.StopOverseerForSessionAsync(session.Id, _windowLifetime.Token));
        }
        Refresh(this, EventArgs.Empty);
    }

    /// <summary>The run log's line for an Overseer stop: the session, why, and the count when there is one. Never a message's words.</summary>
    private static void LogOverseerStop(string session, string reason, string permission, int? sent = null, int? cap = null) =>
        RunLog.Info("overseer", "stop", "The Overseer stopped sending to a session.", ("session", session), ("reason", reason),
            ("permission", permission), ("sent", sent), ("of", cap));

    private const string StoppedForSession = "You stopped the Overseer for this session. Your workspace permission still applies to the others.";

    private void EndWorkspaceRun(WorkspaceRun run, string notice)
    {
        if (_windowClosed) return;
        run.Ended = notice;
        Refresh(this, EventArgs.Empty);
    }

    /// <summary>
    /// The Overseer card's part under the workspace grant: how many messages this session was sent under it, why the Overseer
    /// stopped, and "Stop for this session"; or, when no grant is in force, the way to give one. True when the session is under
    /// the grant, so the card offers no per-session "Keep going".
    /// </summary>
    private bool RenderOverseerWorkspace(SessionNode session, bool offerGrant)
    {
        var scene = _controller.Scene;
        if (WorkspaceGrantInForce() is not { } grant)
        {
            // Not on the card of a session whose file recording stopped: the Overseer could not see its plan (issue 2).
            if (offerGrant && _workspace?.FileCaptureStopped(session.Id) is null)
            {
                AddControl(WorkspacePermission, "OverseerPlanGiveWorkspace", () => ChangeOverseerPermission(workspace =>
                    workspace.GiveOverseerPermissionAsync(OverseerFollowUpsBeforeAsking, _windowLifetime.Token)));
                Detail("For every session Constellate starts in this workspace, with no limit on messages, recorded in its ledger until " +
                    "you take it back.");
            }
            return false;
        }
        if (_overseerPlanGrant?.Session == session.Id) return false;
        if (scene.OverseerStopped(session.Id, grant.Source))
        {
            Detail(StoppedForSession, name: "OverseerWorkspaceStopped");
            return false;
        }
        var run = _workspaceRuns.GetValueOrDefault((session.Id, grant.Source));
        if ((run?.Ended ?? run?.Notice) is { } notice) Detail(notice, name: "OverseerWorkspaceNotice");
        var sent = SentByOverseer(session.Id);
        Detail("Keeps this session going under your workspace permission · " + sent + (sent == 1 ? " message" : " messages") + " sent",
            name: "OverseerPlanWorkspace");
        AddControl("Stop for this session", "OverseerPlanStopSession", () =>
        {
            LogOverseerStop(session.Id, "you stopped it for this session", "workspace");
            ChangeOverseerPermission(workspace => workspace.StopOverseerForSessionAsync(session.Id, _windowLifetime.Token));
        });
        return true;

        // Giving or stopping a permission is never held back by a message on its way: only by another change being recorded.
        void AddControl(string label, string name, Action click)
        {
            var button = ActionButton(label, click);
            button.Name = name;
            button.Tag = session.Id;
            button.IsEnabled = _overseerPermissionAction.IsCompleted;
            _details.Children.Add(button);
        }
    }
}
