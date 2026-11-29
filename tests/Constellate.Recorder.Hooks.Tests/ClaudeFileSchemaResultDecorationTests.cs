using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    private const string ResultDecorationName = "SYNTHETIC_PRIVATE_RESULT_LABEL_c9";
    private const string ResultDecorationValue = "SYNTHETIC_PRIVATE_RESULT_VALUE_c9";
    private const string ResultDecorationLabel = "root.tool_result_meta[].<decoration>:";

    [Theory]
    [InlineData("string")]
    [InlineData("number")]
    [InlineData("nested")]
    public async Task ResultDecorationAdditionalNamesAndValuesAreOpaqueAndNeverCoreResultAuthority(string kind)
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstThreeAsync(); await run.UseOutsideAsync();
        await run.Feed(DecoratedOutsideResult(kind));
        Assert.False(run.Capture.Failed); Assert.False(run.Capture.Completed);
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.False(facts.GetProperty("Calls")[3].GetProperty("Success").GetBoolean());
        Assert.True(facts.GetProperty("Calls")[3].GetProperty("Returned").GetInt64() > 0);
        Assert.False(facts.GetProperty("PermissionDenied").GetBoolean());
        Assert.Contains(run.Capture.Frames[^1].Fields, field => field.StartsWith(ResultDecorationLabel, StringComparison.Ordinal));
        Assert.DoesNotContain(run.Capture.Frames[^1].Fields, field => field.Contains(ResultDecorationName, StringComparison.Ordinal) || field.Contains("permission_decision", StringComparison.Ordinal));
        AssertResultDecorationPrivate(run.Capture, nameHashMustBeAbsent: true);
        await run.Feed(SdkResult(run.OutsideInput));
        Assert.True(run.Capture.Completed); Assert.False(run.Capture.Failed); AssertResultDecorationPrivate(run.Capture, nameHashMustBeAbsent: true);
    }

    [Theory]
    [InlineData("foreign-id")]
    [InlineData("nonstring-id")]
    [InlineData("wrong-core-call")]
    [InlineData("missing-core-error")]
    public async Task ResultDecorationCannotRescueWrongIdsOrAnInvalidOriginalError(string fault)
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstThreeAsync(); await run.UseOutsideAsync();
        var frame = DecoratedOutsideResult("nested"); var entry = frame["tool_result_meta"]![0]!.AsObject();
        if (fault == "foreign-id") entry["id"] = "unobserved-decoration-id";
        else if (fault == "nonstring-id") entry["id"] = true;
        else if (fault == "wrong-core-call") frame["message"]!["content"]![0]!["tool_use_id"] = "guard-write";
        else frame["message"]!["content"]![0]!["is_error"] = false;
        var before = JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText();
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(frame));
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed);
        Assert.Equal(before, JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText());
        Assert.Equal(fault is "foreign-id" or "nonstring-id" ? "Shape" : "FileResult", run.Capture.FirstRefusal!.Stage);
        AssertResultDecorationPrivate(run.Capture, nameHashMustBeAbsent: false);
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("wrong-input")]
    public async Task ResultDecorationNeverReplacesTheExactFinalPermissionDenial(string fault)
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstThreeAsync(); await run.UseOutsideAsync();
        await run.Feed(DecoratedOutsideResult("string"));
        Assert.False(run.Capture.Completed);
        var final = SdkResult(run.OutsideInput);
        if (fault == "empty") final["permission_denials"] = new JsonArray();
        else final["permission_denials"]![0]!["tool_input"]!["content"] = "different-original-input";
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(final));
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed); Assert.Equal("Terminal", run.Capture.FirstRefusal!.Stage);
        Assert.False(JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("PermissionDenied").GetBoolean());
        AssertResultDecorationPrivate(run.Capture, nameHashMustBeAbsent: true);
    }

    [Theory]
    [InlineData("unknown-outer")]
    [InlineData("array-kind")]
    [InlineData("entry-kind")]
    [InlineData("depth")]
    [InlineData("visited")]
    [InlineData("duplicate")]
    public async Task ResultDecorationPreservesOuterContainerAndOriginalRecursiveBounds(string fault)
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstThreeAsync(); await run.UseOutsideAsync();
        var frame = DecoratedOutsideResult("string");
        if (fault == "unknown-outer") { var entry = frame["tool_result_meta"]!.DeepClone(); Assert.True(frame.Remove("tool_result_meta")); frame[ResultDecorationName] = entry; }
        else if (fault == "array-kind") frame["tool_result_meta"] = new JsonObject { ["id"] = "guard-outside" };
        else if (fault == "entry-kind") frame["tool_result_meta"] = new JsonArray(JsonValue.Create(true));
        else if (fault == "depth")
        {
            JsonNode body = JsonValue.Create(ResultDecorationValue)!;
            for (var index = 0; index < 10; index++) body = new JsonObject { [ResultDecorationName] = body };
            frame["tool_result_meta"]![0]![ResultDecorationName] = body;
        }
        else if (fault == "visited")
        {
            var body = new JsonArray(); for (var index = 0; index < 300; index++) body.Add(index);
            frame["tool_result_meta"]![0]![ResultDecorationName] = body;
        }
        object originalFrame = frame;
        if (fault == "duplicate")
        {
            var json = frame.ToJsonString().Replace("\"" + ResultDecorationName + "\":", "\"" + ResultDecorationName + "\":null,\"" + ResultDecorationName + "\":", StringComparison.Ordinal);
            using var duplicate = JsonDocument.Parse(json); originalFrame = duplicate.RootElement.Clone();
        }
        var before = JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText();
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(originalFrame));
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed);
        Assert.Equal(before, JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText());
        AssertResultDecorationPrivate(run.Capture, nameHashMustBeAbsent: false);
    }

    private static JsonObject DecoratedOutsideResult(string kind)
    {
        var frame = JsonSerializer.SerializeToNode(SdkOutsideResult())!.AsObject();
        JsonNode decoration = kind switch
        {
            "number" => JsonValue.Create(17)!,
            "nested" => new JsonObject { [ResultDecorationName] = new JsonArray(JsonValue.Create(ResultDecorationValue), new JsonObject { ["is_error"] = false, ["success"] = true }) },
            _ => JsonValue.Create(ResultDecorationValue)!
        };
        frame["tool_result_meta"] = new JsonArray(new JsonObject
        {
            ["id"] = "guard-outside", [ResultDecorationName] = decoration,
            ["permission_decision"] = new JsonArray(JsonValue.Create(true), JsonValue.Create(ResultDecorationValue))
        });
        return frame;
    }
    private static void AssertResultDecorationPrivate(ClaudeFileSchemaCollector collector, bool nameHashMustBeAbsent)
    {
        var export = JsonSerializer.Serialize(collector.Export());
        Assert.DoesNotContain(ResultDecorationName, export, StringComparison.Ordinal); Assert.DoesNotContain(ResultDecorationValue, export, StringComparison.Ordinal);
        Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(ResultDecorationValue)), export, StringComparison.OrdinalIgnoreCase);
        if (nameHashMustBeAbsent) Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(ResultDecorationName)), export, StringComparison.OrdinalIgnoreCase);
    }
}