using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    private static bool Handover(SceneEvent observed)
    {
        RequireSession(observed);
        if (observed.How != Observed.Observed || observed.At == default)
            Invalid("Hand-over requires a captured observed timestamp.");
        var payload = observed.Payload;
        OneOf(payload, "handoverProtocol", "handover-v1");
        switch (observed.Kind)
        {
            case SceneKind.HandoffRequested:
                Object(payload, ["handoverProtocol", "Handoff"]);
                var request = payload.GetProperty("Handoff");
                Object(request, ["id", "task", "goal", "from", "to", "targetHarness", "Git", "note", "transcript"]);
                foreach (var name in new[] { "id", "task", "from", "to" }) Identifier(request, name);
                Text(request, "goal", ContractLimits.MaxRevisionTextLength);
                OneOf(request, "targetHarness", "Copilot", "ClaudeCode", "Codex");
                if (request.GetProperty("from").GetString() != observed.Session ||
                    request.GetProperty("to").GetString() == observed.Session ||
                    request.GetProperty("targetHarness").GetString() == observed.Harness.ToString())
                    Invalid("Hand-over requires its source and a distinct recipient/harness.");
                var git = request.GetProperty("Git");
                Object(git, ["repository", "folder", "branch", "commit", "dirty", "dirtyOverride"]);
                Identifier(git, "repository"); CheckoutLabel(git, "folder", folder: true); CheckoutLabel(git, "branch", folder: false);
                Text(git, "commit", 64);
                var commit = git.GetProperty("commit").GetString()!;
                if (commit.Length is not (40 or 64) || !commit.All(Uri.IsHexDigit)) Invalid("A complete Git commit identity is required.");
                Boolean(git, "dirty"); Boolean(git, "dirtyOverride");
                if (git.GetProperty("dirty").GetBoolean() && !git.GetProperty("dirtyOverride").GetBoolean())
                    Invalid("Uncommitted files require explicit action-specific consent.");
                var note = request.GetProperty("note");
                if (note.ValueKind != JsonValueKind.String || note.GetString()!.Length > 4096 ||
                    note.GetString()!.Any(character => char.IsControl(character) && character is not ('\r' or '\n' or '\t')))
                    Invalid("A bounded exact hand-over note is required.");
                var transcript = request.GetProperty("transcript");
                if (transcript.ValueKind != JsonValueKind.Null)
                {
                    Object(transcript, ["source", "reference"]);
                    OneOf(transcript, "source", observed.Harness.ToString());
                    Text(transcript, "reference", 2048);
                    if (transcript.GetProperty("reference").GetString()!.Any(char.IsControl)) Invalid("Invalid transcript reference.");
                }
                break;
            case SceneKind.ToolReturned:
                Object(payload, ["handoverProtocol", "tool", "Handoff", "requiredKeys", "basis"]);
                OneOf(payload, "tool", "read_handover"); OneOf(payload, "basis", "tool returned");
                IdObject(payload.GetProperty("Handoff"));
                var keys = payload.GetProperty("requiredKeys");
                if (keys.ValueKind != JsonValueKind.Array || keys.GetArrayLength() > ContractLimits.MaxPacketRevisions)
                    Invalid("Hand-over context requires a bounded key set.");
                var seenKeys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var key in keys.EnumerateArray())
                {
                    if (key.ValueKind != JsonValueKind.String) Invalid("A decision key is required.");
                    Identifier(key.GetString());
                    if (!seenKeys.Add(key.GetString()!)) Invalid("Hand-over keys must be distinct.");
                }
                break;
            case SceneKind.SessionContinued:
                Object(payload, ["handoverProtocol", "Handoff", "Context", "Packets", "basis"]);
                OneOf(payload, "basis", "tool returned"); IdObject(payload.GetProperty("Handoff"));
                var context = payload.GetProperty("Context");
                Object(context, ["sourceId"]); Identifier(context, "sourceId");
                if (!context.GetProperty("sourceId").GetString()!.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal))
                    Invalid("Hand-over context requires its host receipt identity.");
                var packets = payload.GetProperty("Packets");
                if (packets.ValueKind != JsonValueKind.Array || packets.GetArrayLength() > ContractLimits.MaxPacketRevisions)
                    Invalid("Hand-over requires bounded recipient packet references.");
                var packetKeys = new HashSet<string>(StringComparer.Ordinal); var packetIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var packet in packets.EnumerateArray())
                {
                    Object(packet, ["key", "id"]); Identifier(packet, "key"); Identifier(packet, "id");
                    if (!packetKeys.Add(packet.GetProperty("key").GetString()!) || !packetIds.Add(packet.GetProperty("id").GetString()!))
                        Invalid("Hand-over packet/key references must be distinct.");
                }
                break;
            default: Invalid("Hand-over is not defined for this event kind."); break;
        }
        return true;
    }
}
