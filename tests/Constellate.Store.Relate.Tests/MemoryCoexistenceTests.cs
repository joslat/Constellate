using System.Text.Json;
using Constellate.Contracts;
using Constellate.Memory;
using Microsoft.Extensions.AI;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class MemoryCoexistenceTests
{
    private const string Words = "The importer must save each row and its checkpoint together.";

    [Fact]
    public async Task AllHeadlineQueriesHeadsAndCanonicalBytesSurviveMemoryRemovalAndSameProfileRebuild()
    {
        var fixture = await TestStore.StartAsync(replay: true);
        var child = fixture.Process.ProcessId;
        using var embeddings = new ControlledEmbeddings();
        var profile = new EmbeddingProfile("controlled", "coexistence-fixture", 16, new('1', 64));
        try
        {
            foreach (var line in await File.ReadAllLinesAsync(Path.Combine(AppContext.BaseDirectory, "Story", "checkpoint-story.events.jsonl")))
            {
                var observed = SceneEventJson.Deserialize(line);
                var result = await fixture.Store.RecordAsync(observed, new(observed.Workspace, observed.Session,
                    observed.Harness, "checkpoint-fixture", Observed.Inferred, EventCapabilities.All), default);
                Assert.Equal(ProjectionDisposition.Applied, result.Metadata.Projection);
            }

            var baseline = await SnapshotAsync(fixture);
            await using (var memory = await RelateMemoryIndex.OpenAsync(fixture.Driver, "checkpoint-lab", profile, embeddings))
            {
                var indexed = await memory.RepairAsync(baseline.Records);
                Assert.Single(indexed, result => result.Disposition == IndexDisposition.Indexed);
                await AssertRecordedTurnAsync(memory);
                AssertUnchanged(baseline, await SnapshotAsync(fixture));
            }
            Assert.False(embeddings.Disposed);
            await fixture.Driver.VerifyConnectivityAsync();
            AssertUnchanged(baseline, await SnapshotAsync(fixture));

            // Remove only the observed test-owned message/conversation projection, never ledger labels or schema.
            await using (var session = fixture.Driver.AsyncSession())
            {
                var row = Assert.Single(await (await session.RunAsync(
                    "MATCH (m:Message {id:$id}) RETURN m.conversation_id AS conversation",
                    new { id = "turn-10-47" })).ToListAsync());
                var conversation = row["conversation"].As<string>();
                await (await session.RunAsync("MATCH (m:Message {id:$id}) DETACH DELETE m",
                    new { id = "turn-10-47" })).ConsumeAsync();
                await (await session.RunAsync("MATCH (c:Conversation {id:$id}) DETACH DELETE c",
                    new { id = conversation })).ConsumeAsync();
                var remaining = Assert.Single(await (await session.RunAsync(
                    "MATCH (n) WHERE n:Message OR n:Conversation RETURN count(n) AS count")).ToListAsync());
                Assert.Equal(0, remaining["count"].As<long>());
            }
            AssertUnchanged(baseline, await SnapshotAsync(fixture));

            // The same caller driver/process and unchanged profile rebuild from retained canonical events.
            await using (var rebuilt = await RelateMemoryIndex.OpenAsync(fixture.Driver, "checkpoint-lab", profile, embeddings))
            {
                var repaired = await rebuilt.RepairAsync(baseline.Records);
                Assert.Single(repaired, result => result.Disposition == IndexDisposition.Indexed);
                await AssertRecordedTurnAsync(rebuilt);
                AssertUnchanged(baseline, await SnapshotAsync(fixture));
            }
            Assert.False(embeddings.Disposed);
            Assert.Equal(4, embeddings.Calls); // two explicit index operations and two controlled searches
            await fixture.Driver.VerifyConnectivityAsync();
            AssertUnchanged(baseline, await SnapshotAsync(fixture));
            Assert.Equal(child, fixture.Process.ProcessId);
        }
        finally
        {
            await fixture.DisposeAsync();
            Assert.Throws<ArgumentException>(() => System.Diagnostics.Process.GetProcessById(child));
        }
    }

    private static async Task AssertRecordedTurnAsync(RelateMemoryIndex memory)
    {
        var source = Assert.Single(await memory.SearchAsync("checkpoint")).Source;
        Assert.Equal("turn-10-47", source.InteractionId);
        Assert.Equal(Words, source.Text);
        Assert.Equal("you", source.Author);
        Assert.Equal("chat-3", source.Session);
        Assert.Equal("checkpoint-lab", source.Workspace);
        Assert.Equal("checkpoint-story:0015", source.SourceId);
        Assert.Equal(15, source.Sequence);
        Assert.Equal(Observed.Inferred, source.How); // authored source; controlled vectors prove no semantic quality
    }

    private static async Task<LedgerSnapshot> SnapshotAsync(TestStore fixture)
    {
        var heads = await fixture.Store.ListDecisionsAsync(null, default);
        Assert.Equal(new[] { "import.checkpoint", "summary.format" }, heads.Select(head => head.Key));
        Assert.Equal("checkpoint-r2", heads[0].Head.Id);
        Assert.Equal(Words, heads[0].Head.Text);
        Assert.Equal("summary-format-r1", heads[1].Head.Id);
        Assert.Equal("Export a summary of the imported rows.", heads[1].Head.Text);

        var stale = await fixture.Store.FindStaleAsync("import.checkpoint", default);
        var holder = Assert.Single(stale);
        Assert.Equal("chat-1", holder.Session);
        Assert.Equal("Implementer", holder.Role);
        Assert.Equal("checkpoint-r1", holder.Holds);
        Assert.Equal("ctx-import-01", holder.Packet);
        Assert.Equal(new[] { "ImportBatch.cs@1" }, holder.Produced);
        Assert.Equal(new[] { false }, holder.Checks);

        var trace = await fixture.Store.TraceAsync("r2-17-before", default);
        Assert.Equal(new Provenance(true, "ImportBatch.cs@2", "chat-4", "ctx-import-02", "checkpoint-r2",
            "you", Words, "chat-3", "r1-17-before"), Assert.Single(trace));
        var recipients = await fixture.Store.FindRecipientsAsync("checkpoint-r2", default);
        Assert.Equal(new RevisionRecipient("chat-4", "ctx-import-02", "checkpoint-r2", "ImportBatch.cs@2"), Assert.Single(recipients));

        var records = new List<RecordedEvent>();
        long after = 0;
        while (true)
        {
            var page = await fixture.Store.ReadEventsAsync(after, 7, default);
            records.AddRange(page.Items);
            if (page.NextAfterSeq is not { } next) break;
            Assert.True(next > after);
            after = next;
        }
        Assert.Equal(21, records.Count);
        Assert.All(records, record => Assert.Equal(ProjectionDisposition.Applied, record.Metadata.Projection));

        await using var session = fixture.Driver.AsyncSession();
        var stored = await (await session.RunAsync(
            "MATCH (e:SceneEvent {workspace:$workspace}) RETURN e.json AS json ORDER BY e.seq",
            new { workspace = "checkpoint-lab" })).ToListAsync();
        Assert.Equal(21, stored.Count);
        return new(records.ToArray(), JsonSerializer.SerializeToUtf8Bytes(records),
            JsonSerializer.SerializeToUtf8Bytes(stored.Select(row => row["json"].As<string>()).ToArray()),
            JsonSerializer.SerializeToUtf8Bytes(heads), JsonSerializer.SerializeToUtf8Bytes(stale),
            JsonSerializer.SerializeToUtf8Bytes(trace), JsonSerializer.SerializeToUtf8Bytes(recipients));
    }

    private static void AssertUnchanged(LedgerSnapshot baseline, LedgerSnapshot current)
    {
        Assert.Equal(baseline.RecordBytes, current.RecordBytes);
        Assert.Equal(baseline.StoredCanonicalBytes, current.StoredCanonicalBytes);
        Assert.Equal(baseline.HeadBytes, current.HeadBytes);
        Assert.Equal(baseline.StaleBytes, current.StaleBytes);
        Assert.Equal(baseline.TraceBytes, current.TraceBytes);
        Assert.Equal(baseline.RecipientBytes, current.RecipientBytes);
    }

    private sealed record LedgerSnapshot(RecordedEvent[] Records, byte[] RecordBytes, byte[] StoredCanonicalBytes,
        byte[] HeadBytes, byte[] StaleBytes, byte[] TraceBytes, byte[] RecipientBytes);

    private sealed class ControlledEmbeddings : IEmbeddingGenerator<string, Embedding<float>>
    {
        internal int Calls;
        internal bool Disposed;
        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values,
            EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Calls++;
            float[] vector = [1f, .. new float[15]];
            return Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(values.Select(_ =>
                new Embedding<float>(vector) { ModelId = "coexistence-fixture" })));
        }
        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() => Disposed = true;
    }
}
