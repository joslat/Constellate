using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Constellate.Budget;

public sealed record CodexQuotaWindow(int UsedPercent, long? DurationMinutes, long? ResetsAt);
public sealed record CodexCredits(bool HasCredits, bool Unlimited, string? Balance);
public sealed record CodexIndividualLimit(string Limit, string Used, int RemainingPercent, long ResetsAt);
public sealed record CodexAllowanceBucket(string? LimitId, string? DisplayLabel, CodexQuotaWindow? Primary,
    CodexQuotaWindow? Secondary, CodexCredits? Credits, bool? SpendControlReached,
    CodexIndividualLimit? IndividualLimit, string? RateLimitReachedType);
public sealed record CodexResetCredit(string Id, string ResetType, string Status, long GrantedAt,
    bool ExpiresAtReported, long? ExpiresAt, string? Title, string? Description);
public sealed record CodexResetCredits(long AvailableCount, bool DetailsReported, IReadOnlyList<CodexResetCredit>? Credits);
public sealed record CodexProcessFacts(bool Started, bool Exited, bool PipesClosed, int? ExitCode, bool ForcedTermination);
public sealed record CodexUsageResult(BudgetReading Reading)
{
    public CodexAllowanceBucket? Legacy { get; init; }
    public bool BucketMapReported { get; init; }
    public IReadOnlyDictionary<string, CodexAllowanceBucket>? Buckets { get; init; }
    public bool? OrdinaryUsageAllowed { get; init; }
    public bool ResetCreditsReported { get; init; }
    public CodexResetCredits? ResetCredits { get; init; }
    public CodexProcessFacts? InventoryProcess { get; init; }
    public CodexProcessFacts? UsageProcess { get; init; }
}

internal static class CodexUsageJson
{
    internal const string Source = "Codex account/rateLimits/read (control-only read)";
    internal static CodexUsageResult Unavailable(DateTimeOffset at) => new(new(at, [], Source, Available: false));

    internal static CodexUsageResult Parse(JsonElement result, DateTimeOffset at)
    {
        QuotaJson.ValidateStructure(result);
        var legacy = Bucket(Member(result, "rateLimits", JsonValueKind.Object));
        var mapReported = result.TryGetProperty("rateLimitsByLimitId", out var map);
        Dictionary<string, CodexAllowanceBucket>? buckets = null;
        if (mapReported && map.ValueKind != JsonValueKind.Null)
        {
            if (map.ValueKind != JsonValueKind.Object) Invalid();
            buckets = new(StringComparer.Ordinal);
            foreach (var entry in map.EnumerateObject())
            {
                if (buckets.Count >= 32) Invalid();
                ValidateText(entry.Name, 128);
                buckets.Add(entry.Name, Bucket(entry.Value));
            }
        }
        var windows = new List<BudgetWindow>();
        // The multi-bucket view owns gauge windows when nonempty; the legacy view remains metadata.
        if (buckets is { Count: > 0 }) foreach (var entry in buckets) AddWindows(entry.Key, entry.Value);
        else AddWindows("legacy", legacy);
        string? scope = null;
        if (OptionalText(result, "accountId", 512) is { } account)
            scope = "codex-sha256:" + Convert.ToHexString(SHA256.HashData(new UTF8Encoding(false, true).GetBytes(account)));
        var resetReported = result.TryGetProperty("rateLimitResetCredits", out var reset);
        return new(new(at, windows.AsReadOnly(), Source, FieldPresenceVerified: true, AccountScope: scope))
        {
            Legacy = legacy, BucketMapReported = mapReported,
            Buckets = buckets is null ? null : new System.Collections.ObjectModel.ReadOnlyDictionary<string, CodexAllowanceBucket>(buckets),
            OrdinaryUsageAllowed = OptionalBoolean(result, "ordinaryUsageAllowed"), ResetCreditsReported = resetReported,
            ResetCredits = !resetReported || reset.ValueKind == JsonValueKind.Null ? null : Resets(reset)
        };

        void AddWindows(string id, CodexAllowanceBucket bucket)
        {
            if (bucket.Primary is { } primary) Add("primary", primary);
            if (bucket.Secondary is { } secondary) Add("secondary", secondary);
            void Add(string name, CodexQuotaWindow window)
            {
                DateTimeOffset? resetAt = window.ResetsAt is { } timestamp ? DateTimeOffset.FromUnixTimeSeconds(timestamp) : null;
                windows.Add(new("bucket:" + id + "/" + name, null, null, 100 - window.UsedPercent, resetAt, null, null, null, null)
                { DisplayLabel = bucket.DisplayLabel });
            }
        }
    }

    private static CodexAllowanceBucket Bucket(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object) Invalid();
        CodexQuotaWindow? Window(string name)
        {
            if (!value.TryGetProperty(name, out var raw) || raw.ValueKind == JsonValueKind.Null) return null;
            var used = Int32(Member(raw, "usedPercent"));
            if (used is < 0 or > 100) Invalid();
            var duration = OptionalInteger(raw, "windowDurationMins");
            if (duration < 0) Invalid();
            var reset = OptionalInteger(raw, "resetsAt");
            if (reset is < -62_135_596_800 or > 253_402_300_799) Invalid();
            return new(used, duration, reset);
        }
        CodexCredits? credits = null;
        if (value.TryGetProperty("credits", out var rawCredits) && rawCredits.ValueKind != JsonValueKind.Null)
            credits = new(Boolean(Member(rawCredits, "hasCredits")), Boolean(Member(rawCredits, "unlimited")), OptionalText(rawCredits, "balance", 128));
        CodexIndividualLimit? individual = null;
        if (value.TryGetProperty("individualLimit", out var limit) && limit.ValueKind != JsonValueKind.Null)
            individual = new(Text(Member(limit, "limit"), 128), Text(Member(limit, "used"), 128), Int32(Member(limit, "remainingPercent")), Integer(Member(limit, "resetsAt")));
        var reached = OptionalText(value, "rateLimitReachedType", 64);
        if (reached is not (null or "rate_limit_reached" or "workspace_owner_credits_depleted" or "workspace_member_credits_depleted" or
            "workspace_owner_usage_limit_reached" or "workspace_member_usage_limit_reached")) Invalid();
        return new(OptionalText(value, "limitId", 128), OptionalText(value, "limitName", 256), Window("primary"), Window("secondary"),
            credits, OptionalBoolean(value, "spendControlReached"), individual, reached);
    }

    private static CodexResetCredits Resets(JsonElement value)
    {
        var count = Integer(Member(value, "availableCount")); if (count < 0) Invalid();
        var detailsReported = value.TryGetProperty("credits", out var details);
        List<CodexResetCredit>? rows = null;
        if (detailsReported && details.ValueKind != JsonValueKind.Null)
        {
            if (details.ValueKind != JsonValueKind.Array || details.GetArrayLength() > 128) Invalid();
            rows = []; var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in details.EnumerateArray())
            {
                var id = Text(Member(row, "id"), 256); if (!ids.Add(id)) Invalid();
                var type = Text(Member(row, "resetType"), 64); if (type is not ("codexRateLimits" or "unknown")) Invalid();
                var status = Text(Member(row, "status"), 64); if (status is not ("available" or "redeeming" or "redeemed" or "unknown")) Invalid();
                var expiryReported = row.TryGetProperty("expiresAt", out _);
                rows.Add(new(id, type, status, Integer(Member(row, "grantedAt")), expiryReported, OptionalInteger(row, "expiresAt"),
                    OptionalText(row, "title", 256), OptionalText(row, "description", 1024)));
            }
        }
        return new(count, detailsReported, rows?.AsReadOnly());
    }

    internal static JsonElement Member(JsonElement value, string name, JsonValueKind? kind = null)
    {
        JsonElement member = default;
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(name, out member) || kind is { } expected && member.ValueKind != expected) Invalid();
        return member;
    }
    private static int Int32(JsonElement value)
    { if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number)) Invalid(); return value.GetInt32(); }
    private static long Integer(JsonElement value)
    { if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var number)) Invalid(); return value.GetInt64(); }
    private static long? OptionalInteger(JsonElement value, string name) => !value.TryGetProperty(name, out var raw) || raw.ValueKind == JsonValueKind.Null ? null : Integer(raw);
    private static bool Boolean(JsonElement value)
    { if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) Invalid(); return value.GetBoolean(); }
    private static bool? OptionalBoolean(JsonElement value, string name) => !value.TryGetProperty(name, out var raw) || raw.ValueKind == JsonValueKind.Null ? null : Boolean(raw);
    private static string? OptionalText(JsonElement value, string name, int maximum) => !value.TryGetProperty(name, out var raw) || raw.ValueKind == JsonValueKind.Null ? null : Text(raw, maximum);
    private static string Text(JsonElement value, int maximum)
    { if (value.ValueKind != JsonValueKind.String) Invalid(); var text = value.GetString()!; ValidateText(text, maximum); return text; }
    private static void ValidateText(string text, int maximum)
    { if (string.IsNullOrWhiteSpace(text) || text.Length > maximum || text.Any(char.IsControl)) Invalid(); _ = new UTF8Encoding(false, true).GetBytes(text); }
    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    internal static void Invalid() => throw new InvalidDataException("Codex usage data did not match the required schema.");
}
