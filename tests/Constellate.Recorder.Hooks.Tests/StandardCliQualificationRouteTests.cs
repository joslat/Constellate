using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Controlled qualification dispatch/launch checks with an invented key; no model is invoked.</summary>
public sealed class StandardCliQualificationRouteTests
{
    [Fact]
    public async Task ExplicitOptInReachesTheActualQualificationLaunchWithoutPersistingTheKey()
    {
        var lookups = 0; var invocations = 0;
        var result = await StandardCliQualification.DispatchAsync(ExplicitArgs(), name =>
        {
            Assert.Equal("BITDEER_API_KEY", name); lookups++;
            return ClaudeBitdeerRouteTests.FixtureCredential;
        }, async (harness, executable, route) =>
        {
            invocations++; Assert.Equal("claude", harness); Assert.NotNull(route);
            var options = StandardCliQualification.CreateLaunchOptions(StandardCliHarness.ClaudeCode, executable,
                Parent(), StandardCliProtocolTests.Binding(), route);
            var launch = await StandardCliLaunch.PrepareAsync(options);
            Assert.Same(route, launch.Options.BitdeerRoute);
            var start = launch.StartInfo();
            Assert.Equal("https://api-inference.bitdeer.ai", start.Environment["ANTHROPIC_BASE_URL"]);
            Assert.Equal(ClaudeBitdeerRouteTests.FixtureCredential, start.Environment["ANTHROPIC_AUTH_TOKEN"]);
            foreach (var alias in new[] { "OPUS", "SONNET", "HAIKU" })
                Assert.Equal(ClaudeBitdeerRouteTests.FixtureModel, start.Environment["ANTHROPIC_DEFAULT_" + alias + "_MODEL"]);
            Assert.False(start.Environment.ContainsKey("BITDEER_API_KEY"));
            Assert.False(start.Environment.ContainsKey("ANTHROPIC_API_KEY"));
            Assert.DoesNotContain(start.ArgumentList, arg => arg.Contains(ClaudeBitdeerRouteTests.FixtureCredential, StringComparison.Ordinal));
            Assert.DoesNotContain(ClaudeBitdeerRouteTests.FixtureCredential, JsonSerializer.Serialize(options));
            Assert.All(Directory.EnumerateFiles(launch.Directory, "*", SearchOption.AllDirectories),
                path => Assert.DoesNotContain(ClaudeBitdeerRouteTests.FixtureCredential, Encoding.UTF8.GetString(File.ReadAllBytes(path))));
            return 73;
        });
        Assert.Equal(73, result); Assert.Equal(1, lookups); Assert.Equal(1, invocations);
    }

    [Theory]
    [InlineData("claude", StandardCliHarness.ClaudeCode)]
    [InlineData("codex", StandardCliHarness.Codex)]
    public async Task ExistingSavedLoginModesResolveNoProviderKeyAndKeepDefaultStripping(string name, StandardCliHarness harness)
    {
        var calls = 0;
        var result = await StandardCliQualification.DispatchAsync(
            ["--qualify-standard-cli", "--allow-actual-model", name, StandardCliRunTests.Dotnet()],
            _ => throw new InvalidOperationException("Unexpected provider credential lookup"),
            async (actual, executable, route) =>
            {
                calls++; Assert.Equal(name, actual); Assert.Null(route);
                var launch = await StandardCliLaunch.PrepareAsync(StandardCliQualification.CreateLaunchOptions(
                    harness, executable, Parent(), StandardCliProtocolTests.Binding(), route));
                Assert.DoesNotContain(launch.StartInfo().Environment.Keys,
                    key => key.StartsWith("ANTHROPIC", StringComparison.OrdinalIgnoreCase) || key == "BITDEER_API_KEY");
                return 74;
            });
        Assert.Equal(74, result); Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("missing-opt-in")]
    [InlineData("codex-route")]
    [InlineData("unknown-harness")]
    [InlineData("missing-model")]
    [InlineData("repeated-route")]
    [InlineData("unknown-flag")]
    [InlineData("relative-executable")]
    [InlineData("missing-executable")]
    public async Task MalformedAndUnsupportedInvocationsRefuseWithoutCredentialLookupOrLaunch(string variant)
    {
        var args = ExplicitArgs().ToList();
        switch (variant)
        {
            case "missing-opt-in": args.RemoveAt(1); break;
            case "codex-route": args[2] = "codex"; break;
            case "unknown-harness": args[2] = "other"; break;
            case "missing-model": args.RemoveAt(5); break;
            case "repeated-route": args.AddRange(["--bitdeer-model", ClaudeBitdeerRouteTests.FixtureModel]); break;
            case "unknown-flag": args[4] = "--provider"; break;
            case "relative-executable": args[3] = "claude.exe"; break;
            case "missing-executable": args[3] = Path.Combine(Parent(), "missing.exe"); break;
        }
        Assert.Equal(2, await StandardCliQualification.DispatchAsync(args.ToArray(),
            _ => throw new InvalidOperationException("Unexpected provider credential lookup"),
            (_, _, _) => throw new InvalidOperationException("Unexpected qualification launch")));
    }

    [Theory]
    [InlineData("", "invented-fixture-key-not-a-real-credential")]
    [InlineData("openai/other", "invented-fixture-key-not-a-real-credential")]
    [InlineData("zai-org/GLM-controlled-fixture", null)]
    [InlineData("zai-org/GLM-controlled-fixture", "short")]
    [InlineData("zai-org/GLM-controlled-fixture", "invalid key with spaces")]
    public async Task InvalidExplicitSelectionRefusesThroughTheCanonicalValidatorBeforeLaunch(string model, string? credential)
    {
        var args = ExplicitArgs(); args[5] = model; var lookups = 0;
        Assert.Equal(2, await StandardCliQualification.DispatchAsync(args,
            name => { Assert.Equal("BITDEER_API_KEY", name); lookups++; return credential; },
            (_, _, _) => throw new InvalidOperationException("Unexpected qualification launch")));
        Assert.Equal(1, lookups);
    }

    private static string[] ExplicitArgs() => ["--qualify-standard-cli", "--allow-actual-model", "claude",
        StandardCliRunTests.Dotnet(), "--bitdeer-model", ClaudeBitdeerRouteTests.FixtureModel];
    private static string Parent() => Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests",
        "obj", "qualification-route", Guid.NewGuid().ToString("N"));
}
