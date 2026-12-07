using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

/// <summary>
/// What an agent wrote while it worked (docs/contract-decisions-interim-words.md) is kept as an Interaction the session SAID, with
/// its exact words and interim: true, written by fixed statements with parameters, linked from its event, and replayed the same.
/// </summary>
public sealed class InterimWordsStoreTests
{
    private static readonly Guid Turn = Guid.Parse("1a2b3c4d-0000-0000-0000-00000000abcd");
    private const string Session = "live-1";

    private static SceneEvent Event(SceneKind kind, object payload, string source, string? session = Session, DateTimeOffset? at = null) =>
        new(0, source, at ?? DateTimeOffset.UtcNow, "checkpoint-lab", session, HarnessId.Copilot, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));

    private static SceneEvent Words(long ordinal, string text, string? session = Session)
    {
        var at = DateTimeOffset.UtcNow;
        var id = InterimWordsEvent.Identity(Turn, ordinal, 0);
        return Event(SceneKind.InterimWordsObserved, new { Interaction = new { id, author = "copilot", text, at } }, id, session, at);
    }

    private static Task<RecordedEvent> Record(TestStore fixture, SceneEvent e, EventCapabilities capabilities) =>
        fixture.Store.RecordAsync(e, new(e.Workspace, e.Session, e.Harness, "recorder", Observed.Observed, capabilities), default);

    /// <summary>The words the session said, in ledger order, through the event that recorded each.</summary>
    private static async Task<string[]> Said(IDriver driver)
    {
        var (rows, _, _) = await driver.ExecutableQuery("""
            MATCH (e:SceneEvent)-[:RECORDS]->(i:Interaction)<-[:SAID]-(s:Session {id:$session})
            RETURN i.text AS text, i.author AS author, i.interim AS interim, i.id = e.sourceId AS own ORDER BY e.seq
            """).WithParameters(new { session = Session }).ExecuteAsync();
        return rows.Select(row => $"{row["author"].As<string>()} {row["interim"].As<bool>()} {row["own"].As<bool>()} {row["text"].As<string>()}").ToArray();
    }

    [Fact]
    public async Task WordsWhileWorkingAreSaidByTheirSessionLinkedFromTheirEventAndReplayedTheSame()
    {
        await using var live = await TestStore.StartAsync(bootstrap: true);
        await Record(live, Event(SceneKind.SessionStarted, new { Task = new { id = "resume-import" } }, "start"), EventCapabilities.Lifecycle);
        const string first = "  I'll read the rule first 🔎\r\n";
        var said = await Record(live, Words(2, first), EventCapabilities.Words);
        var next = await Record(live, Words(4, "Now the importer."), EventCapabilities.Words);
        Assert.Equal(ProjectionDisposition.Applied, said.Metadata.Projection);
        Assert.Equal(ProjectionDisposition.Applied, next.Metadata.Projection);
        Assert.Equal(ExportStatus.NotApplicable, said.Metadata.Export);
        string[] expected = ["copilot True True " + first, "copilot True True Now the importer."];
        Assert.Equal(expected, await Said(live.Driver));

        // The same identity again returns the first receipt and writes nothing.
        var again = await Record(live, said.Event with { Seq = 0 }, EventCapabilities.Words);
        Assert.Equal(said.Receipt, again.Receipt);
        Assert.Equal(expected, await Said(live.Driver));

        // Without the words authority the observation stays raw: nothing is said.
        var unauthorized = await Record(live, Words(6, "Not admitted."), EventCapabilities.Lifecycle);
        Assert.Equal(ProjectionDisposition.RawOnly, unauthorized.Metadata.Projection);
        // Words of a session the ledger does not hold are refused.
        Assert.Equal(MindStoreError.NotFound, (await Assert.ThrowsAsync<MindStoreException>(() =>
            Record(live, Words(8, "Nobody's.", "live-unknown"), EventCapabilities.Words))).Error);
        Assert.Equal(expected, await Said(live.Driver));
        // They are not a rule's words: no revision derives from them, and the shared mind exports none.
        var (derived, _, _) = await live.Driver.ExecutableQuery("MATCH (:Revision)-[:DERIVED_FROM]->(i:Interaction {interim:true}) RETURN count(i) AS count").ExecuteAsync();
        Assert.Equal(0, derived.Single()["count"].As<long>());

        // A replay of the recorded events into an empty store says the same, once.
        var events = (await live.Store.ReadEventsAsync(0, 100, default)).Items;
        await using var replay = await TestStore.StartAsync(replay: true, bootstrap: true);
        foreach (var _ in new[] { 1, 2 })
            foreach (var row in events)
                await replay.Store.RecordAsync(row.Event, new(row.Event.Workspace, row.Event.Session, row.Event.Harness, "trusted-replay",
                    row.Event.How, row.Metadata.Projection == ProjectionDisposition.Applied ? EventCapabilities.All : EventCapabilities.None), default);
        Assert.Equal(expected, await Said(replay.Driver));
    }
}
