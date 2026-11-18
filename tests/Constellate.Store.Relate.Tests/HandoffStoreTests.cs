using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class HandoffStoreTests
{
    private static readonly WorkspaceBootstrap Metadata = new("Checkpoint Lab", [new("resume-import", "Recover rows")],
        [new(HarnessId.Copilot, "GitHub Copilot"), new(HarnessId.ClaudeCode, "Claude Code")]);
    private static Task<TestStore> Start() => TestStore.StartAsync(bootstrapMetadata: Metadata);

    [Fact]
    public async Task RequestKeepsExactSnapshotWithoutCreatingRecipientOrPacket()
    {
        await using var fixture = await Start(); await StartSession(fixture, "donor", HarnessId.Copilot);
        var request = Request(); var result = await Save(fixture, request);
        Assert.Equal(ProjectionDisposition.Applied, result.Metadata.Projection); Assert.Equal(ExportStatus.NotApplicable, result.Metadata.Export);
        var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (h:Handoff {id:'handoff:test'}) RETURN h.snapshot AS snapshot").ExecuteAsync();
        Assert.Equal(request.Payload.GetRawText(), Assert.Single(rows)["snapshot"].As<string>());
        Assert.Equal(1, await Count(fixture.Driver, "MATCH (s:Session) RETURN count(s) AS count"));
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (p:Packet) RETURN count(p) AS count"));
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (:Session)-[h:HANDED_TO]->(:Session) RETURN count(h) AS count"));
    }

    [Theory]
    [InlineData("missing-source")]
    [InlineData("unassigned-source")]
    [InlineData("wrong-source-harness")]
    [InlineData("wrong-task")]
    [InlineData("wrong-goal")]
    [InlineData("existing-target")]
    [InlineData("reserved-target")]
    [InlineData("unconfigured-harness")]
    public async Task RequestRejectsUnboundSourceTaskGoalAndNonfreshTarget(string fault)
    {
        await using var fixture = fault == "unconfigured-harness" ? await TestStore.StartAsync(bootstrap: true) : await Start();
        if (fault != "missing-source") await StartSession(fixture, "donor", fault == "wrong-source-harness" ? HarnessId.ClaudeCode : HarnessId.Copilot,
            fault == "unassigned-source" ? null : "resume-import");
        if (fault == "existing-target") await StartSession(fixture, "recipient", HarnessId.ClaudeCode);
        if (fault == "reserved-target") await Save(fixture, Request(id: "handoff:prior"));
        var request = Request(task: fault == "wrong-task" ? "another-task" : "resume-import", goal: fault == "wrong-goal" ? "Changed goal" : "Recover rows");
        var before = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Count;
        await Assert.ThrowsAsync<MindStoreException>(() => Save(fixture, request));
        Assert.Equal(before, (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Count);
        Assert.Equal(fault == "reserved-target" ? 1 : 0, await Count(fixture.Driver, "MATCH (h:Handoff) RETURN count(h) AS count"));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("unassigned")]
    [InlineData("wrong-harness")]
    [InlineData("keys-missing")]
    [InlineData("keys-extra")]
    public async Task ContextRequiresObservedBoundRecipientAndCompleteCurrentTaskKeys(string fault)
    {
        await using var fixture = await Prepared(); await Decision(fixture, "rule:a");
        if (fault != "missing") await StartSession(fixture, "recipient", fault == "wrong-harness" ? HarnessId.Copilot : HarnessId.ClaudeCode,
            fault == "unassigned" ? null : "resume-import");
        var context = ContextEvent(fault == "keys-missing" ? [] : fault == "keys-extra" ? ["rule:a", "rule:absent"] : ["rule:a"]);
        await Assert.ThrowsAsync<MindStoreException>(() => Save(fixture, context));
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (h:Handoff) WHERE h.contextSource IS NOT NULL RETURN count(h) AS count"));
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (p:Packet) RETURN count(p) AS count"));
    }

    [Fact]
    public async Task ContextRefusesTruncationBeyondPacketBound()
    {
        await using var fixture = await Prepared(); await StartSession(fixture, "recipient", HarnessId.ClaudeCode);
        for (var index = 0; index <= ContractLimits.MaxPacketRevisions; index++) await Decision(fixture, "rule:" + index);
        await Assert.ThrowsAsync<MindStoreException>(() => Save(fixture, ContextEvent(Enumerable.Range(0, 64).Select(index => "rule:" + index).ToArray())));
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (h:Handoff) WHERE h.contextSource IS NOT NULL RETURN count(h) AS count"));
    }

    [Fact]
    public async Task OriginalContextKeysStayImmutableAndOnlyExactRecipientPacketsLinkTheSessions()
    {
        await using var fixture = await Prepared(); await Decision(fixture, "rule:a"); await Decision(fixture, "rule:b");
        await StartSession(fixture, "recipient", HarnessId.ClaudeCode);
        var context = ContextEvent(["rule:b", "rule:a"]); var issued = await Save(fixture, context);
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (p:Packet) RETURN count(p) AS count"));
        await Decision(fixture, "rule:later"); Assert.Equal(issued.Receipt, (await Save(fixture, context)).Receipt);
        await Assert.ThrowsAsync<MindStoreException>(() => Save(fixture, ContextEvent(["rule:a", "rule:b", "rule:later"])));
        var a = await fixture.Store.ReadDecisionAsync(new("checkpoint-lab", "recipient"), "rule:a", default);
        var b = await fixture.Store.ReadDecisionAsync(new("checkpoint-lab", "recipient"), "rule:b", default);
        var completed = Continuation(context.SourceId, [("rule:b", b.Id), ("rule:a", a.Id)]);
        var result = await Save(fixture, completed); Assert.Equal(ProjectionDisposition.Applied, result.Metadata.Projection);
        Assert.Equal(result.Receipt, (await Save(fixture, completed)).Receipt);
        Assert.Equal(1, await Count(fixture.Driver, "MATCH (:Session)-[h:HANDED_TO]->(:Session) RETURN count(h) AS count"));
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (s:Session {id:'donor'}) WHERE s.ended IS NOT NULL RETURN count(s) AS count"));
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (a:Artifact) RETURN count(a) AS count"));
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (i:Interaction) RETURN count(i) AS count"));
        Assert.All((await fixture.Store.ReadEventsAsync(0, 100, default)).Items, record => Assert.Equal(ExportStatus.NotApplicable, record.Metadata.Export));
    }

    [Theory]
    [InlineData("wrong-context")]
    [InlineData("missing-key")]
    [InlineData("wrong-key")]
    [InlineData("borrowed-packet")]
    [InlineData("missing-packet")]
    [InlineData("missing-graph-edge")]
    [InlineData("missing-packet-metadata")]
    [InlineData("metadata-spoof")]
    [InlineData("wrong-recipient")]
    public async Task ContinuationCannotInferCoverageOrPacketOwnershipFromClaims(string fault)
    {
        await using var fixture = await Prepared(); await Decision(fixture, "rule:a");
        await StartSession(fixture, "recipient", HarnessId.ClaudeCode);
        var context = ContextEvent(["rule:a"]); await Save(fixture, context);
        var session = fault == "borrowed-packet" ? "donor" : "recipient";
        var packet = await fixture.Store.ReadDecisionAsync(new("checkpoint-lab", session), "rule:a", default);
        if (fault == "missing-graph-edge") await fixture.Driver.ExecutableQuery("MATCH (:Session {id:'recipient'})-[r:RECEIVED]->(:Packet) DELETE r").ExecuteAsync();
        if (fault == "missing-packet-metadata") await fixture.Driver.ExecutableQuery("MATCH (e:SceneEvent) WHERE e.packetId IS NOT NULL REMOVE e.packetId").ExecuteAsync();
        if (fault == "metadata-spoof") await fixture.Driver.ExecutableQuery("MATCH (e:SceneEvent {sourceId:$source}) SET e.packetId=$packet")
            .WithParameters(new { source = context.SourceId, packet = packet.Id }).ExecuteAsync();
        if (fault == "wrong-recipient") await StartSession(fixture, "other", HarnessId.ClaudeCode);
        var continued = Continuation(fault == "wrong-context" ? "host:unknown-context" : context.SourceId,
            fault == "missing-key" ? [] : [(fault == "wrong-key" ? "rule:other" : "rule:a", fault == "missing-packet" ? "packet:absent" : packet.Id)],
            session: fault == "wrong-recipient" ? "other" : "recipient");
        await Assert.ThrowsAsync<MindStoreException>(() => Save(fixture, continued));
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (:Session)-[h:HANDED_TO]->(:Session) RETURN count(h) AS count"));
    }

    [Theory]
    [InlineData("request")]
    [InlineData("context")]
    [InlineData("continued")]
    public async Task ImmutableReceiptsRequireCurrentAuthorityAndRawFirstNeverUpgrades(string stage)
    {
        await using var fixture = await Start(); await StartSession(fixture, "donor", HarnessId.Copilot);
        SceneEvent observed = Request();
        if (stage != "request")
        {
            await Save(fixture, observed); await StartSession(fixture, "recipient", HarnessId.ClaudeCode);
            observed = ContextEvent([]);
            if (stage == "continued") { await Save(fixture, observed); observed = Continuation(observed.SourceId, []); }
        }
        var applied = await Save(fixture, observed);
        Assert.Equal(applied.Receipt, (await Save(fixture, observed)).Receipt);
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(observed, Context(observed, EventCapabilities.HostIdentity), default))).Error);
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(observed, Context(observed, owner: "other-owner"), default))).Error);
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() => Save(fixture, observed with { At = observed.At.AddSeconds(1) }))).Error);

        await using var rawFixture = await Start(); await StartSession(rawFixture, "donor", HarnessId.Copilot);
        if (stage != "request")
        {
            await Save(rawFixture, Request()); await StartSession(rawFixture, "recipient", HarnessId.ClaudeCode);
            if (stage == "continued")
            { var context = ContextEvent([]); await Save(rawFixture, context); observed = Continuation(context.SourceId, []); }
        }
        var raw = await rawFixture.Store.RecordAsync(observed, Context(observed, EventCapabilities.HostIdentity), default);
        Assert.Equal(ProjectionDisposition.RawOnly, raw.Metadata.Projection);
        Assert.Equal(raw.Receipt, (await Save(rawFixture, observed)).Receipt);
        Assert.Equal(ProjectionDisposition.RawOnly, (await Save(rawFixture, observed)).Metadata.Projection);
        Assert.Equal(0, await Count(rawFixture.Driver, "MATCH (:Session)-[h:HANDED_TO]->(:Session) RETURN count(h) AS count"));
    }

    [Fact]
    public async Task RequestContextAndContinuationSurviveActualOwnedRestartAndReplayReprojectsPacketMetadata()
    {
        var fixture = await Prepared(); var disposed = false;
        try
        {
            await Decision(fixture, "rule:a"); await StartSession(fixture, "recipient", HarnessId.ClaudeCode);
            var context = ContextEvent(["rule:a"]); await Save(fixture, context);
            var packet = await fixture.Store.ReadDecisionAsync(new("checkpoint-lab", "recipient"), "rule:a", default);
            await Save(fixture, Continuation(context.SourceId, [("rule:a", packet.Id)]));
            var expected = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
            var path = Path.Combine(fixture.Directory, ".relate", "store");
            await fixture.DisposeAsync(); disposed = true;
            await using (var process = await RelateProcess.StartAsync(new(fixture.BinaryPath, path)))
            await using (var reopened = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab")))
            {
                Assert.Equal(expected.Select(record => record.Receipt), (await reopened.ReadEventsAsync(0, 100, default)).Items.Select(record => record.Receipt));
                Assert.Equal(1, await Count(process.Driver, "MATCH (:Session)-[h:HANDED_TO]->(:Session) RETURN count(h) AS count"));
            }
            await using var replay = await TestStore.StartAsync(replay: true, bootstrapMetadata: Metadata);
            foreach (var record in expected)
            {
                var observed = record.Event;
                var owner = observed.Payload.TryGetProperty("handoverProtocol", out _) ? "constellate-handover" : observed.Kind == SceneKind.SessionStarted ? "lifecycle-observer" : "mind-host";
                await replay.Store.RecordAsync(observed, Context(observed, EventCapabilities.All, owner), default);
            }
            Assert.Equal(expected.Select(record => record.Receipt), (await replay.Store.ReadEventsAsync(0, 100, default)).Items.Select(record => record.Receipt));
            Assert.Equal(1, await Count(replay.Driver, "MATCH (:Session)-[h:HANDED_TO]->(:Session) RETURN count(h) AS count"));
        }
        finally { if (!disposed) await fixture.DisposeAsync(); }
    }

    [Fact]
    public async Task RawRuleClaimCannotAcquirePacketMetadataOrContinuationAuthority()
    {
        await using var fixture = await Prepared(); var revision = await Decision(fixture, "rule:a");
        await StartSession(fixture, "recipient", HarnessId.ClaudeCode);
        var context = ContextEvent(["rule:a"]); await Save(fixture, context);
        var claim = Event(SceneKind.ToolReturned, "recipient", HarnessId.ClaudeCode, new
        { tool = "read_decision", key = "rule:a", Packet = new { id = "packet:claim" }, Revision = new { id = revision.Id }, basis = "tool returned" }) with { SourceId = "agent:claim" };
        var raw = await fixture.Store.RecordAsync(claim, Context(claim, EventCapabilities.None, "agent-source"), default);
        Assert.Equal(ProjectionDisposition.RawOnly, raw.Metadata.Projection);
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (e:SceneEvent) WHERE e.packetId IS NOT NULL RETURN count(e) AS count"));
        await Assert.ThrowsAsync<MindStoreException>(() => Save(fixture, Continuation(context.SourceId, [("rule:a", "packet:claim")])));
        Assert.Equal(0, await Count(fixture.Driver, "MATCH (:Session)-[h:HANDED_TO]->(:Session) RETURN count(h) AS count"));
    }

    private static async Task<TestStore> Prepared()
    {
        var fixture = await Start();
        try { await StartSession(fixture, "donor", HarnessId.Copilot); await Save(fixture, Request()); return fixture; }
        catch { await fixture.DisposeAsync(); throw; }
    }
    private static Task<Revision> Decision(TestStore fixture, string key) => fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "donor"), key, "Controlled rule " + key, [], default);
    private static SceneEvent ContextEvent(string[] keys) => Event(SceneKind.ToolReturned, "recipient", HarnessId.ClaudeCode, new
    { handoverProtocol = "handover-v1", tool = "read_handover", Handoff = new { id = "handoff:test" }, requiredKeys = keys, basis = "tool returned" });
    private static SceneEvent Continuation(string context, (string Key, string Id)[] packets, string session = "recipient") => Event(SceneKind.SessionContinued, session, HarnessId.ClaudeCode, new
    { handoverProtocol = "handover-v1", Handoff = new { id = "handoff:test" }, Context = new { sourceId = context }, Packets = packets.Select(packet => new { key = packet.Key, id = packet.Id }).ToArray(), basis = "tool returned" });

    private static SceneEvent Request(string from = "donor", string to = "recipient", string task = "resume-import", string goal = "Recover rows", string id = "handoff:test") =>
        Event(SceneKind.HandoffRequested, from, HarnessId.Copilot, new { handoverProtocol = "handover-v1", Handoff = new
        { id, task, goal, from, to, targetHarness = "ClaudeCode", Git = new { repository = "repo:controlled", folder = "checkout", branch = "main",
            commit = new string('a', 40), dirty = false, dirtyOverride = false }, note = "  Exact note.\r\n雪  ", transcript = (object?)null } });
    private static SceneEvent Event(SceneKind kind, string session, HarnessId harness, object payload) => new(0,
        "host:handover:" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, "checkpoint-lab", session, harness, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
    private static EventContext Context(SceneEvent observed, EventCapabilities capabilities = EventCapabilities.Handovers | EventCapabilities.HostIdentity, string owner = "constellate-handover") =>
        new(observed.Workspace, observed.Session, observed.Harness, owner, Observed.Observed, capabilities);
    private static Task<RecordedEvent> Save(TestStore fixture, SceneEvent observed) => fixture.Store.RecordAsync(observed, Context(observed), default);
    private static Task<RecordedEvent> StartSession(TestStore fixture, string session, HarnessId harness, string? task = "resume-import")
    {
        var start = new SceneEvent(0, "start:" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, "checkpoint-lab", session,
            harness, SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(task is null ? new { role = "controlled source" } : (object)new { role = "controlled source", Task = new { id = task } }));
        return fixture.Store.RecordAsync(start, new(start.Workspace, session, harness, "lifecycle-observer", Observed.Observed, EventCapabilities.Lifecycle), default);
    }
    private static async Task<long> Count(IDriver driver, string query)
    { var (rows, _, _) = await driver.ExecutableQuery(query).ExecuteAsync(); return Assert.Single(rows)["count"].As<long>(); }
}
