using Constellate.Contracts;

namespace Constellate.Budget;

public enum HandoverMove { None, Wait, HandOver, UseHeldReset, ContinuePaid }
public enum ResetObservationBasis { Reported, UserEntered }
public enum ResetObservationExpiry { NotReported, At, NonExpiring }

/// <summary>A trusted observation of this source session stopping on a limit, not a percentage inference.</summary>
public sealed record LimitStopObservation(DateTimeOffset ObservedAt, IReadOnlyList<string>? WindowKeys = null);

public sealed record HandoverSource(string SessionId, HarnessId Harness, bool? TaskUnfinished,
    BudgetReading? Allowance, LimitStopObservation? LimitStop = null, bool? PaidUsageEnabled = null);

/// <summary>TaskCapable is trusted support for this source-to-destination task route, not an account reader.</summary>
public sealed record HandoverDestination(string Id, HarnessId Harness, BudgetReading? Allowance,
    bool Attached = false, bool TaskCapable = false, bool? OrdinaryUsageAllowed = null);

/// <summary>Current-source inventory and its explicitly known scope; never reconstructed from detail rows.</summary>
public sealed record HeldResetObservation(HarnessId Harness, string Kind, long? Count,
    ResetObservationBasis Basis, DateTimeOffset ObservedAt, ResetObservationExpiry Expiry,
    DateTimeOffset? ExpiresAt, IReadOnlyList<string> WindowKeys);

public sealed record HandoverReason(string Code, string Message, string? Subject = null,
    DateTimeOffset? ObservedAt = null);

/// <summary>A proposal only. This result grants no launch, reset, payment or ledger authority.</summary>
public sealed record HandoverRecommendation(HandoverMove Move, bool Triggered, HandoverSource Source,
    DateTimeOffset EvaluatedAt, BudgetGauge SourceGauge, IReadOnlyList<HandoverReason> Reasons)
{
    public DateTimeOffset? WaitUntil { get; init; }
    public HandoverDestination? Destination { get; init; }
    public BudgetGauge? DestinationGauge { get; init; }
    public HeldResetObservation? Reset { get; init; }
}

/// <summary>Pure, ordered proposals from supplied observations. Performs no acquisition or action.</summary>
public static class HandoverPolicy
{
    public static HandoverRecommendation Recommend(HandoverSource source,
        IReadOnlyList<HandoverDestination> destinations, IReadOnlyList<HeldResetObservation> resets,
        DateTimeOffset now, TimeSpan maxAge)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destinations);
        ArgumentNullException.ThrowIfNull(resets);
        if (maxAge <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(maxAge));
        source = source with
        {
            Allowance = Snapshot(source.Allowance),
            LimitStop = source.LimitStop is { } stop
                ? stop with { WindowKeys = stop.WindowKeys is null ? null : Array.AsReadOnly(stop.WindowKeys.ToArray()) } : null
        };
        var gauge = Gauge(source.Allowance, now, maxAge);
        var reasons = new List<HandoverReason>();
        if (string.IsNullOrWhiteSpace(source.SessionId) || !Enum.IsDefined(source.Harness) || source.Harness == HarnessId.None)
            return Result(HandoverMove.None, false, "source-not-reported", "A known source session and harness are required.");
        if (source.TaskUnfinished is not true)
            return Result(HandoverMove.None, false, "task-not-unfinished", "An unfinished task is not reported.");
        var stopped = source.LimitStop is { } observed && observed.ObservedAt != default && observed.ObservedAt <= now;
        var high = gauge.UsedPercentage > 95;
        if (!stopped && !high)
            return Result(HandoverMove.None, false, "no-trigger", "No reported limit stop or fresh allowance above 95% used.");
        if (stopped) reasons.Add(new("limit-stop", "A limit stop was reported; recovery is not established.", source.SessionId, source.LimitStop!.ObservedAt));
        if (high) reasons.Add(new("above-95", "The tightest reported window is above 95% used.", gauge.Window!.Key, source.Allowance!.ReadAt));
        reasons.Add(new("observation-limits", "Allowance is an acquisition snapshot; backend freshness, coding-account match and task capacity are not verified.", source.SessionId, source.Allowance?.ReadAt));

        var windows = source.Allowance is { } reading && gauge.State != GaugeState.NotReported && CompleteWindows(reading)
            ? reading.Windows.Where(window => window.Unlimited is not true).ToArray() : null;
        var stopKeys = source.LimitStop?.WindowKeys;
        var knownStopScope = !stopped || ValidKeys(stopKeys);
        var constraints = new HashSet<string>(StringComparer.Ordinal);
        if (windows is not null)
            foreach (var window in windows.Where(window => window.RemainingPercentage < 5)) constraints.Add(window.Key);
        if (stopped && knownStopScope) constraints.UnionWith(stopKeys!);
        var knownScope = knownStopScope && constraints.Count > 0 && (!high || windows is not null);
        var restricting = windows?.Where(window => constraints.Contains(window.Key)).ToArray();
        if (knownScope && restricting is { Length: > 0 } && restricting.Length == constraints.Count &&
            source.Allowance!.ResetSemanticsVerified && restricting.All(window => window.ResetsAt > now && window.ResetsAt <= now.AddHours(1)))
        {
            var until = restricting.Max(window => window.ResetsAt!.Value);
            return Result(HandoverMove.Wait, true, "verified-reset-within-hour", "Every reported constraining window has a verified future reset within one hour. Waiting does not prove session recovery.")
                with { WaitUntil = until };
        }
        reasons.Add(new("wait-not-evidenced", "A verified reset within one hour for every constraining window is not reported."));

        foreach (var destination in destinations)
        {
            ArgumentNullException.ThrowIfNull(destination);
            var candidate = destination with { Allowance = Snapshot(destination.Allowance) };
            if (!Enum.IsDefined(candidate.Harness) || candidate.Harness == HarnessId.None || candidate.Harness == source.Harness ||
                !candidate.Attached || !candidate.TaskCapable || string.IsNullOrWhiteSpace(candidate.Id) || candidate.Id == source.SessionId)
            {
                reasons.Add(new("destination-unsupported", "A different attached and configured supported task destination is required.", candidate.Id));
                continue;
            }
            if (candidate.OrdinaryUsageAllowed is false)
            {
                reasons.Add(new("destination-denied", "Ordinary usage is explicitly denied for this destination.", candidate.Id, candidate.Allowance?.ReadAt));
                continue;
            }
            var candidateGauge = Gauge(candidate.Allowance, now, maxAge);
            if (candidateGauge.Window?.RemainingPercentage is not > 0 || candidate.Allowance is null || !CompleteWindows(candidate.Allowance))
            {
                reasons.Add(new("destination-room-unknown", "Fresh, complete allowance with positive tightest remaining percentage is not reported; task capacity remains unknown.", candidate.Id, candidate.Allowance?.ReadAt));
                continue;
            }
            if (candidate.OrdinaryUsageAllowed is null)
                reasons.Add(new("destination-permission-unknown", "Ordinary usage permission is not reported; a proposal grants no execution authority.", candidate.Id, candidate.Allowance.ReadAt));
            return Result(HandoverMove.HandOver, true, "supported-destination-room", "The first supported attached destination has fresh reported room; percentages do not guarantee task capacity.", candidate.Id, candidate.Allowance.ReadAt)
                with { Destination = candidate, DestinationGauge = candidateGauge };
        }
        reasons.Add(new("handover-not-evidenced", "No supported attached destination with fresh reported room is evidenced."));

        foreach (var reset in resets)
        {
            ArgumentNullException.ThrowIfNull(reset);
            if (reset.Harness != source.Harness || source.Harness is not (HarnessId.ClaudeCode or HarnessId.Codex) ||
                string.IsNullOrWhiteSpace(reset.Kind) || reset.Count is not > 0 ||
                !Enum.IsDefined(reset.Basis) || reset.ObservedAt > now || now - reset.ObservedAt > maxAge ||
                !(reset.Expiry == ResetObservationExpiry.NonExpiring && reset.ExpiresAt is null ||
                  reset.Expiry == ResetObservationExpiry.At && reset.ExpiresAt > now ||
                  reset.Harness == HarnessId.ClaudeCode && reset.Basis == ResetObservationBasis.UserEntered &&
                  reset.Expiry == ResetObservationExpiry.NotReported && reset.ExpiresAt is null) ||
                !knownScope || !ValidKeys(reset.WindowKeys) || !constraints.IsSubsetOf(reset.WindowKeys))
            {
                reasons.Add(new("reset-not-evidenced", "A current positive reset count with known expiry and coverage of the constraining scope is not evidenced.", reset.Kind, reset.ObservedAt));
                continue;
            }
            var retained = reset with { WindowKeys = Array.AsReadOnly(reset.WindowKeys.ToArray()) };
            if (retained.Expiry == ResetObservationExpiry.NotReported)
                reasons.Add(new("reset-expiry-unknown", "User-entered expiry is not reported; verify this balance in vendor usage before spending.", retained.Kind, retained.ObservedAt));
            return Result(HandoverMove.UseHeldReset, true, "held-reset", "A held reset is evidenced for the current constraining scope. Spending and recovery require separate confirmation.", retained.Kind, retained.ObservedAt)
                with { Reset = retained };
        }
        reasons.Add(new("held-reset-unavailable", "No currently evidenced held reset is available for this source scope."));
        if (source.PaidUsageEnabled is true)
            return Result(HandoverMove.ContinuePaid, true, "paid-explicitly-enabled", "Paid continuation is explicitly enabled; no cost or task-capacity guarantee is reported.");
        return Result(HandoverMove.None, true, "no-evidenced-move", "No move is evidenced. Paid continuation has not been explicitly enabled.");

        HandoverRecommendation Result(HandoverMove move, bool triggered, string code, string message,
            string? subject = null, DateTimeOffset? at = null)
        {
            reasons.Add(new(code, message, subject, at));
            return new(move, triggered, source, now, gauge, reasons.AsReadOnly());
        }
    }

    private static BudgetReading? Snapshot(BudgetReading? reading) => reading is null ? null :
        reading with { Windows = Array.AsReadOnly(reading.Windows.ToArray()) };

    private static BudgetGauge Gauge(BudgetReading? reading, DateTimeOffset now, TimeSpan maxAge) => reading is null
        ? new(GaugeState.NotReported, null, null, null, null, "Allowance not reported.") : BudgetPolicy.Gauge(reading, now, maxAge);

    private static bool CompleteWindows(BudgetReading reading) => reading.Windows.Count > 0 &&
        reading.Windows.Select(window => window.Key).Distinct(StringComparer.Ordinal).Count() == reading.Windows.Count &&
        reading.Windows.All(window => BudgetPolicy.Valid(window) && (window.Unlimited is true || window.RemainingPercentage is not null));

    private static bool ValidKeys(IReadOnlyList<string>? keys) => keys is { Count: > 0 and <= 64 } &&
        keys.All(key => !string.IsNullOrWhiteSpace(key)) && keys.Distinct(StringComparer.Ordinal).Count() == keys.Count;
}
