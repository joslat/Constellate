using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

public sealed partial class LiveWorkspaceSession
{
    private WorkspaceSessionCommandAttempt? pendingSessionCommand;
    private Task? originalSessionCommand;

    internal bool OwnsActiveConversation(SessionNode session)
    {
        lock (sync) return CanTargetActiveBrief(session);
    }

    internal string? PendingConversationMessage(SessionNode session)
    {
        lock (sync) return pendingSessionCommand is { Revision: null, Overseer: null, OverseerPlan: null } pending && pending.SessionId == session.Id
            ? pending.Text : null;
    }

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

    internal OverseerRuleRead? SelectOverseerRuleRead(SessionNode session)
    {
        lock (sync)
        {
            if (!CanTargetActiveBrief(session) || pendingSessionCommand is not null || activeBriefInteraction!.RuleReadInitialization is not { } initialization ||
                Controller.LedgerSelection != session.Id || !HarnessPresentation.IncludesSession(Controller.Scene, Controller.HarnessFilter, session.Id)) return null;
            var scene = Controller.Scene;
            if (OverseerGuidance.At(scene, session) is not { Revision: { } revision, Packet: { } packet, Draft: not null } ||
                !scene.Rules.TryGetValue(revision, out var rule) || rule.Scope == DecisionScope.Task ||
                // A task item is held by its task, not the workspace: the store grants no Overseer read of it, so none is offered;
                // the stale notice and the plan follow-up still name it (W5).
                scene.SessionCommands.Values.Any(command => command.Session == session.Id &&
                    command.Overseer?.Revision == revision)) return null;
            return new(rule.Key, revision, packet, initialization);
        }
    }

    /// <summary>
    /// Whether the Overseer may draft a plan follow-up for this session: it is the active session the owner started, it may
    /// work on files (not "Review shared rules only"), it is ready for a follow-up, and no request is waiting (W3).
    /// </summary>
    internal bool CanSendOverseerPlan(SessionNode session)
    {
        lock (sync) return CanTargetActiveBrief(session) && !activeBriefRuleReadOnly && pendingSessionCommand is null &&
            originalSessionCommand?.IsCompleted != false && activeBriefInteraction!.Activity.CanFollowUp;
    }

    internal Task<bool> DispatchOwnedCommandAsync(SessionNode session, string? text, bool retry, CancellationToken ct,
        RuleNode? rule = null, OverseerRuleRead? overseer = null, OverseerPlanFollowUp? plan = null)
    {
        lock (sync)
        {
            var (activity, canRetry) = OwnedBriefControls(session);
            if (!(retry ? canRetry : text is null ? activity.CanInterrupt : activity.CanFollowUp))
                throw new InvalidOperationException("This command is unavailable for the selected turn.");
            ct.ThrowIfCancellationRequested();
            if (rule is not null && (retry || text != rule.Text || RuleDeliveryTarget(rule)?.Id != session.Id))
                throw new InvalidOperationException("The selected rule or recipient is no longer available.");
            if (overseer is not null && (retry || rule is not null || text != overseer.Prompt || SelectOverseerRuleRead(session) != overseer))
                throw new InvalidOperationException("The original Overseer permission is no longer available.");
            if (plan is not null && (retry || rule is not null || overseer is not null || text != plan.Prompt || !CanSendOverseerPlan(session)))
                throw new InvalidOperationException("The Overseer plan follow-up is unavailable for this session.");
            var tasks = host!.WorkspaceTasks;
            var attempt = pendingSessionCommand ??= plan is not null
                ? tasks.CaptureOverseerPlanFollowUp(activeBriefTask!, session.Id, plan)
                : overseer is not null
                ? tasks.CaptureOverseerRuleRead(activeBriefTask!, session.Id, overseer)
                : rule is not null
                ? tasks.CaptureRuleDelivery(activeBriefTask!, session.Id, rule.Id, text!)
                : text is null
                    ? tasks.CaptureInterrupt(activeBriefTask!, session.Id, activity.ActiveFollowUp)
                    : tasks.CaptureFollowUp(activeBriefTask!, session.Id, text);
            var interaction = activeBriefInteraction!;
            long? navigation = overseer is not null ? Controller.NavigationVersion : null;
            var original = Task.Run(() => SaveAndDispatchAsync(attempt, interaction, navigation, ct), CancellationToken.None);
            originalSessionCommand = original;
            return original;
        }
    }

    private bool CanTargetActiveBrief(SessionNode session) =>
        !closed && !endDispatched && pendingEnd is null && briefEnd?.IsCompleted != false && releasedBrief is null &&
        activeBriefInteraction is not null && latestBrief?.IsCompleted == false &&
        activeBriefSession == session.Id && activeBriefTask == session.Task && session.Harness == HarnessId.ClaudeCode &&
        ledger?.Controller is { FollowingLive: true, FeedAvailable: true, View: not ReplayView.Presence } current &&
        current.Scene.Sessions.GetValueOrDefault(session.Id) is { Ended: null } original && original.Task == activeBriefTask;

    private async Task<bool> SaveAndDispatchAsync(WorkspaceSessionCommandAttempt attempt, ClaudeBriefSession interaction,
        long? overseerNavigation, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        RecordedEvent receipt;
        try
        {
            if (!CanContinueOverseer()) throw new InvalidOperationException("The original live selection changed.");
            receipt = await host!.WorkspaceTasks.SaveSessionCommandAsync(attempt, cancellation.Token).ConfigureAwait(false);
        }
        catch (Exception error) when ((attempt.Overseer is not null || attempt.OverseerPlan is not null) && error is not OutOfMemoryException ||
            error is MindStoreException
            { Error: MindStoreError.NotFound or MindStoreError.Conflict or MindStoreError.InvalidInput or MindStoreError.PayloadTooLarge or MindStoreError.Forbidden })
        {
            lock (sync) pendingSessionCommand = null;
            throw;
        }
        Task original;
        lock (sync)
        {
            // Receipt confirmation consumes the retry. A failed pipe write can never admit this request again.
            pendingSessionCommand = null;
            try
            {
                if (closed || pendingEnd is not null || activeBriefInteraction != interaction)
                    throw new InvalidOperationException("The original session is closing.");
                cancellation.Token.ThrowIfCancellationRequested();
                original = CanContinueOverseer() ? interaction.DispatchAsync(receipt) : interaction.SkipOverseerAsync(receipt, cancellation.Token);
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                // The ledger holds the request, and its process was not given it: when the process ends, the request is one of
                // the commands it left without a result (8 December), so the chat is not held by it.
                try { interaction.Unsent(receipt); }
                catch (Exception other) when (other is InvalidOperationException or InvalidDataException) { }
                throw;
            }
        }
        await original.ConfigureAwait(false);
        return attempt.Text is not null && attempt.Revision is null && attempt.Overseer is null && attempt.OverseerPlan is null;

        bool CanContinueOverseer() => overseerNavigation is null ||
            ledger?.Controller is { FollowingLive: true, FeedAvailable: true } current &&
            current.NavigationVersion == overseerNavigation && current.LedgerSelection == attempt.SessionId;
    }
}
