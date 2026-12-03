using Constellate.Contracts;
using Constellate.Mind.Host;

namespace Constellate.App;

public sealed partial class LiveWorkspaceSession
{
    private sealed record ArchiveAttempt(WorkspaceTaskLifecycleAttempt Intent, bool Archived);
    private ArchiveAttempt? pendingArchive;
    private Task? taskArchive;

    internal bool CanChangeTaskArchive(string task, bool archived)
    {
        lock (sync)
        {
            if (closed || taskArchive?.IsCompleted == false ||
                ledger?.Controller is not { FollowingLive: true, FeedAvailable: true } current)
                return false;
            var scene = current.Scene;
            if (pendingArchive is { } pending &&
                scene.TaskArchives.GetValueOrDefault(pending.Intent.TaskId)?.Source == pending.Intent.SourceId)
                pendingArchive = null;
            return (pendingArchive is null || pendingArchive.Intent.TaskId == task && pendingArchive.Archived == archived) &&
                scene.TaskCompletions.ContainsKey(task) && scene.IsArchivedTask(task) != archived &&
                (!archived || !scene.Sessions.Values.Any(session => session.Task == task && session.Ended is null));
        }
    }

    internal bool IsTaskArchiveRetry(string task)
    {
        lock (sync) return pendingArchive?.Intent.TaskId == task;
    }

    internal Task<string> ChangeTaskArchiveAsync(string task, bool archived, CancellationToken ct)
    {
        lock (sync)
        {
            if (!CanChangeTaskArchive(task, archived))
                throw new InvalidOperationException("The task archive state cannot change at the selected position.");
            ct.ThrowIfCancellationRequested();
            var scene = Controller.Scene;
            var attempt = pendingArchive ??= new(host!.WorkspaceTasks.CaptureArchive(task, archived,
                scene.TaskArchives.GetValueOrDefault(task)?.Source), archived);
            var saving = Task.Run(() => SaveTaskArchiveAsync(attempt, ct), CancellationToken.None);
            taskArchive = saving;
            return saving;
        }
    }

    private async Task<string> SaveTaskArchiveAsync(ArchiveAttempt attempt, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        try { await host!.WorkspaceTasks.SaveLifecycleAsync(attempt.Intent, cancellation.Token).ConfigureAwait(false); }
        catch (MindStoreException error) when (error.Error is MindStoreError.NotFound or MindStoreError.Conflict or
            MindStoreError.InvalidInput or MindStoreError.Forbidden)
        {
            lock (sync) pendingArchive = null;
            throw;
        }
        // Keep the accepted intent until its exact ledger event reaches the view.
        return attempt.Intent.SourceId;
    }
}
