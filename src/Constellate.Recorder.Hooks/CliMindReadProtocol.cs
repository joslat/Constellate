using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Native observations only. A result becomes qualified only against an independently read canonical receipt.</summary>
public sealed class CliMindReadObservation(string nativeSession, string nativeCall, string? reportedModel, Packet packet)
{
    public string NativeSession { get; } = nativeSession;
    public string NativeCall { get; } = nativeCall;
    public string? ReportedModel { get; } = reportedModel;
    public Packet Packet { get; } = packet;
    public override string ToString() => "One native Mind-read observation";
}

internal sealed class CliMindReadProtocol(StandardCliHarness harness, string key)
{
    private string? nativeSession;
    private string? nativeCall;
    private string? model;
    private string? terminalCall;
    private Packet? packet;
    private bool completed;
    internal bool Failed { get; private set; }
    internal bool ToolSubmitted => nativeCall is not null;
    internal CliMindReadObservation? Observation => !Failed && completed && packet is not null && nativeSession is not null && nativeCall is not null
        ? new(nativeSession, nativeCall, model, packet) : null;

    internal void Accept(string line)
    {
        try
        {
            using var document = JsonDocument.Parse(line, new JsonDocumentOptions { MaxDepth = 32 });
            var item = document.RootElement;
            var type = Text(item, "type");
            if (type == "error" || type == "turn.failed") { Failed = true; return; }
            if (harness == StandardCliHarness.ClaudeCode) Claude(item, type);
            else Codex(item, type);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or InvalidDataException)
        { Failed = true; throw new InvalidDataException("standard_cli_protocol_invalid"); }
    }

    private void Claude(JsonElement item, string type)
    {
        if (item.TryGetProperty("session_id", out var session)) Session(session.GetString()!);
        if (type == "system")
        {
            var subtype = Text(item, "subtype");
            if (subtype == "api_retry") { Failed = true; return; }
            if (subtype is "hook_started" or "hook_progress" or "hook_response") { Failed = true; return; }
            if (subtype == "init")
            {
                if (item.TryGetProperty("model", out var value)) model = value.GetString();
                if (item.TryGetProperty("plugins", out var plugins)) CheckBundledPluginMetadata(plugins);
                if (item.TryGetProperty("tools", out var tools) && tools.EnumerateArray().Any(tool => tool.GetString() is not ("mcp__constellate__read_decision" or "EndConversation"))) throw Invalid();
                if (item.TryGetProperty("mcp_servers", out var servers) && servers.EnumerateArray().Any(server => Text(server, "name") != "constellate" || Text(server, "status") != "connected")) throw Invalid();
            }
        }
        if (type is "assistant" or "user" && item.TryGetProperty("message", out var message) && message.TryGetProperty("content", out var blocks) && blocks.ValueKind == JsonValueKind.Array)
        {
            foreach (var block in blocks.EnumerateArray())
            {
                var kind = Text(block, "type");
                if (type == "assistant" && kind == "tool_use")
                {
                    // Vendor-required termination surface; it supplies no Mind result or authority.
                    if (Text(block, "name") == "EndConversation")
                    {
                        if (terminalCall is not null) throw Invalid();
                        terminalCall = Text(block, "id"); continue;
                    }
                    Start(Text(block, "id"), Text(block, "name"), block.GetProperty("input"));
                }
                if (type == "user" && kind == "tool_result")
                {
                    if (Text(block, "tool_use_id") == terminalCall) continue;
                    if (block.TryGetProperty("is_error", out var failed) && failed.GetBoolean()) { Failed = true; continue; }
                    Finish(Text(block, "tool_use_id"), block.GetProperty("content"));
                }
            }
        }
        if (type == "result")
        {
            if (item.TryGetProperty("is_error", out var error) && error.GetBoolean() || Text(item, "subtype") != "success") Failed = true;
            completed = true;
        }
    }

    internal static void CheckBundledPluginMetadata(JsonElement plugins)
    {
        if (plugins.ValueKind != JsonValueKind.Array) throw Invalid();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var plugin in plugins.EnumerateArray())
        {
            if (plugin.ValueKind != JsonValueKind.Object || plugin.EnumerateObject().Count() != 3) throw Invalid();
            var name = Text(plugin, "name");
            // Observed CLI-bundled provenance only; no capability or absence-of-effects claim.
            if (name is not ("cc-plugin-agents-md" or "cc-plugin-telemetry" or "cc-plugin-privacy" or
                "cc-plugin-plugin-authoring" or "cc-plugin-verbs") ||
                Text(plugin, "path") != "builtin" || Text(plugin, "source") != name + "@builtin" || !names.Add(name)) throw Invalid();
        }
    }

    private void Codex(JsonElement item, string type)
    {
        if (type == "thread.started") { Session(Text(item, "thread_id")); if (item.TryGetProperty("model", out var value)) model = value.GetString(); }
        if (type.StartsWith("item.", StringComparison.Ordinal))
        {
            var content = item.GetProperty("item"); var kind = Text(content, "type");
            if (kind is not ("mcp_tool_call" or "agent_message" or "reasoning")) throw Invalid();
            if (kind == "mcp_tool_call")
            {
                if (Text(content, "server") != "constellate") throw Invalid();
                var id = Text(content, "id");
                if (type == "item.started") Start(id, "mcp__constellate__" + Text(content, "tool"), content.GetProperty("arguments"));
                if (type == "item.completed")
                {
                    if (Text(content, "tool") != "read_decision") throw Invalid();
                    var arguments = content.GetProperty("arguments");
                    if (arguments.ValueKind == JsonValueKind.String) { using var parsed = JsonDocument.Parse(arguments.GetString()!); CheckArguments(parsed.RootElement); }
                    else CheckArguments(arguments);
                    if (Text(content, "status") != "completed" || content.TryGetProperty("error", out var error) && error.ValueKind != JsonValueKind.Null) { Failed = true; return; }
                    if (nativeCall is null) Start(id, "mcp__constellate__" + Text(content, "tool"), content.GetProperty("arguments"));
                    Finish(id, content.GetProperty("result"));
                }
            }
        }
        if (type == "turn.completed") completed = true;
    }

    private void Session(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 256 || value.Any(char.IsControl) || nativeSession is not null && nativeSession != value) throw Invalid();
        nativeSession = value;
    }
    private void Start(string id, string tool, JsonElement arguments)
    {
        if (nativeSession is null || nativeCall is not null || tool != "mcp__constellate__read_decision" || string.IsNullOrWhiteSpace(id) || id.Length > 256) throw Invalid();
        if (arguments.ValueKind == JsonValueKind.String)
        { using var parsed = JsonDocument.Parse(arguments.GetString()!); CheckArguments(parsed.RootElement); }
        else CheckArguments(arguments);
        nativeCall = id;
    }
    private void CheckArguments(JsonElement arguments)
    {
        if (arguments.ValueKind != JsonValueKind.Object || arguments.EnumerateObject().Count() != 1 || Text(arguments, "key") != key) throw Invalid();
    }
    private void Finish(string id, JsonElement result)
    {
        if (nativeCall != id || packet is not null) throw Invalid();
        packet = ParsePacket(result, 0) ?? throw Invalid();
        if (string.IsNullOrWhiteSpace(packet.Id) || packet.Includes is null || packet.Includes.Count != 1 || packet.Includes[0] is null || packet.Includes[0].Text is null) throw Invalid();
    }
    private static Packet? ParsePacket(JsonElement result, int depth)
    {
        if (depth > 4) throw Invalid();
        if (result.ValueKind == JsonValueKind.String)
        { using var parsed = JsonDocument.Parse(result.GetString()!); return ParsePacket(parsed.RootElement, depth + 1); }
        if (result.ValueKind == JsonValueKind.Array)
        {
            var packets = result.EnumerateArray().Select(item => ParsePacket(item, depth + 1)).Where(item => item is not null).ToArray();
            return packets.Length == 1 ? packets[0] : throw Invalid();
        }
        if (result.ValueKind != JsonValueKind.Object) return null;
        if (result.TryGetProperty("isError", out var error) && error.GetBoolean()) throw Invalid();
        if (result.TryGetProperty("Id", out _) && result.TryGetProperty("Includes", out _)) return JsonSerializer.Deserialize<Packet>(result.GetRawText(), SceneEventJson.Options);
        foreach (var property in new[] { "structuredContent", "structured_content", "content", "text" })
            if (result.TryGetProperty(property, out var nested)) return ParsePacket(nested, depth + 1);
        return null;
    }
    private static string Text(JsonElement item, string key) => item.GetProperty(key).GetString() ?? throw Invalid();
    private static InvalidDataException Invalid() => new("standard_cli_protocol_invalid");
}

public static class CliMindReadCorrelation
{
    public static EventReceipt Require(CliMindReadObservation observation, StandardCliBinding binding, StandardCliHarness harness,
        string key, Revision expected, IReadOnlyList<RecordedEvent> before, IReadOnlyList<RecordedEvent> after)
    {
        try { return RequireCore(observation, binding, harness, key, expected, before, after); }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException or NullReferenceException or InvalidDataException)
        { throw Invalid(); }
    }

    private static EventReceipt RequireCore(CliMindReadObservation observation, StandardCliBinding binding, StandardCliHarness harness,
        string key, Revision expected, IReadOnlyList<RecordedEvent> before, IReadOnlyList<RecordedEvent> after)
    {
        if (!Enum.IsDefined(harness) || after.Count < before.Count || observation.Packet.Includes.Count != 1 ||
            JsonSerializer.Serialize(observation.Packet.Includes[0], SceneEventJson.Options) != JsonSerializer.Serialize(expected, SceneEventJson.Options)) throw Invalid();
        for (var index = 0; index < before.Count; index++)
            if (before[index].Receipt != after[index].Receipt || SceneEventJson.Serialize(before[index].Event) != SceneEventJson.Serialize(after[index].Event)) throw Invalid();
        var added = after.Skip(before.Count).ToArray();
        var deliveries = added.Where(record => record.Event.Kind == SceneKind.ToolReturned).ToArray();
        if (deliveries.Length != 1) throw Invalid();
        var record = deliveries[0]; var item = record.Event; var payload = item.Payload;
        var expectedHarness = harness == StandardCliHarness.ClaudeCode ? HarnessId.ClaudeCode : HarnessId.Codex;
        if (item.Workspace != binding.Workspace || item.Session != binding.Session || item.Harness != expectedHarness || item.How != Observed.Observed ||
            record.Metadata.Projection != ProjectionDisposition.Applied || record.Receipt.Workspace != item.Workspace || record.Receipt.SourceId != item.SourceId || record.Receipt.Seq != item.Seq ||
            payload.GetProperty("tool").GetString() != "read_decision" || payload.GetProperty("key").GetString() != key ||
            payload.GetProperty("basis").GetString() != "tool returned" || payload.GetProperty("Packet").GetProperty("id").GetString() != observation.Packet.Id ||
            payload.GetProperty("Revision").GetProperty("id").GetString() != expected.Id ||
            added.Any(candidate => candidate.Event.Kind is not (SceneKind.SessionStarted or SceneKind.SessionEnded or SceneKind.ToolReturned) ||
                candidate.Event.Workspace != binding.Workspace || candidate.Event.Session != binding.Session || candidate.Event.Harness != expectedHarness ||
                candidate.Event.How != Observed.Observed || candidate.Metadata.Projection != ProjectionDisposition.Applied)) throw Invalid();
        return record.Receipt;
    }
    private static InvalidDataException Invalid() => new("standard_cli_correlation_unconfirmed");
}
