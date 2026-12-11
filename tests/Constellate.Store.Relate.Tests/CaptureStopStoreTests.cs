using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

/// <summary>
/// That a session's file recording stopped (issue 2; docs/contract-decisions-capture-stop.md) is kept as its own event, in order,
/// linked to the session that said it, and replayed the same. It writes no other node: it is not a file, a rule or a check.
/// </summary>
public sealed class CaptureStopStoreTests
{
    private const string Session = "live-1";
    private static readonly WorkspaceBootstrap Claude = new("Checkpoint Lab", [new("resume-import", "Recover rows")], [new(HarnessId.ClaudeCode, "Claude Code")]);

    private static SceneEvent Event(SceneKind kind, object payload, string source, string? session = Session, DateTimeOffset? at = null) =>
        new(0, source, at ?? DateTimeOffset.UtcNow, "checkpoint-lab", session, HarnessId.ClaudeCode, kind, Observed.Observed,
            JsonSerializer.SerializeToElement(payload));

    private static SceneEvent Stop(string run, string? session = Session) => Event(SceneKind.FileCaptureStopped,
        new { Capture = new { stage = "validate", timedOut = false, exception = "InvalidDataException", phase = "pre", tool = "Write", ordinal = 17 } },
        FileCaptureStopEvent.Identity(run), session);

    private static Task<RecordedEvent> Record(TestStore fixture, SceneEvent e, EventCapabilities capabilities) =>
        fixture.Store.RecordAsync(e, new(e.Workspace, e.Session, e.Harness, "recorder", Observed.Observed, capabilities), default);

    /// <summary>Each stop the session said, in ledger order, through the link from its event.</summary>
    private static async Task<string[]> Stops(IDriver driver)
    {
        var (rows, _, _) = await driver.ExecutableQuery("""
            MATCH (e:SceneEvent)-[:RECORDS]->(s:Session {id:$session})
            RETURN e.sourceId AS source ORDER BY e.seq
            """).WithParameters(new { session = Session }).ExecuteAsync();
        return rows.Select(row => row["source"].As<string>()).Where(FileCaptureStopEvent.IsIdentity).ToArray();
    }

    [Fact]
    public async Task AStopIsSaidByItsSessionLinkedFromItsEventKeptOnceAndReplayedTheSame()
    {
        await using var live = await TestStore.StartAsync(bootstrap: true, bootstrapMetadata: Claude);
        await Record(live, Event(SceneKind.SessionStarted, new { Task = new { id = "resume-import" } }, "start"), EventCapabilities.Lifecycle);
        var nodes = await Count(live.Driver);
        var first = await Record(live, Stop("standard-cli-one"), EventCapabilities.Files);
        var second = await Record(live, Stop("standard-cli-two"), EventCapabilities.Files);
        Assert.Equal(ProjectionDisposition.Applied, first.Metadata.Projection);
        Assert.Equal(ProjectionDisposition.Applied, second.Metadata.Projection);
        string[] expected = [FileCaptureStopEvent.Identity("standard-cli-one"), FileCaptureStopEvent.Identity("standard-cli-two")];
        Assert.Equal(expected, await Stops(live.Driver));
        // Only the two events were added: no file, rule or check.
        Assert.Equal(nodes + 2, await Count(live.Driver));

        // The same identity again returns the first receipt and writes nothing.
        var again = await Record(live, first.Event with { Seq = 0 }, EventCapabilities.Files);
        Assert.Equal(first.Receipt, again.Receipt);
        Assert.Equal(expected, await Stops(live.Driver));

        // Without the file authority the observation stays raw and unlinked; a session the ledger does not hold is refused.
        var unauthorized = await Record(live, Stop("standard-cli-three"), EventCapabilities.Lifecycle);
        Assert.Equal(ProjectionDisposition.RawOnly, unauthorized.Metadata.Projection);
        Assert.Equal(MindStoreError.NotFound, (await Assert.ThrowsAsync<MindStoreException>(() =>
            Record(live, Stop("standard-cli-four", "live-unknown"), EventCapabilities.Files))).Error);
        Assert.Equal(expected, await Stops(live.Driver));

        // A replay of the recorded events into an empty store says the same, once.
        var events = (await live.Store.ReadEventsAsync(0, 100, default)).Items;
        await using var replay = await TestStore.StartAsync(replay: true, bootstrap: true, bootstrapMetadata: Claude);
        foreach (var _ in new[] { 1, 2 })
            foreach (var row in events)
                await replay.Store.RecordAsync(row.Event, new(row.Event.Workspace, row.Event.Session, row.Event.Harness, "trusted-replay",
                    row.Event.How, row.Metadata.Projection == ProjectionDisposition.Applied ? EventCapabilities.All : EventCapabilities.None), default);
        Assert.Equal(expected, await Stops(replay.Driver));
    }

    private static async Task<long> Count(IDriver driver)
    {
        var (rows, _, _) = await driver.ExecutableQuery("MATCH (n) RETURN count(n) AS count").ExecuteAsync();
        return rows.Single()["count"].As<long>();
    }
}
