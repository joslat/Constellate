using Xunit;

namespace Constellate.Budget.Tests;

public sealed class NullableAllowanceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);
    private static BudgetWindow PercentOnly(string key = "five-hour", double? remaining = 20) =>
        new(key, null, null, remaining, Now.AddHours(1), null, null, null, null);
    private static BudgetWindow Counted() => new("counted", 100, 25, 75, Now.AddHours(1), false, 0, false, false);
    private static BudgetReading Verified(BudgetWindow window, int minutesAgo = 0) =>
        new(Now.AddMinutes(-minutesAgo), [window], Source: "synthetic allowance", FieldPresenceVerified: true, AccountScope: "synthetic account")
        { ResetSemanticsVerified = true };
    private static BudgetGauge Gauge(BudgetReading current, BudgetReading? baseline = null) =>
        BudgetPolicy.Gauge(current, Now, TimeSpan.FromMinutes(5), baseline);

    [Fact]
    public void PercentageOnlyWindowsChooseTheTightestGaugeWithoutInventingCountersOrFlags()
    {
        var raw = PercentOnly();
        var current = Verified(raw) with { Windows = [PercentOnly("weekly", 50), raw] };
        var baseline = Verified(raw with { RemainingPercentage = 40 }, minutesAgo: 1);
        var gauge = Gauge(current, baseline);

        Assert.Equal(GaugeState.Low, gauge.State); Assert.Equal(80, gauge.UsedPercentage);
        Assert.Same(raw, gauge.Window); Assert.True(BudgetPolicy.Valid(raw));
        Assert.Null(raw.EntitlementRequests); Assert.Null(raw.UsedRequests); Assert.Null(raw.Unlimited);
        Assert.Null(raw.Overage); Assert.Null(raw.OverageAllowed); Assert.Null(raw.UsageAllowedWhenExhausted);
        Assert.Null(gauge.UsedBefore); Assert.Null(gauge.AddedSinceStart);
        Assert.Equal(raw.ResetsAt, gauge.UsableResetAt);
        Assert.Contains("Session share not reported", gauge.Notice);
        Assert.Contains("backend freshness not verified", gauge.Notice);
    }

    [Theory]
    [InlineData(null, GaugeState.NotReported, null)]
    [InlineData(0d, GaugeState.Low, 100d)]
    [InlineData(100d, GaugeState.Plenty, 0d)]
    public void MissingPercentageAndLiteralZeroRemainDistinct(double? remaining, GaugeState state, double? used)
    {
        var raw = PercentOnly(remaining: remaining); var gauge = Gauge(Verified(raw));
        Assert.True(BudgetPolicy.Valid(raw)); Assert.Equal(remaining, raw.RemainingPercentage);
        Assert.Equal(state, gauge.State); Assert.Equal(used, gauge.UsedPercentage);
        Assert.Null(gauge.UsedBefore); Assert.Null(gauge.AddedSinceStart);
        Assert.DoesNotContain("Unlimited", gauge.Notice!);
    }

    [Theory]
    [InlineData(null, GaugeState.Low)]
    [InlineData(false, GaugeState.Low)]
    [InlineData(true, GaugeState.NotReported)]
    public void OnlyReportedUnlimitedSuppressesAPercentageGauge(bool? unlimited, GaugeState state)
    {
        var raw = PercentOnly() with { Unlimited = unlimited };
        var gauge = Gauge(Verified(raw));
        Assert.Equal(unlimited, raw.Unlimited); Assert.Equal(state, gauge.State);
        Assert.Equal(unlimited is true, gauge.Notice!.Contains("Unlimited", StringComparison.Ordinal));
    }

    [Fact]
    public void LiteralZeroCountsOverageAndFalsePermissionsArePreserved()
    {
        var raw = Counted() with { EntitlementRequests = 0, UsedRequests = 0, RemainingPercentage = 0 };
        var gauge = Gauge(Verified(raw));
        Assert.Same(raw, gauge.Window); Assert.True(BudgetPolicy.Valid(raw));
        Assert.Equal(0, raw.EntitlementRequests); Assert.Equal(0, raw.UsedRequests); Assert.Equal(0, raw.Overage);
        Assert.False(raw.Unlimited); Assert.False(raw.OverageAllowed); Assert.False(raw.UsageAllowedWhenExhausted);
        Assert.Equal(100, gauge.UsedPercentage);
    }

    [Theory]
    [InlineData("used", -1d, false)]
    [InlineData("entitlement", -1d, false)] // Unknown unlimited status cannot authorize a sentinel.
    [InlineData("entitlement", -2d, true)]
    [InlineData("percentage", -1d, false)]
    [InlineData("percentage", 101d, false)]
    [InlineData("percentage", double.NaN, false)]
    [InlineData("percentage", double.PositiveInfinity, false)]
    [InlineData("percentage", double.NegativeInfinity, false)]
    [InlineData("overage", -1d, false)]
    [InlineData("overage", double.NaN, false)]
    [InlineData("overage", double.PositiveInfinity, true)]
    [InlineData("overage", double.NegativeInfinity, false)]
    public void EveryPresentNumberMustBeValidEvenWithOtherFieldsAbsentOrUnlimited(string field, double value, bool unlimited)
    {
        var raw = (field switch {
            "used" => PercentOnly() with { UsedRequests = (long)value },
            "entitlement" => PercentOnly() with { EntitlementRequests = (long)value },
            "percentage" => PercentOnly(remaining: value),
            _ => PercentOnly(remaining: null) with { Overage = value }
        }) with { Unlimited = unlimited ? true : null };
        Assert.False(BudgetPolicy.Valid(raw));
        var gauge = Gauge(Verified(raw));
        Assert.Equal(GaugeState.NotReported, gauge.State); Assert.Null(gauge.UsedPercentage);
        Assert.Null(gauge.UsedBefore); Assert.Null(gauge.AddedSinceStart);
        Assert.DoesNotContain("Unlimited", gauge.Notice!);
    }

    [Theory]
    [InlineData("baseline-entitlement")]
    [InlineData("baseline-used")]
    [InlineData("current-entitlement")]
    [InlineData("current-used")]
    [InlineData("both-entitlements")]
    [InlineData("both-used")]
    public void MissingCounterFactsCannotBecomeAComparableBaselineOrSessionDelta(string missing)
    {
        var prior = Counted() with { UsedRequests = 10 };
        var current = Counted();
        if (missing is "baseline-entitlement" or "both-entitlements") prior = prior with { EntitlementRequests = null };
        if (missing is "current-entitlement" or "both-entitlements") current = current with { EntitlementRequests = null };
        if (missing is "baseline-used" or "both-used") prior = prior with { UsedRequests = null };
        if (missing is "current-used" or "both-used") current = current with { UsedRequests = null };
        var gauge = Gauge(Verified(current), Verified(prior, minutesAgo: 1));
        Assert.Equal(25, gauge.UsedPercentage); Assert.Same(current, gauge.Window);
        Assert.Null(gauge.UsedBefore); Assert.Null(gauge.AddedSinceStart);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CounterDeltaRequiresBothUnlimitedFlagsToRemainKnownLimited(bool baselineUnknown)
    {
        var prior = Counted() with { UsedRequests = 10, Unlimited = baselineUnknown ? null : false };
        var current = Counted() with { Unlimited = baselineUnknown ? false : null };
        var gauge = Gauge(Verified(current), Verified(prior, minutesAgo: 1));
        Assert.Equal(25, gauge.UsedPercentage);
        Assert.Null(gauge.UsedBefore); Assert.Null(gauge.AddedSinceStart);
    }

    [Fact]
    public void ExactCounterDeltaIsIndependentOfMissingBaselinePercentageAndOverageFlags()
    {
        var prior = Counted() with { UsedRequests = 10, RemainingPercentage = null, Overage = null,
            OverageAllowed = null, UsageAllowedWhenExhausted = null };
        var current = Counted() with { Overage = null, OverageAllowed = null, UsageAllowedWhenExhausted = null };
        var gauge = Gauge(Verified(current), Verified(prior, minutesAgo: 1));
        Assert.Equal(25, gauge.UsedPercentage); Assert.Equal(10, gauge.UsedBefore); Assert.Equal(15, gauge.AddedSinceStart);
        Assert.Contains("concurrent sessions", gauge.Notice);
    }
}
