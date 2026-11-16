using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text.Json;
using System.Threading.Channels;

namespace Constellate.Recorder.Ahp;

public sealed record AgentHostReverseRequestCounts(int Total, int ResourceRead, int ResourceWrite,
    int Permission, int Authentication, int Other);

public sealed class AgentHostRpcException(int code) : IOException($"Agent Host rejected the request (RPC code {code}).")
{
    public int Code { get; } = code;
}

/// <summary>Private transport shared by the read observer and the separately scoped test launcher.</summary>
internal sealed class AgentHostRpcConnection : IAsyncDisposable
{
    // Preserve the explicit remote-error classification even when its code is malformed.
    // The outer exception remains a protocol-data failure for read-only callers.
    private sealed class RemoteRejectionMarker() : Exception("Agent Host returned an explicit RPC error envelope.");
    internal static bool IsRemoteRejection(Exception? error) => error is AgentHostRpcException ||
        error is InvalidDataException { InnerException: RemoteRejectionMarker };

    public const int MaxMessageBytes = 4 * 1024 * 1024;
    private static readonly string[] ProtocolVersions = ["1.1.0", "1.0.0", "0.9.0", "0.10.0"];
    private readonly WebSocket socket;
    private readonly IDisposable? transportOwner;
    private readonly CancellationTokenSource lifetime = new();
    private readonly SemaphoreSlim sendLock = new(1, 1);
    private readonly ConcurrentDictionary<long, TaskCompletionSource<JsonElement>> pending = new();
    private readonly Channel<JsonElement> notifications = Channel.CreateBounded<JsonElement>(256);
    private readonly Task reader;
    private long nextId;
    private int reverseRead, reverseWrite, reversePermission, reverseAuthentication, reverseOther;

    public AgentHostReverseRequestCounts ReverseRequests
    {
        get
        {
            var read = Volatile.Read(ref reverseRead); var write = Volatile.Read(ref reverseWrite);
            var permission = Volatile.Read(ref reversePermission); var authentication = Volatile.Read(ref reverseAuthentication);
            var other = Volatile.Read(ref reverseOther);
            return new(read + write + permission + authentication + other, read, write, permission, authentication, other);
        }
    }

    /// <summary>Accepts an already connected WebSocket; useful for deterministic transport tests.</summary>
    public AgentHostRpcConnection(WebSocket socket, IDisposable? transportOwner = null)
    {
        this.socket = socket;
        this.transportOwner = transportOwner;
        reader = ReadLoopAsync();
    }

    public static async Task<AgentHostRpcConnection> ConnectAsync(AgentHostEndpoint endpoint, CancellationToken ct = default)
    {
        var handler = new SocketsHttpHandler
        {
            UseProxy = false, AllowAutoRedirect = false,
            ConnectCallback = async (_, token) =>
            {
                if (OperatingSystem.IsWindows())
                {
                    const string prefix = @"\\.\pipe\";
                    if (!endpoint.Path.StartsWith(prefix, StringComparison.Ordinal)) throw new IOException("The published endpoint is not a local named pipe.");
                    var pipe = new NamedPipeClientStream(".", endpoint.Path[prefix.Length..], PipeDirection.InOut, PipeOptions.Asynchronous);
                    try { await pipe.ConnectAsync(token); return pipe; }
                    catch { pipe.Dispose(); throw; }
                }
                var unix = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                try { await unix.ConnectAsync(new UnixDomainSocketEndPoint(endpoint.Path), token); return new NetworkStream(unix, ownsSocket: true); }
                catch { unix.Dispose(); throw; }
            }
        };
        var invoker = new HttpMessageInvoker(handler);
        var socket = new ClientWebSocket();
        socket.Options.HttpVersion = HttpVersion.Version11;
        socket.Options.HttpVersionPolicy = HttpVersionPolicy.RequestVersionExact;
        try
        {
            await socket.ConnectAsync(new Uri("ws://localhost/?tkn=" + Uri.EscapeDataString(endpoint.ConnectionToken)), invoker, ct);
            return new AgentHostRpcConnection(socket, invoker);
        }
        catch
        {
            socket.Dispose(); invoker.Dispose();
            // Do not surface upgrade errors that could contain the token-bearing URL.
            ct.ThrowIfCancellationRequested();
            throw new IOException("Could not connect to the published local Agent Host endpoint.");
        }
    }

    public async Task<JsonElement> InitializeAsync(string clientName, string[] initialSubscriptions,
        bool modernIdentities, CancellationToken ct = default)
    {
        var parameters = new Dictionary<string, object>
        {
            ["channel"] = "ahp-root://", ["protocolVersions"] = ProtocolVersions,
            ["clientId"] = Guid.NewGuid().ToString("D"), ["clientInfo"] = new { name = clientName, version = "0.1.0" },
            ["initialSubscriptions"] = initialSubscriptions
        };
        if (modernIdentities) parameters["_meta"] = new Dictionary<string, object>
        { ["vscode.ahpSessionUris"] = true, ["vscode.ahpChatUris"] = true };
        var result = await RequestAsync("initialize", parameters, ct);
        if (result.ValueKind != JsonValueKind.Object || !result.TryGetProperty("protocolVersion", out var version) ||
            version.ValueKind != JsonValueKind.String || !ProtocolVersions.Contains(version.GetString(), StringComparer.Ordinal))
            throw new InvalidDataException("Agent Host did not select an offered AHP protocol version.");
        return result;
    }

    public IAsyncEnumerable<JsonElement> ReadNotificationsAsync(CancellationToken ct = default) => notifications.Reader.ReadAllAsync(ct);

    internal async Task<JsonElement> RequestAsync(string method, object parameters, CancellationToken ct)
    {
        using var requestLifetime = CancellationTokenSource.CreateLinkedTokenSource(ct, lifetime.Token);
        ct = requestLifetime.Token;
        ct.ThrowIfCancellationRequested();
        var id = Interlocked.Increment(ref nextId);
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        pending[id] = completion;
        using var cancelled = ct.Register(() => completion.TrySetCanceled(ct));
        try
        {
            await SendAsync(JsonSerializer.SerializeToUtf8Bytes(new { jsonrpc = "2.0", id, method, @params = parameters }), ct);
            return await completion.Task;
        }
        finally { pending.TryRemove(id, out _); }
    }

    private async Task SendAsync(byte[] bytes, CancellationToken ct)
    {
        await sendLock.WaitAsync(ct);
        try { await socket.SendAsync(bytes, WebSocketMessageType.Text, true, ct); }
        finally { sendLock.Release(); }
    }

    private async Task ReadLoopAsync()
    {
        Exception? failure = null;
        try
        {
            var buffer = new byte[8192];
            while (!lifetime.IsCancellationRequested)
            {
                using var bytes = new MemoryStream();
                ValueWebSocketReceiveResult received;
                do
                {
                    received = await socket.ReceiveAsync(buffer.AsMemory(), lifetime.Token);
                    if (received.MessageType == WebSocketMessageType.Close) throw new EndOfStreamException("Agent Host disconnected.");
                    if (received.MessageType != WebSocketMessageType.Text || bytes.Length + received.Count > MaxMessageBytes)
                        throw new InvalidDataException("Agent Host sent an unsupported or oversized message.");
                    bytes.Write(buffer, 0, received.Count);
                } while (!received.EndOfMessage);
                using var document = JsonDocument.Parse(bytes.ToArray());
                var message = document.RootElement;
                if (message.TryGetProperty("id", out var id) && message.TryGetProperty("method", out var reverseMethod))
                {
                    switch (reverseMethod.ValueKind == JsonValueKind.String ? reverseMethod.GetString() : null)
                    {
                        case "resourceRead": Interlocked.Increment(ref reverseRead); break;
                        case "resourceWrite": Interlocked.Increment(ref reverseWrite); break;
                        case "requestPermission": Interlocked.Increment(ref reversePermission); break;
                        case "requestAuthentication": case "authenticate": Interlocked.Increment(ref reverseAuthentication); break;
                        default: Interlocked.Increment(ref reverseOther); break;
                    }
                    await SendAsync(JsonSerializer.SerializeToUtf8Bytes(new
                    {
                        jsonrpc = "2.0", id = id.Clone(), error = new { code = -32601, message = "Client has no callable capabilities." }
                    }), lifetime.Token);
                }
                else if (id.ValueKind == JsonValueKind.Number && id.TryGetInt64(out var requestId) && pending.TryRemove(requestId, out var completion))
                {
                    if (message.TryGetProperty("error", out var error))
                    {
                        completion.TrySetException(error.ValueKind == JsonValueKind.Object && error.TryGetProperty("code", out var code) &&
                            code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out var number)
                            ? new AgentHostRpcException(number) : new InvalidDataException("Agent Host returned a malformed RPC error.", new RemoteRejectionMarker()));
                    }
                    else if (message.TryGetProperty("result", out var result)) completion.TrySetResult(result.Clone());
                    else completion.TrySetException(new InvalidDataException("Agent Host response has no result."));
                }
                else if (message.TryGetProperty("method", out _) && !notifications.Writer.TryWrite(message.Clone()))
                    throw new IOException("Agent Host observation buffer filled; reconnect and take a new snapshot.");
            }
        }
        catch (Exception error) when (error is IOException or InvalidDataException or WebSocketException or OperationCanceledException or JsonException or InvalidOperationException)
        { failure = error; }
        finally
        {
            failure ??= new EndOfStreamException("Agent Host connection closed.");
            foreach (var completion in pending.Values) completion.TrySetException(failure);
            notifications.Writer.TryComplete(failure);
            await lifetime.CancelAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await lifetime.CancelAsync();
        socket.Abort();
        await reader;
        socket.Dispose(); transportOwner?.Dispose(); lifetime.Dispose(); sendLock.Dispose();
    }
}
