using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

public sealed record ClaudeHandoffRead(string Key, string NativeCall, Packet Packet);
public sealed record ClaudeHandoffObservation(string NativeSession, string? ReportedModel, string ContextCall,
    JsonElement Handoff, string WorkingDirectory, string ContextSourceId, IReadOnlyList<string> RequiredKeys,
    IReadOnlyList<ClaudeHandoffRead> Reads);

// Fixed diagnostics only. No input/identifier values, exception messages or new acceptance facts.
internal sealed record ClaudeHandoffTaskDifference(string Status, int MaxUtf16CodeUnits, int? ActualUtf16Length,
    int? ExpectedUtf16Length, int? CommonPrefixUtf16Length, int? CommonSuffixAfterPrefixUtf16Length);
internal sealed record ClaudeHandoffRefusal(long Ordinal, string Code, bool? UuidDuplicate, bool? CallDuplicate,
    bool? TaskMatches, bool? KeyExpected, string? CallHash, string? ToolCategory, ClaudeHandoffTaskDifference? TaskDifference);
/// <summary>Native control/tool results only. Assistant text is never a context or rule receipt.</summary>
internal sealed class ClaudeHandoffProtocol(ClaudeHandoffOptions options)
{
    private readonly CliEventRecorder? toolRecorder;
    private readonly List<RecordedEvent> toolObservations = [];
    internal ClaudeHandoffProtocol(ClaudeHandoffOptions options, CliEventRecorder toolRecorder) : this(options)
    {
        if (options.ToolObservations is null || !options.PersistRawOutput) throw Invalid();
        this.toolRecorder = toolRecorder;
    }
    // Confirmed literal observations only; missing returns and late recovery do not rewrite this snapshot.
    internal IReadOnlyList<RecordedEvent>? ToolObservations => toolRecorder is null ? null : Array.AsReadOnly(toolObservations.ToArray());
    private sealed record Call(string Name, string Key) { internal bool Returned; }
    private enum RefusalCode
    {
        MalformedFrame, ProtocolViolation, DuplicateUuid, NestedScope, SessionMismatch, InvalidCallIdentifier,
        CallLimit, DuplicateCall, TaskShapeMismatch, TaskMismatch, ContextPending, ContextUnavailable,
        UnexpectedDecisionKey, UnsupportedTool
    }
    private sealed class RefusalState(long ordinal)
    {
        internal RefusalCode Code = RefusalCode.MalformedFrame;
        internal bool? UuidDuplicate, CallDuplicate, TaskMatches, KeyExpected;
        internal string? CallHash, ToolCategory;
        internal ClaudeHandoffTaskDifference? TaskDifference;
        internal ClaudeHandoffRefusal Freeze() => new(ordinal, Code.ToString(), UuidDuplicate, CallDuplicate,
            TaskMatches, KeyExpected, CallHash, ToolCategory, TaskDifference);
    }
    private static readonly JsonSerializerOptions StrictPacketJson = new(SceneEventJson.Options) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
    private readonly Dictionary<string, Call> calls = new(StringComparer.Ordinal);
    private readonly HashSet<string> frameIds = new(StringComparer.Ordinal);
    private readonly List<ClaudeHandoffRead> reads = [];
    private string? session;
    private string? model;
    private bool initialized;
    private readonly TaskCompletionSource<string> validatedRoot = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal string? ValidatedRootSession => validatedRoot.Task.IsCompletedSuccessfully ? validatedRoot.Task.Result : null;
    private bool ended;
    private bool successful;
    private ClaudeHandoffObservation? context;
    private ClaudeHandoffFileCapture? fileCapture;
    internal void AttachFileCapture(ClaudeHandoffFileCapture value)
    { if (options.FileObservations is null || fileCapture is not null) throw Invalid(); fileCapture = value; }
    internal ClaudeHandoffObservation? ReadsObservation => context is not null && context.RequiredKeys.All(key => reads.Any(read => read.Key == key))
        ? context with { Reads = Array.AsReadOnly(reads.ToArray()) } : null;
    internal bool Failed { get; private set; }
    internal ClaudeHandoffRefusal? FirstRefusal { get; private set; }
    internal bool Complete => !Failed && successful && context is not null &&
        context.RequiredKeys.All(key => reads.Any(read => read.Key == key)) && calls.Values.All(call => call.Returned || call.Name == "EndConversation");
    internal ClaudeHandoffObservation? Observation => Complete ? context! with { Reads = Array.AsReadOnly(reads.ToArray()) } : null;

    internal async Task AcceptAsync(ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset receivedAt)
    {
        var diagnostic = new RefusalState(ordinal);
        try
        {
            var retained = toolRecorder is null ? null : await toolRecorder.RetainFrameAsync(bytes, ordinal, receivedAt);
            using var document = JsonDocument.Parse(new UTF8Encoding(false, true).GetString(bytes.Span));
            var item = document.RootElement; diagnostic.Code = RefusalCode.ProtocolViolation; CliJson.RejectDuplicates(item);
            if (ended || item.ValueKind != JsonValueKind.Object) throw Invalid();
            if (item.TryGetProperty("uuid", out var uuid) && uuid.ValueKind != JsonValueKind.Null)
            {
                diagnostic.UuidDuplicate = !frameIds.Add(Text(item, "uuid"));
                if (diagnostic.UuidDuplicate == true) throw Refuse(diagnostic, RefusalCode.DuplicateUuid);
            }
            if (item.TryGetProperty("parent_tool_use_id", out var parent) && parent.ValueKind != JsonValueKind.Null) throw Refuse(diagnostic, RefusalCode.NestedScope);
            if (item.TryGetProperty("session_id", out var id) && id.ValueKind != JsonValueKind.Null)
            {
                var current = Text(item, "session_id"); SceneEventValidation.Identifier(current);
                if (session is not null && current != session) throw Refuse(diagnostic, RefusalCode.SessionMismatch); session = current;
            }
            var type = Text(item, "type");
            if (type == "system")
            {
                if (Text(item, "subtype") == "thinking_tokens")
                {
                    RequireThinkingMetadata(item);
                    return; // Typed advisory only: no packet, file, receipt, permission, cost or completion fact.
                }
                if (Text(item, "subtype") != "init" || initialized || session is null) throw Invalid();
                if (item.TryGetProperty("plugins", out var plugins)) CliMindReadProtocol.CheckBundledPluginMetadata(plugins);
                var allowed = ClaudeHandoffOptions.MindTools.Select(tool => "mcp__constellate__" + tool)
                    .Concat(options.AllowFileTools ? ["Read", "Write", "Edit", "EndConversation"] : ["EndConversation"]).ToHashSet(StringComparer.Ordinal);
                var tools = item.GetProperty("tools");
                if (tools.ValueKind != JsonValueKind.Array || tools.EnumerateArray().Any(tool => !allowed.Contains(tool.GetString()!)) ||
                    ClaudeHandoffOptions.MindTools.Any(tool => !tools.EnumerateArray().Any(value => value.GetString() == "mcp__constellate__" + tool))) throw Invalid();
                var servers = item.GetProperty("mcp_servers");
                if (servers.ValueKind != JsonValueKind.Array || servers.GetArrayLength() != 1 || Text(servers[0], "name") != "constellate" || Text(servers[0], "status") != "connected") throw Invalid();
                if (item.TryGetProperty("model", out var reported) && reported.ValueKind != JsonValueKind.Null)
                { model = reported.GetString(); if (model is null || model.Length > 512 || model.Any(char.IsControl)) throw Invalid(); }
                initialized = true; validatedRoot.TrySetResult(session!); return;
            }
            if (!initialized) throw Invalid();
            if (type is "assistant" or "user")
            {
                var blocks = item.GetProperty("message").GetProperty("content");
                if (blocks.ValueKind != JsonValueKind.Array) throw Invalid();
                var blockIndex = 0;
                foreach (var block in blocks.EnumerateArray())
                {
                    diagnostic.CallHash = diagnostic.ToolCategory = null;
                    diagnostic.CallDuplicate = diagnostic.TaskMatches = diagnostic.KeyExpected = null;
                    diagnostic.TaskDifference = null;
                    var kind = Text(block, "type");
                    if (type == "assistant" && kind == "tool_use")
                    {
                        var call = Text(block, "id"); var name = Text(block, "name");
                        Start(call, name, block.GetProperty("input"), ordinal, diagnostic);
                        await ObserveToolAsync(retained, SceneKind.ToolCalled, blockIndex, call, name);
                    }
                    else if (type == "user" && kind == "tool_result")
                        await FinishAsync(Text(block, "tool_use_id"), block, ordinal, receivedAt, retained, blockIndex);
                    else if (kind is not ("text" or "thinking" or "redacted_thinking")) throw Invalid();
                    blockIndex++;
                }
                return;
            }
            if (type == "result")
            {
                ended = true;
                if (Text(item, "subtype") != "success" || item.TryGetProperty("is_error", out var error) && error.GetBoolean() ||
                    item.TryGetProperty("permission_denials", out var denied) && (denied.ValueKind != JsonValueKind.Array || denied.GetArrayLength() != 0)) throw Invalid();
                successful = true; if (!Complete) throw Invalid(); return;
            }
            if (type != "rate_limit_event") throw Invalid();
            return;
        }
        catch { Failed = true; FirstRefusal ??= diagnostic.Freeze(); throw Invalid(); }
    }

    private void RequireThinkingMetadata(JsonElement item)
    {
        string[] names = ["type", "subtype", "session_id", "uuid", "timestamp", "estimated_tokens", "estimated_tokens_delta"];
        if (!initialized || session is null || !item.TryGetProperty("session_id", out var current) ||
            current.ValueKind != JsonValueKind.String || current.GetString() != session ||
            !item.TryGetProperty("uuid", out var identity) || identity.ValueKind != JsonValueKind.String ||
            !item.TryGetProperty("estimated_tokens", out _) && !item.TryGetProperty("estimated_tokens_delta", out _) ||
            item.EnumerateObject().Any(property => !names.Contains(property.Name, StringComparer.Ordinal))) throw Invalid();
        SceneEventValidation.Identifier(identity.GetString()!);
        foreach (var name in new[] { "timestamp", "estimated_tokens", "estimated_tokens_delta" })
            if (item.TryGetProperty(name, out var value) && (value.ValueKind != JsonValueKind.Number ||
                !value.TryGetDouble(out var number) || !double.IsFinite(number) || number < 0)) throw Invalid();
    }
    private void Start(string id, string name, JsonElement input, long ordinal, RefusalState diagnostic)
    {
        try { SceneEventValidation.Identifier(id); }
        catch { diagnostic.Code = RefusalCode.InvalidCallIdentifier; throw; }
        diagnostic.CallHash = DiagnosticIdentityHash("call", id);
        diagnostic.ToolCategory = DiagnosticToolCategory(name);
        if (calls.Count >= 512) throw Refuse(diagnostic, RefusalCode.CallLimit);
        diagnostic.CallDuplicate = calls.ContainsKey(id);
        if (diagnostic.CallDuplicate == true) throw Refuse(diagnostic, RefusalCode.DuplicateCall);
        var key = "";
        if (name == "mcp__constellate__read_handover")
        {
            try { Exact(input, "task"); }
            catch { diagnostic.Code = RefusalCode.TaskShapeMismatch; throw; }
            var actualTask = Text(input, "task");
            diagnostic.TaskMatches = actualTask == options.TaskId;
            if (diagnostic.TaskMatches == false)
            {
                try { diagnostic.TaskDifference = MeasureTaskDifference(actualTask, options.TaskId); }
                catch { /* Optional numeric diagnostics cannot mask the original exact-task refusal. */ }
                throw Refuse(diagnostic, RefusalCode.TaskMismatch);
            }
            if (calls.Values.Any(call => call.Name == name && !call.Returned)) throw Refuse(diagnostic, RefusalCode.ContextPending);
        }
        else if (name == "mcp__constellate__read_decision")
        {
            Exact(input, "key"); key = Text(input, "key");
            if (context is null) throw Refuse(diagnostic, RefusalCode.ContextUnavailable);
            diagnostic.KeyExpected = context.RequiredKeys.Contains(key, StringComparer.Ordinal);
            if (diagnostic.KeyExpected == false) throw Refuse(diagnostic, RefusalCode.UnexpectedDecisionKey);
        }
        else if (name is "Read" or "Write" or "Edit")
        {
            if (!options.AllowFileTools || context is null || context.RequiredKeys.Any(required => !reads.Any(read => read.Key == required))) throw Invalid();
            RequireFilePath(Text(input, "file_path"));
        }
        else if (name != "EndConversation") throw Refuse(diagnostic, RefusalCode.UnsupportedTool);
        calls.Add(id, new(name, key));
        fileCapture?.Start(session!, id, name, input, ordinal);
    }

    private async Task ObserveToolAsync(CliRetainedFrame? frame, SceneKind kind, int blockIndex, string call, string name)
    {
        if (toolRecorder is null) return;
        if (frame is null) throw Invalid();
        toolObservations.Add(await toolRecorder.FrameEventAsync(frame, kind, blockIndex, call, name));
    }
    private async Task FinishAsync(string id, JsonElement block, long ordinal, DateTimeOffset receivedAt,
        CliRetainedFrame? frame, int blockIndex)
    {
        if (!calls.TryGetValue(id, out var call) || call.Returned) throw Invalid();
        var failed = block.TryGetProperty("is_error", out var error) && error.GetBoolean();
        // A matched literal error is a real return observation, while all existing success guards still refuse it.
        await ObserveToolAsync(frame, SceneKind.ToolReturned, blockIndex, id, call.Name);
        if (failed) throw Invalid();
        if (call.Name.StartsWith("mcp__constellate__", StringComparison.Ordinal))
        {
            var result = CliMcpContent.Unwrap(block.GetProperty("content"), rejectErrors: true); CliJson.RejectDuplicates(result);
            if (result.ValueKind != JsonValueKind.Object || result.TryGetProperty("error", out _) ||
                result.TryGetProperty("isError", out var isError) && isError.GetBoolean()) throw Invalid();
            if (call.Name == "mcp__constellate__read_handover")
            {
                Exact(result, "Handoff", "WorkingDirectory", "ContextSourceId", "RequiredKeys");
                if (!JsonElement.DeepEquals(result.GetProperty("Handoff"), options.Handoff) ||
                    !SamePath(Text(result, "WorkingDirectory"), options.Checkout)) throw Invalid();
                var source = Text(result, "ContextSourceId"); SceneEventValidation.Identifier(source);
                if (!source.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal)) throw Invalid();
                var keys = result.GetProperty("RequiredKeys");
                if (keys.ValueKind != JsonValueKind.Array || keys.GetArrayLength() > ContractLimits.MaxPacketRevisions) throw Invalid();
                var values = keys.EnumerateArray().Select(key => key.GetString() ?? throw Invalid()).ToArray();
                foreach (var value in values) SceneEventValidation.Identifier(value);
                if (values.Distinct(StringComparer.Ordinal).Count() != values.Length) throw Invalid();
                if (context is not null && (context.ContextSourceId != source || !context.RequiredKeys.SequenceEqual(values, StringComparer.Ordinal))) throw Invalid();
                context ??= new(session!, model, id, options.Handoff.Clone(), options.Checkout, source, Array.AsReadOnly(values), []);
            }
            else
            {
                var packet = result.Deserialize<Packet>(StrictPacketJson) ?? throw Invalid();
                SceneEventValidation.Identifier(packet.Id);
                if (packet.Includes is null || packet.Includes.Count != 1 || packet.Includes[0] is null) throw Invalid();
                SceneEventValidation.Identifier(packet.Includes[0].Id);
                if (reads.Any(read => read.Packet.Id == packet.Id)) throw Invalid();
                reads.Add(new(call.Key, id, packet with { Includes = Array.AsReadOnly(packet.Includes.ToArray()) }));
            }
        }
        call.Returned = true;
        if (fileCapture is not null) await fileCapture.ReturnedAsync(session!, id, ordinal, receivedAt);
    }

    private void RequireFilePath(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 8192 || value.Any(char.IsControl)) throw Invalid();
        var path = Path.GetFullPath(value, options.Checkout); var relative = Path.GetRelativePath(options.Checkout, path);
        if (Path.IsPathFullyQualified(relative) || relative is "." or ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            relative.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]).Any(segment => new[] { ".git", ".relate", ".mind", ".claude", ".codex", "AGENTS.md", "CLAUDE.md" }.Contains(segment, StringComparer.OrdinalIgnoreCase))) throw Invalid();
        StandardCliLaunch.RealPath(path);
    }
    private static bool SamePath(string actual, string expected) => Path.IsPathFullyQualified(actual) && string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(actual)),
        Path.TrimEndingDirectorySeparator(expected), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    private static void Exact(JsonElement value, params string[] fields)
    { if (value.ValueKind != JsonValueKind.Object || !value.EnumerateObject().Select(item => item.Name).Order().SequenceEqual(fields.Order())) throw Invalid(); }
    private static string Text(JsonElement value, string name) => value.GetProperty(name).GetString() ?? throw Invalid();
    private static InvalidDataException Refuse(RefusalState state, RefusalCode code)
    { state.Code = code; return Invalid(); }
    private static ClaudeHandoffTaskDifference MeasureTaskDifference(string actual, string expected)
    {
        const int limit = 512;
        try
        {
            if (actual.Length > limit || expected.Length > limit)
                return new("over-limit", limit, null, null, null, null);
            var sharedLength = Math.Min(actual.Length, expected.Length); var prefix = 0; var suffix = 0;
            while (prefix < sharedLength && actual[prefix] == expected[prefix]) prefix++;
            // Count exact UTF16 code units only. A suffix may occupy only the remainder after
            // the shared prefix, so prefix + suffix never exceeds either complete string.
            while (suffix < sharedLength - prefix && actual[actual.Length - suffix - 1] == expected[expected.Length - suffix - 1]) suffix++;
            return new("measured", limit, actual.Length, expected.Length, prefix, suffix);
        }
        catch { return new("unavailable", limit, null, null, null, null); }
    }
    internal static string DiagnosticToolCategory(string name) => name switch
    {
        "mcp__constellate__read_handover" => "ReadHandover", "mcp__constellate__read_decision" => "ReadDecision",
        "Read" => "Read", "Write" => "Write", "Edit" => "Edit", "EndConversation" => "EndConversation", _ => "Unknown"
    };
    internal static string? DiagnosticIdentityHash(string domain, string? value)
    {
        if (domain is not ("uuid" or "message" or "call") || value is null || value.Length > 1024) return null;
        try { return "sha256:" + Convert.ToHexStringLower(SHA256.HashData(new UTF8Encoding(false, true).GetBytes("schema:" + domain + "\0" + value))); }
        catch (Exception error) when (error is CryptographicException or ArgumentException) { return null; }
    }
    private static InvalidDataException Invalid() => new("claude_handoff_protocol_unconfirmed");
}
