using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    [Fact]
    public async Task GitWatcherIsDefaultOffEvenWithAnAppliedFile()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        await using var f = await GitWatchFixture.Open(enabled: false);
        Assert.False(new HandoffConfiguration(f.Repository.Workspace, GitTask, GitGoal, "git-recipient", ["donor"], _ => true).AllowGitObservations);
        await f.Service.ObserveFileAsync(f.Attempt, GitFile("version-1", "observed.txt", "v1\r\n"));
        await GitCommitFile(f.Repository, "observed.txt", "v1\r\n");
        await Task.Delay(2200, deadline.Token);
        Assert.Equal(new HandoffGitObservationStatus(false, false, false, 0, null), f.Service.GitObservationStatus);
        Assert.Empty(await GitEvents(f.Store));
    }

    [Fact]
    public async Task GitWatcherRequiresFileOptInAndAConfirmedAppliedFileAcknowledgement()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => GitWatchFixture.Open(enabled: true, files: false));
        await using var f = await GitWatchFixture.Open();
        Assert.False(f.Service.GitObservationStatus.Watching); Assert.Null(f.Service.GitObservationStatus.LastObservedCommit);
        f.Port.Alter = saved => saved.Event.Kind == SceneKind.FileWritten
            ? saved with { Metadata = saved.Metadata with { Projection = ProjectionDisposition.RawOnly } } : saved;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.ObserveFileAsync(f.Attempt, GitFile("version-1", "observed.txt", "v1\r\n")));
        Assert.False(f.Service.GitObservationStatus.Watching); Assert.False(f.Service.GitObservationStatus.Unavailable);
        Assert.Empty(await GitEvents(f.Store));
    }

    [Fact]
    public async Task GitWatcherAutomaticallyFindsPostExitVersionsWithoutAttributingNewerWorkingEditsOrRecipientAuthority()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45)); var ct = deadline.Token;
        await using var f = await GitWatchFixture.Open();
        await f.Service.ObserveFileAsync(f.Attempt, GitFile("version-1", "observed.txt", "v1\r\n"));
        await GitCommitFile(f.Repository, "observed.txt", "v1\r\n");
        await AwaitGit(() => f.Service.GitObservationStatus.ConfirmedCount == 1, ct);
        await f.Service.ObserveFileAsync(f.Attempt, GitFile("version-2", "observed.txt", "v2 雪\r\n", "version-1"));
        await f.Service.ObserveFileAsync(f.Attempt, GitFile("uncommitted", "uncommitted.txt", "never committed\n"));
        var ended = await f.Service.ObserveEndedAsync(f.Attempt, DateTimeOffset.UtcNow);
        var committed = await GitCommitFile(f.Repository, "observed.txt", "v2 雪\r\n");
        await File.WriteAllTextAsync(f.Repository.PathFor("observed.txt"), "newer user edit\r\n", new UTF8Encoding(false), ct);
        await AwaitGit(() => f.Service.GitObservationStatus.ConfirmedCount == 2, ct);
        var observations = await GitEvents(f.Store); Assert.Equal(2, observations.Count);
        var late = Assert.Single(observations, row => row.Event.Payload.GetProperty("Artifact").GetProperty("id").GetString() == "version-2");
        Assert.True(late.Event.Seq > ended.Event.Seq); Assert.Equal(committed, late.Event.Payload.GetProperty("Git").GetProperty("commit").GetString());
        Assert.DoesNotContain(observations, row => row.Event.Payload.GetProperty("Artifact").GetProperty("id").GetString() == "uncommitted");
        Assert.All(observations, row => { Assert.Equal(ProjectionDisposition.Applied, row.Metadata.Projection); Assert.Equal("recipient", row.Event.Session); });
        Assert.Equal("newer user edit\r\n", await File.ReadAllTextAsync(f.Repository.PathFor("observed.txt"), ct));
        Assert.True(f.Service.GitObservationStatus.Watching); Assert.False(f.Service.GitObservationStatus.Unavailable);
        using var client = f.RecipientClient();
        using var denied = await client.PostAsJsonAsync("events", late.Event with { Seq = 0 }, SceneEventJson.Options, ct);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var noRetry = await client.PostAsJsonAsync("tools/retry_git_observations", new { }, SceneEventJson.Options, ct);
        Assert.Equal(HttpStatusCode.Forbidden, noRetry.StatusCode);
        Assert.Equal(2, (await GitEvents(f.Store)).Count);
    }

    [Fact]
    public async Task GitWatcherLostOrRawAcknowledgementRequiresExplicitRetryOfTheSameFrozenIntent()
    {
        foreach (var rawAck in new[] { false, true })
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45)); var ct = deadline.Token;
            await using var f = await GitWatchFixture.Open(); var firstFailure = true;
            f.Port.AfterRecord = (e, _) =>
            {
                if (e.Kind == SceneKind.ArtifactCommitObserved && !rawAck && firstFailure)
                { firstFailure = false; throw new IOException("controlled lost reply"); }
                return Task.CompletedTask;
            };
            f.Port.Alter = saved =>
            {
                if (saved.Event.Kind == SceneKind.ArtifactCommitObserved && rawAck && firstFailure)
                { firstFailure = false; return saved with { Metadata = saved.Metadata with { Projection = ProjectionDisposition.RawOnly } }; }
                return saved;
            };
            await f.Service.ObserveFileAsync(f.Attempt, GitFile("version-1", "observed.txt", "v1\r\n"));
            await GitCommitFile(f.Repository, "observed.txt", "v1\r\n");
            await AwaitGit(() => f.Service.GitObservationStatus.Unavailable && !f.Service.GitObservationStatus.Watching, ct);
            Assert.Equal(0, f.Service.GitObservationStatus.ConfirmedCount); Assert.Single(f.Port.GitRequests);
            var committed = Assert.Single(await GitEvents(f.Store));
            await Task.Delay(2200, ct); Assert.Single(f.Port.GitRequests); // No automatic resend after an uncertain original.
            await f.Service.RetryGitObservationsAsync(f.Attempt, ct);
            await AwaitGit(() => f.Service.GitObservationStatus.ConfirmedCount == 1, ct);
            var requests = f.Port.GitRequests.ToArray(); Assert.Equal(2, requests.Length);
            Assert.Equal(requests[0].SourceId, requests[1].SourceId); Assert.True(requests[0].At.EqualsExact(requests[1].At));
            Assert.Equal(SceneEventJson.CanonicalContent(requests[0], Observed.Observed), SceneEventJson.CanonicalContent(requests[1], Observed.Observed));
            Assert.Equal(committed.Receipt, Assert.Single(await GitEvents(f.Store)).Receipt);
            await Assert.ThrowsAsync<MindStoreException>(() => f.Service.RetryGitObservationsAsync(f.Attempt));
        }
    }

    [Fact]
    public async Task GitWatcherUnavailableHeadStopsWithoutInventingAConfirmedMembership()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45)); var ct = deadline.Token;
        await using var f = await GitWatchFixture.Open();
        await f.Service.ObserveFileAsync(f.Attempt, GitFile("uncommitted", "observed.txt", "not in HEAD\n"));
        await AwaitGit(() => f.Service.GitObservationStatus.LastObservedCommit is not null, ct);
        await f.Repository.GitAsync("symbolic-ref", "HEAD", "refs/heads/owned-missing-head");
        await AwaitGit(() => f.Service.GitObservationStatus.Unavailable && !f.Service.GitObservationStatus.Watching, ct);
        Assert.Equal(0, f.Service.GitObservationStatus.ConfirmedCount); Assert.Empty(await GitEvents(f.Store));
    }

    [Fact]
    public async Task GitWatcherDisposalJoinsTheOriginalUncooperativeAppendWithoutLateConfirmation()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45)); var ct = deadline.Token;
        await using var f = await GitWatchFixture.Open();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Port.AfterRecord = async (e, _) =>
        {
            if (e.Kind == SceneKind.ArtifactCommitObserved) { entered.TrySetResult(); await release.Task; }
        };
        Task? closing = null;
        try
        {
            await f.Service.ObserveFileAsync(f.Attempt, GitFile("version-1", "observed.txt", "v1\r\n"));
            await GitCommitFile(f.Repository, "observed.txt", "v1\r\n");
            await entered.Task.WaitAsync(ct);
            Assert.Single(await GitEvents(f.Store)); Assert.Equal(0, f.Service.GitObservationStatus.ConfirmedCount);
            closing = f.Service.DisposeAsync().AsTask();
            Assert.False(closing.IsCompleted); Assert.True(f.Service.GitObservationStatus.Watching);
        }
        finally { release.TrySetResult(); }
        if (closing is not null) await closing.WaitAsync(ct);
        Assert.False(f.Service.GitObservationStatus.Watching); Assert.Equal(0, f.Service.GitObservationStatus.ConfirmedCount);
        Assert.Single(f.Port.GitRequests); Assert.Single(await GitEvents(f.Store));
    }

    [Fact]
    public async Task GitWatcherRetryReconcilesTheFrozenAppendEvenWhenHeadBecameUnavailable()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45)); var ct = deadline.Token;
        await using var f = await GitWatchFixture.Open(maxGitObservations: 1); var loseReply = true;
        f.Port.AfterRecord = (e, _) =>
        {
            if (e.Kind == SceneKind.ArtifactCommitObserved && loseReply)
            { loseReply = false; throw new IOException("controlled lost reply"); }
            return Task.CompletedTask;
        };
        await f.Service.ObserveFileAsync(f.Attempt, GitFile("version-1", "observed.txt", "v1\r\n"));
        await GitCommitFile(f.Repository, "observed.txt", "v1\r\n");
        await AwaitGit(() => f.Service.GitObservationStatus.Unavailable && !f.Service.GitObservationStatus.Watching, ct);
        var original = Assert.Single(await GitEvents(f.Store)); Assert.Single(f.Port.GitRequests);
        await f.Repository.GitAsync("symbolic-ref", "HEAD", "refs/heads/owned-missing-head");
        await f.Service.RetryGitObservationsAsync(f.Attempt, ct);
        await AwaitGit(() => f.Service.GitObservationStatus.Unavailable && !f.Service.GitObservationStatus.Watching, ct);
        Assert.Equal(1, f.Service.GitObservationStatus.ConfirmedCount);
        var requests = f.Port.GitRequests.ToArray(); Assert.Equal(2, requests.Length);
        Assert.Equal(requests[0].SourceId, requests[1].SourceId); Assert.True(requests[0].At.EqualsExact(requests[1].At));
        Assert.Equal(SceneEventJson.CanonicalContent(requests[0], Observed.Observed), SceneEventJson.CanonicalContent(requests[1], Observed.Observed));
        Assert.Equal(original.Receipt, Assert.Single(await GitEvents(f.Store)).Receipt);
    }

    [Fact]
    public async Task GitWatcherStopsAtItsFiniteObservationLimitWithoutDroppingTheFirstMembership()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45)); var ct = deadline.Token;
        await using var f = await GitWatchFixture.Open(maxGitObservations: 1);
        await f.Service.ObserveFileAsync(f.Attempt, GitFile("version-1", "observed.txt", "v1\r\n"));
        await GitCommitFile(f.Repository, "observed.txt", "v1\r\n");
        await AwaitGit(() => f.Service.GitObservationStatus.ConfirmedCount == 1, ct);
        var first = Assert.Single(await GitEvents(f.Store));
        await GitCommitFile(f.Repository, "unrelated.txt", "another commit preserves the known version\n");
        await AwaitGit(() => f.Service.GitObservationStatus.Unavailable && !f.Service.GitObservationStatus.Watching ||
            f.Service.GitObservationStatus.ConfirmedCount > 1, ct);
        Assert.True(f.Service.GitObservationStatus.Unavailable);
        Assert.Equal(1, f.Service.GitObservationStatus.ConfirmedCount); Assert.Single(f.Port.GitRequests);
        Assert.Equal(first.Receipt, Assert.Single(await GitEvents(f.Store)).Receipt);
    }
    [Fact]
    public async Task GitWatcherOwnerCancellationUnblocksFinalReceiptBeforeTheHostIsDisposed()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(45)); var ct = deadline.Token;
        using var owner = new CancellationTokenSource();
        await using var f = await GitWatchFixture.Open(observationCancellation: owner.Token);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Port.BeforeRecord = async (e, token) =>
        {
            if (e.Kind != SceneKind.ArtifactCommitObserved) return;
            entered.TrySetResult();
            // Signal from the unblocked append itself, not from a second token registration: Cancel() runs callbacks
            // newest first and may resume this wait inline, so a disposed registration could be skipped before it runs.
            try { await release.Task.WaitAsync(token); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { cancelled.TrySetResult(); throw; }
        };
        Task<RecordedEvent>? finalReceipt = null;
        try
        {
            await f.Service.ObserveFileAsync(f.Attempt, GitFile("version-1", "observed.txt", "v1\r\n"));
            await GitCommitFile(f.Repository, "observed.txt", "v1\r\n");
            await entered.Task.WaitAsync(ct);
            finalReceipt = f.Service.ObserveEndedAsync(f.Attempt, DateTimeOffset.UtcNow);
            Assert.False(finalReceipt.IsCompleted);
            owner.Cancel();
            await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);
            var ended = await finalReceipt.WaitAsync(ct);
            Assert.Equal(ProjectionDisposition.Applied, ended.Metadata.Projection);
            Assert.True(f.Service.Status.RecipientEnded); Assert.False(f.Service.Status.OwnerClosed);
            await AwaitGit(() => !f.Service.GitObservationStatus.Watching, ct); // The stopped loop can record nothing later.
            Assert.False(f.Service.GitObservationStatus.Unavailable);
            Assert.Equal(0, f.Service.GitObservationStatus.ConfirmedCount);
            Assert.Empty(await GitEvents(f.Store));
        }
        finally
        {
            release.TrySetResult(); await f.Service.DisposeAsync();
            if (finalReceipt is not null) { try { await finalReceipt; } catch (OperationCanceledException) { } }
        }
    }
    private const string GitTask = "git-observer-task";
    private const string GitGoal = "Observe exact versions and later commit membership.";
    private const string GitRecipientToken = "controlled-git-recipient-token";
    private static SceneEvent GitFile(string id, string path, string content, string? previous = null)
    {
        var artifact = new { id, path, digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content))) };
        var payload = previous is null ? JsonSerializer.SerializeToElement(new { Artifact = artifact }) : JsonSerializer.SerializeToElement(new { Artifact = artifact, SUPERSEDES = previous });
        return new(0, "cli:file:" + id, DateTimeOffset.UtcNow, Workspace, "recipient", HarnessId.ClaudeCode, SceneKind.FileWritten, Observed.Observed, payload);
    }
    private static async Task<string> GitCommitFile(WorkspaceInitializationTests.Repository repository, string path, string content)
    {
        await File.WriteAllTextAsync(repository.PathFor(path), content, new UTF8Encoding(false));
        await repository.GitAsync("add", "--", path);
        await repository.GitAsync("-c", "user.name=Controlled test", "-c", "user.email=controlled@example.invalid", "-c", "commit.gpgsign=false", "commit", "--no-verify", "--quiet", "-m", "Controlled observed version");
        return (await repository.GitAsync("rev-parse", "HEAD")).Trim();
    }
    private static async Task<IReadOnlyList<RecordedEvent>> GitEvents(RelateMindStore store) =>
        (await store.ReadEventsAsync(0, 100, default)).Items.Where(row => row.Event.Kind == SceneKind.ArtifactCommitObserved).ToArray();
    private static async Task AwaitGit(Func<bool> ready, CancellationToken ct)
    { while (!ready()) await Task.Delay(50, ct); }

    private sealed class GitWatchFixture(WorkspaceInitializationTests.Repository repository, RelateProcess process, RelateMindStore store,
        GitFaultStore port, MindHost host, HandoffAttempt attempt) : IAsyncDisposable
    {
        public WorkspaceInitializationTests.Repository Repository { get; } = repository;
        public RelateMindStore Store { get; } = store;
        public GitFaultStore Port { get; } = port;
        public HandoffService Service => host.Handoffs!;
        public HandoffAttempt Attempt { get; } = attempt;
        public HttpClient RecipientClient()
        {
            var client = new HttpClient { BaseAddress = host.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", GitRecipientToken); return client;
        }
        public static async Task<GitWatchFixture> Open(bool enabled = true, bool files = true, int maxGitObservations = 1024, CancellationToken observationCancellation = default)
        {
            var root = RepositoryRoot(); var repository = await OwnedSourceRepositoryAsync(root, default);
            RelateProcess? process = null; RelateMindStore? store = null; MindHost? host = null;
            try
            {
                await File.WriteAllTextAsync(repository.PathFor(".gitattributes"), "* -text\n", new UTF8Encoding(false));
                await GitCommitFile(repository, "baseline.txt", "controlled baseline\n");
                await repository.GitAsync("add", "--", ".gitattributes");
                await repository.GitAsync("-c", "user.name=Controlled test", "-c", "user.email=controlled@example.invalid", "-c", "commit.gpgsign=false", "commit", "--no-verify", "--quiet", "-m", "Controlled raw byte attributes");
                process = await RelateProcess.StartAsync(new(FindBinary(root), repository.PathFor(".relate/git-observer-store")));
                store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: new("Controlled Git watcher",
                    [new(GitTask, GitGoal)], [new(HarnessId.Copilot, "GitHub Copilot"), new(HarnessId.ClaudeCode, "Claude Code")])));
                var donor = new SceneEvent(0, "fixture:git-donor", DateTimeOffset.UtcNow, Workspace, "donor", HarnessId.Copilot,
                    SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { Task = new { id = GitTask } }));
                await store.RecordAsync(donor, new(Workspace, "donor", HarnessId.Copilot, "controlled-fixture", Observed.Observed, EventCapabilities.Lifecycle), default);
                var port = new GitFaultStore(store);
                host = await MindHost.StartAsync(port, new(Workspace,
                    [new("controlled-git-donor-token", "git-donor", "donor", HarnessId.Copilot, canUseTools: true),
                     new(GitRecipientToken, "git-recipient", "recipient", HarnessId.ClaudeCode, canUseTools: true)])
                { Handoff = new(repository.Workspace, GitTask, GitGoal, "git-recipient", ["donor"], _ => true)
                    { AllowFileObservations = files, AllowGitObservations = enabled, MaxGitObservations = maxGitObservations, GitObservationCancellation = observationCancellation } });
                var service = host.Handoffs!; var attempt = await service.CaptureAsync("donor", "Controlled component Git observation.");
                await service.AuthorizeAsync(attempt); await service.AdmitLaunchAsync(attempt); await service.ObserveStartedAsync(attempt, DateTimeOffset.UtcNow);
                return new(repository, process, store, port, host, attempt);
            }
            catch
            {
                try { if (host is not null) await host.DisposeAsync(); }
                finally { try { if (store is not null) await store.DisposeAsync(); } finally { try { if (process is not null) await process.DisposeAsync(); } finally { await repository.DisposeAsync(); } } }
                throw;
            }
        }
        public async ValueTask DisposeAsync()
        {
            try { await host.DisposeAsync(); }
            finally { try { await Store.DisposeAsync(); } finally { try { await process.DisposeAsync(); } finally { await Repository.DisposeAsync(); } } }
        }
    }

    // Faults alter acknowledgements around an actual Relate append; this wrapper is not a fake ledger.
    private sealed class GitFaultStore(IMindStore inner) : IMindStore
    {
        public ConcurrentQueue<SceneEvent> GitRequests { get; } = new();
        public Func<SceneEvent, CancellationToken, Task>? BeforeRecord { get; set; }
        public Func<SceneEvent, RecordedEvent, Task>? AfterRecord { get; set; }
        public Func<RecordedEvent, RecordedEvent>? Alter { get; set; }
        public async Task<RecordedEvent> RecordAsync(SceneEvent e, EventContext context, CancellationToken ct)
        {
            if (e.Kind == SceneKind.ArtifactCommitObserved) GitRequests.Enqueue(e);
            if (BeforeRecord is not null) await BeforeRecord(e, ct);
            var saved = await inner.RecordAsync(e, context, ct); if (AfterRecord is not null) await AfterRecord(e, saved);
            return Alter is null ? saved : Alter(saved);
        }
        public Task<Packet> ReadDecisionAsync(SessionRef s, string key, CancellationToken ct) => inner.ReadDecisionAsync(s, key, ct);
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? task, CancellationToken ct) => inner.ListDecisionsAsync(task, ct);
        public Task<Evidence> ReadEvidenceAsync(string check, CancellationToken ct) => inner.ReadEvidenceAsync(check, ct);
        public Task<Revision> ProposeRevisionAsync(SessionRef s, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => inner.ProposeRevisionAsync(s, key, text, evidence, ct);
        public Task<Revision> ApproveRevisionAsync(string id, InteractionRef words, CancellationToken ct) => inner.ApproveRevisionAsync(id, words, ct);
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => inner.FindStaleAsync(key, ct);
        public Task<IReadOnlyList<Provenance>> TraceAsync(string check, CancellationToken ct) => inner.TraceAsync(check, ct);
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revision, CancellationToken ct) => inner.FindRecipientsAsync(revision, ct);
        public Task<EventPage> ReadEventsAsync(long after, int size, CancellationToken ct) => inner.ReadEventsAsync(after, size, ct);
    }
}
