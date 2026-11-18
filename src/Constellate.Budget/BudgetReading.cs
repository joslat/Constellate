namespace Constellate.Budget;

/// <summary>Literal allowance observations. Null means not reported, independently for each field.</summary>
public sealed record BudgetWindow(string Key, long? EntitlementRequests, long? UsedRequests,
    double? RemainingPercentage, DateTimeOffset? ResetsAt, bool? Unlimited, double? Overage,
    bool? OverageAllowed, bool? UsageAllowedWhenExhausted)
{
    /// <summary>An optional literal source label, independent of a canonical model identity.</summary>
    public string? DisplayLabel { get; init; }
}

public sealed record BudgetReading(DateTimeOffset ReadAt, IReadOnlyList<BudgetWindow> Windows,
    string Source = "Copilot account.getQuota", bool Available = true, bool FieldPresenceVerified = false,
    string? AccountScope = null)
{
    /// <summary>Explicit source-semantic attestation, separate from the presence of reset fields.</summary>
    public bool ResetSemanticsVerified { get; init; }
}

public enum GaugeState { NotReported, Plenty, Low }

public sealed record BudgetGauge(GaugeState State, BudgetWindow? Window, double? UsedPercentage,
    long? UsedBefore, long? AddedSinceStart, string? Notice)
{
    /// <summary>A verified future reset; Window retains the literal, potentially unverified source date.</summary>
    public DateTimeOffset? UsableResetAt { get; init; }
}

/// <summary>Presentation policy independent of the SDK, app and ledger.</summary>
public static class BudgetPolicy
{
    public static BudgetGauge Gauge(BudgetReading current, DateTimeOffset now, TimeSpan maxAge,
        BudgetReading? baseline = null)
    {
        if (maxAge <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(maxAge));
        if (!current.Available || current.ReadAt > now || now - current.ReadAt > maxAge)
            return new(GaugeState.NotReported, null, null, null, null, "Current allowance not reported.");
        if (!current.FieldPresenceVerified)
            return new(GaugeState.NotReported, null, null, null, null, "Source field presence not confirmed.");
        var window = current.Windows.Where(Valid).Where(item => item.Unlimited is not true && item.RemainingPercentage is not null)
            .OrderBy(item => item.RemainingPercentage).ThenBy(item => item.Key, StringComparer.Ordinal).FirstOrDefault();
        if (window is not { RemainingPercentage: { } remaining })
            return new(GaugeState.NotReported, null, null, null, null,
                current.Windows.Any(item => Valid(item) && item.Unlimited is true) ? "Unlimited entitlement reported; no percentage gauge." : "Allowance not reported.");
        var percentage = 100 - remaining;
        var usableReset = current.ResetSemanticsVerified && window.ResetsAt > now ? window.ResetsAt : null;
        long? before = null;
        long? added = null;
        if (baseline is { Available: true, FieldPresenceVerified: true, ResetSemanticsVerified: true } &&
            baseline.ReadAt <= current.ReadAt && usableReset is not null && !string.IsNullOrWhiteSpace(current.AccountScope) &&
            baseline.AccountScope == current.AccountScope && baseline.Source == current.Source)
        {
            var priors = baseline.Windows.Where(item => item.Key == window.Key).Take(2).ToArray();
            var prior = priors.Length == 1 ? priors[0] : null;
            if (prior is not null && Valid(prior) && prior.Unlimited is false && window.Unlimited is false && prior.ResetsAt == window.ResetsAt &&
                prior.EntitlementRequests is { } entitlement && window.EntitlementRequests == entitlement &&
                prior.UsedRequests is { } priorUsed && window.UsedRequests is { } used && priorUsed <= used)
            {
                before = priorUsed;
                added = used - priorUsed;
            }
        }
        // Exhaustion is not proof that a session stopped. The connector reports that separately.
        return new(percentage >= 80 ? GaugeState.Low : GaugeState.Plenty, window, percentage, before, added,
            "Allowance reported at acquisition; backend freshness not verified. " +
            (added is not null ? "Account-wide change; concurrent sessions may be included." : "Session share not reported."))
        { UsableResetAt = usableReset };
    }

    public static bool Valid(BudgetWindow window) => !string.IsNullOrWhiteSpace(window.Key) &&
        (window.RemainingPercentage is not { } remaining || double.IsFinite(remaining) && remaining is >= 0 and <= 100) &&
        (window.Overage is not { } overage || double.IsFinite(overage) && overage >= 0) &&
        (window.UsedRequests is not { } used || used >= 0) &&
        (window.EntitlementRequests is not { } entitlement || entitlement >= (window.Unlimited is true ? -1 : 0));
}
