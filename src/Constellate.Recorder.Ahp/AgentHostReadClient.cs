using System.Net.WebSockets;
using System.Text.Json;

namespace Constellate.Recorder.Ahp;

/// <summary>A bounded feasibility client: handshake, reads and passive subscriptions only.</summary>
public sealed class AgentHostReadClient : IAsyncDisposable
{
    public const int MaxMessageBytes = AgentHostRpcConnection.MaxMessageBytes;
    private readonly AgentHostRpcConnection connection;
    public AgentHostReverseRequestCounts ReverseRequests => connection.ReverseRequests;

    public AgentHostReadClient(WebSocket socket, IDisposable? transportOwner = null)
        : this(new AgentHostRpcConnection(socket, transportOwner)) { }

    private AgentHostReadClient(AgentHostRpcConnection connection) => this.connection = connection;

    public static async Task<AgentHostReadClient> ConnectAsync(AgentHostEndpoint endpoint, CancellationToken ct = default) =>
        new(await AgentHostRpcConnection.ConnectAsync(endpoint, ct));

    public Task<JsonElement> InitializeAsync(CancellationToken ct = default) =>
        connection.InitializeAsync("Constellate read-only spike", [], false, ct);

    public Task<JsonElement> ListSessionsAsync(int limit = 50, string? cursor = null, CancellationToken ct = default)
    {
        if (limit is < 1 or > 1000) throw new ArgumentOutOfRangeException(nameof(limit));
        var parameters = new Dictionary<string, object> { ["channel"] = "ahp-root://", ["limit"] = limit };
        if (cursor is not null) parameters["cursor"] = cursor;
        return connection.RequestAsync("listSessions", parameters, ct);
    }

    public Task<JsonElement> SubscribeAsync(string resource, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(resource, UriKind.Absolute, out _)) throw new ArgumentException("An existing channel URI is required.", nameof(resource));
        return connection.RequestAsync("subscribe", new { channel = resource, view = new { turns = 1 }, delivery = new { maxLatencyMs = 0 } }, ct);
    }

    public IAsyncEnumerable<JsonElement> ReadNotificationsAsync(CancellationToken ct = default) => connection.ReadNotificationsAsync(ct);

    public ValueTask DisposeAsync() => connection.DisposeAsync();
}
