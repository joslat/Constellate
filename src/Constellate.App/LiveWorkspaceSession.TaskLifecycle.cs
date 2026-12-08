using Constellate.Contracts;
using Constellate.Mind.Host;

namespace Constellate.App;

public sealed partial class LiveWorkspaceSession
{
    private WorkspaceTaskLifecycleAttempt? pendingFinish;
    private Task? taskFinish;
    private readonly HashSet<string> confirmedFinishes = new(StringComparer.Ordinal);
    private WorkspaceTaskLifecycleAttempt? pendingEnd;
    private Task<OwnedBriefOutcome>? briefEnd;
    private bool endDispatched;

    internal bool CanFinishTask(string task)
    {
        lock (sync)
        {
            if (closed || taskFinish?.IsCompleted == false || ledger?.Controller is not { FollowingLive: true, FeedAvailable: true } current)
                return false;
            if (pendingFinish is { } pending && current.Scene.TaskCompletions.ContainsKey(pending.TaskId))
                pendingFinish = null;
            return (pendingFinish is null || pendingFinish.TaskId == task) && current.Scene.TaskBriefs.ContainsKey(task) &&
                !current.Scene.TaskCompletions.ContainsKey(task) && !confirmedFinishes.Contains(task);
        }
    }

    internal bool IsFinishRetry(string task)
    {
        lock (sync) return pendingFinish?.TaskId == task;
    }

    internal Task FinishTaskAsync(string task, string? outcome, IReadOnlyList<TaskEvidenceReference> evidence, CancellationToken ct)
    {
        lock (sync)
        {
            if (!CanFinishTask(task)) throw new InvalidOperationException("The task cannot be finished at this position.");
            ct.ThrowIfCancellationRequested();
            var attempt = pendingFinish ??= host!.WorkspaceTasks.CaptureFinish(task, outcome ?? "", evidence);
            return taskFinish = Task.Run(() => SaveFinishAsync(attempt, ct), CancellationToken.None);
        }
    }

    private async Task SaveFinishAsync(WorkspaceTaskLifecycleAttempt attempt, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        try { await host!.WorkspaceTasks.SaveLifecycleAsync(attempt, cancellation.Token).ConfigureAwait(false); }
        catch (MindStoreException error) when (error.Error is MindStoreError.NotFound or MindStoreError.Conflict or
            MindStoreError.InvalidInput or MindStoreError.PayloadTooLarge or MindStoreError.Forbidden)
        {
            lock (sync) pendingFinish = null;
            throw;
        }
        lock (sync)
        {
            pendingFinish = null;
            confirmedFinishes.Add(attempt.TaskId);
        }
    }

    internal bool CanEndBrief(SessionNode session)
    {
        lock (sync)
            return !closed && !endDispatched && briefEnd?.IsCompleted != false && latestBrief?.IsCompleted == false && releasedBrief is null &&
                session.Id == activeBriefSession &&
                session.Harness == HarnessId.ClaudeCode && session.Task is { } task && task == activeBriefTask &&
                ledger?.Controller is { FollowingLive: true, FeedAvailable: true } current &&
                current.Scene.Sessions.GetValueOrDefault(session.Id) is { Ended: null } original && original.Task == task;
    }

    internal bool IsEndRequestRetry(string session)
    {
        lock (sync) return activeBriefSession == session && pendingEnd is not null && !endDispatched;
    }

    internal bool HasRecordedEndRequest(string session)
    {
        lock (sync) return activeBriefSession == session && endDispatched ||
            ledger?.Controller.Scene.SessionEndRequests.ContainsKey(session) == true;
    }

    internal bool EndStopDispatched(string session)
    {
        lock (sync) return activeBriefSession == session && endDispatched;
    }

    internal Task<OwnedBriefOutcome> EndBriefAsync(SessionNode session, CancellationToken ct)
    {
        lock (sync)
        {
            if (!CanEndBrief(session)) throw new InvalidOperationException("An owned running session is required.");
            ct.ThrowIfCancellationRequested();
            var attempt = pendingEnd ??= host!.WorkspaceTasks.CaptureEndRequest(activeBriefTask!, session.Id);
            var original = latestBrief!;
            var stop = briefStop!;
            return briefEnd = Task.Run(() => EndBriefCoreAsync(attempt, original, stop, ct), CancellationToken.None);
        }
    }

    private async Task<OwnedBriefOutcome> EndBriefCoreAsync(WorkspaceTaskLifecycleAttempt attempt,
        Task<OwnedBriefOutcome> original, CancellationTokenSource stop, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        await host!.WorkspaceTasks.SaveLifecycleAsync(attempt, cancellation.Token).ConfigureAwait(false);
        var signalling = stop.CancelAsync();
        lock (sync) endDispatched = true;
        await Task.WhenAll(signalling, original).ConfigureAwait(false);
        return original.Result;
    }
}
