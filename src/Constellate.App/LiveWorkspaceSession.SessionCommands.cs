using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

public sealed partial class LiveWorkspaceSession
{
    private WorkspaceSessionCommandAttempt? pendingSessionCommand;
    private Task? originalSessionCommand;

    internal (ClaudeBriefActivity Activity, bool CanRetry) OwnedBriefControls(SessionNode session)
    {
        lock (sync)
        {
            if (!CanTargetActiveBrief(session) || originalSessionCommand?.IsCompleted == false)
                return default;
            return pendingSessionCommand is null
                ? (activeBriefInteraction!.Activity, false)
                : (default, pendingSessionCommand.SessionId == session.Id);
        }
    }

    internal SessionNode? RuleDeliveryTarget(RuleNode rule)
    {
        lock (sync)
        {
            var current = ledger?.Controller;
            if (current is null || current.View != ReplayView.Memory || current.LedgerSelection != rule.Id ||
                current.Scene.RuleRetractionFor(rule.Id)?.Review is not null ||
                current.Scene.Rules.GetValueOrDefault(rule.Id) is not { } selected || selected.Text != rule.Text ||
                string.IsNullOrWhiteSpace(selected.Text) || !current.Scene.CanRetainRule(rule.Id) ||
                activeBriefSession is null || !current.Scene.Sessions.TryGetValue(activeBriefSession, out var session) ||
                !HarnessPresentation.IncludesSession(current.Scene, current.HarnessFilter, session.Id))
                return null;
            return OwnedBriefControls(session).Activity.CanFollowUp ? session : null;
        }
    }

    internal Task<bool> DispatchOwnedCommandAsync(SessionNode session, string? text, bool retry, CancellationToken ct, RuleNode? rule = null)
    {
        lock (sync)
        {
            var (activity, canRetry) = OwnedBriefControls(session);
            if (!(retry ? canRetry : text is null ? activity.CanInterrupt : activity.CanFollowUp))
                throw new InvalidOperationException("This command is unavailable for the selected turn.");
            ct.ThrowIfCancellationRequested();
            if (rule is not null && (retry || text != rule.Text || RuleDeliveryTarget(rule)?.Id != session.Id))
                throw new InvalidOperationException("The selected rule or recipient is no longer available.");
            var tasks = host!.WorkspaceTasks;
            var attempt = pendingSessionCommand ??= rule is not null
                ? tasks.CaptureRuleDelivery(activeBriefTask!, session.Id, rule.Id, text!)
                : text is null
                    ? tasks.CaptureInterrupt(activeBriefTask!, session.Id, activity.ActiveFollowUp)
                    : tasks.CaptureFollowUp(activeBriefTask!, session.Id, text);
            var interaction = activeBriefInteraction!;
            var original = Task.Run(() => SaveAndDispatchAsync(attempt, interaction, ct), CancellationToken.None);
            originalSessionCommand = original;
            return original;
        }
    }

    private bool CanTargetActiveBrief(SessionNode session) =>
        !closed && !endDispatched && pendingEnd is null && briefEnd?.IsCompleted != false &&
        activeBriefInteraction is not null && latestBrief?.IsCompleted == false &&
        activeBriefSession == session.Id && activeBriefTask == session.Task && session.Harness == HarnessId.ClaudeCode &&
        ledger?.Controller is { FollowingLive: true, FeedAvailable: true } current &&
        current.Scene.Sessions.GetValueOrDefault(session.Id) is { Ended: null } original && original.Task == activeBriefTask;

    private async Task<bool> SaveAndDispatchAsync(WorkspaceSessionCommandAttempt attempt, ClaudeBriefSession interaction, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        RecordedEvent receipt;
        try { receipt = await host!.WorkspaceTasks.SaveSessionCommandAsync(attempt, cancellation.Token).ConfigureAwait(false); }
        catch (MindStoreException error) when (error.Error is MindStoreError.NotFound or MindStoreError.Conflict or
            MindStoreError.InvalidInput or MindStoreError.PayloadTooLarge or MindStoreError.Forbidden)
        {
            lock (sync) pendingSessionCommand = null;
            throw;
        }
        Task original;
        lock (sync)
        {
            // Receipt confirmation consumes the retry. A failed pipe write can never admit this request again.
            pendingSessionCommand = null;
            if (closed || pendingEnd is not null || activeBriefInteraction != interaction)
                throw new InvalidOperationException("The original session is closing.");
            cancellation.Token.ThrowIfCancellationRequested();
            original = interaction.DispatchAsync(receipt);
        }
        await original.ConfigureAwait(false);
        return attempt.Text is not null && attempt.Revision is null;
    }
}
