using Constellate.Contracts;

namespace Constellate.App;

internal static class SessionCommandPresentation
{
    internal static string Request(SessionCommandRequest command) =>
        command.Overseer is not null ? "Overseer rule check authorized" :
        command.OverseerPlan is { } plan ? "Overseer plan follow-up authorized" + (plan.Grant is not null
            ? " · under your workspace permission, message " + plan.Ordinal + " of " + plan.Cap
            : plan.Standing ? " · keep going, message " + plan.Ordinal + " of " + plan.Cap : " once") :
        command.Revision is not null ? "Rule delivery requested" :
        command.Action == SessionCommandEvent.FollowUp ? "Follow-up requested" : "Interrupt requested";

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
        _ => throw new ArgumentOutOfRangeException(nameof(fact))
    };
}
