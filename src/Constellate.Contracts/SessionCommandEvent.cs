namespace Constellate.Contracts;

/// <summary>Identity of one user action and the independent facts received from its owned process.</summary>
public static class SessionCommandEvent
{
    public const string Owner = "constellate-session-commands";
    public const string FollowUp = "follow-up";
    public const string Interrupt = "interrupt";
    public const string InputEcho = "input-echo";
    public const string ControlAccepted = "control-accepted";
    public const string ControlRejected = "control-rejected";
    public const string DispatchSkipped = "dispatch-skipped";
    public const string TurnSucceeded = "turn-succeeded";
    public const string TurnFailed = "turn-failed";

    public static string RequestSource(Guid commandId) => "host:session-command:" + commandId.ToString("D");

    public static string RulePacket(Guid commandId) => "session-command-packet:" + commandId.ToString("D");

    public static string ObservationSource(Guid commandId, string fact) => "host:session-command-observed:" +
        commandId.ToString("D") + ":" + (fact switch
        {
            InputEcho => "echo",
            ControlAccepted or ControlRejected => "control",
            DispatchSkipped => "dispatch",
            TurnSucceeded or TurnFailed => "result",
            _ => throw new ArgumentOutOfRangeException(nameof(fact))
        });
}
