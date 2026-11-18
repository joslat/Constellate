using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    private static bool EnteredResetBalance(SceneEvent observed)
    {
        var payload = observed.Payload;
        if (observed.Kind != SceneKind.SettingsChanged || observed.Harness != HarnessId.ClaudeCode ||
            observed.Session is not null || observed.How != Observed.Observed || observed.At == default)
            Invalid("Entered reset balances require a sessionless Claude settings capture.");
        Object(payload, ["resetBalanceProtocol", "ResetBalance"]);
        OneOf(payload, "resetBalanceProtocol", "claude-user-reset-v1");
        var balance = payload.GetProperty("ResetBalance");
        Object(balance, ["kind", "count", "expiry", "expiresAt", "basis", "enteredAt"]);
        OneOf(balance, "kind", "five-hour", "weekly", "fable");
        OneOf(balance, "basis", "user-entered");
        OneOf(balance, "expiry", "not-reported", "at", "non-expiring");
        if (!ResetBalanceTimestamp(balance, "enteredAt").EqualsExact(observed.At))
            Invalid("The entry timestamp must exactly match its captured envelope timestamp.");
        var count = balance.GetProperty("count");
        if (count.ValueKind != JsonValueKind.Null) Integer(count, 0);
        if (IsString(balance, "expiry", "at"))
            _ = ResetBalanceTimestamp(balance, "expiresAt");
        else if (balance.GetProperty("expiresAt").ValueKind != JsonValueKind.Null)
            Invalid("Only a dated expiry can carry an expiry timestamp.");
        if (count.ValueKind == JsonValueKind.Null && !IsString(balance, "expiry", "not-reported"))
            Invalid("Clearing an entered balance must also clear its expiry.");
        return true;
    }

    private static DateTimeOffset ResetBalanceTimestamp(JsonElement value, string name)
    {
        var timestamp = Timestamp(value, name);
        var text = value.GetProperty(name).GetString()!;
        if (!text.EndsWith('Z') && !(text.Length >= 6 && text[^6] is '+' or '-' && text[^3] == ':'))
            Invalid("A reset timestamp must include an explicit UTC offset.");
        return timestamp;
    }
}
