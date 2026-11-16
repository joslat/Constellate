using System.Net;
using System.Text;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>Private launcher input, not a registration request or evidence of native session ownership.</summary>
internal sealed class BridgeConnection(Uri endpoint, string? conversationId, string token)
{
    public Uri Endpoint { get; } = endpoint;
    public string? ConversationId { get; } = conversationId;
    public string Token { get; } = token;

    public static async Task<BridgeConnection> LoadAsync(string path, CancellationToken ct)
    {
        if (!Path.IsPathFullyQualified(path)) WireInput.Invalid();
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        if (file.Length > ContractLimits.MaxIngressBytes) WireInput.Invalid();
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        if (buffer.Length > ContractLimits.MaxIngressBytes) WireInput.Invalid();
        var json = WireInput.Parse(new UTF8Encoding(false, true).GetString(buffer.ToArray()));
        WireInput.Object(json, "version", "endpoint", "grantId", "workspace", "session", "tokenVariable", "conversationId");
        if (!json.TryGetProperty("version", out var version) || !version.TryGetInt32(out var number) || number != 1) WireInput.Invalid();
        foreach (var name in new[] { "grantId", "workspace", "session" })
            SceneEventValidation.Identifier(WireInput.Text(json, name));
        var endpoint = WireInput.Text(json, "endpoint", 2048);
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttp ||
            !IPAddress.TryParse(address.Host.Trim('[', ']'), out var ip) || !IPAddress.IsLoopback(ip) ||
            address.AbsolutePath != "/mcp" || address.Query.Length != 0 || address.Fragment.Length != 0 || address.UserInfo.Length != 0)
            WireInput.Invalid();
        var variable = WireInput.Text(json, "tokenVariable", 128);
        if (!(char.IsAsciiLetter(variable[0]) || variable[0] == '_') ||
            variable.Any(character => !(char.IsAsciiLetterOrDigit(character) || character == '_'))) WireInput.Invalid();
        var token = Environment.GetEnvironmentVariable(variable);
        if (token is null || token.Length is < 16 or > 8192 || token.Any(char.IsWhiteSpace) || token.Any(char.IsControl)) WireInput.Invalid();
        var conversation = json.TryGetProperty("conversationId", out _)
            ? WireInput.Text(json, "conversationId", 8192) : null;
        if (conversation?.Any(char.IsControl) == true) WireInput.Invalid();
        return new(address!, conversation, token!);
    }
}
