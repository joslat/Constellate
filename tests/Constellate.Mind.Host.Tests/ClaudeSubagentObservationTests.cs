using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class ClaudeSubagentObservationTests
{
    private static readonly DateTimeOffset Attached = new(2026, 11, 18, 10, 0, 0, TimeSpan.Zero);
    private static SourceRegistration Observer(string owner = "observer", string native = "native-root") =>
        new("synthetic-" + owner + "-secret", owner, "root", HarnessId.ClaudeCode) { SubagentObserver = new(native, Attached) };
    private static Dictionary<string, object> Hook(string invocation = "one", string kind = "SubagentStart", string agent = "native-child") => new()
    {
        ["invocationId"] = invocation, ["nativeRootId"] = "native-root", ["event"] = kind, ["nativeAgentId"] = agent,
        ["observedAt"] = Attached.AddMinutes(1).ToString("O")
    };
    [Fact]
    public async Task ModelCredentialCannotInvokeTheDedicatedObserverRoute()
    {
        var store = new LedgerDouble();
        await using var host = await MindHost.StartAsync(store, new("workspace",
            [new("synthetic-model-secret", "model", "root", HarnessId.ClaudeCode, canUseTools: true)]));
        using var client = new HttpClient { BaseAddress = host.Address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "synthetic-model-secret");
        using var response = await client.PostAsync("hooks/claude/subagents", new StringContent("""
            {"invocationId":"invocation-one","nativeRootId":"native-root","event":"SubagentStart","nativeAgentId":"native-child","observedAt":"2026-11-18T10:01:00Z"}
            """, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, store.Calls);
    }

    [Fact]
    public async Task StartRetryAndResumeUseActualReceiptsAndHostDerivedBindings()
    {
        var port = new ObserverPort(); var observer = Observer();
        await using var host = await MindHost.StartAsync(port, new("workspace", [observer]));
        using var client = Client(host);
        var hook = Hook(); hook["agentType"] = "Explore";
        var first = await Post(client, hook); var retry = await Post(client, hook);
        Assert.Equal(first.Group.Receipt, retry.Group.Receipt); Assert.Equal(first.Observation.Receipt, retry.Observation.Receipt);
        Assert.Equal(Attached, first.Group.Event.At); Assert.Equal(Attached.AddMinutes(1), first.Observation.Event.At);
        Assert.Equal("observed-subagents-v1", first.Observation.Event.Payload.GetProperty("runProtocol").GetString());
        var group = Id("subagent-group", "workspace", "observer", "root", "native-root");
        var member = Id("subagent-member", "workspace", "observer", "root", "native-root", "native-child");
        Assert.Equal(group, first.Group.Event.Payload.GetProperty("Run").GetProperty("id").GetString());
        Assert.Equal(member, first.Observation.Event.Payload.GetProperty("Member").GetProperty("id").GetString());
        Assert.Equal(Id("subagent-hook", "workspace", "observer", "root", "one"), first.Observation.Event.SourceId);
        Assert.Equal("Explore", first.Observation.Event.Payload.GetProperty("Member").GetProperty("role").GetString());
        var stop = await Post(client, Hook("two", "SubagentStop"));
        var resumed = await Post(client, Hook("three"));
        Assert.NotEqual(first.Observation.Event.SourceId, resumed.Observation.Event.SourceId);
        Assert.Equal(member, stop.Observation.Event.Payload.GetProperty("Member").GetProperty("id").GetString());
        Assert.Equal(member, resumed.Observation.Event.Payload.GetProperty("Member").GetProperty("id").GetString());
        Assert.Equal(4, port.Events.Count); Assert.DoesNotContain(port.Events, item => item.Event.Kind == SceneKind.RunEnded);
        Assert.All(port.Contexts, context => Assert.Equal(EventCapabilities.Runs | EventCapabilities.HostIdentity, context.Capabilities));
        Assert.Contains(port.Contexts, context => context.Run == new RunEventBinding(group, member));
        Assert.DoesNotContain(port.Events, item => item.Event.Kind is SceneKind.SessionStarted or SceneKind.SessionEnded or SceneKind.ToolReturned or SceneKind.InputAnswered);
    }

    [Fact]
    public async Task ConcurrentFirstStartsAndHostReopenKeepTheSameAttachmentIntent()
    {
        var port = new ObserverPort(); var observer = Observer();
        var host = await MindHost.StartAsync(port, new("workspace", [observer]));
        try
        {
            using var client = Client(host);
            var results = await Task.WhenAll(Enumerable.Range(0, 12).Select(index => Post(client, Hook("invocation-" + index, agent: "child-" + index % 3))));
            Assert.Single(results.Select(result => result.Group.Receipt).Distinct()); Assert.Equal(13, port.Events.Count);
            Assert.Equal(3, results.Select(result => result.Observation.Event.Payload.GetProperty("Member").GetProperty("id").GetString()).Distinct().Count());
        }
        finally { await host.DisposeAsync(); }
        await using var reopened = await MindHost.StartAsync(port, new("workspace", [Observer()]));
        using var second = Client(reopened);
        var replayed = await Post(second, Hook("invocation-0", agent: "child-0"));
        Assert.Equal(13, port.Events.Count); Assert.Equal(Attached, replayed.Group.Event.At);
        Assert.Equal(port.Events[0].Receipt, replayed.Group.Receipt);
    }

    [Theory]
    [InlineData("SubagentStop")]
    [InlineData("SubagentStart")]
    public async Task ChangingTheBodyForAnInvocationCannotCreateAnotherIdentity(string kind)
    {
        var port = new ObserverPort(); await using var host = await MindHost.StartAsync(port, new("workspace", [Observer()]));
        using var client = Client(host); await Post(client, Hook());
        var changed = Hook(kind: kind); changed["agentType"] = "changed";
        if (kind == "SubagentStop") changed.Remove("agentType");
        using var response = await client.PostAsJsonAsync("hooks/claude/subagents", changed);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(2, port.Events.Count);
    }

    [Theory]
    [InlineData("nativeRootId")]
    [InlineData("Run")]
    [InlineData("Member")]
    [InlineData("transcript_path")]
    [InlineData("EventContext")]
    [InlineData("runProtocol")]
    [InlineData("event")]
    [InlineData("observedAt")]
    [InlineData("invocationId")]
    public async Task InvalidOrUnboundInputCannotReachTheStore(string field)
    {
        var port = new ObserverPort(); await using var host = await MindHost.StartAsync(port, new("workspace", [Observer()]));
        using var client = Client(host); var input = Hook();
        input[field] = field switch { "event" => "RunEnded", "observedAt" => "2026-11-18", "invocationId" => "", _ => "not-authority" };
        using var response = await client.PostAsJsonAsync("hooks/claude/subagents", input);
        Assert.Equal(field == "nativeRootId" ? HttpStatusCode.Forbidden : HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(port.Contexts); Assert.Empty(port.Events);
    }

    [Fact]
    public async Task StopBeforeAStartDoesNotCreateAGroupOrMember()
    {
        var port = new ObserverPort(); var observer = Observer(); await using var host = await MindHost.StartAsync(port, new("workspace", [observer]));
        using var client = Client(host);
        using var stop = await client.PostAsJsonAsync("hooks/claude/subagents", Hook(kind: "SubagentStop"));
        Assert.Equal(HttpStatusCode.NotFound, stop.StatusCode);
        Assert.Empty(port.Events); Assert.Empty(port.Contexts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PositiveRootCloseBeforeAStartDurablySealsTheEmptyGroup(bool reopen)
    {
        var port = new ObserverPort(); var observer = Observer();
        var host = await MindHost.StartAsync(port, new("workspace", [observer]));
        try
        {
            var closed = await host.ObserveSubagentRootClosedAsync(observer, Attached.AddMinutes(2));
            Assert.NotNull(closed); Assert.Equal(SceneKind.RunEnded, closed.Event.Kind);
            if (reopen)
            {
                await host.DisposeAsync(); observer = Observer();
                host = await MindHost.StartAsync(port, new("workspace", [observer]));
            }
            Assert.Equal(closed.Receipt, (await host.ObserveSubagentRootClosedAsync(observer, Attached.AddMinutes(2)))!.Receipt);
            using var client = Client(host);
            using var late = await client.PostAsJsonAsync("hooks/claude/subagents", Hook("late"));
            Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
            Assert.Equal(new[] { SceneKind.RunStarted, SceneKind.RunEnded }, port.Events.Select(item => item.Event.Kind));
            Assert.Equal(Attached, port.Events[0].Event.At);
            Assert.DoesNotContain(port.Events, item => item.Event.Payload.TryGetProperty("Member", out _));
        }
        finally { await host.DisposeAsync(); }
    }

    [Fact]
    public async Task StartQueuedBehindPositiveRootCloseCannotOpenAnAppliedMember()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var port = new ObserverPort { BeforeNextAccess = async () => { entered.SetResult(); await release.Task; } };
        var observer = Observer();
        var adapter = new ClaudeSubagentObservations(port, new MindDispatcher(port, "workspace"), "workspace", [observer]);
        var close = adapter.RootClosedAsync(observer, Attached.AddMinutes(2), default);
        Task<ClaudeSubagentObservationReceipt>? start = null;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            start = adapter.ObserveAsync(observer, JsonSerializer.SerializeToElement(Hook("queued")), default);
            Assert.False(start.IsCompleted); // Root close owns the observer gate before this start is admitted.
            release.SetResult();
            await close.WaitAsync(TimeSpan.FromSeconds(10));
            var error = await Assert.ThrowsAsync<MindStoreException>(() => start.WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.Equal(MindStoreError.Conflict, error.Error);
            Assert.NotNull(await close);
            Assert.Equal(new[] { SceneKind.RunStarted, SceneKind.RunEnded }, port.Events.Select(item => item.Event.Kind));
        }
        finally
        {
            release.TrySetResult();
            try { await Task.WhenAll(start is null ? [close] : new Task[] { close, start }); }
            catch (MindStoreException) { } // Join the original rejected operation even if an assertion failed.
        }
    }

    [Theory]
    [InlineData(SceneKind.RunStarted)]
    [InlineData(SceneKind.RunMemberStarted)]
    public async Task LostReceiptRetriesTheSameIntentsWithoutANewGroupTimestamp(SceneKind lost)
    {
        var port = new ObserverPort { LoseNextReceipt = lost }; await using var host = await MindHost.StartAsync(port, new("workspace", [Observer()]));
        using var client = Client(host); var input = Hook();
        using var missing = await client.PostAsJsonAsync("hooks/claude/subagents", input);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, missing.StatusCode);
        var result = await Post(client, input);
        Assert.Equal(2, port.Events.Count); Assert.Equal(Attached, result.Group.Event.At);
        Assert.Equal(port.Events.Single(item => item.Event.Kind == SceneKind.RunMemberStarted).Receipt, result.Observation.Receipt);
    }

    [Fact]
    public async Task StoreRejectionLeavesTheOriginalGroupAndNeverSynthesizesAMemberStartForAStop()
    {
        var port = new ObserverPort(); await using var host = await MindHost.StartAsync(port, new("workspace", [Observer()]));
        using var client = Client(host); await Post(client, Hook());
        port.RejectNext = SceneKind.RunMemberEnded;
        using var response = await client.PostAsJsonAsync("hooks/claude/subagents", Hook("unknown-stop", "SubagentStop", "unknown-agent"));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode); Assert.Equal(2, port.Events.Count);
        Assert.Equal(SceneKind.RunMemberEnded, port.ContextEvents[^1].Kind);
    }

    [Fact]
    public async Task OnlyAnExplicitInProcessRootCloseEndsTheGroupAndItsRetryIsImmutable()
    {
        var port = new ObserverPort(); var observer = Observer(); await using var host = await MindHost.StartAsync(port, new("workspace", [observer]));
        using var client = Client(host); var first = await Post(client, Hook()); var stop = await Post(client, Hook("stop", "SubagentStop"));
        Assert.DoesNotContain(port.Events, item => item.Event.Kind == SceneKind.RunEnded);
        var closed = await host.ObserveSubagentRootClosedAsync(observer, Attached.AddMinutes(2)); Assert.NotNull(closed);
        Assert.Equal(SceneKind.RunEnded, closed.Event.Kind); Assert.Equal(Attached.AddMinutes(2), closed.Event.At);
        Assert.Equal(closed.Receipt, (await host.ObserveSubagentRootClosedAsync(observer, Attached.AddMinutes(2)))!.Receipt);
        Assert.Equal(first.Observation.Receipt, (await Post(client, Hook())).Observation.Receipt);
        Assert.Equal(stop.Observation.Receipt, (await Post(client, Hook("stop", "SubagentStop"))).Observation.Receipt);
        var changed = await Assert.ThrowsAsync<MindStoreException>(() => host.ObserveSubagentRootClosedAsync(observer, Attached.AddMinutes(3)));
        Assert.Equal(MindStoreError.Conflict, changed.Error);
        var foreign = await Assert.ThrowsAsync<MindStoreException>(() => host.ObserveSubagentRootClosedAsync(Observer(), Attached.AddMinutes(2)));
        Assert.Equal(MindStoreError.Forbidden, foreign.Error);
    }

    [Theory]
    [InlineData("model")]
    [InlineData("copilot")]
    [InlineData("sessionless")]
    [InlineData("capability")]
    public async Task ObserverConfigurationCannotAlsoBeModelOrPublicEventAuthority(string invalid)
    {
        var port = new ObserverPort();
        var registration = new SourceRegistration("synthetic-observer-secret", "observer", invalid == "sessionless" ? null : "root",
            invalid == "copilot" ? HarnessId.Copilot : HarnessId.ClaudeCode,
            invalid == "capability" ? EventCapabilities.Lifecycle : EventCapabilities.None, invalid == "model") { SubagentObserver = new("native-root", Attached) };
        await Assert.ThrowsAsync<ArgumentException>(() => MindHost.StartAsync(port, new("workspace", [registration])));
        Assert.Empty(port.Events);
    }

    [Fact]
    public async Task GenericIngressAndToolsCannotAcquireRunProjectionFromObserverConfiguration()
    {
        var port = new ObserverPort(); await using var host = await MindHost.StartAsync(port, new("workspace", [Observer()]));
        using var client = Client(host);
        using var tool = await client.PostAsJsonAsync("tools/read_decision", new { key = "rule" });
        Assert.Equal(HttpStatusCode.Forbidden, tool.StatusCode);
        var observed = new SceneEvent(0, "caller-selected", Attached, "workspace", "root", HarnessId.ClaudeCode, SceneKind.RunStarted, Observed.Observed,
            JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = "caller-group", origin = "derived-session-group" } }));
        using var raw = await client.PostAsync("events", new StringContent(SceneEventJson.Serialize(observed), Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, raw.StatusCode);
        Assert.Equal(ProjectionDisposition.RawOnly, (await raw.Content.ReadFromJsonAsync<RecordedEvent>(SceneEventJson.Options))!.Metadata.Projection);
        Assert.Null(Assert.Single(port.Contexts).Run);
    }

    [Fact]
    public async Task ReopenedStopAndPositiveRootCloseRevalidateTheOriginalGroup()
    {
        var port = new ObserverPort();
        await using (var first = await MindHost.StartAsync(port, new("workspace", [Observer()])))
        { using var client = Client(first); await Post(client, Hook()); }
        var observer = Observer(); await using var reopened = await MindHost.StartAsync(port, new("workspace", [observer]));
        using var second = Client(reopened); var stop = await Post(second, Hook("stop", "SubagentStop"));
        Assert.Equal(port.Events[0].Receipt, stop.Group.Receipt);
        Assert.NotNull(await reopened.ObserveSubagentRootClosedAsync(observer, Attached.AddMinutes(2)));
        Assert.Equal(4, port.Events.Count);
    }

    [Fact]
    public async Task ReopeningCannotRecalculateTheOriginalAttachmentTimestamp()
    {
        var port = new ObserverPort();
        await using (var first = await MindHost.StartAsync(port, new("workspace", [Observer()])))
        { using var client = Client(first); await Post(client, Hook()); }
        var changed = new SourceRegistration("synthetic-observer-secret", "observer", "root", HarnessId.ClaudeCode)
            { SubagentObserver = new("native-root", Attached.AddSeconds(1)) };
        await using var second = await MindHost.StartAsync(port, new("workspace", [changed])); using var replay = Client(second);
        using var response = await replay.PostAsJsonAsync("hooks/claude/subagents", Hook());
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(2, port.Events.Count);
    }

    [Theory]
    [InlineData("source")]
    [InlineData("how")]
    [InlineData("time")]
    [InlineData("raw")]
    public async Task ChangedStoreReceiptsNeverBecomeSuccessfulObserverResponses(string fault)
    {
        var port = new ObserverPort { Alter = receipt => fault switch
        {
            "source" => receipt with { Receipt = receipt.Receipt with { SourceId = "wrong-source" } },
            "how" => receipt with { Event = receipt.Event with { How = Observed.Reported } },
            "time" => receipt with { Event = receipt.Event with { At = receipt.Event.At.AddSeconds(1) } },
            _ => receipt with { Metadata = receipt.Metadata with { Projection = ProjectionDisposition.RawOnly } }
        } };
        await using var host = await MindHost.StartAsync(port, new("workspace", [Observer()])); using var client = Client(host);
        using var response = await client.PostAsJsonAsync("hooks/claude/subagents", Hook());
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode); Assert.Single(port.Events);
    }

    [Fact]
    public async Task DifferentObserverBindingsCannotSelectTheSameCanonicalChildAndNativeIdsAreNotCredentials()
    {
        var port = new ObserverPort();
        await using var host = await MindHost.StartAsync(port, new("workspace", [Observer(), Observer("other")]));
        using var first = Client(host); var one = await Post(first, Hook());
        using var second = Client(host); second.DefaultRequestHeaders.Authorization = new("Bearer", "synthetic-other-secret");
        var two = await Post(second, Hook());
        Assert.NotEqual(one.Group.Event.SourceId, two.Group.Event.SourceId);
        Assert.NotEqual(one.Observation.Event.Payload.GetProperty("Member").GetProperty("id").GetString(), two.Observation.Event.Payload.GetProperty("Member").GetProperty("id").GetString());
        second.DefaultRequestHeaders.Authorization = new("Bearer", "native-child");
        using var denied = await second.PostAsJsonAsync("hooks/claude/subagents", Hook("unregistered"));
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode); Assert.Equal(4, port.Events.Count);
    }

    private static string Id(string kind, params string[] parts) => "host:" + kind + ":" + Convert.ToHexStringLower(SHA256.HashData(
        Encoding.UTF8.GetBytes(string.Concat(parts.Select(part => Encoding.UTF8.GetByteCount(part) + ":" + part)))));
    private static HttpClient Client(MindHost host)
    {
        var client = new HttpClient { BaseAddress = host.Address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "synthetic-observer-secret"); return client;
    }
    private static async Task<ClaudeSubagentObservationReceipt> Post(HttpClient client, object input)
    {
        using var response = await client.PostAsJsonAsync("hooks/claude/subagents", input);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ClaudeSubagentObservationReceipt>(SceneEventJson.Options); Assert.NotNull(result);
        Assert.Equal(ProjectionDisposition.Applied, result.Group.Metadata.Projection); Assert.Equal(ProjectionDisposition.Applied, result.Observation.Metadata.Projection);
        return result;
    }

    // A recording boundary probe backed by the existing test ledger, not the SG2 graph projector.
    // Controlled store failures verify Host behavior; real membership/ownership/after-end projection is A's integration evidence.
    private sealed class ObserverPort : IMindStore
    {
        private readonly LedgerDouble ledger = new();
        internal List<EventContext> Contexts { get; } = [];
        internal List<SceneEvent> ContextEvents { get; } = [];
        internal IReadOnlyList<RecordedEvent> Events => ledger.Events;
        internal SceneKind? LoseNextReceipt { get; init; }
        internal SceneKind? RejectNext { get; set; }
        internal Func<RecordedEvent, RecordedEvent>? Alter { get; init; }
        internal Func<Task>? BeforeNextAccess { get; set; }
        private bool lost;
        public async Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct)
        {
            await BeforeAccessAsync();
            Contexts.Add(context); ContextEvents.Add(observed);
            if (RejectNext == observed.Kind) { RejectNext = null; throw new MindStoreException(MindStoreError.NotFound, "Controlled missing membership."); }
            // Model only the durable closed-group guard needed by Host lifecycle tests; exact retries precede it.
            if (observed.Kind is SceneKind.RunMemberStarted or SceneKind.RunMemberEnded &&
                !Events.Any(item => item.Event.SourceId == observed.SourceId) && Events.Any(item => item.Event.Kind == SceneKind.RunEnded &&
                    item.Event.Payload.GetProperty("Run").GetProperty("id").GetString() == context.Run?.RunId))
                throw new MindStoreException(MindStoreError.Conflict, "Controlled closed group.");
            var result = await ledger.RecordAsync(observed, context, ct);
            if (!lost && LoseNextReceipt == observed.Kind) { lost = true; throw new IOException("Controlled receipt loss."); }
            return Alter is null ? result : Alter(result);
        }
        public async Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct)
        { await BeforeAccessAsync(); return await ledger.ReadEventsAsync(afterSeq, pageSize, ct); }
        private async Task BeforeAccessAsync()
        {
            var before = BeforeNextAccess; BeforeNextAccess = null;
            if (before is not null) await before();
        }
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
    }
}
