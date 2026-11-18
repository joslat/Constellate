using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

internal sealed record EnteredResetBalance(string Kind, long? Count, string Expiry, DateTimeOffset? ExpiresAt,
    DateTimeOffset EnteredAt, long Sequence);

/// <summary>Canonical settings at the displayed fence, independent of current vendor allowance.</summary>
internal static class EnteredResetBalances
{
    internal static readonly string[] Kinds = ["five-hour", "weekly", "fable"];
    internal static string Label(string kind) => kind switch { "five-hour" => "5-hour resets", "weekly" => "Weekly resets", _ => "Fable resets" };

    internal static IReadOnlyDictionary<string, EnteredResetBalance> At(ReplayDocument document, long throughSequence)
    {
        var result = new Dictionary<string, EnteredResetBalance>(StringComparer.Ordinal);
        foreach (var record in document.Records.TakeWhile(record => record.Event.Seq <= throughSequence))
        {
            var observed = record.Event;
            if (record.Metadata.Projection != ProjectionDisposition.Applied || observed.Kind != SceneKind.SettingsChanged ||
                !observed.Payload.TryGetProperty("resetBalanceProtocol", out var protocol) ||
                protocol.ValueKind != JsonValueKind.String || protocol.GetString() != "claude-user-reset-v1" ||
                !SceneEventValidation.ValidatePayload(observed)) continue;
            var balance = observed.Payload.GetProperty("ResetBalance");
            var kind = balance.GetProperty("kind").GetString()!;
            result[kind] = new(kind, balance.GetProperty("count").ValueKind == JsonValueKind.Null ? null : balance.GetProperty("count").GetInt64(),
                balance.GetProperty("expiry").GetString()!, balance.GetProperty("expiresAt").ValueKind == JsonValueKind.Null ? null : balance.GetProperty("expiresAt").GetDateTimeOffset(),
                balance.GetProperty("enteredAt").GetDateTimeOffset(), observed.Seq);
        }
        return result;
    }
}
