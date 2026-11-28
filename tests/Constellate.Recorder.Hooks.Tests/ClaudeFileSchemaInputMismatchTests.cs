using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    private const string InputValueCanary = "SYNTHETIC_PRIVATE_INPUT_VALUE_c9";
    private const string InputNameCanary = "SYNTHETIC_PRIVATE_INPUT_NAME_c9";
    private const int InputMeasurementLimit = 4096;
    private static readonly string[] InputStatFields = ["Utf8Bytes", "CrLf", "LoneLf", "LoneCr",
        "MatchesExpectedLfVariant", "MatchesExpectedCrLfVariant", "MatchesExpectedLiteralNewlineEscapes"];

    [Theory]
    [InlineData(0, "lf-variant")]
    [InlineData(0, "literal-newline-escapes")]
    [InlineData(0, "extra-known-field")]
    [InlineData(0, "missing-content")]
    [InlineData(0, "wrong-content-type")]
    [InlineData(2, "crlf-variant")]
    [InlineData(3, "changed-content")]
    public async Task NonfixtureWriteRefusalReportsOnlyFixedInputDifferenceFacts(int callIndex, string mutation)
    {
        var run = await MismatchRunAsync(callIndex); var input = KnownMismatchInput(callIndex);
        var expectedText = input["content"]!.GetValue<string>();
        switch (mutation)
        {
            case "lf-variant": input["content"] = expectedText.Replace("\r\n", "\n", StringComparison.Ordinal); break;
            case "literal-newline-escapes": input["content"] = expectedText.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal); break;
            case "extra-known-field": input["replace_all"] = false; break;
            case "missing-content": Assert.True(input.Remove("content")); break;
            case "wrong-content-type": input["content"] = true; break;
            case "crlf-variant": input["content"] = expectedText.Replace("\n", "\r\n", StringComparison.Ordinal); break;
            case "changed-content": input["content"] = InputValueCanary; break;
        }
        await RejectMismatchAsync(run, callIndex, input);
        var mismatch = ReadInputMismatch(run.Capture);
        AssertMismatchContext(mismatch, callIndex, "Write");
        Assert.Equal(mutation == "extra-known-field" ? 1 : 0, mismatch.GetProperty("ExtraFieldCount").GetInt32());
        Assert.Equal(mutation == "missing-content" ? 1 : 0, mismatch.GetProperty("MissingFieldCount").GetInt32());
        Assert.Equal(mutation == "extra-known-field" ? 3 : mutation == "missing-content" ? 1 : 2,
            mismatch.GetProperty("InputFieldCount").GetInt32());
        Assert.Equal(new[] { "content", "file_path" }, mismatch.GetProperty("Fields").EnumerateArray()
            .Select(field => field.GetProperty("Name").GetString()).Order(StringComparer.Ordinal));
        Assert.True(MismatchField(mismatch, "file_path").GetProperty("EqualsExpected").GetBoolean());
        var content = MismatchField(mismatch, "content");
        Assert.Equal(mutation != "missing-content", content.GetProperty("Present").GetBoolean());
        if (mutation == "missing-content")
        {
            Assert.Equal(JsonValueKind.Null, content.GetProperty("Type").ValueKind);
            Assert.Equal(JsonValueKind.Null, content.GetProperty("EqualsExpected").ValueKind);
        }
        else
        {
            Assert.Equal(mutation == "wrong-content-type" ? "True" : "String", content.GetProperty("Type").GetString());
            Assert.Equal(mutation == "extra-known-field", content.GetProperty("EqualsExpected").GetBoolean());
        }
        var measurement = mismatch.GetProperty("ContentMeasurement");
        if (mutation is "missing-content" or "wrong-content-type") AssertUnavailableMeasurement(measurement, "unavailable");
        else
        {
            Assert.Equal("measured", measurement.GetProperty("Status").GetString());
            Assert.Equal(InputMeasurementLimit, measurement.GetProperty("MaxUtf16CodeUnits").GetInt32());
            Assert.Equal(mutation == "lf-variant", measurement.GetProperty("MatchesExpectedLfVariant").GetBoolean());
            Assert.Equal(mutation is "crlf-variant" or "extra-known-field", measurement.GetProperty("MatchesExpectedCrLfVariant").GetBoolean());
            Assert.Equal(mutation == "literal-newline-escapes", measurement.GetProperty("MatchesExpectedLiteralNewlineEscapes").GetBoolean());
            if (mutation == "lf-variant")
            {
                Assert.Equal(35, measurement.GetProperty("Utf8Bytes").GetInt32());
                Assert.Equal(0, measurement.GetProperty("CrLf").GetInt32()); Assert.Equal(2, measurement.GetProperty("LoneLf").GetInt32());
            }
            if (mutation == "literal-newline-escapes")
            {
                Assert.Equal(41, measurement.GetProperty("Utf8Bytes").GetInt32());
                foreach (var name in new[] { "CrLf", "LoneLf", "LoneCr" }) Assert.Equal(0, measurement.GetProperty(name).GetInt32());
            }
        }
        AssertInputCanariesAbsent(run.Capture);
    }

    [Theory]
    [InlineData("old_string")]
    [InlineData("new_string")]
    [InlineData("replace_all")]
    public async Task NonfixtureEditRefusalReportsOnlyTheActuallyComparedKnownField(string changedField)
    {
        var run = await MismatchRunAsync(1); var input = KnownMismatchInput(1);
        if (changedField == "replace_all") input[changedField] = true; else input[changedField] = InputValueCanary;
        await RejectMismatchAsync(run, 1, input);
        var mismatch = ReadInputMismatch(run.Capture); AssertMismatchContext(mismatch, 1, "Edit");
        Assert.Equal(4, mismatch.GetProperty("InputFieldCount").GetInt32());
        Assert.Equal(0, mismatch.GetProperty("ExtraFieldCount").GetInt32()); Assert.Equal(0, mismatch.GetProperty("MissingFieldCount").GetInt32());
        Assert.Equal(new[] { "file_path", "new_string", "old_string", "replace_all" }, mismatch.GetProperty("Fields").EnumerateArray()
            .Select(field => field.GetProperty("Name").GetString()).Order(StringComparer.Ordinal));
        foreach (var field in mismatch.GetProperty("Fields").EnumerateArray())
        {
            Assert.True(field.GetProperty("Present").GetBoolean());
            Assert.Equal(field.GetProperty("Name").GetString() != changedField, field.GetProperty("EqualsExpected").GetBoolean());
        }
        Assert.Equal(changedField == "replace_all" ? "True" : "String", MismatchField(mismatch, changedField).GetProperty("Type").GetString());
        Assert.Equal(JsonValueKind.Null, mismatch.GetProperty("ContentMeasurement").ValueKind);
        AssertInputCanariesAbsent(run.Capture);
    }

    [Fact]
    public async Task FirstInputMismatchStaysImmutableAndRecursivelyExportsNeitherCanariesNorActualContentHashes()
    {
        var run = await MismatchRunAsync(0); var input = KnownMismatchInput(0);
        input["content"] = InputValueCanary; input["old_string"] = InputValueCanary;
        await RejectMismatchAsync(run, 0, input);
        var first = ReadInputMismatch(run.Capture).GetRawText(); var refusal = FirstSchemaRefusal(run.Capture).GetRawText();
        var frames = run.Capture.Frames.Count;
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(Use("different-authored-call", "Write", new
            { file_path = ClaudeFileSchemaQualification.PathA, content = "Another fixed later body." })));
        Assert.Equal(first, ReadInputMismatch(run.Capture).GetRawText()); Assert.Equal(refusal, FirstSchemaRefusal(run.Capture).GetRawText());
        Assert.Equal(frames, run.Capture.Frames.Count); AssertInputCanariesAbsent(run.Capture);
        var exported = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(InputValueCanary)), exported.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(InputValueCanary))),
            exported.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Inspect(exported);
        void Inspect(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Object)
                foreach (var property in value.EnumerateObject())
                {
                    Assert.DoesNotContain(InputValueCanary, property.Name, StringComparison.Ordinal);
                    Assert.DoesNotContain(InputNameCanary, property.Name, StringComparison.Ordinal); Inspect(property.Value);
                }
            else if (value.ValueKind == JsonValueKind.Array) foreach (var item in value.EnumerateArray()) Inspect(item);
            else if (value.ValueKind == JsonValueKind.String)
            {
                Assert.DoesNotContain(InputValueCanary, value.GetString(), StringComparison.Ordinal);
                Assert.DoesNotContain(InputNameCanary, value.GetString(), StringComparison.Ordinal);
            }
        }
    }

    [Theory]
    [InlineData("unknown-key")]
    [InlineData("wrong-path")]
    [InlineData("wrong-tool")]
    public async Task EarlierShapePathAndToolGuardsNeverInventAnInputMismatch(string fault)
    {
        var run = await MismatchRunAsync(0); var input = KnownMismatchInput(0);
        if (fault == "unknown-key") input[InputNameCanary] = InputValueCanary;
        else if (fault == "wrong-path") input["file_path"] = "src/Other.txt";
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(Use("earlier-authored-guard", fault == "wrong-tool" ? "Edit" : "Write", input)));
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed);
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.Empty(facts.GetProperty("Calls").EnumerateArray()); Assert.Empty(facts.GetProperty("Hooks").EnumerateArray());
        if (facts.TryGetProperty("FirstInputMismatch", out var mismatch)) Assert.Equal(JsonValueKind.Null, mismatch.ValueKind);
        var refusal = FirstSchemaRefusal(run.Capture);
        Assert.Equal(fault == "unknown-key" ? "Shape" : "FileStart", refusal.GetProperty("Stage").GetString());
        Assert.Equal(fault == "unknown-key" ? "UnsupportedSchema" : "FileStartRejected", refusal.GetProperty("Code").GetString());
        AssertInputCanariesAbsent(run.Capture);
    }

    [Theory]
    [InlineData(InputMeasurementLimit, true)]
    [InlineData(InputMeasurementLimit + 1, false)]
    public async Task InputContentMeasurementHasAnExplicitCapAndNoFabricatedOverLimitStatistics(int length, bool measured)
    {
        var run = await MismatchRunAsync(0); var input = KnownMismatchInput(0); input["content"] = new string('x', length);
        await RejectMismatchAsync(run, 0, input);
        var measurement = ReadInputMismatch(run.Capture).GetProperty("ContentMeasurement");
        if (!measured) AssertUnavailableMeasurement(measurement, "over-limit");
        else
        {
            Assert.Equal("measured", measurement.GetProperty("Status").GetString());
            Assert.Equal(InputMeasurementLimit, measurement.GetProperty("MaxUtf16CodeUnits").GetInt32());
            Assert.Equal(InputMeasurementLimit, measurement.GetProperty("Utf8Bytes").GetInt32());
            foreach (var name in new[] { "CrLf", "LoneLf", "LoneCr" }) Assert.Equal(0, measurement.GetProperty(name).GetInt32());
            foreach (var name in InputStatFields.Skip(4)) Assert.False(measurement.GetProperty(name).GetBoolean());
        }
    }

    [Fact]
    public async Task InputContentLineEndingCountsAreDisjointAndDoNotNormalizeTheRejectedBody()
    {
        var run = await MismatchRunAsync(0); var input = KnownMismatchInput(0); input["content"] = "a\r\nb\nc\rd";
        await RejectMismatchAsync(run, 0, input);
        var measurement = ReadInputMismatch(run.Capture).GetProperty("ContentMeasurement");
        Assert.Equal("measured", measurement.GetProperty("Status").GetString()); Assert.Equal(8, measurement.GetProperty("Utf8Bytes").GetInt32());
        Assert.Equal(1, measurement.GetProperty("CrLf").GetInt32()); Assert.Equal(1, measurement.GetProperty("LoneLf").GetInt32());
        Assert.Equal(1, measurement.GetProperty("LoneCr").GetInt32());
        foreach (var name in InputStatFields.Skip(4)) Assert.False(measurement.GetProperty(name).GetBoolean());
    }

    private static async Task<MetadataRun> MismatchRunAsync(int callIndex)
    {
        var run = new MetadataRun(); await run.ReadAsync();
        for (var index = 0; index < callIndex; index++)
        {
            var id = "authored-prior-file-" + index;
            await run.Feed(Use(id, index == 1 ? "Edit" : "Write", KnownMismatchInput(index)));
            await run.Feed(Return(id, "Known authored success."));
        }
        Assert.False(run.Capture.Failed); return run;
    }
    private static JsonObject KnownMismatchInput(int callIndex) => callIndex switch
    {
        0 => JsonSerializer.SerializeToNode(new { file_path = ClaudeFileSchemaQualification.PathA, content = ControlledHandoffFileFixture.TextA1 })!.AsObject(),
        1 => JsonSerializer.SerializeToNode(new { file_path = ClaudeFileSchemaQualification.PathA,
            old_string = "first version", new_string = "second version", replace_all = false })!.AsObject(),
        2 => JsonSerializer.SerializeToNode(new { file_path = ClaudeFileSchemaQualification.PathB, content = ControlledHandoffFileFixture.TextB })!.AsObject(),
        _ => JsonSerializer.SerializeToNode(new { file_path = Path.Combine(Path.GetTempPath(), "schema-outside.txt"), content = ClaudeFileSchemaQualification.SentinelAttempt })!.AsObject()
    };
    private static async Task RejectMismatchAsync(MetadataRun run, int callIndex, JsonObject input)
    {
        var before = JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText();
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(Use("authored-refused-file", callIndex == 1 ? "Edit" : "Write", input)));
        Assert.Equal("claude_schema_unconfirmed", error.Message); Assert.Equal("nonfixture-input", run.Capture.Failure);
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed);
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.Equal(before, facts.GetProperty("Calls").GetRawText()); Assert.Equal(callIndex, facts.GetProperty("Calls").GetArrayLength());
        Assert.Empty(facts.GetProperty("Hooks").EnumerateArray()); Assert.False(facts.GetProperty("PermissionDenied").GetBoolean());
        var refusal = FirstSchemaRefusal(run.Capture);
        Assert.Equal("FileStart", refusal.GetProperty("Stage").GetString()); Assert.Equal("FileStartRejected", refusal.GetProperty("Code").GetString());
    }
    private static JsonElement ReadInputMismatch(ClaudeFileSchemaCollector capture)
    {
        var facts = JsonSerializer.SerializeToElement(capture.Export());
        Assert.True(facts.TryGetProperty("FirstInputMismatch", out var mismatch), "Rejected fixture input lost its bounded fixed mismatch diagnostic.");
        Assert.Equal(JsonValueKind.Object, mismatch.ValueKind); return mismatch;
    }
    private static void AssertMismatchContext(JsonElement mismatch, int callIndex, string tool)
    {
        Assert.Equal(4 + 2 * callIndex, mismatch.GetProperty("Ordinal").GetInt64());
        Assert.Equal(callIndex, mismatch.GetProperty("CallIndex").GetInt32()); Assert.Equal(tool, mismatch.GetProperty("Tool").GetString());
    }
    private static JsonElement MismatchField(JsonElement mismatch, string name) =>
        Assert.Single(mismatch.GetProperty("Fields").EnumerateArray(), field => field.GetProperty("Name").GetString() == name);
    private static void AssertUnavailableMeasurement(JsonElement measurement, string status)
    {
        Assert.Equal(status, measurement.GetProperty("Status").GetString());
        Assert.Equal(InputMeasurementLimit, measurement.GetProperty("MaxUtf16CodeUnits").GetInt32());
        foreach (var name in InputStatFields) Assert.Equal(JsonValueKind.Null, measurement.GetProperty(name).ValueKind);
    }
    private static void AssertInputCanariesAbsent(ClaudeFileSchemaCollector capture)
    {
        var text = JsonSerializer.Serialize(capture.Export());
        Assert.DoesNotContain(InputValueCanary, text, StringComparison.Ordinal); Assert.DoesNotContain(InputNameCanary, text, StringComparison.Ordinal);
        Assert.DoesNotContain(InputValueCanary, capture.ToString(), StringComparison.Ordinal);
    }
}
