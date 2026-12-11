using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>
/// The plan in the Inspector, and the Overseer that keeps the work moving on it (W3). The Overseer drafts from a fixed
/// template with no model. It sends only with the owner's permission: once per click of Send, or after each stop under
/// "Keep going until every step is ticked" until every step is ticked, a turn fails or is interrupted, or the owner revokes
/// it. There is no limit on its messages (8 December): it stops and asks the owner when follow-ups bring no new tick, and
/// after the most follow-ups the ledger records under one permission (MainWindow.OverseerAlert.cs). It asks; it grades no
/// code, approves no rule and ticks no step.
/// </summary>
public sealed partial class MainWindow
{
    private const string KeepGoing = "Keep going until every step is ticked";

    private sealed class OverseerPlanGrant(string session, int cap)
    {
        internal string Session { get; } = session;
        internal Guid Permission { get; } = Guid.NewGuid();
        /// <summary>The follow-ups this permission carries before the Overseer asks the owner to continue: the most the ledger
        /// records under one permission (8 December; before, the owner's "Messages per session", five by default).</summary>
        internal int Cap { get; } = cap;
        /// <summary>The stop that was last answered, so that each stop is answered at most once.</summary>
        internal string? AnsweredStop { get; set; }
    }

    /// <summary>The end of the session's latest turn as the ledger holds it, and, when it failed or was interrupted, what was recorded.</summary>
    private sealed record PlanStopRecord(string Id, string? Failure);

    private readonly Dictionary<string, byte[]?> _planBytes = new(StringComparer.Ordinal);
    private readonly HashSet<string> _planReads = new(StringComparer.Ordinal);
    /// <summary>Versions whose read failed, with the refresh that shows it. The next refresh reads them again.</summary>
    private readonly Dictionary<string, long> _planReadFailures = new(StringComparer.Ordinal);
    private long _planRefresh;
    private OverseerPlanGrant? _overseerPlanGrant;
    private (string Session, string Message)? _overseerPlanNotice;

    /// <summary>The plan at the selected time. Reading is true while the bytes of a recorded version are still being read.</summary>
    private (WorkPlan? Plan, bool Reading) CurrentPlan()
    {
        var versions = WorkPlan.Versions(_controller.Scene);
        if (versions.Count == 0) return (null, false);
        var reading = false;
        var failed = false;
        foreach (var version in versions.Where(version => !_planBytes.ContainsKey(version.Id)))
        {
            if (_planReadFailures.TryGetValue(version.Id, out var shown) && shown == _planRefresh) { failed = true; continue; }
            _planReadFailures.Remove(version.Id);
            reading = true;
            ReadPlanVersion(version);
        }
        if (reading) return (null, true);
        return failed ? (null, false) : (WorkPlan.From(_controller.Scene, ObservedAt, version => _planBytes[version.Id]), false);

        DateTimeOffset? ObservedAt(long sequence) =>
            _controller.Document.Records.FirstOrDefault(record => record.Event.Seq == sequence)?.Event.At;
    }

    private void ReadPlanVersion(ArtifactNode version)
    {
        var captured = _controller.Document.CapturedSource(version);
        if (!captured.IsEmpty) { _planBytes[version.Id] = captured.ToArray(); return; }
        var observed = _controller.Document.Records.FirstOrDefault(record => record.Event.Seq == version.ObservationSequence);
        if (_workspace is not { } workspace || observed is null) { _planBytes[version.Id] = null; return; }
        if (!_planReads.Add(version.Id)) return;
        _ = Task.Run(async () =>
        {
            byte[]? bytes;
            var failed = false;
            try { bytes = await workspace.ReadOwnedFileSourceAsync(observed, version.Id, _windowLifetime.Token); }
            catch (Exception error) when (error is not OutOfMemoryException) { bytes = null; failed = true; }
            if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
            {
                if (_windowClosed) return;
                _planReads.Remove(version.Id);
                // A failed read is shown as not reported by the refresh it causes, and tried again on the next one.
                if (failed) _planReadFailures[version.Id] = _planRefresh + 1;
                else _planBytes[version.Id] = bytes;
                Refresh(this, EventArgs.Empty);
            });
        });
    }

    /// <summary>
    /// The session's latest turn ended and the ledger recorded its end: that stop's identity, and why it failed or was
    /// interrupted, in the words of what was recorded. Null while it works.
    /// </summary>
    private PlanStopRecord? PlanStop(SessionNode session)
    {
        var scene = _controller.Scene;
        var last = scene.SessionCommands.Values.LastOrDefault(command => command.Session == session.Id && command.Action == SessionCommandEvent.FollowUp);
        var interrupt = scene.SessionCommands.Values.LastOrDefault(command => command.Session == session.Id &&
            command.Action == SessionCommandEvent.Interrupt && command.Target == last?.Id);
        var interrupted = interrupt is null ? null : "you asked to interrupt it at " + ReplayTime.Format(interrupt.At, seconds: true);
        if (last is null)
        {
            if (InitialBriefResult(session.Id) is not { Recorded: true } result) return null;
            return new("brief:" + session.Id, Failure(result.Subtype == "success" ? null : "Claude reported " + (result.Subtype ?? "a result without a subtype")));
        }
        var fact = scene.SessionCommandFacts.LastOrDefault(fact => fact.Id == last.Id &&
            fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed);
        return fact is null ? null : new(last.Id.ToString("D"),
            Failure(fact.Fact == SessionCommandEvent.TurnFailed ? "Claude reported a failed turn; why: not reported" : null));

        string? Failure(string? failed) => failed is null
            ? interrupted is null ? null : "You asked to interrupt the last turn: " + interrupted + "."
            : "The last turn failed: " + failed + (interrupted is null ? "" : "; " + interrupted) + ".";
    }

    private void RenderWorkPlan(SessionNode session)
    {
        var (plan, reading) = CurrentPlan();
        if (plan is null && !reading && WorkPlan.Versions(_controller.Scene).Count == 0) return;
        Section("PLAN · " + OverseerPlanFollowUp.PlanPath);
        if (plan is null)
        {
            Detail(reading ? "Reading the recorded plan…" : "The recorded plan's text: not reported.", name: reading ? "PlanReading" : "PlanUnavailable");
            RenderOverseerPlan(session, null);
            return;
        }
        Detail("Latest recorded version · written by " + (plan.WrittenOutside ? "a session Constellate did not start · " : "") +
            TraceLabel(plan.Version.Session) + " · " + ReplayTime.Format(plan.VersionAt, seconds: true), name: "PlanVersion");
        Link("Open the recorded PLAN.md", plan.Version.Id, SceneKind.FileWritten);
        if (plan.Steps.Count == 0) Detail("No step lines (\"- [ ] step\") in this version.", name: "PlanNoSteps");
        foreach (var step in plan.Steps)
        {
            Detail((step.Ticked ? "[x] " : "[ ] ") + step.Number + ". " + step.Words, name: "PlanStep" + step.Number);
            if (step.TickedIn is { } version)
                Detail(step.TickedWhenFirstRecorded ? "already ticked when first recorded"
                    : "ticked in the version written by " + TraceLabel(version.Session) + " at " + ReplayTime.Format(step.TickedAt, seconds: true),
                    name: "PlanTick" + step.Number);
            if (step.FilesBefore.Count != 0)
                Detail("Files recorded before this tick: " + string.Join(", ", step.FilesBefore.Select(file => file.Path)), name: "PlanFiles" + step.Number);
        }
        if (plan.FilesSinceLastTick.Count != 0)
            Detail((plan.Steps.Any(step => step.TickedIn is not null) ? "Files recorded since the last tick: " : "Files recorded before any tick: ") +
                string.Join(", ", plan.FilesSinceLastTick.Select(file => file.Path)), name: "PlanFilesSince");
        Detail("A tick is what a session wrote in PLAN.md. Constellate shows the recorded version it first appeared in; it does not check the work.");
        RenderOverseerPlan(session, plan);
    }

    private void RenderOverseerPlan(SessionNode session, WorkPlan? plan)
    {
        if (_controller.IsReplay || BrowsingArchive || _workspace is not { } workspace) return;
        var grant = _overseerPlanGrant?.Session == session.Id ? _overseerPlanGrant : null;
        var notice = _overseerPlanNotice is { } held && held.Session == session.Id ? held.Message : null;
        string? unavailable = null;
        var stop = plan is not null && workspace.CanSendOverseerPlan(session) && _sessionCommandAction.IsCompleted ? PlanStop(session) : null;
        var draft = stop is not null ? plan!.Draft(_controller.Scene, session.Id, Guid.Empty, false, 1, out unavailable) : null;
        // Under the owner's workspace permission (7 December) the card says so even while the session works.
        var underWorkspace = grant is null && WorkspaceGrantInForce() is not null;
        if (grant is null && notice is null && draft is null && unavailable is null && !underWorkspace) return;
        Section("OVERSEER · PLAN");
        if (notice is not null) Detail(notice, name: "OverseerPlanNotice");
        var sentByItself = grant is null && RenderOverseerWorkspace(session, offerGrant: false);
        var alert = _overseerAlerts.GetValueOrDefault(session.Id);
        if (grant is not null)
        {
            var sent = SentUnder(grant);
            Detail(KeepGoing + " · allowed · " + sent + (sent == 1 ? " message" : " messages") + " sent", name: "OverseerPlanStanding");
            AddControl("Revoke permission", "OverseerPlanRevoke", () => RevokeOverseerPlan(session));
        }
        else if (draft is not null)
        {
            Detail("The session stopped with plan steps open", name: "OverseerPlanTitle");
            if (stop!.Failure is { } failure)
                Detail(failure + " The Overseer does not continue on its own after a failed turn or an interrupt request.", name: "OverseerPlanFailed");
            if (plan!.WrittenOutside)
                Detail("The latest PLAN.md was written by a session Constellate did not start. Read its step before you send it.",
                    name: "OverseerPlanOutside");
            Detail(draft.Prompt, name: "OverseerPlanDraft");
            if (workspace.FileCaptureStopped(session.Id) is not null)
                Detail("File recording stopped for this session, so this draft may be built on an older PLAN.md than the one on disk. " +
                    "Read the plan before you send it.", name: "OverseerPlanCaptureStopped");
            AddControl("Send", "OverseerPlanSend", () => SendOverseerPlan(workspace, session, standing: false));
            if (alert is not null && stop.Failure is null && !plan.WrittenOutside)
            {
                // The Overseer stopped and asks you (8 December): Continue is your new permission for this session. Not when the
                // session's file recording stopped: the Overseer could not see the plan any better after a Continue (issue 2).
                var blind = alert.Reason == CaptureStopped;
                if (!blind) AddControl("Continue", "OverseerPlanContinue", () => ContinueOverseer(session.Id));
                AddControl("Take over", "OverseerPlanTakeOver", () => TakeOverFromOverseer(session.Id));
                Detail(blind ? "Send sends this message once. Take over leaves the next message to you."
                    : "Send sends this message once. Continue lets the Overseer keep this session going again, as Keep going does; " +
                    "Take over leaves the next message to you.");
            }
            else if (stop.Failure is null && !plan.WrittenOutside && !sentByItself && workspace.FileCaptureStopped(session.Id) is null)
            {
                AddControl(KeepGoing, "OverseerPlanKeepGoing", () =>
                {
                    _overseerPlanGrant = new(session.Id, OverseerFollowUpsBeforeAsking);
                    _overseerPlanNotice = null;
                    Refresh(this, EventArgs.Empty);
                });
                Detail("Send sends this message once. Keep going sends the next draft after each stop, with no limit on messages, " +
                    "until every step is ticked, a turn fails or is interrupted, or you revoke it. " + AsksYou(OverseerFollowUpsBeforeAsking));
                if (WorkspaceGrantInForce() is null) RenderOverseerWorkspace(session, offerGrant: true);
            }
            else Detail("Send sends this message once.");
        }
        else if (unavailable is not null) Detail(unavailable, name: "OverseerPlanNoDraft");
        Detail("Overseer asks. It does not grade the code, approve a rule or tick a step.");

        void AddControl(string label, string name, Action click)
        {
            var button = ActionButton(label, click);
            button.Name = name;
            button.Tag = session.Id;
            button.IsEnabled = _sessionCommandAction.IsCompleted;
            _details.Children.Add(button);
        }
    }

    private int SentUnder(OverseerPlanGrant grant) =>
        _controller.Scene.SessionCommands.Values.Count(command => command.OverseerPlan?.Permission == grant.Permission);

    private void SendOverseerPlan(LiveWorkspaceSession workspace, SessionNode session, bool standing)
    {
        if (_windowClosed || CurrentPlan() is not { Plan: { } plan } ||
            plan.Draft(_controller.Scene, session.Id, Guid.NewGuid(), standing, 1, out _) is not { } draft) return;
        _overseerPlanNotice = null;
        // Your own Send answers the alert under the header and in the chat, as Take over does; Continue stays in the Inspector.
        if (_overseerAlerts.GetValueOrDefault(session.Id) is { } alert) alert.Shown = false;
        SubmitOwnedCommand(workspace, session, draft.Prompt, retry: false, plan: draft);
    }

    /// <summary>
    /// Under "Keep going", answers each new stop once, until every step is ticked, a turn fails or is interrupted, the plan
    /// comes from a session Constellate did not start, or it is revoked; or until the Overseer stops to ask the owner, when
    /// follow-ups bring no new tick or the permission's follow-ups are used (MainWindow.OverseerAlert.cs).
    /// </summary>
    private void AdvanceOverseerPlan()
    {
        if (_overseerPlanGrant is not { } grant || _windowClosed) return;
        if (_workspace is not { } workspace || !_controller.Scene.Sessions.TryGetValue(grant.Session, out var session) || session.Ended is not null)
        {
            _overseerPlanGrant = null;
            return;
        }
        if (_controller.IsReplay || BrowsingArchive || !_sessionCommandAction.IsCompleted || !workspace.CanSendOverseerPlan(session) ||
            PlanStop(session) is not { } stop || stop.Id == grant.AnsweredStop) return;
        if (stop.Failure is not null)
        {
            _overseerPlanGrant = null;
            _overseerPlanNotice = (session.Id, "Keep going stopped after a failed or interrupted turn. Nothing more is sent without your permission.");
            LogOverseerStop(session.Id, "failed or interrupted turn", "keep going");
            return;
        }
        var (plan, reading) = CurrentPlan();
        if (reading) return;
        var sent = SentUnder(grant);
        string? unavailable = null;
        var ended = plan is null ? "Keep going stopped: the recorded plan's text is not available."
            : plan.Open.Count == 0 ? "Keep going ended: every step in PLAN.md is ticked."
            : plan.WrittenOutside ? "Keep going stopped: the latest PLAN.md was written by a session Constellate did not start."
            : null;
        // No limit on messages (8 December): the Overseer stops and asks you when follow-ups bring no new tick, or when this
        // permission's follow-ups are used.
        if (ended is null && OverseerHold(session.Id, grant.Permission, plan!, sent, grant.Cap) is { } hold)
        {
            grant.AnsweredStop = stop.Id;
            _overseerPlanGrant = null;
            _overseerPlanNotice = (session.Id, hold.Text);
            RaiseOverseerAlert(session.Id, hold, "keep going", sent, grant.Cap);
            return;
        }
        var draft = ended is null ? plan!.Draft(_controller.Scene, session.Id, grant.Permission, standing: true, sent + 1, out unavailable) : null;
        // The cap travels with each message: the follow-ups this permission carries before the Overseer asks you (8 December).
        if (draft is not null) draft = draft with { Cap = grant.Cap };
        if (ended is not null || draft is null)
        {
            _overseerPlanGrant = null;
            _overseerPlanNotice = (session.Id, ended ?? "Keep going stopped. " + unavailable);
            LogOverseerStop(session.Id, plan is null ? "plan text not available" : plan.Open.Count == 0 ? "every step ticked"
                : plan.WrittenOutside ? "plan written by a session Constellate did not start" : "no draft", "keep going", sent, grant.Cap);
            return;
        }
        grant.AnsweredStop = stop.Id;
        Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed || !ReferenceEquals(_overseerPlanGrant, grant)) return;
            var sent = !_controller.IsReplay && !BrowsingArchive && _sessionCommandAction.IsCompleted && workspace.CanSendOverseerPlan(session)
                ? SubmitOwnedCommand(workspace, session, draft.Prompt, retry: false, plan: draft, keepChatFocus: true) : null;
            if (sent is null)
            {
                // Your Start came first: the session's idle process was stopped for the new session (8 December, the independent check).
                var released = workspace.StoppedForAnother(session.Id);
                LogOverseerStop(session.Id, released ? StoppedForAnotherReason : "next message could not be sent", "keep going");
                EndOverseerPlan(grant, "Keep going stopped: " + (released ? StoppedForAnotherWords : "the next message could not be sent."));
                return;
            }
            // A message the ledger or the session did not take ends the permission. Nothing is sent again on a guess.
            _ = sent.ContinueWith(original =>
            {
                if (!original.IsCompletedSuccessfully && !Volatile.Read(ref _windowClosed))
                {
                    LogOverseerStop(session.Id, "last message not confirmed", "keep going");
                    Dispatcher.UIThread.Post(() => EndOverseerPlan(grant, "Keep going stopped: the last message was not confirmed."));
                }
            }, TaskScheduler.Default);
        });
    }

    /// <summary>Why the Overseer did not send its next message when your Start session… stopped the session's idle process first.</summary>
    private const string StoppedForAnotherWords = "this session’s Claude Code was stopped so that another session could start.";
    private const string StoppedForAnotherReason = "stopped so that another session could start";

    private void EndOverseerPlan(OverseerPlanGrant grant, string notice)
    {
        if (_windowClosed || !ReferenceEquals(_overseerPlanGrant, grant)) return;
        _overseerPlanGrant = null;
        _overseerPlanNotice = (grant.Session, notice);
        Refresh(this, EventArgs.Empty);
    }
}
