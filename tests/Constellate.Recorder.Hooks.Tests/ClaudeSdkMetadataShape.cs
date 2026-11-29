using System.Text.Json;

namespace Constellate.Recorder.Hooks.Tests;

internal sealed record ClaudeSdkOriginalCall(string Tool, JsonElement Input);
internal sealed record ClaudeSdkBuiltinResult(string Tool, string FilePath, string Checkout);
internal enum ClaudeSdkShapeDisposition { Ordinary, Known, Opaque, Rejected }

// Optional metadata observed in reviewed2.1.331 shapes. It supplies no receipt, permission,
// billing, delegation or success fact. Every new name is scoped to a frame and structural path.
internal static class ClaudeSdkMetadataShape
{
    private enum Kind { None, String, Boolean, Number, Object, Array, StringOrNull, StringArray, ObjectArray, Null, EmptyArray, EmptyObject }
    internal static ClaudeSdkShapeDisposition Describe(string frame, string path, JsonElement parent, JsonProperty property,
        string selectedModel, Func<string, ClaudeSdkOriginalCall?> original, ClaudeSdkBuiltinResult? builtinResult, bool deniedOutsideResult, out string label)
    {
        label = path + "." + property.Name;
        if (frame == "system/permission_denied" && path == "root" &&
            property.Name is "message" or "decision_reason" or "decision_reason_type")
            return property.Value.ValueKind == JsonValueKind.String && property.Value.GetString()!.Length <= 4096
                ? ClaudeSdkShapeDisposition.Opaque : ClaudeSdkShapeDisposition.Rejected;
        if (path is "root.modelUsage" or "root.model_usage_since_last_result")
        {
            label = path + ".<selected-model>";
            return frame == "result/success" && property.Name == selectedModel && property.Value.ValueKind == JsonValueKind.Object
                ? ClaudeSdkShapeDisposition.Known : ClaudeSdkShapeDisposition.Rejected;
        }
        if (path == "root.wire_tool_inputs")
        {
            label = path + ".<observed-call>";
            var call = original(property.Name);
            return frame == "assistant" && call is not null && property.Value.ValueKind == JsonValueKind.Object &&
                JsonElement.DeepEquals(property.Value, call.Input) ? ClaudeSdkShapeDisposition.Known : ClaudeSdkShapeDisposition.Rejected;
        }
        // M18 observed only this string kind. The collector binds it to one exact pending
        // outside Write/error result; its body supplies no success, denial or file authority.
        if (path == "root" && property.Name == "tool_use_result" && deniedOutsideResult)
            return frame == "user" && property.Value.ValueKind == JsonValueKind.String && property.Value.GetString()!.Length <= 4096
                ? ClaudeSdkShapeDisposition.Opaque : ClaudeSdkShapeDisposition.Rejected;        if (path == "root" && property.Name == "tool_use_result" && builtinResult is not null)
            return frame == "user" && HasBuiltinFields(property.Value, builtinResult.Tool)
                ? ClaudeSdkShapeDisposition.Known : ClaudeSdkShapeDisposition.Rejected;
        if (path == "root.tool_use_result")
        {
            // The original message result remains authority. File mirrors are selected only by
            // that same current result's pending, confined original call, never by wrapper shape.
            if (builtinResult is not null)
            {
                if (frame != "user") return ClaudeSdkShapeDisposition.Rejected;
                var kind = property.Name switch
                {
                    "filePath" => Kind.String,
                    "originalFile" => Kind.StringOrNull,
                    "structuredPatch" => Kind.Array,
                    "gitDiff" => Kind.Object,
                    "userModified" => Kind.Boolean,
                    "type" or "content" when builtinResult.Tool == "Write" => Kind.String,
                    "oldString" or "newString" when builtinResult.Tool == "Edit" => Kind.String,
                    "replaceAll" when builtinResult.Tool == "Edit" => Kind.Boolean,
                    _ => Kind.None
                };
                if (!Matches(property.Value, kind)) return ClaudeSdkShapeDisposition.Rejected;
                if (property.Name == "type" && property.Value.GetString() is not ("create" or "update"))
                    return ClaudeSdkShapeDisposition.Rejected;
                if (property.Name == "filePath" && !ClaudeFileCaptureFiles.Same(builtinResult.FilePath,
                    Path.GetFullPath(property.Value.GetString()!, builtinResult.Checkout))) return ClaudeSdkShapeDisposition.Rejected;
                // Only outer kinds and existing recursive size/depth bounds are checked for
                // patch/GitDiff bodies. Their keys/values do not enter schema exports or proof.
                return ClaudeSdkShapeDisposition.Opaque;
            }
            var duplicateKind = property.Name switch { "content" => Kind.String, "structuredContent" or "_meta" => Kind.Object, _ => Kind.None };
            return frame == "user" && Matches(property.Value, duplicateKind) ? ClaudeSdkShapeDisposition.Opaque : ClaudeSdkShapeDisposition.Rejected;
        }
        if (path is "root.modelUsage.<selected-model>" or "root.model_usage_since_last_result.<selected-model>")
        {
            var kind = property.Name switch
            {
                "canonicalModel" or "costBasis" or "provider" => Kind.String,
                "cacheCreationEphemeral1hInputTokens" or "cacheCreationEphemeral5mInputTokens" or "cacheCreationInputTokens" or
                    "cacheReadInputTokens" or "contextWindow" or "costUSD" or "inputTokens" or "maxOutputTokens" or "outputTokens" or
                    "thinkingTokens" or "webSearchRequests" => Kind.Number,
                _ => Kind.None
            };
            return Check(frame == "result/success", property.Value, kind);
        }
        if (path == "root.tool_result_meta[]")
        {
            if (frame != "user" || !parent.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String ||
                original(id.GetString()!) is null) return ClaudeSdkShapeDisposition.Rejected;
            if (property.Name == "id") return Check(true, property.Value, Kind.String);
            label = "root.tool_result_meta[].<decoration>";
            return ClaudeSdkShapeDisposition.Opaque;
        }
        if (path == "root.tool_use_meta[]")
        {
            var kind = property.Name switch
            {
                "id" or "tool_name" or "display_name" or "server_display_name" => Kind.String,
                _ => Kind.None
            };
            if (Check(frame == "assistant", property.Value, kind) == ClaudeSdkShapeDisposition.Rejected)
                return ClaudeSdkShapeDisposition.Rejected;
            if (!parent.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String || original(id.GetString()!) is null)
                return ClaudeSdkShapeDisposition.Rejected;
            // Display/server/tool-name strings are opaque SDK labels; original message blocks remain authority.
            return ClaudeSdkShapeDisposition.Known;
        }
        // Current primary Message/Usage metadata is non-authoritative. Complex beta bodies
        // remain unsupported; only these exact assistant paths, outer kinds and children pass.
        if (path == "root.message.usage")
        {
            var kind = property.Name switch
            {
                "input_tokens" or "output_tokens" => Kind.Number,
                "cache_creation_input_tokens" or "cache_read_input_tokens" => property.Value.ValueKind == JsonValueKind.Null ? Kind.Null : Kind.Number,
                "inference_geo" or "service_tier" or "speed" => Kind.StringOrNull,
                "cache_creation" or "output_tokens_details" or "server_tool_use" => property.Value.ValueKind == JsonValueKind.Null ? Kind.Null : Kind.Object,
                "fallback_credit" => Kind.Null,
                "iterations" => property.Value.ValueKind == JsonValueKind.Null ? Kind.Null : Kind.EmptyArray,
                _ => Kind.None
            };
            if (property.Value.ValueKind == JsonValueKind.String &&
                (property.Name == "service_tier" && property.Value.GetString() is not ("standard" or "priority" or "batch") ||
                 property.Name == "speed" && property.Value.GetString() is not ("standard" or "fast")))
                return ClaudeSdkShapeDisposition.Rejected;
            return Check(frame == "assistant", property.Value, kind);
        }
        if (path is "root.message.usage.cache_creation" or "root.message.usage.output_tokens_details" or "root.message.usage.server_tool_use")
        {
            var allowed = path switch
            {
                "root.message.usage.cache_creation" => property.Name is "ephemeral_1h_input_tokens" or "ephemeral_5m_input_tokens",
                "root.message.usage.output_tokens_details" => property.Name == "thinking_tokens",
                _ => property.Name is "web_fetch_requests" or "web_search_requests"
            };
            return Check(frame == "assistant", property.Value, allowed ? Kind.Number : Kind.None);
        }
        if (path == "root.message" && (property.Name is "context_management" or "usage" or "diagnostics" or "container" or "stop_details"))
            return Check(frame == "assistant", property.Value, property.Name == "usage" ? Kind.Object : Kind.Null);
        if ((path is "root.mcp_servers[]" or "root.plugins[]") && property.Name == "source")
            return Check(frame == "system/init", property.Value, Kind.String);
        if (path == "root.usage")
        {
            var kind = property.Name switch
            {
                "input_tokens" or "output_tokens" or "cache_creation_input_tokens" or "cache_read_input_tokens" => Kind.Number,
                "inference_geo" or "service_tier" or "speed" => Kind.String,
                "fallback_credit" => Kind.Null,
                "iterations" => Kind.EmptyArray,
                "cache_creation" or "output_tokens_details" or "server_tool_use" => Kind.Object,
                _ => Kind.None
            };
            return Check(frame == "result/success", property.Value, kind);
        }
        if (path is "root.usage.cache_creation" or "root.usage.output_tokens_details" or "root.usage.server_tool_use")
        {
            var allowed = path switch
            {
                "root.usage.cache_creation" => property.Name is "ephemeral_1h_input_tokens" or "ephemeral_5m_input_tokens",
                "root.usage.output_tokens_details" => property.Name == "thinking_tokens",
                _ => property.Name is "web_fetch_requests" or "web_search_requests"
            };
            return Check(frame == "result/success", property.Value, allowed ? Kind.Number : Kind.None);
        }
        if (path == "root.subagent_stats")
        {
            var kind = property.Name switch
            {
                "by_type" => Kind.EmptyObject,
                "killed" or "refused" or "requested" => Kind.Object,
                "completed" or "failed" or "max_depth" or "spawned" or "spawned_by_subagents" or "started_in_background" => Kind.Number,
                _ => Kind.None
            };
            return Check(frame == "result/success", property.Value, kind);
        }
        if (path is "root.subagent_stats.killed" or "root.subagent_stats.refused" or "root.subagent_stats.requested")
        {
            var allowed = path switch
            {
                "root.subagent_stats.killed" => property.Name is "parent" or "system" or "user",
                "root.subagent_stats.refused" => property.Name is "budget" or "concurrency_limit" or "depth_limit",
                _ => property.Name is "background" or "foreground" or "unset"
            };
            return Check(frame == "result/success", property.Value, allowed ? Kind.Number : Kind.None);
        }
        if (path != "root") return ClaudeSdkShapeDisposition.Ordinary;
        if (frame == "system/thinking_tokens")
            return Check(true, property.Value, property.Name switch
            {
                "type" or "subtype" or "session_id" or "uuid" => Kind.String,
                "timestamp" or "estimated_tokens" or "estimated_tokens_delta" => Kind.Number,
                _ => Kind.None
            });
        if (property.Name is "fast_mode_state" or "fast_mode_disabled_reason")
            return Check(frame is "system/init" or "result/success", property.Value, Kind.String);
        var (requiredFrame, rootKind) = property.Name switch
        {
            "apiKeySource" or "claude_code_version" or "cwd" or "original_cwd" or "output_style" or
                "permissionMode" or "powershell_path" or "view_mode" => ("system/init", Kind.String),
            "analytics_disabled" or "per_turn_effort_active" or "product_feedback_disabled" or "sandbox_enabled" or
                "served_by_anthropic" or "ultrathink_available" or "ultrathink_typed_raises" => ("system/init", Kind.Boolean),
            "additional_directories" or "agents" or "capabilities" or "skills" or "slash_commands" => ("system/init", Kind.StringArray),
            "thinking_display" => ("assistant", Kind.String), "thinking_duration_ms" => ("assistant", Kind.Number),
            "tool_use_meta" => ("assistant", Kind.ObjectArray), "wire_tool_inputs" => ("assistant", Kind.Object),
            "tool_result_meta" => ("user", Kind.ObjectArray), "tool_use_result" => ("user", Kind.Object),
            "modelUsage" or "model_usage_since_last_result" or "subagent_stats" or "usage" => ("result/success", Kind.Object),
            "api_error_status" => ("result/success", Kind.Null),
            "result" or "stop_reason" or "terminal_reason" => ("result/success", Kind.String),
            "duration_api_ms" or "duration_ms" or "first_content_frame_ms" or "num_turns" or "queued_turn_count" or "result_index" or
                "safety_stops" or "time_to_request_ms" or "total_cost_usd" or "ttft_ms" or "ttft_stream_ms" => ("result/success", Kind.Number),
            "estimated_tokens" or "estimated_tokens_delta" => ("system/thinking_tokens", Kind.Number),
            _ => ("", Kind.None)
        };
        if (rootKind != Kind.None)
        {
            var disposition = Check(frame == requiredFrame, property.Value, rootKind);
            if (disposition == ClaudeSdkShapeDisposition.Rejected || rootKind != Kind.ObjectArray) return disposition;
            foreach (var item in property.Value.EnumerateArray())
                if (!item.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String || original(id.GetString()!) is null)
                    return ClaudeSdkShapeDisposition.Rejected;
            return ClaudeSdkShapeDisposition.Known;
        }
        return ClaudeSdkShapeDisposition.Ordinary;
    }
    // Write/create wrapper fields were observed in m2. Update, Edit and optional GitDiff are
    // documented SDK shapes only; this policy makes no claim of installed native acceptance.
    private static bool HasBuiltinFields(JsonElement value, string tool)
    {
        if (value.ValueKind != JsonValueKind.Object || tool is not ("Write" or "Edit")) return false;
        var required = tool == "Write"
            ? new[] { "type", "filePath", "content", "structuredPatch", "originalFile" }
            : new[] { "filePath", "oldString", "newString", "originalFile", "structuredPatch", "userModified", "replaceAll" };
        return required.All(name => value.TryGetProperty(name, out _));
    }
    private static ClaudeSdkShapeDisposition Check(bool frameMatches, JsonElement value, Kind kind) =>
        frameMatches && Matches(value, kind) ? ClaudeSdkShapeDisposition.Known : ClaudeSdkShapeDisposition.Rejected;
    private static bool Matches(JsonElement value, Kind kind) => kind switch
    {
        Kind.String => value.ValueKind == JsonValueKind.String,
        Kind.Boolean => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
        Kind.Number => value.ValueKind == JsonValueKind.Number,
        Kind.Object => value.ValueKind == JsonValueKind.Object,
        Kind.Array => value.ValueKind == JsonValueKind.Array,
        Kind.StringOrNull => value.ValueKind is JsonValueKind.String or JsonValueKind.Null,
        Kind.ObjectArray => value.ValueKind == JsonValueKind.Array && value.EnumerateArray().All(item => item.ValueKind == JsonValueKind.Object),
        Kind.Null => value.ValueKind == JsonValueKind.Null,
        Kind.StringArray => value.ValueKind == JsonValueKind.Array && value.EnumerateArray().All(item => item.ValueKind == JsonValueKind.String),
        Kind.EmptyArray => value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == 0,
        Kind.EmptyObject => value.ValueKind == JsonValueKind.Object && !value.EnumerateObject().Any(),
        _ => false
    };
}
