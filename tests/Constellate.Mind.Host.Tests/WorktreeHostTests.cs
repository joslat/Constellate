using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class WorktreeHostTests
{
    private const string Workspace = "checkpoint-lab";
    private static SourceRegistration Observer(WorktreeObservationBinding binding, string session = "root") =>
        new("synthetic-observer-secret", "observer", session, HarnessId.ClaudeCode)
        { WorktreeObserver = binding, ClaudeRootStop = new("native-root") };
    private static object Stop(bool active = false) => new { nativeRootId = "native-root", hook_event_name = "Stop", stop_hook_active = active };

    [Fact]
    public async Task DiscoveryUsesPhysicalCheckoutIdentityAndRetainsTheOriginalBranchTimeAndDetachedNull()
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        await repo.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "--allow-empty", "-m", "fixture");
        var linked = Path.Combine(repo.Root, "linked");
        await repo.GitAsync("worktree", "add", "--quiet", "-b", "feature", linked);
        var at = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(5.5));
        var home = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, at);
        var original = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, linked, at);
        Assert.NotEqual(home.Snapshot.Id, original.Snapshot.Id); Assert.Equal(home.Snapshot.Repository, original.Snapshot.Repository);
        var port = new StopPort(); var observer = Observer(original);
        await using var host = await MindHost.StartAsync(port, new(Workspace, [observer]) { WorktreeHome = repo.Workspace });
        var first = await host.ObserveWorktreeAsync(observer);
        await repo.GitAsync("-C", linked, "branch", "-m", "renamed");
        var retry = await host.ObserveWorktreeAsync(observer);
        Assert.Equal(first.Receipt, retry.Receipt); Assert.Equal("feature", retry.Event.Payload.GetProperty("Worktree").GetProperty("branch").GetString());
        Assert.True(retry.Event.At.EqualsExact(at));
        await repo.GitAsync("-C", linked, "checkout", "--quiet", "--detach");
        var detached = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, linked, at.AddMinutes(1));
        Assert.Null(detached.Snapshot.Branch); Assert.Equal(original.Snapshot.Id, detached.Snapshot.Id);
        var json = JsonSerializer.Serialize(original);
        Assert.DoesNotContain(repo.Root, json); Assert.DoesNotContain(repo.Root, original.ToString());
        Assert.Single(port.Ledger.Events);
    }

    [Fact]
    public async Task ForeignHomeMissingOrRepointedMetadataAndCopiedRegistrationCannotRecoverAReceipt()
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        await using var foreign = await WorkspaceInitializationTests.Repository.CreateAsync();
        var at = DateTimeOffset.UtcNow;
        await Assert.ThrowsAsync<MindStoreException>(() => WorktreeObservationBinding.DiscoverAsync(repo.Workspace, foreign.Workspace, at));
        var binding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, at);
        var port = new StopPort(); var observer = Observer(binding);
        await using var host = await MindHost.StartAsync(port, new(Workspace, [observer]) { WorktreeHome = repo.Workspace });
        await host.ObserveWorktreeAsync(observer);
        var copied = await Assert.ThrowsAsync<MindStoreException>(() => host.ObserveWorktreeAsync(Observer(binding)));
        Assert.Equal(MindStoreError.Forbidden, copied.Error);
        var calls = port.Ledger.Calls;
        var marker = repo.PathFor(".git"); var saved = repo.PathFor(".git-saved");
        Directory.Move(marker, saved);
        try
        {
            await Assert.ThrowsAsync<MindStoreException>(() => host.ObserveWorktreeAsync(observer));
            await File.WriteAllTextAsync(marker, "gitdir: " + foreign.PathFor(".git") + "\n");
            await Assert.ThrowsAsync<MindStoreException>(() => host.ObserveWorktreeAsync(observer));
            Assert.Equal(calls, port.Ledger.Calls);
        }
        finally { if (File.Exists(marker)) File.Delete(marker); Directory.Move(saved, marker); }
    }

    [Theory]
    [InlineData("user-stated")]
    [InlineData("tool-observed")]
    public async Task StopOnlyNotifiesApprovedCurrentStaleKeysAndNeverIssuesPacketsOrWords(string approvedBasis)
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var binding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, DateTimeOffset.UtcNow);
        var port = new StopPort(); var observer = Observer(binding);
        await using var host = await MindHost.StartAsync(port, new(Workspace, [observer]) { WorktreeHome = repo.Workspace });
        await port.StartAsync(); await host.ObserveWorktreeAsync(observer);
        port.Decisions = [Decision("changed", "approved", approvedBasis), Decision("pending", "proposed", "agent-inferred"), Decision("unchanged", "approved", "user-stated")];
        port.StaleKeys.Add("changed");
        var before = port.Ledger.Events.ToArray();
        using var client = Client(host);
        var response = await HostFixture.PostAsync<JsonElement>(client, "hooks/claude/stop", Stop());
        Assert.True(response.TryGetProperty("decision", out var decision)); Assert.Equal("block", decision.GetString());
        Assert.Equal("Shared rules changed. Call read_decision for each key in this JSON array: [\"changed\"].", response.GetProperty("reason").GetString());
        Assert.DoesNotContain("PRIVATE RULE WORDS", response.ToString()); Assert.DoesNotContain("revision-private", response.ToString());
        Assert.Equal(response.GetRawText(), (await HostFixture.PostAsync<JsonElement>(client, "hooks/claude/stop", Stop())).GetRawText());
        var queries = port.DecisionQueries;
        Assert.Equal("{}", (await HostFixture.PostAsync<JsonElement>(client, "hooks/claude/stop", Stop(true))).GetRawText());
        Assert.Equal(queries, port.DecisionQueries);
        port.StaleKeys.Clear();
        Assert.Equal("{}", (await HostFixture.PostAsync<JsonElement>(client, "hooks/claude/stop", Stop())).GetRawText());
        Assert.Equal(before.Select(item => item.Receipt), port.Ledger.Events.Select(item => item.Receipt));
        Assert.Empty(port.Ledger.Deliveries); Assert.Equal(0, port.ReadDecisionCalls);
    }

    [Theory]
    [InlineData("native")]
    [InlineData("child-event")]
    [InlineData("path")]
    [InlineData("session")]
    [InlineData("recursive-type")]
    public async Task InvalidStopInputCannotReachTheStore(string changed)
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var binding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, DateTimeOffset.UtcNow);
        var port = new StopPort(); var observer = Observer(binding);
        await using var host = await MindHost.StartAsync(port, new(Workspace, [observer]) { WorktreeHome = repo.Workspace });
        var body = new Dictionary<string, object> { ["nativeRootId"] = "native-root", ["hook_event_name"] = "Stop", ["stop_hook_active"] = false };
        body[changed switch { "native" => "nativeRootId", "child-event" => "hook_event_name", "recursive-type" => "stop_hook_active", _ => changed }] = "foreign";
        using var client = Client(host); using var result = await client.PostAsJsonAsync("hooks/claude/stop", body);
        Assert.Equal(changed == "native" ? HttpStatusCode.Forbidden : HttpStatusCode.BadRequest, result.StatusCode);
        Assert.Equal(0, port.Ledger.Calls); Assert.Empty(port.Ledger.Events);
    }

    [Theory]
    [InlineData("missing-root")]
    [InlineData("missing-checkout")]
    [InlineData("raw-root")]
    [InlineData("closed-root")]
    [InlineData("child")]
    public async Task StopRequiresCanonicalLiveRootAndItsAppliedCheckout(string missing)
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var binding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, DateTimeOffset.UtcNow);
        var port = new StopPort(); var observer = Observer(binding);
        await using var host = await MindHost.StartAsync(port, new(Workspace, [observer]) { WorktreeHome = repo.Workspace });
        if (missing != "missing-root") await port.StartAsync(missing == "raw-root");
        if (missing != "missing-checkout") await host.ObserveWorktreeAsync(observer);
        if (missing == "closed-root") await port.AddAsync(SceneKind.SessionEnded, new { });
        if (missing == "child") await port.AddAsync(SceneKind.RunMemberStarted, new { runProtocol = "observed-subagents-v1", Run = new { id = "group" }, Member = new { id = "root" } },
            EventCapabilities.Runs | EventCapabilities.HostIdentity, new("group", "root"), session: "parent");
        var before = port.Ledger.Events.Count;
        using var client = Client(host); using var response = await client.PostAsJsonAsync("hooks/claude/stop", Stop());
        Assert.Equal(missing == "missing-checkout" ? HttpStatusCode.Forbidden : HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0, port.DecisionQueries); Assert.Equal(before, port.Ledger.Events.Count);
    }

    [Fact]
    public async Task ClosureWhileStaleQueryIsHeldSuppressesNotificationWithoutWrites()
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var binding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, DateTimeOffset.UtcNow);
        var port = new StopPort(); var observer = Observer(binding);
        await using var host = await MindHost.StartAsync(port, new(Workspace, [observer]) { WorktreeHome = repo.Workspace });
        await port.StartAsync(); await host.ObserveWorktreeAsync(observer);
        port.Decisions = [Decision("changed", "approved", "user-stated")]; port.StaleKeys.Add("changed");
        port.BeforeStale = () => port.AddAsync(SceneKind.SessionEnded, new { });
        using var client = Client(host); using var response = await client.PostAsJsonAsync("hooks/claude/stop", Stop());
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(3, port.Ledger.Events.Count); Assert.Equal(0, port.ReadDecisionCalls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TooManyKeysOrEscapedReasonBytesFailClosedWithoutPretendingAllUpdatesFit(bool escaped)
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var binding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, DateTimeOffset.UtcNow);
        var port = new StopPort(); var observer = Observer(binding);
        await using var host = await MindHost.StartAsync(port, new(Workspace, [observer]) { WorktreeHome = repo.Workspace });
        await port.StartAsync(); await host.ObserveWorktreeAsync(observer);
        var keys = Enumerable.Range(0, escaped ? 7 : 17).Select(index => escaped ? new string('é', 240) + index : "changed-" + index).ToArray();
        port.Decisions = keys.Select(key => Decision(key, "approved", "user-stated")).ToArray();
        port.StaleKeys.UnionWith(keys);
        using var client = Client(host); using var response = await client.PostAsJsonAsync("hooks/claude/stop", Stop());
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.DoesNotContain("decision", await response.Content.ReadAsStringAsync());
        Assert.Equal(keys.Length, port.StaleKeys.Count); Assert.Equal(2, port.Ledger.Events.Count); Assert.Equal(0, port.ReadDecisionCalls);
    }

    [Fact]
    public async Task MissingStoreReplyKeepsStalenessAndARepeatedReadOnlyStopCanNotifyAgain()
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var binding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, DateTimeOffset.UtcNow);
        var port = new StopPort(); var observer = Observer(binding);
        await using var host = await MindHost.StartAsync(port, new(Workspace, [observer]) { WorktreeHome = repo.Workspace });
        await port.StartAsync(); await host.ObserveWorktreeAsync(observer);
        port.Decisions = [Decision("changed", "approved", "user-stated")]; port.StaleKeys.Add("changed");
        port.BeforeStale = () => throw new IOException("Controlled unavailable query.");
        using var client = Client(host);
        using var failed = await client.PostAsJsonAsync("hooks/claude/stop", Stop());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
        Assert.Equal("block", (await HostFixture.PostAsync<JsonElement>(client, "hooks/claude/stop", Stop())).GetProperty("decision").GetString());
        Assert.Single(port.StaleKeys); Assert.Equal(2, port.Ledger.Events.Count); Assert.Equal(0, port.ReadDecisionCalls);
    }

    [Fact]
    public async Task LostWorktreeReceiptRecoversTheOriginalSnapshotAndInvalidReceiptCannotBeAcknowledged()
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var binding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, DateTimeOffset.UtcNow);
        var port = new StopPort { LoseNextWorktreeReceipt = true }; var observer = Observer(binding);
        await using var host = await MindHost.StartAsync(port, new(Workspace, [observer]) { WorktreeHome = repo.Workspace });
        await Assert.ThrowsAsync<IOException>(() => host.ObserveWorktreeAsync(observer));
        var committed = Assert.Single(port.Ledger.Events);
        await repo.GitAsync("symbolic-ref", "HEAD", "refs/heads/new-label");
        Assert.Equal(committed.Receipt, (await host.ObserveWorktreeAsync(observer)).Receipt);
        port.AlterReceipt = result => result with { Event = result.Event with { At = result.Event.At.AddSeconds(1) } };
        Assert.Equal(MindStoreError.DataIntegrityError, (await Assert.ThrowsAsync<MindStoreException>(() => host.ObserveWorktreeAsync(observer))).Error);
        Assert.Single(port.Ledger.Events);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MismatchedEventSourceCannotConfirmCheckoutEvenWithItsOriginalReceipt(bool canonicalRead)
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        var binding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, DateTimeOffset.UtcNow);
        var port = new StopPort(); var observer = Observer(binding);
        await using var host = await MindHost.StartAsync(port, new(Workspace, [observer]) { WorktreeHome = repo.Workspace });
        await port.StartAsync(); var original = await host.ObserveWorktreeAsync(observer);
        if (canonicalRead)
        {
            port.AlterCheckoutReadSource = true;
            port.Decisions = [Decision("changed", "approved", "user-stated")]; port.StaleKeys.Add("changed");
            using var client = Client(host); using var response = await client.PostAsJsonAsync("hooks/claude/stop", Stop());
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal(0, port.DecisionQueries);
        }
        else
        {
            port.AlterReceipt = result => result with { Event = result.Event with { SourceId = "different-source" } };
            var error = await Assert.ThrowsAsync<MindStoreException>(() => host.ObserveWorktreeAsync(observer));
            Assert.Equal(MindStoreError.DataIntegrityError, error.Error);
        }
        Assert.Equal(original.Receipt, Assert.Single(port.Ledger.Events, item => item.Event.Kind == SceneKind.WorktreeObserved).Receipt);
        Assert.Equal(2, port.Ledger.Events.Count); Assert.Equal(0, port.ReadDecisionCalls);
    }

    [Fact]
    public async Task UnsafeOrOverlongLabelsAreRefusedRatherThanTruncatedAndLinkedCheckoutCannotBeTheHome()
    {
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync();
        await repo.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "--allow-empty", "-m", "fixture");
        var linked = Path.Combine(repo.Root, "linked"); await repo.GitAsync("worktree", "add", "--quiet", "-b", "feature", linked);
        await Assert.ThrowsAsync<MindStoreException>(() => WorktreeObservationBinding.DiscoverAsync(linked, linked, DateTimeOffset.UtcNow));
        await repo.GitAsync("symbolic-ref", "HEAD", "refs/heads/" + new string('x', 257));
        await Assert.ThrowsAsync<MindStoreException>(() => WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, DateTimeOffset.UtcNow));
    }

    private static DecisionSummary Decision(string key, string state, string basis) =>
        new(key, new("revision-private", "PRIVATE RULE WORDS", basis, state, DateTimeOffset.UtcNow, true), "PRIVATE RULE WORDS", false);
    private static HttpClient Client(MindHost host)
    {
        var client = new HttpClient { BaseAddress = host.Address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "synthetic-observer-secret"); return client;
    }

    [Fact]
    public async Task OrdinaryModelCredentialCannotNotifyAClaudeRootStop()
    {
        var store = new LedgerDouble();
        await using var host = await MindHost.StartAsync(store, new("workspace",
            [new("synthetic-model-secret", "model", "root", HarnessId.ClaudeCode, canUseTools: true)]));
        using var client = new HttpClient { BaseAddress = host.Address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "synthetic-model-secret");
        using var response = await client.PostAsJsonAsync("hooks/claude/stop",
            new { nativeRootId = "native-root", hook_event_name = "Stop", stop_hook_active = false });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, store.Calls);
    }

    private sealed class StopPort : IMindStore
    {
        internal LedgerDouble Ledger { get; } = new();
        internal IReadOnlyList<DecisionSummary> Decisions { get; set; } = [];
        internal HashSet<string> StaleKeys { get; } = [];
        internal int DecisionQueries { get; private set; }
        internal int ReadDecisionCalls { get; private set; }
        internal Func<Task>? BeforeStale { get; set; }
        internal bool LoseNextWorktreeReceipt { get; set; }
        internal Func<RecordedEvent, RecordedEvent>? AlterReceipt { get; set; }
        internal bool AlterCheckoutReadSource { get; set; }
        internal Task StartAsync(bool raw = false) => AddAsync(SceneKind.SessionStarted, new { }, raw ? EventCapabilities.None : EventCapabilities.Lifecycle);
        internal async Task AddAsync(SceneKind kind, object payload, EventCapabilities capabilities = EventCapabilities.Lifecycle, RunEventBinding? run = null, string session = "root")
        {
            var observed = new SceneEvent(0, "controlled-" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, Workspace, session, HarnessId.ClaudeCode,
                kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
            await Ledger.RecordAsync(observed, new(Workspace, session, HarnessId.ClaudeCode, "lifecycle", Observed.Observed, capabilities) { Run = run }, default);
        }
        public async Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct)
        {
            var result = await Ledger.RecordAsync(observed, context, ct);
            if (observed.Kind == SceneKind.WorktreeObserved && LoseNextWorktreeReceipt)
            { LoseNextWorktreeReceipt = false; throw new IOException("Controlled lost receipt."); }
            return AlterReceipt is null ? result : AlterReceipt(result);
        }
        public async Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct)
        {
            var page = await Ledger.ReadEventsAsync(afterSeq, pageSize, ct);
            return !AlterCheckoutReadSource ? page : page with { Items = page.Items.Select(item => item.Event.Kind == SceneKind.WorktreeObserved
                ? item with { Event = item.Event with { SourceId = "different-source" } } : item).ToArray() };
        }
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) { DecisionQueries++; return Task.FromResult(Decisions); }
        public async Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct)
        {
            if (BeforeStale is { } action) { BeforeStale = null; await action(); }
            return StaleKeys.Contains(key) ? [new("root", null, "old", "old-packet", [], [])] : [];
        }
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) { ReadDecisionCalls++; throw new NotSupportedException(); }
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef words, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
    }
}
