using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class HandoffHostTests
{
    private static SceneEvent RootHookFact(string source = "hook:frame:one", string name = "UserPromptSubmit", long ordinal = 1)
    {
        var at = DateTimeOffset.UtcNow;
        var value = new JsonObject { ["protocol"] = "claude-code-root-hook-v1", ["run"] = "owned-root-run", ["ordinal"] = ordinal,
            ["receivedAt"] = at, ["frameDigest"] = "sha256:" + new string('b', 64), ["frameBytes"] = 128,
            ["event"] = name, ["nativeSessionId"] = "native-root", ["nativePromptId"] = "2a26e32c-8ead-42f5-8960-6f5032a9c1da" };
        if (name == "Stop") value["stopHookActive"] = false;
        return new(0, source, at, "checkpoint-lab", "recipient", HarnessId.ClaudeCode, SceneKind.HarnessObserved,
            Observed.Observed, JsonSerializer.SerializeToElement(new JsonObject { ["Hook"] = value }));
    }

    [Fact]
    public async Task RootHookOptInRecordsLiteralNotificationsWithoutWordsDeliveryOrCompletion()
    {
        await using var f = await Fixture.StartAsync(allowRootHookObservations: true);
        var attempt = await StartFileRecipient(f); var deliveries = f.Ledger.Deliveries.Count;
        var facts = new[] { RootHookFact(), RootHookFact("hook:frame:two", "Stop", 2) };
        foreach (var fact in facts)
        {
            var saved = await f.Service.ObserveRootHookAsync(attempt, fact);
            Assert.Equal(ProjectionDisposition.RawOnly, saved.Metadata.Projection);
            Assert.Equal(ExportStatus.NotApplicable, saved.Metadata.Export);
            Assert.Equal(SceneEventJson.CanonicalContent(fact, fact.How), SceneEventJson.CanonicalContent(saved.Event, saved.Event.How));
        }
        Assert.Equal(2, f.Ledger.Events.Count(e => e.Event.Payload.TryGetProperty("Hook", out _)));
        Assert.Equal(deliveries, f.Ledger.Deliveries.Count);
        Assert.DoesNotContain(f.Ledger.Events, e => e.Event.Kind is SceneKind.TurnEnded or SceneKind.FileWritten);
        Assert.False(f.Service.Status.RecipientEnded);
        await f.Reject("recipient-owner", "/events", facts[0]);
    }

    [Fact]
    public async Task RootHookOptInIsIndependentOfToolOptInAndRecipientAuthority()
    {
        await using var f = await Fixture.StartAsync(allowToolObservations: true);
        var attempt = await StartFileRecipient(f); var calls = f.Ledger.Calls;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveRootHookAsync(attempt, RootHookFact()));
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Theory]
    [InlineData("captured")]
    [InlineData("authorized")]
    [InlineData("admitted")]
    public async Task RootHookNeedsPositivelyStartedCurrentRecipient(string phase)
    {
        await using var f = await Fixture.StartAsync(allowRootHookObservations: true);
        var attempt = await f.Service.CaptureAsync("donor", "Observe root notifications.");
        if (phase != "captured") await f.Service.AuthorizeAsync(attempt);
        if (phase == "admitted") await f.Service.AdmitLaunchAsync(attempt);
        var calls = f.Ledger.Calls;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveRootHookAsync(attempt, RootHookFact()));
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Fact]
    public async Task RootHookExactLostReplyRecoversAfterEndButNewOrChangedDoesNot()
    {
        var lost = false; var port = new InterceptLedger { AfterRecord = (e, saved) =>
        {
            if (e.Payload.TryGetProperty("Hook", out _) && !lost) { lost = true; throw new IOException("Authored lost receipt."); }
            return Task.CompletedTask;
        }};
        await using var f = await Fixture.StartAsync(port, allowRootHookObservations: true);
        var attempt = await StartFileRecipient(f); var fact = RootHookFact();
        await Assert.ThrowsAsync<IOException>(() => f.Service.ObserveRootHookAsync(attempt, fact));
        var original = Assert.Single(f.Ledger.Events, e => e.Event.SourceId == fact.SourceId);
        await f.Service.ObserveEndedAsync(attempt, DateTimeOffset.UtcNow);
        var saved = await f.Service.ObserveRootHookAsync(attempt, fact); Assert.Equal(original.Receipt, saved.Receipt);
        var calls = f.Ledger.Calls;
        Assert.Equal(saved.Receipt, (await f.Service.ObserveRootHookAsync(attempt, fact)).Receipt);
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveRootHookAsync(attempt, fact with { At = fact.At.AddTicks(1) }));
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveRootHookAsync(attempt, RootHookFact("hook:frame:new")));
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Theory]
    [InlineData("scope")]
    [InlineData("domain")]
    [InlineData("child")]
    public async Task RootHookCannotWidenScopeKindOrNativeMetadata(string fault)
    {
        await using var f = await Fixture.StartAsync(allowRootHookObservations: true);
        var attempt = await StartFileRecipient(f); var fact = RootHookFact(); var calls = f.Ledger.Calls;
        if (fault == "scope") fact = fact with { Session = "donor" };
        else if (fault == "domain") fact = fact with { Kind = SceneKind.InputAnswered };
        else
        {
            var payload = JsonNode.Parse(fact.Payload.GetRawText())!; payload["Hook"]!["agentId"] = "child";
            fact = fact with { Payload = JsonSerializer.SerializeToElement(payload) };
        }
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveRootHookAsync(attempt, fact));
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Fact]
    public async Task RootHookFailedEndClosesNewFactsAndPreservesAdmittedExactRetry()
    {
        var failFact = true; var failEnd = true;
        var port = new InterceptLedger { BeforeRecord = (e, token) =>
        {
            if (e.Payload.TryGetProperty("Hook", out _) && failFact || e.Kind == SceneKind.SessionEnded && failEnd)
                throw new IOException("Authored append failure.");
            return Task.CompletedTask;
        }};
        await using var f = await Fixture.StartAsync(port, allowRootHookObservations: true);
        var attempt = await StartFileRecipient(f); var fact = RootHookFact();
        await Assert.ThrowsAsync<IOException>(() => f.Service.ObserveRootHookAsync(attempt, fact));
        var endedAt = DateTimeOffset.UtcNow;
        await Assert.ThrowsAsync<IOException>(() => f.Service.ObserveEndedAsync(attempt, endedAt));
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveRootHookAsync(attempt, RootHookFact("hook:frame:late")));
        failFact = false;
        Assert.Equal(ProjectionDisposition.RawOnly, (await f.Service.ObserveRootHookAsync(attempt, fact)).Metadata.Projection);
        failEnd = false; await f.Service.ObserveEndedAsync(attempt, endedAt);
    }
}