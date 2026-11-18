using System.Text.Json;

namespace Constellate.Recorder.Hooks;

/// <summary>Only unwraps known MCP content containers; it grants no tool or ledger authority.</summary>
internal static class CliMcpContent
{
    internal static JsonElement Unwrap(JsonElement value, int depth = 0, bool rejectErrors = false)
    {
        if (depth > 5) throw new InvalidDataException("cli_mcp_content_invalid");
        if (value.ValueKind == JsonValueKind.String)
        { using var document = JsonDocument.Parse(value.GetString()!); CliJson.RejectDuplicates(document.RootElement); return Unwrap(document.RootElement, depth + 1, rejectErrors); }
        if (value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == 1 && value[0].ValueKind == JsonValueKind.Object &&
            value[0].TryGetProperty("type", out var type) && type.GetString() == "text") return Unwrap(value[0].GetProperty("text"), depth + 1, rejectErrors);
        if (value.ValueKind == JsonValueKind.Object)
        {
            if (rejectErrors && value.TryGetProperty("isError", out var error) && (error.ValueKind != JsonValueKind.False))
                throw new InvalidDataException("cli_mcp_content_invalid");
            foreach (var name in new[] { "structuredContent", "structured_content", "content" })
                if (value.TryGetProperty(name, out var nested)) return Unwrap(nested, depth + 1, rejectErrors);
        }
        return value.Clone();
    }
}
