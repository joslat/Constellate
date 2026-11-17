using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Constellate.Mind.Host;

/// <summary>Literal edits only: existing bytes are kept; no environment values are evaluated.</summary>
internal static class WorkspaceConfiguration
{
    internal const string Begin = "<!-- constellate:begin -->";
    internal const string End = "<!-- constellate:end -->";
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private const string Instructions = "Constellate supplies shared rules through read_decision, list_decisions, read_evidence and propose_revision.\n" +
        "Read the relevant rule before editing; propose changes with evidence. Only the human composer approves a rule.\n" +
        "Configuration alone does not attach a session. A trusted launcher supplies each private session connection; missing facts are not reported.";

    internal static byte[] Merge(int id, byte[]? original)
    {
        var bytes = original ?? [];
        var bom = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? 3 : 0;
        var text = Utf8.GetString(bytes, bom, bytes.Length - bom);
        if (text.Contains('\0')) throw Conflict();
        if (id == 4) return Mcp(bytes, bom, text);
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        string addition;
        switch (id)
        {
            case 0: addition = MissingLines(text, ["*"], newline); break;
            case 1: addition = MissingLines(text, [".cypherlite/", "*.lock", ".cypherlite.writer"], newline); break;
            case 2:
                var block = Begin + newline + Instructions.Replace("\n", newline, StringComparison.Ordinal) + newline + End;
                var begin = text.IndexOf(Begin, StringComparison.Ordinal);
                var end = text.IndexOf(End, StringComparison.Ordinal);
                if (begin >= 0 || end >= 0)
                {
                    if (begin < 0 || end < begin || begin > 0 && text[begin - 1] != '\n' ||
                        end + End.Length < text.Length && text[end + End.Length] is not ('\r' or '\n') ||
                        text.IndexOf(Begin, begin + Begin.Length, StringComparison.Ordinal) >= 0 ||
                        text.IndexOf(End, end + End.Length, StringComparison.Ordinal) >= 0 ||
                        text[begin..(end + End.Length)] != block) throw Conflict();
                    return bytes;
                }
                addition = block + newline;
                break;
            case 3:
                addition = HasImport(text) ? "" : "@AGENTS.md" + newline;
                break;
            default: throw Conflict();
        }
        if (addition.Length == 0) return bytes;
        return [.. bytes, .. Utf8.GetBytes((text.Length > 0 && !text.EndsWith('\n') ? newline : "") + addition)];
    }

    private static bool HasImport(string text)
    {
        char? fence = null;
        var fenceLength = 0;
        var comment = false;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            var runLength = 0;
            if (line.Length > 0 && line[0] is '`' or '~')
                while (runLength < line.Length && line[runLength] == line[0]) runLength++;
            if (fence is not null)
            {
                if (line.Length > 0 && line[0] == fence && runLength >= fenceLength && string.IsNullOrWhiteSpace(line[runLength..]))
                    fence = null;
                continue; // Comment-looking syntax inside a fence is literal example text.
            }
            if (line.Contains("<!--", StringComparison.Ordinal)) comment = true;
            if (comment)
            {
                if (line.Contains("-->", StringComparison.Ordinal)) comment = false;
                continue;
            }
            if (runLength >= 3)
            {
                fence = line[0];
                fenceLength = runLength;
                continue;
            }
            if (fence is null && line is "@AGENTS.md" or "@./AGENTS.md") return true;
        }
        if (fence is not null || comment) throw Conflict();
        return false;
    }

    private static string MissingLines(string text, string[] required, string newline)
    {
        var lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToHashSet(StringComparer.Ordinal);
        // A later negation could undo the safety policy. Do not claim the engine/recovery data is ignored.
        if (lines.Any(line => line.StartsWith('!'))) throw Conflict();
        return string.Concat(required.Where(line => !lines.Contains(line)).Select(line => line + newline));
    }

    private static byte[] Mcp(byte[] bytes, int bom, string text)
    {
        var expected = JsonSerializer.SerializeToElement(new
        {
            type = "stdio", command = "dotnet",
            args = new[] { "${CONSTELLATE_MIND_HOST_DLL}", "bridge", "--connection-env", "CONSTELLATE_MIND_CONNECTION" },
            tools = AgentTools.Definitions.Select(tool => tool.Name).ToArray()
        });
        if (bytes.Length == 0) return Utf8.GetBytes("{\n  \"mcpServers\": {\n    \"constellate\": " + expected.GetRawText() + "\n  }\n}\n");
        var input = bytes.AsSpan(bom);
        var reader = new Utf8JsonReader(input, new JsonReaderOptions { MaxDepth = 32 });
        var objects = new Stack<HashSet<string>>();
        long rootEnd = -1, serversEnd = -1;
        var serversDepth = -1;
        string? property = null;
        while (reader.Read())
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.StartObject:
                    if (reader.CurrentDepth == 1 && property == "mcpServers") serversDepth = reader.CurrentDepth;
                    objects.Push(new(StringComparer.Ordinal));
                    break;
                case JsonTokenType.PropertyName:
                    property = reader.GetString()!;
                    if (!objects.Peek().Add(property)) throw Conflict();
                    break;
                case JsonTokenType.EndObject:
                    objects.Pop();
                    if (reader.CurrentDepth == 0) rootEnd = reader.TokenStartIndex;
                    if (reader.CurrentDepth == serversDepth) { serversEnd = reader.TokenStartIndex; serversDepth = -1; }
                    break;
            }
        }
        using var json = JsonDocument.Parse(input.ToArray(), new JsonDocumentOptions { MaxDepth = 32 });
        var root = json.RootElement;
        if (root.ValueKind != JsonValueKind.Object || rootEnd < 0) throw Conflict();
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        string inserted;
        long offset;
        if (root.TryGetProperty("mcpServers", out var servers))
        {
            if (servers.ValueKind != JsonValueKind.Object || serversEnd < 0) throw Conflict();
            if (servers.TryGetProperty("constellate", out var entry))
            {
                if (!JsonNode.DeepEquals(JsonNode.Parse(entry.GetRawText()), JsonNode.Parse(expected.GetRawText()))) throw Conflict();
                return bytes;
            }
            offset = serversEnd + bom;
            inserted = (servers.EnumerateObject().Any() ? "," : "") + newline + "    \"constellate\": " + expected.GetRawText() + newline + "  ";
        }
        else
        {
            offset = rootEnd + bom;
            inserted = (root.EnumerateObject().Any() ? "," : "") + newline + "  \"mcpServers\": {\"constellate\": " + expected.GetRawText() + "}" + newline;
        }
        byte[] merged = [.. bytes.AsSpan(0, (int)offset), .. Utf8.GetBytes(inserted), .. bytes.AsSpan((int)offset)];
        using var verified = JsonDocument.Parse(merged.AsMemory(bom));
        if (!JsonNode.DeepEquals(JsonNode.Parse(verified.RootElement.GetProperty("mcpServers").GetProperty("constellate").GetRawText()),
                JsonNode.Parse(expected.GetRawText()))) throw Conflict();
        return merged;
    }

    internal static InvalidDataException Conflict() => new("initialization_conflict");
}
