using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Fixed-role native observations. Neither native text nor a tool name confers ledger authority.</summary>
internal sealed class ClaudeCodingProtocol(StandardCliLaunch launch, ClaudeCodingOptions options, CliEventRecorder recorder, Task ownerStarted)
{
    private readonly Dictionary<string, Call> calls = new(StringComparer.Ordinal);
    private readonly HashSet<string> eventIds = new(StringComparer.Ordinal);
    private readonly List<Packet> packets = [];
    private readonly List<(Revision Revision, string Text, string[] Evidence)> proposals = [];
    private string? session;
    private string? reportedModel;
    private bool initialized;
    private bool ended;
    private bool apiRead;
    private bool importerRead;
    private bool discovered;
    private bool definitelyMissing;
    private bool evidenceRead;
    private Revision? initialRevision;
    internal bool Failed { get; private set; }
    internal bool NativeSessionReported => session is not null;
    internal bool ResultSuccessful { get; private set; }
    internal int MindReads => packets.Count;
    internal ClaudeWriteProof? Write { get; private set; }
    internal bool Complete => !Failed && ResultSuccessful && packets.Count > 0 && apiRead &&
        (options.Role is not (ClaudeCodingRole.Importer or ClaudeCodingRole.Fixer) || discovered) &&
        (options.Role is not (ClaudeCodingRole.Proposer or ClaudeCodingRole.Fixer) || importerRead) &&
        (options.Role == ClaudeCodingRole.Proposer ? evidenceRead && proposals.Count == 1 : Write is not null) && calls.Values.All(call => call.Returned || call.Name == "EndConversation");

    internal async Task AcceptAsync(ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset receivedAt)
    {
        // Exact local boundary: actual callback entry before retention, to successful completion of ALL derived observations.
        var callback = recorder.EnterFrameCallback(ordinal); var succeeded = false;
        try { await AcceptCoreAsync(bytes, ordinal, receivedAt, callback); succeeded = true; }
        finally { recorder.CompleteFrameCallback(callback, succeeded); }
    }

    private async Task AcceptCoreAsync(ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset receivedAt, CliFrameReceiptLatency.Callback? callback)
    {
        try
        {
            var frame = await recorder.RetainFrameAsync(bytes, ordinal, receivedAt);
            await ownerStarted; // Retention precedes derived identities, even when owner-start acknowledgement is pending.
            var item = frame.Json;
            if (IsRetainedThinkingAdvisory(item))
            {
                await recorder.ValidateFrameMetadataAsync(frame);
                RequireFrameIdentity(item);
                return; // Exact private frame only: no canonical observation, receipt or authority.
            }
            var type = SettingLabel(item, "type");
            var startup = type == "system" && SettingLabel(item, "subtype") == "init";
            if (type == "result" || startup)
            {
                IReadOnlyDictionary<string, object>? settings = null;
                try
                {
                    if (startup)
                        settings = ReadStartupSettings(item, ReadFrameIdentity(item).NativeSession);
                    else
                    {
                        RequireFrameIdentity(item);
                        settings = AcceptResult(item);
                    }
                }
                finally
                {
                    // One original raw receipt even when native validation rejects the frame.
                    // Only a verified frame can carry settings, and there is no second write for them.
                    await recorder.FrameEventAsync(frame, SceneKind.HarnessObserved, callback: callback, settings: settings);
                }
                if (startup)
                {
                    // A failed receipt must leave startup uncommitted for the same retained frame's retry.
                    RequireFrameIdentity(item);
                    initialized = true;
                    reportedModel = settings?.GetValueOrDefault("model") as string;
                }
                return;
            }
            await recorder.FrameEventAsync(frame, SceneKind.HarnessObserved, callback: callback);
            type = Text(item, "type");
            RequireFrameIdentity(item);
            if (type == "system")
            {
                var subtype = Text(item, "subtype");
                if (subtype is "api_retry" or "hook_started" or "hook_progress" or "hook_response") throw Invalid();
                return;
            }
            if (!initialized) throw Invalid();
            if (type is "assistant" or "user")
            {
                var message = item.GetProperty("message");
                if (!message.TryGetProperty("content", out var blocks) || blocks.ValueKind != JsonValueKind.Array) throw Invalid();
                var index = 0;
                foreach (var block in blocks.EnumerateArray())
                {
                    var kind = Text(block, "type");
                    if (type == "assistant" && kind == "tool_use")
                    {
                        var call = Start(Text(block, "id"), Text(block, "name"), block.GetProperty("input"), ordinal);
                        await recorder.FrameEventAsync(frame, SceneKind.ToolCalled, index, call.Id, call.Name, callback);
                    }
                    else if (type == "user" && kind == "tool_result")
                    {
                        var id = Text(block, "tool_use_id");
                        if (!calls.TryGetValue(id, out var call) || call.Returned) throw Invalid();
                        await recorder.FrameEventAsync(frame, SceneKind.ToolReturned, index, call.Id, call.Name, callback);
                        Finish(call, block, ordinal);
                    }
                    else if (kind is not ("text" or "thinking" or "redacted_thinking")) throw Invalid();
                    index++;
                }
                return;
            }
            if (type != "rate_limit_event") throw Invalid();
        }
        catch { Failed = true; throw Invalid(); }
    }

    private IReadOnlyDictionary<string, object>? ReadStartupSettings(JsonElement item, string? nativeSession)
    {
        if (initialized || nativeSession is null) throw Invalid();
        if (item.TryGetProperty("plugins", out var plugins)) CliMindReadProtocol.CheckBundledPluginMetadata(plugins);
        var allowed = options.MindTools.Select(tool => "mcp__constellate__" + tool)
            .Concat(options.Target is null ? ["Read", "EndConversation"] : new[] { "Read", "Write", "EndConversation" })
            .ToHashSet(StringComparer.Ordinal);
        if (!item.TryGetProperty("tools", out var tools) || tools.ValueKind != JsonValueKind.Array ||
            tools.EnumerateArray().Any(tool => !allowed.Contains(tool.GetString()!))) throw Invalid();
        if (!item.TryGetProperty("mcp_servers", out var servers) || servers.ValueKind != JsonValueKind.Array || servers.GetArrayLength() != 1 ||
            Text(servers[0], "name") != "constellate" || Text(servers[0], "status") != "connected") throw Invalid();
        if (!item.TryGetProperty("session_id", out var sessionId) || sessionId.ValueKind != JsonValueKind.String) return null;
        var settings = new Dictionary<string, object>();
        if (SettingLabel(item, "model") is { } model) settings["model"] = model;
        if (SettingLabel(item, "permissionMode") is { } mode) settings["permissionMode"] = mode;
        if (item.TryGetProperty("effort", out var reportedEffort) && SettingLabel(reportedEffort, "level") is { } effort)
            settings["effort"] = effort;
        return settings.Count > 0 ? settings : null;
    }

    private IReadOnlyDictionary<string, object>? AcceptResult(JsonElement item)
    {
        if (!initialized) throw Invalid();
        ended = true;
        if (Text(item, "subtype") != "success" || item.TryGetProperty("is_error", out var error) && error.GetBoolean() ||
            item.TryGetProperty("permission_denials", out var denied) && (denied.ValueKind != JsonValueKind.Array || denied.GetArrayLength() != 0)) throw Invalid();
        ResultSuccessful = true;
        if (!Complete) throw Invalid();
        if (reportedModel is not { } model ||
            !item.TryGetProperty("session_id", out var nativeSession) || nativeSession.ValueKind != JsonValueKind.String ||
            !item.TryGetProperty("modelUsage", out var models) || models.ValueKind != JsonValueKind.Object ||
            !models.TryGetProperty(model, out var usage) || usage.ValueKind != JsonValueKind.Object ||
            !usage.TryGetProperty("contextWindow", out var window) || window.ValueKind != JsonValueKind.Number ||
            !window.TryGetInt64(out var tokens) || tokens <= 0) return null;
        return new Dictionary<string, object> { ["model"] = model, ["contextWindow"] = tokens };
    }

    private static string? SettingLabel(JsonElement item, string name) =>
        item.ValueKind == JsonValueKind.Object && item.TryGetProperty(name, out var value)
            ? SceneEventValidation.ReadCliSettingLabel(value) : null;

    private bool IsRetainedThinkingAdvisory(JsonElement item)
    {
        // Closed Handoff advisory shape; optional/extended metadata retains the ordinary recording path.
        string[] names = ["type", "subtype", "session_id", "uuid", "timestamp", "estimated_tokens", "estimated_tokens_delta"];
        if (!initialized || ended || session is null || !item.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String || type.GetString() != "system" ||
            !item.TryGetProperty("subtype", out var subtype) || subtype.ValueKind != JsonValueKind.String || subtype.GetString() != "thinking_tokens" ||
            !item.TryGetProperty("session_id", out var current) || current.ValueKind != JsonValueKind.String || current.GetString() != session ||
            !item.TryGetProperty("uuid", out var identity) || identity.ValueKind != JsonValueKind.String || eventIds.Contains(identity.GetString()!) ||
            !item.TryGetProperty("estimated_tokens", out _) && !item.TryGetProperty("estimated_tokens_delta", out _) ||
            item.EnumerateObject().Any(property => !names.Contains(property.Name, StringComparer.Ordinal))) return false;
        foreach (var name in new[] { "estimated_tokens", "estimated_tokens_delta" })
            if (item.TryGetProperty(name, out var value) && (value.ValueKind != JsonValueKind.Number ||
                !value.TryGetDouble(out var number) || !double.IsFinite(number) || number < 0)) return false;
        // UUID validity and the existing explicit-offset timestamp policy still run in the recorder validator.
        return true;
    }

    private void RequireFrameIdentity(JsonElement item)
    {
        var identity = ReadFrameIdentity(item);
        if (identity.EventId is not null && !eventIds.Add(identity.EventId)) throw Invalid();
        session = identity.NativeSession;
    }

    private (string? EventId, string? NativeSession) ReadFrameIdentity(JsonElement item)
    {
        if (ended) throw Invalid();
        var eventId = item.TryGetProperty("uuid", out var uuid) && uuid.ValueKind != JsonValueKind.Null ? uuid.GetString() : null;
        if (eventId is not null && eventIds.Contains(eventId)) throw Invalid();
        if (item.TryGetProperty("parent_tool_use_id", out var parent) && parent.ValueKind != JsonValueKind.Null) throw Invalid();
        if (!item.TryGetProperty("session_id", out var native) || native.ValueKind == JsonValueKind.Null) return (eventId, session);
        var current = native.GetString();
        SceneEventValidation.Identifier(current);
        if (session is not null && current != session) throw Invalid();
        return (eventId, current);
    }

    private Call Start(string id, string name, JsonElement input, long ordinal)
    {
        SceneEventValidation.Identifier(id);
        if (calls.ContainsKey(id) || calls.Count >= 32 || name != "Read" && calls.Values.Any(call => call.Name == name && !call.Returned)) throw Invalid();
        CliJson.RejectDuplicates(input);
        var call = new Call(id, name, input.Clone(), ordinal);
        if (name == "EndConversation") { if (calls.Values.Any(value => value.Name == name)) throw Invalid(); }
        else if (name == "Read")
        {
            Exact(input, "file_path");
            call.Path = ClaudeSourceCapture.ResolveReadPath(launch, options, Text(input, "file_path"));
        }
        else if (name == "Write")
        {
            Exact(input, "file_path", "content");
            if (!apiRead || packets.Count == 0 || options.Role == ClaudeCodingRole.Proposer || calls.Values.Any(value => value.Name == name) ||
                options.Role == ClaudeCodingRole.Fixer && !importerRead) throw Invalid();
            call.Path = ClaudeSourceCapture.ResolveWritePath(launch, options, Text(input, "file_path"));
            call.Bytes = new UTF8Encoding(false, true).GetBytes(input.GetProperty("content").GetString() ?? throw Invalid());
            if (call.Bytes.Length is < 1 or > 1_048_576) throw Invalid();
        }
        else
        {
            const string prefix = "mcp__constellate__";
            if (!name.StartsWith(prefix, StringComparison.Ordinal) || !options.MindTools.Contains(name[prefix.Length..], StringComparer.Ordinal)) throw Invalid();
            switch (name[prefix.Length..])
            {
                case "list_decisions":
                    Exact(input, "task"); if (Text(input, "task") != options.TaskId || discovered) throw Invalid(); break;
                case "read_decision":
                    Exact(input, "key"); if (Text(input, "key") != options.DecisionKey || packets.Count != 0 ||
                        calls.Values.Any(value => value.Name == "mcp__constellate__propose_revision" && !value.Returned) ||
                        options.Role is ClaudeCodingRole.Importer or ClaudeCodingRole.Fixer && !discovered) throw Invalid(); break;
                case "read_evidence":
                    Exact(input, "check"); if (Text(input, "check") != options.ExpectedEvidence!.Check.Id || evidenceRead) throw Invalid(); break;
                case "propose_revision":
                    Exact(input, "key", "text", "evidence");
                    if (Text(input, "key") != options.DecisionKey || proposals.Count != 0 || calls.Values.Any(value => value.Name == name)) throw Invalid();
                    var text = input.GetProperty("text").GetString();
                    if (string.IsNullOrWhiteSpace(text) || text.Length > ContractLimits.MaxRevisionTextLength) throw Invalid();
                    var references = input.GetProperty("evidence");
                    if (references.ValueKind != JsonValueKind.Array) throw Invalid();
                    foreach (var reference in references.EnumerateArray()) Exact(reference, "Check");
                    if (options.Role == ClaudeCodingRole.Proposer)
                    {
                        if (!evidenceRead || !importerRead || !apiRead || packets.Count != 1 || references.GetArrayLength() != 1 || Text(references[0], "Check") != options.ExpectedEvidence!.Check.Id) throw Invalid();
                    }
                    else if (!definitelyMissing || packets.Count != 0 || calls.Values.Any(value => value.Name == "mcp__constellate__read_decision" && !value.Returned) ||
                        options.ExpectedRevision is not null || options.InitialAssumption is null || text != options.InitialAssumption || references.GetArrayLength() != 0) throw Invalid();
                    break;
                default: throw Invalid();
            }
        }
        calls.Add(id, call); return call;
    }

    private void Finish(Call call, JsonElement block, long ordinal)
    {
        var content = block.GetProperty("content");
        var error = block.TryGetProperty("is_error", out var nativeError) && nativeError.GetBoolean();
        if (call.Name == "EndConversation") { if (error) throw Invalid(); call.Returned = true; return; }
        if (call.Name is "Read" or "Write")
        {
            if (error) throw Invalid();
            if (call.Name == "Read")
            {
                apiRead |= Path.GetFileName(call.Path) == ClaudeSourceCapture.ApiFile;
                importerRead |= Path.GetFileName(call.Path) == "ImportBatch.cs";
            }
            else Write = new(call.Id, call.Path!, call.Bytes!, call.Ordinal, ordinal);
        }
        else
        {
            var result = Unwrap(content);
            var method = call.Name["mcp__constellate__".Length..];
            if (result.ValueKind == JsonValueKind.Object && result.TryGetProperty("error", out var code))
            {
                if (method != "read_decision" || code.ValueKind != JsonValueKind.String || code.GetString() != "not_found" ||
                    options.Role is not (ClaudeCodingRole.Importer or ClaudeCodingRole.Control) || options.ExpectedRevision is not null || options.InitialAssumption is null) throw Invalid();
                definitelyMissing = true;
            }
            else
            {
                if (error) throw Invalid();
                switch (method)
                {
                    case "list_decisions":
                        if (result.ValueKind != JsonValueKind.Array) throw Invalid();
                        discovered = true;
                        definitelyMissing = !result.EnumerateArray().Any(value => Text(value, "Key") == options.DecisionKey);
                        break;
                    case "read_decision":
                        var packet = result.Deserialize<Packet>(SceneEventJson.Options) ?? throw Invalid();
                        var expected = initialRevision ?? options.ExpectedRevision;
                        SceneEventValidation.Identifier(packet.Id);
                        if (packet.Includes is null || packet.Includes.Count != 1 || packet.Includes[0] is null || string.IsNullOrEmpty(packet.Includes[0].Text) ||
                            expected is not null && Json(packet.Includes[0]) != Json(expected)) throw Invalid();
                        packets.Add(packet); break;
                    case "read_evidence":
                        if (Json(result.Deserialize<Evidence>(SceneEventJson.Options)) != Json(options.ExpectedEvidence)) throw Invalid();
                        evidenceRead = true; break;
                    case "propose_revision":
                        var revision = result.Deserialize<Revision>(SceneEventJson.Options) ?? throw Invalid();
                        var text = Text(call.Input, "text");
                        if (revision.Text != text || revision.Basis != "agent-inferred" || revision.State != "proposed") throw Invalid();
                        if (options.Role is ClaudeCodingRole.Importer or ClaudeCodingRole.Control)
                        {
                            if (!revision.IsHead) throw Invalid();
                            initialRevision = revision;
                        }
                        SceneEventValidation.Identifier(revision.Id);
                        proposals.Add((revision, text, call.Input.GetProperty("evidence").EnumerateArray().Select(value => Text(value, "Check")).ToArray())); break;
                    default: throw Invalid();
                }
            }
        }
        call.Returned = true;
    }

    internal void RequireCanonical(IReadOnlyList<RecordedEvent> before, IReadOnlyList<RecordedEvent> after)
    {
        if (!Complete || after.Count < before.Count) throw Invalid();
        for (var index = 0; index < before.Count; index++)
            if (before[index].Receipt != after[index].Receipt || SceneEventJson.Serialize(before[index].Event) != SceneEventJson.Serialize(after[index].Event)) throw Invalid();
        if (options.FailedImporter is { } source && !before.Any(record => record.Event.Kind == SceneKind.FileWritten &&
            record.Event.Payload.TryGetProperty("Artifact", out var artifact) && artifact.ValueKind == JsonValueKind.Object &&
            Text(artifact, "id") == source.ArtifactId && Text(artifact, "digest") == source.Digest && record.Metadata.Projection == ProjectionDisposition.Applied)) throw Invalid();
        var added = after.Skip(before.Count).ToArray();
        foreach (var record in added)
        {
            var item = record.Event;
            if (item.Workspace != options.Launch.Binding.Workspace || item.Session != options.Launch.Binding.Session || item.Harness != HarnessId.ClaudeCode || item.How != Observed.Observed ||
                record.Receipt.Seq != item.Seq || record.Receipt.Workspace != item.Workspace || record.Receipt.SourceId != item.SourceId) throw Invalid();
            if (item.Payload.TryGetProperty("Cli", out _))
            {
                if (record.Metadata.Projection != ProjectionDisposition.RawOnly || !recorder.Contains(item)) throw Invalid();
            }
            else if (item.Kind == SceneKind.SessionStarted)
            {
                if (!recorder.Contains(item) || record.Metadata.Projection != ProjectionDisposition.Applied) throw Invalid();
            }
            else if (item.Kind is not (SceneKind.ToolReturned or SceneKind.InputNeeded) || record.Metadata.Projection != ProjectionDisposition.Applied) throw Invalid();
        }
        var deliveries = added.Where(record => record.Event.Kind == SceneKind.ToolReturned && !record.Event.Payload.TryGetProperty("Cli", out _)).ToArray();
        if (deliveries.Length != packets.Count) throw Invalid();
        foreach (var packet in packets)
            if (deliveries.Count(record => Text(record.Event.Payload, "tool") == "read_decision" && Text(record.Event.Payload, "key") == options.DecisionKey &&
                Text(record.Event.Payload, "basis") == "tool returned" && Text(record.Event.Payload.GetProperty("Packet"), "id") == packet.Id &&
                Text(record.Event.Payload.GetProperty("Revision"), "id") == packet.Includes[0].Id) != 1) throw Invalid();
        var proposed = added.Where(record => record.Event.Kind == SceneKind.InputNeeded).ToArray();
        if (proposed.Length != proposals.Count) throw Invalid();
        foreach (var proposal in proposals)
            if (proposed.Count(record => Text(record.Event.Payload.GetProperty("Decision"), "key") == options.DecisionKey &&
                Text(record.Event.Payload.GetProperty("Revision"), "id") == proposal.Revision.Id && Text(record.Event.Payload.GetProperty("Revision"), "text") == proposal.Text &&
                Text(record.Event.Payload, "PROPOSED_BY") == options.Launch.Binding.Session && record.Event.Payload.GetProperty("SUPPORTED_BY").EnumerateArray().Select(value => value.GetString()).SequenceEqual(proposal.Evidence)) != 1) throw Invalid();
    }

    private static JsonElement Unwrap(JsonElement value) => CliMcpContent.Unwrap(value);
    private static string Json<T>(T value) => JsonSerializer.Serialize(value, SceneEventJson.Options);
    private static string Text(JsonElement value, string field) => value.GetProperty(field).GetString() ?? throw Invalid();
    private static void Exact(JsonElement value, params string[] fields)
    { if (value.ValueKind != JsonValueKind.Object || !value.EnumerateObject().Select(item => item.Name).Order().SequenceEqual(fields.Order())) throw Invalid(); }
    private static InvalidDataException Invalid() => new("claude_coding_protocol_unconfirmed");
    private sealed class Call(string id, string name, JsonElement input, long ordinal)
    {
        internal string Id { get; } = id; internal string Name { get; } = name;
        internal JsonElement Input { get; } = input; internal long Ordinal { get; } = ordinal;
        internal string? Path; internal byte[]? Bytes; internal bool Returned;
    }
}
