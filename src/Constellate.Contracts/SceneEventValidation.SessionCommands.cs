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
            Object(command, ["id", "action"], ["text", "target", "revision", "Overseer"]);
            var id = CanonicalActionId(command, "id");
            OneOf(command, "action", SessionCommandEvent.FollowUp, SessionCommandEvent.Interrupt);
            if (IsString(command, "action", SessionCommandEvent.FollowUp))
            {
                Object(command, ["id", "action", "text"], ["revision", "Overseer"]);
                Text(command, "text", ContractLimits.MaxTaskBriefLength);
                if (command.TryGetProperty("revision", out _)) Identifier(command, "revision");
                if (command.TryGetProperty("Overseer", out var grant))
                {
                    Object(grant, ["key", "revision", "earlierPacket", "initialization"]);
                    foreach (var field in new[] { "key", "revision", "earlierPacket", "initialization" }) Identifier(grant, field);
                    if (command.TryGetProperty("revision", out _) || command.GetProperty("text").GetString() != OverseerRuleRead.FromPayload(grant).Prompt)
                        Invalid("An Overseer grant permits the exact rule lookup only.");
                }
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
        Object(payload, ["Command"], ["Native"]);
        var identity = payload.GetProperty("Command");
        Object(identity, ["id", "fact"]);
        var commandId = CanonicalActionId(identity, "id");
        OneOf(identity, "fact", SessionCommandEvent.InputEcho, SessionCommandEvent.ControlAccepted,
            SessionCommandEvent.ControlRejected, SessionCommandEvent.DispatchSkipped, SessionCommandEvent.TurnSucceeded, SessionCommandEvent.TurnFailed);
        var fact = identity.GetProperty("fact").GetString()!;
        if (observed.SourceId != SessionCommandEvent.ObservationSource(commandId, fact))
            Invalid("The command observation source must identify the command and fact.");
        if (fact == SessionCommandEvent.DispatchSkipped)
        {
            Object(payload, ["Command"]);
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

    private static Guid CanonicalActionId(JsonElement value, string name)
    {
        Text(value, name, 36);
        var text = value.GetProperty(name).GetString();
        if (!Guid.TryParseExact(text, "D", out var id) || id == Guid.Empty || text != id.ToString("D"))
            Invalid("Action ids must be nonempty canonical UUIDs.");
        return id;
    }
}
