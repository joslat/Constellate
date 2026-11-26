using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeSourceQualificationTests(ITestOutputHelper diagnosticOutput)
{
    [Theory]
    [InlineData("missing-opt-in")]
    [InlineData("wrong-opt-in")]
    [InlineData("extra")]
    [InlineData("relative")]
    [InlineData("missing-file")]
    [InlineData("wrapper")]
    [InlineData("wrong-mode")]
    public async Task DispatchRequiresExactExplicitOptInAndNativeFileWithoutStartingAnything(string mutation)
    {
        var path = await NativePlaceholderAsync(); var calls = 0;
        if (mutation == "wrapper") await File.WriteAllTextAsync(path + ".cmd", "Dispatch-only wrapper placeholder; never executed.");
        var args = mutation switch
        {
            "missing-opt-in" => new[] { "--qualify-claude-source", path },
            "wrong-opt-in" => ["--qualify-claude-source", "--allow-actual-model=no", path],
            "extra" => ["--qualify-claude-source", "--allow-actual-model", path, "extra"],
            "relative" => ["--qualify-claude-source", "--allow-actual-model", Path.GetFileName(path)],
            "missing-file" => ["--qualify-claude-source", "--allow-actual-model", Path.Combine(ClaudeCaptureTests.PrivateRoot(), Path.GetFileName(path))],
            "wrapper" => ["--qualify-claude-source", "--allow-actual-model", path + ".cmd"],
            _ => ["--qualify-standard-cli", "--allow-actual-model", path]
        };
        var exit = await ClaudeSourceQualification.DispatchAsync(args, _ => { calls++; return Task.FromResult(0); });
        Assert.Equal(2, exit); Assert.Equal(0, calls);
    }

    [Fact]
    public async Task ExactDispatchInvokesOnceAndReturnsItsOriginalResult()
    {
        var path = await NativePlaceholderAsync(); var calls = 0;
        var original = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = ClaudeSourceQualification.DispatchAsync(["--qualify-claude-source", "--allow-actual-model", path], value =>
        { calls++; Assert.Equal(path, value); return original.Task; });
        Assert.Same(original.Task, task); Assert.Equal(1, calls); Assert.False(task.IsCompleted);
        original.SetResult(1); Assert.Equal(1, await task); Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("coding", true)]
    [InlineData("fail", false)]
    public async Task ControlledCompositionUsesRealHostAndProductionBridgeButNeverExecutesSource(string mode, bool expected)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(80));
        // Keep the composed private run below Git for Windows' ordinary path limits.
        var parent = Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "q", Guid.NewGuid().ToString("N"));
        StandardCliQualification.CreatePrivate(parent); using var output = new StringWriter();
        var diagnostics = new CodingCaptureDiagnostics("source-qualification." + mode, observeSink: false);
        var exit = await ClaudeSourceQualification.RunControlledAsync(mode, parent, output, timeout.Token);
        diagnostics.ReportComposition(diagnosticOutput, parent);
        Assert.Equal(expected ? 0 : 1, exit);
        var root = Assert.Single(Directory.GetDirectories(parent, "qualification-*"));
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "status.json")));
        Assert.True(status.RootElement.GetProperty("syntheticSetup").GetBoolean());
        Assert.False(status.RootElement.GetProperty("sourceExecuted").GetBoolean());
        Assert.Equal(expected, status.RootElement.GetProperty("qualified").GetBoolean());

        var observer = status.RootElement.GetProperty("observer");
        Assert.Equal(1, observer.GetProperty("schemaVersion").GetInt32());
        Assert.True(observer.GetProperty("entered").GetBoolean());
        Assert.Equal(expected, observer.GetProperty("identityBound").GetBoolean());
        Assert.Equal("RanToCompletion", observer.GetProperty("taskStatus").GetString());
        Assert.Equal("RanToCompletion", observer.GetProperty("cliSettlementTaskStatus").GetString());
        Assert.Equal(JsonValueKind.Null, observer.GetProperty("exceptionType").ValueKind);
        Assert.Equal(JsonValueKind.Null, observer.GetProperty("exceptionHResult").ValueKind);
        Assert.Equal(new[] { "cliSettlementTaskStatus", "entered", "exceptionHResult", "exceptionType",
            "identityBound", "schemaVersion", "taskStatus", "tokenCancellationObserved" },
            observer.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));

        var summary = output.ToString(); Assert.Contains("syntheticSetup=True", summary, StringComparison.Ordinal); Assert.Contains("sourceExecuted=False", summary, StringComparison.Ordinal);
        Assert.False(new[] { root, "Synthetic qualification assumption", "artifact:", "receipt:", "Bearer", "CONSTELLATE_STANDARD_TOKEN" }.Any(value => summary.Contains(value, StringComparison.Ordinal)), "private-evidence-in-summary");
        Assert.Empty(Directory.GetFiles(root, "*.csproj", SearchOption.AllDirectories));
        Assert.Empty(Directory.GetFiles(root, "*.dll", SearchOption.AllDirectories));
        if (expected)
        {
            using var proof = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "source-proof.json")));
            Assert.NotEqual(proof.RootElement.GetProperty("canonicalSession").GetString(), proof.RootElement.GetProperty("nativeSession").GetString());
            var snapshot = proof.RootElement.GetProperty("SnapshotPath").GetString()!;
            Assert.Equal(proof.RootElement.GetProperty("Digest").GetString(), ClaudeSourceCapture.Digest(await File.ReadAllBytesAsync(snapshot)));
            Assert.True(status.RootElement.GetProperty("bridgeIdentityMatched").GetBoolean() && status.RootElement.GetProperty("bridgeExitObserved").GetBoolean());
            var before = JsonSerializer.Deserialize<RecordedEvent[]>(await File.ReadAllBytesAsync(Path.Combine(root, "before.json")), SceneEventJson.Options)!;
            var setup = Assert.Single(before, item => item.Event.Kind == SceneKind.SessionStarted);
            Assert.Equal("synthetic-qualification-setup", setup.Event.Payload.GetProperty("role").GetString());
            Assert.Equal("agent-inferred", Assert.Single(before, item => item.Event.Kind == SceneKind.InputNeeded).Event.Payload.GetProperty("Revision").GetProperty("basis").GetString());
            Assert.DoesNotContain(before, item => item.Event.Session == proof.RootElement.GetProperty("canonicalSession").GetString());
            Assert.DoesNotContain(before, item => item.Event.Kind == SceneKind.InputAnswered);
            using var capture = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "capture.json")));
            using var mcp = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(capture.RootElement.GetProperty("PrivateDirectory").GetString()!, "mcp.json")));
            var bridgeArgs = mcp.RootElement.GetProperty("mcpServers").GetProperty("constellate").GetProperty("args");
            Assert.Equal(typeof(MindHost).Assembly.Location, bridgeArgs[0].GetString()); Assert.Equal("bridge-owned", bridgeArgs[1].GetString());
        }
        else Assert.False(File.Exists(Path.Combine(root, "source-proof.json")));
    }

    private static async Task<string> NativePlaceholderAsync()
    {
        var path = Path.Combine(ClaudeCaptureTests.PrivateRoot(), OperatingSystem.IsWindows() ? "claude.exe" : "claude");
        await File.WriteAllTextAsync(path, "Dispatch-only placeholder; never executed."); return path;
    }
}
