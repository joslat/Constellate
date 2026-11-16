using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace Constellate.Budget;

/// <summary>Only connect and account.getQuota, on the SDK owner's loopback port. Never a public RPC client.</summary>
internal static class QuotaWire
{
    public static async Task<BudgetReading> ReadAsync(int ownedPort, string token, TimeProvider clock, CancellationToken ct)
    {
        if (ownedPort is < 1 or > 65535 || token.Length is < 16 or > 8192 || token.Any(char.IsControl) || token.Any(char.IsWhiteSpace)) QuotaJson.Invalid();
        using var socket = new TcpClient(AddressFamily.InterNetwork);
        await socket.ConnectAsync(IPAddress.Loopback, ownedPort, ct);
        await using var stream = socket.GetStream();
        await QuotaFrames.WriteAsync(stream, new { jsonrpc = "2.0", id = 1, method = "connect", @params = new { token } }, ct);
        var ack = await ResponseAsync(stream, 1, ct);
        // Fail closed to this experimental pinned protocol/runtime pair; no legacy unauthenticated fallback.
        if (ack.ValueKind != JsonValueKind.Object || !ack.TryGetProperty("ok", out var ok) || ok.ValueKind != JsonValueKind.True ||
            !ack.TryGetProperty("protocolVersion", out var protocol) || protocol.ValueKind != JsonValueKind.Number || !protocol.TryGetInt32(out var version) || version != 3 ||
            !ack.TryGetProperty("version", out var runtime) || runtime.ValueKind != JsonValueKind.String || runtime.GetString() != "1.0.109") QuotaJson.Invalid();
        await QuotaFrames.WriteAsync(stream, new { jsonrpc = "2.0", id = 2, method = "account.getQuota", @params = new { } }, ct);
        return QuotaJson.Parse(await ResponseAsync(stream, 2, ct), clock.GetUtcNow());
    }

    private static async Task<JsonElement> ResponseAsync(Stream stream, int expectedId, CancellationToken ct)
    {
        for (var unsolicited = 0; unsolicited < 32; unsolicited++)
        {
            var message = await QuotaFrames.ReadAsync(stream, ct);
            if (message.ValueKind != JsonValueKind.Object || !message.TryGetProperty("jsonrpc", out var rpc) || rpc.ValueKind != JsonValueKind.String || rpc.GetString() != "2.0") QuotaJson.Invalid();
            if (message.TryGetProperty("method", out var method))
            {
                if (method.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(method.GetString())) QuotaJson.Invalid();
                if (message.TryGetProperty("id", out var reverseId))
                {
                    if (reverseId.ValueKind is not (JsonValueKind.String or JsonValueKind.Number or JsonValueKind.Null)) QuotaJson.Invalid();
                    await QuotaFrames.WriteAsync(stream, new { jsonrpc = "2.0", id = reverseId,
                        error = new { code = -32601, message = "Quota reader has no callable capabilities." } }, ct);
                }
                continue; // Native text in notifications is never retained or forwarded.
            }
            JsonElement result = default;
            if (!message.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.Number || !id.TryGetInt32(out var actual) || actual != expectedId ||
                message.TryGetProperty("error", out _) || !message.TryGetProperty("result", out result)) QuotaJson.Invalid();
            return result;
        }
        QuotaJson.Invalid();
        return default;
    }
}
