using System.IO.Pipes;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed class AgentHostTestSessionLauncherTests
{
    [Fact]
    public async Task CreatesOneFreshSessionAndValidatesItsAdvertisedChatBeforePreparingPrivateBinding()
    {
        await using var pair = await Pair.CreateAsync();
        string? created = null;
        var server = Task.Run(async () =>
        {
            await InitializeAsync(pair);
            var request = await ReceiveAsync(pair.Server);
            Assert.Equal("createSession", Method(request));
            var parameters = request.GetProperty("params");
            created = parameters.GetProperty("channel").GetString()!;
            Assert.True(created.StartsWith("ahp-session:/", StringComparison.Ordinal) && Guid.TryParse(created[13..], out _));
            Assert.Equal("copilotcli", parameters.GetProperty("provider").GetString());
            Assert.Equal(pair.WorkspaceUri, Assert.Single(parameters.GetProperty("workingDirectories").EnumerateArray()).GetString());
            Assert.False(parameters.TryGetProperty("activeClient", out _));
            Assert.False(parameters.TryGetProperty("config", out _));
            await SendAsync(pair.Server, new { jsonrpc = "2.0", id = 999, method = "requestPermission", @params = new { secret = "must-never-be-approved" } });
            var refusal = await ReceiveAsync(pair.Server);
            Assert.Equal(-32601, refusal.GetProperty("error").GetProperty("code").GetInt32());
            await ReplyAsync(pair.Server, request, null);
            await AdvertiseAsync(pair, created, "valid");
            await CloseAsync(pair, created);
        });
        await pair.Launcher.InitializeAsync(pair.Timeout.Token);
        var owned = await pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token);
        await Assert.ThrowsAsync<InvalidOperationException>(() => pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token));
        var binding = await owned.ObserveBindingAsync(pair.Timeout.Token);
        Assert.Equal(created, binding.NativeSession);
        Assert.Equal("ahp-chat:/opaque-host-chat", binding.NativeChat);
        Assert.Equal("copilotcli", binding.Provider);
        Assert.Equal(pair.Workspace, binding.WorkingDirectory);
        Assert.StartsWith("copilot-ahp:", binding.Session);
        Assert.Equal("test-instance", binding.HostInstanceId);
        Assert.DoesNotContain(binding.NativeSession, binding.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(binding.NativeSession, owned.ToString(), StringComparison.Ordinal);
        await owned.CloseAsync(pair.Timeout.Token);
        await owned.CloseAsync(pair.Timeout.Token);
        Assert.True(owned.IsClosed);
        await server;
    }

    [Theory]
    [InlineData("provider")]
    [InlineData("workspace")]
    [InlineData("missing-workspace")]
    [InlineData("wrong-resource")]
    [InlineData("wrong-default")]
    [InlineData("peer-chat")]
    [InlineData("chat-provider")]
    [InlineData("chat-workspace")]
    [InlineData("turn")]
    [InlineData("active-turn")]
    [InlineData("missing-turns")]
    [InlineData("history-cursor")]
    [InlineData("steering-message")]
    [InlineData("queued-message")]
    [InlineData("invalid-queue")]
    [InlineData("catalogue-provider")]
    [InlineData("catalogue-workspace")]
    [InlineData("invalid-chat-provider")]
    public async Task UnprovenOrNonemptyChatCannotBecomeABindingButOnlyItsOwnedSessionIsCleanedUp(string mismatch)
    {
        await using var pair = await Pair.CreateAsync();
        var server = Task.Run(async () =>
        {
            await InitializeAsync(pair);
            var create = await ReceiveAsync(pair.Server);
            var resource = create.GetProperty("params").GetProperty("channel").GetString()!;
            await ReplyAsync(pair.Server, create, null);
            await AdvertiseAsync(pair, resource, mismatch);
            await CloseAsync(pair, resource);
        });
        await pair.Launcher.InitializeAsync(pair.Timeout.Token);
        var owned = await pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token);
        await Assert.ThrowsAsync<InvalidDataException>(() => owned.ObserveBindingAsync(pair.Timeout.Token));
        await owned.CloseAsync(pair.Timeout.Token);
        await server;
    }

    [Theory]
    [InlineData("claude", true)]
    [InlineData("copilotcli", false)]
    public async Task MissingCopilotOrModernAddressingFailsBeforeAnyCreation(string provider, bool modern)
    {
        await using var pair = await Pair.CreateAsync();
        var server = InitializeAsync(pair, provider, modern);
        await Assert.ThrowsAsync<InvalidDataException>(() => pair.Launcher.InitializeAsync(pair.Timeout.Token));
        Assert.False(pair.Launcher.CreationAttempted);
        await server;
    }

    [Fact]
    public async Task ExistingIdentityRejectionNeverProducesAnOwnedHandleOrCleanupRequest()
    {
        await using var pair = await Pair.CreateAsync();
        var server = Task.Run(async () =>
        {
            await InitializeAsync(pair);
            var create = await ReceiveAsync(pair.Server);
            await SendAsync(pair.Server, new { jsonrpc = "2.0", id = create.GetProperty("id").GetInt64(),
                error = new { code = -32003, message = "private-existing-session-id" } });
        });
        await pair.Launcher.InitializeAsync(pair.Timeout.Token);
        var error = await Assert.ThrowsAsync<AgentHostRpcException>(() => pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token));
        Assert.Equal(-32003, error.Code);
        Assert.DoesNotContain("private-existing", error.Message, StringComparison.Ordinal);
        await Assert.ThrowsAsync<InvalidOperationException>(() => pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token));
        await server;
        // Disposal has no owned handle and therefore cannot send disposeSession.
    }

    [Fact]
    public async Task CancelledCreationIsNotRetriedOrClaimedAsOwned()
    {
        await using var pair = await Pair.CreateAsync();
        await InitializeClientAsync(pair);
        using var cancellation = new CancellationTokenSource();
        var creating = pair.Launcher.CreateAsync(pair.Workspace, cancellation.Token);
        Assert.Equal("createSession", Method(await ReceiveAsync(pair.Server)));
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating);
        Assert.True(pair.Launcher.CreationAttempted);
        await Assert.ThrowsAsync<InvalidOperationException>(() => pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token));
    }

    [Fact]
    public async Task DisposalWaitsForTheInflightCreationAndClosesItsHandleExactlyOnce()
    {
        await using var pair = await Pair.CreateAsync();
        await InitializeClientAsync(pair);
        var creating = pair.Launcher.CreateAsync(pair.Workspace, pair.Timeout.Token);
        var create = await ReceiveAsync(pair.Server);
        var resource = create.GetProperty("params").GetProperty("channel").GetString()!;
        var disposing = pair.Launcher.DisposeAsync().AsTask();
        var secondDisposal = pair.Launcher.DisposeAsync().AsTask();
        await ReplyAsync(pair.Server, create, null);
        var owned = await creating;
        var closing = owned.CloseAsync(pair.Timeout.Token);
        await CloseAsync(pair, resource);
        await Task.WhenAll(disposing, secondDisposal, closing);
        Assert.True(owned.IsClosed);
        await owned.CloseAsync(pair.Timeout.Token);
    }

    private static async Task InitializeClientAsync(Pair pair)
    {
        var initializing = pair.Launcher.InitializeAsync(pair.Timeout.Token);
        await InitializeAsync(pair);
        await initializing;
    }

    private static async Task InitializeAsync(Pair pair, string provider = "copilotcli", bool modern = true)
    {
        var request = await ReceiveAsync(pair.Server);
        Assert.Equal("initialize", Method(request));
        Assert.Equal("ahp-root://", Assert.Single(request.GetProperty("params").GetProperty("initialSubscriptions").EnumerateArray()).GetString());
        await ReplyAsync(pair.Server, request, new
        {
            protocolVersion = "1.1.0", _meta = new Dictionary<string, object> { ["vscode.ahpSessionUris"] = modern },
            snapshots = new[] { new { resource = "ahp-root://", state = new { agents = new[] { new { provider } } } } }
        });
    }

    private static async Task AdvertiseAsync(Pair pair, string resource, string mismatch)
    {
        const string chat = "ahp-chat:/opaque-host-chat";
        var state = new Dictionary<string, object?>
        {
            ["provider"] = mismatch == "provider" ? "claude" : "copilotcli", ["lifecycle"] = "ready",
            ["workingDirectories"] = new[] { mismatch == "workspace" ? "file:///unrelated-workspace" : pair.WorkspaceUri },
            ["defaultChat"] = mismatch == "wrong-default" ? "ahp-chat:/another" : chat,
            ["chats"] = mismatch == "peer-chat" ? new[] { new { resource = chat }, new { resource = "ahp-chat:/peer" } }
                : [new { resource = chat }]
        };
        if (mismatch is "catalogue-provider" or "catalogue-workspace")
        {
            var summary = new Dictionary<string, object?> { ["resource"] = chat };
            if (mismatch == "catalogue-provider") summary["provider"] = "claude";
            else summary["workingDirectories"] = new[] { "file:///unrelated-workspace" };
            state["chats"] = new[] { summary };
        }
        if (mismatch == "missing-workspace") state.Remove("workingDirectories");
        var request = await ReceiveAsync(pair.Server);
        Assert.Equal("subscribe", Method(request));
        Assert.Equal(resource, request.GetProperty("params").GetProperty("channel").GetString());
        Assert.Equal(1, request.GetProperty("params").GetProperty("view").GetProperty("turns").GetInt32());
        await ReplyAsync(pair.Server, request, new { snapshot = new { resource = mismatch == "wrong-resource" ? "ahp-session:/someone-else" : resource, state } });
        if (mismatch is "provider" or "workspace" or "missing-workspace" or "wrong-resource" or "wrong-default" or "peer-chat" or "catalogue-provider" or "catalogue-workspace") return;
        request = await ReceiveAsync(pair.Server);
        Assert.Equal("subscribe", Method(request));
        Assert.Equal(chat, request.GetProperty("params").GetProperty("channel").GetString());
        var chatState = new Dictionary<string, object?> { ["turns"] = mismatch == "turn" ? new[] { new { id = "synthetic-turn" } } : [] };
        if (mismatch == "chat-provider") chatState["provider"] = "claude";
        if (mismatch == "chat-workspace") chatState["workingDirectories"] = new[] { "file:///another-workspace" };
        if (mismatch == "active-turn") chatState["activeTurn"] = new { id = "synthetic-active-turn" };
        if (mismatch == "missing-turns") chatState.Remove("turns");
        if (mismatch == "history-cursor") chatState["turnsNextCursor"] = "synthetic-history-cursor";
        if (mismatch == "steering-message") chatState["steeringMessage"] = new { text = "synthetic pending message" };
        if (mismatch == "queued-message") chatState["queuedMessages"] = new[] { new { text = "synthetic queued message" } };
        if (mismatch == "invalid-queue") chatState["queuedMessages"] = "invalid";
        if (mismatch == "invalid-chat-provider") chatState["provider"] = 42;
        await ReplyAsync(pair.Server, request, new { snapshot = new { resource = chat, state = chatState } });
    }

    private static async Task CloseAsync(Pair pair, string resource)
    {
        var close = await ReceiveAsync(pair.Server);
        Assert.Equal("disposeSession", Method(close));
        Assert.Equal(resource, close.GetProperty("params").GetProperty("channel").GetString());
        await ReplyAsync(pair.Server, close, null);
    }

    private static string? Method(JsonElement request) => request.GetProperty("method").GetString();
    private static async Task<JsonElement> ReceiveAsync(WebSocket socket)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var bytes = new MemoryStream();
        var buffer = new byte[4096];
        ValueWebSocketReceiveResult result;
        do { result = await socket.ReceiveAsync(buffer.AsMemory(), deadline.Token); bytes.Write(buffer, 0, result.Count); }
        while (!result.EndOfMessage);
        using var document = JsonDocument.Parse(bytes.ToArray());
        return document.RootElement.Clone();
    }

    private static Task SendAsync(WebSocket socket, object message) => socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(message),
        WebSocketMessageType.Text, true, CancellationToken.None);
    private static Task ReplyAsync(WebSocket socket, JsonElement request, object? result) => SendAsync(socket,
        new { jsonrpc = "2.0", id = request.GetProperty("id").GetInt64(), result });

    private sealed class Pair(AgentHostTestSessionLauncher launcher, WebSocket server, string workspace) : IAsyncDisposable
    {
        public AgentHostTestSessionLauncher Launcher { get; } = launcher;
        public WebSocket Server { get; } = server;
        public string Workspace { get; } = workspace;
        public string WorkspaceUri => new Uri(Workspace + Path.DirectorySeparatorChar).AbsoluteUri.TrimEnd('/');
        public CancellationTokenSource Timeout { get; } = new(TimeSpan.FromSeconds(10));
        public static async Task<Pair> CreateAsync()
        {
            var id = Guid.NewGuid().ToString("N");
            var workspace = Path.Combine(Path.GetTempPath(), "constellate-owned-ahp-tests-" + id);
            Directory.CreateDirectory(Path.Combine(workspace, ".git"));
            var pipeName = "co" + id[..8];
            var serverPipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1,
                PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            var clientPipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await Task.WhenAll(serverPipe.WaitForConnectionAsync(), clientPipe.ConnectAsync());
            var endpoint = new AgentHostEndpoint("editor", 123, "test-instance", "1.1.0", @"\\.\pipe\synthetic", "synthetic-secret");
            return new(new AgentHostTestSessionLauncher(WebSocket.CreateFromStream(clientPipe, false, null, System.Threading.Timeout.InfiniteTimeSpan), endpoint),
                WebSocket.CreateFromStream(serverPipe, true, null, System.Threading.Timeout.InfiniteTimeSpan), workspace);
        }
        public async ValueTask DisposeAsync()
        {
            try { await Launcher.DisposeAsync(); }
            finally
            {
                Server.Dispose(); Timeout.Dispose();
                var temporaryRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                var target = Path.GetFullPath(Workspace);
                if (target.StartsWith(temporaryRoot + "constellate-owned-ahp-tests-", StringComparison.OrdinalIgnoreCase))
                    Directory.Delete(target, recursive: true);
            }
        }
    }
}
