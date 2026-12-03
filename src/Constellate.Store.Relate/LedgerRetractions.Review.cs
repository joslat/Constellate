using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private sealed record RetractionReviewPlan(RetractionReviewTarget Target, string? OriginalBase, string Path, string Digest);

    public Task<RetractionReviewDestination> GetRetractionReviewDestinationAsync(Guid id, CancellationToken ct) =>
        GetRetractionReviewDestinationAsync(id, null, ct);

    internal async Task<RetractionReviewDestination> GetRetractionReviewDestinationAsync(Guid id, HttpClient? testClient, CancellationToken ct)
    {
        var plan = await WriteAsync(tx => ReadReviewPlanAsync(tx, id, ct), ct).ConfigureAwait(false);
        var repositoryId = await GitHubRetractionReview.RepositoryIdAsync(plan.Target.Repository, testClient, ct).ConfigureAwait(false);
        return new(plan.Target, repositoryId);
    }

    public Task<RecordedEvent> ActivateReviewedRetractionAsync(Guid id, RetractionReviewDestination destination, int pullRequest, CancellationToken ct) =>
        ActivateReviewedRetractionAsync(id, destination, pullRequest, null, ct);

    internal async Task<RecordedEvent> ActivateReviewedRetractionAsync(Guid id, RetractionReviewDestination destination,
        int pullRequest, HttpClient? testClient, CancellationToken ct)
    {
        var plan = await WriteAsync(tx => ReadReviewPlanAsync(tx, id, ct), ct).ConfigureAwait(false);
        if (!SharedMindSourceBinding.SameReviewTarget(destination.Target, plan.Target))
            throw Error(MindStoreError.Conflict, "The confirmed GitHub destination changed before verification.");
        var sourceId = RuleRetractionEvent.Source(id, RuleRetractionEvent.Activate);
        var prior = await ReadRecordedAsync(sourceId, ct).ConfigureAwait(false);
        if (prior is not null) return MatchRetractionReview(prior, destination.RepositoryId, pullRequest);

        var reviewed = await GitHubRetractionReview.VerifyAsync(destination, pullRequest,
            plan.Path, testClient, ct).ConfigureAwait(false);
        var local = await sharedMind!.ReadRetractionCommitAsync(reviewed, plan.Path, plan.Digest, plan.OriginalBase, ct).ConfigureAwait(false);
        return await WriteAsync(async tx =>
        {
            var existing = await Rows(tx, "MATCH (e:SceneEvent {workspace:$workspace,sourceId:$sourceId}) RETURN e",
                new { workspace = options.Workspace, sourceId });
            if (existing.Count != 0) return MatchRetractionReview(Recorded(existing.Single()["e"].As<INode>()), destination.RepositoryId, pullRequest);
            if (await ReadReviewPlanAsync(tx, id, ct) != plan)
                throw Error(MindStoreError.Conflict, "The original retraction approval or note changed during verification.");
            await sharedMind.ConfirmRetractionHeadAsync(plan.Target, local.Head, ct).ConfigureAwait(false);
            var item = new SceneEvent(0, sourceId, DateTimeOffset.UtcNow, options.Workspace, null, HarnessId.None,
                SceneKind.RuleRetractionChanged, Observed.Observed, JsonSerializer.SerializeToElement(new
                {
                    Retraction = new { id }, action = RuleRetractionEvent.Activate,
                    Review = new
                    {
                        commit = reviewed.MergeCommit, tree = local.Tree, noteDigest = plan.Digest,
                        PullRequest = new
                        {
                            repository = reviewed.Repository, repositoryId = reviewed.RepositoryId, branch = reviewed.Branch,
                            number = reviewed.Number, head = reviewed.Head, reviewId = reviewed.ReviewId
                        }
                    }
                }));
            var authority = new EventContext(options.Workspace, null, HarnessId.None, RuleRetractionEvent.Owner,
                Observed.Observed, EventCapabilities.RuleRetraction | EventCapabilities.HostIdentity);
            ValidateContext(item, authority);
            return await RecordInTransactionAsync(tx, item, authority, ct).ConfigureAwait(false);
        }, ct).ConfigureAwait(false);
    }

    private async Task<RetractionReviewPlan> ReadReviewPlanAsync(IAsyncQueryRunner tx, Guid id, CancellationToken ct)
    {
        if (options.Replay || sharedMind is null || options.MindDirectory is null || options.RelateBinaryPath is null)
            throw Error(MindStoreError.Forbidden, "A bound shared-mind source is required for review verification.");
        await sharedMind.ValidateAsync(ct);
        var source = await BoundPublicationSourceAsync(tx);
        var approval = RuleRetractionEvent.Source(id, RuleRetractionEvent.Approve);
        var approvals = await Rows(tx, """
            MATCH (r:RuleRetraction {id:$id,workspace:$workspace,source:$source}),
                  (:SceneEvent {workspace:$workspace,sourceId:$approval,projection:'applied',export:'succeeded',exportSource:$source})
            RETURN r.revision AS revision,r.reason AS reason,r.approvedAt AS approvedAt,
                   r.reviewRepository AS repository,r.reviewBranch AS branch,r.reviewBase AS originalBase
            """, new { id = id.ToString("D"), workspace = options.Workspace, source = source.Identity.SourceId, approval });
        if (approvals.Count != 1) throw Error(MindStoreError.NotFound, "The original approval and its published note are required.");
        var row = approvals[0];
        var claim = source.Published.Retractions?.SingleOrDefault(item => item.Id == id);
        var note = source.Published.Notes.SingleOrDefault(item => item.Label == "Retraction" && item.Identity == id.ToString("D"));
        if (claim is null || note is null || claim.Revision != row["revision"].As<string>() || claim.Reason != row["reason"].As<string>() ||
            row["approvedAt"] is not { } at || !claim.ApprovedAt.EqualsExact(Date(at)))
            throw Error(MindStoreError.Conflict, "The published note differs from the original approved retraction.");
        var target = await sharedMind.ReadReviewTargetAsync(ct) ??
            throw Error(MindStoreError.Forbidden, "Set a GitHub origin and open the base branch of the published note.");
        if (row["repository"].As<string?>() is { } repository && row["branch"].As<string?>() is { } branch &&
            !SharedMindSourceBinding.SameReviewTarget(target, new(repository, branch)))
            throw Error(MindStoreError.Forbidden, "The checkout differs from the GitHub destination bound at approval.");
        return new(target, row["originalBase"].As<string?>(), ".mind/" + note.RelativePath, "sha256:" + note.ContentDigest.ToLowerInvariant());
    }

    private static RecordedEvent MatchRetractionReview(RecordedEvent existing, long repositoryId, int pullRequest)
    {
        if (existing.Metadata.Projection != ProjectionDisposition.Applied ||
            !existing.Event.Payload.GetProperty("Review").TryGetProperty("PullRequest", out var pull) ||
            pull.GetProperty("number").GetInt32() != pullRequest ||
            pull.GetProperty("repositoryId").GetInt64() != repositoryId)
            throw Error(MindStoreError.Conflict, "The retraction already has a different review receipt.");
        return existing;
    }

    private async Task ActivateRuleProjectionAsync(IAsyncQueryRunner tx, string id, DateTimeOffset at)
    {
        var workspace = options.Workspace;
        var rows = await Rows(tx, """
            MATCH (r:RuleRetraction {id:$id,workspace:$workspace})
            RETURN r.revision AS revision,r.approvedAt AS approved,r.activatedAt AS activated
            """, new { id, workspace });
        if (rows.Count != 1 || rows[0]["approved"] is null || rows[0]["activated"] is not null)
            throw Error(MindStoreError.Conflict, "The original approved retraction is unavailable for activation.");
        var revision = rows[0]["revision"].As<string>();
        await WorkspaceRuleTextAsync(tx, revision);
        await Run(tx, """
            MATCH (r:RuleRetraction {id:$id,workspace:$workspace}),(v:Revision {id:$revision})
            SET r.activatedAt=datetime($at),v.deliveryRetracted=true
            """, new { id, workspace, revision, at = at.ToString("O") });
    }

    private async Task RequireDeliverableAsync(IAsyncQueryRunner tx, string revision)
    {
        var row = await Require(tx, "MATCH (r:Revision {id:$id}) RETURN r", revision);
        RequireDeliverable(row["r"].As<INode>());
    }

    private static void RequireDeliverable(INode revision)
    {
        if (Value<bool?>(revision, "deliveryRetracted") == true)
            throw Error(MindStoreError.NotFound, "The revision has been retracted for future delivery.");
    }
}
