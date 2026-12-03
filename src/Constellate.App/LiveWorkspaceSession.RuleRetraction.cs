using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;

namespace Constellate.App;

public sealed partial class LiveWorkspaceSession
{
    private (string Revision, RuleRetractionAttempt Attempt)? unconfirmedRetraction;
    private Task<ExportStatus>? retractionTask;

    internal bool CanReviewRuleRetraction(string revision)
    {
        var current = ledger?.Controller;
        if (closed || current is not { FollowingLive: true, FeedAvailable: true, View: ReplayView.Memory } ||
            current.LedgerSelection != revision || !current.Scene.CanRetainRule(revision) ||
            current.Scene.Rules.GetValueOrDefault(revision) is not { State: "approved" or "superseded" } rule)
            return false;
        return rule.ImportedOrigins is { Count: > 0 } || current.Document.Records.Any(record =>
            record.Event.Kind == SceneKind.InputAnswered &&
            record.Metadata is { Projection: ProjectionDisposition.Applied, Export: ExportStatus.Succeeded } &&
            record.Event.Payload.TryGetProperty("Interaction", out _) &&
            record.Event.Payload.GetProperty("Revision").GetProperty("id").GetString() == revision);
    }

    internal (string Revision, RuleRetractionAttempt Attempt)? RuleRetractionRetry
    {
        get
        {
            lock (sync)
            {
                if (unconfirmedRetraction is { } pending && Controller.Document.Records.Any(record =>
                    record.Event.SourceId == pending.Attempt.SourceId && record.Metadata.Projection == ProjectionDisposition.Applied))
                    unconfirmedRetraction = null;
                return unconfirmedRetraction;
            }
        }
    }

    internal Task<ExportStatus> SaveRuleRetractionAsync(string revision, string? reason, Guid? approval, bool retry, CancellationToken ct)
    {
        lock (sync)
        {
            ct.ThrowIfCancellationRequested();
            if (!CanReviewRuleRetraction(revision) || retractionTask?.IsCompleted == false)
                throw new InvalidOperationException("Select a published revision in live Memory.");
            var pending = RuleRetractionRetry;
            if (retry ? pending is null || pending.Value.Revision != revision : pending is not null)
                throw new InvalidOperationException("Resolve the original retraction action first.");
            var current = Controller.Scene.RuleRetractionFor(revision);
            if (!retry && (current?.ApprovalSource is not null || approval.HasValue && current?.Id != approval.Value))
                throw new InvalidOperationException("The selected retraction proposal is no longer awaiting approval.");
            var composer = host!.Composer;
            var attempt = pending?.Attempt ?? (approval is { } id ? composer.CaptureRetractionApproval(id)
                : composer.CaptureRetractionProposal(revision, reason ?? ""));
            unconfirmedRetraction = (revision, attempt);
            retractionTask = Task.Run(() => SaveOriginalRetractionAsync(composer, attempt, ct));
            return retractionTask;
        }
    }

    internal Task<ExportStatus> RetryRetractionPublicationAsync(string revision, Guid approval, CancellationToken ct)
    {
        lock (sync)
        {
            ct.ThrowIfCancellationRequested();
            if (!CanReviewRuleRetraction(revision) || retractionTask?.IsCompleted == false ||
                Controller.Scene.RuleRetractionFor(revision) is not { ApprovalSource: not null } request || request.Id != approval)
                throw new InvalidOperationException("Select the original retraction approval in live Memory.");
            retractionTask = Task.Run(async () =>
            {
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
                var recorded = await store!.RetryRetractionPublicationAsync(approval, cancellation.Token).ConfigureAwait(false);
                await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false);
                return recorded.Metadata.Export;
            });
            return retractionTask;
        }
    }

    internal Task<RetractionReviewDestination> GetRetractionReviewDestinationAsync(Guid id, CancellationToken ct) =>
        store!.GetRetractionReviewDestinationAsync(id, ct);

    internal Task<ExportStatus> ActivateReviewedRetractionAsync(string revision, Guid approval, RetractionReviewDestination destination,
        int pullRequest, CancellationToken ct)
    {
        lock (sync)
        {
            ct.ThrowIfCancellationRequested();
            if (!CanReviewRuleRetraction(revision) || retractionTask?.IsCompleted == false ||
                Controller.Scene.RuleRetractionFor(revision) is not { Review: null, ApprovalSource: not null } request || request.Id != approval)
                throw new InvalidOperationException("Select the original retraction approval in live Memory.");
            retractionTask = Task.Run(async () =>
            {
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
                var recorded = await store!.ActivateReviewedRetractionAsync(approval, destination, pullRequest, cancellation.Token).ConfigureAwait(false);
                await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false);
                return recorded.Metadata.Export;
            });
            return retractionTask;
        }
    }

    private async Task<ExportStatus> SaveOriginalRetractionAsync(ComposerService composer, RuleRetractionAttempt attempt, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        try
        {
            var saved = await composer.SaveRetractionAsync(attempt, cancellation.Token).ConfigureAwait(false);
            await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false);
            return saved.Metadata.Export;
        }
        catch (MindStoreException error) when (error.Error is MindStoreError.Forbidden or MindStoreError.NotFound or MindStoreError.Conflict or MindStoreError.InvalidInput)
        {
            lock (sync) unconfirmedRetraction = null;
            throw;
        }
    }
}
