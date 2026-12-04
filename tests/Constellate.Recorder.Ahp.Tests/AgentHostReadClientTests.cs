using System.IO.Pipes;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed class AgentHostReadClientTests
{
    [Theory]
    [InlineData("catalogue-only", 0, 0)]
    [InlineData("no-copilot", 1, 1)]
    [InlineData("invalid-resource", 1, 1)]
    [InlineData("subscribe-rejected", 1, 1)]
    [InlineData("disconnected", 1, 1)]
    [InlineData("quiet", 1, 0)]
    public async Task ProbeExitCertifiesTheRequestedMode(string scenario, int watchSeconds, int expectedExit)
    {
        var (clientSocket, serverSocket) = await Pair.CreateSocketsAsync();
        using var server = serverSocket;
        using var output = new StringWriter();
        var endpoint = new AgentHostEndpoint("editor", 42, "probe", "1.1.0", @"\\.\pipe\test", "synthetic-token");
        var probe = Program.ProbeAsync([endpoint], watchSeconds,
            (_, _) => Task.FromResult(new AgentHostReadClient(clientSocket)), output);

        var initialize = await ReceiveAsync(server);
        Assert.Equal("initialize", initialize.GetProperty("method").GetString());
        await ReplyAsync(server, initialize, """{"protocolVersion":"1.1.0"}""");
        var list = await ReceiveAsync(server);
        Assert.Equal("listSessions", list.GetProperty("method").GetString());
        await ReplyAsync(server, list, scenario switch
        {
            "no-copilot" => """{"items":[]}""",
            "invalid-resource" => """{"items":[{"resource":"not-a-channel","provider":"copilot"}]}""",
            _ => """{"items":[{"resource":"ahp-session:/one","provider":"copilot"}]}"""
        });

        if (watchSeconds > 0 && scenario is not ("no-copilot" or "invalid-resource"))
        {
            var subscribe = await ReceiveAsync(server);
            Assert.Equal("subscribe", subscribe.GetProperty("method").GetString());
            Assert.Equal("ahp-session:/one", subscribe.GetProperty("params").GetProperty("channel").GetString());
            if (scenario == "subscribe-rejected")
                await SendAsync(server, $$$"""{"jsonrpc":"2.0","id":{{{subscribe.GetProperty("id").GetInt64()}}},"error":{"code":-32603,"message":"synthetic-private-message"}}""");
            else
                await ReplyAsync(server, subscribe, """{"snapshot":{"state":{"turns":[]}}}""");
            if (scenario == "disconnected")
            {
                using var closing = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await server.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "test close", closing.Token);
            }
        }

        Assert.Equal(expectedExit, await probe.WaitAsync(TimeSpan.FromSeconds(5)));
        var diagnostics = output.ToString();
        Assert.Contains("SessionCount", diagnostics, StringComparison.Ordinal);
        Assert.Equal(scenario == "quiet", diagnostics.Contains("PassiveWatchSeconds", StringComparison.Ordinal));
        if (scenario == "no-copilot") Assert.Contains("No Copilot session in the returned catalogue.", diagnostics, StringComparison.Ordinal);
        if (scenario is "subscribe-rejected" or "invalid-resource") Assert.Contains("subscribe-session", diagnostics, StringComparison.Ordinal);
        if (scenario == "disconnected") Assert.Contains("passive-watch", diagnostics, StringComparison.Ordinal);
        Assert.DoesNotContain("synthetic-private-message", diagnostics, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadOnlyRequestsAndFragmentedNotificationsUseThePublishedRpcShapes()
    {
        await using var pair = await Pair.CreateAsync();
        var server = Task.Run(async () =>
        {
            var initialize = await ReceiveAsync(pair.Server);
            Assert.Equal("initialize", initialize.GetProperty("method").GetString());
            Assert.Contains("1.1.0", initialize.GetProperty("params").GetProperty("protocolVersions").EnumerateArray().Select(item => item.GetString()));
            await ReplyAsync(pair.Server, initialize, """{"protocolVersion":"1.1.0"}""");
            var list = await ReceiveAsync(pair.Server);
            Assert.Equal("listSessions", list.GetProperty("method").GetString());
            Assert.Equal("ahp-root://", list.GetProperty("params").GetProperty("channel").GetString());
            await ReplyAsync(pair.Server, list, """{"items":[{"resource":"ahp-session:/one","provider":"copilot"}]}""");
            var subscribe = await ReceiveAsync(pair.Server);
            Assert.Equal("subscribe", subscribe.GetProperty("method").GetString());
            Assert.Equal("ahp-session:/one", subscribe.GetProperty("params").GetProperty("channel").GetString());
            await ReplyAsync(pair.Server, subscribe, """{"snapshot":{"resource":"ahp-session:/one","state":{"chats":[]},"fromSeq":7}}""");
            var bytes = Encoding.UTF8.GetBytes("""{"jsonrpc":"2.0","method":"action","params":{"channel":"ahp-chat:/one","serverSeq":8,"action":{"type":"chat/turnStarted","turnId":"turn-1","startedAt":"2026-11-16T10:00:00Z"}}}""");
            await pair.Server.SendAsync(bytes.AsMemory(0, 23), WebSocketMessageType.Text, false, CancellationToken.None);
            await pair.Server.SendAsync(bytes.AsMemory(23), WebSocketMessageType.Text, true, CancellationToken.None);
        });
        var initialized = await pair.Client.InitializeAsync(pair.Timeout.Token);
        Assert.Equal("1.1.0", initialized.GetProperty("protocolVersion").GetString());
        var sessions = await pair.Client.ListSessionsAsync(ct: pair.Timeout.Token);
        Assert.Single(sessions.GetProperty("items").EnumerateArray());
        await pair.Client.SubscribeAsync("ahp-session:/one", pair.Timeout.Token);
        await using var notifications = pair.Client.ReadNotificationsAsync(pair.Timeout.Token).GetAsyncEnumerator();
        Assert.True(await notifications.MoveNextAsync());
        Assert.Equal(8, notifications.Current.GetProperty("params").GetProperty("serverSeq").GetInt32());
        await server;
    }

    [Fact]
    public async Task ReverseRequestsAreRejectedWithoutExecutingAnyCapability()
    {
        await using var pair = await Pair.CreateAsync();
        var server = Task.Run(async () =>
        {
            await ReplyAsync(pair.Server, await ReceiveAsync(pair.Server), """{"protocolVersion":"1.1.0"}""");
            await SendAsync(pair.Server, """{"jsonrpc":"2.0","id":99,"method":"resourceWrite","params":{"content":"never execute"}}""");
            var refusal = await ReceiveAsync(pair.Server);
            Assert.Equal(99, refusal.GetProperty("id").GetInt32());
            Assert.Equal(-32601, refusal.GetProperty("error").GetProperty("code").GetInt32());
        });
        await pair.Client.InitializeAsync(pair.Timeout.Token);
        await server;
    }

    [Fact]
    public async Task InitializeRejectsAProtocolVersionTheClientDidNotOffer()
    {
        await using var pair = await Pair.CreateAsync();
        var initializing = pair.Client.InitializeAsync(pair.Timeout.Token);
        await ReplyAsync(pair.Server, await ReceiveAsync(pair.Server), """{"protocolVersion":"99.0.0"}""");
        await Assert.ThrowsAsync<InvalidDataException>(() => initializing);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"code\":null}")]
    [InlineData("{\"code\":\"private-token-do-not-echo\"}")]
    [InlineData("{\"code\":2147483648}")]
    [InlineData("null")]
    [InlineData("\"private-token-do-not-echo\"")]
    public async Task MalformedRpcErrorFailsAsProtocolDataWithoutLeakingAReaderFaultOnDispose(string errorJson)
    {
        await using var pair = await Pair.CreateAsync();
        var response = pair.Client.ListSessionsAsync(ct: pair.Timeout.Token);
        var request = await ReceiveAsync(pair.Server);
        await SendAsync(pair.Server, $"{{\"jsonrpc\":\"2.0\",\"id\":{request.GetProperty("id").GetInt64()},\"error\":{errorJson}}}");
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => response);
        Assert.DoesNotContain("private-token", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CancellingAReadDoesNotWaitForAResponse()
    {
        await using var pair = await Pair.CreateAsync();
        using var request = new CancellationTokenSource();
        var response = pair.Client.ListSessionsAsync(ct: request.Token);
        await ReceiveAsync(pair.Server);
        request.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => response);
    }

    [Fact]
    public async Task AnAbsentOptionalCursorIsOmittedRatherThanSentAsNull()
    {
        await using var pair = await Pair.CreateAsync();
        var response = pair.Client.ListSessionsAsync(ct: pair.Timeout.Token);
        var request = await ReceiveAsync(pair.Server);
        await ReplyAsync(pair.Server, request, """{"items":[]}""");
        await response;
        Assert.False(request.GetProperty("params").TryGetProperty("cursor", out _));
    }

    [Fact]
    public async Task DisconnectFailsAnOutstandingRead()
    {
        await using var pair = await Pair.CreateAsync();
        var response = pair.Client.ListSessionsAsync(ct: pair.Timeout.Token);
        await ReceiveAsync(pair.Server);
        await pair.Server.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "end", pair.Timeout.Token);
        await Assert.ThrowsAnyAsync<IOException>(() => response);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnsupportedBinaryAndOversizedMessagesFailWithoutReturningInventedResults(bool oversized)
    {
        await using var pair = await Pair.CreateAsync();
        var response = pair.Client.ListSessionsAsync(ct: pair.Timeout.Token);
        await ReceiveAsync(pair.Server);
        var data = oversized ? new byte[AgentHostReadClient.MaxMessageBytes + 1] : new byte[1];
        var sending = pair.Server.SendAsync(data, oversized ? WebSocketMessageType.Text : WebSocketMessageType.Binary, true, pair.Timeout.Token);
        await Assert.ThrowsAsync<InvalidDataException>(() => response);
        await sending;
    }

    [Fact]
    public async Task RpcErrorsExposeTheCodeWithoutEchoingServerSecrets()
    {
        await using var pair = await Pair.CreateAsync();
        var response = pair.Client.ListSessionsAsync(ct: pair.Timeout.Token);
        var request = await ReceiveAsync(pair.Server);
        await SendAsync(pair.Server, $"{{\"jsonrpc\":\"2.0\",\"id\":{request.GetProperty("id").GetInt64()},\"error\":{{\"code\":-32601,\"message\":\"private-token-do-not-echo\"}}}}");
        var error = await Assert.ThrowsAsync<AgentHostRpcException>(() => response);
        Assert.Equal(-32601, error.Code);
        Assert.DoesNotContain("private-token", error.Message, StringComparison.Ordinal);
    }

    private static async Task<JsonElement> ReceiveAsync(WebSocket socket)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var bytes = new MemoryStream();
        var buffer = new byte[4096];
        ValueWebSocketReceiveResult result;
        do { result = await socket.ReceiveAsync(buffer.AsMemory(), timeout.Token); bytes.Write(buffer, 0, result.Count); }
        while (!result.EndOfMessage);
        using var document = JsonDocument.Parse(bytes.ToArray());
        return document.RootElement.Clone();
    }

    private static Task SendAsync(WebSocket socket, string json) => socket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, CancellationToken.None);
    private static Task ReplyAsync(WebSocket socket, JsonElement request, string result) => SendAsync(socket,
        $"{{\"jsonrpc\":\"2.0\",\"id\":{request.GetProperty("id").GetInt64()},\"result\":{result}}}");

    private sealed class Pair(AgentHostReadClient client, WebSocket server) : IAsyncDisposable
    {
        public AgentHostReadClient Client { get; } = client;
        public WebSocket Server { get; } = server;
        public CancellationTokenSource Timeout { get; } = new(TimeSpan.FromSeconds(10));

        public static async Task<Pair> CreateAsync()
        {
            var (client, server) = await CreateSocketsAsync();
            return new Pair(new AgentHostReadClient(client), server);
        }

        public static async Task<(WebSocket Client, WebSocket Server)> CreateSocketsAsync()
        {
            var name = "ca" + Guid.NewGuid().ToString("N")[..8];
            var server = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            var client = new NamedPipeClientStream(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
            await Task.WhenAll(server.WaitForConnectionAsync(), client.ConnectAsync());
            return (WebSocket.CreateFromStream(client, isServer: false, subProtocol: null, System.Threading.Timeout.InfiniteTimeSpan),
                WebSocket.CreateFromStream(server, isServer: true, subProtocol: null, System.Threading.Timeout.InfiniteTimeSpan));
        }

        public async ValueTask DisposeAsync() { await Client.DisposeAsync(); Server.Dispose(); Timeout.Dispose(); }
    }
}
