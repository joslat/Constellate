using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    [Fact]
    public void Production07ToolRecordingHasOnlyOneClosedTerminalOptIn()
    {
        var args = Production07Arguments(Production07Root());
        Assert.True(ClaudeFileProductionQualification.TryParseArguments([.. args, "--observe-tools"], out var ordinary));
        Assert.Equal(args, ordinary);
        Assert.True(ClaudeFileProductionQualification.TryParseArguments(args, out var unchanged)); Assert.Equal(args, unchanged);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Production07ToolRecordingRefusesMisplacedOrDuplicateFlagsBeforeCredentialLookup(bool duplicate)
    {
        var root = Production07Root(); var ordinary = Production07Arguments(root);
        string[] args = duplicate ? [.. ordinary, "--observe-tools", "--observe-tools"] : ["--observe-tools", .. ordinary];
        Assert.False(ClaudeFileProductionQualification.TryParseArguments(args, out _));
        var lookups = 0;
        Assert.Equal(2, await ClaudeFileProductionQualification.DispatchAsync(args, _ => { lookups++; throw new InvalidOperationException("forbidden-credential-read"); }));
        Assert.Equal(0, lookups); Assert.False(Path.Exists(root));
    }

    [Fact]
    public async Task Production07ToolRecordingControlledQualifierVerifiesPrivateFramesAndReopenedRawReceipts()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var root = Production07Root(); using var output = new StringWriter();
        Assert.Equal(0, await ClaudeFileProductionQualification.RunControlledAsync(root, output, deadline.Token, observeTools: true));
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), deadline.Token));
        Assert.True(manifest.RootElement.GetProperty("PersistRawOutput").GetBoolean());
        var selected = manifest.RootElement.GetProperty("ToolRecording");
        foreach (var key in new[] { "Enabled", "HostOwnerOptIn", "PrivateFrameJournalSelected", "PersistRawOutputSelected" }) Assert.True(selected.GetProperty(key).GetBoolean());
        Assert.Equal("raw-only", selected.GetProperty("Projection").GetString());
        Assert.DoesNotContain(ClaudeBitdeerRouteTests.FixtureCredential, manifest.RootElement.GetRawText());
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "production-status.json"), deadline.Token)); var facts = status.RootElement;
        Assert.True(facts.GetProperty("Qualified").GetBoolean()); Assert.False(facts.GetProperty("NativeModelExecuted").GetBoolean());
        Assert.False(facts.GetProperty("InstalledNativeProductionPassed").GetBoolean()); Assert.True(facts.GetProperty("RawOutputPersisted").GetBoolean());
        Assert.True(facts.GetProperty("CleanupConfirmed").GetBoolean() && facts.GetProperty("FixtureCleanupConfirmed").GetBoolean());
        Assert.Equal(3, facts.GetProperty("VersionCount").GetInt32()); Assert.Equal(3, facts.GetProperty("ReopenedReceipts").GetInt32());
        var tools = facts.GetProperty("ToolRecording");
        Assert.Equal(5, tools.GetProperty("ToolCalledCount").GetInt32()); Assert.Equal(5, tools.GetProperty("ToolReturnedCount").GetInt32());
        Assert.Equal(10, tools.GetProperty("ReopenedReceipts").GetInt32());
        Assert.True(tools.GetProperty("CanonicalReceiptsVerified").GetBoolean()); Assert.True(tools.GetProperty("PrivateJournalAndRawLogsVerified").GetBoolean());
        var run = facts.GetProperty("RunDirectory").GetString()!;
        Assert.True(File.Exists(Path.Combine(run, "stdout.jsonl")) && File.Exists(Path.Combine(run, "stderr.raw")));
        Assert.True(File.Exists(Path.Combine(run, "tool-observations", "cli-recording", "manifest.json")));
    }
}
