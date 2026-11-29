using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    [Fact]
    public void Production07RootHookRecordingUsesOneClosedTerminalSelectorAndPreservesOldGrammar()
    {
        var args = Production07Arguments(Production07Root());
        Assert.True(ClaudeFileProductionQualification.TryParseArguments(args, out var old)); Assert.Equal(args, old);
        Assert.True(ClaudeFileProductionQualification.TryParseArguments([.. args, "--observe-tools"], out var tools)); Assert.Equal(args, tools);
        Assert.True(ClaudeFileProductionQualification.TryParseArguments([.. args, "--observe-root-hooks"], out var root)); Assert.Equal(args, root);
    }

    [Fact]
    public async Task Production07RootHookRecordingRejectsMisplacedDuplicateAndCombinedSelectorsBeforeKeys()
    {
        var root = Production07Root(); var args = Production07Arguments(root);
        string[][] malformed = [["--observe-root-hooks", .. args], [.. args, "--observe-root-hooks", "--observe-root-hooks"],
            [.. args, "--observe-tools", "--observe-root-hooks"], [.. args, "--observe-root-hooks", "--observe-tools"]];
        var lookups = 0;
        foreach (var input in malformed)
        {
            Assert.False(ClaudeFileProductionQualification.TryParseArguments(input, out _));
            Assert.Equal(2, await ClaudeFileProductionQualification.DispatchAsync(input, _ => { lookups++; throw new InvalidOperationException("forbidden-root-selector-key-read"); }));
        }
        Assert.Equal(0, lookups); Assert.False(Path.Exists(root));
    }

    [Fact]
    public async Task Production07RootHookRecordingControlledQualifierUsesRealHelpersAndReopenedLiteralReceipts()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var root = Production07Root(); using var output = new StringWriter();
        Assert.Equal(0, await ClaudeFileProductionQualification.RunControlledAsync(root, output, deadline.Token, observeRootHooks: true));
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), deadline.Token)); var prepared = manifest.RootElement;
        Assert.True(prepared.TryGetProperty("RootHookRecording", out var policy), "The same prepared original must explicitly bind root-hook recording.");
        Assert.True(policy.GetProperty("Enabled").GetBoolean()); Assert.True(policy.GetProperty("HostOwnerOptIn").GetBoolean());
        Assert.True(prepared.GetProperty("ToolRecording").GetProperty("Enabled").GetBoolean()); Assert.True(prepared.GetProperty("PersistRawOutput").GetBoolean());
        Assert.Contains(prepared.GetProperty("Files").EnumerateArray(), row => row.GetProperty("Path").GetString() == "root-hook-capture/capture.json");
        Assert.DoesNotContain(ClaudeBitdeerRouteTests.FixtureCredential, prepared.GetRawText()); Assert.DoesNotContain("ROOT_PRIVATE", prepared.GetRawText());
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "production-status.json"), deadline.Token)); var facts = status.RootElement;
        Assert.True(facts.GetProperty("Qualified").GetBoolean()); Assert.False(facts.GetProperty("NativeModelExecuted").GetBoolean());
        Assert.False(facts.GetProperty("InstalledNativeProductionPassed").GetBoolean());
        Assert.True(facts.GetProperty("CleanupConfirmed").GetBoolean() && facts.GetProperty("FixtureCleanupConfirmed").GetBoolean());
        Assert.Equal(3, facts.GetProperty("VersionCount").GetInt32()); Assert.Equal(3, facts.GetProperty("ReopenedReceipts").GetInt32());
        Assert.Equal(5, facts.GetProperty("ToolRecording").GetProperty("ToolCalledCount").GetInt32());
        Assert.Equal(5, facts.GetProperty("ToolRecording").GetProperty("ToolReturnedCount").GetInt32());
        var hooks = facts.GetProperty("RootHookRecording");
        Assert.Equal(4, hooks.GetProperty("NotificationCount").GetInt32()); Assert.Equal(2, hooks.GetProperty("UserPromptSubmitCount").GetInt32());
        Assert.Equal(2, hooks.GetProperty("StopCount").GetInt32()); Assert.Equal(4, hooks.GetProperty("ReopenedReceipts").GetInt32());
        Assert.True(hooks.GetProperty("CanonicalReceiptsVerified").GetBoolean()); Assert.True(hooks.GetProperty("OriginalBytesVerified").GetBoolean());
        Assert.True(hooks.GetProperty("BeforeSessionEndVerified").GetBoolean());
        Assert.False(hooks.TryGetProperty("TurnEnded", out _)); Assert.DoesNotContain("ROOT_PRIVATE", facts.GetRawText());
        Assert.DoesNotContain("ROOT_PRIVATE", output.ToString());
        var run = facts.GetProperty("RunDirectory").GetString()!;
        Assert.True(File.Exists(Path.Combine(run, "root-hook-observations", "cli-recording", "manifest.json")));
        Assert.True(File.Exists(Path.Combine(root, "witness", "root-helper-exits.json")));
    }
}
