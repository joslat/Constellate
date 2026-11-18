using Constellate.Contracts;
using Xunit;

namespace Constellate.Budget.Tests;

public sealed class HandoverPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(5);
    private static BudgetWindow Window(string key = "five_hour", double remaining = 4, int resetMinutes = 120) =>
        new(key, null, null, remaining, Now.AddMinutes(resetMinutes), null, null, null, null);
    private static BudgetReading Reading(params BudgetWindow[] windows) =>
        new(Now, windows, "controlled allowance", FieldPresenceVerified: true) { ResetSemanticsVerified = true };
    private static HandoverSource Source(BudgetReading? reading = null, HarnessId harness = HarnessId.Copilot) =>
        new("source-session", harness, true, reading ?? Reading(Window()));
    private static HandoverDestination Destination(string id = "claude-slot", double remaining = 50) =>
        new(id, HarnessId.ClaudeCode, Reading(Window(remaining: remaining)), Attached: true, TaskCapable: true);
    private static HeldResetObservation Reset(ResetObservationBasis basis = ResetObservationBasis.UserEntered) =>
        new(HarnessId.ClaudeCode, "five_hour", 2, basis, Now, ResetObservationExpiry.At, Now.AddDays(1), ["five_hour"]);
    private static HandoverRecommendation Recommend(HandoverSource source,
        IReadOnlyList<HandoverDestination>? destinations = null, IReadOnlyList<HeldResetObservation>? resets = null) =>
        HandoverPolicy.Recommend(source, destinations ?? [], resets ?? [], Now, MaxAge);

    [Theory]
    [InlineData(21, false)]
    [InlineData(20, false)]
    [InlineData(5, false)]
    [InlineData(4.99, true)]
    [InlineData(0, true)]
    public void PercentageTriggerIsStrictlyAbove95AndNeverInfersAStop(double remaining, bool triggered)
    {
        var result = Recommend(Source(Reading(Window(remaining: remaining))));
        Assert.Equal(triggered, result.Triggered);
        Assert.Null(result.Source.LimitStop);
        Assert.DoesNotContain(result.Reasons, reason => reason.Code == "limit-stop");
        Assert.Equal(HandoverMove.None, result.Move);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public void CompletedOrUnknownTaskNeverGetsAProposal(bool? unfinished)
    {
        var result = Recommend(Source() with { TaskUnfinished = unfinished, LimitStop = new(Now), PaidUsageEnabled = true }, [Destination()]);
        Assert.False(result.Triggered);
        Assert.Equal(HandoverMove.None, result.Move);
    }

    [Fact]
    public void ActualStopTriggersWithoutAllowanceButUnknownScopeCannotPromiseWaitOrReset()
    {
        var source = Source(harness: HarnessId.ClaudeCode) with { Allowance = null, LimitStop = new(Now) };
        var result = Recommend(source, resets: [Reset()]);
        Assert.True(result.Triggered);
        Assert.Equal(HandoverMove.None, result.Move);
        Assert.Contains(result.Reasons, reason => reason.Code == "limit-stop" && reason.ObservedAt == Now);
        Assert.Null(result.WaitUntil);
        Assert.Null(result.Reset);
        Assert.Equal(GaugeState.NotReported, result.SourceGauge.State);
    }

    [Fact]
    public void FutureStopIsNotAnActualObservationAndOldActualStopIsNotErasedByGaugeAge()
    {
        var source = Source(Reading(Window(remaining: 80))) with { LimitStop = new(Now.AddSeconds(1)) };
        Assert.False(Recommend(source).Triggered);
        var stopped = Recommend(source with { LimitStop = new(Now.AddDays(-1)) }, [Destination()]);
        Assert.True(stopped.Triggered);
        Assert.Equal(HandoverMove.HandOver, stopped.Move);
        Assert.Equal(Now.AddDays(-1), stopped.Source.LimitStop!.ObservedAt);
    }

    [Fact]
    public void DefaultStopTimestampCannotTriggerWithoutAllowanceEvenWithAnEligibleDestination()
    {
        var source = Source() with { Allowance = null, LimitStop = new(default) };
        var result = Recommend(source, [Destination()]);
        Assert.False(result.Triggered);
        Assert.Equal(HandoverMove.None, result.Move);
        Assert.Null(result.Destination);
        Assert.DoesNotContain(result.Reasons, reason => reason.Code == "limit-stop");
    }

    [Fact]
    public void WaitUsesLatestOfAllRestrictiveWindowsAndPreservesObservationContext()
    {
        var reading = Reading(Window("week", 1, 55), Window("five_hour", 1, 10), Window("other", 50, 120));
        var result = Recommend(Source(reading) with { PaidUsageEnabled = true }, [Destination()]);
        Assert.Equal(HandoverMove.Wait, result.Move);
        Assert.Equal(Now.AddMinutes(55), result.WaitUntil);
        Assert.Equal("five_hour", result.SourceGauge.Window!.Key);
        Assert.Equal(Now, result.Source.Allowance!.ReadAt);
        Assert.Contains(result.Reasons, reason => reason.Code == "observation-limits");
        Assert.Contains(result.Reasons, reason => reason.Message.Contains("does not prove session recovery", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(60, true)]
    [InlineData(61, false)]
    public void WaitRequiresFutureResetWithinInclusiveOneHour(int minutes, bool wait)
    {
        var result = Recommend(Source(Reading(Window(resetMinutes: minutes))), [Destination()]);
        Assert.Equal(wait ? HandoverMove.Wait : HandoverMove.HandOver, result.Move);
    }

    [Fact]
    public void LaterRestrictiveOrTiedWindowBlocksAnEarlierResetButUnrestrictiveWindowDoesNot()
    {
        foreach (var remaining in new[] { 1d, 4d })
        {
            var result = Recommend(Source(Reading(Window("first", 1, 10), Window("later", remaining, 120))), [Destination()]);
            Assert.Equal(HandoverMove.HandOver, result.Move);
        }
        Assert.Equal(HandoverMove.Wait, Recommend(Source(Reading(Window("first", 1, 10), Window("other", 5, 120)))).Move);
    }

    [Fact]
    public void StopWithReportedScopeIncludesItsWindowEvenBelowPercentageThreshold()
    {
        var source = Source(Reading(Window("five_hour", 50, 10), Window("week", 80, 120))) with
        { LimitStop = new(Now, ["five_hour", "week"]) };
        Assert.Equal(HandoverMove.HandOver, Recommend(source, [Destination()]).Move);
        Assert.Equal(HandoverMove.Wait, Recommend(source with { Allowance = Reading(Window("five_hour", 50, 10), Window("week", 80, 50)) }).Move);
        Assert.Equal(HandoverMove.None, Recommend(source with { LimitStop = new(Now, ["unreported"]) }).Move);
    }

    [Theory]
    [InlineData("stale")]
    [InlineData("future")]
    [InlineData("unavailable")]
    [InlineData("unverified-fields")]
    public void IneligibleSourceReadDoesNotTriggerFromPercentage(string fault)
    {
        var reading = Reading(Window(resetMinutes: 10));
        reading = fault switch
        {
            "stale" => reading with { ReadAt = Now.AddMinutes(-6) },
            "future" => reading with { ReadAt = Now.AddTicks(1) },
            "unavailable" => reading with { Available = false },
            _ => reading with { FieldPresenceVerified = false }
        };
        var result = Recommend(Source(reading), [Destination()]);
        Assert.False(result.Triggered);
        Assert.Equal(GaugeState.NotReported, result.SourceGauge.State);
    }

    [Fact]
    public void UnverifiedResetRemainsLiteralAndDoesNotSupportWait()
    {
        var reading = Reading(Window(resetMinutes: 10)) with { ResetSemanticsVerified = false };
        var result = Recommend(Source(reading), [Destination()]);
        Assert.Equal(HandoverMove.HandOver, result.Move);
        Assert.Equal(Now.AddMinutes(10), result.SourceGauge.Window!.ResetsAt);
        Assert.Null(result.SourceGauge.UsableResetAt);
    }

    [Theory]
    [InlineData("partial")]
    [InlineData("invalid")]
    [InlineData("duplicate")]
    public void HiddenInvalidOrUnknownQuotaWindowPreventsWaitAndDestinationRoomClaims(string fault)
    {
        var extra = fault switch
        {
            "partial" => Window("other") with { RemainingPercentage = null },
            "invalid" => Window("other") with { UsedRequests = -1 },
            _ => Window()
        };
        var reading = Reading(Window(resetMinutes: 10), extra);
        var result = Recommend(Source(reading), [Destination() with { Allowance = reading }]);
        Assert.True(result.Triggered);
        Assert.Equal(HandoverMove.None, result.Move);
        Assert.Null(result.WaitUntil);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(20)]
    [InlineData(5)]
    [InlineData(0.01)]
    public void PositiveRemainingRoomIsNotRestrictedToThePlentyGauge(double remaining)
    {
        var result = Recommend(Source(), [Destination(remaining: remaining)]);
        Assert.Equal(HandoverMove.HandOver, result.Move);
        Assert.Equal(remaining, result.DestinationGauge!.Window!.RemainingPercentage);
        Assert.Null(result.DestinationGauge.UsedBefore);
        Assert.Null(result.DestinationGauge.AddedSinceStart);
        Assert.Contains(result.Reasons, reason => reason.Code == "destination-permission-unknown");
    }

    [Fact]
    public void TrustedTaskRouteAndAttachmentAreRequiredAndNoHarnessMatrixIsInvented()
    {
        var quotaOnly = new HandoverDestination("codex-account", HarnessId.Codex, Reading(Window(remaining: 80)));
        Assert.Equal(HandoverMove.None, Recommend(Source(), [quotaOnly]).Move);
        Assert.Equal(HandoverMove.None, Recommend(Source(), [quotaOnly with { Attached = true }]).Move);
        Assert.Equal(HandoverMove.None, Recommend(Source(), [quotaOnly with { TaskCapable = true }]).Move);
        // The owner supplies capability for the current route; this policy owns no adapter matrix.
        var trusted = Recommend(Source(harness: HarnessId.ClaudeCode), [quotaOnly with { Attached = true, TaskCapable = true }]);
        Assert.Equal(HandoverMove.HandOver, trusted.Move);
        Assert.Equal(HarnessId.Codex, trusted.Destination!.Harness);
    }

    [Theory]
    [InlineData("same-harness")]
    [InlineData("same-session")]
    [InlineData("none-harness")]
    [InlineData("denied")]
    [InlineData("zero")]
    [InlineData("stale")]
    [InlineData("future")]
    [InlineData("unavailable")]
    [InlineData("no-percentage")]
    [InlineData("quota-unlimited")]
    public void UnsupportedDeniedOrUnknownDestinationNeverBecomesCapacity(string fault)
    {
        var destination = Destination();
        destination = fault switch
        {
            "same-harness" => destination with { Harness = HarnessId.Copilot },
            "same-session" => destination with { Id = "source-session" },
            "none-harness" => destination with { Harness = HarnessId.None },
            "denied" => destination with { OrdinaryUsageAllowed = false },
            "zero" => destination with { Allowance = Reading(Window(remaining: 0)) },
            "stale" => destination with { Allowance = destination.Allowance! with { ReadAt = Now.AddMinutes(-6) } },
            "future" => destination with { Allowance = destination.Allowance! with { ReadAt = Now.AddSeconds(1) } },
            "unavailable" => destination with { Allowance = destination.Allowance! with { Available = false } },
            "no-percentage" => destination with { Allowance = Reading(Window() with { RemainingPercentage = null }) },
            _ => destination with { Allowance = Reading(Window() with { Unlimited = true }) }
        };
        var result = Recommend(Source(), [destination]);
        Assert.Equal(HandoverMove.None, result.Move);
        Assert.Null(result.Destination);
    }

    [Fact]
    public void MultipleDestinationWindowsUseTheTightestAndConfiguredOrderBreaksTies()
    {
        var first = Destination("first") with { Allowance = Reading(Window("week", 0), Window("five_hour", 80)) };
        var second = Destination("second", 1);
        var third = Destination("third", 90);
        var result = Recommend(Source(), [first, second, third]);
        Assert.Equal("second", result.Destination!.Id);
        Assert.Equal(1, result.DestinationGauge!.Window!.RemainingPercentage);
        Assert.Equal("third", Recommend(Source(), [third, second]).Destination!.Id);
    }

    [Fact]
    public void PreferenceIsWaitThenDestinationThenHeldResetThenExplicitPaid()
    {
        var source = Source(harness: HarnessId.ClaudeCode) with { PaidUsageEnabled = true };
        var destination = Destination() with { Harness = HarnessId.Copilot };
        Assert.Equal(HandoverMove.Wait, Recommend(source with { Allowance = Reading(Window(resetMinutes: 10)) }, [destination], [Reset()]).Move);
        Assert.Equal(HandoverMove.HandOver, Recommend(source, [destination], [Reset()]).Move);
        Assert.Equal(HandoverMove.UseHeldReset, Recommend(source, resets: [Reset()]).Move);
        Assert.Equal(HandoverMove.ContinuePaid, Recommend(source).Move);
    }

    [Theory]
    [InlineData(ResetObservationBasis.Reported)]
    [InlineData(ResetObservationBasis.UserEntered)]
    public void HeldResetRetainsExactCountBasisDateAndDoesNotSpendOrPromiseRecovery(ResetObservationBasis basis)
    {
        var reset = Reset(basis) with { Count = long.MaxValue };
        var result = Recommend(Source(harness: HarnessId.ClaudeCode), resets: [reset]);
        Assert.Equal(HandoverMove.UseHeldReset, result.Move);
        Assert.Equal(long.MaxValue, result.Reset!.Count);
        Assert.Equal(basis, result.Reset.Basis);
        Assert.Equal(Now, result.Reset.ObservedAt);
        Assert.Contains(result.Reasons, reason => reason.Message.Contains("separate confirmation", StringComparison.Ordinal));
        Assert.Equal(long.MaxValue, reset.Count);
    }

    [Theory]
    [InlineData("zero")]
    [InlineData("missing")]
    [InlineData("negative")]
    [InlineData("stale")]
    [InlineData("future")]
    [InlineData("expired")]
    [InlineData("elapsed-now")]
    [InlineData("wrong-harness")]
    [InlineData("wrong-scope")]
    [InlineData("reported-expiry-unknown")]
    [InlineData("unknown-stop-scope")]
    public void ResetInventoryIsNotInventedFromInvalidMissingStaleOrUncoveredFacts(string fault)
    {
        var source = Source(harness: HarnessId.ClaudeCode);
        var reset = Reset();
        reset = fault switch
        {
            "zero" => reset with { Count = 0 },
            "missing" => reset with { Count = null },
            "negative" => reset with { Count = -1 },
            "stale" => reset with { ObservedAt = Now.AddMinutes(-6) },
            "future" => reset with { ObservedAt = Now.AddTicks(1) },
            "expired" => reset with { ExpiresAt = Now.AddTicks(-1) },
            "elapsed-now" => reset with { ExpiresAt = Now },
            "wrong-harness" => reset with { Harness = HarnessId.Codex },
            "wrong-scope" => reset with { WindowKeys = ["week"] },
            "reported-expiry-unknown" => reset with { Basis = ResetObservationBasis.Reported, Expiry = ResetObservationExpiry.NotReported, ExpiresAt = null },
            _ => reset
        };
        if (fault == "unknown-stop-scope") source = source with { LimitStop = new(Now) };
        var result = Recommend(source, resets: [reset]);
        Assert.True(result.Triggered);
        Assert.Equal(HandoverMove.None, result.Move);
        Assert.Null(result.Reset);
    }

    [Fact]
    public void ManualClaudeUnknownExpiryIsQualifiedButElapsedKnownExpiryIsExcluded()
    {
        var reset = Reset() with { Expiry = ResetObservationExpiry.NotReported, ExpiresAt = null };
        var result = Recommend(Source(harness: HarnessId.ClaudeCode), resets: [reset]);
        Assert.Equal(HandoverMove.UseHeldReset, result.Move);
        Assert.Equal(ResetObservationExpiry.NotReported, result.Reset!.Expiry);
        Assert.Contains(result.Reasons, reason => reason.Code == "reset-expiry-unknown" && reason.ObservedAt == Now);
        Assert.Equal(HandoverMove.None, Recommend(Source(harness: HarnessId.ClaudeCode), resets: [reset with { Expiry = ResetObservationExpiry.At, ExpiresAt = Now.AddSeconds(-1) }]).Move);
    }

    [Fact]
    public void ExplicitNonExpiringReportedResetAndKnownStopScopeDoNotNeedInventedQuota()
    {
        var source = Source(harness: HarnessId.Codex) with { Allowance = null, LimitStop = new(Now, ["five_hour"]) };
        var reset = Reset(ResetObservationBasis.Reported) with { Harness = HarnessId.Codex, Expiry = ResetObservationExpiry.NonExpiring, ExpiresAt = null };
        var result = Recommend(source, resets: [reset]);
        Assert.Equal(HandoverMove.UseHeldReset, result.Move);
        Assert.Null(result.Source.Allowance);
        Assert.Null(result.SourceGauge.UsedPercentage);
        Assert.Null(result.Reset!.ExpiresAt);
    }

    [Fact]
    public void AllRestrictiveScopesMustBeCoveredByOneCurrentlyEvidencedReset()
    {
        var source = Source(Reading(Window("five_hour"), Window("week")), HarnessId.ClaudeCode);
        Assert.Equal(HandoverMove.None, Recommend(source, resets: [Reset(), Reset() with { Kind = "weekly", WindowKeys = ["week"] }]).Move);
        var complete = Reset() with { WindowKeys = ["five_hour", "week"] };
        Assert.Equal(HandoverMove.UseHeldReset, Recommend(source, resets: [complete]).Move);
        Assert.Equal(complete, Recommend(source, resets: [complete]).Reset! with { WindowKeys = complete.WindowKeys });
    }

    [Theory]
    [InlineData(null, HandoverMove.None)]
    [InlineData(false, HandoverMove.None)]
    [InlineData(true, HandoverMove.ContinuePaid)]
    public void OnlyExplicitPaidOptInPermitsAPaidProposal(bool? enabled, HandoverMove move)
    {
        var result = Recommend(Source() with { PaidUsageEnabled = enabled });
        Assert.Equal(move, result.Move);
        Assert.True(result.Triggered);
        Assert.Contains(result.Reasons, reason => reason.Code == "wait-not-evidenced");
        Assert.Contains(result.Reasons, reason => reason.Code == "handover-not-evidenced");
        Assert.Contains(result.Reasons, reason => reason.Code == "held-reset-unavailable");
    }

    [Fact]
    public void ResultSnapshotsCollectionsWithoutMutatingInputAndKeepsDeterministicReasons()
    {
        var sourceWindows = new List<BudgetWindow> { Window() };
        var targetWindows = new List<BudgetWindow> { Window(remaining: 50) };
        var stopKeys = new List<string> { "five_hour" };
        var source = Source(Reading()) with { Allowance = Reading() with { Windows = sourceWindows }, LimitStop = new(Now, stopKeys) };
        var target = Destination() with { Allowance = Reading() with { Windows = targetWindows } };
        var result = Recommend(source, [target]);
        var repeated = Recommend(source, [target]);
        Assert.Equal(result.Reasons, repeated.Reasons);
        Assert.Single(sourceWindows);
        Assert.Single(targetWindows);
        Assert.Single(stopKeys);
        sourceWindows.Clear(); targetWindows.Clear(); stopKeys.Clear();
        Assert.Single(result.Source.Allowance!.Windows);
        Assert.Single(result.Destination!.Allowance!.Windows);
        Assert.Single(result.Source.LimitStop!.WindowKeys!);
        var resetKeys = new List<string> { "five_hour" };
        var resetResult = Recommend(Source(harness: HarnessId.ClaudeCode), resets: [Reset() with { WindowKeys = resetKeys }]);
        resetKeys.Clear();
        Assert.Single(resetResult.Reset!.WindowKeys);
    }

    [Fact]
    public void ExactAgeBoundaryReusesGaugeSemanticsAndInvalidAgeIsRejected()
    {
        var reading = Reading(Window(resetMinutes: 10)) with { ReadAt = Now - MaxAge };
        Assert.Equal(HandoverMove.Wait, Recommend(Source(reading)).Move);
        Assert.Throws<ArgumentOutOfRangeException>(() => HandoverPolicy.Recommend(Source(), [], [], Now, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => HandoverPolicy.Recommend(Source(), [], [], Now, -MaxAge));
    }
}
