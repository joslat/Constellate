using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;

namespace Constellate.Mind.Host;

/// <summary>Only this owned watcher's observations; never history completeness, authorship or task success.</summary>
public sealed record HandoffGitObservationStatus(bool Enabled, bool Watching, bool Unavailable, int ConfirmedCount, string? LastObservedCommit);

public sealed partial class HandoffService
{
    private sealed class GitIntent(SceneEvent observed, ArtifactCommitEventBinding binding)
    {
        public SceneEvent Event { get; } = observed;
        public ArtifactCommitEventBinding Binding { get; } = binding;
        public RecordedEvent? Receipt { get; set; }
    }
    private readonly Dictionary<string, GitIntent> gitIntents = new(StringComparer.Ordinal);
    private readonly HashSet<string> gitExamined = new(StringComparer.Ordinal);
    private Task? gitLoop;
    private bool gitUnavailable;
    private string? gitLastCommit;

    public HandoffGitObservationStatus GitObservationStatus
    {
        get { lock (sync) return new(configuration.AllowGitObservations, gitLoop is { IsCompleted: false }, gitUnavailable,
            gitIntents.Values.Count(intent => intent.Receipt is not null), gitLastCommit); }
    }

    /// <summary>Trusted owner only. An uncertain original is never resent automatically or via recipient tools.</summary>
    public Task RetryGitObservationsAsync(HandoffAttempt attempt, CancellationToken ct = default) => Run(token =>
    {
        RequireCurrent(attempt);
        lock (sync)
        {
            Publish(token);
            configuration.GitObservationCancellation.ThrowIfCancellationRequested();
            if (!configuration.AllowGitObservations || !gitUnavailable || gitLoop is null || !gitLoop.IsCompleted) throw Forbidden();
            gitLoop = null;
            StartGitWatchingLocked();
        }
        return Task.FromResult(true);
    }, ct);

    // Called under sync only after a validated Applied FileWritten acknowledgement, or explicit settled retry.
    private void StartGitWatchingLocked()
    {
        if (configuration.GitObservationCancellation.IsCancellationRequested || !configuration.AllowGitObservations || gitLoop is not null || !fileIntents.Values.Any(intent => intent.Receipt is not null)) return;
        var expectedRepository = current!.Git.Repository;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = Task.Run(async () =>
        {
            await gate.Task.ConfigureAwait(false);
            await WatchGitAsync(expectedRepository).ConfigureAwait(false);
        });
        gitUnavailable = false;
        gitLoop = original;
        operations.Add(original); // Dispose owns the exact loop before any Git child can start.
        gate.SetResult();
    }

    private async Task WatchGitAsync(string expectedRepository)
    {
        try
        {
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token, configuration.GitObservationCancellation);
            var token = cancellation.Token;
            GitIntent[] pending;
            lock (sync) { Publish(token); pending = gitIntents.Values.Where(intent => intent.Receipt is null).ToArray(); }
            // Reconcile the original immutable observation even when fresh repository discovery is unavailable.
            foreach (var intent in pending) await PublishGitIntentAsync(intent, token).ConfigureAwait(false);
            while (true)
            {
                token.ThrowIfCancellationRequested();
                // Object reads are outside the publication semaphore; each original Git call joins its own process/pipes.
                var head = await GitWorkspaceDiscovery.ReadHeadAsync(configuration.Checkout, token).ConfigureAwait(false);
                if (head.Repository != expectedRepository) throw Forbidden();
                FileIntent[] files;
                lock (sync)
                {
                    Publish(token);
                    // Negative results are useful only for this HEAD; retain at most the bounded known file set.
                    if (gitLastCommit != head.Commit) gitExamined.Clear();
                    gitLastCommit = head.Commit;
                    files = fileIntents.Values.Where(intent => intent.Receipt is not null).ToArray();
                }

                foreach (var file in files)
                {
                    var key = JsonSerializer.Serialize(new[] { file.ArtifactId, expectedRepository, head.Commit });
                    lock (sync)
                    {
                        Publish(token);
                        if (gitExamined.Contains(key) || gitIntents.TryGetValue(key, out var known) && known.Receipt is not null) continue;
                    }
                    var artifact = file.Event.Payload.GetProperty("Artifact");
                    var proof = await GitArtifactCommitProof.ReadAsync(configuration.Checkout, head.Commit,
                        artifact.GetProperty("path").GetString()!, artifact.GetProperty("digest").GetString()!, token).ConfigureAwait(false);
                    if (proof is not null)
                    {
                        if (proof.Repository != expectedRepository || proof.Commit != head.Commit) throw Forbidden();
                        GitIntent intent;
                        lock (sync)
                        {
                            Publish(token);
                            if (!gitIntents.TryGetValue(key, out intent!))
                            {
                                if (gitIntents.Count >= configuration.MaxGitObservations)
                                    throw Conflict("The owned Git observation limit has been reached.");
                                var observed = Event(SceneKind.ArtifactCommitObserved, file.Event.Session!, file.Event.Harness, proof.ObservedAt,
                                    "artifact-commit", current!.Id + "\0" + key,
                                    new { artifactCommitProtocol = "artifact-commit-v1", Artifact = new { id = file.ArtifactId, path = proof.Path, digest = proof.Digest },
                                        Git = new { repository = proof.Repository, commit = proof.Commit, blob = proof.Blob, byteLength = proof.ByteLength } });
                                intent = new(observed, new(file.ArtifactId, proof.Path, proof.Digest, proof.Repository,
                                    proof.Commit, proof.Blob, proof.ByteLength, proof.ObservedAt));
                                gitIntents.Add(key, intent); // Freeze the exact event, time and source before its first append.
                            }
                        }
                        await PublishGitIntentAsync(intent, token).ConfigureAwait(false);
                    }
                    lock (sync) { Publish(token); gitExamined.Add(key); }
                }
                await Task.Delay(TimeSpan.FromSeconds(2), token).ConfigureAwait(false);
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            lock (sync) { if (!closed && !lifetime.IsCancellationRequested && !configuration.GitObservationCancellation.IsCancellationRequested) gitUnavailable = true; }
            // No error text, repository path, Git stderr or automatic resend leaves this owned observer.
        }
    }

    private Task<RecordedEvent> PublishGitIntentAsync(GitIntent intent, CancellationToken ct) => Run(async token =>
    {
        if (intent.Receipt is not null) return intent.Receipt;
        var observed = intent.Event;
        var saved = await store.RecordAsync(observed, new(workspace, observed.Session, observed.Harness, "constellate-git", Observed.Observed,
            EventCapabilities.ArtifactCommits | EventCapabilities.HostIdentity) { ArtifactCommit = intent.Binding }, token).ConfigureAwait(false);
        if (saved.Metadata.Projection != ProjectionDisposition.Applied || saved.Metadata.Export != ExportStatus.NotApplicable ||
            string.IsNullOrWhiteSpace(saved.Receipt.Id) || saved.Receipt.Id.Length > ContractLimits.MaxIdentifierLength ||
            saved.Receipt.Workspace != workspace || saved.Receipt.SourceId != observed.SourceId || saved.Receipt.Seq != saved.Event.Seq ||
            saved.Event.Seq <= 0 || saved.Event.How != Observed.Observed || saved.Event.SourceId != observed.SourceId || !saved.Event.At.EqualsExact(observed.At) ||
            SceneEventJson.CanonicalContent(saved.Event, saved.Event.How) != SceneEventJson.CanonicalContent(observed, Observed.Observed))
            throw new MindStoreException(MindStoreError.DataIntegrityError, "The Git observation receipt is unavailable.");
        lock (sync) { Publish(token); intent.Receipt = saved; }
        return saved;
    }, ct);
}
