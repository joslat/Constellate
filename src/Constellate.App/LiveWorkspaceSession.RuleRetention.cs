using Constellate.Contracts;
using Constellate.Mind.Host;

namespace Constellate.App;

internal enum RuleRetentionStatus { Saved, FeedUnavailable, Refused, Unconfirmed }

public sealed partial class LiveWorkspaceSession
{
    private RuleRetentionAttempt? unconfirmedRetention;
    private Task<RuleRetentionStatus>? retentionTask;

    internal RuleRetentionAttempt? UnconfirmedRuleRetention
    {
        get
        {
            lock (sync)
            {
                if (unconfirmedRetention is { } attempt && Controller.Document.Records.Any(record =>
                    record.Event.SourceId == attempt.SourceId && record.Metadata.Projection == ProjectionDisposition.Applied))
                    unconfirmedRetention = null;
                return unconfirmedRetention;
            }
        }
    }

    internal Task<RuleRetentionStatus> SetRuleRetentionAsync(string revision, bool pinned, CancellationToken ct = default)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            ct.ThrowIfCancellationRequested();
            if (!Controller.IsConnected || !Controller.FollowingLive || !Controller.FeedAvailable ||
                Controller.View != ReplayView.Memory || Controller.LedgerSelection != revision || !Controller.Scene.CanRetainRule(revision))
                throw new InvalidOperationException("Select a rule revision in the owned live Memory view.");
            if (retentionTask is { IsCompleted: false }) throw new InvalidOperationException("A retention action is still pending.");
            var prior = UnconfirmedRuleRetention;
            if (prior is not null && (prior.Revision != revision || prior.Pinned != pinned))
                throw new InvalidOperationException("Resolve the original retention action first.");
            if (prior is null && Controller.Scene.IsRulePinned(revision) == pinned) return Task.FromResult(RuleRetentionStatus.Saved);
            var attempt = prior ?? host!.RuleRetention.Capture(revision, pinned);
            unconfirmedRetention = attempt;
            retentionTask = Task.Run(() => SaveRuleRetentionAsync(attempt, ct));
            return retentionTask;
        }
    }

    private async Task<RuleRetentionStatus> SaveRuleRetentionAsync(RuleRetentionAttempt attempt, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        try
        {
            await host!.RuleRetention.SaveAsync(attempt, cancellation.Token).ConfigureAwait(false);
            return await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false)
                ? RuleRetentionStatus.Saved : RuleRetentionStatus.FeedUnavailable;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { throw; }
        catch (MindStoreException error) when (error.Error is MindStoreError.NotFound or MindStoreError.Forbidden or MindStoreError.Conflict)
        {
            lock (sync) if (ReferenceEquals(unconfirmedRetention, attempt)) unconfirmedRetention = null;
            return RuleRetentionStatus.Refused;
        }
        catch (Exception error) when (error is not OutOfMemoryException) { return RuleRetentionStatus.Unconfirmed; }
    }
}
