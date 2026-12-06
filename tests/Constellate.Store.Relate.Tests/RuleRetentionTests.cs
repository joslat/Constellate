using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class RuleRetentionTests
{
    [Fact]
    public async Task RetentionTargetsTheRuleLineageAndRetryDoesNotReapplyAnOlderPin()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var ct = CancellationToken.None;
        const string workspace = "checkpoint-lab";
        const string session = "live-1";
        var start = new SceneEvent(0, "controlled-start", DateTimeOffset.UtcNow, workspace, session, HarnessId.Copilot,
            SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { }));
        await fixture.Store.RecordAsync(start, new(workspace, session, HarnessId.Copilot, "controlled-source",
            Observed.Observed, EventCapabilities.Lifecycle), ct);
        var who = new SessionRef(workspace, session);
        var head = await fixture.Store.ProposeRevisionAsync(who, "rule", "Controlled working assumption.", [], ct);
        await StoreBehaviorTests.RegisterEvidence(fixture);
        var proposal = await fixture.Store.ProposeRevisionAsync(who, "rule", "Controlled pending proposal.", [new("test-check")], ct);
        var authority = new EventContext(workspace, null, HarnessId.None, RuleRetentionEvent.Owner, Observed.Observed,
            EventCapabilities.RuleRetention | EventCapabilities.HostIdentity);

        var rejected = await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(Change(proposal.Id, true), authority, ct));
        Assert.Equal(MindStoreError.NotFound, rejected.Error);
        var raw = await fixture.Store.RecordAsync(Change(head.Id, true), authority with { SourceOwner = "controlled-other-host" }, ct);
        Assert.Equal(ProjectionDisposition.RawOnly, raw.Metadata.Projection);
        Assert.False(await Pinned());

        var pin = Change(head.Id, true);
        var saved = await fixture.Store.RecordAsync(pin, authority, ct);
        Assert.Equal((ProjectionDisposition.Applied, ExportStatus.NotApplicable), (saved.Metadata.Projection, saved.Metadata.Export));
        Assert.True(await Pinned());
        var newer = await StoreBehaviorTests.Approve(fixture, proposal.Id, "retention-test-approval", "Controlled approved revision.");
        var removed = await fixture.Store.RecordAsync(Change(head.Id, false), authority, ct);
        Assert.True(removed.Event.Seq > saved.Event.Seq);
        Assert.Equal(saved.Receipt, (await fixture.Store.RecordAsync(pin, authority, ct)).Receipt);
        Assert.False(await Pinned());
        Assert.Equal(newer.Id, Assert.Single(await fixture.Store.ListDecisionsAsync(null, ct)).Head.Id);
        // Each applied change records the revision it pinned or released; the raw-only one from another owner records nothing.
        var (recorded, _, _) = await fixture.Driver.ExecutableQuery("MATCH (e:SceneEvent)-[:RECORDS]->(r:Revision {id:$revision}) RETURN e.seq AS seq ORDER BY seq")
            .WithParameters(new { revision = head.Id }).ExecuteAsync();
        Assert.Equal(new[] { saved.Event.Seq, removed.Event.Seq }, recorded.Select(row => row["seq"].As<long>()));

        async Task<bool> Pinned()
        {
            var (rows, _, _) = await fixture.Driver.ExecutableQuery("MATCH (r:Revision {id:$revision}) RETURN coalesce(r.pinned,false) AS pinned")
                .WithParameters(new { revision = head.Id }).ExecuteAsync();
            return Assert.Single(rows)["pinned"].As<bool>();
        }

        static SceneEvent Change(string revision, bool pinned) => new(0, RuleRetentionEvent.SourcePrefix + Guid.NewGuid().ToString("N"),
            DateTimeOffset.UtcNow, workspace, null, HarnessId.None, SceneKind.RuleRetentionChanged, Observed.Observed,
            JsonSerializer.SerializeToElement(new { ruleRetentionProtocol = RuleRetentionEvent.Protocol, Revision = new { id = revision }, pinned }));
    }
}
