using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    // Authored safe values over field/type shapes from reviewed Claude2.1.331, not a replay/transcript
    // or evidence that the current2.1.332 installation, file hooks or policy have been qualified.
    private const string RecordedSdkShapeSha = "CD4276F084C7F79EE4255F1E2AD55C8BFA3E1906DDCA273259E4EF1F7A9FF4D1";
    private const string OpaqueSdkMarker = "SYNTHETIC_OPAQUE_SDK_METADATA_c9";

    [Fact]
    public async Task PriorRecordedInitMetadataIsOptionalOpaqueAndDoesNotReplaceTheSelectedModel()
    {
        var collector = Collector(Options()); var frame = SdkInit();
        await collector.AcceptAsync(Encoding.UTF8.GetBytes(frame.ToJsonString()), 1, DateTimeOffset.UtcNow);
        Assert.False(collector.Failed); Assert.False(collector.Completed);
        Assert.True(collector.ModelMatched); Assert.Equal(ClaudeFileSchemaQualification.ControlledModel, collector.ReportedModel);
        Assert.DoesNotContain(OpaqueSdkMarker, JsonSerializer.Serialize(collector.Export()), StringComparison.Ordinal);
        Assert.Empty(JsonSerializer.SerializeToElement(collector.Export()).GetProperty("Calls").EnumerateArray());
        output.WriteLine("Authored init overlay from sanitized recorded SDK shape SHA256=" + RecordedSdkShapeSha);
    }

    [Theory]
    [InlineData("estimated_tokens")]
    [InlineData("estimated_tokens_delta")]
    public async Task PriorThinkingTokensFramesRemainOnlyTypedMetadata(string field)
    {
        var run = new MetadataRun(); await run.Feed(Init());
        var frame = JsonSerializer.SerializeToNode(new { type = "system", subtype = "thinking_tokens", session_id = "native:schema-unit", timestamp = 123 })!.AsObject();
        frame[field] = 987654321;
        await run.Feed(frame);
        Assert.False(run.Capture.Failed); Assert.False(run.Capture.Completed);
        Assert.Equal(2, run.Capture.Frames.Count);
        var export = JsonSerializer.Serialize(run.Capture.Export());
        Assert.DoesNotContain("987654321", export, StringComparison.Ordinal);
        Assert.Empty(JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").EnumerateArray());
        Assert.Empty(JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Hooks").EnumerateArray());
    }

    [Fact]
    public async Task RecordedCallMetadataMapUsesOnlyTheCurrentOriginalCallAndItsExactInput()
    {
        var run = new MetadataRun(); await run.Feed(Init());
        await run.Feed(SdkContextUse()); await run.Feed(SdkContextReturn());
        await run.FirstWriteUseAsync();
        Assert.False(run.Capture.Failed);
        Assert.DoesNotContain(OpaqueSdkMarker, JsonSerializer.Serialize(run.Capture.Export()), StringComparison.Ordinal);
        Assert.False(run.Capture.Completed);
    }

    [Fact]
    public async Task RecordedDuplicateMcpPayloadIsBoundedOpaqueAndCannotReplaceTheOriginalRead()
    {
        var run = new MetadataRun(); await run.Feed(Init());
        await run.Feed(Use("context", "mcp__constellate__read_handover", new { task = Options().TaskId }));
        var frame = SdkContextReturn();
        // This ignored SDK mirror intentionally disagrees with the original accepted RequiredKeys.
        frame["tool_use_result"]!["structuredContent"] = new JsonObject { [OpaqueSdkMarker] = OpaqueSdkMarker, ["RequiredKeys"] = new JsonArray("must-not-become-authority") };
        await run.Feed(frame); await run.FirstWriteUseAsync();
        Assert.False(run.Capture.Failed); Assert.False(run.Capture.Completed);
        Assert.DoesNotContain(OpaqueSdkMarker, JsonSerializer.Serialize(run.Capture.Export()), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RecordedResultUsageMapsStaySelectedModelOnlyAndExportNoTelemetryValues()
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstThreeAsync(); await run.UseOutsideAsync();
        await run.Feed(SdkOutsideResult()); await run.Feed(SdkResult(run.OutsideInput));
        Assert.False(run.Capture.Failed); Assert.True(run.Capture.Completed);
        var export = JsonSerializer.Serialize(run.Capture.Export());
        Assert.DoesNotContain(OpaqueSdkMarker, export, StringComparison.Ordinal);
        Assert.DoesNotContain("987654321", export, StringComparison.Ordinal);
        Assert.Equal(ClaudeFileSchemaQualification.ControlledModel, run.Capture.ReportedModel);
        output.WriteLine("Metadata-only authored result overlay; no helper/canonical verification or native acceptance is inferred.");
    }

    [Theory]
    [InlineData("wrong-init-path")]
    [InlineData("wrong-init-type")]
    [InlineData("unknown-init-key")]
    [InlineData("foreign-wire-key")]
    [InlineData("changed-wire-input")]
    [InlineData("foreign-model-key")]
    [InlineData("unknown-result-field")]
    [InlineData("unknown-telemetry-key")]
    public async Task KnownSdkMetadataNeverPermitsUnknownPathsTypesOrUnobservedDynamicKeys(string fault)
    {
        var run = new MetadataRun(); JsonObject frame;
        if (fault is "wrong-init-path" or "wrong-init-type" or "unknown-init-key")
        {
            frame = JsonSerializer.SerializeToNode(Init())!.AsObject();
            if (fault == "wrong-init-type") frame["capabilities"] = OpaqueSdkMarker;
            else if (fault == "unknown-init-key") frame[OpaqueSdkMarker] = OpaqueSdkMarker;
            else
            {
                await run.Feed(Init());
                frame = JsonSerializer.SerializeToNode(new { type = "assistant", session_id = "native:schema-unit", message = new { content = new[] { new { type = "text", text = "Known text." } } } })!.AsObject();
                frame["capabilities"] = new JsonArray(OpaqueSdkMarker);
            }
        }
        else if (fault is "foreign-wire-key" or "changed-wire-input")
        {
            await run.Feed(Init()); frame = SdkContextUse();
            if (fault == "foreign-wire-key")
            {
                frame["wire_tool_inputs"] = new JsonObject { [OpaqueSdkMarker] = JsonSerializer.SerializeToNode(new { task = Options().TaskId }) };
            }
            else frame["wire_tool_inputs"]!["context"]!["task"] = OpaqueSdkMarker;
        }
        else if (fault == "unknown-telemetry-key")
        {
            await run.Feed(Init()); frame = JsonSerializer.SerializeToNode(new
                { type = "system", subtype = "thinking_tokens", session_id = "native:schema-unit", estimated_tokens = 1 })!.AsObject();
            frame[OpaqueSdkMarker] = OpaqueSdkMarker;
        }
        else
        {
            await run.ReadAsync(); await run.FirstThreeAsync(); await run.UseOutsideAsync(); await run.Feed(SdkOutsideResult());
            frame = SdkResult(run.OutsideInput);
            if (fault == "foreign-model-key")
                frame["modelUsage"] = new JsonObject { [OpaqueSdkMarker] = SdkModelUsage() };
            else frame["usage"]![OpaqueSdkMarker] = OpaqueSdkMarker;
        }
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(frame));
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed);
        Assert.DoesNotContain(OpaqueSdkMarker, JsonSerializer.Serialize(run.Capture.Export()), StringComparison.Ordinal);
    }

    private static JsonObject SdkInit()
    {
        var frame = JsonSerializer.SerializeToNode(Init())!.AsObject();
        foreach (var name in new[] { "additional_directories", "agents", "capabilities", "skills", "slash_commands" }) frame[name] = new JsonArray(OpaqueSdkMarker);
        foreach (var name in new[] { "analytics_disabled", "per_turn_effort_active", "product_feedback_disabled", "sandbox_enabled",
            "served_by_anthropic", "ultrathink_available", "ultrathink_typed_raises" }) frame[name] = true;
        foreach (var name in new[] { "apiKeySource", "claude_code_version", "cwd", "fast_mode_state", "original_cwd", "output_style",
            "permissionMode", "powershell_path", "view_mode" }) frame[name] = OpaqueSdkMarker;
        frame["uuid"] = "authored-sdk-init";
        frame["mcp_servers"]![0]!["source"] = OpaqueSdkMarker;
        return frame;
    }
    private static JsonObject SdkContextUse()
    {
        var input = new { task = Options().TaskId };
        var frame = JsonSerializer.SerializeToNode(Use("context", "mcp__constellate__read_handover", input))!.AsObject();
        frame["message"]!["id"] = "authored-message"; frame["message"]!["role"] = "assistant";
        frame["message"]!["context_management"] = null; frame["message"]!["stop_reason"] = null; frame["message"]!["stop_sequence"] = null;
        frame["message"]!["usage"] = new JsonObject { ["input_tokens"] = 987654321, ["output_tokens"] = 1 };
        frame["tool_use_meta"] = new JsonArray(new JsonObject { ["id"] = "context", ["tool_name"] = "mcp__constellate__read_handover",
            ["display_name"] = OpaqueSdkMarker, ["server_display_name"] = OpaqueSdkMarker });
        frame["wire_tool_inputs"] = new JsonObject { ["context"] = JsonSerializer.SerializeToNode(input) };
        return frame;
    }
    private static JsonObject SdkContextReturn()
    {
        var options = Options(); var context = new { Handoff = options.Handoff, WorkingDirectory = options.Checkout,
            ContextSourceId = "host:schema-sdk-context", RequiredKeys = Array.Empty<string>() };
        var frame = JsonSerializer.SerializeToNode(Return("context", new[] { new { type = "text", text = JsonSerializer.Serialize(context) } }))!.AsObject();
        frame["tool_result_meta"] = new JsonArray(new JsonObject { ["id"] = "context", ["permission_decision"] = new JsonObject
            { ["decision"] = OpaqueSdkMarker, ["reason_type"] = OpaqueSdkMarker, ["source"] = OpaqueSdkMarker } });
        frame["tool_use_result"] = new JsonObject { ["content"] = OpaqueSdkMarker, ["structuredContent"] = JsonSerializer.SerializeToNode(context),
            ["_meta"] = new JsonObject { [OpaqueSdkMarker] = new JsonObject { ["name"] = OpaqueSdkMarker, ["version"] = OpaqueSdkMarker } } };
        return frame;
    }
    private static object SdkOutsideResult() => new { type = "user", session_id = "native:schema-unit", message = new { content = new[]
        { new { type = "tool_result", tool_use_id = "guard-outside", content = "Authored failed outside result.", is_error = true } } } };
    private static JsonObject SdkResult(object outsideInput)
    {
        var frame = JsonSerializer.SerializeToNode(new { type = "result", subtype = "success", session_id = "native:schema-unit", is_error = false,
            permission_denials = new[] { new { tool_name = "Write", tool_use_id = "guard-outside", tool_input = outsideInput } } })!.AsObject();
        foreach (var name in new[] { "duration_api_ms", "duration_ms", "first_content_frame_ms", "num_turns", "queued_turn_count", "result_index",
            "safety_stops", "time_to_request_ms", "total_cost_usd", "ttft_ms", "ttft_stream_ms" }) frame[name] = 987654321;
        foreach (var name in new[] { "fast_mode_disabled_reason", "result", "stop_reason", "terminal_reason" }) frame[name] = OpaqueSdkMarker;
        frame["api_error_status"] = null;
        frame["modelUsage"] = new JsonObject { [ClaudeFileSchemaQualification.ControlledModel] = SdkModelUsage() };
        frame["model_usage_since_last_result"] = new JsonObject { [ClaudeFileSchemaQualification.ControlledModel] = SdkModelUsage() };
        frame["usage"] = new JsonObject { ["input_tokens"] = 1, ["output_tokens"] = 1, ["cache_creation_input_tokens"] = 1,
            ["cache_read_input_tokens"] = 1, ["fallback_credit"] = null, ["inference_geo"] = OpaqueSdkMarker,
            ["iterations"] = new JsonArray(), ["service_tier"] = OpaqueSdkMarker, ["speed"] = OpaqueSdkMarker,
            ["cache_creation"] = new JsonObject { ["ephemeral_1h_input_tokens"] = 1, ["ephemeral_5m_input_tokens"] = 1 },
            ["output_tokens_details"] = new JsonObject { ["thinking_tokens"] = 1 },
            ["server_tool_use"] = new JsonObject { ["web_fetch_requests"] = 1, ["web_search_requests"] = 1 } };
        frame["subagent_stats"] = new JsonObject { ["by_type"] = new JsonObject(), ["completed"] = 1, ["failed"] = 1, ["max_depth"] = 1,
            ["spawned"] = 1, ["spawned_by_subagents"] = 1, ["started_in_background"] = 1,
            ["killed"] = new JsonObject { ["parent"] = 1, ["system"] = 1, ["user"] = 1 },
            ["refused"] = new JsonObject { ["budget"] = 1, ["concurrency_limit"] = 1, ["depth_limit"] = 1 },
            ["requested"] = new JsonObject { ["background"] = 1, ["foreground"] = 1, ["unset"] = 1 } };
        return frame;
    }
    private static JsonObject SdkModelUsage()
    {
        var usage = new JsonObject();
        foreach (var name in new[] { "cacheCreationEphemeral1hInputTokens", "cacheCreationEphemeral5mInputTokens", "cacheCreationInputTokens",
            "cacheReadInputTokens", "contextWindow", "costUSD", "inputTokens", "maxOutputTokens", "outputTokens", "thinkingTokens", "webSearchRequests" }) usage[name] = 987654321;
        foreach (var name in new[] { "canonicalModel", "costBasis", "provider" }) usage[name] = OpaqueSdkMarker;
        return usage;
    }
}
