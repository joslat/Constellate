using System.Collections;
using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class CheckpointStoryTests
{
    private static readonly string[] Labels =
    [
        "Workspace", "Task", "Harness", "Decision", "Revision",
        "Session", "Packet", "Artifact", "Check", "Interaction"
    ];

    [Fact]
    public async Task ReplayIntoEmptyStoreMatchesSeedGraphAndHeadlineQueries()
    {
        // Track A supplies two isolated empty real Relate stores, never a user's working store.
        await using var replayFixture = await TestStore.StartAsync(replay: true);
        await using var seedFixture = await TestStore.StartAsync();
        var replay = replayFixture.Driver;
        var baseline = seedFixture.Driver;
        Assert.NotEqual(replayFixture.Process.BoltAddress, seedFixture.Process.BoltAddress);
        var store = replayFixture.Store;
        Assert.Empty(await NodesAsync(replay));
        Assert.Empty(await NodesAsync(baseline));

        var seed = await File.ReadAllTextAsync(Data("seed.cypher"));
        foreach (var statement in seed.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            await baseline.ExecutableQuery(statement).ExecuteAsync();
        }

        long previousSeq = 0;
        foreach (var line in await File.ReadAllLinesAsync(Data("checkpoint-story.events.jsonl")))
        {
            Assert.False(string.IsNullOrWhiteSpace(line));
            var observed = SceneEventJson.Deserialize(line);
            Assert.True(observed.Seq > previousSeq);
            Assert.Equal("checkpoint-lab", observed.Workspace);
            previousSeq = observed.Seq;
            var context = new EventContext(observed.Workspace, observed.Session, observed.Harness,
                "checkpoint-fixture", Observed.Inferred, EventCapabilities.All);
            var recorded = await store.RecordAsync(observed, context, CancellationToken.None);
            Assert.Equal(observed.Seq, recorded.Event.Seq);
            Assert.Equal(observed.SourceId, recorded.Receipt.SourceId);
            Assert.Equal("committed", recorded.Receipt.State);
            Assert.Equal(ProjectionDisposition.Applied, recorded.Metadata.Projection);

            // The static seed defines the graph. The replay input defines each file observation's sequence.
            if (observed.Kind == SceneKind.FileWritten)
            {
                var artifacts = observed.Payload.GetProperty("Artifact");
                foreach (var artifact in artifacts.ValueKind == JsonValueKind.Array ? artifacts.EnumerateArray().ToArray() : [artifacts])
                {
                    await baseline.ExecutableQuery("MATCH (a:Artifact {id:$id}) SET a.observedSequence=$sequence")
                        .WithParameters(new { id = artifact.GetProperty("id").GetString(), sequence = observed.Seq })
                        .ExecuteAsync();
                }
            }
        }

        var expectedNodes = await NodesAsync(baseline);
        var expectedRelationships = await RelationshipsAsync(baseline);
        var actualNodes = await NodesAsync(replay);
        var actualRelationships = await RelationshipsAsync(replay);
        Assert.Equal(23, expectedNodes.Length);
        Assert.Equal(32, expectedRelationships.Length);
        Assert.Equal(23, actualNodes.Length);
        Assert.Equal(32, actualRelationships.Length);
        // Labels, property values, edge directions, endpoints and RECEIVED dates all compare.
        Assert.Equal(expectedNodes, actualNodes);
        Assert.Equal(expectedRelationships, actualRelationships);

        var stale = Assert.Single(await store.FindStaleAsync("import.checkpoint", CancellationToken.None));
        Assert.Equal("chat-1", stale.Session);
        Assert.Equal("Implementer", stale.Role);
        Assert.Equal("checkpoint-r1", stale.Holds);
        Assert.Equal("ctx-import-01", stale.Packet);
        Assert.Equal(new[] { "ImportBatch.cs@1" }, stale.Produced);
        Assert.Equal(new[] { false }, stale.Checks);
        Assert.Equal(
            new Provenance(true, "ImportBatch.cs@2", "chat-4", "ctx-import-02", "checkpoint-r2",
                "you", "The importer must save each row and its checkpoint together.", "chat-3", "r1-17-before"),
            Assert.Single(await store.TraceAsync("r2-17-before", CancellationToken.None)));

        // The seed query is the baseline; application recipients are read through the approved port.
        var received = await File.ReadAllTextAsync(Data("received.cypher"));
        var (expectedReceived, _, _) = await baseline.ExecutableQuery(received)
            .WithParameters(new { revision = "checkpoint-r2" }).ExecuteAsync();
        var actualReceived = await store.FindRecipientsAsync("checkpoint-r2", CancellationToken.None);
        Assert.Single(actualReceived);
        Assert.Equal(
            expectedReceived.Select(row => new RevisionRecipient(
                row["session"].As<string>(), row["packet"].As<string>(),
                row["revision"].As<string>(), row["artifact"].As<string>())).ToArray(),
            actualReceived.ToArray());
    }

    private static string Data(string name) => Path.Combine(AppContext.BaseDirectory, "Story", name);

    private static async Task<string[]> NodesAsync(IDriver driver)
    {
        var (rows, _, _) = await driver.ExecutableQuery(
            "MATCH (n) WHERE any(label IN labels(n) WHERE label IN $labels) RETURN n")
            .WithParameters(new { labels = Labels }).ExecuteAsync();
        return rows.Select(row => Node(row["n"].As<INode>())).Order(StringComparer.Ordinal).ToArray();
    }

    private static async Task<string[]> RelationshipsAsync(IDriver driver)
    {
        var (rows, _, _) = await driver.ExecutableQuery(
            "MATCH (a)-[r]->(b) WHERE any(label IN labels(a) WHERE label IN $labels) " +
            "AND any(label IN labels(b) WHERE label IN $labels) RETURN a, r, b")
            .WithParameters(new { labels = Labels }).ExecuteAsync();
        return rows.Select(row =>
        {
            var edge = row["r"].As<IRelationship>();
            return $"{Node(row["a"].As<INode>())}-[{edge.Type}:{Properties(edge.Properties)}]->{Node(row["b"].As<INode>())}";
        }).Order(StringComparer.Ordinal).ToArray();
    }

    private static string Node(INode node) =>
        $"{string.Join(',', node.Labels.Order(StringComparer.Ordinal))}:{Properties(node.Properties)}";

    private static string Properties(IReadOnlyDictionary<string, object> values) =>
        JsonSerializer.Serialize(values.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .ToDictionary(pair => pair.Key, pair => Normalize(pair.Value)));

    private static object? Normalize(object? value)
    {
        if (value is ZonedDateTime date) return date.ToString();
        if (value is string || value is null) return value;
        if (value is IEnumerable items) return items.Cast<object?>().Select(Normalize).ToArray();
        return value;
    }
}
