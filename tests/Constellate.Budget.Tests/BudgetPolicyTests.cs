using GitHub.Copilot.Rpc;
using System.Text.Json;
using Xunit;

#pragma warning disable GHCP001 // Pinned experimental quota DTO acceptance; production domain is SDK-independent.

namespace Constellate.Budget.Tests;

public sealed class BudgetPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 16, 12, 0, 0, TimeSpan.Zero);
    private static BudgetWindow Window(string key = "premium_interactions", long used = 20, double remaining = 80) =>
        new(key, 100, used, remaining, Now.AddDays(14), false, 0, false, false);
    private static BudgetReading Complete(DateTimeOffset at, IReadOnlyList<BudgetWindow> windows, bool available = true) =>
        new(at, windows, Available: available, FieldPresenceVerified: true, AccountScope: "synthetic-account")
        { ResetSemanticsVerified = true }; // This trusted fixture explicitly attests the synthetic period.
    private static BudgetGauge Gauge(BudgetReading current, BudgetReading? baseline = null) =>
        BudgetPolicy.Gauge(current, Now, TimeSpan.FromMinutes(5), baseline);

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void FreshReportedPercentageIsNotHiddenSolelyByAnElapsedReset(int resetMinutes)
    {
        var raw = Window(remaining: 40) with { ResetsAt = Now.AddMinutes(resetMinutes) };
        var reading = Complete(Now, [raw]) with { ResetSemanticsVerified = false };
        var gauge = Gauge(reading);

        Assert.Equal(GaugeState.Plenty, gauge.State);
        Assert.Equal(60, gauge.UsedPercentage);
        Assert.Same(raw, gauge.Window);
        Assert.Equal(Now.AddMinutes(resetMinutes), raw.ResetsAt);
        Assert.Null(gauge.UsableResetAt);
        Assert.Contains("reported at acquisition", gauge.Notice);
    }

    [Theory]
    [InlineData(21, GaugeState.Plenty)]
    [InlineData(20, GaugeState.Low)]
    [InlineData(0, GaugeState.Low)]
    public void TightestReportedWindowSelectsTheGaugeWithoutClaimingASessionStopped(double remaining, GaugeState state)
    {
        var reading = Complete(Now, [Window("chat", remaining: 90), Window(remaining: remaining)]);
        var gauge = Gauge(reading);
        Assert.Equal("premium_interactions", gauge.Window!.Key);
        Assert.Equal(100 - remaining, gauge.UsedPercentage);
        Assert.Equal(state, gauge.State);
    }

    [Theory]
    [InlineData(-6, true)]
    [InlineData(1, true)]
    [InlineData(0, false)]
    public void UnavailableStaleAndFutureReadingsNeverBecomeZeroUsage(int minutes, bool available)
    {
        var gauge = Gauge(Complete(Now.AddMinutes(minutes), [Window()], available));
        Assert.Equal(GaugeState.NotReported, gauge.State);
        Assert.Null(gauge.UsedPercentage);
        Assert.Null(gauge.AddedSinceStart);
        Assert.Null(gauge.UsableResetAt);
    }

    [Fact]
    public void UnlimitedOrInvalidValuesHaveNoPercentageGauge()
    {
        Assert.Equal(GaugeState.NotReported, Gauge(Complete(Now, [Window() with { Unlimited = true, EntitlementRequests = -1 }])).State);
        Assert.Equal(GaugeState.NotReported, Gauge(Complete(Now, [Window() with { RemainingPercentage = double.NaN }])).State);
        Assert.Equal(GaugeState.NotReported, Gauge(Complete(Now, [])).State);
    }

    [Fact]
    public void ExplicitUnlimitedFlagWithZeroEntitlementIsPreservedWithoutPercentage()
    {
        // The actual pinned runtime reports unlimited chat/completions with entitlement0, not-1.
        var unlimited = Gauge(Complete(Now, [Window() with { Unlimited = true, EntitlementRequests = 0 }]));
        Assert.Contains("Unlimited", unlimited.Notice);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(false, -1)]
    [InlineData(false, 0)]
    [InlineData(false, 60)]
    [InlineData(true, null)]
    [InlineData(true, -1)]
    [InlineData(true, 0)]
    [InlineData(true, 60)]
    public void ResetConfidenceControlsOnlyUsableResetAndPeriodDelta(bool verified, int? resetMinutes)
    {
        var raw = Window(used: 25, remaining: 75) with { ResetsAt = resetMinutes is { } minutes ? Now.AddMinutes(minutes) : null };
        var current = Complete(Now, [raw]) with { ResetSemanticsVerified = verified };
        var baseline = Complete(Now.AddMinutes(-2), [raw with { UsedRequests = 10 }]) with { ResetSemanticsVerified = verified };
        var gauge = Gauge(current, baseline);

        Assert.Equal(25, gauge.UsedPercentage);
        Assert.Same(raw, gauge.Window);
        Assert.Contains("backend freshness not verified", gauge.Notice);
        if (verified && resetMinutes > 0)
        {
            Assert.Equal(raw.ResetsAt, gauge.UsableResetAt);
            Assert.Equal(10, gauge.UsedBefore); Assert.Equal(15, gauge.AddedSinceStart);
        }
        else
        {
            Assert.Null(gauge.UsableResetAt);
            Assert.Null(gauge.UsedBefore); Assert.Null(gauge.AddedSinceStart);
        }
    }

    [Fact]
    public void ResetConfidenceDefaultsToUnverifiedDespiteVerifiedFieldsAndMatchingAccount()
    {
        var current = new BudgetReading(Now, [Window()], FieldPresenceVerified: true, AccountScope: "synthetic-account");
        Assert.False(current.ResetSemanticsVerified);
        var gauge = Gauge(current, Complete(Now.AddMinutes(-1), [Window(used: 10)]));
        Assert.Equal(20, gauge.UsedPercentage);
        Assert.Null(gauge.UsableResetAt); Assert.Null(gauge.AddedSinceStart);
    }

    [Fact]
    public void TightestReportedPercentageRemainsVisibleWhenOnlyThatBucketsResetElapsed()
    {
        var raw = Window("elapsed", remaining: 0) with { ResetsAt = Now.AddMinutes(-1) };
        var gauge = Gauge(Complete(Now, [Window("future", remaining: 70), raw]));
        Assert.Same(raw, gauge.Window);
        Assert.Equal(GaugeState.Low, gauge.State); Assert.Equal(100, gauge.UsedPercentage);
        Assert.Null(gauge.UsableResetAt); Assert.Null(gauge.AddedSinceStart);
    }

    [Fact]
    public void DeltaRequiresSameKnownPeriodAndCarriesTheConcurrentUseNotice()
    {
        var baseline = Complete(Now.AddMinutes(-2), [Window(used: 10)]);
        var current = Complete(Now, [Window(used: 25)]);
        var gauge = Gauge(current, baseline);
        Assert.Equal(10, gauge.UsedBefore);
        Assert.Equal(15, gauge.AddedSinceStart);
        Assert.Contains("concurrent", gauge.Notice);
        foreach (var changed in new[] { Window(used: 5), Window() with { ResetsAt = null },
            Window() with { ResetsAt = Now.AddDays(30) }, Window() with { EntitlementRequests = 200 } })
            Assert.Null(Gauge(Complete(Now, [changed]), baseline).AddedSinceStart);
        foreach (var incomparable in new[] { baseline with { Source = "other source" },
            baseline with { AccountScope = "other account" }, baseline with { AccountScope = null },
            baseline with { FieldPresenceVerified = false }, baseline with { ResetSemanticsVerified = false } })
            Assert.Null(Gauge(current, incomparable).AddedSinceStart);
        Assert.Null(Gauge(current with { AccountScope = null }, baseline).AddedSinceStart);
        Assert.Null(Gauge(current with { ResetSemanticsVerified = false }, baseline).AddedSinceStart);
    }

    [Fact]
    public void SdkReportedValuesAndKeysRemainLiteral()
    {
        var response = new AccountGetQuotaResult { QuotaSnapshots = new Dictionary<string, AccountQuotaSnapshot>
        {
            ["runtime-defined-window"] = new() { EntitlementRequests = 1000, UsedRequests = 1034,
                RemainingPercentage = 0, Overage = 34, ResetDate = Now.AddDays(10),
                OverageAllowedWithExhaustedQuota = true, UsageAllowedWithExhaustedQuota = true }
        } };
        var reading = CopilotQuotaReader.FromReported(response, Now);
        var window = Assert.Single(reading.Windows);
        Assert.Equal("runtime-defined-window", window.Key);
        Assert.Equal(1034, window.UsedRequests);
        Assert.Equal(34, window.Overage);
        Assert.True(window.OverageAllowed);
        Assert.Equal(Now.AddDays(10), window.ResetsAt);
        Assert.False(reading.ResetSemanticsVerified);
    }

    [Fact]
    public void MissingSdkWireNumbersCannotBecomeAReportedZero()
    {
        var incomplete = JsonSerializer.Deserialize<AccountQuotaSnapshot>("{}")!;
        Assert.Equal(0, incomplete.UsedRequests); // Actual pinned SDK behavior; absence was lost.
        var reading = CopilotQuotaReader.FromReported(new() { QuotaSnapshots = new Dictionary<string, AccountQuotaSnapshot>
            { ["premium_interactions"] = incomplete } }, Now);
        Assert.False(reading.FieldPresenceVerified);
        Assert.False(reading.ResetSemanticsVerified);
        Assert.Null(reading.AccountScope);
        Assert.Equal(GaugeState.NotReported, Gauge(reading).State);
        Assert.Null(Gauge(reading).UsedPercentage);
        Assert.Null(Gauge(reading).AddedSinceStart);
    }

    [Fact]
    public void LargeIntegerCountsKeepExactSourcePrecision()
    {
        const long count = 9_007_199_254_740_993;
        var response = new AccountGetQuotaResult { QuotaSnapshots = new Dictionary<string, AccountQuotaSnapshot>
            { ["large"] = new() { UsedRequests = count, EntitlementRequests = long.MaxValue } } };
        Assert.Equal(count, Assert.Single(CopilotQuotaReader.FromReported(response, Now).Windows).UsedRequests);
    }

    [Fact]
    public void TrustedComparablePeriodsKeepExactInt64DeltaBeyondDoublePrecision()
    {
        const long count = 9_007_199_254_740_993;
        var raw = Window(used: count) with { EntitlementRequests = long.MaxValue };
        var baseline = Complete(Now.AddMinutes(-1), [raw]);
        var current = Complete(Now, [raw with { UsedRequests = count + 15 }]);
        var gauge = Gauge(current, baseline);
        Assert.Equal(count, gauge.UsedBefore); Assert.Equal(15, gauge.AddedSinceStart);
        Assert.Equal(count + 15, gauge.Window!.UsedRequests);
    }
}
