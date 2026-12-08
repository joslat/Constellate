using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    private static bool SessionCommand(SceneEvent observed)
    {
        if (observed.At == default || observed.How != Observed.Observed)
            Invalid("An owned session command needs an observed timestamp.");
        var payload = observed.Payload;
        if (observed.Kind == SceneKind.SessionCommandRequested)
        {
            if (observed.Session is not null || observed.Harness != HarnessId.None)
                Invalid("A command request is a sessionless host action.");
            Object(payload, ["Task", "Session", "Command"]);
            IdObject(payload.GetProperty("Task"));
            IdObject(payload.GetProperty("Session"));
            var command = payload.GetProperty("Command");
            Object(command, ["id", "action"], ["text", "target", "revision", "Overseer", "OverseerPlan"]);
            var id = CanonicalActionId(command, "id");
            OneOf(command, "action", SessionCommandEvent.FollowUp, SessionCommandEvent.Interrupt);
            if (IsString(command, "action", SessionCommandEvent.FollowUp))
            {
                Object(command, ["id", "action", "text"], ["revision", "Overseer", "OverseerPlan"]);
                Text(command, "text", ContractLimits.MaxTaskBriefLength);
                if (command.TryGetProperty("revision", out _)) Identifier(command, "revision");
                if (command.TryGetProperty("Overseer", out var grant))
                {
                    Object(grant, ["key", "revision", "earlierPacket", "initialization"]);
                    foreach (var field in new[] { "key", "revision", "earlierPacket", "initialization" }) Identifier(grant, field);
                    if (command.TryGetProperty("revision", out _) || command.GetProperty("text").GetString() != OverseerRuleRead.FromPayload(grant).Prompt)
                        Invalid("An Overseer grant permits the exact rule lookup only.");
                }
                if (command.TryGetProperty("OverseerPlan", out var plan)) OverseerPlan(command, plan);
            }
            else
            {
                Object(command, ["id", "action", "target"]);
                if (command.GetProperty("target").ValueKind != JsonValueKind.Null && CanonicalActionId(command, "target") == id)
                    Invalid("An interrupt cannot target itself.");
            }
            if (observed.SourceId != SessionCommandEvent.RequestSource(id))
                Invalid("The command request source must identify the command.");
            return true;
        }

        if (observed.Session is null || observed.Harness != HarnessId.ClaudeCode)
            Invalid("A command observation requires its owned Claude Code session.");
        // Each fact's own shape is checked below: a native fact has Native, a process end may have Ended, a skip has neither.
        Object(payload, ["Command"], ["Native", "Ended"]);
        var identity = payload.GetProperty("Command");
        Object(identity, ["id", "fact"]);
        var commandId = CanonicalActionId(identity, "id");
        OneOf(identity, "fact", SessionCommandEvent.InputEcho, SessionCommandEvent.ControlAccepted,
            SessionCommandEvent.ControlRejected, SessionCommandEvent.DispatchSkipped, SessionCommandEvent.TurnSucceeded, SessionCommandEvent.TurnFailed,
            SessionCommandEvent.ProcessEnded);
        var fact = identity.GetProperty("fact").GetString()!;
        if (observed.SourceId != SessionCommandEvent.ObservationSource(commandId, fact))
            Invalid("The command observation source must identify the command and fact.");
        if (fact == SessionCommandEvent.DispatchSkipped)
        {
            Object(payload, ["Command"]);
            return true;
        }
        // The owner saw the process end with no result recorded for the command (8 December). It may say why, in a closed word.
        if (fact == SessionCommandEvent.ProcessEnded)
        {
            Object(payload, ["Command"], ["Ended"]);
            if (payload.TryGetProperty("Ended", out var ended))
            {
                Object(ended, ["reason"]);
                OneOf(ended, "reason", SessionCommandEvent.EndedAtTimeLimit, SessionCommandEvent.EndedStopped, SessionCommandEvent.EndedExited);
            }
            return true;
        }
        Object(payload, ["Command", "Native"]);
        var native = payload.GetProperty("Native");
        Object(native, ["session", "ordinal", "digest"]);
        Identifier(native, "session");
        Integer(native.GetProperty("ordinal"), 1);
        Text(native, "digest", 71);
        if (!IsFullSha256Digest(native.GetProperty("digest").GetString()))
            Invalid("A command observation needs a full lowercase native frame digest.");
        return true;
    }

    /// <summary>The Overseer's drafted follow-up on the work plan (W3): its fixed words and the permission it was sent under.</summary>
    private static void OverseerPlan(JsonElement command, JsonElement plan)
    {
        if (command.TryGetProperty("revision", out _) || command.TryGetProperty("Overseer", out _))
            Invalid("An Overseer plan follow-up carries no other grant or delivery.");
        Object(plan, ["plan", "open", "step", "received", "permission", "standing", "ordinal"], ["cap", "grant"]);
        Identifier(plan, "plan");
        var open = plan.GetProperty("open");
        if (open.ValueKind != JsonValueKind.Array || open.GetArrayLength() is < 1 or > OverseerPlanFollowUp.MaxOpen)
            Invalid("An Overseer plan follow-up names between one and the bounded number of open steps.");
        var previous = 0L;
        foreach (var step in open.EnumerateArray())
        {
            Integer(step, previous + 1, OverseerPlanFollowUp.MaxStep);
            previous = step.GetInt64();
        }
        Text(plan, "step", ContractLimits.MaxRevisionTextLength);
        var received = plan.GetProperty("received");
        if (received.ValueKind != JsonValueKind.Array || received.GetArrayLength() > OverseerPlanFollowUp.MaxReceived)
            Invalid("An Overseer plan follow-up quotes a bounded list of received items.");
        foreach (var item in received.EnumerateArray())
        {
            Object(item, ["key", "revision", "kind", "text"], ["scope"]);
            // A workspace item carries no scope; a task or a personal item names its own (W5).
            if (item.TryGetProperty("scope", out _)) OneOf(item, "scope", DecisionScope.Task, DecisionScope.Personal);
            Identifier(item, "key");
            Identifier(item, "revision");
            // A practice or a preference from any rung; a rule only when it was kept for the session's own task (W5).
            if (item.TryGetProperty("scope", out var scope) && scope.GetString() == DecisionScope.Task)
                OneOf(item, "kind", DecisionKind.Practice, DecisionKind.Preference, DecisionKind.Rule);
            else OneOf(item, "kind", DecisionKind.Practice, DecisionKind.Preference);
            Text(item, "text", ContractLimits.MaxRevisionTextLength);
        }
        _ = CanonicalActionId(plan, "permission");
        Boolean(plan, "standing");
        var standing = plan.GetProperty("standing").GetBoolean();
        // A standing permission's cap is 1 to 10 (7 December); without "cap" it is the 6 December cap of five.
        var cap = OverseerPlanFollowUp.StandingCap;
        if (plan.TryGetProperty("cap", out var chosen))
        {
            if (!standing) Invalid("Only a standing Overseer permission has a cap.");
            Integer(chosen, OverseerPermissionEvent.MinCap, OverseerPlanFollowUp.MaxCap);
            cap = chosen.GetInt32();
        }
        // A message under the owner's workspace permission names the recorded grant, and the grant's cap.
        if (plan.TryGetProperty("grant", out var grant))
        {
            Identifier(plan, "grant");
            if (!standing || !plan.TryGetProperty("cap", out _) ||
                !grant.GetString()!.StartsWith(OverseerPermissionEvent.SourcePrefix, StringComparison.Ordinal))
                Invalid("A message under a workspace permission is standing and names its recorded grant and cap.");
        }
        Integer(plan.GetProperty("ordinal"), 1, standing ? cap : 1);
        if (command.GetProperty("text").GetString() != OverseerPlanFollowUp.FromPayload(plan).Prompt)
            Invalid("An Overseer plan follow-up permits its drafted words only.");
    }

    private static Guid CanonicalActionId(JsonElement value, string name)
    {
        Text(value, name, 36);
        var text = value.GetProperty(name).GetString();
        if (!Guid.TryParseExact(text, "D", out var id) || id == Guid.Empty || text != id.ToString("D"))
            Invalid("Action ids must be nonempty canonical UUIDs.");
        return id;
    }
}
