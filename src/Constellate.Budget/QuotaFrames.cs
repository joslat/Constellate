using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Constellate.Budget;

/// <summary>One bounded UTF-8 LSP frame. No SDK internals or session transport is exposed.</summary>
internal static class QuotaFrames
{
    private const int MaxBody = 65_536;
    private const int MaxHeader = 4096;
    public static async Task<JsonElement> ReadAsync(Stream stream, CancellationToken ct)
    {
        var header = new StringBuilder();
        var one = new byte[1];
        while (!header.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            if (header.Length == MaxHeader || await stream.ReadAsync(one, ct) != 1 || one[0] > 127) QuotaJson.Invalid();
            header.Append((char)one[0]);
        }
        int? length = null;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in header.ToString()[..^4].Split("\r\n", StringSplitOptions.None))
        {
            var colon = line.IndexOf(':');
            if (colon <= 0 || line.Any(character => char.IsControl(character))) QuotaJson.Invalid();
            var name = line[..colon];
            var value = line[(colon + 1)..].Trim();
            if (!names.Add(name)) QuotaJson.Invalid();
            if (name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
            {
                if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed is < 1 or > MaxBody) QuotaJson.Invalid();
                length = parsed;
            }
            else if (name.Equals("Content-Type", StringComparison.OrdinalIgnoreCase) &&
                !value.Equals("application/vscode-jsonrpc; charset=utf-8", StringComparison.OrdinalIgnoreCase) &&
                !value.Equals("application/json; charset=utf-8", StringComparison.OrdinalIgnoreCase)) QuotaJson.Invalid();
        }
        if (length is null) QuotaJson.Invalid();
        var body = new byte[length.Value];
        await stream.ReadExactlyAsync(body, ct);
        using var document = JsonDocument.Parse(new UTF8Encoding(false, true).GetString(body), new JsonDocumentOptions { MaxDepth = 16 });
        var result = document.RootElement.Clone();
        QuotaJson.ValidateStructure(result);
        return result;
    }

    public static async Task WriteAsync(Stream stream, object message, CancellationToken ct)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(message);
        if (body.Length > MaxBody) QuotaJson.Invalid();
        var header = Encoding.ASCII.GetBytes("Content-Length: " + body.Length.ToString(CultureInfo.InvariantCulture) + "\r\n\r\n");
        await stream.WriteAsync(header.Concat(body).ToArray(), ct);
        await stream.FlushAsync(ct);
    }
}
