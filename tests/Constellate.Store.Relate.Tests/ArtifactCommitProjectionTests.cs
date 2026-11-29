using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class ArtifactCommitProjectionTests
{
    private static readonly byte[] TargetBytes = Encoding.UTF8.GetBytes("exact café 雪\r\n");
    private static readonly string TargetDigest = Digest(TargetBytes);
    private static readonly string Repository = "repo:" + new string('c', 64);
    private static readonly string Commit = new('a', 40);
    private static readonly string Blob = new('b', 40);

    [Fact]
    public async Task RealGitMembershipAfterProducerExitSurvivesMultipleCommitsAndNativeReopenWithoutRewritingHistory()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        await using var repo = await SharedMindSourceTests.SourceRepository.CreateAsync();
        await Root(f.Store, "producer"); await Root(f.Store, "control");
        await FileVersion(f.Store, "old-version", "old\r\n"u8.ToArray());
        await FileVersion(f.Store, "target", TargetBytes, predecessor: "old-version", originalCommit: new string('f', 40));
        await FileVersion(f.Store, "control-file", "control\n"u8.ToArray(), "control", "control.txt");
        var checkAt = DateTimeOffset.UtcNow;
        var check = Event(SceneKind.CheckRecorded, new { Check = new { id = "target-check", passed = true, at = checkAt.ToString("O"), rowCount = 24 }, Artifact = new { id = "target" } }) with { At = checkAt };
        await f.Store.RecordAsync(check, Basic(check, EventCapabilities.Checks), default);
        var revision = await f.Store.ProposeRevisionAsync(new("checkpoint-lab", "producer"), "rule", "Keep exact original words.", [], default);
        var packet = await f.Store.ReadDecisionAsync(new("checkpoint-lab", "producer"), "rule", default);
        var end = await Root(f.Store, "producer", SceneKind.SessionEnded);
        var original = (await f.Store.ReadEventsAsync(0, 100, default)).Items;
        var firstProof = await CommittedProof(repo); var secondProof = await CommittedProof(repo);
        Assert.NotEqual(firstProof.Commit, secondProof.Commit);
        var first = Observation(firstProof, "host:git:first"); var second = Observation(secondProof, "host:git:second");
        var saved = await Record(f.Store, first); Assert.Equal(ProjectionDisposition.Applied, saved.Metadata.Projection);
        Assert.Equal(ProjectionDisposition.Applied, (await Record(f.Store, second)).Metadata.Projection);
        var rows = await Rows(f.Driver, "MATCH (a:Artifact {id:'target'})-[m:OBSERVED_IN]->(g:GitCommit) RETURN m,g ORDER BY g.oid");
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { firstProof.Commit, secondProof.Commit }.Order(StringComparer.Ordinal), rows.Select(row => row["g"].As<INode>()["oid"].As<string>()));
        foreach (var row in rows)
        {
            var node = row["g"].As<INode>(); var edge = row["m"].As<IRelationship>();
            Assert.Equal("gitcommit:" + firstProof.Repository + ":" + node["oid"].As<string>(), node["id"].As<string>());
            Assert.Equal(firstProof.Repository, node["repository"].As<string>());
            Assert.Equal("file.txt", edge["path"].As<string>()); Assert.Equal(TargetDigest, edge["digest"].As<string>());
            Assert.Equal(firstProof.Blob, edge["blob"].As<string>()); Assert.Equal(TargetBytes.LongLength, edge["byteLength"].As<long>());
        }
        Assert.Equal(new string('f', 40), Assert.Single(await Rows(f.Driver, "MATCH (a:Artifact {id:'target'}) RETURN a.commit AS commit"))["commit"].As<string>());
        Assert.Equal(3, await Count(f.Driver, "MATCH (a:Artifact) RETURN count(a) AS count"));
        Assert.Equal(3, await Count(f.Driver, "MATCH (:Session)-[p:PRODUCED]->(:Artifact) RETURN count(p) AS count"));
        Assert.Equal(1, await Count(f.Driver, "MATCH (:Artifact {id:'target'})-[s:SUPERSEDES]->(:Artifact {id:'old-version'}) RETURN count(s) AS count"));
        Assert.Equal(1, await Count(f.Driver, "MATCH (:Check {id:'target-check'})-[:CHECKED_AGAINST]->(:Artifact {id:'target'}) RETURN count(*) AS count"));
        Assert.Equal(1, await Count(f.Driver, "MATCH (:Session {id:'producer'})-[:RECEIVED]->(:Packet) RETURN count(*) AS count"));
        Assert.Empty(await Rows(f.Driver, "MATCH (:Artifact {id:'control-file'})-[:OBSERVED_IN]->() RETURN 1 AS unexpected"));
        Assert.Equal(end.Event.At, Assert.Single(await Rows(f.Driver, "MATCH (s:Session {id:'producer'}) RETURN s.ended AS ended"))["ended"].As<ZonedDateTime>().ToDateTimeOffset());
        Assert.Equal(revision.Id, Assert.Single(packet.Includes).Id);
        Assert.Equal("Keep exact original words.", Assert.Single(await Rows(f.Driver, "MATCH (:Decision {key:'rule'})-[:HEAD]->(r:Revision) RETURN r.text AS text"))["text"].As<string>());
        var after = (await f.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(original.Select(Serialized), after.Take(original.Count).Select(Serialized));
        await f.Store.DisposeAsync(); await f.Process.DisposeAsync();
        await using var process = await RelateProcess.StartAsync(new(f.BinaryPath, Path.Combine(f.Directory, ".relate", "store")));
        await using var reopened = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab"));
        Assert.Equal(after.Select(Serialized), (await reopened.ReadEventsAsync(0, 100, default)).Items.Select(Serialized));
        Assert.Equal(saved.Receipt, (await Record(reopened, first)).Receipt);
        Assert.Equal(2, await Count(process.Driver, "MATCH (:Artifact)-[m:OBSERVED_IN]->(:GitCommit) RETURN count(m) AS count"));
    }

    [Fact]
    public async Task ExactSourceRetryChecksCurrentAuthorityAndRejectsChangedContentWithoutConsumingSequence()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true); await Seed(f.Store);
        var e = Observation(); var saved = await Record(f.Store, e); Assert.Equal(ProjectionDisposition.Applied, saved.Metadata.Projection);
        var before = await State(f.Driver);
        Assert.Equal(saved.Receipt, (await Record(f.Store, e)).Receipt); Assert.Equal(before, await State(f.Driver));
        await Reject(f, Change(e, "Git", "commit", new string('e', 40)));
        await Reject(f, e, Authority(e) with { ArtifactCommit = null });
        await Reject(f, e, Authority(e) with { Capabilities = EventCapabilities.HostIdentity });
        await Reject(f, e, Authority(e) with { SourceOwner = "foreign-owner" });
        var wrong = Authority(e) with { ArtifactCommit = Authority(e).ArtifactCommit! with { ObservedAt = e.At.AddTicks(1) } };
        await Reject(f, e, wrong);
        Assert.Equal(before, await State(f.Driver));
    }

    [Fact]
    public async Task DistinctSourceSameMembershipIsRawOnlyAndKeepsFirstEdgeProvenance()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true); await Seed(f.Store);
        var first = Observation(); var applied = await Record(f.Store, first); Assert.Equal(ProjectionDisposition.Applied, applied.Metadata.Projection);
        var duplicate = first with { SourceId = "host:git:duplicate", At = first.At.AddSeconds(2) };
        var raw = await Record(f.Store, duplicate);
        Assert.Equal(ProjectionDisposition.RawOnly, raw.Metadata.Projection); Assert.Equal(applied.Event.Seq + 1, raw.Event.Seq);
        Assert.Equal(raw.Receipt, (await Record(f.Store, duplicate)).Receipt);
        var edge = Assert.Single(await Rows(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() RETURN m"))["m"].As<IRelationship>();
        Assert.Equal(first.SourceId, edge["sourceId"].As<string>()); Assert.Equal(first.At, edge["at"].As<ZonedDateTime>().ToDateTimeOffset());
        Assert.Equal(1, await Count(f.Driver, "MATCH (g:GitCommit) RETURN count(g) AS count"));
    }

    [Fact]
    public async Task MissingForeignAndMismatchedArtifactClaimsAreRejectedAtomically()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true); await Seed(f.Store);
        await Root(f.Store, "foreign"); await FileVersion(f.Store, "foreign-file", TargetBytes, "foreign");
        var e = Observation();
        foreach (var claim in new[]
        {
            Change(e, "Artifact", "id", "missing"), Change(e, "Artifact", "id", "foreign-file"),
            e with { Session = "foreign" }, e with { Harness = HarnessId.ClaudeCode }, e with { Workspace = "foreign-workspace" },
            Change(e, "Artifact", "path", "other.txt"), Change(e, "Artifact", "digest", "sha256:" + new string('e', 64))
        }) await Reject(f, claim);
        Assert.Empty(await Rows(f.Driver, "MATCH (g:GitCommit) RETURN g"));
        Assert.Empty(await Rows(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() RETURN m"));
    }

    [Fact]
    public async Task RawOnlyReceiptCannotUpgradeWhenTheSameSourceLaterHasProofAuthority()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true); await Seed(f.Store);
        var e = Observation(); var unbound = Authority(e) with { ArtifactCommit = null };
        var raw = await f.Store.RecordAsync(e, unbound, default); var original = Serialized(raw);
        var retry = await Record(f.Store, e);
        Assert.Equal(ProjectionDisposition.RawOnly, raw.Metadata.Projection); Assert.Equal(ProjectionDisposition.RawOnly, retry.Metadata.Projection);
        Assert.Equal(original, Serialized(retry)); Assert.Equal(raw.Receipt, retry.Receipt);
        Assert.Empty(await Rows(f.Driver, "MATCH (g:GitCommit) RETURN g"));
        Assert.Empty(await Rows(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() RETURN m"));
    }

    [Fact]
    public async Task ExistingCommitIdentityAndContradictoryMembershipCannotBeRebound()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true); await Seed(f.Store);
        var e = Observation(); var id = "gitcommit:" + Repository + ":" + Commit;
        await Execute(f.Driver, "CREATE (:GitCommit {id:$id,repository:$repository,oid:$oid})", new { id, repository = "repo:" + new string('e', 64), oid = Commit });
        await Reject(f, e);
        await Execute(f.Driver, "MATCH (g:GitCommit {id:$id}) SET g.repository=$repository", new { id, repository = Repository });
        var applied = await Record(f.Store, e); Assert.Equal(ProjectionDisposition.Applied, applied.Metadata.Projection);
        await Reject(f, Change(e, "Git", "blob", new string('e', 40)) with { SourceId = "host:git:wrong-blob" });
        await Reject(f, Change(e, "Git", "byteLength", TargetBytes.LongLength + 1) with { SourceId = "host:git:wrong-size" });
        Assert.Equal(1, await Count(f.Driver, "MATCH (g:GitCommit) RETURN count(g) AS count"));
        Assert.Equal(1, await Count(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() RETURN count(m) AS count"));
    }

    [Fact]
    public async Task CurrentAppliedEffectIntegrityIsCheckedAgainIncludingAfterNativeReopen()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true); await Seed(f.Store);
        var e = Observation(); var applied = await Record(f.Store, e); Assert.Equal(ProjectionDisposition.Applied, applied.Metadata.Projection);
        await Execute(f.Driver, "MATCH (g:GitCommit) SET g.oid=$oid", new { oid = new string('e', 40) });
        await Reject(f, e); await Execute(f.Driver, "MATCH (g:GitCommit) SET g.oid=$oid", new { oid = Commit });
        await Execute(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() SET m.blob=$blob", new { blob = new string('e', 40) });
        await Reject(f, e); await Execute(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() SET m.blob=$blob", new { blob = Blob });
        await Execute(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() SET m.sourceId=$source", new { source = "host:git:corrupted" });
        await Reject(f, e); await Execute(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() SET m.sourceId=$source", new { source = e.SourceId });
        await Execute(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() SET m.at=datetime($at)", new { at = e.At.AddSeconds(1).ToString("O") });
        await Reject(f, e); await Execute(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() SET m.at=datetime($at)", new { at = e.At.ToString("O") });
        Assert.Equal(applied.Receipt, (await Record(f.Store, e)).Receipt);
        await Execute(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() DELETE m");
        await f.Store.DisposeAsync(); await f.Process.DisposeAsync();
        await using var process = await RelateProcess.StartAsync(new(f.BinaryPath, Path.Combine(f.Directory, ".relate", "store")));
        await using var reopened = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab"));
        var failure = await Reject(reopened, process.Driver, e);
        Assert.Equal(MindStoreError.DataIntegrityError, failure.Error);
        var original = Assert.Single((await reopened.ReadEventsAsync(0, 100, default)).Items, row => row.Event.SourceId == e.SourceId);
        Assert.Equal(applied.Receipt, original.Receipt); Assert.Equal(ProjectionDisposition.Applied, original.Metadata.Projection);
    }

    [Fact]
    public async Task PrecancelledObservationHasNoPartialNodesEdgesOrConsumedSequence()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true); await Seed(f.Store);
        var e = Observation(); var before = await State(f.Driver);
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Store.RecordAsync(e, Authority(e), cancellation.Token));
        Assert.Equal(before, await State(f.Driver));
        Assert.Empty(await Rows(f.Driver, "MATCH (g:GitCommit) RETURN g"));
        Assert.Empty(await Rows(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() RETURN m"));
    }

    [Fact]
    public async Task FreshSourceCannotRecreateALostAppliedMembershipBeforeOrAfterNativeReopen()
    {
        foreach (var reopen in new[] { false, true })
        {
            await using var f = await TestStore.StartAsync(bootstrap: true); await Seed(f.Store);
            var first = Observation(); var saved = await Record(f.Store, first);
            Assert.Equal(ProjectionDisposition.Applied, saved.Metadata.Projection);
            await Execute(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() DELETE m");
            Assert.Empty(await Rows(f.Driver, "MATCH ()-[m:OBSERVED_IN]->() RETURN m"));
            var fresh = first with { SourceId = "host:git:fresh-after-loss", At = first.At.AddSeconds(2) };
            async Task Refuse(RelateMindStore store, IDriver driver)
            {
                var failure = await Reject(store, driver, fresh);
                Assert.Equal(MindStoreError.DataIntegrityError, failure.Error);
                Assert.Empty(await Rows(driver, "MATCH ()-[m:OBSERVED_IN]->() RETURN m"));
                var events = (await store.ReadEventsAsync(0, 100, default)).Items;
                Assert.DoesNotContain(events, row => row.Event.SourceId == fresh.SourceId);
                var original = Assert.Single(events, row => row.Event.SourceId == first.SourceId);
                Assert.Equal(Serialized(saved), Serialized(original));
            }
            if (reopen)
            {
                await f.Store.DisposeAsync(); await f.Process.DisposeAsync();
                await using var process = await RelateProcess.StartAsync(new(f.BinaryPath, Path.Combine(f.Directory, ".relate", "store")));
                await using var store = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab"));
                await Refuse(store, process.Driver);
            }
            else await Refuse(f.Store, f.Driver);
        }
    }
    private static string Digest(byte[] bytes) => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static string Serialized(RecordedEvent record) => JsonSerializer.Serialize(record, SceneEventJson.Options);
    private static SceneEvent Event(SceneKind kind, object payload, string session = "producer") =>
        new(0, "fixture:" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, "checkpoint-lab", session,
            HarnessId.Copilot, kind, Observed.Reported, JsonSerializer.SerializeToElement(payload));
    private static EventContext Basic(SceneEvent e, EventCapabilities capabilities) =>
        new(e.Workspace, e.Session, e.Harness, "source-recorder", Observed.Observed, capabilities);
    private static Task<RecordedEvent> Root(RelateMindStore store, string session, SceneKind kind = SceneKind.SessionStarted)
    {
        var e = Event(kind, new { }, session); return store.RecordAsync(e, Basic(e, EventCapabilities.Lifecycle), default);
    }
    private static async Task Seed(RelateMindStore store)
    {
        await Root(store, "producer"); await FileVersion(store, "target", TargetBytes);
    }
    private static Task<RecordedEvent> FileVersion(RelateMindStore store, string id, byte[] bytes, string session = "producer", string path = "file.txt",
        string? predecessor = null, string? originalCommit = null)
    {
        var artifact = new Dictionary<string, object?> { ["id"] = id, ["path"] = path, ["digest"] = Digest(bytes) };
        if (originalCommit is not null) artifact["commit"] = originalCommit;
        var payload = new Dictionary<string, object?> { ["Artifact"] = artifact };
        if (predecessor is not null) payload["SUPERSEDES"] = predecessor;
        var e = Event(SceneKind.FileWritten, payload, session); return store.RecordAsync(e, Basic(e, EventCapabilities.Files), default);
    }
    private static SceneEvent Observation(GitArtifactCommitProof? proof = null, string source = "host:git:observation") =>
        Event(SceneKind.ArtifactCommitObserved, new
        {
            artifactCommitProtocol = "artifact-commit-v1", Artifact = new { id = "target", path = proof?.Path ?? "file.txt", digest = proof?.Digest ?? TargetDigest },
            Git = new { repository = proof?.Repository ?? Repository, commit = proof?.Commit ?? Commit, blob = proof?.Blob ?? Blob, byteLength = proof?.ByteLength ?? TargetBytes.LongLength }
        }) with { SourceId = source, At = proof?.ObservedAt ?? DateTimeOffset.UtcNow };
    private static EventContext Authority(SceneEvent e)
    {
        var artifact = e.Payload.GetProperty("Artifact"); var git = e.Payload.GetProperty("Git");
        return new(e.Workspace, e.Session, e.Harness, "constellate-git", Observed.Observed,
            EventCapabilities.ArtifactCommits | EventCapabilities.HostIdentity)
        {
            ArtifactCommit = new(artifact.GetProperty("id").GetString()!, artifact.GetProperty("path").GetString()!, artifact.GetProperty("digest").GetString()!,
                git.GetProperty("repository").GetString()!, git.GetProperty("commit").GetString()!, git.GetProperty("blob").GetString()!, git.GetProperty("byteLength").GetInt64(), e.At)
        };
    }
    private static Task<RecordedEvent> Record(RelateMindStore store, SceneEvent e) => store.RecordAsync(e, Authority(e), default);
    private static SceneEvent Change(SceneEvent e, string section, string field, object value)
    {
        var payload = JsonNode.Parse(e.Payload.GetRawText())!; payload[section]![field] = JsonSerializer.SerializeToNode(value);
        return e with { Payload = JsonSerializer.SerializeToElement(payload) };
    }
    private static Task<MindStoreException> Reject(TestStore f, SceneEvent e, EventContext? context = null) => Reject(f.Store, f.Driver, e, context);
    private static async Task<MindStoreException> Reject(RelateMindStore store, IDriver driver, SceneEvent e, EventContext? context = null)
    {
        var before = await State(driver);
        var failure = await Assert.ThrowsAsync<MindStoreException>(() => store.RecordAsync(e, context ?? Authority(e), default));
        Assert.Equal(before, await State(driver)); return failure;
    }
    private static async Task<IReadOnlyList<IRecord>> Rows(IDriver driver, string query, object? parameters = null)
    {
        await using var session = driver.AsyncSession(); return await (await session.RunAsync(query, parameters ?? new { })).ToListAsync();
    }
    private static async Task Execute(IDriver driver, string query, object? parameters = null)
    {
        await using var session = driver.AsyncSession(); await (await session.RunAsync(query, parameters ?? new { })).ConsumeAsync();
    }
    private static async Task<long> Count(IDriver driver, string query) => Assert.Single(await Rows(driver, query))["count"].As<long>();
    private static async Task<long[]> State(IDriver driver) =>
    [
        Assert.Single(await Rows(driver, "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) RETURN s.lastSeq AS seq"))["seq"].As<long>(),
        await Count(driver, "MATCH (n) RETURN count(n) AS count"), await Count(driver, "MATCH ()-[r]->() RETURN count(r) AS count")
    ];
    private static async Task<GitArtifactCommitProof> CommittedProof(SharedMindSourceTests.SourceRepository repo)
    {
        await File.WriteAllTextAsync(Path.Combine(repo.Checkout, ".gitattributes"), "* -text\n", new UTF8Encoding(false));
        await File.WriteAllBytesAsync(Path.Combine(repo.Checkout, "file.txt"), TargetBytes); await repo.GitAsync("add", ".");
        await repo.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "--allow-empty", "-m", "Owned late membership proof");
        var commit = (await repo.GitAsync("rev-parse", "HEAD")).Trim();
        var proof = await GitArtifactCommitProof.ReadAsync(repo.Checkout, commit, "file.txt", TargetDigest);
        Assert.NotNull(proof); return proof;
    }
}
