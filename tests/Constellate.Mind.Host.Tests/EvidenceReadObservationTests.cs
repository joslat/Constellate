using System.Collections;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class EvidenceReadObservationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [InlineData(null)]
    public async Task ActualMcpResponseRetainsExactAuthenticatedScopeAndNullableVerdict(bool? passed)
    {
        await using var fixture = await Fixture.StartAsync((id, _) => Task.FromResult(Result(id, passed)));
        var before = DateTimeOffset.UtcNow;
        var result = await fixture.ReadAsync("failed-check", new JsonObject
        { ["workspace"] = "forged-workspace", ["session"] = "forged-session", ["responseBuilt"] = true });
        Assert.False(result.IsError);
        var snapshot = fixture.Host.EvidenceReads;
        var fact = Assert.Single(snapshot.Items);
        Assert.True(snapshot.Available); Assert.False(snapshot.Overflowed);
        Assert.Equal(1, fact.Ordinal); Assert.Equal("observed-workspace", fact.Workspace); Assert.Equal("original-session", fact.Session);
        Assert.Equal("failed-check", fact.RequestedCheckId); Assert.Equal("failed-check", fact.ReturnedCheckId);
        Assert.Equal("importer-version", fact.ArtifactId); Assert.Equal(passed, fact.Passed); Assert.True(fact.ResponseBuilt);
        Assert.InRange(fact.At, before, DateTimeOffset.UtcNow);
        Assert.Equal("failed-check", result.StructuredContent!.Value.GetProperty("Check").GetProperty("Id").GetString());
        Assert.Equal(1, fixture.Store.Calls);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("store-fault")]
    [InlineData("serialization-fault")]
    [InlineData("wrong-check")]
    [InlineData("invalid-artifact")]
    [InlineData("null-check")]
    [InlineData("null-result")]
    public async Task UnsuccessfulOrInvalidEvidenceCannotSupplyResponseBuiltProof(string mode)
    {
        await using var fixture = await Fixture.StartAsync((id, _) => mode switch
        {
            "missing" => Task.FromException<Evidence>(new MindStoreException(MindStoreError.NotFound, "private missing details")),
            "store-fault" => Task.FromException<Evidence>(new IOException("private provider details")),
            "serialization-fault" => Task.FromResult(new Evidence(new Check(id, false, Missing: new ThrowingRows()), new("importer-version"))),
            "wrong-check" => Task.FromResult(Result("another-check", false)),
            "invalid-artifact" => Task.FromResult(new Evidence(new(id, false), new(" "))),
            "null-check" => Task.FromResult(new Evidence(null!, new("importer-version"))),
            _ => Task.FromResult<Evidence>(null!)
        });
        var result = await fixture.ReadAsync("failed-check");
        if (mode is "missing" or "store-fault" or "serialization-fault") Assert.True(result.IsError);
        else Assert.False(result.IsError); // Observation validation does not alter the existing tool response policy.
        Assert.Empty(fixture.Host.EvidenceReads.Items);
        Assert.True(fixture.Host.EvidenceReads.Available);
    }

    [Fact]
    public async Task AuthenticationAndToolAuthorityPrecedeReadsAndCallerFieldsCannotForgeObservation()
    {
        await using var fixture = await Fixture.StartAsync();
        foreach (var (token, expected) in new[] { ((string?)null, HttpStatusCode.Unauthorized), ("wrong-token-value", HttpStatusCode.Unauthorized), (Fixture.NoTools, HttpStatusCode.Forbidden) })
        {
            using var client = fixture.Http(token);
            using var response = await client.PostAsync("mcp", new StringContent("not json", Encoding.UTF8, "application/json"));
            Assert.Equal(expected, response.StatusCode);
        }
        var forged = await fixture.Client.CallToolAsync("read_evidence", new Dictionary<string, object?>
        { ["check"] = "failed-check", ["session"] = "original-session", ["responseBuilt"] = true });
        Assert.True(forged.IsError); Assert.Equal(0, fixture.Store.Calls); Assert.Empty(fixture.Host.EvidenceReads.Items);
        var legitimate = await fixture.ReadAsync("failed-check"); Assert.False(legitimate.IsError);
        Assert.Equal("original-session", Assert.Single(fixture.Host.EvidenceReads.Items).Session);
    }

    [Fact]
    public async Task HttpToolsAndOtherMcpToolsDoNotClaimMcpEvidenceResponseConstruction()
    {
        await using var fixture = await Fixture.StartAsync();
        using var http = fixture.Http(Fixture.Token);
        using var response = await http.PostAsJsonAsync("tools/read_evidence", new { check = "failed-check" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False((await fixture.Client.CallToolAsync("list_decisions", new Dictionary<string, object?> { ["task"] = "task" })).IsError);
        using var noAuditRoute = await http.PostAsJsonAsync("evidence-reads", new { check = "failed-check", responseBuilt = true });
        Assert.Equal(HttpStatusCode.NotFound, noAuditRoute.StatusCode);
        Assert.Empty(fixture.Host.EvidenceReads.Items);
        Assert.Equal(1, fixture.Store.Calls);
    }

    [Fact]
    public async Task CancellationObservedBeforeCompletedStoreResultCannotPublishSuccessfulProof()
    {
        var entered = Signal(); var cancelled = Signal(); var release = new TaskCompletionSource<Evidence>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = await Fixture.StartAsync(async (_, ct) =>
        {
            using var registration = ct.Register(() => cancelled.TrySetResult());
            entered.TrySetResult();
            return await release.Task; // Deliberately completes successfully after native request cancellation.
        });
        using var cancellation = new CancellationTokenSource();
        var request = fixture.ReadAsync("failed-check", ct: cancellation.Token);
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10)); cancellation.Cancel();
            await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally { release.TrySetResult(Result("failed-check", false)); }
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
        // Host disposal joins its active handler before inspecting the retained snapshot.
        await fixture.Host.DisposeAsync(); fixture.HostDisposed = true;
        Assert.Empty(fixture.Host.EvidenceReads.Items);
    }

    [Fact]
    public async Task BoundedOverflowDisablesVerificationWithoutFailingOrEvictingSuccessfulToolResponses()
    {
        await using var fixture = await Fixture.StartAsync();
        var empty = fixture.Host.EvidenceReads;
        for (var index = 0; index < 128; index++) Assert.False((await fixture.ReadAsync("check-" + index)).IsError);
        var full = fixture.Host.EvidenceReads;
        Assert.True(full.Available); Assert.False(full.Overflowed); Assert.Equal(128, full.Items.Count);
        Assert.False((await fixture.ReadAsync("overflow-check")).IsError);
        var overflow = fixture.Host.EvidenceReads;
        Assert.False(overflow.Available); Assert.True(overflow.Overflowed); Assert.Equal(128, overflow.Items.Count);
        Assert.Equal("check-0", overflow.Items[0].RequestedCheckId); Assert.Equal(128, overflow.Items[^1].Ordinal);
        Assert.Empty(empty.Items); Assert.True(full.Available); Assert.False(full.Overflowed);
        Assert.Throws<NotSupportedException>(() => ((IList<EvidenceReadObservation>)full.Items).Clear());
        Assert.Equal(129, fixture.Store.Calls);
    }

    [Fact]
    public async Task RetainedSnapshotAfterDisposalContainsOnlyIdsFixedStatusVerdictAndTime()
    {
        const string secret = "private-token-words-source-path-and-provider-secret";
        await using var fixture = await Fixture.StartAsync((id, _) => Task.FromResult(new Evidence(
            new(id, false, Boundary: secret, RowCount: 23), new("importer-version", secret, secret, secret))));
        Assert.False((await fixture.ReadAsync("failed-check")).IsError);
        await fixture.Host.DisposeAsync(); fixture.HostDisposed = true;
        var snapshot = fixture.Host.EvidenceReads;
        Assert.Single(snapshot.Items);
        var json = JsonSerializer.Serialize(snapshot);
        Assert.DoesNotContain(secret, json, StringComparison.Ordinal);
        Assert.DoesNotContain(Fixture.Token, json, StringComparison.Ordinal);
        using var document = JsonDocument.Parse(json);
        Assert.Equal(new[] { "ArtifactId", "At", "Ordinal", "Passed", "RequestedCheckId", "ResponseBuilt", "ReturnedCheckId", "Session", "Workspace" },
            document.RootElement.GetProperty("Items")[0].EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
    }

    private static Evidence Result(string id, bool? passed = false) => new(new(id, passed, RowCount: 23), new("importer-version"));
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private sealed class Fixture : IAsyncDisposable
    {
        internal const string Token = "private-original-tool-bearer-value";
        internal const string NoTools = "private-no-tools-bearer-value";
        internal required MindHost Host { get; init; }
        internal required EvidenceStore Store { get; init; }
        internal required McpClient Client { get; init; }
        internal required HttpClient HttpOwner { get; init; }
        internal required HttpClientTransport TransportOwner { get; init; }
        internal bool HostDisposed { get; set; }
        internal static async Task<Fixture> StartAsync(Func<string, CancellationToken, Task<Evidence>>? read = null)
        {
            var store = new EvidenceStore(read ?? ((id, _) => Task.FromResult(Result(id))));
            var host = await MindHost.StartAsync(store, new("observed-workspace", [
                new(Token, "private-owner", "original-session", HarnessId.Copilot, canUseTools: true),
                new(NoTools, "recorder", "another-session", HarnessId.Copilot)]));
            var http = new HttpClient { BaseAddress = host.Address, Timeout = TimeSpan.FromSeconds(20) };
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
            var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(host.Address, "mcp") }, http);
            try
            {
                var client = await McpClient.CreateAsync(transport);
                return new() { Host = host, Store = store, Client = client, HttpOwner = http, TransportOwner = transport };
            }
            catch { await transport.DisposeAsync(); http.Dispose(); await host.DisposeAsync(); throw; }
        }
        internal HttpClient Http(string? token)
        {
            var result = new HttpClient { BaseAddress = Host.Address, Timeout = TimeSpan.FromSeconds(20) };
            if (token is not null) result.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return result;
        }
        internal Task<CallToolResult> ReadAsync(string check, JsonObject? meta = null, CancellationToken ct = default) =>
            Client.CallToolAsync(new CallToolRequestParams { Name = "read_evidence", Meta = meta,
                Arguments = new Dictionary<string, JsonElement> { ["check"] = JsonSerializer.SerializeToElement(check) } }, ct).AsTask();
        public async ValueTask DisposeAsync()
        {
            try { await Client.DisposeAsync(); }
            finally
            {
                try { await TransportOwner.DisposeAsync(); }
                finally { HttpOwner.Dispose(); if (!HostDisposed) await Host.DisposeAsync(); }
            }
        }
    }

    private sealed class EvidenceStore(Func<string, CancellationToken, Task<Evidence>> read) : IMindStore
    {
        private int calls;
        internal int Calls => Volatile.Read(ref calls);
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) { Interlocked.Increment(ref calls); return read(checkId, ct); }
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => Task.FromResult<IReadOnlyList<DecisionSummary>>([]);
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct) => throw new NotSupportedException();
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class ThrowingRows : IReadOnlyList<int>
    {
        public int Count => 1;
        public int this[int index] => throw new IOException("private serializer details");
        public IEnumerator<int> GetEnumerator() => throw new IOException("private serializer details");
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
