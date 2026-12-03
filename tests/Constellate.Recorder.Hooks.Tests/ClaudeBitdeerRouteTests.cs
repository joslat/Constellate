using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Controlled engineering with an invented key; no vendor/model/provider request is made.</summary>
public sealed class ClaudeBitdeerRouteTests
{
    internal const string FixtureModel = "zai-org/GLM-controlled-fixture";
    internal const string FixtureCredential = "invented-fixture-key-not-a-real-credential";
    private static readonly string[] Aliases = ["ANTHROPIC_DEFAULT_OPUS_MODEL", "ANTHROPIC_DEFAULT_SONNET_MODEL", "ANTHROPIC_DEFAULT_HAIKU_MODEL"];

    [Fact]
    public async Task ExplicitRouteReachesTheNativeChildWithoutPersistingCredentials()
    {
        var route = new ClaudeBitdeerRoute(FixtureModel, FixtureCredential);
        var options = Options(route);
        var launch = await StandardCliLaunch.PrepareAsync(options);
        var result = await RunControlledChildAsync(launch.StartInfo());
        using var observed = JsonDocument.Parse(result);
        Assert.True(observed.RootElement.GetProperty("Matched").GetBoolean(), "explicit-route-not-delivered-to-owned-child");
        AssertPrivate(launch, route, options);
    }

    [Fact]
    public async Task IsolatedParentOverridesStayUnchangedAndDefaultRoutesStripThem()
    {
        var launch = await StandardCliLaunch.PrepareAsync(Options(mode: "--probe-bitdeer-isolation"));
        using var observed = JsonDocument.Parse(await RunControlledChildAsync(launch.StartInfo()));
        Assert.Equal(new[] { "DefaultStripped", "ExplicitScoped", "ParentUnchanged", "PrivateConfiguration" }, observed.RootElement.EnumerateObject().Select(p => p.Name));
        Assert.All(observed.RootElement.EnumerateObject(), field => Assert.True(field.Value.GetBoolean(), field.Name));
    }

    [Fact]
    public async Task ExplicitRouteKeepsEveryReadOnlyArgumentAndDefaultModelPolicy()
    {
        var plain = await StandardCliLaunch.PrepareAsync(Options());
        var routed = await StandardCliLaunch.PrepareAsync(Options(new(FixtureModel, FixtureCredential)));
        Assert.Equal(Normalize(plain), Normalize(routed));
        Assert.Equal("sonnet", routed.StartInfo().ArgumentList.SkipWhile(a => a != "--model").Skip(1).First());
        var additions = routed.StartInfo().Environment.Keys.Except(plain.StartInfo().Environment.Keys).Order().ToArray();
        Assert.Equal(Aliases.Concat(["ANTHROPIC_AUTH_TOKEN", "ANTHROPIC_BASE_URL"]).Order(), additions);
        Assert.Equal(plain.Prompt, routed.Prompt); Assert.Equal(plain.Stdin, routed.Stdin);
    }

    [Theory]
    [InlineData(ClaudeCodingRole.Importer, false)]
    [InlineData(ClaudeCodingRole.Control, false)]
    [InlineData(ClaudeCodingRole.Proposer, false)]
    [InlineData(ClaudeCodingRole.Fixer, false)]
    [InlineData(ClaudeCodingRole.Importer, true)]
    [InlineData(ClaudeCodingRole.Control, true)]
    [InlineData(ClaudeCodingRole.Proposer, true)]
    [InlineData(ClaudeCodingRole.Fixer, true)]
    public async Task FixedCodingRolesRetainTheirPoliciesAndApplyOnlyRequestedClientLimits(ClaudeCodingRole role, bool clientLimits)
    {
        async Task<StandardCliLaunch> Prepare(ClaudeBitdeerRoute? route)
        {
            var key = role == ClaudeCodingRole.Control ? "summary.format" : "import.checkpoint";
            var launchOptions = Options(route, decisionKey: key);
            Directory.CreateDirectory(launchOptions.PrivateParent);
            var bytes = Encoding.UTF8.GetBytes("// Controlled failed source; never executed.\r\n");
            var path = Path.Combine(launchOptions.PrivateParent, "failed.cs"); await File.WriteAllBytesAsync(path, bytes);
            var source = new ClaudeSourceInput(path, ClaudeSourceCapture.Digest(bytes), "artifact:failed");
            var evidence = new Evidence(new("check:failed", false, 17, "before", 23, [17], DateTimeOffset.UnixEpoch),
                new(source.ArtifactId, "ImportBatch.cs", source.Digest));
            var rule = role == ClaudeCodingRole.Fixer ? ClaudeCaptureTests.Rule with { Basis = "user-stated", State = "approved" } : ClaudeCaptureTests.Rule;
            var sink = new ClaudeCaptureTests.RecordingSink();
            var coding = new ClaudeCodingOptions(launchOptions, role, "qualification", role == ClaudeCodingRole.Fixer ? "" : "Use only the trusted fixture ABI.",
                Encoding.UTF8.GetBytes("Fixture ABI signatures only."), sink.Record, _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray()))
            { ExpectedRevision = rule, FailedImporter = role is ClaudeCodingRole.Proposer or ClaudeCodingRole.Fixer ? source : null,
                ExpectedEvidence = role == ClaudeCodingRole.Proposer ? evidence : null };
            return await StandardCliLaunch.PrepareCodingAsync(coding, default);
        }
        var baseline = await Prepare(null);
        var route = clientLimits ? ClaudeBitdeerRoute.WithClientLimits(FixtureModel, FixtureCredential) : new(FixtureModel, FixtureCredential);
        var routed = await Prepare(route);
        var expectedArgs = Normalize(baseline);
        if (clientLimits) expectedArgs = [.. expectedArgs, "--max-budget-usd", "0.25", "--max-turns", "8"];
        Assert.Equal(expectedArgs, Normalize(routed));
        Assert.Equal(baseline.Prompt, routed.Prompt); Assert.Equal(baseline.Stdin, routed.Stdin);
        var start = routed.StartInfo();
        Assert.True(RouteMatches(start), "role-route-not-scoped");
        string? EnvironmentValue(string name) => start.Environment.TryGetValue(name, out var value) ? value : null;
        Assert.Equal(clientLimits ? "8192" : null, EnvironmentValue("CLAUDE_CODE_MAX_OUTPUT_TOKENS"));
        Assert.Equal(clientLimits ? "131072" : null, EnvironmentValue("CLAUDE_CODE_MAX_CONTEXT_TOKENS"));
        Assert.Equal(clientLimits ? "1" : null, EnvironmentValue("CLAUDE_CODE_DISABLE_1M_CONTEXT"));
        AssertPrivate(routed, route, routed.Options);
    }

    [Fact]
    public async Task UnsupportedHarnessRefusesBeforeFilesystemOrGitSideEffects()
    {
        var options = Options(new(FixtureModel, FixtureCredential), StandardCliHarness.Codex);
        Assert.False(Directory.Exists(options.PrivateParent));
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => StandardCliLaunch.PrepareAsync(options));
        Assert.Equal("standard_cli_launch_invalid", error.Message);
        Assert.False(Directory.Exists(options.PrivateParent));
        Assert.DoesNotContain(FixtureCredential, error.ToString());
    }

    [Theory]
    [InlineData("", "invented-fixture-key-not-a-real-credential")]
    [InlineData("zai-org/GLM-", "invented-fixture-key-not-a-real-credential")]
    [InlineData("openai/model", "invented-fixture-key-not-a-real-credential")]
    [InlineData("zai-org/GLM-valid\n", "invented-fixture-key-not-a-real-credential")]
    [InlineData("zai-org/GLM-雪", "invented-fixture-key-not-a-real-credential")]
    [InlineData("zai-org/GLM-valid", "")]
    [InlineData("zai-org/GLM-valid", "short")]
    [InlineData("zai-org/GLM-valid", "invented key with whitespace")]
    [InlineData("zai-org/GLM-valid", "invented-fixture-key\0bad")]
    public void InvalidSelectionsRefuseWithASafeFixedError(string model, string credential)
    {
        var error = Assert.Throws<InvalidDataException>(() => new ClaudeBitdeerRoute(model, credential));
        Assert.Equal("claude_bitdeer_route_invalid", error.Message);
        Assert.DoesNotContain(FixtureCredential, error.ToString());
    }

    [Fact]
    public void NullAndOverlongInputsRefuseWhileExactBoundsRemainPrivate()
    {
        foreach (var invalid in new Action[]
        {
            () => _ = new ClaudeBitdeerRoute(null!, FixtureCredential),
            () => _ = new ClaudeBitdeerRoute(FixtureModel, null!),
            () => _ = new ClaudeBitdeerRoute("zai-org/GLM-" + new string('a', 117), FixtureCredential),
            () => _ = new ClaudeBitdeerRoute(FixtureModel, new string('k', 8193))
        }) Assert.Equal("claude_bitdeer_route_invalid", Assert.Throws<InvalidDataException>(invalid).Message);
        var bounded = new ClaudeBitdeerRoute("zai-org/GLM-" + new string('a', 116), new string('k', 8192));
        var start = new ProcessStartInfo(); start.Environment.Clear(); bounded.Apply(start);
        Assert.Equal(8192, start.Environment["ANTHROPIC_AUTH_TOKEN"]!.Length);
        Assert.Equal(128, start.Environment["ANTHROPIC_DEFAULT_SONNET_MODEL"]!.Length);
        Assert.Empty(JsonSerializer.SerializeToElement(bounded).EnumerateObject());
    }

    internal static bool ChildRouteMatchesFixture() => RouteMatchesEnvironment(Environment.GetEnvironmentVariable);

    internal static async Task<object> ProbeIsolationAsync()
    {
        // This entry runs only in an isolated controlled child. Never mutate the test runner's environment.
        var poisons = Aliases.Concat(["ANTHROPIC_AUTH_TOKEN", "ANTHROPIC_API_KEY", "ANTHROPIC_BASE_URL", "BITDEER_API_KEY", "OPENAI_API_KEY", "AZURE_OPENAI_API_KEY", "GITHUB_TOKEN"])
            .ToDictionary(name => name, name => "invented-parent-override-" + name);
        foreach (var (name, value) in poisons) Environment.SetEnvironmentVariable(name, value);
        var plain = await StandardCliLaunch.PrepareAsync(Options());
        var route = new ClaudeBitdeerRoute(FixtureModel, FixtureCredential);
        var routed = await StandardCliLaunch.PrepareAsync(Options(route));
        var codex = await StandardCliLaunch.PrepareAsync(Options(harness: StandardCliHarness.Codex));
        var privateSafe = PrivateSafe(routed, route, routed.Options);
        return new
        {
            DefaultStripped = poisons.Keys.All(name => !plain.StartInfo().Environment.ContainsKey(name) && !codex.StartInfo().Environment.ContainsKey(name)),
            ExplicitScoped = RouteMatches(routed.StartInfo()),
            ParentUnchanged = poisons.All(pair => Environment.GetEnvironmentVariable(pair.Key) == pair.Value),
            PrivateConfiguration = privateSafe
        };
    }

    private static bool RouteMatches(ProcessStartInfo start) => RouteMatchesEnvironment(name => start.Environment.TryGetValue(name, out var value) ? value : null);
    private static bool RouteMatchesEnvironment(Func<string, string?> get) => get("ANTHROPIC_BASE_URL") == "https://api-inference.bitdeer.ai" &&
        get("ANTHROPIC_AUTH_TOKEN") == FixtureCredential && Aliases.All(name => get(name) == FixtureModel) &&
        new[] { "ANTHROPIC_API_KEY", "BITDEER_API_KEY", "OPENAI_API_KEY", "AZURE_OPENAI_API_KEY", "GITHUB_TOKEN" }.All(name => get(name) is null);

    private static StandardCliOptions Options(ClaudeBitdeerRoute? route = null, StandardCliHarness harness = StandardCliHarness.ClaudeCode,
        string mode = "--inspect-bitdeer-route", string decisionKey = "qualification.rule") => new(harness, StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(),
            typeof(SyntheticCliProgram).Assembly.Location, Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "bitdeer-route", Guid.NewGuid().ToString("N")),
            decisionKey, StandardCliProtocolTests.Binding())
        { BitdeerRoute = route, ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, mode] };

    private static string[] Normalize(StandardCliLaunch launch) => launch.StartInfo().ArgumentList.Select(arg => arg.Replace(launch.Directory, "<private>", StringComparison.Ordinal)).ToArray();
    private static bool PrivateSafe(StandardCliLaunch launch, ClaudeBitdeerRoute route, StandardCliOptions options) =>
        !launch.StartInfo().ArgumentList.Any(arg => arg.Contains(FixtureCredential, StringComparison.Ordinal)) &&
        new[] { route.ToString(), options.ToString(), launch.ToString(), JsonSerializer.Serialize(route), JsonSerializer.Serialize(options) }.All(text => !text.Contains(FixtureCredential, StringComparison.Ordinal)) &&
        Directory.EnumerateFiles(launch.Directory, "*", SearchOption.AllDirectories).All(path => !Encoding.UTF8.GetString(File.ReadAllBytes(path)).Contains(FixtureCredential, StringComparison.Ordinal));
    private static void AssertPrivate(StandardCliLaunch launch, ClaudeBitdeerRoute route, StandardCliOptions options)
    {
        Assert.Empty(JsonSerializer.SerializeToElement(route).EnumerateObject());
        Assert.False(JsonSerializer.SerializeToElement(options).TryGetProperty(nameof(options.BitdeerRoute), out _));
        Assert.True(PrivateSafe(launch, route, options), "fixture-credential-leaked");
    }

    private static async Task<string> RunControlledChildAsync(ProcessStartInfo start)
    {
        using var child = Process.Start(start) ?? throw new InvalidOperationException("controlled-route-child-not-started");
        child.StandardInput.Close();
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var exit = child.WaitForExitAsync(); var settled = Task.WhenAll(stdout, stderr, exit);
        try
        {
            await settled.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Equal(0, child.ExitCode); Assert.Empty(await stderr);
            return await stdout;
        }
        finally
        {
            if (!child.HasExited) child.Kill(entireProcessTree: true);
            await settled;
        }
    }
}
