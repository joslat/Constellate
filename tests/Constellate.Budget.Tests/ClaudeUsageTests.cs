using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Budget.Tests;

public sealed class ClaudeUsageTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);
    private const string Usage = """{"session":{},"subscription_type":"max","rate_limits_available":true,"rate_limits":{"five_hour":{"utilization":80,"resets_at":"2026-12-01T00:00:00Z"}},"behaviors":null}""";
    private static ClaudeUsageResult Parse(string json)
    { using var doc = JsonDocument.Parse(json); return ClaudeUsageJson.Parse(doc.RootElement, Now); }
    private static string Root() => Path.Combine(Path.GetTempPath(), "constellate-claude-usage-" + Guid.NewGuid().ToString("N"));
    private static string Dotnet => Path.Combine(Directory.GetParent(Path.GetDirectoryName(typeof(object).Assembly.Location)!)!.Parent!.Parent!.FullName,
        OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
    private static Task<ClaudeUsageResult> Controlled(string root, string scenario, CancellationToken ct = default) =>
        ClaudeUsageReader.ReadOwnedAsync(Dotnet, root, [Path.Combine(AppContext.BaseDirectory, "ControlCliFixture", "Constellate.Budget.ControlFixture.dll"), scenario],
            new FixedTime(), ct, TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(200));

    [Fact]
    public void ReportedWindowsAndExtraUsageRemainIndependentLiteralObservations()
    {
        var source = JsonNode.Parse(Usage)!; var limits = source["rate_limits"]!;
        limits["seven_day"] = new JsonObject { ["utilization"] = null, ["resets_at"] = null };
        limits["seven_day_opus"] = null;
        limits["model_scoped"] = new JsonArray(new JsonObject { ["display_name"] = "Server café 🌟", ["utilization"] = 12.5, ["resets_at"] = "2026-12-02T01:00:00+01:00" });
        limits["extra_usage"] = new JsonObject { ["is_enabled"] = false, ["monthly_limit"] = 0, ["used_credits"] = 123.5, ["utilization"] = 125, ["currency"] = "EUR" };
        var result = Parse(source.ToJsonString());
        Assert.True(result.Reading.Available); Assert.True(result.Reading.FieldPresenceVerified);
        Assert.Equal(3, result.Reading.Windows.Count);
        Assert.True(result.ModelScopedWindowsReported);
        var first = result.Reading.Windows[0]; Assert.Equal(20, first.RemainingPercentage);
        Assert.Equal(DateTimeOffset.Parse("2026-12-01T00:00:00Z"), first.ResetsAt);
        var absent = result.Reading.Windows[1]; Assert.Null(absent.RemainingPercentage); Assert.Null(absent.ResetsAt);
        var model = result.Reading.Windows[2]; Assert.Equal("Server café 🌟", model.DisplayLabel); Assert.Equal(87.5, model.RemainingPercentage);
        foreach (var window in result.Reading.Windows)
        {
            Assert.Null(window.EntitlementRequests); Assert.Null(window.UsedRequests); Assert.Null(window.Unlimited);
            Assert.Null(window.Overage); Assert.Null(window.OverageAllowed); Assert.Null(window.UsageAllowedWhenExhausted);
        }
        Assert.Equal(new ClaudeExtraUsage(false, 0, 123.5, 125, "EUR"), result.ExtraUsage);
        Assert.Null(result.Reading.AccountScope); Assert.False(result.Reading.ResetSemanticsVerified);
        var gauge = BudgetPolicy.Gauge(result.Reading, Now, TimeSpan.FromMinutes(1), result.Reading);
        Assert.Equal(GaugeState.Low, gauge.State); Assert.Equal(80, gauge.UsedPercentage);
        Assert.Null(gauge.UsedBefore); Assert.Null(gauge.AddedSinceStart); Assert.Null(gauge.UsableResetAt);
    }

    [Fact]
    public void AbsentAndExplicitlyEmptyModelInventoryAreDifferentAndExtraUsageHasNoInferredScale()
    {
        Assert.False(Parse(Usage).ModelScopedWindowsReported);
        var source = JsonNode.Parse(Usage)!; source["rate_limits"]!["model_scoped"] = new JsonArray();
        source["rate_limits"]!["extra_usage"] = new JsonObject { ["is_enabled"] = true, ["monthly_limit"] = -1,
            ["used_credits"] = null, ["utilization"] = -5, ["currency"] = null };
        var result = Parse(source.ToJsonString());
        Assert.True(result.ModelScopedWindowsReported); Assert.Single(result.Reading.Windows);
        Assert.Equal(new ClaudeExtraUsage(true, -1, null, -5, null), result.ExtraUsage);
    }

    [Theory]
    [InlineData("null", null)]
    [InlineData("0", 100d)]
    [InlineData("100", 0d)]
    public void NullAndLiteralZeroUtilizationStayDistinct(string value, double? remaining)
    {
        var reading = Parse(Usage.Replace("\"utilization\":80", "\"utilization\":" + value, StringComparison.Ordinal));
        Assert.Equal(remaining, Assert.Single(reading.Reading.Windows).RemainingPercentage);
    }

    [Theory]
    [InlineData("utilization", "101")]
    [InlineData("utilization", "-1")]
    [InlineData("utilization", "1e999")]
    [InlineData("utilization", "\"20\"")]
    [InlineData("resets_at", "\"private-fixture-secret\"")]
    [InlineData("resets_at", "\"2026-12-01\"")]
    [InlineData("resets_at", "\"2026-12-01T00:00:00\"")]
    [InlineData("resets_at", "\"2026-12-01T00:00:00 Z\"")]
    [InlineData("resets_at", "\"2026-12-01T00:00:00 +01:00\"")]
    public void MalformedPresentWindowsFailWithoutSourceContent(string field, string value)
    {
        var source = JsonNode.Parse(Usage)!; source["rate_limits"]!["five_hour"]![field] = JsonNode.Parse(value);
        var error = Assert.Throws<InvalidDataException>(() => Parse(source.ToJsonString()));
        Assert.DoesNotContain("private-fixture-secret", error.ToString());
    }

    [Theory]
    [InlineData("utilization")]
    [InlineData("resets_at")]
    public void MissingConsumedWindowFieldsAreNotTypedDefaults(string field)
    {
        var source = JsonNode.Parse(Usage)!; source["rate_limits"]!["five_hour"]!.AsObject().Remove(field);
        Assert.Throws<InvalidDataException>(() => Parse(source.ToJsonString()));
    }

    [Fact]
    public void StrictIsoResetRetainsFractionAndExplicitOffset()
    {
        var result = Parse(Usage.Replace("2026-12-01T00:00:00Z", "2026-12-01T00:00:00.1234567+01:30", StringComparison.Ordinal));
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromMinutes(90)).AddTicks(1_234_567),
            Assert.Single(result.Reading.Windows).ResetsAt);
    }

    [Fact]
    public async Task CompletedOwnedReadCannotPublishAfterItsObservationBudgetExpires()
    {
        var root = Root();
        try
        {
            var result = await ClaudeUsageReader.ReadOwnedAsync(Dotnet, root,
                [Path.Combine(AppContext.BaseDirectory, "ControlCliFixture", "Constellate.Budget.ControlFixture.dll"), "success"],
                new ExpiredAtObservation(), CancellationToken.None, TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(200));
            Assert.False(result.Reading.Available);
            Assert.True(result.ProcessExited); Assert.True(result.PipesClosed);
            Assert.Equal(0, result.ExitCode); Assert.False(result.ForcedTermination);
            AssertGone(Facts(root).GetProperty("pid").GetInt32());
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public void UnavailableProfileIsNotZeroAndDuplicateMembersOrModelLabelsAreRejected()
    {
        var source = JsonNode.Parse(Usage)!; source["rate_limits_available"] = false; source["rate_limits"] = null; source["subscription_type"] = null;
        var unavailable = Parse(source.ToJsonString()); Assert.False(unavailable.Reading.Available); Assert.Empty(unavailable.Reading.Windows);
        Assert.Throws<InvalidDataException>(() => Parse(Usage.Replace("\"utilization\":80", "\"utilization\":80,\"utilization\":0", StringComparison.Ordinal)));
        source = JsonNode.Parse(Usage)!;
        var model = new JsonObject { ["display_name"] = "same", ["utilization"] = null, ["resets_at"] = null };
        source["rate_limits"]!["model_scoped"] = new JsonArray(model, model.DeepClone());
        Assert.Throws<InvalidDataException>(() => Parse(source.ToJsonString()));
        source = JsonNode.Parse(Usage)!; source["behaviors"] = new JsonObject();
        Assert.Throws<InvalidDataException>(() => Parse(source.ToJsonString()));
    }

    [Fact]
    public async Task OwnedControlledChildReceivesOnlyTwoRequestsAndClosesBeforeAvailability()
    {
        var root = Root();
        try
        {
            var result = await Controlled(root, "success");
            Assert.True(result.Reading.Available); Assert.True(result.ProcessStarted); Assert.True(result.ProcessExited); Assert.True(result.PipesClosed);
            Assert.Equal(0, result.ExitCode); Assert.False(result.ForcedTermination);
            var facts = Facts(root); Assert.Equal(new[] { "initialize", "get_usage" }, facts.GetProperty("subtypes").EnumerateArray().Select(item => item.GetString()));
            Assert.True(facts.GetProperty("argsVerified").GetBoolean()); AssertGone(facts.GetProperty("pid").GetInt32());
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Theory]
    [InlineData("wrong-id")]
    [InlineData("malformed")]
    [InlineData("truncated")]
    [InlineData("control-error")]
    [InlineData("reverse")]
    [InlineData("overlong")]
    [InlineData("stderr-flood")]
    [InlineData("late-model")]
    [InlineData("duplicate")]
    [InlineData("nonzero")]
    [InlineData("api-key")]
    [InlineData("third-party")]
    [InlineData("missing-profile")]
    [InlineData("hang-after")]
    public async Task FailedControlledAcquisitionRetainsExitAndSettlesTheOriginalChildAndPipes(string scenario)
    {
        var root = Root();
        try
        {
            var result = await Controlled(root, scenario);
            Assert.False(result.Reading.Available); Assert.Empty(result.Reading.Windows);
            Assert.True(result.ProcessStarted); Assert.True(result.ProcessExited); Assert.True(result.PipesClosed); Assert.NotNull(result.ExitCode);
            Assert.DoesNotContain("private-fixture-secret", JsonSerializer.Serialize(result));
            AssertGone(Facts(root).GetProperty("pid").GetInt32());
            if (scenario == "nonzero") { Assert.Equal(7, result.ExitCode); Assert.False(result.ForcedTermination); }
            if (scenario == "hang-after") Assert.True(result.ForcedTermination);
            if (scenario is "api-key" or "third-party") Assert.Single(Facts(root).GetProperty("subtypes").EnumerateArray());
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Theory]
    [InlineData("never-initialize")]
    [InlineData("never-initialize-locked-facts")]
    public async Task CallerCancellationSettlesTheOriginalChildBeforePropagating(string scenario)
    {
        var root = Root(); using var cancel = new CancellationTokenSource();
        Task<ClaudeUsageResult>? read = null;
        try
        {
            read = Controlled(root, scenario, cancel.Token);
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (!Directory.Exists(root) || Directory.GetFiles(root, "fixture-facts.json", SearchOption.AllDirectories).Length == 0)
                await Task.Delay(10, deadline.Token);
            if (scenario == "never-initialize-locked-facts")
                while (Directory.GetFiles(root, "fixture-facts.locked", SearchOption.AllDirectories).Length == 0)
                    await Task.Delay(10, deadline.Token);
            cancel.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => read);
            var pid = Facts(root).GetProperty("pid").GetInt32();
            AssertGone(pid);
        }
        finally
        {
            cancel.Cancel();
            if (read is not null) try { await read; } catch (OperationCanceledException) { }
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task InvalidPathsAndPreCancellationCannotStartOrCreatePrivateState()
    {
        var root = Root(); using var cancel = new CancellationTokenSource(); cancel.Cancel();
        await Assert.ThrowsAsync<ArgumentException>(() => ClaudeUsageReader.ReadOwnedAsync("relative", root));
        await Assert.ThrowsAsync<ArgumentException>(() => ClaudeUsageReader.ReadOwnedAsync(Dotnet, "relative"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ClaudeUsageReader.ReadOwnedAsync(Dotnet, root, ct: cancel.Token));
        Assert.False(Directory.Exists(root));
        var result = await ClaudeUsageReader.ReadOwnedAsync(Path.Combine(root, "missing-native"), root);
        Assert.False(result.ProcessStarted); Assert.False(result.Reading.Available); Assert.Null(result.ExitCode);
        if (Directory.Exists(root)) Directory.Delete(root, true);
        Assert.Equal(2, await Program.Main(["--read-claude-usage"]));
        Assert.Equal(2, await Program.Main(["--read-claude-usage", "--executable", "relative", "--state-directory", root]));
    }

    private static JsonElement Facts(string root)
    { using var doc = JsonDocument.Parse(File.ReadAllText(Assert.Single(Directory.GetFiles(root, "fixture-facts.json", SearchOption.AllDirectories)))); return doc.RootElement.Clone(); }
    private static void AssertGone(int pid)
    {
        try { using var child = Process.GetProcessById(pid); Assert.True(child.HasExited); }
        catch (ArgumentException) { }
    }
    private sealed class FixedTime : TimeProvider { public override DateTimeOffset GetUtcNow() => Now; }
    private sealed class ExpiredAtObservation : TimeProvider
    {
        private long elapsed;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Interlocked.Read(ref elapsed);
        public override DateTimeOffset GetUtcNow()
        {
            // Advance monotonic time when the real child reply is observed, without a wall-clock sleep.
            Interlocked.Exchange(ref elapsed, TimeSpan.FromSeconds(20).Ticks);
            return Now;
        }
    }
}
