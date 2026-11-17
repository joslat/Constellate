using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class ComposerHarnessTests
{
    [Theory]
    [InlineData(null, HarnessId.Copilot)]
    [InlineData(HarnessId.Copilot, HarnessId.Copilot)]
    [InlineData(HarnessId.ClaudeCode, HarnessId.ClaudeCode)]
    [InlineData(HarnessId.Codex, HarnessId.Codex)]
    public async Task TrustedComposerConfigurationPreservesTheExactHarnessWordsAndTimestamp(HarnessId? configured, HarnessId expected)
    {
        var store = new LedgerDouble();
        const string workspace = "checkpoint-lab"; const string session = "logical-agent";
        await store.RecordAsync(new(0, "owner-start", DateTimeOffset.UtcNow, workspace, session, expected,
            SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { })),
            new(workspace, session, expected, "owner", Observed.Observed, EventCapabilities.Lifecycle), CancellationToken.None);
        var candidate = await store.ProposeRevisionAsync(new(workspace, session), "import.checkpoint", "Initial assumption.", [], CancellationToken.None);
        var options = new MindHostOptions(workspace, [new SourceRegistration("synthetic-only-composer-secret", "model", session, expected, canUseTools: true)]);
        if (configured is { } harness) options = options with { ComposerHarness = harness };
        await using var host = await MindHost.StartAsync(store, options);
        const string words = "  Exact café 🧭.\r\nPreserve these words.  ";
        var at = DateTimeOffset.Parse("2026-11-17T22:03:04.1234567+05:45");
        var approved = await host.Composer.ApproveAsync(candidate.Id, "typed-words", words, at);
        Assert.Equal(words, approved.Text);
        var capture = Assert.Single(store.Events, item => item.Event.Kind == SceneKind.TurnEnded);
        Assert.Equal(expected, capture.Event.Harness);
        Assert.Null(capture.Event.Session);
        Assert.Equal(at, capture.Event.At);
        Assert.Equal(words, capture.Event.Payload.GetProperty("Interaction").GetProperty("text").GetString());
        Assert.Equal(Observed.Observed, capture.Event.How);
        Assert.Equal(ProjectionDisposition.Applied, capture.Metadata.Projection);
        Assert.Equal(approved, await host.Composer.ApproveAsync(candidate.Id, "typed-words", words, at));
        Assert.Single(store.Events, item => item.Event.Kind == SceneKind.TurnEnded);
    }

    [Fact]
    public async Task UnknownComposerHarnessIsRejectedBeforeAnyStoreOrHostActivity()
    {
        var store = new LedgerDouble();
        var options = new MindHostOptions("workspace", [new SourceRegistration("synthetic-only-composer-secret", "model", "session", HarnessId.ClaudeCode)])
            { ComposerHarness = (HarnessId)123456 };
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => MindHost.StartAsync(store, options));
        Assert.Equal(0, store.Calls);
    }
}
