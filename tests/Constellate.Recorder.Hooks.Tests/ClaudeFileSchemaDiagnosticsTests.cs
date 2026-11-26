using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    private const string DiagnosticPrivate = "SYNTHETIC_PRIVATE_DIAGNOSTIC_c9";
    [Theory]
    [InlineData("wrong-task", "ReadProtocol", "TaskMismatch")]
    [InlineData("unknown-mind-tool", "ReadProtocol", "UnsupportedTool")]
    [InlineData("unknown-collector-tool", "ToolDispatch", "ReadProofUnavailable")]
    [InlineData("duplicate-uuid", "ReadProtocol", "DuplicateUuid")]
    [InlineData("duplicate-call", "ReadProtocol", "DuplicateCall")]
    public async Task ExistingRejectionsExposeOnlyTheFirstActualFixedRefusal(string fault, string stage, string code)
    {
        var capture = Collector(Options()); long ordinal = 0;
        Task Feed(JsonNode frame) => capture.AcceptAsync(Encoding.UTF8.GetBytes(frame.ToJsonString()), ++ordinal, DateTimeOffset.UtcNow);
        await Feed(PrivateFrame(Init(), "init"));
        if (fault == "duplicate-uuid") await Feed(PrivateThinking("repeated", "message"));
        if (fault == "duplicate-call") await Feed(PrivateFrame(Use(DiagnosticPrivate, "mcp__constellate__read_handover", new { task = Options().TaskId }), "first"));
        var name = fault switch
        {
            "unknown-mind-tool" => "mcp__constellate__" + DiagnosticPrivate,
            "unknown-collector-tool" => DiagnosticPrivate,
            _ => "mcp__constellate__read_handover"
        };
        var task = fault == "wrong-task" ? DiagnosticPrivate : Options().TaskId;
        var frame = PrivateFrame(Use(DiagnosticPrivate, name, new { task }), fault == "duplicate-uuid" ? "repeated" : "next");
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => Feed(frame));
        Assert.Equal("claude_schema_unconfirmed", error.Message); Assert.True(capture.Failed); Assert.False(capture.Completed);
        var refusal = FirstSchemaRefusal(capture);
        Assert.Equal(ordinal, refusal.GetProperty("Ordinal").GetInt64());
        Assert.Equal(stage, refusal.GetProperty("Stage").GetString()); Assert.Equal(code, refusal.GetProperty("Code").GetString());
        if (fault == "wrong-task") Assert.False(refusal.GetProperty("TaskMatches").GetBoolean());
        else Assert.Equal(JsonValueKind.Null, refusal.GetProperty("TaskMatches").ValueKind);
        if (fault == "duplicate-uuid") Assert.True(refusal.GetProperty("UuidDuplicate").GetBoolean());
        if (fault == "duplicate-call") Assert.True(refusal.GetProperty("CallDuplicate").GetBoolean());
        Assert.DoesNotContain(DiagnosticPrivate, JsonSerializer.Serialize(capture.Export()), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ValidSameMessageSplitWithDistinctUuidsKeepsAcceptanceAndSeparateIdentityHashes()
    {
        var capture = Collector(Options());
        await capture.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(Init()), 1, DateTimeOffset.UtcNow);
        await capture.AcceptAsync(Encoding.UTF8.GetBytes(PrivateThinking("first", "same").ToJsonString()), 2, DateTimeOffset.UtcNow);
        var tool = PrivateFrame(Use(DiagnosticPrivate, "mcp__constellate__read_handover", new { task = Options().TaskId }), "same");
        tool["message"]!["id"] = DiagnosticPrivate + ":same";
        await capture.AcceptAsync(Encoding.UTF8.GetBytes(tool.ToJsonString()), 3, DateTimeOffset.UtcNow);
        Assert.False(capture.Failed); Assert.False(capture.Completed);
        var export = JsonSerializer.SerializeToElement(capture.Export());
        Assert.Equal(JsonValueKind.Null, export.GetProperty("FirstRefusal").ValueKind);
        var frames = export.GetProperty("Frames");
        Assert.Equal(frames[1].GetProperty("MessageHash").GetString(), frames[2].GetProperty("MessageHash").GetString());
        Assert.NotEqual(frames[1].GetProperty("UuidHash").GetString(), frames[2].GetProperty("UuidHash").GetString());
        // Same raw value in distinct identity domains must have distinct hashes.
        Assert.NotEqual(frames[2].GetProperty("UuidHash").GetString(), frames[2].GetProperty("MessageHash").GetString());
        Assert.DoesNotContain(DiagnosticPrivate, export.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FailureBeforeExtractionHasNullCurrentIdentityAndComparisonDetails()
    {
        var capture = Collector(Options());
        await Assert.ThrowsAsync<InvalidDataException>(() => capture.AcceptAsync(Encoding.UTF8.GetBytes("{invalid"), 1, DateTimeOffset.UtcNow));
        var refusal = FirstSchemaRefusal(capture);
        Assert.Equal("Decode", refusal.GetProperty("Stage").GetString()); Assert.Equal("MalformedFrame", refusal.GetProperty("Code").GetString());
        foreach (var name in new[] { "UuidHash", "MessageHash", "CallHash", "ToolCategory", "TaskMatches", "KeyExpected", "UuidDuplicate", "CallDuplicate" })
            Assert.Equal(JsonValueKind.Null, refusal.GetProperty(name).ValueKind);
    }

    [Fact]
    public async Task CollectorFirstRefusalSurvivesSubsequentDifferentFailuresWithoutStaleContext()
    {
        var capture = Collector(Options());
        await capture.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(Init()), 1, DateTimeOffset.UtcNow);
        var bad = PrivateFrame(Use(DiagnosticPrivate, "mcp__constellate__read_handover", new { task = DiagnosticPrivate }), "bad");
        await Assert.ThrowsAsync<InvalidDataException>(() => capture.AcceptAsync(Encoding.UTF8.GetBytes(bad.ToJsonString()), 2, DateTimeOffset.UtcNow));
        var first = FirstSchemaRefusal(capture).GetRawText();
        await Assert.ThrowsAsync<InvalidDataException>(() => capture.AcceptAsync(Encoding.UTF8.GetBytes("{invalid"), 3, DateTimeOffset.UtcNow));
        Assert.Equal(first, FirstSchemaRefusal(capture).GetRawText()); Assert.True(capture.Failed);
        Assert.DoesNotContain(DiagnosticPrivate, JsonSerializer.Serialize(capture.Export()), StringComparison.Ordinal);
    }

    [Fact]
    public async Task StrictProtocolFirstRefusalIsImmutableWhileExistingExceptionsStayFixed()
    {
        var protocol = new ClaudeHandoffProtocol(Options());
        await protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(Init()), 1, DateTimeOffset.UtcNow);
        var bad = PrivateFrame(Use(DiagnosticPrivate, "mcp__constellate__read_handover", new { task = DiagnosticPrivate }), "bad");
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => protocol.AcceptAsync(Encoding.UTF8.GetBytes(bad.ToJsonString()), 2, DateTimeOffset.UtcNow));
        Assert.Equal("claude_handoff_protocol_unconfirmed", error.Message); Assert.True(protocol.Failed);
        // Prospective internal diagnostic contract; reflection keeps the old-source RED buildable.
        var property = typeof(ClaudeHandoffProtocol).GetProperty("FirstRefusal", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(property); var first = property.GetValue(protocol); Assert.NotNull(first);
        await Assert.ThrowsAsync<InvalidDataException>(() => protocol.AcceptAsync(Encoding.UTF8.GetBytes("{invalid"), 3, DateTimeOffset.UtcNow));
        Assert.Same(first, property.GetValue(protocol));
        var refusal = JsonSerializer.SerializeToElement(first);
        Assert.Equal("TaskMismatch", refusal.GetProperty("Code").GetString());
        Assert.DoesNotContain(DiagnosticPrivate, refusal.GetRawText(), StringComparison.Ordinal);
    }

    private static JsonElement FirstSchemaRefusal(ClaudeFileSchemaCollector capture)
    {
        var export = JsonSerializer.SerializeToElement(capture.Export());
        Assert.True(export.TryGetProperty("FirstRefusal", out var refusal), "Rejected input lacks the required fixed diagnostic snapshot");
        Assert.Equal(JsonValueKind.Object, refusal.ValueKind); return refusal;
    }
    private static JsonObject PrivateFrame(object value, string uuid)
    {
        var node = JsonSerializer.SerializeToNode(value)!.AsObject(); node["uuid"] = DiagnosticPrivate + ":" + uuid;
        if (node["message"] is JsonObject message) message["id"] = DiagnosticPrivate + ":message";
        return node;
    }
    private static JsonObject PrivateThinking(string uuid, string message)
    {
        var node = PrivateFrame(new { type = "assistant", session_id = "native:schema-unit", message = new
            { content = new[] { new { type = "thinking", thinking = DiagnosticPrivate, signature = DiagnosticPrivate } } } }, uuid);
        node["message"]!["id"] = DiagnosticPrivate + ":" + message; return node;
    }
}
