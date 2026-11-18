using System.Text.Json;

namespace Constellate.Budget;

/// <summary>Literal extra-usage fields; no conversion to requests, overage permission or reset inventory.</summary>
public sealed record ClaudeExtraUsage(bool IsEnabled, double? MonthlyLimit, double? UsedCredits,
    double? Utilization, string? Currency);

public sealed record ClaudeUsageResult(BudgetReading Reading, ClaudeExtraUsage? ExtraUsage = null)
{
    /// <summary>True includes an explicitly empty model_scoped array; false means it was not reported.</summary>
    public bool ModelScopedWindowsReported { get; init; }
    public bool ProcessStarted { get; init; }
    public bool ProcessExited { get; init; }
    public bool PipesClosed { get; init; }
    public int? ExitCode { get; init; }
    public bool ForcedTermination { get; init; }
}

internal static class ClaudeUsageJson
{
    internal const string Source = "Claude Code get_usage (experimental control-only read)";
    private static readonly string[] FixedWindows = ["five_hour", "seven_day", "seven_day_oauth_apps", "seven_day_opus", "seven_day_sonnet"];

    internal static ClaudeUsageResult Unavailable(DateTimeOffset at) => new(new(at, [], Source, Available: false));

    internal static bool SubscriptionAccount(JsonElement response)
    {
        var account = Member(response, "account", JsonValueKind.Object);
        if (!account.TryGetProperty("apiProvider", out var provider) || provider.ValueKind != JsonValueKind.String ||
            provider.GetString() != "firstParty") return false;
        if (account.TryGetProperty("apiKeySource", out var key) && key.ValueKind != JsonValueKind.Null &&
            (key.ValueKind != JsonValueKind.String || key.GetString() is not ("none" or "oauth"))) return false;
        return true;
    }

    internal static ClaudeUsageResult Parse(JsonElement response, DateTimeOffset at)
    {
        QuotaJson.ValidateStructure(response);
        _ = Member(response, "session", JsonValueKind.Object); // Session totals are deliberately not account counters.
        var subscription = Member(response, "subscription_type");
        if (subscription.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)) Invalid();
        if (subscription.ValueKind == JsonValueKind.String) _ = Label(subscription, 64);
        var available = Boolean(Member(response, "rate_limits_available"));
        var limits = Member(response, "rate_limits");
        if (Member(response, "behaviors").ValueKind != JsonValueKind.Null) Invalid(); // skip_behaviors was requested.
        if (!available)
        {
            if (limits.ValueKind != JsonValueKind.Null) Invalid();
            return Unavailable(at);
        }
        if (subscription.ValueKind != JsonValueKind.String || limits.ValueKind != JsonValueKind.Object) Invalid();
        var windows = new List<BudgetWindow>();
        foreach (var key in FixedWindows)
            if (limits.TryGetProperty(key, out var value) && value.ValueKind != JsonValueKind.Null)
                windows.Add(Window(key, value));
        if (limits.TryGetProperty("model_scoped", out var models))
        {
            if (models.ValueKind != JsonValueKind.Array || models.GetArrayLength() > 32) Invalid();
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var model in models.EnumerateArray())
            {
                var label = Label(Member(model, "display_name"), 128);
                if (!names.Add(label)) Invalid();
                windows.Add(Window("model_scoped:" + label, model) with { DisplayLabel = label });
            }
        }
        ClaudeExtraUsage? extra = null;
        if (limits.TryGetProperty("extra_usage", out var spend) && spend.ValueKind != JsonValueKind.Null)
        {
            var enabled = Boolean(Member(spend, "is_enabled"));
            var monthly = Number(Member(spend, "monthly_limit"), percentage: false);
            var used = Number(Member(spend, "used_credits"), percentage: false);
            var utilization = Number(Member(spend, "utilization"), percentage: false);
            string? currency = null;
            if (spend.TryGetProperty("currency", out var unit) && unit.ValueKind != JsonValueKind.Null) currency = Label(unit, 16);
            extra = new(enabled, monthly, used, utilization, currency);
        }
        return new(new(at, windows.AsReadOnly(), Source, FieldPresenceVerified: true), extra)
        { ModelScopedWindowsReported = limits.TryGetProperty("model_scoped", out _) };
    }

    private static BudgetWindow Window(string key, JsonElement value)
    {
        var utilization = Number(Member(value, "utilization"), percentage: true);
        var resetValue = Member(value, "resets_at");
        DateTimeOffset? reset = null;
        if (resetValue.ValueKind != JsonValueKind.Null)
        {
            // Require a literal ISO date-time with an explicit offset; never use the machine's local zone.
            if (resetValue.ValueKind != JsonValueKind.String) Invalid();
            var text = resetValue.GetString()!;
            DateTimeOffset parsed = default;
            if (text.Length is < 20 or > 40 || text[10] != 'T' ||
                !(text.EndsWith('Z') || text.LastIndexOf('+') > 10 || text.LastIndexOf('-') > 10) ||
                !resetValue.TryGetDateTimeOffset(out parsed)) Invalid();
            reset = parsed;
        }
        return new(key, null, null, utilization is { } used ? 100 - used : null, reset, null, null, null, null);
    }

    internal static JsonElement Member(JsonElement value, string name, JsonValueKind? kind = null)
    {
        JsonElement result = default;
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(name, out result) ||
            kind is { } expected && result.ValueKind != expected) Invalid();
        return result;
    }

    private static bool Boolean(JsonElement value)
    {
        if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) Invalid();
        return value.GetBoolean();
    }

    private static double? Number(JsonElement value, bool percentage)
    {
        if (value.ValueKind == JsonValueKind.Null) return null;
        double number = default;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out number) || !double.IsFinite(number) ||
            percentage && number is < 0 or > 100) Invalid();
        return number;
    }

    private static string Label(JsonElement value, int maximum)
    {
        if (value.ValueKind != JsonValueKind.String) Invalid();
        var text = value.GetString()!;
        if (string.IsNullOrWhiteSpace(text) || text.Length > maximum || text.Any(char.IsControl)) Invalid();
        return text;
    }

    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    internal static void Invalid() => throw new InvalidDataException("Claude usage data did not match the required schema.");
}
