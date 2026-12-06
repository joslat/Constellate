using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>
/// The plan in the Inspector, and the Overseer that keeps the work moving on it (W3). The Overseer drafts from a fixed
/// template with no model. It sends only with the owner's permission: once per click of Send, or after each stop under
/// "Keep going until the plan is done" until every step is ticked, the cap is reached or the owner revokes it. It asks; it
/// grades no code, approves no rule and ticks no step.
/// </summary>
public sealed partial class MainWindow
{
    private sealed class OverseerPlanGrant(string session)
    {
        internal string Session { get; } = session;
        internal Guid Permission { get; } = Guid.NewGuid();
        /// <summary>The stop that was last answered, so that each stop is answered at most once.</summary>
        internal string? AnsweredStop { get; set; }
    }

    private readonly Dictionary<string, byte[]?> _planBytes = new(StringComparer.Ordinal);
    private readonly HashSet<string> _planReads = new(StringComparer.Ordinal);
    private OverseerPlanGrant? _overseerPlanGrant;
    private (string Session, string Message)? _overseerPlanNotice;

    /// <summary>The plan at the selected time. Reading is true while the bytes of a recorded version are still being read.</summary>
    private (WorkPlan? Plan, bool Reading) CurrentPlan()
    {
        var versions = WorkPlan.Versions(_controller.Scene);
        if (versions.Count == 0) return (null, false);
        var reading = false;
        foreach (var version in versions.Where(version => !_planBytes.ContainsKey(version.Id)))
        {
            reading = true;
            ReadPlanVersion(version);
        }
        return reading ? (null, true) : (WorkPlan.From(_controller.Scene, ObservedAt, version => _planBytes[version.Id]), false);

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
            try { bytes = await workspace.ReadOwnedFileSourceAsync(observed, version.Id, _windowLifetime.Token); }
            catch (Exception error) when (error is not OutOfMemoryException) { bytes = null; }
            if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
            {
                if (_windowClosed) return;
                _planReads.Remove(version.Id);
                _planBytes[version.Id] = bytes;
                Refresh(this, EventArgs.Empty);
            });
        });
    }

    /// <summary>The session's latest turn ended and the ledger recorded its end: that stop's identity. Null while it works.</summary>
    private string? PlanStop(SessionNode session)
    {
        var scene = _controller.Scene;
        var last = scene.SessionCommands.Values.LastOrDefault(command => command.Session == session.Id && command.Action == SessionCommandEvent.FollowUp);
        if (last is null) return InitialBriefResultRecorded(session.Id) ? "brief:" + session.Id : null;
        return scene.SessionCommandFacts.Any(fact => fact.Id == last.Id && fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed)
            ? last.Id.ToString("D") : null;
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
        Detail("Latest recorded version · written by " + TraceLabel(plan.Version.Session) + " · " + ReplayTime.Format(plan.VersionAt, seconds: true),
            name: "PlanVersion");
        Link("Open the recorded PLAN.md", plan.Version.Id, SceneKind.FileWritten);
        if (plan.Steps.Count == 0) Detail("No step lines (\"- [ ] step\") in this version.", name: "PlanNoSteps");
        foreach (var step in plan.Steps)
        {
            Detail((step.Ticked ? "[x] " : "[ ] ") + step.Number + ". " + step.Text, name: "PlanStep" + step.Number);
            if (step.TickedIn is { } version)
                Detail("ticked by " + TraceLabel(version.Session) + " · " + ReplayTime.Format(step.TickedAt, seconds: true), name: "PlanTick" + step.Number);
            if (step.FilesBefore.Count != 0)
                Detail("Files recorded before this tick: " + string.Join(", ", step.FilesBefore.Select(file => file.Path)), name: "PlanFiles" + step.Number);
        }
        if (plan.FilesSinceLastTick.Count != 0)
            Detail((plan.Steps.Any(step => step.TickedIn is not null) ? "Files recorded since the last tick: " : "Files recorded before any tick: ") +
                string.Join(", ", plan.FilesSinceLastTick.Select(file => file.Path)), name: "PlanFilesSince");
        Detail("A tick is what a session wrote in PLAN.md. Constellate shows who wrote it and when; it does not check the work.");
        RenderOverseerPlan(session, plan);
    }

    private void RenderOverseerPlan(SessionNode session, WorkPlan? plan)
    {
        if (_controller.IsReplay || BrowsingArchive || _workspace is not { } workspace) return;
        var grant = _overseerPlanGrant?.Session == session.Id ? _overseerPlanGrant : null;
        var notice = _overseerPlanNotice is { } held && held.Session == session.Id ? held.Message : null;
        var draft = plan is not null && workspace.CanSendOverseerPlan(session) && PlanStop(session) is not null && _sessionCommandAction.IsCompleted
            ? plan.Draft(_controller.Scene, session.Id, Guid.Empty, false, 1) : null;
        if (grant is null && notice is null && draft is null) return;
        Section("OVERSEER · PLAN");
        if (notice is not null) Detail(notice, name: "OverseerPlanNotice");
        if (grant is not null)
        {
            var left = OverseerPlanFollowUp.StandingCap - SentUnder(grant);
            Detail("Keep going until the plan is done · allowed · " + left + " of " + OverseerPlanFollowUp.StandingCap + " messages left",
                name: "OverseerPlanStanding");
            AddControl("Revoke permission", "OverseerRevoke", () =>
            {
                _overseerPlanGrant = null;
                Refresh(this, EventArgs.Empty);
            });
        }
        else if (draft is not null)
        {
            Detail("The session stopped with plan steps open", name: "OverseerPlanTitle");
            Detail(draft.Prompt, name: "OverseerPlanDraft");
            AddControl("Send", "OverseerPlanSend", () => SendOverseerPlan(workspace, session, standing: false));
            AddControl("Keep going until the plan is done", "OverseerPlanKeepGoing", () =>
            {
                _overseerPlanGrant = new(session.Id);
                _overseerPlanNotice = null;
                Refresh(this, EventArgs.Empty);
            });
            Detail("Send sends this message once. Keep going sends the next draft after each stop, at most " + OverseerPlanFollowUp.StandingCap +
                " messages, until every step is ticked or you revoke it.");
        }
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
            plan.Draft(_controller.Scene, session.Id, Guid.NewGuid(), standing, 1) is not { } draft) return;
        _overseerPlanNotice = null;
        SubmitOwnedCommand(workspace, session, draft.Prompt, retry: false, plan: draft);
    }

    /// <summary>Under "Keep going", answers each new stop once, until every step is ticked, the cap is reached or it is revoked.</summary>
    private void AdvanceOverseerPlan()
    {
        if (_overseerPlanGrant is not { } grant || _windowClosed) return;
        if (_workspace is not { } workspace || !_controller.Scene.Sessions.TryGetValue(grant.Session, out var session) || session.Ended is not null)
        {
            _overseerPlanGrant = null;
            return;
        }
        if (_controller.IsReplay || BrowsingArchive || !_sessionCommandAction.IsCompleted || !workspace.CanSendOverseerPlan(session) ||
            PlanStop(session) is not { } stop || stop == grant.AnsweredStop) return;
        var (plan, reading) = CurrentPlan();
        if (reading) return;
        var sent = SentUnder(grant);
        var ended = plan is null ? "Keep going stopped: the recorded plan's text is not available."
            : plan.Open.Count == 0 ? "Keep going ended: every step in PLAN.md is ticked."
            : sent >= OverseerPlanFollowUp.StandingCap ? "Keep going ended after " + sent + " messages. Nothing more is sent without your permission."
            : null;
        var draft = ended is null ? plan!.Draft(_controller.Scene, session.Id, grant.Permission, standing: true, sent + 1) : null;
        if (ended is not null || draft is null)
        {
            _overseerPlanGrant = null;
            _overseerPlanNotice = (session.Id, ended ?? "Keep going stopped: the next draft does not fit in one follow-up.");
            return;
        }
        grant.AnsweredStop = stop;
        Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed || !ReferenceEquals(_overseerPlanGrant, grant)) return;
            var sent = !_controller.IsReplay && !BrowsingArchive && _sessionCommandAction.IsCompleted && workspace.CanSendOverseerPlan(session)
                ? SubmitOwnedCommand(workspace, session, draft.Prompt, retry: false, plan: draft, keepChatFocus: true) : null;
            if (sent is null) { EndOverseerPlan(grant, "Keep going stopped: the next message could not be sent."); return; }
            // A message the ledger or the session did not take ends the permission. Nothing is sent again on a guess.
            _ = sent.ContinueWith(original =>
            {
                if (!original.IsCompletedSuccessfully && !Volatile.Read(ref _windowClosed))
                    Dispatcher.UIThread.Post(() => EndOverseerPlan(grant, "Keep going stopped: the last message was not confirmed."));
            }, TaskScheduler.Default);
        });
    }

    private void EndOverseerPlan(OverseerPlanGrant grant, string notice)
    {
        if (_windowClosed || !ReferenceEquals(_overseerPlanGrant, grant)) return;
        _overseerPlanGrant = null;
        _overseerPlanNotice = (grant.Session, notice);
        Refresh(this, EventArgs.Empty);
    }
}
