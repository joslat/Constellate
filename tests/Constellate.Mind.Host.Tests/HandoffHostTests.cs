using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using ModelContextProtocol.Client;
using Xunit;

namespace Constellate.Mind.Host.Tests;

/// <summary>Controlled lifecycle/native-proof callbacks; actual HTTP/MCP and owned Git, no model or native harness.</summary>
public sealed class HandoffHostTests
{
    [Theory]
    [InlineData("extra-reader")]
    [InlineData("lifecycle-alias")]
    [InlineData("helper-alias")]
    [InlineData("file-capability")]
    [InlineData("same-harness")]
    public async Task RecipientConfigurationCannotGrantMutationOrShareItsScopedToolAuthority(string invalid)
    {
        var ledger = new LedgerDouble();
        var sources = new List<SourceRegistration>
        {
            new("controlled-donor-token-0123", "donor", "source", invalid == "same-harness" ? HarnessId.ClaudeCode : HarnessId.Copilot, canUseTools: true),
            new("controlled-recipient-token-0123", "recipient", "target", HarnessId.ClaudeCode,
                invalid == "file-capability" ? EventCapabilities.Files : EventCapabilities.None, canUseTools: true)
        };
        if (invalid == "extra-reader") sources.Add(new("controlled-extra-token-0123", "extra", "target", HarnessId.ClaudeCode, canUseTools: true));
        if (invalid is "lifecycle-alias" or "helper-alias") sources.Add(new("controlled-extra-token-0123", "extra", "target", HarnessId.ClaudeCode,
            invalid == "lifecycle-alias" ? EventCapabilities.Lifecycle : EventCapabilities.None));
        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await using var host = await MindHost.StartAsync(ledger, new("checkpoint-lab", sources)
            { Handoff = new(Path.GetFullPath("."), "task-import", "Task goal.", "recipient", ["source"], _ => true) });
        });
        Assert.Equal(0, ledger.Calls);
    }

    [Fact]
    public async Task ConditionalCatalogueAndExactContextPrecedeIndependentRuleReadsAndConfirmation()
    {
        await using var f = await Fixture.StartAsync();
        await using var recipient = await f.McpAsync("recipient-owner");
        await using var donor = await f.McpAsync("donor-owner");
        Assert.Equal(new[] { "read_decision", "read_handover" }, (await recipient.Client.ListToolsAsync()).Select(tool => tool.Name).Order(StringComparer.Ordinal));
        Assert.Equal(new[] { "list_decisions", "propose_revision", "read_decision", "read_evidence" }, (await donor.Client.ListToolsAsync()).Select(tool => tool.Name).Order(StringComparer.Ordinal));
        await f.Reject("recipient-owner", "tools/read_handover", new { task = "task-import" });
        await f.Reject("donor-owner", "tools/read_handover", new { task = "task-import" });
        foreach (var route in new[] { "events", "checks", "projects/checkpoint-lab/profile", "projects/checkpoint-lab/recall", "projects/checkpoint-lab/remember" })
            await f.Reject("recipient-owner", route, new { });
        var attempt = await f.Service.CaptureAsync("donor", "  Edited note\r\n");
        Assert.DoesNotContain(f.Ledger.Events, record => record.Event.Kind == SceneKind.HandoffRequested);
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.AdmitLaunchAsync(attempt));
        await f.Service.AuthorizeAsync(attempt);
        await f.Reject("recipient-owner", "tools/read_handover", new { task = "task-import" });
        await f.Service.AdmitLaunchAsync(attempt);
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.AdmitLaunchAsync(attempt));
        await f.Service.ObserveStartedAsync(attempt, DateTimeOffset.UtcNow);
        await f.Reject("recipient-owner", "tools/read_decision", new { key = "rule.one" });
        await f.Reject("recipient-owner", "tools/read_handover", new { task = "other-task" });
        await f.Reject("recipient-owner", "tools/propose_revision", new { key = "rule.one", text = "Do not write this.", evidence = Array.Empty<object>() });
        var context = await f.Post<HandoffContext>("recipient-owner", "tools/read_handover", new { task = "task-import" });
        Assert.Equal("Resume the selected task safely.", context.Handoff.GetProperty("goal").GetString());
        Assert.Equal("  Edited note\r\n", context.Handoff.GetProperty("note").GetString());
        Assert.Equal(new[] { "rule.one", "rule.two" }, context.RequiredKeys);
        Assert.Equal(JsonValueKind.Null, context.Handoff.GetProperty("transcript").ValueKind);
        Assert.DoesNotContain(f.Ledger.Events, record => record.Event.Kind == SceneKind.SessionContinued);
        var repeat = await f.Post<HandoffContext>("recipient-owner", "tools/read_handover", new { task = "task-import" });
        Assert.Equal(context.ContextSourceId, repeat.ContextSourceId);
        Assert.Equal(context.RequiredKeys, repeat.RequiredKeys);
        Assert.Single(f.Ledger.Events, record => record.Event.Kind == SceneKind.ToolReturned);
        await f.Reject("recipient-owner", "tools/read_decision", new { key = "foreign.key" });
        var packets = new List<HandoffPacket>();
        foreach (var key in context.RequiredKeys)
        {
            var result = await recipient.Client.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = key });
            Assert.False(result.IsError);
            var block = Assert.Single(result.Content.OfType<ModelContextProtocol.Protocol.TextContentBlock>());
            var packet = JsonSerializer.Deserialize<Packet>(block.Text, SceneEventJson.Options)!;
            packets.Add(new(key, packet.Id));
        }
        Assert.DoesNotContain(f.Ledger.Events, record => record.Event.Kind == SceneKind.SessionContinued);
        await f.Service.ObserveEndedAsync(attempt, DateTimeOffset.UtcNow);
        await f.Reject("recipient-owner", "tools/read_handover", new { task = "task-import" });
        var continued = await f.Service.ConfirmNativeReadsAsync(attempt, context.ContextSourceId, packets);
        Assert.Equal(continued.Receipt, (await f.Service.ConfirmNativeReadsAsync(attempt, context.ContextSourceId, packets)).Receipt);
        Assert.Single(f.Ledger.Events, record => record.Event.Kind == SceneKind.SessionContinued);
        Assert.Equal(HandoffPhase.ReadConfirmed, f.Service.Status.Phase);
        Assert.True(f.Service.Status.RecipientEnded);
    }

    [Fact]
    public async Task LostAuthorizationAcknowledgementRetainsExactActionAndOneSlot()
    {
        var loseOnce = true;
        var port = new InterceptLedger { AfterRecord = (observed, _) =>
        {
            if (observed.Kind == SceneKind.HandoffRequested && loseOnce) { loseOnce = false; throw new IOException("controlled_ack_loss"); }
            return Task.CompletedTask;
        } };
        await using var f = await Fixture.StartAsync(port);
        var attempt = await f.Service.CaptureAsync("donor", "");
        await Assert.ThrowsAsync<IOException>(() => f.Service.AuthorizeAsync(attempt));
        var first = Assert.Single(f.Ledger.Events);
        Assert.Equal(HandoffPhase.Prepared, f.Service.Status.Phase);
        Assert.Equal(first.Receipt, (await f.Service.AuthorizeAsync(attempt)).Receipt);
        Assert.Single(f.Ledger.Events);
        Assert.Equal(first.Event.At, attempt.CapturedAt);
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.CaptureAsync("donor", "Different action"));
        Assert.DoesNotContain(f.Ledger.Events, record => record.Event.Kind == SceneKind.SessionStarted);
    }

    [Theory]
    [InlineData("raw-only")]
    [InlineData("source")]
    [InlineData("receipt")]
    public async Task UnmatchedOrRawStoreAcknowledgementCannotAuthorizeLaunch(string corruption)
    {
        var port = new InterceptLedger
        {
            Alter = saved => saved.Event.Kind != SceneKind.HandoffRequested ? saved : corruption switch
            {
                "raw-only" => saved with { Metadata = saved.Metadata with { Projection = ProjectionDisposition.RawOnly } },
                "source" => saved with { Event = saved.Event with { SourceId = "another-source" } },
                _ => saved with { Receipt = saved.Receipt with { Id = "" } }
            }
        };
        await using var f = await Fixture.StartAsync(port);
        var attempt = await f.Service.CaptureAsync("donor", "");
        Assert.Equal(MindStoreError.DataIntegrityError, (await Assert.ThrowsAsync<MindStoreException>(() => f.Service.AuthorizeAsync(attempt))).Error);
        Assert.Equal(HandoffPhase.Prepared, f.Service.Status.Phase);
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.AdmitLaunchAsync(attempt));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancellationOrCloseWaitsTheOriginalUncooperativeWriteAndCannotAuthorize(bool closeOwner)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var port = new InterceptLedger
        {
            AfterRecord = async (observed, _) =>
            {
                if (observed.Kind != SceneKind.HandoffRequested) return;
                entered.TrySetResult(); await release.Task.ConfigureAwait(false);
            }
        };
        await using var f = await Fixture.StartAsync(port);
        using var cancellation = new CancellationTokenSource();
        var attempt = await f.Service.CaptureAsync("donor", "Original");
        var original = f.Service.AuthorizeAsync(attempt, cancellation.Token);
        Task? closing = null;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellation.Token);
            if (closeOwner) closing = f.Service.DisposeAsync().AsTask(); else cancellation.Cancel();
            await Task.Delay(50);
            Assert.False(original.IsCompleted);
            if (closing is not null) Assert.False(closing.IsCompleted);
        }
        finally { release.TrySetResult(); }
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
        if (closing is not null) await closing;
        Assert.Equal(HandoffPhase.Prepared, f.Service.Status.Phase);
        Assert.False(f.Service.Status.RecipientEnded);
        Assert.Single(f.Ledger.Events); // The commit is real; cancellation makes acknowledgement unconfirmed.
    }

    [Fact]
    public async Task LaunchRechecksGitAndSourceQuiescenceWithoutStartingARecipient()
    {
        var ready = true;
        await using var f = await Fixture.StartAsync(quiescent: _ => ready);
        var attempt = await f.Service.CaptureAsync("donor", "");
        await f.Service.AuthorizeAsync(attempt);
        ready = false;
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.AdmitLaunchAsync(attempt));
        ready = true;
        await File.WriteAllTextAsync(f.Repository.PathFor("new-uncommitted.txt"), "controlled drift");
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.AdmitLaunchAsync(attempt));
        Assert.Equal(HandoffPhase.Authorized, f.Service.Status.Phase);
        Assert.DoesNotContain(f.Ledger.Events, record => record.Event.Kind == SceneKind.SessionStarted);
    }

    [Fact]
    public async Task SourceBecomingBusyAfterPreflightCannotConsumeLaunchAdmission()
    {
        var ready = true; var activateAfterObservation = false;
        bool Observe(string _)
        {
            var snapshot = ready;
            if (activateAfterObservation) { activateAfterObservation = false; ready = false; }
            return snapshot;
        }
        await using var f = await Fixture.StartAsync(quiescent: Observe);
        var attempt = await f.Service.CaptureAsync("donor", "");
        await f.Service.AuthorizeAsync(attempt);
        activateAfterObservation = true; // Source resumes just after preflight, before awaited Git work completes.
        await Assert.ThrowsAsync<MindStoreException>(() => f.Service.AdmitLaunchAsync(attempt));
        Assert.False(ready);
        Assert.Equal(HandoffPhase.Authorized, f.Service.Status.Phase);
        Assert.DoesNotContain(f.Ledger.Events, record => record.Event.Kind == SceneKind.SessionStarted);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LateRecipientReadCannotReturnSuccessAfterCallerCancellationOrOwnerClose(bool closeOwner)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var port = new InterceptLedger { AfterRead = async _ => { entered.TrySetResult(); await release.Task.ConfigureAwait(false); } };
        await using var f = await Fixture.StartAsync(port);
        var attempt = await f.Service.CaptureAsync("donor", "");
        await f.Service.AuthorizeAsync(attempt); await f.Service.AdmitLaunchAsync(attempt);
        await f.Service.ObserveStartedAsync(attempt, DateTimeOffset.UtcNow);
        await f.Post<HandoffContext>("recipient-owner", "tools/read_handover", new { task = "task-import" });
        using var cancellation = new CancellationTokenSource();
        var original = f.DirectReadAsync("rule.one", cancellation.Token); Task? closing = null;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellation.Token);
            if (closeOwner) closing = f.Service.DisposeAsync().AsTask(); else cancellation.Cancel();
            await Task.Delay(50);
            Assert.False(original.IsCompleted);
            if (closing is not null) Assert.False(closing.IsCompleted);
        }
        finally { release.TrySetResult(); }
        if (closeOwner)
        {
            var error = await Record.ExceptionAsync(() => original);
            Assert.True(error is OperationCanceledException or ObjectDisposedException, "A closed owned read must not return its committed packet as success.");
        }
        else await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
        if (closing is not null) await closing;
        Assert.Contains(f.Ledger.Deliveries, delivery => delivery.Session == "recipient");
        Assert.Equal(HandoffPhase.ContextIssued, f.Service.Status.Phase);
    }

    private sealed class Fixture(WorkspaceInitializationTests.Repository repository, LedgerDouble ledger, MindHost host,
        IMindStore port, SourceRegistration recipient) : IAsyncDisposable
    {
        public WorkspaceInitializationTests.Repository Repository => repository;
        public LedgerDouble Ledger => ledger;
        public HandoffService Service => host.Handoffs!;
        public Task<object> DirectReadAsync(string key, CancellationToken ct) => new MindDispatcher(port, "checkpoint-lab", Service)
            .CallAsync(recipient, "read_decision", JsonSerializer.SerializeToElement(new { key }), ct);
        public static async Task<Fixture> StartAsync(InterceptLedger? port = null, Func<string, bool>? quiescent = null)
        {
            var repository = await WorkspaceInitializationTests.Repository.CreateAsync();
            try
            {
                await File.WriteAllTextAsync(repository.PathFor("task.txt"), "Controlled task fixture.\n");
                await repository.GitAsync("add", "--", "task.txt");
                await repository.GitAsync("-c", "user.name=Controlled test", "-c", "user.email=controlled@example.invalid", "-c", "commit.gpgsign=false", "commit", "--no-verify", "-m", "Controlled hand-over baseline");
                port ??= new(); var ledger = port.Inner; ledger.Sessions.Add("donor");
                await ledger.ProposeRevisionAsync(new("checkpoint-lab", "donor"), "rule.one", "First literal rule.", [], default);
                await ledger.ProposeRevisionAsync(new("checkpoint-lab", "donor"), "rule.two", "Second literal rule.", [], default);
                var recipient = new SourceRegistration(Token("recipient-owner"), "recipient-owner", "recipient", HarnessId.ClaudeCode, canUseTools: true);
                var host = await MindHost.StartAsync(port, new("checkpoint-lab",
                    [new(Token("donor-owner"), "donor-owner", "donor", HarnessId.Copilot, canUseTools: true), recipient])
                { Handoff = new(repository.Workspace, "task-import", "Resume the selected task safely.", "recipient-owner", ["donor"], quiescent ?? (_ => true)) });
                return new(repository, ledger, host, port, recipient);
            }
            catch { await repository.DisposeAsync(); throw; }
        }
        private static string Token(string owner) => "controlled-handoff-secret-" + owner;
        public HttpClient Client(string owner)
        {
            var client = new HttpClient { BaseAddress = host.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(owner)); return client;
        }
        public async Task<McpConnection> McpAsync(string owner)
        {
            var http = Client(owner);
            var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(host.Address, "mcp") }, http);
            try { return new(http, transport, await McpClient.CreateAsync(transport)); }
            catch { await transport.DisposeAsync(); http.Dispose(); throw; }
        }
        public async Task<T> Post<T>(string owner, string route, object body)
        {
            using var client = Client(owner); using var response = await client.PostAsJsonAsync(route, body, SceneEventJson.Options);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return (await response.Content.ReadFromJsonAsync<T>(SceneEventJson.Options))!;
        }
        public async Task Reject(string owner, string route, object body)
        {
            using var client = Client(owner); using var response = await client.PostAsJsonAsync(route, body, SceneEventJson.Options);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        public async ValueTask DisposeAsync() { try { await host.DisposeAsync(); } finally { await repository.DisposeAsync(); } }
    }

    private sealed class McpConnection(HttpClient http, HttpClientTransport transport, McpClient client) : IAsyncDisposable
    {
        public McpClient Client => client;
        public async ValueTask DisposeAsync()
        {
            try { await client.DisposeAsync(); }
            finally { try { await transport.DisposeAsync(); } finally { http.Dispose(); } }
        }
    }

    private sealed class InterceptLedger : IMindStore
    {
        public LedgerDouble Inner { get; } = new();
        public Func<SceneEvent, RecordedEvent, Task>? AfterRecord { get; init; }
        public Func<RecordedEvent, RecordedEvent>? Alter { get; init; }
        public Func<Packet, Task>? AfterRead { get; init; }
        public async Task<RecordedEvent> RecordAsync(SceneEvent e, EventContext context, CancellationToken ct)
        { var saved = await Inner.RecordAsync(e, context, ct); if (AfterRecord is not null) await AfterRecord(e, saved); return Alter is null ? saved : Alter(saved); }
        public async Task<Packet> ReadDecisionAsync(SessionRef s, string key, CancellationToken ct)
        { var packet = await Inner.ReadDecisionAsync(s, key, ct); if (AfterRead is not null) await AfterRead(packet); return packet; }
        public Task<Revision> ProposeRevisionAsync(SessionRef s, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => Inner.ProposeRevisionAsync(s, key, text, evidence, ct);
        public Task<Revision> ApproveRevisionAsync(string id, InteractionRef words, CancellationToken ct) => Inner.ApproveRevisionAsync(id, words, ct);
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => Inner.FindStaleAsync(key, ct);
        public Task<IReadOnlyList<Provenance>> TraceAsync(string id, CancellationToken ct) => Inner.TraceAsync(id, ct);
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? task, CancellationToken ct) => Inner.ListDecisionsAsync(task, ct);
        public Task<Evidence> ReadEvidenceAsync(string id, CancellationToken ct) => Inner.ReadEvidenceAsync(id, ct);
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string id, CancellationToken ct) => Inner.FindRecipientsAsync(id, ct);
        public Task<EventPage> ReadEventsAsync(long after, int size, CancellationToken ct) => Inner.ReadEventsAsync(after, size, ct);
    }
}
