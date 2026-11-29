using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class HandoffHostTests
{
    private static SceneEvent ToolFact(string source = "cli:frame:tool-1", SceneKind kind = SceneKind.ToolCalled, long ordinal = 1)
    {
        var at = DateTimeOffset.UtcNow;
        return new(0, source, at, "checkpoint-lab", "recipient", HarnessId.ClaudeCode, kind, Observed.Observed,
            JsonSerializer.SerializeToElement(new { Cli = new { protocol = "claude-code-stream-json-v1", run = "owned-handoff-run",
                ordinal, receivedAt = at, frameDigest = "sha256:" + new string('a', 64), frameBytes = 100,
                type = kind == SceneKind.ToolCalled ? "assistant" : "user", blockIndex = 0,
                nativeSessionId = "native-root", toolCallId = "call-one", toolName = "Write" } }));
    }

    [Fact]
    public async Task ToolObservationOptInKeepsLiteralCallReturnRawAndSeparateFromDeliveries()
    {
        await using var f = await Fixture.StartAsync(allowToolObservations: true);
        var attempt = await StartFileRecipient(f);
        var facts = new[] { ToolFact(), ToolFact("cli:frame:tool-2", SceneKind.ToolReturned, 2) };
        var deliveries = f.Ledger.Deliveries.Count;
        foreach (var fact in facts)
        {
            var saved = await f.Service.ObserveToolAsync(attempt, fact);
            Assert.Equal(ProjectionDisposition.RawOnly, saved.Metadata.Projection);
            Assert.Equal(ExportStatus.NotApplicable, saved.Metadata.Export);
            Assert.Equal(fact.SourceId, saved.Receipt.SourceId);
            Assert.Equal(SceneEventJson.CanonicalContent(fact, fact.How), SceneEventJson.CanonicalContent(saved.Event, saved.Event.How));
        }
        Assert.Equal(deliveries, f.Ledger.Deliveries.Count);
        Assert.Equal(2, f.Ledger.Events.Count(e => e.Event.Payload.TryGetProperty("Cli", out _)));
        Assert.DoesNotContain(f.Ledger.Events, e => e.Event.Kind == SceneKind.FileWritten);
        await f.Reject("recipient-owner", "/events", facts[0]);
    }

    [Fact]
    public async Task ToolObservationDefaultKeepsRecipientWithoutWriteAuthority()
    {
        await using var f = await Fixture.StartAsync();
        var attempt = await StartFileRecipient(f); var calls = f.Ledger.Calls;
        var error = await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveToolAsync(attempt, ToolFact()));
        Assert.Equal(MindStoreError.Forbidden, error.Error); Assert.Equal(calls, f.Ledger.Calls);
    }

    [Theory]
    [InlineData("captured")]
    [InlineData("authorized")]
    [InlineData("admitted")]
    public async Task ToolObservationNeedsPositiveStartedOwner(string phase)
    {
        await using var f = await Fixture.StartAsync(allowToolObservations: true);
        var attempt = await f.Service.CaptureAsync("donor", "Observe task tools.");
        if (phase != "captured") await f.Service.AuthorizeAsync(attempt);
        if (phase == "admitted") await f.Service.AdmitLaunchAsync(attempt);
        var calls = f.Ledger.Calls;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveToolAsync(attempt, ToolFact()));
        Assert.Equal(calls, f.Ledger.Calls);
    }

    [Fact]
    public async Task ToolObservationExactAdmittedLostReplyRecoversAfterEndButNewOrChangedDoesNot()
    {
        var lost = false;
        var port = new InterceptLedger { AfterRecord = (e, recorded) =>
        {
            if (e.Payload.TryGetProperty("Cli", out _) && !lost) { lost = true; throw new IOException("Authored lost acknowledgement."); }
            return Task.CompletedTask;
        }};
        await using var f = await Fixture.StartAsync(port, allowToolObservations: true);
        var attempt = await StartFileRecipient(f); var fact = ToolFact();
        await Assert.ThrowsAsync<IOException>(() => f.Service.ObserveToolAsync(attempt, fact));
        var original = Assert.Single(f.Ledger.Events, e => e.Event.SourceId == fact.SourceId);
        await f.Service.ObserveEndedAsync(attempt, DateTimeOffset.UtcNow);
        var saved = await f.Service.ObserveToolAsync(attempt, fact);
        Assert.Equal(original.Receipt, saved.Receipt);
        var calls = f.Ledger.Calls;
        Assert.Equal(saved.Receipt, (await f.Service.ObserveToolAsync(attempt, fact)).Receipt);
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveToolAsync(attempt, fact with { At = fact.At.AddTicks(1) }));
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveToolAsync(attempt, ToolFact("cli:frame:new-after-end")));
        Assert.Equal(calls, f.Ledger.Calls);
        Assert.Single(f.Ledger.Events, e => e.Event.SourceId == fact.SourceId);
    }

    [Theory]
    [InlineData("workspace")]
    [InlineData("session")]
    [InlineData("harness")]
    [InlineData("kind")]
    [InlineData("basis")]
    [InlineData("sequence")]
    public async Task ToolObservationCannotWidenScopeOrKind(string fault)
    {
        await using var f = await Fixture.StartAsync(allowToolObservations: true);
        var attempt = await StartFileRecipient(f); var fact = ToolFact(); var calls = f.Ledger.Calls;
        fact = fault switch
        {
            "workspace" => fact with { Workspace = "foreign-workspace" }, "session" => fact with { Session = "donor" },
            "harness" => fact with { Harness = HarnessId.Copilot }, "kind" => fact with { Kind = SceneKind.InputAnswered },
            "basis" => fact with { How = Observed.Reported }, _ => fact with { Seq = 4 }
        };
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveToolAsync(attempt, fact));
        Assert.Equal(calls, f.Ledger.Calls);
    }
    [Theory]
    [InlineData("child")]
    [InlineData("delivery")]
    public async Task ToolObservationChildAndDeliveryClaimsCannotCrossTheRawBoundary(string fault)
    {
        await using var f = await Fixture.StartAsync(allowToolObservations: true);
        var attempt = await StartFileRecipient(f);
        var fact = ToolFact(kind: SceneKind.ToolReturned); var calls = f.Ledger.Calls;
        if (fault == "child")
        {
            var payload = System.Text.Json.Nodes.JsonNode.Parse(fact.Payload.GetRawText())!;
            payload["Cli"]!["parentToolUseId"] = "foreign-parent";
            fact = fact with { Payload = JsonSerializer.SerializeToElement(payload) };
        }
        else fact = fact with { Payload = JsonSerializer.SerializeToElement(new
        { tool = "read_decision", key = "rule.one", Packet = new { id = "claimed-packet" }, Revision = new { id = "claimed-revision" }, basis = "tool returned" }) };
        var error = await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveToolAsync(attempt, fact));
        Assert.Equal(MindStoreError.Forbidden, error.Error); Assert.Equal(calls, f.Ledger.Calls);
    }

    [Fact]
    public async Task ToolObservationRejectsProjectedReceiptThenRecoversOnlyOriginalRawReceipt()
    {
        var corrupt = true;
        var port = new InterceptLedger { Alter = r => corrupt && r.Event.Payload.TryGetProperty("Cli", out _)
            ? r with { Metadata = r.Metadata with { Projection = ProjectionDisposition.Applied } } : r };
        await using var f = await Fixture.StartAsync(port, allowToolObservations: true);
        var attempt = await StartFileRecipient(f); var fact = ToolFact();
        var error = await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveToolAsync(attempt, fact));
        Assert.Equal(MindStoreError.DataIntegrityError, error.Error);
        corrupt = false;
        var retry = await f.Service.ObserveToolAsync(attempt, fact);
        Assert.Equal(ProjectionDisposition.RawOnly, retry.Metadata.Projection);
        Assert.Single(f.Ledger.Events, e => e.Event.SourceId == fact.SourceId);
    }

    [Fact]
    public async Task ToolObservationFailedEndClosesNewAdmissionButRetainsExactAdmittedRetry()
    {
        var failTool = true; var failEnd = true;
        var port = new InterceptLedger { BeforeRecord = (e, token) =>
        {
            if (e.Payload.TryGetProperty("Cli", out _) && failTool) throw new IOException("Authored tool reply failure.");
            if (e.Kind == SceneKind.SessionEnded && failEnd) throw new IOException("Authored end reply failure.");
            return Task.CompletedTask;
        }};
        await using var f = await Fixture.StartAsync(port, allowToolObservations: true);
        var attempt = await StartFileRecipient(f); var fact = ToolFact();
        await Assert.ThrowsAsync<IOException>(() => f.Service.ObserveToolAsync(attempt, fact));
        var endedAt = DateTimeOffset.UtcNow;
        await Assert.ThrowsAsync<IOException>(() => f.Service.ObserveEndedAsync(attempt, endedAt));
        var calls = f.Ledger.Calls;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveToolAsync(attempt, ToolFact("cli:frame:late")));
        Assert.Equal(calls, f.Ledger.Calls);
        failTool = false;
        Assert.Equal(ProjectionDisposition.RawOnly, (await f.Service.ObserveToolAsync(attempt, fact)).Metadata.Projection);
        failEnd = false; await f.Service.ObserveEndedAsync(attempt, endedAt);
        Assert.True(f.Service.Status.RecipientEnded);
    }}