using Constellate.Contracts;

namespace Constellate.App;

internal static class SessionCommandPresentation
{
    /// <summary>
    /// The request in words. A message sent under the workspace permission is counted as the session's (one count per session,
    /// 7 December): its place among the messages the Overseer sent that session by itself, up to and including it, as the
    /// chat's caption counts it; its recorded ordinal stays its place under the grant. A "Keep going" message keeps its place
    /// under its own permission. No caption reads as a count out of a limit (8 December: there is no limit on messages; the
    /// cap a message carries is when the Overseer next asks you).
    /// </summary>
    internal static string Request(SessionCommandRequest command, ReplayScene scene) =>
        command.Overseer is not null ? "Overseer rule check authorized" :
        command.OverseerPlan is { } plan ? "Overseer plan follow-up authorized" + (plan.Grant is not null
            ? " · under your workspace permission, message " + ForSession(command, scene)
            : plan.Standing ? " · keep going, message " + plan.Ordinal : " once") :
        command.Revision is not null ? "Rule delivery requested" :
        command.Action == SessionCommandEvent.FollowUp ? "Follow-up requested" : "Interrupt requested";

    /// <summary>"n for this session": the message's place among those the Overseer sent this session by itself.</summary>
    internal static string ForSession(SessionCommandRequest command, ReplayScene scene) =>
        scene.OverseerSentByItself(command.Session, command.Sequence) + " for this session";

    internal static string Fact(string fact, bool ruleDelivery = false, bool overseer = false) => fact switch
    {
        SessionCommandEvent.InputEcho when ruleDelivery => "Claude acknowledged the rule delivery",
        SessionCommandEvent.InputEcho => "Claude acknowledged the follow-up",
        SessionCommandEvent.ControlAccepted => "Claude acknowledged the interrupt",
        SessionCommandEvent.ControlRejected => "Claude rejected the interrupt",
        SessionCommandEvent.DispatchSkipped when overseer => "Overseer did not send the request",
        SessionCommandEvent.DispatchSkipped => "The turn ended before the interrupt was sent",
        SessionCommandEvent.TurnSucceeded => "Claude reported a successful turn",
        SessionCommandEvent.TurnFailed => "Claude reported a failed turn",
        SessionCommandEvent.ProcessEnded => "Claude Code’s process ended before a result was recorded",
        _ => throw new ArgumentOutOfRangeException(nameof(fact))
    };

    /// <summary>One recorded fact in words; the end of a process says what the owner saw of why, when it saw it.</summary>
    internal static string Fact(SessionCommandFact fact, bool ruleDelivery = false, bool overseer = false) =>
        fact.Fact == SessionCommandEvent.ProcessEnded && fact.Reason is not null
            ? EndedBy(fact.Reason) + " before a result was recorded"
            : Fact(fact.Fact, ruleDelivery, overseer);

    /// <summary>Why a message has no reply, as the owner saw its process end (8 December): what the chat's caption says.</summary>
    internal static string NoReply(string? reason) => "No reply recorded · " + EndedBy(reason);

    /// <summary>The end of the process in plain words, from the ledger's closed reason; without one, only that it ended.</summary>
    internal static string EndedBy(string? reason) => reason switch
    {
        SessionCommandEvent.EndedAtTimeLimit => "Constellate stopped Claude Code at its time limit",
        SessionCommandEvent.EndedStopped => "Constellate stopped Claude Code",
        SessionCommandEvent.EndedExited => "Claude Code’s process exited",
        _ => "Claude Code’s process ended"
    };
}
