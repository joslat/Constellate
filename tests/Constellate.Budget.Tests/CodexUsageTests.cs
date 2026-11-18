using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Budget.Tests;

public sealed class CodexUsageTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);
    private const string Usage = """{"rateLimits":{"limitId":"codex","limitName":"Literal bucket","primary":{"usedPercent":80,"windowDurationMins":300,"resetsAt":1800000000},"secondary":{"usedPercent":25}},"ordinaryUsageAllowed":false,"accountId":"private-account-secret"}""";
    private static CodexUsageResult Parse(string json) { using var doc = JsonDocument.Parse(json); return CodexUsageJson.Parse(doc.RootElement, Now); }
    private static string Root() => Path.Combine(Path.GetTempPath(), "constellate-codex-usage-" + Guid.NewGuid().ToString("N"));
    private static string Dotnet => Path.Combine(Directory.GetParent(Path.GetDirectoryName(typeof(object).Assembly.Location)!)!.Parent!.Parent!.FullName,
        OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
    private static Task<CodexUsageResult> Controlled(string root, string scenario, CancellationToken ct = default, TimeProvider? clock = null) =>
        CodexUsageReader.ReadOwnedAsync(Dotnet, root, [Path.Combine(AppContext.BaseDirectory, "ControlCliFixture", "Constellate.Budget.ControlFixture.dll"), scenario],
            clock ?? new FixedTime(), ct, TimeSpan.FromSeconds(3), TimeSpan.FromMilliseconds(200));

    [Theory]
    [InlineData("absent")]
    [InlineData("null")]
    [InlineData("empty")]
    [InlineData("populated")]
    public void MapPresenceIsPreservedAndLegacyMirrorNeverDuplicatesGaugeWindows(string state)
    {
        var source = JsonNode.Parse(Usage)!;
        if (state != "absent") source["rateLimitsByLimitId"] = state switch {
            "null" => null, "empty" => new JsonObject(), _ => new JsonObject { ["codex"] = source["rateLimits"]!.DeepClone() } };
        var result = Parse(source.ToJsonString());
        Assert.Equal(2, result.Reading.Windows.Count); Assert.Equal(state != "absent", result.BucketMapReported);
        if (state is "absent" or "null") Assert.Null(result.Buckets); else Assert.Equal(state == "empty" ? 0 : 1, result.Buckets!.Count);
        Assert.Equal(false, result.OrdinaryUsageAllowed); Assert.Equal(300, result.Legacy!.Primary!.DurationMinutes);
        Assert.DoesNotContain("private-account-secret", JsonSerializer.Serialize(result));
        Assert.StartsWith("codex-sha256:", result.Reading.AccountScope);
        foreach (var window in result.Reading.Windows)
        { Assert.Null(window.UsedRequests); Assert.Null(window.EntitlementRequests); Assert.Null(window.Unlimited); Assert.Null(window.Overage); Assert.Null(window.OverageAllowed); Assert.Null(window.UsageAllowedWhenExhausted); }
        var gauge = BudgetPolicy.Gauge(result.Reading, Now, TimeSpan.FromMinutes(1), result.Reading);
        Assert.Equal(80, gauge.UsedPercentage); Assert.Null(gauge.AddedSinceStart); Assert.Null(gauge.UsableResetAt);
    }

    [Fact]
    public void CreditsSpendControlAndDecimalStringsCannotBecomeQuotaUnlimitedOrOrdinaryPermission()
    {
        var source = JsonNode.Parse(Usage)!; source.AsObject().Remove("ordinaryUsageAllowed"); source["accountId"] = null;
        var bucket = source["rateLimits"]!;
        bucket["credits"] = new JsonObject { ["hasCredits"] = false, ["unlimited"] = true, ["balance"] = "0000000123.45000" };
        bucket["spendControlReached"] = false;
        bucket["individualLimit"] = new JsonObject { ["limit"] = "1234567890123456789012345678901234567890.000", ["used"] = "0.0000", ["remainingPercent"] = -1, ["resetsAt"] = long.MaxValue };
        bucket["rateLimitReachedType"] = "workspace_owner_credits_depleted";
        var result = Parse(source.ToJsonString());
        Assert.Null(result.OrdinaryUsageAllowed); Assert.Null(result.Reading.AccountScope);
        Assert.Equal(new CodexCredits(false, true, "0000000123.45000"), result.Legacy!.Credits);
        Assert.False(result.Legacy.SpendControlReached); Assert.Equal("0.0000", result.Legacy.IndividualLimit!.Used);
        Assert.Equal(-1, result.Legacy.IndividualLimit.RemainingPercent); Assert.Equal(long.MaxValue, result.Legacy.IndividualLimit.ResetsAt);
        Assert.Equal("workspace_owner_credits_depleted", result.Legacy.RateLimitReachedType);
        Assert.Equal(GaugeState.Low, BudgetPolicy.Gauge(result.Reading, Now, TimeSpan.FromMinutes(1)).State);
    }

    [Theory]
    [InlineData("absent")]
    [InlineData("null")]
    [InlineData("empty")]
    [InlineData("capped")]
    public void AuthoritativeResetCountDoesNotFollowTheNumberOrExpiryOfDetailRows(string detail)
    {
        var source = JsonNode.Parse(Usage)!;
        var summary = new JsonObject { ["availableCount"] = 9_007_199_254_740_993L }; source["rateLimitResetCredits"] = summary;
        if (detail != "absent") summary["credits"] = detail switch {
            "null" => null, "empty" => new JsonArray(), _ => new JsonArray(
                new JsonObject { ["id"] = "no-expiry", ["resetType"] = "codexRateLimits", ["status"] = "available", ["grantedAt"] = 1, ["expiresAt"] = null },
                new JsonObject { ["id"] = "unknown-expiry", ["resetType"] = "unknown", ["status"] = "redeemed", ["grantedAt"] = 2 }) };
        var result = Parse(source.ToJsonString()); var resets = result.ResetCredits!;
        Assert.True(result.ResetCreditsReported); Assert.Equal(9_007_199_254_740_993L, resets.AvailableCount);
        Assert.Equal(detail != "absent", resets.DetailsReported);
        if (detail is "absent" or "null") Assert.Null(resets.Credits); else Assert.Equal(detail == "empty" ? 0 : 2, resets.Credits!.Count);
        if (detail == "capped") { Assert.True(resets.Credits![0].ExpiresAtReported); Assert.Null(resets.Credits[0].ExpiresAt); Assert.False(resets.Credits[1].ExpiresAtReported); Assert.Equal("redeemed", resets.Credits[1].Status); }
    }

    [Theory]
    [InlineData("usedPercent", "null")]
    [InlineData("usedPercent", "-1")]
    [InlineData("usedPercent", "101")]
    [InlineData("usedPercent", "1.5")]
    [InlineData("usedPercent", "2147483648")]
    [InlineData("usedPercent", "\"80\"")]
    [InlineData("windowDurationMins", "-1")]
    [InlineData("windowDurationMins", "9223372036854775808")]
    [InlineData("resetsAt", "253402300800")]
    public void MalformedPresentQuotaNumbersFailClosed(string field, string value)
    {
        var source = JsonNode.Parse(Usage)!; source["rateLimits"]!["primary"]![field] = JsonNode.Parse(value);
        Assert.Throws<InvalidDataException>(() => Parse(source.ToJsonString()));
    }

    [Theory]
    [InlineData("a.b", "\"a.b\"")]
    [InlineData("quote\"slash\\", "\"quote\\\"slash\\\\\"")]
    [InlineData("astral🌟", "\"astral\\U0001F31F\"")]
    [InlineData("control\n\0", "\"control\\u000A\\u0000\"")]
    public void TomlKeysUseScalarEscapesRatherThanJsonSurrogateEscapes(string value, string expected) => Assert.Equal(expected, CodexUsageReader.TomlString(value));

    [Fact]
    public void InvalidUnicodeDuplicateJsonAndMissingRequiredFieldsCannotBeSilentlyDefaulted()
    {
        Assert.Throws<InvalidDataException>(() => CodexUsageReader.TomlString("bad\ud800"));
        Assert.Throws<InvalidDataException>(() => Parse(Usage.Replace("\"usedPercent\":80", "\"usedPercent\":80,\"usedPercent\":0", StringComparison.Ordinal)));
        var source = JsonNode.Parse(Usage)!; source["rateLimits"]!["primary"]!.AsObject().Remove("usedPercent");
        Assert.Throws<InvalidDataException>(() => Parse(source.ToJsonString()));
        Assert.Throws<InvalidDataException>(() => Parse("{}"));
    }

    [Fact]
    public async Task ControlledInventoryAndServerUseVerifiedPolicyBeforeTheOnlyUsageRead()
    {
        var root = Root();
        try
        {
            var result = await Controlled(root, "codex-success");
            Assert.True(result.Reading.Available);
            foreach (var child in new[] { result.InventoryProcess, result.UsageProcess })
            { Assert.NotNull(child); Assert.True(child.Exited); Assert.True(child.PipesClosed); Assert.Equal(0, child.ExitCode); Assert.False(child.ForcedTermination); }
            var facts = Facts(root, "usage-facts.json"); Assert.Equal(new[] { "initialize", "initialized", "config/read", "account/rateLimits/read" }, Methods(facts));
            AssertGone(root); Assert.DoesNotContain("private-", JsonSerializer.Serialize(result));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Theory]
    [InlineData("codex-inventory-duplicate")]
    [InlineData("codex-inventory-nonzero")]
    [InlineData("codex-wrong-id")]
    [InlineData("codex-malformed")]
    [InlineData("codex-reverse")]
    [InlineData("codex-enabled-server")]
    [InlineData("codex-new-server")]
    [InlineData("codex-policy-change")]
    [InlineData("codex-late-model")]
    [InlineData("codex-duplicate")]
    [InlineData("codex-nonzero")]
    [InlineData("codex-hang-after")]
    public async Task FailedBoundaryNeverReturnsAUsageGaugeAndSettlesBothOriginalChildren(string scenario)
    {
        var root = Root();
        try
        {
            var result = await Controlled(root, scenario);
            Assert.False(result.Reading.Available); Assert.Empty(result.Reading.Windows); AssertGone(root);
            Assert.DoesNotContain("private-", JsonSerializer.Serialize(result));
            foreach (var process in new[] { result.InventoryProcess, result.UsageProcess }.Where(item => item is not null)) { Assert.True(process!.Exited); Assert.True(process.PipesClosed); }
            if (scenario.StartsWith("codex-inventory", StringComparison.Ordinal)) Assert.Null(result.UsageProcess);
            if (scenario is "codex-enabled-server" or "codex-new-server" or "codex-policy-change") Assert.DoesNotContain("account/rateLimits/read", Methods(Facts(root, "usage-facts.json")));
            if (scenario == "codex-nonzero") Assert.Equal(7, result.UsageProcess!.ExitCode);
            if (scenario == "codex-hang-after") Assert.True(result.UsageProcess!.ForcedTermination);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task InventoryUsesTheServerPolicyBeforeGeneratedAppsCanBecomeTransportlessDisableEntries()
    {
        var root = Root();
        try
        {
            var result = await Controlled(root, "codex-generated-apps");
            Assert.True(result.Reading.Available);
            var inventory = Facts(root, "inventory-facts.json"); var server = Facts(root, "usage-facts.json");
            Assert.True(inventory.GetProperty("policyApplied").GetBoolean()); Assert.True(server.GetProperty("policyApplied").GetBoolean());
            Assert.False(inventory.GetProperty("disableMapPresent").GetBoolean()); Assert.True(server.GetProperty("disableMapPresent").GetBoolean());
            Assert.Equal(0, result.InventoryProcess!.ExitCode); Assert.Equal(0, result.UsageProcess!.ExitCode); AssertGone(root);
            Assert.Equal(new[] { "initialize", "initialized", "config/read", "account/rateLimits/read" }, Methods(server));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task LatePositiveReplyAndCallerCancellationDoNotEscapeTheOriginalLifecycle()
    {
        var root = Root(); using var cancel = new CancellationTokenSource(); Task<CodexUsageResult>? original = null;
        try
        {
            var result = await Controlled(root, "codex-success", clock: new ExpireOnObservation()); Assert.False(result.Reading.Available); AssertGone(root);
            original = Controlled(root, "codex-inventory-hang", cancel.Token);
            using var wait = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while (Directory.GetFiles(root, "inventory-facts.json", SearchOption.AllDirectories).Length < 2) await Task.Delay(10, wait.Token);
            cancel.Cancel(); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original); AssertGone(root);
        }
        finally { cancel.Cancel(); if (original is not null) try { await original; } catch (OperationCanceledException) { } if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task InvalidOrCheckoutPathsAndPreCancellationCannotLaunch()
    {
        var root = Root(); using var cancel = new CancellationTokenSource(); cancel.Cancel();
        await Assert.ThrowsAsync<ArgumentException>(() => CodexUsageReader.ReadOwnedAsync("relative", root));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => CodexUsageReader.ReadOwnedAsync(Dotnet, root, cancel.Token)); Assert.False(Directory.Exists(root));
        Directory.CreateDirectory(root); await File.WriteAllTextAsync(Path.Combine(root, ".git"), "controlled checkout marker");
        try { var result = await Controlled(root, "codex-success"); Assert.False(result.Reading.Available); Assert.Null(result.InventoryProcess); }
        finally { Directory.Delete(root, true); }
        Assert.Equal(2, await Program.Main(["--read-codex-usage"]));
    }

    private static JsonElement Facts(string root, string name) { using var doc = JsonDocument.Parse(File.ReadAllText(Assert.Single(Directory.GetFiles(root, name, SearchOption.AllDirectories)))); return doc.RootElement.Clone(); }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OwnedDirectoryAliasResolvesOutsideGitAndStillRefusesARealCheckout(bool intoCheckout)
    {
        var root = Root(); var physical = Path.Combine(root, "physical"); var alias = Path.Combine(root, "alias");
        Directory.CreateDirectory(physical);
        if (intoCheckout) await File.WriteAllTextAsync(Path.Combine(physical, ".git"), "owned checkout marker");
        var target = intoCheckout ? Path.Combine(physical, "nested") : physical; Directory.CreateDirectory(target);
        try
        {
            await CreateAlias(alias, target);
            var result = await Controlled(Path.Combine(alias, "new-state"), "codex-success");
            Assert.Equal(!intoCheckout, result.Reading.Available);
            if (intoCheckout) { Assert.Null(result.InventoryProcess); Assert.False(Directory.Exists(Path.Combine(target, "new-state"))); }
            else
            {
                Assert.NotNull(result.UsageProcess); Assert.True(result.UsageProcess.Exited); AssertGone(physical);
                Assert.DoesNotContain(alias, Facts(physical, "usage-facts.json").GetProperty("cwd").GetString()!, StringComparison.Ordinal);
            }
        }
        finally { if (Directory.Exists(alias)) Directory.Delete(alias); Directory.Delete(root, true); }
    }

    [Theory]
    [InlineData("codex-passive", true)]
    [InlineData("codex-passive-only", false)]
    [InlineData("codex-passive-bad-params", false)]
    [InlineData("codex-passive-request", false)]
    public async Task PassiveAccountNotificationsAreDiscardedWithoutReplacingTheCorrelatedReply(string scenario, bool available)
    {
        var root = Root();
        try
        {
            var result = await Controlled(root, scenario); Assert.Equal(available, result.Reading.Available); AssertGone(root);
            if (available)
            {
                Assert.Equal(20, Assert.Single(result.Reading.Windows).RemainingPercentage); Assert.False(result.OrdinaryUsageAllowed);
                Assert.Equal(new[] { "initialize", "initialized", "config/read", "account/rateLimits/read" }, Methods(Facts(root, "usage-facts.json")));
            }
            else Assert.Empty(result.Reading.Windows);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private static async Task CreateAlias(string alias, string physical)
    {
        if (!OperatingSystem.IsWindows()) { Directory.CreateSymbolicLink(alias, physical); return; }
        // Windows directory junctions require no developer-mode symlink privilege.
        var start = new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe"))
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in new[] { "/d", "/c", "mklink", "/J", alias, physical }) start.ArgumentList.Add(arg);
        using var child = Process.Start(start)!; var exit = child.WaitForExitAsync();
        var output = child.StandardOutput.ReadToEndAsync(); var error = child.StandardError.ReadToEndAsync();
        try { await exit.WaitAsync(TimeSpan.FromSeconds(10)); }
        finally { if (!child.HasExited) child.Kill(); await exit; await Task.WhenAll(output, error); }
        Assert.Equal(0, child.ExitCode); Assert.Equal(Path.GetFullPath(physical), new DirectoryInfo(alias).ResolveLinkTarget(true)!.FullName);
    }
    private static string?[] Methods(JsonElement facts) => facts.GetProperty("methods").EnumerateArray().Select(item => item.GetString()).ToArray();
    private static void AssertGone(string root)
    {
        foreach (var file in Directory.GetFiles(root, "*-facts.json", SearchOption.AllDirectories))
        { using var doc = JsonDocument.Parse(File.ReadAllText(file)); try { using var process = Process.GetProcessById(doc.RootElement.GetProperty("pid").GetInt32()); Assert.True(process.HasExited); } catch (ArgumentException) { } }
    }
    private sealed class FixedTime : TimeProvider { public override DateTimeOffset GetUtcNow() => Now; }
    private sealed class ExpireOnObservation : TimeProvider
    { private long time; public override long TimestampFrequency => TimeSpan.TicksPerSecond; public override long GetTimestamp() => time; public override DateTimeOffset GetUtcNow() { time = TimeSpan.FromSeconds(30).Ticks; return Now; } }
}
