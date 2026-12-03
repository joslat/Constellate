using Constellate.Contracts;

namespace Constellate.App;

internal static class SessionCommandPresentation
{
    internal static string Request(SessionCommandRequest command) =>
        command.Action == SessionCommandEvent.FollowUp ? "Follow-up requested" : "Interrupt requested";

    internal static string Fact(string fact) => fact switch
    {
        SessionCommandEvent.InputEcho => "Claude acknowledged the follow-up",
        SessionCommandEvent.ControlAccepted => "Claude acknowledged the interrupt",
        SessionCommandEvent.ControlRejected => "Claude rejected the interrupt",
        SessionCommandEvent.DispatchSkipped => "The turn ended before the interrupt was sent",
        SessionCommandEvent.TurnSucceeded => "Claude reported a successful turn",
        SessionCommandEvent.TurnFailed => "Claude reported a failed turn",
        _ => throw new ArgumentOutOfRangeException(nameof(fact))
    };
}
