using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class WorktreeSnapshotTests
{
    private static SceneEvent Event(SceneKind kind, object payload, string session = "root-1", long seq = 0) =>
        new(seq, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, "checkpoint-lab", session,
            HarnessId.Copilot, kind, Observed.Reported, JsonSerializer.SerializeToElement(payload));

    private static SceneEvent Snapshot(string session = "root-1", string id = "checkout-a", string repository = "repository-a",
        string folder = "feature-a", string? branch = "feature/a") =>
        Event(SceneKind.WorktreeObserved, new { worktreeProtocol = "worktree-v1", Worktree = new { id, repository, folder, branch } }, session);

    private static EventContext Context(SceneEvent e, string owner = "checkout-observer")
    {
        var w = e.Payload.GetProperty("Worktree");
        return new(e.Workspace, e.Session, e.Harness, owner, Observed.Observed, EventCapabilities.Worktrees)
        { Worktree = new(w.GetProperty("id").GetString()!, w.GetProperty("repository").GetString()!,
            w.GetProperty("folder").GetString()!, w.GetProperty("branch").GetString(), e.At) };
    }

    private static Task<RecordedEvent> Record(RelateMindStore store, SceneEvent e, string owner = "checkout-observer") =>
        store.RecordAsync(e, Context(e, owner), default);

    private static Task<RecordedEvent> Root(RelateMindStore store, string session = "root-1", long seq = 0,
        SceneKind kind = SceneKind.SessionStarted)
    {
        var e = Event(kind, new { }, session, seq);
        return store.RecordAsync(e, new(e.Workspace, session, e.Harness, "lifecycle", Observed.Observed, EventCapabilities.Lifecycle), default);
    }

    private static async Task<IReadOnlyList<IRecord>> Rows(IDriver driver, string query)
    {
        var (rows, _, _) = await driver.ExecutableQuery(query).ExecuteAsync();
        return rows;
    }

    private static async Task Reject(TestStore f, SceneEvent e, MindStoreError expected, string owner = "checkout-observer")
    {
        var before = (await f.Store.ReadEventsAsync(0, 100, default)).Items.Count;
        var error = await Assert.ThrowsAsync<MindStoreException>(() => Record(f.Store, e, owner));
        Assert.Equal(expected, error.Error);
        Assert.Equal(before, (await f.Store.ReadEventsAsync(0, 100, default)).Items.Count);
    }

    [Fact]
    public async Task SessionsRetainSeparateImmutableBranchAndTimeSnapshotsOfOnePhysicalCheckout()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        var start = await Root(f.Store); await Root(f.Store, "root-2");
        var assumption = await f.Store.ProposeRevisionAsync(new("checkpoint-lab", "root-1"), "rule", "Assumed words", [], default);
        var packet = await f.Store.ReadDecisionAsync(new("checkpoint-lab", "root-1"), "rule", default);
        var first = Snapshot(); var second = Snapshot("root-2", branch: "feature/b") with { At = first.At.AddSeconds(2) };
        var receipt = await Record(f.Store, first);
        await Record(f.Store, second, "second-observer");
        Assert.Equal(receipt.Receipt, (await Record(f.Store, first)).Receipt);
        var rows = await Rows(f.Driver, "MATCH (s:Session)-[snapshot:IN_WORKTREE]->(w:Worktree) RETURN s.id AS session,s.started AS started,snapshot,w ORDER BY session");
        Assert.Equal(2, rows.Count);
        Assert.Equal("feature/a", rows[0]["snapshot"].As<IRelationship>()["branch"].As<string>());
        Assert.Equal("feature/b", rows[1]["snapshot"].As<IRelationship>()["branch"].As<string>());
        Assert.Equal(first.At, rows[0]["snapshot"].As<IRelationship>()["at"].As<ZonedDateTime>().ToDateTimeOffset());
        Assert.Equal(second.At, rows[1]["snapshot"].As<IRelationship>()["at"].As<ZonedDateTime>().ToDateTimeOffset());
        Assert.Equal(start.Event.At, rows[0]["started"].As<ZonedDateTime>().ToDateTimeOffset());
        Assert.Equal(1, (await Rows(f.Driver, "MATCH (w:Worktree) RETURN count(w) AS count"))[0]["count"].As<long>());
        Assert.Equal("repository-a", rows[0]["w"].As<INode>()["repository"].As<string>());
        Assert.Equal(assumption.Id, Assert.Single(packet.Includes).Id);
        Assert.Equal(1, (await Rows(f.Driver, "MATCH (:Session)-[:RECEIVED]->(p:Packet) RETURN count(p) AS count"))[0]["count"].As<long>());
        Assert.Empty(await Rows(f.Driver, "MATCH (:Session {id:'root-2'})-[:RECEIVED]->(p:Packet) RETURN p"));
    }

    [Fact]
    public async Task LinkedCheckoutIdentitiesCanShareARepositoryAndDetachedHeadStaysExplicitlyNull()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await Root(f.Store); await Root(f.Store, "root-2");
        await Record(f.Store, Snapshot());
        var detached = Snapshot("root-2", "checkout-b", folder: "feature-b", branch: null);
        var recorded = await Record(f.Store, detached);
        Assert.Equal(JsonValueKind.Null, recorded.Event.Payload.GetProperty("Worktree").GetProperty("branch").ValueKind);
        var rows = await Rows(f.Driver, "MATCH (s:Session)-[snapshot:IN_WORKTREE]->(w:Worktree) RETURN s.id AS session,w.id AS id,w.repository AS repository,snapshot.branch AS branch ORDER BY session");
        Assert.Equal(new[] { "checkout-a", "checkout-b" }, rows.Select(x => x["id"].As<string>()));
        Assert.All(rows, x => Assert.Equal("repository-a", x["repository"].As<string>()));
        Assert.Null(rows[1]["branch"]);
    }

    [Theory]
    [InlineData("id")]
    [InlineData("folder")]
    [InlineData("branch")]
    [InlineData("time")]
    [InlineData("offset")]
    public async Task ASessionSnapshotCannotBeReplacedEvenWithAFreshTrustedBinding(string field)
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await Root(f.Store);
        var original = Snapshot(); await Record(f.Store, original);
        var changed = Snapshot(id: field == "id" ? "checkout-b" : "checkout-a",
            folder: field == "folder" ? "renamed" : "feature-a", branch: field == "branch" ? "changed" : "feature/a")
            with { At = field == "time" ? original.At.AddTicks(1) : field == "offset" ? original.At.ToOffset(TimeSpan.FromHours(1)) : original.At };
        await Reject(f, changed, MindStoreError.Conflict);
        await Reject(f, changed with { SourceId = original.SourceId }, MindStoreError.Conflict);
        Assert.Equal(1, (await Rows(f.Driver, "MATCH (w:Worktree) RETURN count(w) AS count"))[0]["count"].As<long>());
    }

    [Fact]
    public async Task CheckoutIdentityCannotChangeRepositoryAndAnotherObserverCannotReadItsPrivilegedReceipt()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await Root(f.Store); await Root(f.Store, "root-2");
        var original = Snapshot(); await Record(f.Store, original);
        await Reject(f, original, MindStoreError.Forbidden, "foreign-observer");
        await Reject(f, Snapshot("root-2", repository: "another-repository"), MindStoreError.Forbidden);
        await Reject(f, Snapshot(repository: "another-repository") with { SourceId = original.SourceId, At = original.At }, MindStoreError.Forbidden);
        Assert.Equal(1, (await Rows(f.Driver, "MATCH ()-[snapshot:IN_WORKTREE]->() RETURN count(snapshot) AS count"))[0]["count"].As<long>());
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("repository")]
    [InlineData("association")]
    [InlineData("removed")]
    public async Task CurrentDurableAssociationIsCheckedBeforeReturningAnAppliedReceipt(string change)
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await Root(f.Store);
        var original = Snapshot(); await Record(f.Store, original);
        var query = change switch
        {
            "owner" => "MATCH ()-[snapshot:IN_WORKTREE]->() SET snapshot.owner='foreign'",
            "repository" => "MATCH (w:Worktree) SET w.repository='foreign'",
            "association" => "MATCH ()-[snapshot:IN_WORKTREE]->() SET snapshot.folder='foreign'",
            _ => "MATCH ()-[snapshot:IN_WORKTREE]->() DELETE snapshot"
        };
        await f.Driver.ExecutableQuery(query).ExecuteAsync(); // Owned fixture corruption probes current authorization.
        await Reject(f, original, change == "removed" ? MindStoreError.DataIntegrityError :
            change == "association" ? MindStoreError.Conflict : MindStoreError.Forbidden);
    }

    [Fact]
    public async Task SameReceiptRemainsAvailableAfterClosureButNewObservationsRequireALiveRoot()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await Root(f.Store); await Root(f.Store, "root-2");
        var original = Snapshot(); var receipt = await Record(f.Store, original);
        await Root(f.Store, kind: SceneKind.SessionEnded);
        await Root(f.Store, "root-2", kind: SceneKind.SessionEnded);
        Assert.Equal(receipt.Receipt, (await Record(f.Store, original)).Receipt);
        await Reject(f, original with { SourceId = Guid.NewGuid().ToString("N") }, MindStoreError.Conflict);
        await Reject(f, Snapshot("root-2", "checkout-b"), MindStoreError.Conflict);
        Assert.Equal(1, (await Rows(f.Driver, "MATCH (w:Worktree) RETURN count(w) AS count"))[0]["count"].As<long>());
    }

    [Fact]
    public async Task RawSessionAndDerivedMemberCannotAttestARootCheckout()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await Root(f.Store);
        var raw = Event(SceneKind.SessionStarted, new { }, "raw-root");
        await f.Store.RecordAsync(raw, new(raw.Workspace, raw.Session, raw.Harness, "raw", Observed.Reported, EventCapabilities.None), default);
        await Reject(f, Snapshot("raw-root"), MindStoreError.NotFound);
        var group = Event(SceneKind.RunStarted, new { runProtocol = "observed-subagents-v1", Run = new { id = "group", origin = "derived-session-group" } });
        await f.Store.RecordAsync(group, new(group.Workspace, group.Session, group.Harness, "hooks", Observed.Observed, EventCapabilities.Runs) { Run = new("group") }, default);
        var child = Event(SceneKind.RunMemberStarted, new { runProtocol = "observed-subagents-v1", Run = new { id = "group" }, Member = new { id = "derived-child" } });
        await f.Store.RecordAsync(child, new(child.Workspace, child.Session, child.Harness, "hooks", Observed.Observed, EventCapabilities.Runs) { Run = new("group", "derived-child") }, default);
        await Reject(f, Snapshot("derived-child"), MindStoreError.Forbidden);
        Assert.Empty(await Rows(f.Driver, "MATCH (w:Worktree) RETURN w"));
    }

    [Fact]
    public async Task UnboundRawReceiptCannotUpgradeAndUnboundAllDoesNotAttestACheckout()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await Root(f.Store);
        var e = Snapshot();
        var unbound = new EventContext(e.Workspace, e.Session, e.Harness, "checkout-observer", Observed.Observed, EventCapabilities.Worktrees);
        var raw = await f.Store.RecordAsync(e, unbound, default);
        Assert.Equal(ProjectionDisposition.RawOnly, (await Record(f.Store, e)).Metadata.Projection);
        Assert.Equal(raw.Receipt, (await Record(f.Store, e)).Receipt);
        var legacy = e with { SourceId = Guid.NewGuid().ToString("N"), Payload = JsonSerializer.SerializeToElement(new { Worktree = new { id = "old", folder = "old-data" } }) };
        Assert.Equal(ProjectionDisposition.RawOnly, (await f.Store.RecordAsync(legacy, unbound, default)).Metadata.Projection);
        Assert.Empty(await Rows(f.Driver, "MATCH (w:Worktree) RETURN w"));
        await using var replay = await TestStore.StartAsync(replay: true, bootstrap: true);
        await Root(replay.Store, seq: 1);
        Assert.Equal(ProjectionDisposition.RawOnly, (await replay.Store.RecordAsync(e with { Seq = 2 }, unbound with { Capabilities = EventCapabilities.All }, default)).Metadata.Projection);
        Assert.Empty(await Rows(replay.Driver, "MATCH (w:Worktree) RETURN w"));
    }

    [Fact]
    public async Task ScopeBindingAndCancellationFailWithoutPartialCheckoutEffects()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await Root(f.Store);
        var e = Snapshot();
        await Reject(f, e with { Workspace = "foreign-workspace" }, MindStoreError.Forbidden);
        await Reject(f, e with { Harness = HarnessId.ClaudeCode }, MindStoreError.Forbidden);
        var context = Context(e);
        var wrong = context with { Worktree = context.Worktree! with { ObservedAt = e.At.AddTicks(1) } };
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() => f.Store.RecordAsync(e, wrong, default))).Error);
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Store.RecordAsync(e, context, cancelled.Token));
        Assert.Empty(await Rows(f.Driver, "MATCH (w:Worktree) RETURN w"));
        Assert.Single((await f.Store.ReadEventsAsync(0, 100, default)).Items);
    }

    [Fact]
    public async Task ConcurrentRetriesCreateOneSnapshotAndFreshIdentitiesCannotDuplicateIt()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await Root(f.Store);
        var e = Snapshot();
        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Record(f.Store, e)));
        Assert.Single(results.Select(x => x.Receipt.Id).Distinct());
        await Reject(f, e with { SourceId = Guid.NewGuid().ToString("N") }, MindStoreError.Conflict);
        Assert.Equal(1, (await Rows(f.Driver, "MATCH ()-[snapshot:IN_WORKTREE]->() RETURN count(snapshot) AS count"))[0]["count"].As<long>());
    }

    [Fact]
    public async Task NativeRestartRetainsImmutableSnapshotReceiptAndUniqueCheckoutIdentity()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await Root(f.Store);
        var e = Snapshot(branch: null) with { At = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(2)) };
        var first = await Record(f.Store, e);
        var before = (await f.Store.ReadEventsAsync(0, 100, default)).Items;
        await f.Store.DisposeAsync(); await f.Process.DisposeAsync();
        await using var process = await RelateProcess.StartAsync(new(f.BinaryPath, Path.Combine(f.Directory, ".relate", "store")));
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab"));
        Assert.Equal(first.Receipt, (await Record(store, e)).Receipt);
        Assert.Equal(before.Select(x => JsonSerializer.Serialize(x, SceneEventJson.Options)),
            (await store.ReadEventsAsync(0, 100, default)).Items.Select(x => JsonSerializer.Serialize(x, SceneEventJson.Options)));
        Assert.Null(Assert.Single(await Rows(process.Driver, "MATCH ()-[snapshot:IN_WORKTREE]->() RETURN snapshot.branch AS branch"))["branch"]);
        await Assert.ThrowsAnyAsync<Neo4jException>(() => process.Driver.ExecutableQuery("CREATE (:Worktree {id:'checkout-a'})").ExecuteAsync());
        Assert.Equal(2, Assert.Single(await Rows(process.Driver, "MATCH (s:ConstellateSchema) RETURN s.version AS version"))["version"].As<long>());
    }

    [Fact]
    public async Task AppliedCanonicalReplayRetainsExactSnapshotAndNoOperationalAuthorityIsCreated()
    {
        await using var live = await TestStore.StartAsync(bootstrap: true);
        await Root(live.Store); await Record(live.Store, Snapshot()); await Root(live.Store, kind: SceneKind.SessionEnded);
        var original = (await live.Store.ReadEventsAsync(0, 100, default)).Items;
        await using var replay = await TestStore.StartAsync(replay: true, bootstrap: true);
        foreach (var item in original)
        {
            var e = item.Event;
            var context = e.Kind == SceneKind.WorktreeObserved ? Context(e) :
                new EventContext(e.Workspace, e.Session, e.Harness, "lifecycle", Observed.Observed, EventCapabilities.Lifecycle);
            Assert.Equal(item.Receipt, (await replay.Store.RecordAsync(e, context, default)).Receipt);
        }
        Assert.Equal(original.Select(x => JsonSerializer.Serialize(x, SceneEventJson.Options)),
            (await replay.Store.ReadEventsAsync(0, 100, default)).Items.Select(x => JsonSerializer.Serialize(x, SceneEventJson.Options)));
        var e0 = original[1].Event;
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() => replay.Store.RecordAsync(e0,
            new(e0.Workspace, e0.Session, e0.Harness, "checkout-observer", Observed.Observed, EventCapabilities.Worktrees), default))).Error);
        Assert.Empty(await Rows(replay.Driver, "MATCH (n) WHERE n:Packet OR n:Revision OR n:Interaction OR n:Artifact OR n:Check RETURN n"));
    }
}
