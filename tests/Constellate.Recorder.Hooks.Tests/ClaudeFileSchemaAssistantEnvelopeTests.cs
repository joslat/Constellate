using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    private const string EnvelopeNameCanary = "SYNTHETIC_PRIVATE_ENVELOPE_NAME_e8";
    private const string EnvelopeValueCanary = "SYNTHETIC_PRIVATE_ENVELOPE_VALUE_e8";

    [Theory]
    [InlineData("m8-observed-eight-subset")]
    [InlineData("documented-null-usage")]
    [InlineData("documented-simple-nested-usage")]
    public async Task CurrentAssistantEnvelopeMetadataSuppliesNoReadFileOrSuccessAuthority(string provenance)
    {
        var collector = Collector(Options()); await EnvelopeInitAsync(collector);
        var frame = EnvelopeFrame(); var message = frame["message"]!.AsObject();
        message["diagnostics"] = null; message["container"] = null; message["stop_details"] = null;
        var usage = message["usage"]!.AsObject();
        usage["cache_creation_input_tokens"] = 3; usage["cache_read_input_tokens"] = 5;
        usage["output_tokens_details"] = null; usage["server_tool_use"] = new JsonObject(); usage["service_tier"] = null;
        if (provenance != "m8-observed-eight-subset")
        {
            usage["cache_creation"] = null; usage["fallback_credit"] = null; usage["inference_geo"] = null;
            usage["iterations"] = null; usage["speed"] = null;
            usage["cache_creation_input_tokens"] = null; usage["cache_read_input_tokens"] = null; usage["server_tool_use"] = null;
        }
        if (provenance == "documented-simple-nested-usage")
        {
            usage["cache_creation"] = new JsonObject { ["ephemeral_1h_input_tokens"] = 7, ["ephemeral_5m_input_tokens"] = 11 };
            usage["output_tokens_details"] = new JsonObject { ["thinking_tokens"] = 13 };
            usage["server_tool_use"] = new JsonObject { ["web_fetch_requests"] = 17, ["web_search_requests"] = 19 };
            usage["service_tier"] = "standard"; usage["speed"] = "fast"; usage["inference_geo"] = EnvelopeValueCanary;
            usage["iterations"] = new JsonArray();
        }
        await collector.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(frame), 2, DateTimeOffset.UtcNow);
        Assert.False(collector.Failed); Assert.False(collector.Completed); Assert.Null(collector.FirstRefusal);
        var facts = JsonSerializer.SerializeToElement(collector.Export()); AssertEnvelopeHasNoAuthority(facts);
        var recorded = Assert.Single(collector.Frames, item => item.Ordinal == 2);
        Assert.Equal(0, recorded.UnknownFields); Assert.Empty(recorded.UnknownKeys);
        Assert.Contains("root.message.diagnostics:Null", recorded.Fields);
        Assert.Contains("root.message.usage.service_tier:" + (provenance == "documented-simple-nested-usage" ? "String" : "Null"), recorded.Fields);
        AssertEnvelopePrivacy(collector);
        output.WriteLine("Authored assistant envelope: " + provenance + "; m8 evidence covers eight outer descriptors only; remaining optional states are primary-SDK-documented, not installed acceptance.");
    }

    [Theory]
    [InlineData("wrong-count-type")]
    [InlineData("wrong-service-enum")]
    [InlineData("wrong-object-kind")]
    [InlineData("unknown-nested-key")]
    [InlineData("wrong-frame-path")]
    [InlineData("nonempty-complex-beta")]
    public async Task CurrentAssistantEnvelopeRejectsUnknownMalformedOrUnimplementedMetadata(string fault)
    {
        var collector = Collector(Options()); await EnvelopeInitAsync(collector);
        var frame = EnvelopeFrame(); var usage = frame["message"]!["usage"]!.AsObject();
        switch (fault)
        {
            case "wrong-count-type": usage["cache_creation_input_tokens"] = EnvelopeValueCanary; break;
            case "wrong-service-enum": usage["service_tier"] = EnvelopeValueCanary; break;
            case "wrong-object-kind": usage["server_tool_use"] = new JsonArray(); break;
            case "unknown-nested-key": usage["server_tool_use"] = new JsonObject { [EnvelopeNameCanary] = EnvelopeValueCanary }; break;
            case "wrong-frame-path": frame["type"] = "user"; frame["error"] = "invalid_request"; break;
            case "nonempty-complex-beta": usage["iterations"] = new JsonArray(new JsonObject { ["type"] = "message" }); break;
        }
        await AssertEnvelopeShapeRefusedAsync(collector, frame);
        Assert.True(collector.Frames[^1].UnknownFields > 0); AssertEnvelopePrivacy(collector);
        if (fault == "wrong-frame-path") AssertAssistantErrorUnreported(JsonSerializer.SerializeToElement(collector.Export()));
    }

    [Theory]
    [InlineData("recognized", "String", "invalid_request")]
    [InlineData("unrecognized", "String", null)]
    [InlineData("malformed", "Object", null)]
    public async Task AssistantErrorIndicatorsSurviveTheExistingCappedShapeRefusal(string classification, string kind, string? category)
    {
        var collector = Collector(Options()); await EnvelopeInitAsync(collector);
        var frame = EnvelopeFrameWithUnknowns();
        frame["error"] = classification switch
        {
            "recognized" => JsonValue.Create("invalid_request"),
            "unrecognized" => JsonValue.Create(EnvelopeValueCanary),
            _ => new JsonObject { [EnvelopeNameCanary] = EnvelopeValueCanary }
        };
        await AssertEnvelopeShapeRefusedAsync(collector, frame);
        var recorded = collector.Frames[^1]; Assert.Equal(19, recorded.UnknownFields); Assert.Equal(8, recorded.UnknownKeys.Length);
        var errorNameHash = ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes("error"));
        Assert.DoesNotContain(recorded.UnknownKeys, item => item.NameHash == errorNameHash);
        AssertEnvelopePrivacy(collector);
        AssertAssistantError(JsonSerializer.SerializeToElement(collector.Export()), classification, kind, category);
    }

    [Fact]
    public async Task FirstAssistantErrorIndicatorsStayImmutableAndNeverExportUntrustedValuesOrTheirHashes()
    {
        var collector = Collector(Options()); await EnvelopeInitAsync(collector);
        var first = EnvelopeFrameWithUnknowns(); first["error"] = "invalid_request";
        await AssertEnvelopeShapeRefusedAsync(collector, first);
        var before = JsonSerializer.SerializeToElement(collector.Export()).GetProperty("FirstRefusal").GetRawText();
        var later = EnvelopeFrame(); later["error"] = EnvelopeValueCanary;
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => collector.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(later), 3, DateTimeOffset.UtcNow));
        Assert.Equal("claude_schema_unconfirmed", error.Message); Assert.True(collector.Failed); Assert.False(collector.Completed);
        var facts = JsonSerializer.SerializeToElement(collector.Export()); AssertEnvelopeHasNoAuthority(facts);
        Assert.Equal(before, facts.GetProperty("FirstRefusal").GetRawText()); Assert.Equal(2, collector.Frames.Count);
        AssertEnvelopePrivacy(collector);
        AssertAssistantError(facts, "recognized", "String", "invalid_request");
    }

    [Theory]
    [InlineData("absent")]
    [InlineData("predecode")]
    public async Task AbsentOrUnevaluatedAssistantErrorIndicatorsRemainUnreported(string boundary)
    {
        var collector = Collector(Options()); await EnvelopeInitAsync(collector);
        if (boundary == "absent")
        {
            var frame = EnvelopeFrame(); frame[EnvelopeNameCanary] = EnvelopeValueCanary;
            await AssertEnvelopeShapeRefusedAsync(collector, frame);
        }
        else
        {
            // Duplicate rejection precedes error observation; neither conflicting value is evidence.
            var bytes = Encoding.UTF8.GetBytes("{\"type\":\"assistant\",\"error\":\"invalid_request\",\"error\":\"rate_limit\"}");
            var error = await Assert.ThrowsAsync<InvalidDataException>(() => collector.AcceptAsync(bytes, 2, DateTimeOffset.UtcNow));
            Assert.Equal("claude_schema_unconfirmed", error.Message); Assert.True(collector.Failed); Assert.False(collector.Completed);
            Assert.Equal("Decode", collector.FirstRefusal!.Stage); Assert.Equal("MalformedFrame", collector.FirstRefusal.Code);
            Assert.Single(collector.Frames);
        }
        var facts = JsonSerializer.SerializeToElement(collector.Export()); AssertEnvelopeHasNoAuthority(facts);
        AssertEnvelopePrivacy(collector); AssertAssistantErrorUnreported(facts);
    }

    private static Task EnvelopeInitAsync(ClaudeFileSchemaCollector collector) =>
        collector.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(Init()), 1, DateTimeOffset.UtcNow);
    private static JsonObject EnvelopeFrame() => new()
    {
        ["type"] = "assistant", ["session_id"] = "native:schema-unit", ["parent_tool_use_id"] = null,
        ["message"] = new JsonObject
        {
            ["type"] = "message", ["role"] = "assistant", ["stop_reason"] = "end_turn", ["stop_sequence"] = null,
            ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = EnvelopeValueCanary }),
            ["usage"] = new JsonObject { ["input_tokens"] = 1, ["output_tokens"] = 2 }
        }
    };
    private static JsonObject EnvelopeFrameWithUnknowns()
    {
        var frame = EnvelopeFrame();
        for (var index = 0; index < 18; index++) frame[EnvelopeNameCanary + index] = EnvelopeValueCanary;
        return frame;
    }
    private static async Task AssertEnvelopeShapeRefusedAsync(ClaudeFileSchemaCollector collector, JsonObject frame)
    {
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => collector.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(frame), 2, DateTimeOffset.UtcNow));
        Assert.Equal("claude_schema_unconfirmed", error.Message); Assert.True(collector.Failed); Assert.False(collector.Completed);
        Assert.Equal("unsupported-schema", collector.Failure);
        Assert.Equal(2, collector.FirstRefusal!.Ordinal); Assert.Equal("Shape", collector.FirstRefusal.Stage); Assert.Equal("UnsupportedSchema", collector.FirstRefusal.Code);
        AssertEnvelopeHasNoAuthority(JsonSerializer.SerializeToElement(collector.Export()));
    }
    private static void AssertEnvelopeHasNoAuthority(JsonElement facts)
    {
        Assert.Empty(facts.GetProperty("Calls").EnumerateArray()); Assert.Empty(facts.GetProperty("Hooks").EnumerateArray());
        Assert.False(facts.GetProperty("PermissionDenied").GetBoolean()); Assert.False(facts.GetProperty("Terminal").GetBoolean());
    }
    private static void AssertAssistantError(JsonElement facts, string classification, string kind, string? category)
    {
        var refusal = facts.GetProperty("FirstRefusal");
        Assert.True(refusal.TryGetProperty("AssistantError", out var detail), "First refusal lost bounded assistant error indicators.");
        Assert.Equal(JsonValueKind.Object, detail.ValueKind);
        Assert.Equal(new[] { "Category", "Classification", "Kind" }, detail.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        Assert.Equal(classification, detail.GetProperty("Classification").GetString()); Assert.Equal(kind, detail.GetProperty("Kind").GetString());
        Assert.Equal(category, detail.GetProperty("Category").GetString());
    }
    private static void AssertAssistantErrorUnreported(JsonElement facts)
    {
        var refusal = facts.GetProperty("FirstRefusal");
        if (refusal.TryGetProperty("AssistantError", out var detail)) Assert.Equal(JsonValueKind.Null, detail.ValueKind);
    }
    private static void AssertEnvelopePrivacy(ClaudeFileSchemaCollector collector)
    {
        var json = JsonSerializer.Serialize(collector.Export());
        Assert.DoesNotContain(EnvelopeNameCanary, json, StringComparison.Ordinal);
        Assert.DoesNotContain(EnvelopeValueCanary, json, StringComparison.Ordinal);
        Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(EnvelopeValueCanary)), json, StringComparison.Ordinal);
        foreach (var domain in new[] { "uuid", "message", "call" })
            Assert.DoesNotContain(ClaudeHandoffProtocol.DiagnosticIdentityHash(domain, EnvelopeValueCanary)!, json, StringComparison.Ordinal);
    }
}
