using Neo4j.Driver;
using Constellate.Contracts;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    /// <summary>Retry publication of an already applied approval without appending another action.</summary>
    public async Task<RecordedEvent> RetryRetractionPublicationAsync(Guid id, CancellationToken ct)
    {
        if (options.Replay || sharedMind is null || options.MindDirectory is null || options.RelateBinaryPath is null)
            throw Error(MindStoreError.Forbidden, "A bound shared-mind publication source is required.");
        var source = RuleRetractionEvent.Source(id, RuleRetractionEvent.Approve);
        var recorded = await ReadRecordedAsync(source, ct);
        if (recorded is null || recorded.Event.Kind != SceneKind.RuleRetractionChanged ||
            recorded.Metadata is not { Projection: ProjectionDisposition.Applied, Export: not ExportStatus.NotApplicable } ||
            Text(recorded.Event.Payload, "action") != RuleRetractionEvent.Approve)
            throw Error(MindStoreError.NotFound, "The original retraction approval is unavailable.");
        var bound = await ReadAsync("""
            MATCH (e:SceneEvent {workspace:$workspace,sourceId:$source,exportSource:$binding}) RETURN e.sourceId AS id
            """, new { workspace = options.Workspace, source, binding = sharedMind.Identity.SourceId }, ct);
        if (bound.Count != 1)
            throw Error(MindStoreError.Forbidden, "The original approval belongs to a different shared mind.");
        if (recorded.Metadata.Export is ExportStatus.Pending or ExportStatus.Conflict)
            await TryExportAsync(recorded, ct);
        return (await ReadRecordedAsync(source, ct))!;
    }

    private async Task<bool> ProjectRuleRetractionAsync(IAsyncQueryRunner tx, SceneEvent item, CancellationToken ct)
    {
        var action = Text(item.Payload, "action");
        var id = Text(item.Payload.GetProperty("Retraction"), "id");
        if (action == RuleRetractionEvent.Activate)
        {
            await ActivateRuleProjectionAsync(tx, id, item.At);
            return true;
        }

        SourceData? source = null;
        if (!options.Replay)
        {
            if (sharedMind is null || options.MindDirectory is null || options.RelateBinaryPath is null)
                throw Error(MindStoreError.Forbidden, "A bound shared-mind publication source is required for retraction.");
            await sharedMind.ValidateAsync(ct);
            source = await BoundPublicationSourceAsync(tx);
        }

        var retraction = Guid.ParseExact(id, "D");
        if (source?.Published.Retractions?.Any(claim => claim.Id == retraction) == true ||
            source?.Observed.Retractions?.Any(claim => claim.Id == retraction) == true)
            throw Error(MindStoreError.Conflict, "The proposal identity is already in the shared mind.");
        var workspace = options.Workspace;
        if (action == RuleRetractionEvent.Propose)
        {
            var revision = Text(item.Payload.GetProperty("Revision"), "id");
            await RequireSharedRetractionRevisionAsync(tx, source, revision);
            await RequireUnapprovedRetractionRevisionAsync(tx, revision);
            await Run(tx, """
                CREATE (r:RuleRetraction {id:$id,workspace:$workspace,revision:$revision,reason:$reason,proposedAt:datetime($at)})
                SET r.source=$source
                """, new { id, workspace, revision, reason = Text(item.Payload, "reason"), at = item.At.ToString("O"), source = source?.Identity.SourceId });
            return true;
        }

        var proposals = await Rows(tx, """
            MATCH (r:RuleRetraction {id:$id,workspace:$workspace}) RETURN r.revision AS revision,r.approvedAt AS approved,r.source AS source
            """, new { id, workspace });
        if (proposals.Count != 1) throw Error(MindStoreError.NotFound, "The original retraction proposal is unavailable.");
        var proposal = proposals[0];
        if (proposal["approved"] is not null) throw Conflict();
        if (!options.Replay && proposal["source"].As<string?>() != source?.Identity.SourceId)
            throw Error(MindStoreError.Forbidden, "The original retraction proposal belongs to a different shared mind.");
        var target = proposal["revision"].As<string>();
        await RequireSharedRetractionRevisionAsync(tx, source, target);
        await RequireUnapprovedRetractionRevisionAsync(tx, target);
        var destination = options.Replay ? null : await sharedMind!.ReadReviewTargetAsync(ct);
        var originalBase = destination is null ? null : await sharedMind!.ReadRetractionBaseAsync(ct);
        if (destination is not null && originalBase is not null)
            await sharedMind!.ConfirmRetractionHeadAsync(destination, originalBase, ct);
        await Run(tx, """
            MATCH (r:RuleRetraction {id:$id,workspace:$workspace})
            SET r.approvedAt=datetime($at),r.reviewRepository=$repository,r.reviewBranch=$branch,r.reviewBase=$originalBase
            """, new { id, workspace, at = item.At.ToString("O"), repository = destination?.Repository, branch = destination?.Branch, originalBase });
        return true;
    }

    private async Task RequireSharedRetractionRevisionAsync(IAsyncQueryRunner tx, SourceData? source, string revision)
    {
        await WorkspaceRuleTextAsync(tx, revision);
        if (source is not null && !source.Published.Revisions.Any(item => item.Id == revision))
            throw Error(MindStoreError.NotFound, "The revision is absent from the published shared mind.");
    }

    private async Task RequireUnapprovedRetractionRevisionAsync(IAsyncQueryRunner tx, string revision)
    {
        var approved = await Rows(tx, """
            MATCH (r:RuleRetraction {workspace:$workspace,revision:$revision})
            WHERE r.approvedAt IS NOT NULL RETURN r.id AS id LIMIT 1
            """, new { workspace = options.Workspace, revision });
        if (approved.Count != 0) throw Error(MindStoreError.Conflict, "A retraction has already been approved for this revision.");
    }
}
