using System.Text.Json;

namespace Constellate.Contracts;

public sealed record OverseerRuleRead(string Key, string Revision, string EarlierPacket, string Initialization)
{
    public string Prompt => "Call Constellate read_decision once with this exact input: " + JsonSerializer.Serialize(new { key = Key }) +
        ". Summarize the returned rule in one sentence. Use no other tools.";

    public static OverseerRuleRead FromPayload(JsonElement value) => new(value.GetProperty("key").GetString()!,
        value.GetProperty("revision").GetString()!, value.GetProperty("earlierPacket").GetString()!, value.GetProperty("initialization").GetString()!);
}

/// <summary>
/// A practice or preference that the session received, or any item kept for the session's own task (a rule too), quoted word
/// for word in an Overseer plan follow-up (W3, W5).
/// </summary>
public sealed record OverseerReceivedItem(string Key, string Revision, string Kind, string Text)
{
    /// <summary>The rung the item was received from (W5): the workspace's, this task's or the owner's personal memory. The
    /// quote says so for a task or a personal item; a workspace item is quoted as it always was.</summary>
    public string Scope { get; init; } = DecisionScope.Workspace;
}

/// <summary>
/// The Overseer's drafted follow-up on the work plan (W3). Its words are fixed by <see cref="Compose"/>: the open step
/// numbers and the first open step's own words from the latest recorded <see cref="PlanPath"/>, then the practices and
/// preferences the session received and the items kept for its own task, whatever their kind, word for word. It asks; it grades nothing, approves nothing and ticks nothing. It is
/// sent once per click of the owner, or under a standing permission for one session with a cap of <see cref="Cap"/>
/// messages (<see cref="StandingCap"/> unless the owner chose another, 1 to 10). <see cref="Permission"/> names that permission
/// and <see cref="Ordinal"/> is this message's place in it. Under the owner's workspace permission (7 December), <see cref="Grant"/>
/// names the recorded grant it was sent under, with that grant's cap; such a message is sent with no click.
/// </summary>
public sealed record OverseerPlanFollowUp(string Plan, IReadOnlyList<int> Open, string Step,
    IReadOnlyList<OverseerReceivedItem> Received, Guid Permission, bool Standing, int Ordinal)
{
    public const string PlanPath = "PLAN.md";
    public const int StandingCap = 5;
    /// <summary>The most messages one standing permission can admit, whatever cap the owner chose.</summary>
    public const int MaxCap = 10;

    /// <summary>The cap of a standing permission: the messages it admits to this session, 1 to 10. Only a standing message writes
    /// it, and only when it is not <see cref="StandingCap"/> or the message names a <see cref="Grant"/>; a message without it,
    /// one given once included, reads as <see cref="StandingCap"/>. A message given once is limited by its ordinal, always 1.</summary>
    public int Cap { get; init; } = StandingCap;

    /// <summary>The source of the recorded workspace grant this message was sent under, or null for a permission given in the
    /// window for one session (7 December; see docs/contract-decisions-overseer-standing.md).</summary>
    public string? Grant { get; init; }
    public const int MaxOpen = 64;
    /// <summary>The highest step number a follow-up can name.</summary>
    public const int MaxStep = MaxOpen * 16;
    public const int MaxReceived = 32;

    public string Prompt => Compose(Open, Step, Received);

    public static string Compose(IReadOnlyList<int> open, string step, IReadOnlyList<OverseerReceivedItem> received)
    {
        if (open.Count == 0) throw new ArgumentException("A follow-up names at least one open step.", nameof(open));
        var steps = open.Count == 1 ? "step " + open[0] : "steps " + string.Join(", ", open.Take(open.Count - 1)) + " and " + open[^1];
        var end = step.EndsWith('.') || step.EndsWith('!') || step.EndsWith('?') ? "" : ".";
        return $"You stopped with {steps} open. Are you done with the plan? Is the code simple, without repetition, one job per part " +
            $"(KISS, DRY, SRP)? Where are the unit and integration tests? Next: step {open[0]}: {step}{end}\n" +
            // A rule kept for this task is named with the practices (7 December walkthrough); without one it reads as before.
            (received.Any(item => item.Kind == DecisionKind.Rule) ? "Practices and rules you received:" : "Practices you received:") +
            (received.Count == 0 ? " none current." : string.Concat(received.Select(item =>
                "\n- " + Quote(item))));
    }

    /// <summary>One received item as the follow-up quotes it (W5): "Practice: …" for a workspace item, as always; "Personal
    /// preference: …" for one from the owner's personal memory; "For this task, practice: …" or "For this task, rule: …" for
    /// one kept for this task.</summary>
    public static string Quote(OverseerReceivedItem item)
    {
        var kind = item.Kind switch { DecisionKind.Preference => "preference", DecisionKind.Rule => "rule", _ => "practice" };
        return item.Scope switch
        {
            DecisionScope.Personal => "Personal " + kind + ": " + item.Text,
            DecisionScope.Task => "For this task, " + kind + ": " + item.Text,
            _ => char.ToUpperInvariant(kind[0]) + kind[1..] + ": " + item.Text
        };
    }

    public object ToPayload()
    {
        var payload = new Dictionary<string, object>
        {
            ["plan"] = Plan, ["open"] = Open, ["step"] = Step,
            // A workspace item keeps the original shape; a task or personal item says its scope (W5).
            ["received"] = Received.Select(item => item.Scope == DecisionScope.Workspace
                ? (object)new { key = item.Key, revision = item.Revision, kind = item.Kind, text = item.Text }
                : new { key = item.Key, revision = item.Revision, kind = item.Kind, text = item.Text, scope = item.Scope }).ToArray(),
            ["permission"] = Permission.ToString("D"), ["standing"] = Standing, ["ordinal"] = Ordinal
        };
        // A standing message with the cap of 6 December keeps the original shape; another cap, or a workspace grant, says so.
        if (Standing && (Cap != StandingCap || Grant is not null)) payload["cap"] = Cap;
        if (Grant is not null) payload["grant"] = Grant;
        return payload;
    }

    public static OverseerPlanFollowUp FromPayload(JsonElement value) => new(value.GetProperty("plan").GetString()!,
        value.GetProperty("open").EnumerateArray().Select(item => item.GetInt32()).ToArray(), value.GetProperty("step").GetString()!,
        value.GetProperty("received").EnumerateArray().Select(item => new OverseerReceivedItem(item.GetProperty("key").GetString()!,
            item.GetProperty("revision").GetString()!, item.GetProperty("kind").GetString()!, item.GetProperty("text").GetString()!)
            { Scope = item.TryGetProperty("scope", out var scope) ? scope.GetString()! : DecisionScope.Workspace }).ToArray(),
        Guid.ParseExact(value.GetProperty("permission").GetString()!, "D"), value.GetProperty("standing").GetBoolean(),
        value.GetProperty("ordinal").GetInt32())
    {
        Cap = value.TryGetProperty("cap", out var cap) ? cap.GetInt32() : StandingCap,
        Grant = value.TryGetProperty("grant", out var grant) ? grant.GetString() : null
    };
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

    /// <summary>
    /// The owned process this command was sent to, or saved for, ended, and no result for the command was recorded (8 December;
    /// see docs/contract-decisions-process-ended.md). Observed by the process owner when it saw the process exit. It concludes
    /// the command, as a result does, so that the chat can be continued in a new turn. It never says how the turn went.
    /// </summary>
    public const string ProcessEnded = "process-ended";

    /// <summary>
    /// Why the process ended, when its owner observed it: Constellate stopped it at one of the run's time limits, its idle limit
    /// (counted from the end of its last turn) or its hard cap (from its start). See docs/contract-decisions-chat-always.md (PE2).
    /// </summary>
    public const string EndedAtTimeLimit = "time-limit";
    /// <summary>Constellate stopped the process for another reason: End Session, or the app closing.</summary>
    public const string EndedStopped = "stopped";
    /// <summary>The process exited by itself.</summary>
    public const string EndedExited = "exited";

    public static string RequestSource(Guid commandId) => "host:session-command:" + commandId.ToString("D");

    public static string RulePacket(Guid commandId) => "session-command-packet:" + commandId.ToString("D");

    public static string ObservationSource(Guid commandId, string fact) => "host:session-command-observed:" +
        commandId.ToString("D") + ":" + (fact switch
        {
            InputEcho => "echo",
            ControlAccepted or ControlRejected => "control",
            DispatchSkipped => "dispatch",
            TurnSucceeded or TurnFailed => "result",
            ProcessEnded => "end",
            _ => throw new ArgumentOutOfRangeException(nameof(fact))
        });
}
