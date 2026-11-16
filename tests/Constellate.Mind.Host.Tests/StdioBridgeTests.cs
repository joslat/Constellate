using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class StdioBridgeTests
{
    [Fact]
    public async Task ActualStdioChildForwardsOnlyFourToolsWithExactHostResultsAndErrors()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        await using var bridge = await fixture.ConnectAsync(ct);
        using var http = fixture.Http();
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(fixture.Host.Address, "mcp") }, http);
        await using var direct = await McpClient.CreateAsync(transport, cancellationToken: ct);
        Assert.Equal(new[] { "list_decisions", "propose_revision", "read_decision", "read_evidence" },
            (await bridge.ListToolsAsync(cancellationToken: ct)).Select(tool => tool.Name).Order(StringComparer.Ordinal));
        var cases = new Dictionary<string, Dictionary<string, object?>>
        {
            ["read_decision"] = new() { ["key"] = "import.checkpoint" },
            ["list_decisions"] = new() { ["task"] = "task" },
            ["read_evidence"] = new() { ["check"] = "measured-check" },
            ["propose_revision"] = new() { ["key"] = "new.rule", ["text"] = "  Exact café 🌟.\r\nSecond line.  ", ["evidence"] = Array.Empty<object>() }
        };
        foreach (var (tool, arguments) in cases)
        {
            var expected = await direct.CallToolAsync(tool, arguments, cancellationToken: ct);
            var actual = await bridge.CallToolAsync(tool, arguments, cancellationToken: ct);
            Assert.False(actual.IsError);
            Assert.Equal(JsonSerializer.Serialize(expected), JsonSerializer.Serialize(actual));
        }
        var before = fixture.Store.Calls.Count;
        var missing = await bridge.CallToolAsync("approve_revision", new Dictionary<string, object?> { ["revision"] = "anything" }, cancellationToken: ct);
        Error(missing, "not_found");
        Error(await bridge.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = " " }, cancellationToken: ct), "invalid_input");
        Assert.Equal(before, fixture.Store.Calls.Count);
        var directError = await direct.CallToolAsync("read_evidence", new Dictionary<string, object?> { ["check"] = "missing" }, cancellationToken: ct);
        var bridgeError = await bridge.CallToolAsync("read_evidence", new Dictionary<string, object?> { ["check"] = "missing" }, cancellationToken: ct);
        Assert.Equal(JsonSerializer.Serialize(directError), JsonSerializer.Serialize(bridgeError));
        Assert.All(fixture.Store.Sessions, session => Assert.Equal(new SessionRef("checkpoint-lab", "bound-session"), session));
        Assert.Empty(fixture.StandardError);
    }

    [Fact]
    public async Task MetadataOnlyRejectsInconsistencyAndCannotSelectOrMintASession()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        await using var bridge = await fixture.ConnectAsync(ct);
        var arguments = new Dictionary<string, JsonElement> { ["key"] = JsonSerializer.SerializeToElement("import.checkpoint") };
        foreach (var conversation in new JsonNode?[] { JsonValue.Create("another-chat"), JsonValue.Create(42), null })
        {
            Error(await bridge.CallToolAsync(new CallToolRequestParams
            {
                Name = "read_decision", Arguments = arguments,
                Meta = new JsonObject { ["vscode.conversationId"] = conversation }
            }, ct), "forbidden");
        }
        Assert.Empty(fixture.Store.Calls);
        Error(await bridge.CallToolAsync("read_decision", new Dictionary<string, object?>
            { ["key"] = "import.checkpoint", ["session"] = "another-chat" }, cancellationToken: ct), "invalid_input");
        Assert.Empty(fixture.Store.Calls);
        var matched = await bridge.CallToolAsync(new CallToolRequestParams
        {
            Name = "read_decision", Arguments = arguments,
            Meta = new JsonObject { ["vscode.conversationId"] = "observed-native-chat", ["session"] = "another-chat", ["workspace"] = "elsewhere" }
        }, ct);
        Assert.False(matched.IsError);
        Assert.Equal("bound-session", Assert.Single(fixture.Store.Sessions).Session);
        Assert.False((await bridge.CallToolAsync("read_decision", new Dictionary<string, object?> { ["key"] = "import.checkpoint" }, cancellationToken: ct)).IsError);
        Assert.All(fixture.Store.Sessions, session => Assert.Equal("bound-session", session.Session));
    }

    [Fact]
    public async Task McpCancellationReachesTheHttpStoreWithoutKillingTheBridge()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        await using var bridge = await fixture.ConnectAsync(ct);
        using var cancelCall = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var blocked = bridge.CallToolAsync("read_evidence", new Dictionary<string, object?> { ["check"] = "wait" }, cancellationToken: cancelCall.Token).AsTask();
        await fixture.Store.Started.Task.WaitAsync(ct);
        cancelCall.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await blocked);
        await fixture.Store.Cancelled.Task.WaitAsync(ct);
        Assert.False((await bridge.CallToolAsync("list_decisions", new Dictionary<string, object?> { ["task"] = "task" }, cancellationToken: ct)).IsError);
    }

    [Theory]
    [InlineData("malformed")]
    [InlineData("missing-session")]
    [InlineData("missing-grant")]
    [InlineData("missing-secret")]
    [InlineData("unregistered-secret")]
    [InlineData("remote")]
    [InlineData("dns")]
    [InlineData("userinfo")]
    [InlineData("unknown-token-field")]
    public async Task InvalidOrUnboundDescriptorsFailClosedWithoutPrintingSecrets(string change)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        var descriptor = fixture.Descriptor();
        switch (change)
        {
            case "missing-session": descriptor.Remove("session"); break;
            case "missing-grant": descriptor.Remove("grantId"); break;
            case "missing-secret": descriptor["tokenVariable"] = "CONSTELLATE_NONEXISTENT_BRIDGE_SECRET_87654321"; break;
            case "remote": descriptor["endpoint"] = "http://192.0.2.1/mcp"; break;
            case "dns": descriptor["endpoint"] = "http://localhost/mcp"; break;
            case "userinfo": descriptor["endpoint"] = "http://" + fixture.Token + "@127.0.0.1/mcp"; break;
            case "unknown-token-field": descriptor["token"] = fixture.Token; break;
        }
        await fixture.WriteAsync(change == "malformed" ? "{\"token\":\"" + fixture.Token + "\"" : descriptor.ToJsonString(), ct);
        var child = fixture.StartChild(change == "unregistered-secret" ? new string('z', 32) : null);
        Assert.DoesNotContain(child.StartInfo.ArgumentList, argument => argument.Contains(fixture.Token, StringComparison.Ordinal));
        var stdout = child.StandardOutput.ReadToEndAsync(ct);
        var stderr = child.StandardError.ReadToEndAsync(ct);
        child.StandardInput.Close();
        await child.WaitForExitAsync(ct);
        Assert.Equal(1, child.ExitCode);
        Assert.Equal("", await stdout);
        Assert.Equal("bridge_start_failed", (await stderr).Trim());
        Assert.Empty(fixture.Store.Calls);
    }

    [Fact]
    public async Task MissingNativeBindingCannotBeGrantedByMetadata()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        var descriptor = fixture.Descriptor();
        descriptor.Remove("conversationId");
        await fixture.WriteAsync(descriptor.ToJsonString(), ct);
        await using var bridge = await fixture.ConnectAsync(ct);
        Error(await bridge.CallToolAsync(new CallToolRequestParams
        {
            Name = "read_decision", Arguments = new Dictionary<string, JsonElement> { ["key"] = JsonSerializer.SerializeToElement("rule") },
            Meta = new JsonObject { ["vscode.conversationId"] = "observed-native-chat" }
        }, ct), "forbidden");
        Assert.Empty(fixture.Store.Calls);
    }

    [Fact]
    public async Task ClosingStdinAfterInitializationExitsCleanlyAndPrintsNoDiagnostics()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        await using var fixture = await BridgeFixture.StartAsync(ct);
        var child = fixture.StartChild();
        var stderr = child.StandardError.ReadToEndAsync(ct);
        await child.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-11-25","capabilities":{},"clientInfo":{"name":"controlled-test","version":"1"}}}""".AsMemory(), ct);
        await child.StandardInput.FlushAsync(ct);
        using var initialized = JsonDocument.Parse((await child.StandardOutput.ReadLineAsync(ct))!);
        Assert.True(initialized.RootElement.TryGetProperty("result", out _));
        child.StandardInput.Close();
        var remaining = child.StandardOutput.ReadToEndAsync(ct);
        await child.WaitForExitAsync(ct);
        Assert.Equal(0, child.ExitCode);
        Assert.Equal("", await stderr);
        Assert.Equal("", await remaining);
        Assert.Empty(fixture.Store.Calls);
    }

    private static void Error(CallToolResult result, string code)
    {
        Assert.True(result.IsError);
        Assert.Equal("{\"error\":\"" + code + "\"}", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);
    }

    private sealed class BridgeFixture(MindHost host, BridgeStore store, string directory, string token) : IAsyncDisposable
    {
        private const string Variable = "CONSTELLATE_CONTROLLED_BRIDGE_SECRET";
        public MindHost Host { get; } = host;
        public BridgeStore Store { get; } = store;
        public string Token { get; } = token;
        public ConcurrentQueue<string> StandardError { get; } = new();
        private readonly List<Process> children = [];
        private string DescriptorPath => Path.Combine(directory, "connection.json");

        public static async Task<BridgeFixture> StartAsync(CancellationToken ct)
        {
            var token = "synthetic-bridge-secret-" + Guid.NewGuid().ToString("N");
            var store = new BridgeStore();
            var host = await MindHost.StartAsync(store, new("checkpoint-lab",
                [new SourceRegistration(token, "private-grant", "bound-session", HarnessId.Copilot, canUseTools: true)]), ct);
            var directory = Path.Combine(Path.GetTempPath(), "constellate-bridge-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var fixture = new BridgeFixture(host, store, directory, token);
            await fixture.WriteAsync(fixture.Descriptor().ToJsonString(), ct);
            return fixture;
        }

        public JsonObject Descriptor() => new()
        {
            ["version"] = 1, ["endpoint"] = new Uri(Host.Address, "mcp").AbsoluteUri,
            ["grantId"] = "observed-private-grant", ["workspace"] = "checkpoint-lab", ["session"] = "bound-session",
            ["tokenVariable"] = Variable, ["conversationId"] = "observed-native-chat"
        };

        public Task WriteAsync(string value, CancellationToken ct) => File.WriteAllTextAsync(DescriptorPath, value, ct);

        public async Task<McpClient> ConnectAsync(CancellationToken ct)
        {
            var transport = new StdioClientTransport(new StdioClientTransportOptions
            {
                Command = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
                Arguments = Arguments(), InheritEnvironmentVariables = false, EnvironmentVariables = EnvironmentValues(),
                StandardErrorLines = line => StandardError.Enqueue(line), ShutdownTimeout = TimeSpan.FromSeconds(5)
            });
            return await McpClient.CreateAsync(transport, cancellationToken: ct);
        }

        public Process StartChild(string? secret = null)
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (var argument in Arguments()) start.ArgumentList.Add(argument);
            start.Environment.Clear();
            foreach (var (key, value) in EnvironmentValues()) start.Environment[key] = value;
            if (secret is not null) start.Environment[Variable] = secret;
            var child = Process.Start(start)!;
            children.Add(child);
            return child;
        }

        private string[] Arguments() => [typeof(MindHost).Assembly.Location, "bridge", "--connection", DescriptorPath];
        private Dictionary<string, string?> EnvironmentValues()
        {
            var environment = StdioClientTransportOptions.GetDefaultEnvironmentVariables();
            environment[Variable] = Token;
            if (Environment.GetEnvironmentVariable("DOTNET_ROOT") is { } dotnet) environment["DOTNET_ROOT"] = dotnet;
            return environment;
        }

        public HttpClient Http()
        {
            var client = new HttpClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
            return client;
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                foreach (var child in children)
                {
                    try
                    {
                        if (!child.HasExited) child.Kill(entireProcessTree: true);
                        await child.WaitForExitAsync();
                    }
                    finally { child.Dispose(); }
                }
            }
            finally
            {
                try { await Host.DisposeAsync(); }
                finally
                {
                    var root = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    var target = Path.GetFullPath(directory);
                    if (target.StartsWith(root + "constellate-bridge-", StringComparison.OrdinalIgnoreCase)) Directory.Delete(target, recursive: true);
                }
            }
        }
    }

    /// <summary>Transport probe only: fixed results, argument/scope capture and a cancellable read. No workflow/store emulation.</summary>
    private sealed class BridgeStore : IMindStore
    {
        private static readonly Revision Head = new("fixed-head", "  Exact café 🌟.\r\nKeep the literal words.  ", "user-stated", "approved", DateTimeOffset.UnixEpoch, true);
        public ConcurrentQueue<string> Calls { get; } = new();
        public ConcurrentQueue<SessionRef> Sessions { get; } = new();
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct)
        { Calls.Enqueue("read_decision:" + key); Sessions.Enqueue(session); return Task.FromResult(new Packet("fixed-packet", [Head])); }
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct)
        { Calls.Enqueue("list_decisions:" + taskId); return Task.FromResult<IReadOnlyList<DecisionSummary>>([new("import.checkpoint", Head, "One exact summary", false)]); }
        public async Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct)
        {
            Calls.Enqueue("read_evidence:" + checkId);
            if (checkId == "wait")
            {
                Started.SetResult();
                try { await Task.Delay(Timeout.InfiniteTimeSpan, ct); }
                catch (OperationCanceledException) { Cancelled.SetResult(); throw; }
            }
            if (checkId == "missing") throw new MindStoreException(MindStoreError.NotFound, "Not reported.");
            return new(new Check(checkId, true, RowCount: 24), new Artifact("file@1", "ImportBatch.cs", "fixed-observed-digest"));
        }
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct)
        { Calls.Enqueue("propose_revision:" + key); Sessions.Enqueue(by); return Task.FromResult(new Revision("fixed-proposal", text, "agent-inferred", "proposed", DateTimeOffset.UnixEpoch)); }
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct) => throw new NotSupportedException();
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string decisionKey, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct) => throw new NotSupportedException();
    }
}
