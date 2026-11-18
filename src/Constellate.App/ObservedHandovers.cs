using System.Collections.ObjectModel;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

public sealed record ObservedHandover(string Id, string From, string To, JsonElement Details, DateTimeOffset RequestedAt,
    string? ContextSourceId = null, IReadOnlyList<string>? RequiredKeys = null, DateTimeOffset? ConfirmedAt = null);

/// <summary>Applied recognized receipts at the selected fence. Context issuance is not a rule packet.</summary>
internal static class ObservedHandovers
{
    internal static IReadOnlyDictionary<string, ObservedHandover> At(ReplayDocument document, long sequence)
    {
        var result = new Dictionary<string, ObservedHandover>(StringComparer.Ordinal);
        foreach (var record in document.Records.Where(record => record.Event.Seq <= sequence && record.Metadata.Projection == ProjectionDisposition.Applied))
        {
            var observed = record.Event; var payload = observed.Payload;
            if (!SceneEventValidation.ValidatePayload(observed) || !payload.TryGetProperty("handoverProtocol", out var protocol) ||
                protocol.ValueKind != JsonValueKind.String || protocol.GetString() != "handover-v1") continue;
            var handoff = payload.GetProperty("Handoff"); var id = handoff.GetProperty("id").GetString()!;
            if (observed.Kind == SceneKind.HandoffRequested)
                result.TryAdd(id, new(id, handoff.GetProperty("from").GetString()!, handoff.GetProperty("to").GetString()!, handoff.Clone(), observed.At));
            else if (result.TryGetValue(id, out var prior) && observed.Session == prior.To)
            {
                if (observed.Kind == SceneKind.ToolReturned && payload.TryGetProperty("tool", out var tool) && tool.GetString() == "read_handover")
                    result[id] = prior with { ContextSourceId = observed.SourceId,
                        RequiredKeys = Array.AsReadOnly(payload.GetProperty("requiredKeys").EnumerateArray().Select(key => key.GetString()!).ToArray()) };
                else if (observed.Kind == SceneKind.SessionContinued && prior.ContextSourceId is { } context &&
                    payload.GetProperty("Context").GetProperty("sourceId").GetString() == context)
                    result[id] = prior with { ConfirmedAt = observed.At };
            }
        }
        return new ReadOnlyDictionary<string, ObservedHandover>(result);
    }
}
