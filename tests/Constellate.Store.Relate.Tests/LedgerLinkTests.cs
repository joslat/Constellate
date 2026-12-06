using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

/// <summary>The relationships that join proposals, approvals and the event log to the story graph.</summary>
public sealed class LedgerLinkTests
{
    private static readonly string[] LinkTypes = ["HAS_PROPOSAL", "PROPOSES", "MADE_BY", "APPROVES", "ANSWERS", "RECORDS"];
    private static readonly SessionRef Live = new("checkpoint-lab", "live-1");

    private static SceneEvent Event(SceneKind kind, object payload, string? session = "live-1", string? source = null, DateTimeOffset? at = null) =>
        new(0, source ?? Guid.NewGuid().ToString("N"), at ?? DateTimeOffset.UtcNow, "checkpoint-lab", session,
            HarnessId.Copilot, kind, Observed.Reported, JsonSerializer.SerializeToElement(payload));
    private static EventContext Context(SceneEvent e, EventCapabilities capabilities = EventCapabilities.Lifecycle, string owner = "recorder") =>
        new(e.Workspace, e.Session, e.Harness, owner, Observed.Observed, capabilities);
    private static async Task<RecordedEvent> Record(TestStore fixture, SceneEvent e, EventCapabilities capabilities = EventCapabilities.Lifecycle, string owner = "recorder") =>
        await fixture.Store.RecordAsync(e, Context(e, capabilities, owner), default);
    private static Task<RecordedEvent> StartSession(TestStore fixture) =>
        Record(fixture, Event(SceneKind.SessionStarted, new { Task = new { id = "resume-import" } }));

    private static string Name(INode node) => node.Labels.Single() switch
    {
        "SceneEvent" => "event " + node["seq"].As<long>(),
        "LedgerProposal" => "proposal " + node["revision"].As<string>(),
        "LedgerApproval" => "approval " + node["candidate"].As<string>() + " by " + node["interaction"].As<string>(),
        "Decision" => "rule " + node["key"].As<string>(),
        var label => label + " " + node["id"].As<string>()
    };

    /// <summary>Every link of the new types, as "from -TYPE-> to", sorted.</summary>
    private static async Task<string[]> Links(IDriver driver)
    {
        var (rows, _, _) = await driver.ExecutableQuery("MATCH (a)-[r]->(b) WHERE type(r) IN $types RETURN a, type(r) AS type, b")
            .WithParameters(new { types = LinkTypes }).ExecuteAsync();
        return rows.Select(row => $"{Name(row["a"].As<INode>())} -{row["type"].As<string>()}-> {Name(row["b"].As<INode>())}")
            .Order(StringComparer.Ordinal).ToArray();
    }

    private static async Task<string[]> Ids(IDriver driver, string query, object parameters)
    {
        var (rows, _, _) = await driver.ExecutableQuery(query).WithParameters(parameters).ExecuteAsync();
        return rows.Select(row => row["id"].As<string>()).Order(StringComparer.Ordinal).ToArray();
    }

    [Fact]
    public async Task ProposalAndApprovalJoinTheGraphOnceAndARetryAddsNothing()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await StartSession(fixture);
        var assumed = await fixture.Store.ProposeRevisionAsync(Live, "rule", "Assumed words", [], default);
        await fixture.Store.ReadDecisionAsync(Live, "rule", default);
        await StoreBehaviorTests.RegisterEvidence(fixture);
        var pending = await fixture.Store.ProposeRevisionAsync(Live, "rule", "Proposed words", [new("test-check")], default);

        var links = await Links(fixture.Driver);
        foreach (var candidate in new[] { assumed.Id, pending.Id })
        {
            Assert.Contains($"rule rule -HAS_PROPOSAL-> proposal {candidate}", links);
            Assert.Contains($"proposal {candidate} -PROPOSES-> Revision {candidate}", links);
            Assert.Contains($"proposal {candidate} -MADE_BY-> Session live-1", links);
        }
        Assert.DoesNotContain(links, link => link.Contains("APPROVES", StringComparison.Ordinal) || link.Contains("ANSWERS", StringComparison.Ordinal));

        // A candidate against an existing head is not in the head's history: the proposal is the path from its rule.
        const string history = "MATCH (:Decision {key:$key})-[:HEAD]->(:Revision)-[:SUPERSEDES*0..]->(r:Revision) RETURN r.id AS id";
        const string proposed = "MATCH (:Decision {key:$key})-[:HAS_PROPOSAL]->(:LedgerProposal)-[:PROPOSES]->(r:Revision) RETURN r.id AS id";
        Assert.Equal([assumed.Id], await Ids(fixture.Driver, history, new { key = "rule" }));
        Assert.Equal(new[] { assumed.Id, pending.Id }.Order(StringComparer.Ordinal), await Ids(fixture.Driver, proposed, new { key = "rule" }));

        // The pending candidate was never the head and never issued: it is approved under its own id.
        var approved = await StoreBehaviorTests.Approve(fixture, pending.Id, "words-1", "The owner's sentence.");
        Assert.Equal(pending.Id, approved.Id);
        var after = await Links(fixture.Driver);
        Assert.Contains($"approval {pending.Id} by words-1 -APPROVES-> Revision {approved.Id}", after);
        Assert.Contains($"approval {pending.Id} by words-1 -ANSWERS-> proposal {pending.Id}", after);
        Assert.Single(after, link => link.Contains("-APPROVES->", StringComparison.Ordinal));
        Assert.Single(after, link => link.Contains("-ANSWERS->", StringComparison.Ordinal));

        var retry = await fixture.Store.ApproveRevisionAsync(pending.Id, new("words-1"), default);
        Assert.Equal(approved, retry);
        Assert.Equal(after, await Links(fixture.Driver));
    }

    [Fact]
    public async Task ApprovingAnIssuedAssumptionLinksTheFreshRevisionAndTheProposalItAnswered()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await StartSession(fixture);
        var assumed = await fixture.Store.ProposeRevisionAsync(Live, "rule", "Assumed words", [], default);
        await fixture.Store.ReadDecisionAsync(Live, "rule", default);
        var approved = await StoreBehaviorTests.Approve(fixture, assumed.Id, "words-1", "The owner's sentence.");
        Assert.NotEqual(assumed.Id, approved.Id);
        var links = await Links(fixture.Driver);
        Assert.Contains($"approval {assumed.Id} by words-1 -APPROVES-> Revision {approved.Id}", links);
        Assert.Contains($"approval {assumed.Id} by words-1 -ANSWERS-> proposal {assumed.Id}", links);
        Assert.Contains($"proposal {assumed.Id} -PROPOSES-> Revision {assumed.Id}", links);
        Assert.DoesNotContain(links, link => link.EndsWith($"-PROPOSES-> Revision {approved.Id}", StringComparison.Ordinal));
    }

    [Fact]
    public async Task EachAppliedEventRecordsTheOneNodeItWroteAndReplayWritesTheSameLinks()
    {
        await using var live = await TestStore.StartAsync(bootstrap: true);
        var started = await StartSession(live);
        var assumed = await live.Store.ProposeRevisionAsync(Live, "rule", "Assumed words", [], default);
        var packet = await live.Store.ReadDecisionAsync(Live, "rule", default);
        await StoreBehaviorTests.RegisterEvidence(live);
        var approved = await StoreBehaviorTests.Approve(live, assumed.Id, "words-1", "The owner's sentence.");
        var ended = await Record(live, Event(SceneKind.SessionEnded, new { }));

        var events = (await live.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.All(events, item => Assert.Equal(ProjectionDisposition.Applied, item.Metadata.Projection));
        long Seq(SceneKind kind) => Assert.Single(events, item => item.Event.Kind == kind).Event.Seq;
        var expected = new[]
        {
            $"event {started.Event.Seq} -RECORDS-> Session live-1",
            $"event {Seq(SceneKind.InputNeeded)} -RECORDS-> proposal {assumed.Id}",
            $"event {Seq(SceneKind.ToolReturned)} -RECORDS-> Packet {packet.Id}",
            $"event {Seq(SceneKind.FileWritten)} -RECORDS-> Artifact test-artifact",
            $"event {Seq(SceneKind.CheckRecorded)} -RECORDS-> Check test-check",
            $"event {Seq(SceneKind.TurnEnded)} -RECORDS-> Interaction words-1",
            $"event {Seq(SceneKind.InputAnswered)} -RECORDS-> approval {assumed.Id} by words-1",
            $"event {ended.Event.Seq} -RECORDS-> Session live-1"
        }.Order(StringComparer.Ordinal).ToArray();
        var links = await Links(live.Driver);
        Assert.Equal(expected, links.Where(link => link.Contains("-RECORDS->", StringComparison.Ordinal)));
        Assert.Equal(events.Count, expected.Length);
        Assert.NotEqual(assumed.Id, approved.Id);

        // The same identity again returns the first receipt and writes nothing.
        var again = await live.Store.RecordAsync(started.Event with { Seq = 0 }, Context(started.Event), default);
        Assert.Equal(started.Receipt, again.Receipt);
        Assert.Equal(links, await Links(live.Driver));

        // A replay of the recorded events into an empty store writes the same links, once each.
        await using var replay = await TestStore.StartAsync(replay: true, bootstrap: true);
        foreach (var row in events)
            await replay.Store.RecordAsync(row.Event, new(row.Event.Workspace, row.Event.Session, row.Event.Harness, "trusted-replay", row.Event.How, EventCapabilities.All), default);
        Assert.Equal(links, await Links(replay.Driver));
        foreach (var row in events)
            await replay.Store.RecordAsync(row.Event, new(row.Event.Workspace, row.Event.Session, row.Event.Harness, "trusted-replay", row.Event.How, EventCapabilities.All), default);
        Assert.Equal(links, await Links(replay.Driver));
    }

    [Fact]
    public async Task AnEventThatNamesNoSingleWrittenNodeStaysUnlinkedAndIsStillInTheLog()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await StartSession(fixture);
        await StoreBehaviorTests.RegisterEvidence(fixture);
        var before = await Links(fixture.Driver);

        // Raw-only: the source has no authority for the effect. The session it names exists and is not linked.
        var unauthorized = await Record(fixture, Event(SceneKind.SessionEnded, new { }), EventCapabilities.None);
        // Raw-only: an agent's own report of a delivery. The packet it names does not exist and is not invented.
        var reported = await Record(fixture, Event(SceneKind.ToolReturned, new
        {
            tool = "read_decision", key = "rule", Packet = new { id = "packet-nobody-issued" }, Revision = new { id = "revision-nobody-wrote" }, basis = "tool returned"
        }), EventCapabilities.None, "agent");
        // Applied, and it names two nodes: no single target, so no link.
        var two = await Record(fixture, Event(SceneKind.FileWritten, new
        {
            Artifact = new[] { new { id = "two-a", path = "a.cs", digest = "digest-a" }, new { id = "two-b", path = "b.cs", digest = "digest-b" } }
        }), EventCapabilities.Files);

        Assert.Equal(ProjectionDisposition.RawOnly, unauthorized.Metadata.Projection);
        Assert.Equal(ProjectionDisposition.RawOnly, reported.Metadata.Projection);
        Assert.Equal(ProjectionDisposition.Applied, two.Metadata.Projection);
        Assert.Equal(before, await Links(fixture.Driver));
        var (packets, _, _) = await fixture.Driver.ExecutableQuery("MATCH (p:Packet) RETURN p.id AS id").ExecuteAsync();
        Assert.Empty(packets);

        var (unlinked, _, _) = await fixture.Driver.ExecutableQuery("MATCH (e:SceneEvent) WHERE NOT EXISTS { (e)-[:RECORDS]->() } RETURN e.seq AS seq ORDER BY seq").ExecuteAsync();
        Assert.Equal(new[] { unauthorized.Event.Seq, reported.Event.Seq, two.Event.Seq }, unlinked.Select(row => row["seq"].As<long>()));
        var log = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Select(item => item.Event.Seq).ToArray();
        Assert.Contains(unauthorized.Event.Seq, log); Assert.Contains(reported.Event.Seq, log); Assert.Contains(two.Event.Seq, log);
    }

    [Fact]
    public async Task AStoreWrittenBeforeTheLinksOpensAndApprovesWithoutAnUpgrade()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await StartSession(fixture);
        var assumed = await fixture.Store.ProposeRevisionAsync(Live, "rule", "Assumed words", [], default);
        await StoreBehaviorTests.RegisterEvidence(fixture);
        var pending = await fixture.Store.ProposeRevisionAsync(Live, "rule", "Proposed words", [new("test-check")], default);

        // The earlier version wrote these nodes with their ids and no relationship. Put the store in that shape.
        await fixture.Driver.ExecutableQuery("MATCH ()-[r]->() WHERE type(r) IN $types DELETE r").WithParameters(new { types = LinkTypes }).ExecuteAsync();
        Assert.Empty(await Links(fixture.Driver));
        var (version, _, _) = await fixture.Driver.ExecutableQuery("MATCH (s:ConstellateSchema {id:'constellate-ledger'}) RETURN s.version AS version").ExecuteAsync();
        Assert.Equal(2, Assert.Single(version)["version"].As<long>());

        // Opening again changes nothing: there is no upgrade, and the schema version stays 2.
        await using var reopened = await RelateMindStore.OpenAsync(fixture.Driver, new("checkpoint-lab",
            Bootstrap: new("Checkpoint Lab", [new("resume-import", "Recover rows")], [new(HarnessId.Copilot, "GitHub Copilot")])));
        Assert.Empty(await Links(fixture.Driver));
        Assert.Equal(assumed.Id, Assert.Single(await reopened.ListDecisionsAsync(null, default)).Head.Id);

        // The older, unlinked proposal can still be approved, and the new approval is linked to it.
        var at = DateTimeOffset.UtcNow;
        var words = Event(SceneKind.TurnEnded, new { Interaction = new { id = "words-1", author = "you", text = "The owner's sentence.", at } }, null, "host:words:words-1", at);
        await reopened.RecordAsync(words, Context(words, EventCapabilities.Words | EventCapabilities.ComposerWords | EventCapabilities.HostIdentity, "composer"), default);
        var approved = await reopened.ApproveRevisionAsync(pending.Id, new("words-1"), default);
        Assert.Equal("The owner's sentence.", approved.Text);
        var links = await Links(fixture.Driver);
        Assert.Contains($"approval {pending.Id} by words-1 -APPROVES-> Revision {approved.Id}", links);
        Assert.Contains($"approval {pending.Id} by words-1 -ANSWERS-> proposal {pending.Id}", links);
        Assert.DoesNotContain(links, link => link.Contains("-HAS_PROPOSAL->", StringComparison.Ordinal) || link.Contains("-PROPOSES->", StringComparison.Ordinal));
        Assert.Equal(2, links.Count(link => link.Contains("-RECORDS->", StringComparison.Ordinal)));
    }
}
