using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

public sealed class BitdeerAppRouteTests
{
    internal const string Model = "zai-org/GLM-5.3";
    internal const string FixtureCredential = "controlled-bitdeer-credential-for-engineering-only";

    [Fact]
    public async Task ExplicitRouteReachesTheRealWorkspaceCodingInputsWithoutStartingAModel()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var route = new ClaudeBitdeerRoute(Model, FixtureCredential);
        LiveCodingInputs? observed = null;
        var accountReads = 0;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options with
            { Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath, BitdeerRoute = route },
            action => action(), inputs =>
            {
                observed = inputs;
                return LiveWorkspaceSession.CreateCodingOwner(inputs);
            }, TestContext.Current.CancellationToken,
            accountAllowanceReader: (_, _, _) =>
            {
                accountReads++;
                throw new InvalidOperationException("This controlled route wiring fixture forbids account probes.");
            });
        Assert.NotNull(observed);
        Assert.Same(route, observed.BitdeerRoute);
        Assert.True(owner.Status.Ready);
        Assert.Equal(0, owner.Status.Claude!.CanonicalStarts);
        Assert.Empty(owner.Controller.Document.Events);
        Assert.Equal(0, accountReads);
        await owner.DisposeAsync();
        Assert.True(owner.Status.CloseConfirmed(true));
    }

    [Theory]
    [InlineData("--live", false)]
    [InlineData("--live", true)]
    [InlineData("--verify-live-startup", false)]
    [InlineData("--verify-live-startup", true)]
    [InlineData("--run-live-cohort", false)]
    [InlineData("--run-live-cohort", true)]
    public void ExplicitSupportedModeResolvesOnlyTheFixedProcessVariableOnce(string mode, bool clientLimits)
    {
        var names = new List<string>();
        var args = Arguments(mode, route: true);
        if (clientLimits) args = [.. args, "--claude-bitdeer-client-limits"];
        var options = AppLaunchOptions.Parse(args, name =>
        { names.Add(name); return FixtureCredential; });
        Assert.Equal(new[] { "BITDEER_API_KEY" }, names);
        Assert.Equal(clientLimits, Assert.IsType<ClaudeBitdeerRoute>(options.Live!.BitdeerRoute).ClientLimitsEnabled);
        Assert.Equal(HarnessId.ClaudeCode, options.Live.Harness);
        Assert.Equal(mode == "--run-live-cohort", options.AllowActualModel);
        var json = JsonSerializer.Serialize(options);
        var liveJson = JsonSerializer.Serialize(options.Live);
        Assert.False(json.Contains("BitdeerRoute", StringComparison.Ordinal));
        Assert.False(liveJson.Contains("BitdeerRoute", StringComparison.Ordinal));
        Assert.False(new[] { json, liveJson, options.ToString(), options.Live.ToString() }
            .Any(value => value.Contains(FixtureCredential, StringComparison.Ordinal)), "fixture-credential-in-public-record");
    }

    [Theory]
    [InlineData("replay")]
    [InlineData("--verify-replay")]
    [InlineData("--live")]
    [InlineData("--verify-live-startup")]
    [InlineData("--run-live-cohort")]
    public void DefaultModesNeverResolveProviderCredentials(string mode)
    {
        var args = mode == "replay" ? [] : mode == "--verify-replay" ? new[] { mode } : Arguments(mode, route: false);
        var reads = 0;
        var parsed = AppLaunchOptions.Parse(args, _ =>
        { reads++; throw new InvalidOperationException("Default parsing must not resolve provider credentials."); });
        Assert.Equal(0, reads);
        Assert.Null(parsed.Live?.BitdeerRoute);
    }

    [Theory]
    [InlineData("replay")]
    [InlineData("verify-replay")]
    [InlineData("replay-limits")]
    [InlineData("copilot")]
    [InlineData("implicit-copilot")]
    [InlineData("missing-model")]
    [InlineData("duplicate-model")]
    [InlineData("limits-without-route")]
    [InlineData("duplicate-limits")]
    [InlineData("relative-dotnet")]
    [InlineData("relative-claude")]
    [InlineData("relative-root")]
    [InlineData("cohort-opt-in")]
    [InlineData("cohort-double-opt-in")]
    [InlineData("cohort-workspace")]
    [InlineData("cohort-root")]
    [InlineData("first-party-allowance")]
    [InlineData("handover")]
    [InlineData("unknown-harness")]
    [InlineData("unknown-flag")]
    public void UnsupportedOrIncompleteSelectionFailsBeforeCredentialLookup(string fault)
    {
        var args = Arguments(fault.StartsWith("cohort-", StringComparison.Ordinal) ? "--run-live-cohort" : "--live", route: true).ToList();
        switch (fault)
        {
            case "replay": args = ["--claude-bitdeer-model", Model]; break;
            case "verify-replay": args = ["--verify-replay", "--claude-bitdeer-model", Model]; break;
            case "replay-limits": args = ["--verify-replay", "--claude-bitdeer-client-limits"]; break;
            case "copilot": Replace(args, "--harness", "copilot"); Remove(args, "--claude-executable"); break;
            case "implicit-copilot": Remove(args, "--harness"); Remove(args, "--claude-executable"); break;
            case "missing-model": args.RemoveAt(args.IndexOf("--claude-bitdeer-model") + 1); break;
            case "duplicate-model": args.AddRange(["--claude-bitdeer-model", Model]); break;
            case "limits-without-route": Remove(args, "--claude-bitdeer-model"); args.Add("--claude-bitdeer-client-limits"); break;
            case "duplicate-limits": args.AddRange(["--claude-bitdeer-client-limits", "--claude-bitdeer-client-limits"]); break;
            case "relative-dotnet": Replace(args, "--dotnet", "relative"); break;
            case "relative-claude": Replace(args, "--claude-executable", "relative"); break;
            case "relative-root": Replace(args, "--live-root", "relative"); break;
            case "cohort-opt-in": args.Remove("--allow-actual-model"); break;
            case "cohort-double-opt-in": args.Add("--allow-actual-model"); break;
            case "cohort-workspace": args.AddRange(["--workspace", Path.GetTempPath()]); break;
            case "cohort-root": Remove(args, "--live-root"); break;
            case "first-party-allowance": args.AddRange(["--claude-allowance-executable", NativePlaceholder]); break;
            case "handover": args.AddRange(["--handover-claude-executable", NativePlaceholder]); break;
            case "unknown-harness": Replace(args, "--harness", "unsupported"); break;
            default: args.AddRange(["--claude-bitdeer-key", FixtureCredential]); break;
        }
        var reads = 0;
        var error = Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(args.ToArray(), _ =>
        { reads++; return FixtureCredential; }));
        Assert.Equal(0, reads);
        Assert.False(error.ToString().Contains(FixtureCredential, StringComparison.Ordinal), "fixture-credential-in-diagnostic");
    }

    [Theory]
    [InlineData("model-prefix")]
    [InlineData("model-unicode")]
    [InlineData("missing-key")]
    [InlineData("empty-key")]
    [InlineData("short-key")]
    [InlineData("whitespace-key")]
    [InlineData("control-key")]
    public void ExplicitMalformedRouteUsesCanonicalValidationWithoutEchoingPrivateInput(string fault)
    {
        var args = Arguments("--live", route: true).ToList();
        string? credential = fault switch
        {
            "missing-key" => null, "empty-key" => "", "short-key" => "short",
            "whitespace-key" => FixtureCredential + " space", "control-key" => FixtureCredential + "\n",
            _ => FixtureCredential
        };
        if (fault == "model-prefix") Replace(args, "--claude-bitdeer-model", "https://invalid.example/" + FixtureCredential);
        if (fault == "model-unicode") Replace(args, "--claude-bitdeer-model", Model + "\u2028");
        var names = new List<string>();
        var error = Assert.Throws<InvalidDataException>(() => AppLaunchOptions.Parse(args.ToArray(), name =>
        { names.Add(name); return credential; }));
        Assert.Equal(new[] { "BITDEER_API_KEY" }, names);
        Assert.Equal("claude_bitdeer_route_invalid", error.Message);
        Assert.False(error.ToString().Contains(FixtureCredential, StringComparison.Ordinal), "fixture-credential-in-diagnostic");
    }

    [Theory]
    [InlineData("copilot")]
    [InlineData("codex")]
    [InlineData("first-party-allowance")]
    [InlineData("handover")]
    public void ProgrammaticConflictsFailBeforeOpeningRuntimeState(string fault)
    {
        var route = new ClaudeBitdeerRoute(Model, FixtureCredential);
        var options = new LiveWorkspaceOptions("relative", RunRoot: "relative")
        { Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = "relative", BitdeerRoute = route };
        options = fault switch
        {
            "copilot" => options with { Harness = HarnessId.Copilot },
            "codex" => options with { Harness = HarnessId.Codex },
            "first-party-allowance" => options with { ClaudeAllowanceExecutablePath = "relative" },
            _ => options with { HandoverClaudeExecutablePath = "relative" }
        };
        var error = Assert.Throws<ArgumentException>(() => options.Validate());
        Assert.Contains("scoped Bitdeer route", error.Message, StringComparison.Ordinal);
        Assert.False(error.ToString().Contains(FixtureCredential, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ParsedRouteReachesAllFourActualRoleLaunchesAndTheirPrivateNativeEnvironment()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var args = Arguments("--live", route: true).ToList();
        Replace(args, "--dotnet", paths.Options.DotnetPath);
        Replace(args, "--claude-executable", paths.Options.DotnetPath);
        Replace(args, "--live-root", paths.Root);
        var names = new List<string>();
        var parsed = AppLaunchOptions.Parse(args.ToArray(), name => { names.Add(name); return FixtureCredential; });
        Assert.Equal(new[] { "BITDEER_API_KEY" }, names);
        var route = parsed.Live!.BitdeerRoute;
        LiveCodingInputs? observed = null; LiveClaudeCodingRun? coding = null;
        await using var owner = await LiveWorkspaceSession.OpenAsync(parsed.Live, action => action(), inputs =>
        {
            observed = inputs;
            coding = Assert.IsType<LiveClaudeCodingRun>(LiveWorkspaceSession.CreateCodingOwner(inputs));
            return coding;
        }, TestContext.Current.CancellationToken);
        Assert.NotNull(observed); Assert.NotNull(coding); Assert.Same(route, observed.BitdeerRoute);
        foreach (var role in Enum.GetValues<CodingRole>())
        {
            var launch = coding.CreateLaunchOptions(role);
            Assert.Same(route, launch.BitdeerRoute);
            var prepared = await StandardCliLaunch.PrepareAsync(launch, TestContext.Current.CancellationToken);
            using var connection = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(prepared.Directory, "connection.json"), TestContext.Current.CancellationToken));
            Assert.Equal(observed.Scopes[role].Session, connection.RootElement.GetProperty("session").GetString());
            Assert.Equal(observed.Scopes[role].Grant, connection.RootElement.GetProperty("grantId").GetString());
            // Inspect the actual internal native launch builder without widening the opaque Hooks API or starting it.
            var startInfo = typeof(StandardCliLaunch).GetMethod("StartInfo", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(startInfo);
            var start = Assert.IsType<ProcessStartInfo>(startInfo.Invoke(prepared, null));
            Assert.Equal("https://api-inference.bitdeer.ai", start.Environment["ANTHROPIC_BASE_URL"]);
            Assert.True(string.Equals(FixtureCredential, start.Environment["ANTHROPIC_AUTH_TOKEN"], StringComparison.Ordinal), "private-fixture-route-not-applied");
            foreach (var alias in new[] { "ANTHROPIC_DEFAULT_OPUS_MODEL", "ANTHROPIC_DEFAULT_SONNET_MODEL", "ANTHROPIC_DEFAULT_HAIKU_MODEL" })
                Assert.Equal(Model, start.Environment[alias]);
            Assert.False(start.Environment.ContainsKey("ANTHROPIC_API_KEY"));
            Assert.False(start.ArgumentList.Any(value => value.Contains(FixtureCredential, StringComparison.Ordinal)), "fixture-credential-in-argv");
            foreach (var file in Directory.EnumerateFiles(prepared.Directory, "*", SearchOption.AllDirectories))
            {
                var bytes = await File.ReadAllBytesAsync(file, TestContext.Current.CancellationToken);
                Assert.True(bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(FixtureCredential)) < 0, "fixture-credential-in-persisted-launch-state");
            }
            Assert.False(JsonSerializer.Serialize(launch).Contains(FixtureCredential, StringComparison.Ordinal));
        }
        Assert.Equal(0, owner.Status.Claude!.CanonicalStarts);
        Assert.Empty(owner.Controller.Document.Events);
        await owner.DisposeAsync(); Assert.True(owner.Status.CloseConfirmed(true));
    }

    private static string NativePlaceholder => Path.Combine(Path.GetTempPath(), "controlled-native.exe");
    private static string[] Arguments(string mode, bool route)
    {
        var args = new List<string> { mode, "--dotnet", NativePlaceholder, "--harness", "claude-code",
            "--claude-executable", NativePlaceholder, "--live-root", Path.Combine(Path.GetTempPath(), "unopened-bitdeer-parser-root") };
        if (mode == "--run-live-cohort") args.AddRange(["--allow-actual-model", "--relate-binary", NativePlaceholder]);
        if (route) args.AddRange(["--claude-bitdeer-model", Model]);
        return args.ToArray();
    }
    private static void Replace(List<string> args, string flag, string value) => args[args.IndexOf(flag) + 1] = value;
    private static void Remove(List<string> args, string flag) => args.RemoveRange(args.IndexOf(flag), 2);
}
