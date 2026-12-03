using System.Text.Json;

namespace Constellate.Contracts;

public sealed record OverseerRuleRead(string Key, string Revision, string EarlierPacket, string Initialization)
{
    public string Prompt => "Call Constellate read_decision once with this exact input: " + JsonSerializer.Serialize(new { key = Key }) +
        ". Summarize the returned rule in one sentence. Use no other tools.";

    public static OverseerRuleRead FromPayload(JsonElement value) => new(value.GetProperty("key").GetString()!,
        value.GetProperty("revision").GetString()!, value.GetProperty("earlierPacket").GetString()!, value.GetProperty("initialization").GetString()!);
}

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
