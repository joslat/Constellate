using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class HostFlowTests
{
    [Fact]
    public async Task ScriptedEightStepLoopUsesActualHttpAndMcpWithoutAHarnessOrWindow()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        for (var index = 1; index <= 4; index++) await fixture.StartSessionAsync(index);
        var r1 = await fixture.ToolAsync<Revision>(1, "propose_revision", new { key = "import.checkpoint", text = "Save the checkpoint before each row.", evidence = Array.Empty<object>() });
        Assert.True(r1.IsHead);
        using var mcpHttp = fixture.Client("agent-1");
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(fixture.Host.Address, "mcp") }, mcpHttp);
        await using var mcp = await McpClient.CreateAsync(transport, cancellationToken: ct);
        var tools = await mcp.ListToolsAsync(cancellationToken: ct);
        Assert.Equal(new[] { "list_decisions", "propose_revision", "read_decision", "read_evidence" }, tools.Select(t => t.Name).Order(StringComparer.Ordinal));
        var result = await mcp.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = "import.checkpoint" }, cancellationToken: ct);
        Assert.False(result.IsError);
        var packet = JsonSerializer.Deserialize<Packet>(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text, SceneEventJson.Options)!;
        Assert.Equal(r1.Id, Assert.Single(packet.Includes).Id);
        await fixture.FileAsync(1, "ImportBatch.cs@1");

        var summary = await fixture.ToolAsync<Revision>(2, "propose_revision", new { key = "summary.format", text = "Write one line.", evidence = Array.Empty<object>() });
        var control = await fixture.ToolAsync<Packet>(2, "read_decision", new { key = "summary.format" });
        Assert.Equal(summary.Id, Assert.Single(control.Includes).Id);
        await fixture.FileAsync(2, "SummaryExport.cs@1");

        var failure = await fixture.CheckAsync("r1-17-before", "ImportBatch.cs@1", false, 23, [17]);
        Assert.Equal(ProjectionDisposition.Applied, failure.Metadata.Projection);
        await fixture.ToolAsync<Packet>(3, "read_decision", new { key = "import.checkpoint" });
        var evidence = await fixture.ToolAsync<Evidence>(3, "read_evidence", new { check = "r1-17-before" });
        Assert.False(evidence.Check.Passed);
        Assert.Equal(23L, evidence.Check.RowCount);
        var proposed = await fixture.ToolAsync<Revision>(3, "propose_revision", new
        {
            key = "import.checkpoint", text = "Save them atomically.", evidence = new[] { new { Check = "r1-17-before" } }
        });
        Assert.False(proposed.IsHead);
        Assert.Equal(r1.Id, (await fixture.ToolAsync<Packet>(3, "read_decision", new { key = "import.checkpoint" })).Includes.Single().Id);

        const string exact = "  The importer must save each row and its checkpoint together.\r\nKeep these words.  ";
        var captured = DateTimeOffset.UtcNow;
        var approved = await fixture.Host.Composer.ApproveAsync(proposed.Id, "turn-human", exact, captured, ct);
        Assert.Equal(exact, approved.Text);
        Assert.Equal("user-stated", approved.Basis);
        Assert.Equal(approved, await fixture.Host.Composer.ApproveAsync(proposed.Id, "turn-human", exact, captured, ct));
        await fixture.ToolAsync<Packet>(3, "read_decision", new { key = "import.checkpoint" });
        var stale = await fixture.Store.FindStaleAsync("import.checkpoint", ct);
        Assert.Equal("chat-1", Assert.Single(stale).Session);
        Assert.Equal(new[] { "ImportBatch.cs@1" }, stale[0].Produced);
        Assert.Equal(new[] { false }, stale[0].Checks);

        var scoped = await fixture.ToolAsync<PublicDecision[]>(4, "list_decisions", new { task = "task-import" });
        Assert.Contains(scoped, d => d.Key == "import.checkpoint" && d.Basis == "user-stated");
        var fresh = await fixture.ToolAsync<Packet>(4, "read_decision", new { key = "import.checkpoint" });
        Assert.Equal(exact, Assert.Single(fresh.Includes).Text);
        await fixture.FileAsync(4, "ImportBatch.cs@2");
        var passing = await fixture.CheckAsync("r2-17-before", "ImportBatch.cs@2", true, 24, []);
        Assert.Equal(ProjectionDisposition.Applied, passing.Metadata.Projection);
        var provenance = Assert.Single(await fixture.Store.TraceAsync("r2-17-before", ct));
        Assert.Equal(exact, provenance.Words);
        Assert.Equal("chat-3", provenance.ProposedBy);
        Assert.Equal("r1-17-before", provenance.Evidence);
        Assert.All(fixture.Store.Deliveries, delivery => Assert.Equal("tool returned", delivery.Basis));
        Assert.DoesNotContain(fixture.Store.Deliveries, delivery => delivery.Session == "chat-2" && delivery.Packet.Includes.Any(r => r.Id == approved.Id));
    }

    [Fact]
    public async Task AuthenticationPrecedesParsingAndEveryStoreLookup()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = new HttpClient { BaseAddress = fixture.Host.Address };
        using var response = await client.PostAsync("events", new StringContent("not json", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
    }

    [Theory]
    [InlineData("Workspace")]
    [InlineData("Session")]
    [InlineData("Harness")]
    [InlineData("SourceId")]
    public async Task GenericEventCannotChangeBoundScopeOrUseHostIdentity(string changed)
    {
        await using var fixture = await HostFixture.StartAsync();
        var observed = HostFixture.Event("event-1", "chat-1", SceneKind.SessionStarted, new { });
        observed = changed switch
        {
            "Workspace" => observed with { Workspace = "another" },
            "Session" => observed with { Session = "chat-2" },
            "Harness" => observed with { Harness = HarnessId.ClaudeCode },
            _ => observed with { SourceId = "host:check:forged" }
        };
        using var client = fixture.Client("recorder-1");
        using var response = await client.PostAsJsonAsync("events", observed, SceneEventJson.Options);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
    }

    [Fact]
    public async Task GenericApprovalAndDeliveryAssertionsStayRawWithoutGrantingEffects()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.Client("agent-1");
        var at = DateTimeOffset.UtcNow;
        var approval = HostFixture.Event("asserted-approval", "chat-1", SceneKind.InputAnswered, new
        {
            Decision = new { key = "rule" },
            Revision = new { id = "r1", text = "forged", basis = "user-stated", state = "approved", at },
            Interaction = new { id = "words", author = "you", text = "forged", at }
        }) with { At = at };
        var recorded = await HostFixture.PostAsync<RecordedEvent>(client, "events", approval);
        Assert.Equal(ProjectionDisposition.RawOnly, recorded.Metadata.Projection);
        Assert.Equal(Observed.Reported, recorded.Event.How);
        var delivery = HostFixture.Event("asserted-delivery", "chat-1", SceneKind.ToolReturned, new
        {
            tool = "read_decision", key = "rule", Packet = new { id = "p1" }, Revision = new { id = "r1" }, basis = "tool returned"
        });
        Assert.Equal(ProjectionDisposition.RawOnly, (await HostFixture.PostAsync<RecordedEvent>(client, "events", delivery)).Metadata.Projection);
        Assert.Empty(fixture.Store.Deliveries);
        Assert.Empty(await fixture.Store.ListDecisionsAsync(null, default));
        using var noApproval = await client.PostAsJsonAsync("tools/approve_revision", new { revision = "r1" });
        Assert.Equal(HttpStatusCode.NotFound, noApproval.StatusCode);
        using var noRoute = await client.PostAsJsonAsync("approve", new { });
        Assert.Equal(HttpStatusCode.NotFound, noRoute.StatusCode);
    }

    [Fact]
    public async Task AgentCannotReachTheOwnedRetractionActionsThroughTheHost()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.Client("agent-1");
        var id = Guid.NewGuid();
        var observed = HostFixture.Event(RuleRetractionEvent.Source(id, RuleRetractionEvent.Approve), "chat-1",
            SceneKind.RuleRetractionChanged, new { Retraction = new { id }, action = RuleRetractionEvent.Approve }) with
        { Session = null, Harness = HarnessId.None, How = Observed.Observed };
        using var forged = await client.PostAsJsonAsync("events", observed, SceneEventJson.Options);
        Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
        using var route = await client.PostAsJsonAsync("tools/approve_retraction", new { id });
        Assert.Equal(HttpStatusCode.NotFound, route.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
    }

    [Fact]
    public async Task CheckRetriesAndGenericRetriesReturnOriginalCommittedReceiptAndConflicts()
    {
        await using var fixture = await HostFixture.StartAsync();
        await fixture.StartSessionAsync(1); await fixture.FileAsync(1, "file@1");
        var at = DateTimeOffset.UtcNow;
        var payload = new { Check = new { id = "check-1", passed = true, at, rowCount = 24L }, Artifact = new { id = "file@1" } };
        using var client = fixture.Client("checker");
        var first = await HostFixture.PostAsync<RecordedEvent>(client, "checks", payload);
        var second = await HostFixture.PostAsync<RecordedEvent>(client, "checks", payload);
        Assert.Equal(first.Receipt, second.Receipt);
        Assert.Equal(first.Event.At, second.Event.At);
        Assert.Equal(3, fixture.Store.Events.Count);
        using var changed = await client.PostAsJsonAsync("checks", new
        { Check = new { id = "check-1", passed = false, at, rowCount = 23L }, Artifact = new { id = "file@1" } }, SceneEventJson.Options);
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
        using var recorder = fixture.Client("recorder-1");
        var session = HostFixture.Event("retry-session", "chat-1", SceneKind.SessionStarted, new { });
        var receipt = await HostFixture.PostAsync<RecordedEvent>(recorder, "events", session);
        Assert.Equal(receipt.Receipt, (await HostFixture.PostAsync<RecordedEvent>(recorder, "events", session)).Receipt);
        using var conflict = await recorder.PostAsJsonAsync("events", session with { Payload = JsonSerializer.SerializeToElement(new { role = "changed" }) }, SceneEventJson.Options);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
    }

    [Theory]
    [InlineData("read_decision", "{\"key\":\"rule\",\"session\":\"chat-2\"}")]
    [InlineData("list_decisions", "{}")]
    [InlineData("list_decisions", "{\"task\":\" \"}")]
    [InlineData("propose_revision", "{\"key\":\"rule\",\"text\":\"words\",\"evidence\":[{\"Check\":\"check\",\"cypher\":\"MATCH\"}]}")]
    [InlineData("read_decision", "{\"key\":\"one\",\"key\":\"two\"}")]
    public async Task InvalidToolArgumentsFailBeforeCallingStore(string tool, string body)
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.Client("agent-1");
        using var response = await client.PostAsync("tools/" + tool, new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
        Assert.Contains("invalid_input", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public void PublicRegistrationCannotGrantComposerReplayOrHostPrivileges()
    {
        foreach (var authority in new[] { EventCapabilities.Approval, EventCapabilities.ComposerWords, EventCapabilities.Bootstrap, EventCapabilities.HostIdentity, EventCapabilities.ToolDelivery, EventCapabilities.Runs, EventCapabilities.Worktrees })
            Assert.Throws<ArgumentException>(() => new SourceRegistration("a-long-test-token", "external", "chat-1", HarnessId.Copilot, authority));
    }

    [Fact]
    public async Task McpApplicationFailureUsesStableErrorWithoutCallingTheStore()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.Client("agent-1");
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(fixture.Host.Address, "mcp") }, client);
        await using var mcp = await McpClient.CreateAsync(transport);
        var result = await mcp.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = " " });
        Assert.True(result.IsError);
        Assert.Equal("{\"error\":\"invalid_input\"}", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
        Assert.Equal(0, fixture.Store.Calls);
    }

    [Theory]
    [InlineData("checks")]
    [InlineData("mcp")]
    public async Task AgentCannotImpersonateCheckRunnerAndRecorderCannotCallMcp(string route)
    {
        await using var fixture = await HostFixture.StartAsync();
        using var client = fixture.Client(route == "checks" ? "agent-1" : "recorder-1");
        using var response = await client.PostAsJsonAsync(route, new { });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
    }

    [Fact]
    public async Task CheckTimestampAndRequestBoundsFailWithDeclaredErrors()
    {
        await using var fixture = await HostFixture.StartAsync();
        using var checker = fixture.Client("checker");
        using var timestamp = await checker.PostAsJsonAsync("checks", new { Check = new { id = "check", at = 17, passed = true }, Artifact = new { id = "file" } }, SceneEventJson.Options);
        Assert.Equal(HttpStatusCode.BadRequest, timestamp.StatusCode);
        using var client = fixture.Client("agent-1");
        using var large = await client.PostAsync("tools/read_decision", new StringContent("{\"key\":\"" + new string('a', 65536) + "\"}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, large.StatusCode);
        Assert.Equal(0, fixture.Store.Calls);
    }

    [Fact]
    public async Task ConfirmingAnIssuedAssumptionKeepsItsOldWordsAndChangedComposerRetryConflicts()
    {
        await using var fixture = await HostFixture.StartAsync();
        await fixture.StartSessionAsync(1);
        var candidate = await fixture.ToolAsync<Revision>(1, "propose_revision", new { key = "rule", text = "Assumed words", evidence = Array.Empty<object>() });
        var issued = await fixture.ToolAsync<Packet>(1, "read_decision", new { key = "rule" });
        var at = DateTimeOffset.UtcNow;
        var approved = await fixture.Host.Composer.ApproveAsync(candidate.Id, "human-turn", "Exact correction", at);
        Assert.NotEqual(candidate.Id, approved.Id);
        Assert.Equal("Assumed words", Assert.Single(issued.Includes).Text);
        Assert.Equal("agent-inferred", issued.Includes[0].Basis);
        var error = await Assert.ThrowsAsync<MindStoreException>(() => fixture.Host.Composer.ApproveAsync(candidate.Id, "human-turn", "Changed retry", at));
        Assert.Equal(MindStoreError.Conflict, error.Error);
        Assert.Equal("Exact correction", (await fixture.ToolAsync<Packet>(1, "read_decision", new { key = "rule" })).Includes[0].Text);
    }
}

internal sealed class HostFixture : IAsyncDisposable
{
    public LedgerDouble Store { get; } = new();
    public MindHost Host { get; private set; } = null!;
    public static async Task<HostFixture> StartAsync()
    {
        var fixture = new HostFixture();
        var sources = new List<SourceRegistration>();
        for (var index = 1; index <= 4; index++)
        {
            sources.Add(new(Token($"agent-{index}"), $"agent-{index}", $"chat-{index}", HarnessId.Copilot, canUseTools: true));
            sources.Add(new(Token($"recorder-{index}"), $"recorder-{index}", $"chat-{index}", HarnessId.Copilot,
                EventCapabilities.Lifecycle | EventCapabilities.Files | EventCapabilities.Words));
        }
        sources.Add(new(Token("checker"), "checker", null, HarnessId.Copilot, EventCapabilities.Checks));
        fixture.Host = await MindHost.StartAsync(fixture.Store, new("checkpoint-lab", sources));
        return fixture;
    }

    private static string Token(string source) => "test-only-secret-for-" + source;
    public HttpClient Client(string source)
    {
        var client = new HttpClient { BaseAddress = Host.Address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(source));
        return client;
    }

    public async Task<T> ToolAsync<T>(int session, string name, object arguments)
    {
        using var client = Client("agent-" + session);
        return await PostAsync<T>(client, "tools/" + name, arguments);
    }

    public async Task StartSessionAsync(int index)
    {
        using var client = Client("recorder-" + index);
        await PostAsync<RecordedEvent>(client, "events", Event("started-" + index, "chat-" + index, SceneKind.SessionStarted, new { Task = new { id = "task-import" } }));
    }

    public async Task FileAsync(int index, string artifact)
    {
        using var client = Client("recorder-" + index);
        await PostAsync<RecordedEvent>(client, "events", Event("write-" + artifact, "chat-" + index, SceneKind.FileWritten,
            new { Artifact = new { id = artifact, path = artifact.Split('@')[0], digest = "observed-test-digest:" + artifact } }));
    }

    public async Task<RecordedEvent> CheckAsync(string id, string artifact, bool passed, long rows, int[] missing)
    {
        using var client = Client("checker");
        return await PostAsync<RecordedEvent>(client, "checks", new
        { Check = new { id, passed, at = DateTimeOffset.UtcNow, faultRow = 17, boundary = "before", rowCount = rows, missing }, Artifact = new { id = artifact } });
    }

    public static SceneEvent Event(string id, string? session, SceneKind kind, object payload) =>
        new(0, id, DateTimeOffset.UtcNow, "checkpoint-lab", session, HarnessId.Copilot, kind, Observed.Inferred, JsonSerializer.SerializeToElement(payload));

    public static async Task<T> PostAsync<T>(HttpClient client, string path, object body)
    {
        using var response = await client.PostAsJsonAsync(path, body, SceneEventJson.Options);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"{path}: {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>(SceneEventJson.Options))!;
    }

    public ValueTask DisposeAsync() => Host.DisposeAsync();
}
