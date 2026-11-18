using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class ObservedRunTests
{
    private static SceneEvent Observation(SceneKind kind, string run = "group-1", string? child = null,
        string root = "root-1", string? role = null, DateTimeOffset? at = null) =>
        new(0, Guid.NewGuid().ToString("N"), at ?? DateTimeOffset.UtcNow, "checkpoint-lab", root,
            HarnessId.Copilot, kind, Observed.Reported, kind switch
            {
                SceneKind.RunStarted => JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = run, origin = "derived-session-group" } }),
                SceneKind.RunMemberStarted => role is null
                    ? JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = run }, Member = new { id = child } })
                    : JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = run }, Member = new { id = child, role } }),
                SceneKind.RunMemberEnded => JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = run }, Member = new { id = child } }),
                _ => JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = run } })
            });

    private static EventContext Context(SceneEvent e, string owner = "owned-hooks") =>
        new(e.Workspace, e.Session, e.Harness, owner, Observed.Observed, EventCapabilities.Runs)
        {
            Run = new(e.Payload.GetProperty("Run").GetProperty("id").GetString()!,
                e.Payload.TryGetProperty("Member", out var member) ? member.GetProperty("id").GetString() : null)
        };

    private static Task<RecordedEvent> Record(RelateMindStore store, SceneEvent e, string owner = "owned-hooks") =>
        store.RecordAsync(e, Context(e, owner), default);

    private static async Task RootAsync(TestStore fixture, string id = "root-1")
    {
        var e = Observation(SceneKind.RunStarted) with { Kind = SceneKind.SessionStarted, Session = id,
            Payload = JsonSerializer.SerializeToElement(new { Task = new { id = "resume-import" } }) };
        await fixture.Store.RecordAsync(e, new(e.Workspace, id, e.Harness, "root-lifecycle", Observed.Observed, EventCapabilities.Lifecycle), default);
    }

    private static async Task<IReadOnlyList<IRecord>> Rows(TestStore f, string query)
    {
        var (rows, _, _) = await f.Driver.ExecutableQuery(query).ExecuteAsync();
        return rows;
    }

    private static async Task Reject(TestStore f, SceneEvent e, MindStoreError expected, string owner = "owned-hooks")
    {
        var before = (await f.Store.ReadEventsAsync(0, 100, default)).Items.Count;
        var error = await Assert.ThrowsAsync<MindStoreException>(() => Record(f.Store, e, owner));
        Assert.Equal(expected, error.Error);
        Assert.Equal(before, (await f.Store.ReadEventsAsync(0, 100, default)).Items.Count);
    }

    [Fact]
    public async Task RepeatedResponsesCountDistinctMembersAndPreserveMissingLifecycleAndAuthority()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await RootAsync(f);
        var group = Observation(SceneKind.RunStarted);
        await Record(f.Store, group);
        var start = Observation(SceneKind.RunMemberStarted, child: "child-a", role: "reviewer");
        var first = await Record(f.Store, start);
        await Record(f.Store, Observation(SceneKind.RunMemberStarted, child: "child-b"));
        await Record(f.Store, Observation(SceneKind.RunMemberEnded, child: "child-a"));
        await Record(f.Store, Observation(SceneKind.RunMemberEnded, child: "child-a"));
        var resumed = await Record(f.Store, Observation(SceneKind.RunMemberStarted, child: "child-a", at: start.At.AddMinutes(-1)));
        Assert.True(resumed.Metadata.Late);
        var members = await Rows(f, "MATCH (:Run {id:'group-1'})-[m:HAS_MEMBER]->(s:Session) RETURN s,m ORDER BY s.id");
        Assert.Equal(2, members.Count);
        var child = members[0]["s"].As<INode>();
        var membership = members[0]["m"].As<IRelationship>();
        Assert.Equal("reviewer", child["role"].As<string>());
        Assert.False(child.Properties.ContainsKey("ended"));
        Assert.Equal("active", membership["state"].As<string>());
        Assert.Equal(resumed.Event.Seq, membership["lastSeq"].As<long>());
        Assert.Equal(start.At, membership["started"].As<ZonedDateTime>().ToDateTimeOffset());
        Assert.Equal(start.At.AddMinutes(-1), membership["lastStarted"].As<ZonedDateTime>().ToDateTimeOffset());
        Assert.True(membership.Properties.ContainsKey("lastStopped"));
        Assert.False(members[1]["s"].As<INode>().Properties.ContainsKey("role"));
        Assert.Equal(0, (await Rows(f, "MATCH (n) WHERE n:Packet OR n:Artifact OR n:Check OR n:Interaction OR n:Revision RETURN count(n) AS count"))[0]["count"].As<long>());
        Assert.Equal(0, (await Rows(f, "MATCH (:Run)-[:HAS_MEMBER]->(s:Session)-[:WORKS_ON]->() RETURN count(s) AS count"))[0]["count"].As<long>());
        await Record(f.Store, Observation(SceneKind.RunEnded));
        Assert.Equal(first.Receipt, (await Record(f.Store, start)).Receipt); // Authorized old retries survive closure.
        await Reject(f, Observation(SceneKind.RunMemberStarted, child: "child-c"), MindStoreError.Conflict);
        await Reject(f, Observation(SceneKind.RunMemberEnded, child: "child-a"), MindStoreError.Conflict);
        Assert.Equal(2, (await Rows(f, "MATCH (:Run)-[:HAS_MEMBER]->(s:Session) RETURN count(s) AS count"))[0]["count"].As<long>());
        Assert.Equal(0, (await Rows(f, "MATCH (:Run)-[:HAS_MEMBER]->(s:Session) WHERE s.ended IS NOT NULL RETURN count(s) AS count"))[0]["count"].As<long>());
    }

    [Fact]
    public async Task ConcurrentIdenticalStartsHaveOneReceiptOneGroupAndOneChild()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await RootAsync(f);
        var group = Observation(SceneKind.RunStarted);
        var starts = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Record(f.Store, group)));
        Assert.Single(starts.Select(x => x.Receipt.Id).Distinct());
        var child = Observation(SceneKind.RunMemberStarted, child: "child-a");
        var members = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Record(f.Store, child)));
        Assert.Single(members.Select(x => x.Receipt.Id).Distinct());
        await Reject(f, child with { At = child.At.AddSeconds(1) }, MindStoreError.Conflict);
        await Reject(f, Observation(SceneKind.RunStarted), MindStoreError.Conflict);
        Assert.Equal(1, (await Rows(f, "MATCH (:Session)-[:STARTED]->(:Run)-[:HAS_MEMBER]->(s:Session) RETURN count(s) AS count"))[0]["count"].As<long>());
    }

    [Fact]
    public async Task StopBeforeStartAndMissingGroupLeaveNoChildEventOrPartialEffects()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await RootAsync(f);
        await Reject(f, Observation(SceneKind.RunMemberStarted, child: "child-a"), MindStoreError.NotFound);
        await Record(f.Store, Observation(SceneKind.RunStarted));
        await Reject(f, Observation(SceneKind.RunMemberEnded, child: "child-a"), MindStoreError.NotFound);
        Assert.Empty(await Rows(f, "MATCH (:Run)-[:HAS_MEMBER]->(s:Session) RETURN s"));
        Assert.Empty(await Rows(f, "MATCH (s:Session {id:'child-a'}) RETURN s"));
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        var start = Observation(SceneKind.RunMemberStarted, child: "child-a");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Store.RecordAsync(start, Context(start), cancelled.Token));
        Assert.Empty(await Rows(f, "MATCH (s:Session {id:'child-a'}) RETURN s"));
        Assert.Equal(2, (await f.Store.ReadEventsAsync(0, 100, default)).Items.Count);
    }

    [Fact]
    public async Task UnrelatedSessionsAndMembersOfAnotherGroupCannotBeAdoptedOrReparented()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await RootAsync(f); await RootAsync(f, "root-2"); await RootAsync(f, "unrelated");
        await Record(f.Store, Observation(SceneKind.RunStarted));
        await Record(f.Store, Observation(SceneKind.RunStarted, "group-2", root: "root-2"), "other-hooks");
        await Record(f.Store, Observation(SceneKind.RunMemberStarted, "group-2", "other-child", "root-2"), "other-hooks");
        await Reject(f, Observation(SceneKind.RunMemberStarted, child: "unrelated"), MindStoreError.Forbidden);
        await Reject(f, Observation(SceneKind.RunMemberStarted, child: "other-child"), MindStoreError.Forbidden);
        await Reject(f, Observation(SceneKind.RunMemberStarted, child: "child-a"), MindStoreError.Forbidden, "other-hooks");
        await Reject(f, Observation(SceneKind.RunMemberStarted, child: "child-a", root: "root-2"), MindStoreError.Forbidden);
        Assert.Equal(1, (await Rows(f, "MATCH (:Run)-[:HAS_MEMBER]->(s:Session) RETURN count(s) AS count"))[0]["count"].As<long>());
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("workspace")]
    [InlineData("root")]
    [InlineData("edge")]
    public async Task CurrentGroupOwnershipIsCheckedBeforeReturningAnAppliedReceipt(string changed)
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await RootAsync(f); await RootAsync(f, "root-2");
        var group = Observation(SceneKind.RunStarted);
        await Record(f.Store, group);
        var query = changed switch
        {
            "owner" => "MATCH (r:Run {id:'group-1'}) SET r.owner='foreign'",
            "workspace" => "MATCH (r:Run {id:'group-1'}) SET r.workspace='foreign'",
            "root" => "MATCH (r:Run {id:'group-1'}) SET r.root='root-2'",
            _ => "MATCH (:Session)-[edge:STARTED]->(r:Run {id:'group-1'}),(s:Session {id:'root-2'}) DELETE edge CREATE (s)-[:STARTED]->(r)"
        };
        await f.Driver.ExecutableQuery(query).ExecuteAsync(); // Controlled corruption, not an event authority claim.
        await Reject(f, group, MindStoreError.Forbidden);
    }

    [Fact]
    public async Task ForeignChildIsRejectedBeforeChangedReceiptContentCanBeConsidered()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await RootAsync(f); await RootAsync(f, "unrelated");
        await Record(f.Store, Observation(SceneKind.RunStarted));
        var start = Observation(SceneKind.RunMemberStarted, child: "child-a");
        await Record(f.Store, start);
        var changed = Observation(SceneKind.RunMemberStarted, child: "unrelated") with { SourceId = start.SourceId, At = start.At };
        await Reject(f, changed, MindStoreError.Forbidden);
        Assert.Single(await Rows(f, "MATCH (:Run)-[:HAS_MEMBER]->(s:Session) RETURN s"));
    }

    [Fact]
    public async Task HistoricalPayloadsAndUnboundObservationsRemainRawWithoutUpgradingRetries()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await RootAsync(f);
        var legacy = Observation(SceneKind.RunStarted) with { Payload = JsonSerializer.SerializeToElement(new { Run = new { id = "old-run" }, phases = new[] { "authored future data" } }) };
        var unbound = new EventContext(legacy.Workspace, legacy.Session, legacy.Harness, "owned-hooks", Observed.Observed, EventCapabilities.Runs);
        var old = await f.Store.RecordAsync(legacy, unbound, default);
        Assert.Equal(ProjectionDisposition.RawOnly, old.Metadata.Projection);
        var current = Observation(SceneKind.RunStarted);
        var raw = await f.Store.RecordAsync(current, unbound, default);
        var retry = await Record(f.Store, current);
        Assert.Equal(raw.Receipt, retry.Receipt);
        Assert.Equal(ProjectionDisposition.RawOnly, retry.Metadata.Projection);
        Assert.Empty(await Rows(f, "MATCH (r:Run) RETURN r"));
        var applied = await Record(f.Store, current with { SourceId = Guid.NewGuid().ToString("N") });
        var error = await Assert.ThrowsAsync<MindStoreException>(() => f.Store.RecordAsync(applied.Event with { Seq = 0 }, unbound, default));
        Assert.Equal(MindStoreError.Forbidden, error.Error);
        Assert.Equal(2, (await f.Store.ReadEventsAsync(0, 100, default)).Items.Count(x => x.Metadata.Projection == ProjectionDisposition.RawOnly));
    }

    [Fact]
    public async Task WrongWorkspaceOrHarnessCannotUseAnOwnedRunOrItsReceipt()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await RootAsync(f);
        var group = Observation(SceneKind.RunStarted);
        await Record(f.Store, group);
        await Reject(f, group with { Workspace = "another-workspace" }, MindStoreError.Forbidden);
        await Reject(f, group with { Harness = HarnessId.ClaudeCode }, MindStoreError.Forbidden);
        var wrongBinding = Context(group) with { Run = new("another-group") };
        var error = await Assert.ThrowsAsync<MindStoreException>(() => f.Store.RecordAsync(group, wrongBinding, default));
        Assert.Equal(MindStoreError.Forbidden, error.Error);
        Assert.Equal(2, (await f.Store.ReadEventsAsync(0, 100, default)).Items.Count);
    }

    [Fact]
    public async Task CanonicalRecordingReplaysRecurringMembershipWithoutInventingChildLifecycle()
    {
        await using var live = await TestStore.StartAsync(bootstrap: true);
        await RootAsync(live);
        await Record(live.Store, Observation(SceneKind.RunStarted));
        await Record(live.Store, Observation(SceneKind.RunMemberStarted, child: "child-a"));
        await Record(live.Store, Observation(SceneKind.RunMemberEnded, child: "child-a"));
        await Record(live.Store, Observation(SceneKind.RunMemberStarted, child: "child-a", role: "reviewer"));
        await Record(live.Store, Observation(SceneKind.RunMemberStarted, child: "child-b"));
        await Record(live.Store, Observation(SceneKind.RunEnded));
        var original = (await live.Store.ReadEventsAsync(0, 100, default)).Items;
        await using var replay = await TestStore.StartAsync(replay: true, bootstrap: true);
        foreach (var item in original)
        {
            var context = item.Event.Kind == SceneKind.SessionStarted
                ? new EventContext(item.Event.Workspace, item.Event.Session, item.Event.Harness, "root-lifecycle", Observed.Observed, EventCapabilities.Lifecycle)
                : Context(item.Event);
            Assert.Equal(item.Receipt, (await replay.Store.RecordAsync(item.Event, context, default)).Receipt);
        }
        Assert.Equal(original.Select(x => JsonSerializer.Serialize(x, SceneEventJson.Options)),
            (await replay.Store.ReadEventsAsync(0, 100, default)).Items.Select(x => JsonSerializer.Serialize(x, SceneEventJson.Options)));
        var members = await Rows(replay, "MATCH (:Session {id:'root-1'})-[:STARTED]->(r:Run)-[m:HAS_MEMBER]->(s:Session) RETURN r.ended AS ended,m.state AS state,m.lastSeq AS seq,s.id AS id,s.ended AS childEnded ORDER BY s.id");
        Assert.Equal(2, members.Count);
        Assert.All(members, row => { Assert.NotNull(row["ended"]); Assert.Equal("active", row["state"].As<string>()); Assert.Null(row["childEnded"]); });
        Assert.Equal(5, members[0]["seq"].As<long>());
        Assert.Equal(6, members[1]["seq"].As<long>());
        Assert.Empty(await Rows(replay, "MATCH (p:Packet) RETURN p"));
    }

    [Fact]
    public async Task NativeReopenPreservesMembershipReceiptsClosureAndRunUniqueness()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await RootAsync(f);
        await Record(f.Store, Observation(SceneKind.RunStarted));
        var start = Observation(SceneKind.RunMemberStarted, child: "child-a", role: "reviewer");
        var receipt = await Record(f.Store, start);
        await Record(f.Store, Observation(SceneKind.RunMemberEnded, child: "child-a"));
        var before = (await f.Store.ReadEventsAsync(0, 100, default)).Items;
        await f.Store.DisposeAsync(); await f.Process.DisposeAsync();
        await using var process = await RelateProcess.StartAsync(new(f.BinaryPath, Path.Combine(f.Directory, ".relate", "store")));
        await using var reopened = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab"));
        Assert.Equal(before.Select(x => JsonSerializer.Serialize(x, SceneEventJson.Options)),
            (await reopened.ReadEventsAsync(0, 100, default)).Items.Select(x => JsonSerializer.Serialize(x, SceneEventJson.Options)));
        Assert.Equal(receipt.Receipt, (await Record(reopened, start)).Receipt);
        var (members, _, _) = await process.Driver.ExecutableQuery("MATCH (:Run {id:'group-1'})-[m:HAS_MEMBER]->(s:Session) RETURN m.state AS state,s.ended AS ended").ExecuteAsync();
        Assert.Equal("stopped", Assert.Single(members)["state"].As<string>());
        Assert.Null(members[0]["ended"]);
        await Assert.ThrowsAnyAsync<Neo4jException>(() => process.Driver.ExecutableQuery("CREATE (:Run {id:'group-1'})").ExecuteAsync());
        await Record(reopened, Observation(SceneKind.RunEnded));
        var error = await Assert.ThrowsAsync<MindStoreException>(() => Record(reopened, Observation(SceneKind.RunMemberStarted, child: "child-a")));
        Assert.Equal(MindStoreError.Conflict, error.Error);
        var (schema, _, _) = await process.Driver.ExecutableQuery("MATCH (s:ConstellateSchema) RETURN s.version AS version").ExecuteAsync();
        Assert.Equal(2, Assert.Single(schema)["version"].As<long>());
    }
}
