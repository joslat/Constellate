using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    [Fact]
    public async Task CorrectedPerFrameSdkEvidenceCoversAllThirtyInitFieldsAndSharedMetadataBindings()
    {
        // Corrected244-entry input includes Frame in deduplication. All values below are authored.
        const string provenance = "0C2243974B6BE5F55799BE3C9B370859F4AB70F4DEC52B9BF0C933B741CE0E85";
        var init = SdkInit(); init["fast_mode_disabled_reason"] = OpaqueSdkMarker;
        var stringFields = new[] { "apiKeySource", "claude_code_version", "cwd", "fast_mode_disabled_reason", "fast_mode_state", "model",
            "original_cwd", "output_style", "permissionMode", "powershell_path", "session_id", "subtype", "type", "uuid", "view_mode" };
        var arrayFields = new[] { "additional_directories", "agents", "capabilities", "mcp_servers", "plugins", "skills", "slash_commands", "tools" };
        var booleanFields = new[] { "analytics_disabled", "per_turn_effort_active", "product_feedback_disabled", "sandbox_enabled",
            "served_by_anthropic", "ultrathink_available", "ultrathink_typed_raises" };
        var expected = stringFields.Concat(arrayFields).Concat(booleanFields).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(30, expected.Length);
        Assert.Equal(expected, init.Select(property => property.Key).Order(StringComparer.Ordinal).ToArray());
        var element = JsonSerializer.SerializeToElement(init);
        Assert.All(stringFields, name => Assert.Equal(JsonValueKind.String, element.GetProperty(name).ValueKind));
        Assert.All(arrayFields, name => Assert.Equal(JsonValueKind.Array, element.GetProperty(name).ValueKind));
        Assert.All(booleanFields, name => Assert.True(element.GetProperty(name).ValueKind is JsonValueKind.True or JsonValueKind.False));
        var run = new MetadataRun(); await run.Feed(init);
        await run.Feed(new { type = "system", subtype = "thinking_tokens", session_id = "native:schema-unit", uuid = "authored-thinking-shape",
            estimated_tokens = 987654321, estimated_tokens_delta = 1 });
        await run.Feed(new { type = "assistant", session_id = "native:schema-unit", parent_tool_use_id = (string?)null,
            thinking_display = OpaqueSdkMarker, thinking_duration_ms = 987654321, timestamp = 1,
            message = new { context_management = (object?)null, usage = new { input_tokens = 1, output_tokens = 1 },
                content = new[] { new { type = "thinking", thinking = OpaqueSdkMarker, signature = OpaqueSdkMarker } } } });
        await run.Feed(SdkContextUse()); await run.Feed(SdkContextReturn());
        await run.FirstThreeAsync(); await run.UseOutsideAsync(); await run.Feed(SdkOutsideResult());
        var result = SdkResult(run.OutsideInput); result["fast_mode_state"] = OpaqueSdkMarker;
        await run.Feed(result);
        Assert.False(run.Capture.Failed); Assert.True(run.Capture.Completed);
        Assert.Equal(ClaudeFileSchemaQualification.ControlledModel, run.Capture.ReportedModel);
        var export = JsonSerializer.Serialize(run.Capture.Export());
        Assert.DoesNotContain(OpaqueSdkMarker, export, StringComparison.Ordinal);
        Assert.DoesNotContain("987654321", export, StringComparison.Ordinal);
        output.WriteLine("Authored metadata-only parser coverage from corrected per-frame prior2.1.331 shape SHA256=" + provenance);
        output.WriteLine("No current installed/native, canonical-store or helper qualification is established by this parser fixture.");
    }
}
