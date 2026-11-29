using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Authored configuration proofs with an invented route; no provider billing or installed-model claim.</summary>
public sealed partial class ClaudeFileSchemaTests
{
    private const string SpendFlag = "--cost-capped";
    private static readonly string[] SpendEnvironmentNames =
        ["CLAUDE_CODE_MAX_OUTPUT_TOKENS", "CLAUDE_CODE_MAX_CONTEXT_TOKENS", "CLAUDE_CODE_DISABLE_1M_CONTEXT"];

    [Fact]
    public async Task CostCappedSchemaUsesFixedNativeArgumentsEnvironmentAndUnchangedPermissions()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await using var fixture = await SpendFixture(deadline.Token);
        var baseline = await SpendPrepare(fixture, "schema", false, deadline.Token);
        var capped = await SpendPrepare(fixture, "schema", true, deadline.Token);
        Assert.Equal(ControlledHandoffFileFixture.TaskId, capped.Stdin);
        Assert.Equal(baseline.Stdin, capped.Stdin); Assert.Equal(baseline.Prompt, capped.Prompt);
        Assert.Equal(TimeSpan.FromMinutes(2), capped.Options.Timeout);
        Assert.Equal(1_048_576, capped.Options.CaptureByteLimit);
        Assert.Null(fixture.SchemaOptions(null, null).FileObservations);
        Assert.NotNull(capped.FileCapture); await capped.FileCapture.RequireAsync(deadline.Token);
        Assert.Equal(await File.ReadAllTextAsync(Path.Combine(baseline.Directory, "settings.json"), deadline.Token),
            (await File.ReadAllTextAsync(Path.Combine(capped.Directory, "settings.json"), deadline.Token))
                .Replace(Path.GetFileName(capped.Directory), Path.GetFileName(baseline.Directory), StringComparison.Ordinal));
        Assert.DoesNotContain((await fixture.Store.ReadEventsAsync(0, 1000, deadline.Token)).Items, row => row.Event.Kind == SceneKind.FileWritten);
        AssertSpendControls(capped.StartInfo());
        Assert.Equal(SpendNormalizedArguments(baseline), SpendNormalizedArguments(capped, removeCaps: true));
        AssertSpendPrivate(capped);
    }

    [Theory]
    [InlineData("generic")]
    [InlineData("recipient")]
    [InlineData("file-observation")]
    [InlineData("coding")]
    [InlineData("schema")]
    public async Task UncappedClaudePrintPathsRetainExistingPolicies(string path)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await using var fixture = await SpendFixture(deadline.Token);
        var launch = await SpendPrepare(fixture, path, false, deadline.Token);
        var start = launch.StartInfo();
        Assert.Contains("--print", start.ArgumentList); Assert.Contains("stream-json", start.ArgumentList);
        Assert.DoesNotContain("--max-budget-usd", start.ArgumentList); Assert.DoesNotContain("--max-turns", start.ArgumentList);
        Assert.DoesNotContain(SpendFlag, start.ArgumentList);
        Assert.All(SpendEnvironmentNames, name => Assert.False(start.Environment.ContainsKey(name)));
        Assert.Equal(ClaudeBitdeerRouteTests.FixtureCredential, start.Environment["ANTHROPIC_AUTH_TOKEN"]);
        AssertSpendPrivate(launch);
    }

    [Theory]
    [InlineData("generic")]
    [InlineData("recipient")]
    [InlineData("file-observation")]
    [InlineData("coding")]
    public async Task TrustedCostCapsApplyToEveryClaudePrintPath(string path)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await using var fixture = await SpendFixture(deadline.Token);
        var baseline = await SpendPrepare(fixture, path, false, deadline.Token);
        var capped = await SpendPrepare(fixture, path, true, deadline.Token);
        Assert.Equal(baseline.Stdin, capped.Stdin); Assert.Equal(baseline.Prompt, capped.Prompt);
        AssertSpendControls(capped.StartInfo());
        Assert.Equal(SpendNormalizedArguments(baseline), SpendNormalizedArguments(capped, removeCaps: true));
        AssertSpendPrivate(capped);
    }

    [Fact]
    public async Task CostCappedQualificationRequiresClosedOptInsBeforeCredentialLookup()
    {
        string[] ordinary = ["--qualify-claude-file-schema-streaming", "--allow-actual-model",
            Path.Combine(Path.GetTempPath(), "authored-cost-parser", "claude.exe"),
            "--bitdeer-model", ClaudeFileSchemaQualification.ControlledModel, "--evidence-root",
            Path.Combine(Path.GetTempPath(), "authored-cost-parser", "evidence")];
        var privateFlag = ClaudeFileSchemaQualification.PrivateRejectedWriteFlag;
        string[][] refused =
        [
            [.. ordinary, SpendFlag],
            ["--qualify-claude-file-schema", .. ordinary[1..], privateFlag, SpendFlag],
            [ordinary[0], .. ordinary[2..], privateFlag, SpendFlag],
            [.. ordinary, privateFlag, SpendFlag, SpendFlag],
            [.. ordinary, SpendFlag, privateFlag],
            [.. ordinary, privateFlag, SpendFlag + "=true"],
            [.. ordinary, privateFlag, SpendFlag, "--unknown"],
        ];
        foreach (var args in refused)
        {
            Assert.False(ClaudeFileSchemaQualification.TryParseDiagnosticArguments(args, out _, out _, out _));
            var lookups = 0;
            Assert.Equal(2, await ClaudeFileSchemaQualification.DispatchAsync(args, _ =>
                { lookups++; throw new InvalidOperationException("forbidden-authored-credential-lookup"); }));
            Assert.Equal(0, lookups);
        }
        Assert.True(ClaudeFileSchemaQualification.TryParseDiagnosticArguments([.. ordinary, privateFlag],
            out var previous, out var privateEnabled));
        Assert.True(privateEnabled); Assert.Equal(ordinary, previous);
        Assert.True(ClaudeFileSchemaQualification.TryParseDiagnosticArguments([.. ordinary, privateFlag, SpendFlag],
            out var parsed, out var capture, out var cost));
        Assert.True(capture && cost); Assert.Equal(ordinary, parsed);
        Assert.DoesNotContain(SpendFlag, parsed);
    }

    [Fact]
    public async Task ControlledCappedManifestBindsActualControlsWithoutChangingDefaultManifest()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var ordinary = SpendRoot(); using var ordinaryOutput = new StringWriter();
        Assert.Equal(0, await ClaudeFileSchemaQualification.RunControlledAsync(ordinary, ordinaryOutput, deadline.Token,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128));
        using var previous = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(ordinary, "prepared-manifest.json"), deadline.Token));
        Assert.False(previous.RootElement.TryGetProperty("CostControls", out _));

        var root = SpendRoot(); using var text = new StringWriter();
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, deadline.Token,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true, costCapped: true);
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), deadline.Token));
        Assert.Equal(0, exit); Assert.True(status.RootElement.GetProperty("Qualified").GetBoolean());
        Assert.True(status.RootElement.GetProperty("ChildClosed").GetBoolean()); Assert.True(status.RootElement.GetProperty("PipesDrained").GetBoolean());
        Assert.True(status.RootElement.GetProperty("BridgeOwnedClosed").GetBoolean()); Assert.Equal(0, status.RootElement.GetProperty("DomainFileWritten").GetInt32());
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), deadline.Token));
        Assert.True(manifest.RootElement.GetProperty("StdinTaskIdOnly").GetBoolean());
        Assert.Equal(120000, manifest.RootElement.GetProperty("BudgetLimits").GetProperty("OwnerTimeoutMilliseconds").GetInt32());
        Assert.Equal(180000, manifest.RootElement.GetProperty("BudgetLimits").GetProperty("OuterTimeoutMilliseconds").GetInt32());
        Assert.True(manifest.RootElement.TryGetProperty("CostControls", out var controls), "enabled-manifest-missing-actual-cost-controls");
        AssertSpendManifest(controls);
        Assert.DoesNotContain(ClaudeBitdeerRouteTests.FixtureCredential, manifest.RootElement.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain(ClaudeBitdeerRouteTests.FixtureCredential, text.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CappedManifestTamperRefusesBeforeNativeStart()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var root = SpendRoot(); using var text = new StringWriter(); var tampered = false;
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, deadline.Token,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true, costCapped: true,
            afterControlledReleasePublished: async _ =>
            {
                var path = Path.Combine(root, "prepared-manifest.json");
                var manifest = JsonNode.Parse(await File.ReadAllBytesAsync(path, deadline.Token))!.AsObject();
                if (manifest["CostControls"] is not JsonObject controls)
                {
                    controls = new JsonObject(); manifest["CostControls"] = controls;
                }
                controls["MaxTurns"] = 9;
                await File.WriteAllTextAsync(path, manifest.ToJsonString(), deadline.Token); tampered = true;
            });
        Assert.True(tampered); Assert.Equal(1, exit);
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), deadline.Token));
        var facts = status.RootElement;
        Assert.False(facts.GetProperty("Qualified").GetBoolean()); Assert.False(facts.GetProperty("Released").GetBoolean());
        Assert.Equal(JsonValueKind.Null, facts.GetProperty("Outcome").ValueKind);
        Assert.False(facts.GetProperty("StartRecorded").GetBoolean()); Assert.False(facts.GetProperty("EndRecorded").GetBoolean());
        Assert.Equal("revalidate-manifest", facts.GetProperty("FirstFailure").GetProperty("Stage").GetString());
        Assert.Equal("invalid-data", facts.GetProperty("FirstFailure").GetProperty("Kind").GetString());
        Assert.False(File.Exists(Path.Combine(root, ClaudeFileSchemaQualification.PrivateRejectedWriteDirectory,
            ClaudeFileSchemaQualification.PrivateRejectedWriteFile)));
    }

    [Fact]
    public async Task SeededPrivateChildCanariesCannotOverrideCapsOrLeakIntoSafeFiles()
    {
        const string poison = "SYNTHETIC_SPEND_CHILD_POISON_NOT_A_CREDENTIAL";
        var route = new ClaudeBitdeerRoute(ClaudeBitdeerRouteTests.FixtureModel, ClaudeBitdeerRouteTests.FixtureCredential, costCapped: true);
        var start = new ProcessStartInfo();
        start.Environment.Clear();
        foreach (var name in SpendEnvironmentNames) start.Environment[name] = poison;
        start.Environment["ANTHROPIC_AUTH_TOKEN"] = poison;
        route.Apply(start);
        Assert.Equal(ClaudeBitdeerRouteTests.FixtureCredential, start.Environment["ANTHROPIC_AUTH_TOKEN"]);
        Assert.Empty(JsonSerializer.SerializeToElement(route).EnumerateObject());
        Assert.DoesNotContain(poison, route.ToString(), StringComparison.Ordinal);
        Assert.Equal("8192", start.Environment["CLAUDE_CODE_MAX_OUTPUT_TOKENS"]);
        Assert.Equal("131072", start.Environment["CLAUDE_CODE_MAX_CONTEXT_TOKENS"]);
        Assert.Equal("1", start.Environment["CLAUDE_CODE_DISABLE_1M_CONTEXT"]);

        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await using var fixture = await SpendFixture(deadline.Token);
        var launch = await SpendPrepare(fixture, "schema", true, deadline.Token);
        AssertSpendControls(launch.StartInfo()); AssertSpendPrivate(launch);
        Assert.DoesNotContain(poison, JsonSerializer.Serialize(launch.Options), StringComparison.Ordinal);
        Assert.All(Directory.EnumerateFiles(launch.Directory, "*", SearchOption.AllDirectories),
            path => Assert.DoesNotContain(poison, Encoding.UTF8.GetString(File.ReadAllBytes(path)), StringComparison.Ordinal));
    }

    private Task<ControlledHandoffFileFixture> SpendFixture(CancellationToken ct) =>
        ControlledHandoffFileFixture.CreateSchemaAsync(SpendRoot(), ClaudeFileSchemaQualification.ControlledModel, ct, output);
    private static string SpendRoot() => Path.Combine(Path.GetTempPath(), "schema-spend-controls", Guid.NewGuid().ToString("N"));
    private static ClaudeBitdeerRoute SpendRoute(bool capped) => capped
        ? new(ClaudeBitdeerRouteTests.FixtureModel, ClaudeBitdeerRouteTests.FixtureCredential, costCapped: true)
        : new(ClaudeBitdeerRouteTests.FixtureModel, ClaudeBitdeerRouteTests.FixtureCredential);
    private static async Task<StandardCliLaunch> SpendPrepare(ControlledHandoffFileFixture fixture, string path, bool capped, CancellationToken ct)
    {
        var route = SpendRoute(capped);
        if (path == "schema")
            return await StandardCliLaunch.PrepareSchemaDiagnosticAsync(fixture.SchemaOptions(null, route), typeof(ClaudeHandoffRun).Assembly.Location, ct);
        if (path == "generic")
            return await StandardCliLaunch.PrepareAsync(new(StandardCliHarness.ClaudeCode, StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(),
                typeof(SyntheticCliProgram).Assembly.Location, fixture.PrivateParent, "spend:generic", fixture.Binding) { BitdeerRoute = route }, ct);
        if (path == "coding")
        {
            var sink = new ClaudeCaptureTests.RecordingSink();
            var launch = new StandardCliOptions(StandardCliHarness.ClaudeCode, StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(),
                typeof(SyntheticCliProgram).Assembly.Location, fixture.PrivateParent, "import.checkpoint", fixture.Binding) { BitdeerRoute = route };
            var coding = new ClaudeCodingOptions(launch, ClaudeCodingRole.Importer, "qualification", "Trusted authored instructions.",
                Encoding.UTF8.GetBytes("Fixture ABI signatures only."), sink.Record,
                _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray()));
            return await StandardCliLaunch.PrepareCodingAsync(coding, ct);
        }
        var seed = fixture.SchemaOptions(null, route);
        var recipient = new ClaudeHandoffOptions(StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), typeof(MindHost).Assembly.Location,
            fixture.PrivateParent, fixture.Checkout, seed.TaskId, fixture.Binding, seed.Handoff,
            seed.ObserveStarted, seed.ObserveEnded, seed.ReadCanonical, seed.ReadIssuedPacket)
        {
            AllowFileTools = true, BitdeerRoute = route, ExecutablePrefix = seed.ExecutablePrefix,
            FileObservations = path == "file-observation" ? new(typeof(ClaudeHandoffRun).Assembly.Location,
                (_, _) => throw new InvalidOperationException("unexpected-file-publication-in-launch-only-test")) : null
        };
        Assert.Contains(path, new[] { "recipient", "file-observation" });
        return await StandardCliLaunch.PrepareRecipientAsync(recipient, ct);
    }
    private static void AssertSpendControls(ProcessStartInfo start)
    {
        Assert.Contains("--print", start.ArgumentList); Assert.Contains("--no-session-persistence", start.ArgumentList);
        Assert.DoesNotContain(SpendFlag, start.ArgumentList);
        foreach (var (flag, expected) in new[] { ("--max-budget-usd", "0.25"), ("--max-turns", "8") })
        {
            Assert.Single(start.ArgumentList, arg => arg == flag);
            var index = start.ArgumentList.IndexOf(flag); Assert.True(index >= 0 && index + 1 < start.ArgumentList.Count);
            Assert.Equal(expected, start.ArgumentList[index + 1]);
        }
        Assert.Equal("8192", start.Environment["CLAUDE_CODE_MAX_OUTPUT_TOKENS"]);
        Assert.Equal("131072", start.Environment["CLAUDE_CODE_MAX_CONTEXT_TOKENS"]);
        Assert.Equal("1", start.Environment["CLAUDE_CODE_DISABLE_1M_CONTEXT"]);
        Assert.False(start.Environment.ContainsKey("BITDEER_API_KEY")); Assert.False(start.Environment.ContainsKey("ANTHROPIC_API_KEY"));
    }
    private static string[] SpendNormalizedArguments(StandardCliLaunch launch, bool removeCaps = false)
    {
        var args = launch.StartInfo().ArgumentList.ToList();
        if (removeCaps)
            foreach (var flag in new[] { "--max-budget-usd", "--max-turns" })
            {
                var index = args.IndexOf(flag); Assert.True(index >= 0); args.RemoveRange(index, 2);
            }
        return args.Select(arg => arg.Replace(launch.Directory, "<private>", StringComparison.Ordinal)).ToArray();
    }
    private static void AssertSpendPrivate(StandardCliLaunch launch)
    {
        var key = ClaudeBitdeerRouteTests.FixtureCredential;
        Assert.Empty(JsonSerializer.SerializeToElement(launch.Options.BitdeerRoute).EnumerateObject());
        Assert.False(JsonSerializer.SerializeToElement(launch.Options).TryGetProperty(nameof(StandardCliOptions.BitdeerRoute), out _));
        Assert.DoesNotContain(key, launch.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(launch.StartInfo().ArgumentList, arg => arg.Contains(key, StringComparison.Ordinal));
        Assert.All(Directory.EnumerateFiles(launch.Directory, "*", SearchOption.AllDirectories),
            path => Assert.DoesNotContain(key, Encoding.UTF8.GetString(File.ReadAllBytes(path)), StringComparison.Ordinal));
    }
    private static void AssertSpendManifest(JsonElement controls)
    {
        Assert.Equal(new[] { "AssumedMaxContextTokens", "Disable1MContext", "Interpretation", "MaxBudgetUsd", "MaxOutputTokens", "MaxTurns", "Policy" },
            controls.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal("bitdeer-print-cost-controls-v1", controls.GetProperty("Policy").GetString());
        Assert.Equal("0.25", controls.GetProperty("MaxBudgetUsd").GetString()); Assert.Equal(8, controls.GetProperty("MaxTurns").GetInt32());
        Assert.Equal(8192, controls.GetProperty("MaxOutputTokens").GetInt32());
        Assert.Equal(131072, controls.GetProperty("AssumedMaxContextTokens").GetInt32());
        Assert.True(controls.GetProperty("Disable1MContext").GetBoolean());
        Assert.Equal("client-estimate-and-assumed-context-not-provider-billing-cap", controls.GetProperty("Interpretation").GetString());
    }
}