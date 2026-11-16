using System.Text.Json;

namespace Constellate.Budget;

internal static class QuotaJson
{
    public const string Source = "Copilot account.getQuota (strict owned TCP)";

    public static BudgetReading Parse(JsonElement result, DateTimeOffset readAt)
    {
        try
        {
            ValidateStructure(result);
            var snapshots = Member(result, "quotaSnapshots", JsonValueKind.Object);
            var windows = new List<BudgetWindow>();
            foreach (var item in snapshots.EnumerateObject())
            {
                if (windows.Count == 32 || string.IsNullOrWhiteSpace(item.Name) || item.Name.Length > 256 || item.Name.Any(char.IsControl)) Invalid();
                var value = item.Value;
                var entitlement = Integer(value, "entitlementRequests");
                var used = Integer(value, "usedRequests");
                var remaining = Number(value, "remainingPercentage");
                var unlimited = Boolean(value, "isUnlimitedEntitlement");
                var overage = Number(value, "overage");
                var overageAllowed = Boolean(value, "overageAllowedWithExhaustedQuota");
                var usageAllowed = Boolean(value, "usageAllowedWithExhaustedQuota");
                DateTimeOffset? reset = null;
                if (value.TryGetProperty("resetDate", out var date) && date.ValueKind != JsonValueKind.Null)
                {
                    DateTimeOffset parsed = default;
                    if (date.ValueKind != JsonValueKind.String || !date.TryGetDateTimeOffset(out parsed)) Invalid();
                    reset = parsed;
                }
                var window = new BudgetWindow(item.Name, entitlement, used, remaining, reset, unlimited, overage, overageAllowed, usageAllowed);
                if (!BudgetPolicy.Valid(window)) Invalid();
                windows.Add(window);
            }
            return new(readAt, windows.AsReadOnly(), Source, FieldPresenceVerified: true, AccountScope: null);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or FormatException or OverflowException)
        { throw new InvalidDataException("Quota source data did not match the required schema."); }
    }

    public static void ValidateStructure(JsonElement value, int depth = 0)
    {
        if (depth > 16) Invalid();
        if (value.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in value.EnumerateObject())
            {
                if (!names.Add(item.Name)) Invalid();
                ValidateStructure(item.Value, depth + 1);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
            foreach (var item in value.EnumerateArray()) ValidateStructure(item, depth + 1);
    }

    private static JsonElement Member(JsonElement value, string name, JsonValueKind kind)
    {
        JsonElement member = default;
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(name, out member) || member.ValueKind != kind) Invalid();
        return member;
    }
    private static long Integer(JsonElement value, string name)
    {
        if (!Member(value, name, JsonValueKind.Number).TryGetInt64(out var number)) Invalid();
        return number;
    }
    private static double Number(JsonElement value, string name)
    {
        if (!Member(value, name, JsonValueKind.Number).TryGetDouble(out var number) || !double.IsFinite(number)) Invalid();
        return number;
    }
    private static bool Boolean(JsonElement value, string name)
    {
        JsonElement member = default;
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(name, out member) ||
            member.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) Invalid();
        return member.GetBoolean();
    }
    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    internal static void Invalid() => throw new InvalidDataException("Quota source data did not match the required schema.");
}
