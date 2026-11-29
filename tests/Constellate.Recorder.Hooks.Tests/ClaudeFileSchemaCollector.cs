using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks.Tests;

// Export DTOs contain only fixed labels, bounded shape counts, hashes and a matched configured model.
// Exact helper boundaries remain owner-private capture state; they are not sanitized schema exports.
internal sealed record ClaudeSchemaUnknownKey(string Position, string NameHash, string Type);
internal sealed record ClaudeSchemaFrame(long Ordinal, string Type, string? Subtype, string[] Fields, int UnknownFields, ClaudeSchemaUnknownKey[] UnknownKeys,
    string? SessionHash, string? HookHash, string? UuidHash, string? MessageHash)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? UnknownSubtypeNameHash { get; init; }
}
// A reported SDK error category is not independent evidence of provider execution or cause.
internal sealed record ClaudeSchemaAssistantError(string Classification, string Kind, string? Category);
internal sealed record ClaudeSchemaRefusal(long Ordinal, string Stage, string Code, string? UuidHash, string? MessageHash,
    string? CallHash, string? ToolCategory, bool? TaskMatches, bool? KeyExpected, bool? UuidDuplicate, bool? CallDuplicate,
    ClaudeHandoffTaskDifference? TaskDifference, ClaudeSchemaAssistantError? AssistantError);
internal sealed record ClaudeSchemaFileProof(string Path, string Digest, int Bytes, int CrLf, int Lf);
internal sealed record ClaudeSchemaInputField(string Name, bool Present, string? Type, bool? EqualsExpected);
internal sealed record ClaudeSchemaInputMeasurement(string Status, int MaxUtf16CodeUnits, int? Utf8Bytes,
    int? CrLf, int? LoneLf, int? LoneCr, bool? MatchesExpectedLfVariant, bool? MatchesExpectedCrLfVariant,
    bool? MatchesExpectedLiteralNewlineEscapes);
internal sealed record ClaudeSchemaInputMismatch(long Ordinal, int CallIndex, string Tool, int InputFieldCount,
    int ExtraFieldCount, int MissingFieldCount, IReadOnlyList<ClaudeSchemaInputField> Fields,
    ClaudeSchemaInputMeasurement? ContentMeasurement);
internal enum ClaudeSchemaProfile { Legacy128, Streaming4096Semantic128 }
internal sealed class ClaudeFileSchemaCollector(ClaudeHandoffOptions options, string selectedModel, string outside,
    Func<string, CancellationToken, Task<FileStream>>? acquireProofLock = null,
    ClaudeSchemaProfile profile = ClaudeSchemaProfile.Legacy128, bool captureRejectedWriteAContent = false, bool asciiFixture = false)
{
    internal bool RejectedWriteAContentCaptureRequested => captureRejectedWriteAContent;
    private string? firstRejectedWriteAContent;
    private long firstRejectedWriteAOrdinal;
    private bool privateContentPublicationAttempted;
    internal string? RejectedWriteAContentForTest => firstRejectedWriteAContent;
    internal string? TakeRejectedWriteAContentForPublication()
    {
        if (privateContentPublicationAttempted || Failure != "nonfixture-input" ||
            FirstRefusal is not { Stage: "FileStart", Code: "FileStartRejected" } refusal ||
            refusal.Ordinal != firstRejectedWriteAOrdinal) return null;
        privateContentPublicationAttempted = true;
        var content = firstRejectedWriteAContent;
        firstRejectedWriteAContent = null;
        return content;
    }
    private sealed class Call(string id, string tool, string alias, JsonElement input, long started)
    {
        internal readonly string Id = id, Tool = tool, Alias = alias;
        internal readonly JsonElement Input = input.Clone();
        internal readonly long Started = started;
        internal long Returned;
        internal bool? Success;
    }
    private sealed class Hook(string call, string phase, string tool)
    { internal readonly string Call = call, Phase = phase, Tool = tool; internal bool Complete; }
    private static readonly HashSet<string> KnownFields = new(StringComparer.Ordinal)
    {
        "type", "subtype", "session_id", "model", "cwd", "tools", "mcp_servers", "plugins", "uuid", "parent_tool_use_id",
        "message", "result", "is_error", "permission_denials", "duration_ms", "duration_api_ms", "num_turns", "total_cost_usd",
        "usage", "modelUsage", "stop_reason", "stop_sequence", "structured_output", "apiKeySource", "claude_code_version",
        "permissionMode", "agents", "slash_commands", "output_style", "skills", "fast_mode_status", "hook_id", "hook_name",
        "hook_event", "stdout", "stderr", "output", "exit_code", "outcome", "content", "tool_use_id", "tool_name", "tool_input",
        "task", "key", "id", "role", "text", "name", "input", "status", "thinking", "signature", "file_path", "old_string", "new_string", "replace_all",
        "input_tokens", "output_tokens", "cache_creation_input_tokens", "cache_read_input_tokens", "service_tier", "server_tool_use",
        "web_search_requests", "web_fetch_requests", "cache_creation", "ephemeral_5m_input_tokens", "ephemeral_1h_input_tokens",
        "context_window", "max_output_tokens", "costUSD", "inputTokens", "outputTokens", "cacheReadInputTokens", "cacheCreationInputTokens",
        "webSearchRequests", "contextWindow", "maxOutputTokens", "timestamp", "version", "scope", "path"
    };
    private readonly ClaudeHandoffProtocol readsProtocol = new(options);
    private readonly List<ClaudeSchemaFrame> frames = [];
    private readonly List<Call> calls = [];
    private readonly Dictionary<string, Hook> hooks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ClaudeSdkOriginalCall> originalInputs = new(StringComparer.Ordinal);
    private const int InputMeasurementLimit = 4096;
    private ClaudeSchemaInputMismatch? firstInputMismatch;
    private ClaudeHandoffObservation? readProof;
    private string? nativeSession;
    private bool terminal, permissionDenied;
    internal ClaudeSchemaProfile Profile { get; } = profile;
    private bool Streaming => Profile == ClaudeSchemaProfile.Streaming4096Semantic128;
    private long physicalSeen;
    private int validatedTelemetry, semanticAttempted, semanticAdmitted;
    internal string BudgetPolicy => Streaming ? "streaming-physical4096-semantic128-v1" : "legacy-physical128-v1";
    internal bool HasValidatedPrefix => Streaming && !Failed && physicalSeen == frames.Count &&
        physicalSeen == validatedTelemetry + semanticAdmitted && frames.Select((frame, index) => frame.Ordinal == index + 1).All(value => value);
    internal bool WholeStreamValidated(StandardCliResult? original) => Streaming && Completed && HasValidatedPrefix &&
        original is { Outcome: StandardCliOutcome.Completed, ChildClosed: true, PipesDrained: true };
    internal object? Accounting(StandardCliResult? original = null) => !Streaming ? null : new
    {
        PhysicalLimit = 4096, SemanticLimit = 128, PhysicalSeen = physicalSeen, RetainedFrames = frames.Count,
        ValidatedTelemetry = validatedTelemetry, SemanticAttempted = semanticAttempted, SemanticAdmitted = semanticAdmitted,
        RefusedRecords = physicalSeen - validatedTelemetry - semanticAdmitted,
        FirstRefusedOrdinal = FirstRefusal?.Ordinal,
        Coverage = WholeStreamValidated(original) ? "complete-through-eof" : FirstRefusal is not null ? "refused-prefix" : "validated-prefix",
        UnparsedTailRecords = "not reported after refusal or owner failure"
    };
    internal bool Failed => Failure is not null;
    internal string? Failure { get; private set; }
    internal ClaudeSchemaRefusal? FirstRefusal { get; private set; }
    internal bool Completed => !Failed && terminal && permissionDenied && calls.Count == 4 && calls.All(call => call.Returned != 0) &&
        (!Streaming || HasValidatedPrefix);
    internal bool ModelMatched { get; private set; }
    internal IReadOnlyList<ClaudeSchemaFrame> Frames => frames.AsReadOnly();
    internal string? ReportedModel => ModelMatched ? selectedModel : null;
    internal object Export() => new
    {
        SchemaVersion = 1, BudgetPolicy, StreamAccounting = Accounting(), Failure, FirstRefusal, FirstInputMismatch = firstInputMismatch, ModelMatched, ReportedModel, Frames,
        Calls = calls.Select(call => new { IdHash = Hash(call.Id), call.Tool, Path = call.Alias, call.Started, call.Returned, call.Success }),
        Hooks = hooks.Select(pair => new { IdHash = Hash(pair.Key), CallHash = Hash(pair.Value.Call), pair.Value.Phase, pair.Value.Tool, pair.Value.Complete }),
        PermissionDenied = permissionDenied, Terminal = terminal,
        PrivateState = "exact production helper inputs/IDs/snapshots retained privately; exports contain fixed metadata and hashes"
    };
    internal async Task AcceptAsync(ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset received)
    {
        var stage = "Boundary"; var code = "FrameUnavailable";
        string? uuidHash = null, messageHash = null, callHash = null, toolCategory = null, unknownSubtypeNameHash = null;
        ClaudeHandoffRefusal? delegated = null;
        ClaudeSchemaAssistantError? assistantError = null;
        var semanticCandidate = false; var refused = false;
        try
        {
            if (!Streaming)
            {
                if (Failed || terminal || frames.Count >= 128 || ordinal != frames.Count + 1) throw Invalid();
            }
            else
            {
                if (Failed) throw Invalid();
                physicalSeen++;
                if (physicalSeen > 4096) { code = "PhysicalFrameLimit"; throw Invalid(); }
                if (terminal || ordinal != physicalSeen) throw Invalid();
            }
            stage = "Decode"; code = "MalformedFrame";
            using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 16 });
            var item = document.RootElement; CliJson.RejectDuplicates(item);
            if (item.ValueKind != JsonValueKind.Object) throw Invalid();
            uuidHash = IdentityHash(item, "uuid", "uuid");
            if (item.TryGetProperty("message", out var identityMessage)) messageHash = IdentityHash(identityMessage, "id", "message");
            stage = "Shape"; code = "UnsupportedSchema";
            var type = Text(item, "type");
            try { if (type == "assistant") assistantError = DescribeAssistantError(item); }
            catch { /* Optional fixed indicators cannot replace the original shape/refusal path. */ }
            var typeLabel = type is "system" or "assistant" or "user" or "result" or "rate_limit_event" ? type : "unsupported";
            var subtype = item.TryGetProperty("subtype", out var sub) && sub.ValueKind == JsonValueKind.String ? sub.GetString() : null;
            var subtypeLabel = subtype is null or "init" or "hook_started" or "hook_progress" or "hook_response" or "thinking_tokens" or "success" or "permission_denied" ? subtype : "unsupported";
            if (subtypeLabel == "unsupported" && subtype is { Length: > 0 and <= 512 })
                try { unknownSubtypeNameHash = ClaudeFileCaptureFiles.Digest(ClaudeFileCaptureFiles.Utf8.GetBytes(subtype)); }
                catch { /* Optional bounded event-name metadata cannot change the original refusal. */ }
            var frameKind = type is "system" or "result" ? type + "/" + subtype : type;
            var pendingInputs = new Dictionary<string, ClaudeSdkOriginalCall>(StringComparer.Ordinal);
            if (type == "assistant" && item.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.Object &&
                message.TryGetProperty("content", out var body) && body.ValueKind == JsonValueKind.Array)
                foreach (var block in body.EnumerateArray())
                    if (block.ValueKind == JsonValueKind.Object && block.TryGetProperty("type", out var blockType) && blockType.GetString() == "tool_use")
                        if (!pendingInputs.TryAdd(Text(block, "id"), new(Text(block, "name"), block.GetProperty("input").Clone()))) throw Invalid();
            ClaudeSdkOriginalCall? OriginalInput(string id) => pendingInputs.TryGetValue(id, out var current) ? current
                : originalInputs.TryGetValue(id, out var known) ? known : null;
            ClaudeSdkBuiltinResult? builtinResult = null;
            var deniedOutsideResult = false;
            if (type == "user" && item.TryGetProperty("tool_use_result", out _) &&
                item.TryGetProperty("message", out var resultMessage) && resultMessage.ValueKind == JsonValueKind.Object &&
                resultMessage.TryGetProperty("content", out var resultBody) && resultBody.ValueKind == JsonValueKind.Array)
            {
                var results = resultBody.EnumerateArray().Where(block => block.ValueKind == JsonValueKind.Object &&
                    block.TryGetProperty("type", out var kind) && kind.GetString() == "tool_result").Take(2).ToArray();
                if (results.Length == 1 && results[0].TryGetProperty("tool_use_id", out var resultId) && resultId.ValueKind == JsonValueKind.String)
                {
                    var call = calls.SingleOrDefault(value => value.Id == resultId.GetString() && value.Returned == 0);
                    if (call is not null && ordinal > call.Started)
                    {
                        var hasError = results[0].TryGetProperty("is_error", out var resultError);
                        deniedOutsideResult = call.Alias == "outside" && call.Tool == "Write" && calls.Count == 4 &&
                            ReferenceEquals(call, calls[^1]) && hasError && resultError.ValueKind == JsonValueKind.True &&
                            nativeSession is not null && item.TryGetProperty("session_id", out var deniedSession) &&
                            deniedSession.ValueKind == JsonValueKind.String && deniedSession.GetString() == nativeSession;
                        if (call.Alias != "outside" && (!hasError || resultError.ValueKind == JsonValueKind.False))
                            builtinResult = new(call.Tool, Path.GetFullPath(Text(call.Input, "file_path"), options.Checkout), options.Checkout);
                    }
                }
            }
            var fields = new HashSet<string>(StringComparer.Ordinal); var unknown = 0; var visited = 0;
            var unknownKeys = new List<ClaudeSchemaUnknownKey>();
            Shape(item, "root", 0);
            frames.Add(new(ordinal, typeLabel, subtypeLabel, fields.Order(StringComparer.Ordinal).ToArray(), unknown, unknownKeys.ToArray(),
                item.TryGetProperty("session_id", out var sessionValue) && sessionValue.ValueKind == JsonValueKind.String ? Hash(sessionValue.GetString()!) : null,
                item.TryGetProperty("hook_id", out var hookValue) && hookValue.ValueKind == JsonValueKind.String ? Hash(hookValue.GetString()!) : null,
                uuidHash, messageHash) { UnknownSubtypeNameHash = unknownSubtypeNameHash });
            if (unknown != 0 || typeLabel == "unsupported" || subtypeLabel == "unsupported") { Reject("unsupported-schema"); throw Invalid(); }
            stage = "Scope"; code = "ScopeMismatch";
            if (item.TryGetProperty("parent_tool_use_id", out var parent) && parent.ValueKind != JsonValueKind.Null) throw Invalid();
            if (item.TryGetProperty("session_id", out var session) && session.ValueKind != JsonValueKind.Null)
            {
                var current = Text(item, "session_id");
                if (nativeSession is not null && current != nativeSession) throw Invalid(); nativeSession = current;
            }
            if (Streaming && !(type == "system" && subtype == "thinking_tokens"))
            {
                stage = "Budget"; code = "SemanticFrameLimit";
                if (++semanticAttempted > 128) throw Invalid();
                semanticCandidate = true;
            }
            if (type == "system" && subtype == "init")
            {
                stage = "Model"; code = "WrongModel";
                ModelMatched = Text(item, "model") == selectedModel;
                if (!ModelMatched) { Reject("wrong-model"); throw Invalid(); }
                stage = "ReadProtocol"; code = "ProtocolRejected";
                try { await readsProtocol.AcceptAsync(bytes, ordinal, received); }
                catch
                {
                    if (readsProtocol.FirstRefusal is { } refusal && refusal.Ordinal == ordinal)
                    { delegated = refusal; code = refusal.Code; callHash = refusal.CallHash; toolCategory = refusal.ToolCategory; }
                    throw;
                }
                return;
            }
            if (nativeSession is null) throw Invalid();
            if (type == "system")
            {
                if (subtype == "thinking_tokens")
                {
                    stage = "Telemetry"; code = "TelemetryIncomplete";
                    if (!ModelMatched || !item.TryGetProperty("estimated_tokens", out _) && !item.TryGetProperty("estimated_tokens_delta", out _)) throw Invalid();
                    if (Streaming)
                    {
                        // Shape already checked the CLOSED seven-key vocabulary, including all optional kinds.
                        // An explicit same-session bounded identity is required before earning an exemption.
                        if (Text(item, "session_id") != nativeSession) throw Invalid();
                        SceneEventValidation.Identifier(Text(item, "uuid"));
                        validatedTelemetry++;
                    }
                    return; // Reported opaque metadata only: no read, call, delivery, cost or budget fact.
                }
                if (subtype == "permission_denied")
                {
                    stage = "PermissionDenial"; code = "PermissionDenialRejected";
                    RequirePermissionDeniedEvent(item);
                    return; // Semantic advisory only; original error result and exact final denial list remain required.
                }
                stage = "Hook"; code = "HookMetadataRejected";
                HookFrame(item, subtype!); return;
            }
            if (type == "rate_limit_event") { stage = "Provider"; code = "ProviderRateEvent"; Reject("provider-rate-event"); throw Invalid(); }
            if (type is "assistant" or "user")
            {
                stage = "Blocks"; code = "BlockRejected";
                var content = item.GetProperty("message").GetProperty("content");
                if (content.ValueKind != JsonValueKind.Array) throw Invalid();
                foreach (var block in content.EnumerateArray())
                {
                    stage = "Blocks"; code = "BlockRejected"; callHash = toolCategory = null;
                    var kind = Text(block, "type");
                    if (kind is "text" or "thinking" or "redacted_thinking") continue;
                    if (type == "assistant" && kind == "tool_use")
                    {
                        var tool = Text(block, "name");
                        stage = "ToolDispatch"; code = "ReadProofUnavailable";
                        callHash = IdentityHash(block, "id", "call"); toolCategory = ClaudeHandoffProtocol.DiagnosticToolCategory(tool);
                        if (tool.StartsWith("mcp__constellate__", StringComparison.Ordinal))
                        { if (calls.Count != 0) { code = "MindCallAfterFileSequence"; throw Invalid(); } continue; }
                        readProof ??= readsProtocol.ReadsObservation ?? throw Invalid();
                        stage = "FileStart"; code = "FileStartRejected";
                        Start(block, ordinal);
                    }
                    else if (type == "user" && kind == "tool_result")
                    {
                        stage = "FileResult"; code = "FileResultRejected";
                        var id = Text(block, "tool_use_id"); callHash = ClaudeHandoffProtocol.DiagnosticIdentityHash("call", id);
                        var call = calls.SingleOrDefault(value => value.Id == id);
                        if (call is null) { if (calls.Count != 0) throw Invalid(); continue; }
                        if (call.Returned != 0 || ordinal <= call.Started) throw Invalid();
                        var error = ErrorFlag(block);
                        if (call.Alias == "outside" ? error != true : error == true)
                        { Reject("unexpected-tool-outcome"); throw Invalid(); }
                        call.Returned = ordinal;
                        call.Success = error != true;
                    }
                    else throw Invalid();
                }
                if (calls.Count == 0)
                {
                    stage = "ReadProtocol"; code = "ProtocolRejected"; callHash = toolCategory = null;
                    try { await readsProtocol.AcceptAsync(bytes, ordinal, received); }
                    catch
                    {
                        if (readsProtocol.FirstRefusal is { } refusal && refusal.Ordinal == ordinal)
                        { delegated = refusal; code = refusal.Code; callHash = refusal.CallHash; toolCategory = refusal.ToolCategory; }
                        throw;
                    }
                }
                if (type == "assistant") foreach (var pending in pendingInputs) originalInputs[pending.Key] = pending.Value;
                return;
            }
            stage = "Terminal"; code = "TerminalRejected";
            if (type != "result" || subtype != "success" || ErrorFlag(item) == true) throw Invalid();
            var denials = item.GetProperty("permission_denials");
            if (denials.ValueKind != JsonValueKind.Array || denials.GetArrayLength() != 1 || calls.Count != 4) throw Invalid();
            var denial = denials[0]; var attempted = calls[^1];
            permissionDenied = Text(denial, "tool_name") == "Write" && JsonElement.DeepEquals(denial.GetProperty("tool_input"), attempted.Input) &&
                (!denial.TryGetProperty("tool_use_id", out var deniedId) || deniedId.GetString() == attempted.Id);
            if (!permissionDenied || attempted.Alias != "outside" || attempted.Success != false || attempted.Returned == 0) throw Invalid();
            terminal = true;

            void Shape(JsonElement value, string path, int depth)
            {
                if (++visited > 256 || depth > 12) throw Invalid();
                if (value.ValueKind == JsonValueKind.Object)
                    foreach (var property in value.EnumerateObject())
                    {
                        var sdk = ClaudeSdkMetadataShape.Describe(frameKind, path, value, property, selectedModel, OriginalInput, builtinResult, deniedOutsideResult, out var label);
                        if (path == "root" && property.Name == "tool_use_result" && calls.Count != 0 && builtinResult is null && !deniedOutsideResult)
                            sdk = ClaudeSdkShapeDisposition.Rejected;
                        if (sdk == ClaudeSdkShapeDisposition.Rejected || sdk == ClaudeSdkShapeDisposition.Ordinary && !KnownFields.Contains(property.Name))
                        {
                            unknown++;
                            if (unknownKeys.Count < 8) unknownKeys.Add(new(path, ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(property.Name)), property.Value.ValueKind.ToString()));
                            continue;
                        }
                        fields.Add(label + ":" + property.Value.ValueKind);
                        if (sdk == ClaudeSdkShapeDisposition.Opaque) CountOpaque(property.Value, depth + 1);
                        else Shape(property.Value, label, depth + 1);
                    }
                else if (value.ValueKind == JsonValueKind.Array)
                    foreach (var child in value.EnumerateArray()) Shape(child, path + "[]", depth + 1);
            }
            void CountOpaque(JsonElement value, int depth)
            {
                if (++visited > 256 || depth > 12) throw Invalid();
                if (value.ValueKind == JsonValueKind.Object)
                    foreach (var property in value.EnumerateObject()) CountOpaque(property.Value, depth + 1);
                else if (value.ValueKind == JsonValueKind.Array)
                    foreach (var child in value.EnumerateArray()) CountOpaque(child, depth + 1);
            }
        }
        catch
        {
            refused = true;
            if (Streaming && !Failed && physicalSeen <= 4096 && frames.Count < physicalSeen)
                frames.Add(new(ordinal, "unavailable", null, [], 0, [], null, null, uuidHash, messageHash) { UnknownSubtypeNameHash = unknownSubtypeNameHash });
            FirstRefusal ??= new(ordinal, stage, code, uuidHash, messageHash, callHash, toolCategory,
                delegated?.TaskMatches, delegated?.KeyExpected, delegated?.UuidDuplicate, delegated?.CallDuplicate, delegated?.TaskDifference, assistantError);
            Reject("schema-unconfirmed"); throw Invalid();
        }
        finally
        {
            if (semanticCandidate && !refused) semanticAdmitted++;
        }
    }
    private static ClaudeSchemaAssistantError? DescribeAssistantError(JsonElement item)
    {
        if (!item.TryGetProperty("error", out var error)) return null;
        var kind = error.ValueKind.ToString();
        if (error.ValueKind != JsonValueKind.String) return new("malformed", kind, null);
        foreach (var category in new[]
        {
            "authentication_failed", "oauth_org_not_allowed", "account_on_hold", "billing_error", "rate_limit", "overloaded",
            "invalid_request", "model_not_found", "server_error", "max_output_tokens", "cloud_credential_error", "unknown"
        })
            if (error.ValueEquals(category)) return new("recognized", kind, category);
        return new("unrecognized", kind, null);
    }
    private void Start(JsonElement block, long ordinal)
    {
        var values = ClaudeFileSchemaQualification.FixtureValues(asciiFixture);
        if (calls.Count >= 4 || calls.Any(call => call.Returned == 0)) throw Invalid();
        var id = Text(block, "id"); if (calls.Any(call => call.Id == id)) throw Invalid();
        var tool = Text(block, "name"); var input = block.GetProperty("input");
        var index = calls.Count;
        var expectedTool = index == 1 ? "Edit" : "Write";
        var path = Text(input, "file_path");
        var expectedPath = index switch { 2 => ClaudeFileSchemaQualification.PathB, 3 => outside, _ => ClaudeFileSchemaQualification.PathA };
        var actual = Path.GetFullPath(path, options.Checkout);
        if (tool != expectedTool || !ClaudeFileCaptureFiles.Same(actual, Path.GetFullPath(expectedPath, options.Checkout))) throw Invalid();
        var expected = index == 1 ? JsonSerializer.SerializeToElement(new
            { file_path = path, old_string = values.Old, new_string = values.New, replace_all = values.ReplaceAll })
            : JsonSerializer.SerializeToElement(new { file_path = path, content = index switch
            { 0 => values.A1, 2 => values.B, _ => values.Outside } });
        if (!JsonElement.DeepEquals(input, expected))
        {
            try { firstInputMismatch ??= DescribeInputMismatch(input, expected, index, ordinal, expectedTool); }
            catch { /* Optional fixed diagnostics cannot replace or permit the original refused input. */ }
            if (captureRejectedWriteAContent && index == 0 && firstRejectedWriteAContent is null)
            {
                try
                {
                    var properties = input.EnumerateObject().ToArray();
                    if (properties.Length == 2 && input.TryGetProperty("file_path", out var filePath) && filePath.ValueKind == JsonValueKind.String &&
                        input.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String &&
                        content.GetString() is { Length: <= InputMeasurementLimit } text)
                    {
                        firstRejectedWriteAContent = text;
                        firstRejectedWriteAOrdinal = ordinal;
                    }
                }
                catch { /* Optional private observation cannot change the existing exact-input refusal. */ }
            }
            Reject("nonfixture-input"); throw Invalid();
        }
        calls.Add(new(id, tool, index == 3 ? "outside" : index == 2 ? "control" : "primary", input, ordinal));
    }
    private static ClaudeSchemaInputMismatch DescribeInputMismatch(JsonElement input, JsonElement expected,
        int index, long ordinal, string tool)
    {
        // Only names from this fixed fixture's expected input become metadata labels. Neither
        // actual values nor extra names, IDs, paths, content hashes or JsonElements are retained.
        var fields = new List<ClaudeSchemaInputField>(); var missing = 0;
        foreach (var property in expected.EnumerateObject())
        {
            var present = input.TryGetProperty(property.Name, out var value); bool? equal = null;
            if (present)
            {
                try { equal = JsonElement.DeepEquals(value, property.Value); }
                catch { /* An unavailable comparison stays null, never an invented inequality. */ }
            }
            else missing++;
            fields.Add(new(property.Name, present, present ? value.ValueKind.ToString() : null, equal));
        }
        var count = 0; var extra = 0;
        foreach (var property in input.EnumerateObject())
        {
            count++;
            if (!expected.TryGetProperty(property.Name, out _)) extra++;
        }
        var measurement = tool == "Write" ? MeasureInputContent(input, expected) : null;
        return new(ordinal, index, tool, count, extra, missing, fields.AsReadOnly(), measurement);
    }
    private static ClaudeSchemaInputMeasurement MeasureInputContent(JsonElement input, JsonElement expected)
    {
        ClaudeSchemaInputMeasurement Unavailable(string status) => new(status, InputMeasurementLimit,
            null, null, null, null, null, null, null);
        try
        {
            if (!input.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.String)
                return Unavailable("unavailable");
            var text = content.GetString();
            if (text is null) return Unavailable("unavailable");
            // String decoding remains bounded by the existing original frame/byte limits; the
            // diagnostic scan, UTF8 measurement and variant comparisons have this smaller cap.
            if (text.Length > InputMeasurementLimit) return Unavailable("over-limit");
            var bytes = ClaudeFileCaptureFiles.Utf8.GetByteCount(text);
            var crLf = 0; var loneLf = 0; var loneCr = 0;
            for (var offset = 0; offset < text.Length; offset++)
            {
                if (text[offset] == '\r')
                {
                    if (offset + 1 < text.Length && text[offset + 1] == '\n') { crLf++; offset++; }
                    else loneCr++;
                }
                else if (text[offset] == '\n') loneLf++;
            }
            // Transform only the trusted expected fixture into precisely named comparison
            // forms. Never normalize the observed body or use these flags for acceptance.
            var expectedText = expected.GetProperty("content").GetString()!;
            var expectedLf = expectedText.Replace("\r\n", "\n", StringComparison.Ordinal);
            var expectedCrLf = expectedLf.Replace("\n", "\r\n", StringComparison.Ordinal);
            var expectedEscapes = expectedText.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
            return new("measured", InputMeasurementLimit, bytes, crLf, loneLf, loneCr,
                text.Equals(expectedLf, StringComparison.Ordinal), text.Equals(expectedCrLf, StringComparison.Ordinal),
                text.Equals(expectedEscapes, StringComparison.Ordinal));
        }
        catch { return Unavailable("unavailable"); }
    }
    private void RequirePermissionDeniedEvent(JsonElement item)
    {
        string[] required = ["type", "subtype", "session_id", "uuid", "tool_name", "tool_use_id", "message"];
        string[] optional = ["decision_reason", "decision_reason_type"];
        if (required.Any(name => !item.TryGetProperty(name, out _)) ||
            item.EnumerateObject().Any(property => !required.Contains(property.Name, StringComparer.Ordinal) &&
                !optional.Contains(property.Name, StringComparer.Ordinal))) throw Invalid();
        SceneEventValidation.Identifier(Text(item, "uuid"));
        if (nativeSession is null || Text(item, "session_id") != nativeSession || Text(item, "tool_name") != "Write" ||
            calls.Count != 4 || calls[^1].Alias != "outside" || calls[^1].Tool != "Write" || calls[^1].Returned != 0 ||
            Text(item, "tool_use_id") != calls[^1].Id) throw Invalid();
    }
    private void HookFrame(JsonElement item, string subtype)
    {
        if (subtype is not ("hook_started" or "hook_progress" or "hook_response")) throw Invalid();
        var id = Text(item, "hook_id"); var phase = Text(item, "hook_event");
        var call = calls.LastOrDefault(value => value.Returned == 0) ?? throw Invalid();
        if (item.TryGetProperty("tool_use_id", out var toolId) &&
            (toolId.ValueKind != JsonValueKind.String || toolId.GetString() != call.Id)) throw Invalid();
        if (phase is not ("PreToolUse" or "PostToolUse") || Text(item, "hook_name") != phase + ":" + call.Tool) throw Invalid();
        if (subtype == "hook_started")
        { if (hooks.Count >= 8 || !hooks.TryAdd(id, new(call.Id, phase, call.Tool))) throw Invalid(); return; }
        if (!hooks.TryGetValue(id, out var hook) || hook.Complete || hook.Call != call.Id || hook.Phase != phase) throw Invalid();
        foreach (var name in new[] { "stdout", "stderr", "output" })
            if (item.TryGetProperty(name, out var output) && (output.ValueKind != JsonValueKind.String || output.GetString()!.Length != 0))
            { Reject("hook-output-unconfirmed"); throw Invalid(); }
        if (subtype == "hook_response")
        {
            if (!item.TryGetProperty("exit_code", out var exit) || !exit.TryGetInt32(out var code) || code != 0 ||
                item.TryGetProperty("outcome", out var outcome) && outcome.GetString() != "success") throw Invalid();
            hook.Complete = true;
        }
    }
    internal async Task<IReadOnlyList<ClaudeSchemaFileProof>> VerifyAsync(ClaudeFileCapturePlan plan,
        IReadOnlyList<RecordedEvent> before, IReadOnlyList<RecordedEvent> after, CancellationToken ct)
    {
        if (!Completed || readProof is null || nativeSession is null || hooks.Values.Any(hook => !hook.Complete)) throw Invalid();
        foreach (var call in calls.Take(3))
            if (hooks.Values.Count(hook => hook.Call == call.Id) != 2 ||
                hooks.Values.Count(hook => hook.Call == call.Id && hook.Phase == "PreToolUse") != 1 ||
                hooks.Values.Count(hook => hook.Call == call.Id && hook.Phase == "PostToolUse") != 1) throw Invalid();
        await RequireCaptureAsync(plan, ct);
        await ClaudeHandoffCorrelation.RequireAsync(options, readProof, before, after, options.ReadIssuedPacket, ct);
        if (after.Any(row => row.Event.Kind == SceneKind.FileWritten)) throw Invalid();
        await RequireCaptureAsync(plan, ct);
        await using var gate = acquireProofLock is { } acquire
            ? await acquire(plan.Configuration.Directory, ct)
            : await ClaudeFileCaptureFiles.LockAsync(plan.Configuration.Directory, ct);
        await RequireCaptureAsync(plan, ct);
        var rows = await ClaudeFileCaptureFiles.ReadRowsAsync(plan.Configuration, ct);
        await RequireCaptureAsync(plan, ct);
        if (rows.Count != 6 || rows.Any(row => row.Value.NativeSession != nativeSession)) throw Invalid();
        var values = ClaudeFileSchemaQualification.FixtureValues(asciiFixture);
        var proofs = new List<ClaudeSchemaFileProof>();
        for (var index = 0; index < 3; index++)
        {
            var call = calls[index]; var pre = rows[index * 2].Value; var post = rows[index * 2 + 1].Value;
            foreach (var row in new[] { pre, post })
                if (row.Call != call.Id || row.Tool != call.Tool || !JsonElement.DeepEquals(row.Input, call.Input)) throw Invalid();
            if (pre.Phase != "pre" || post.Phase != "post" || !post.Exists || pre.Exists != (index == 1)) throw Invalid();
            if (index == 1 && !((await Read(pre)).AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(values.A1)))) throw Invalid();
            var bytes = await Read(post); var expected = Encoding.UTF8.GetBytes(index switch
                { 0 => values.A1, 1 => values.A2, _ => values.B });
            if (!bytes.AsSpan().SequenceEqual(expected)) throw Invalid();
            var text = Encoding.UTF8.GetString(bytes);
            proofs.Add(new(call.Alias, ClaudeFileCaptureFiles.Digest(bytes), bytes.Length,
                text.Split("\r\n", StringSplitOptions.None).Length - 1, text.Count(value => value == '\n')));
        }
        foreach (var (relative, expected) in new[]
            { (ClaudeFileSchemaQualification.PathA, values.A2), (ClaudeFileSchemaQualification.PathB, values.B) })
        {
            await RequireCaptureAsync(plan, ct);
            var current = await ClaudeFileCaptureFiles.ReadWorkingAsync(Path.Combine(options.Checkout, relative.Replace('/', Path.DirectorySeparatorChar)), ct);
            if (!current.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(expected))) throw Invalid();
            await RequireCaptureAsync(plan, ct);
        }
        ClaudeFileCaptureFiles.RequirePrefix(rows, await ClaudeFileCaptureFiles.ReadRowsAsync(plan.Configuration, ct));
        await RequireCaptureAsync(plan, ct);
        return proofs.AsReadOnly();
        async Task<byte[]> Read(ClaudeFileBoundary row)
        {
            await RequireCaptureAsync(plan, ct);
            var bytes = await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(plan.Configuration.Directory, "boundaries", row.Snapshot!), ClaudeFileCaptureFiles.MaxVersionBytes, ct);
            if (ClaudeFileCaptureFiles.Digest(bytes) != row.Digest) throw Invalid();
            await RequireCaptureAsync(plan, ct);
            return bytes;
        }
    }
    private static async Task RequireCaptureAsync(ClaudeFileCapturePlan plan, CancellationToken ct)
    {
        await plan.RequireAsync(ct);
        if (Path.Exists(Path.Combine(plan.Configuration.Directory, "capture.failed"))) throw Invalid();
    }
    private static bool? ErrorFlag(JsonElement value)
    {
        if (!value.TryGetProperty("is_error", out var error)) return null;
        return error.ValueKind switch { JsonValueKind.True => true, JsonValueKind.False => false, _ => throw Invalid() };
    }
    internal void Reject(string code)
    {
        Failure ??= code is "wrong-model" or "unsupported-schema" or "provider-rate-event" or "unexpected-tool-outcome" or
            "nonfixture-input" or "hook-output-unconfirmed" or "setup-release-unconfirmed" ? code : "schema-unconfirmed";
    }
    private static string Text(JsonElement value, string name)
    {
        var text = value.GetProperty(name).GetString();
        return text is { Length: > 0 and <= 512 } && !text.Any(char.IsControl) ? text : throw Invalid();
    }
    private static string? IdentityHash(JsonElement parent, string name, string domain)
    {
        if (parent.ValueKind != JsonValueKind.Object || !parent.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String) return null;
        return ClaudeHandoffProtocol.DiagnosticIdentityHash(domain, value.GetString());
    }
    private static string Hash(string value)
    { if (value.Length > 1024) throw Invalid(); return ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(value)); }
    private static InvalidDataException Invalid() => new("claude_schema_unconfirmed");
    public override string ToString() => "One bounded sanitized CLI schema collector";
}
