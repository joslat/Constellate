using Constellate.Checks;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

public sealed partial class LiveWorkspaceSession
{
    private sealed record FileDigestAttempt(ArtifactNode Version, string Id, string ObservedDigest, DateTimeOffset At);
    private Task<string>? fileDigestCheck;
    private FileDigestAttempt? pendingFileDigest;

    internal bool CanVerifyFile(ArtifactNode artifact)
    {
        lock (sync)
        {
            var idleOwned = !closed && pendingEnd is null && activeBriefInteraction?.Activity.CanFollowUp == true &&
                ledger?.Controller is { FollowingLive: true, FeedAvailable: true };
            if ((!CanStartBrief && !idleOwned) || fileDigestCheck?.IsCompleted == false ||
                pendingFileDigest is { } pending && pending.Version != artifact) return false;
            var scene = Controller.Scene;
            return scene.Artifacts.GetValueOrDefault(artifact.Id) == artifact && SceneEventValidation.IsFullSha256Digest(artifact.Digest) &&
                scene.Sessions.GetValueOrDefault(artifact.Session)?.Task is { } task && scene.TaskBriefs.ContainsKey(task) &&
                !scene.IsArchivedTask(task);
        }
    }

    internal bool IsFileCheckRetry(ArtifactNode artifact)
    {
        lock (sync) return pendingFileDigest?.Version == artifact;
    }

    internal Task<string> VerifyFileAsync(ArtifactNode artifact, CancellationToken ct)
    {
        lock (sync)
        {
            if (!CanVerifyFile(artifact)) throw new InvalidOperationException("File verification is unavailable at the selected position.");
            ct.ThrowIfCancellationRequested();
            return fileDigestCheck = Task.Run(() => VerifyFileCoreAsync(artifact, ct), CancellationToken.None);
        }
    }

    private async Task<string> VerifyFileCoreAsync(ArtifactNode artifact, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        var token = cancellation.Token;
        FileDigestAttempt? attempt;
        lock (sync) attempt = pendingFileDigest;
        if (attempt is null)
        {
            var selection = await WorkspaceSelection.OpenAsync(storage.Checkout, token).ConfigureAwait(false);
            if (!await storage.MatchesAsync(selection, token).ConfigureAwait(false))
                throw new InvalidDataException("The selected workspace changed before the file check.");
            var observedDigest = await ClaudeBriefRun.MeasureFileDigestAsync(storage.Checkout, artifact.Path, token).ConfigureAwait(false);
            attempt = new(artifact, "file-digest:" + Guid.NewGuid().ToString("N"), observedDigest, DateTimeOffset.UtcNow);
            lock (sync) pendingFileDigest = attempt;
        }
        await new CheckRecorder(checkClient!).SubmitFileDigestAsync(attempt.Id, new(artifact.Id, artifact.Path, artifact.Digest),
            attempt.ObservedDigest, attempt.At, Workspace, Harness, token).ConfigureAwait(false);
        lock (sync) pendingFileDigest = null;
        return attempt.Id;
    }
}
