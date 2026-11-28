using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    private const int TaskDifferenceLimit = 512;
    private const string TaskValueCanary = "SYNTHETIC_PRIVATE_TASK_VALUE_c9";
    private static readonly string[] TaskDifferenceMetrics = ["ActualUtf16Length", "ExpectedUtf16Length",
        "CommonPrefixUtf16Length", "CommonSuffixAfterPrefixUtf16Length"];

    [Theory]
    [InlineData("leading-deletion", 4, 0, 4)]
    [InlineData("trailing-lf", 12, 11, 0)]
    [InlineData("middle-change", 11, 7, 3)]
    [InlineData("repeated-id", 22, 11, 0)]
    [InlineData("astral-suffix", 13, 11, 0)]
    public async Task TaskMismatchReportsOnlyExactDisjointUtf16Geometry(string scenario, int actualLength, int prefix, int suffix)
    {
        var options = Options(); Assert.Equal("schema:task", options.TaskId);
        var actual = scenario switch
        {
            "leading-deletion" => "task",
            "trailing-lf" => options.TaskId + "\n",
            "middle-change" => "schema:Xask",
            "repeated-id" => options.TaskId + options.TaskId,
            _ => options.TaskId + "\U0001F31F"
        };
        var capture = Collector(options);
        await RejectTaskMismatchAsync(capture, actual);
        var difference = ReadTaskDifference(FirstSchemaRefusal(capture));
        AssertMeasuredTaskDifference(difference, actualLength, 11, prefix, suffix);
        AssertTaskValueAbsent(JsonSerializer.SerializeToElement(capture.Export()), actual);
    }

    [Theory]
    [InlineData(TaskDifferenceLimit, true)]
    [InlineData(TaskDifferenceLimit + 1, false)]
    public async Task TaskDifferenceCapsBothInputsAndNeverPublishesPartialOverLimitMetrics(int length, bool measured)
    {
        // Standalone guard/diagnostic boundary stress, not a claim that an oversized owner ID
        // passes launch validation. Reverse each pair to exercise the cap on BOTH operands.
        var expected = new string('x', TaskDifferenceLimit);
        var actual = new string('x', length - 1) + "y";
        foreach (var pair in new[] { (Actual: actual, Expected: expected), (Actual: expected, Expected: actual) })
        {
            var capture = Collector(TaskDifferenceOptions(pair.Expected));
            await RejectTaskMismatchAsync(capture, pair.Actual);
            var difference = ReadTaskDifference(FirstSchemaRefusal(capture));
            if (measured) AssertMeasuredTaskDifference(difference, 512, 512, 511, 0);
            else
            {
                Assert.Equal("over-limit", difference.GetProperty("Status").GetString());
                Assert.Equal(TaskDifferenceLimit, difference.GetProperty("MaxUtf16CodeUnits").GetInt32());
                foreach (var field in TaskDifferenceMetrics) Assert.Equal(JsonValueKind.Null, difference.GetProperty(field).ValueKind);
                AssertTaskDifferenceMembers(difference);
            }
        }
    }

    [Fact]
    public async Task EmptyTaskRemainsRejectedAndReportsZeroMeasuredCodeUnits()
    {
        var capture = Collector(Options()); await RejectTaskMismatchAsync(capture, "");
        AssertMeasuredTaskDifference(ReadTaskDifference(FirstSchemaRefusal(capture)), 0, 11, 0, 0);
    }

    [Fact]
    public async Task OriginalProtocolAndCollectorFreezeTheSameFirstNumericDetailWithoutTaskValuesOrHashes()
    {
        var options = Options(); var protocol = new ClaudeHandoffProtocol(options); var capture = Collector(options);
        var initial = JsonSerializer.SerializeToUtf8Bytes(Init());
        await protocol.AcceptAsync(initial, 1, DateTimeOffset.UtcNow); await capture.AcceptAsync(initial, 1, DateTimeOffset.UtcNow);
        var rejected = TaskDifferenceFrame(new JsonObject { ["task"] = TaskValueCanary });
        var protocolError = await Assert.ThrowsAsync<InvalidDataException>(() => protocol.AcceptAsync(rejected, 2, DateTimeOffset.UtcNow));
        var collectorError = await Assert.ThrowsAsync<InvalidDataException>(() => capture.AcceptAsync(rejected, 2, DateTimeOffset.UtcNow));
        Assert.Equal("claude_handoff_protocol_unconfirmed", protocolError.Message); Assert.True(protocol.Failed);
        Assert.Null(protocol.Observation); Assert.Null(protocol.ReadsObservation); Assert.False(protocol.Complete);
        Assert.Equal("claude_schema_unconfirmed", collectorError.Message); AssertRejectedTaskFacts(capture);
        var firstProtocol = JsonSerializer.SerializeToElement(protocol.FirstRefusal);
        Assert.Equal("TaskMismatch", firstProtocol.GetProperty("Code").GetString()); Assert.False(firstProtocol.GetProperty("TaskMatches").GetBoolean());
        var firstCollector = FirstSchemaRefusal(capture);
        Assert.Equal(ReadTaskDifference(firstProtocol).GetRawText(), ReadTaskDifference(firstCollector).GetRawText());
        AssertTaskValueAbsent(firstProtocol, TaskValueCanary); AssertTaskValueAbsent(firstCollector, TaskValueCanary);
        AssertTaskValueAbsent(JsonSerializer.SerializeToElement(capture.Export()), options.TaskId);
        var malformed = Encoding.UTF8.GetBytes("{invalid");
        await Assert.ThrowsAsync<InvalidDataException>(() => protocol.AcceptAsync(malformed, 3, DateTimeOffset.UtcNow));
        await Assert.ThrowsAsync<InvalidDataException>(() => capture.AcceptAsync(malformed, 3, DateTimeOffset.UtcNow));
        Assert.Equal(firstProtocol.GetRawText(), JsonSerializer.SerializeToElement(protocol.FirstRefusal).GetRawText());
        Assert.Equal(firstCollector.GetRawText(), FirstSchemaRefusal(capture).GetRawText());
        Assert.Equal(2, capture.Frames.Count); AssertTaskValueAbsent(JsonSerializer.SerializeToElement(capture.Export()), TaskValueCanary);
    }

    [Theory]
    [InlineData("exact-task")]
    [InlineData("wrong-shape")]
    [InlineData("duplicate-call")]
    [InlineData("wrong-type")]
    public async Task ExactTasksAndEarlierGuardsNeverInventTaskDifferenceMetadata(string scenario)
    {
        var options = Options(); var capture = Collector(options);
        await capture.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(Init()), 1, DateTimeOffset.UtcNow);
        var input = new JsonObject { ["task"] = options.TaskId }; long ordinal = 2;
        if (scenario == "duplicate-call")
        {
            await capture.AcceptAsync(TaskDifferenceFrame(input), ordinal++, DateTimeOffset.UtcNow);
            input["task"] = TaskValueCanary;
        }
        else if (scenario == "wrong-shape") input["key"] = TaskValueCanary;
        else if (scenario == "wrong-type") input["task"] = 17;
        var bytes = TaskDifferenceFrame(input);
        if (scenario == "exact-task")
        {
            await capture.AcceptAsync(bytes, ordinal, DateTimeOffset.UtcNow);
            Assert.False(capture.Failed); Assert.False(capture.Completed);
            Assert.Equal(JsonValueKind.Null, JsonSerializer.SerializeToElement(capture.Export()).GetProperty("FirstRefusal").ValueKind);
        }
        else
        {
            var error = await Assert.ThrowsAsync<InvalidDataException>(() => capture.AcceptAsync(bytes, ordinal, DateTimeOffset.UtcNow));
            Assert.Equal("claude_schema_unconfirmed", error.Message); Assert.True(capture.Failed); Assert.False(capture.Completed);
            var refusal = FirstSchemaRefusal(capture);
            Assert.Equal("ReadProtocol", refusal.GetProperty("Stage").GetString());
            Assert.Equal(scenario == "wrong-shape" ? "TaskShapeMismatch" : scenario == "duplicate-call" ? "DuplicateCall" : "ProtocolViolation",
                refusal.GetProperty("Code").GetString());
            Assert.Equal(JsonValueKind.Null, refusal.GetProperty("TaskMatches").ValueKind);
            // Baseline remains compileable; these are genuine existing-guard controls, not
            // missing-property REDs. Non-task refusals must keep optional numeric detail null.
            if (refusal.TryGetProperty("TaskDifference", out var difference)) Assert.Equal(JsonValueKind.Null, difference.ValueKind);
        }
        var exported = JsonSerializer.SerializeToElement(capture.Export());
        Assert.Empty(exported.GetProperty("Calls").EnumerateArray()); Assert.Empty(exported.GetProperty("Hooks").EnumerateArray());
        AssertTaskValueAbsent(exported, TaskValueCanary);
    }

    private static byte[] TaskDifferenceFrame(JsonObject input) =>
        JsonSerializer.SerializeToUtf8Bytes(Use("task-difference-authored-call", "mcp__constellate__read_handover", input));
    private static async Task RejectTaskMismatchAsync(ClaudeFileSchemaCollector capture, string actual)
    {
        await capture.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(Init()), 1, DateTimeOffset.UtcNow);
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => capture.AcceptAsync(
            TaskDifferenceFrame(new JsonObject { ["task"] = actual }), 2, DateTimeOffset.UtcNow));
        Assert.Equal("claude_schema_unconfirmed", error.Message); AssertRejectedTaskFacts(capture);
    }
    private static void AssertRejectedTaskFacts(ClaudeFileSchemaCollector capture)
    {
        Assert.True(capture.Failed); Assert.False(capture.Completed); Assert.Equal("schema-unconfirmed", capture.Failure);
        var export = JsonSerializer.SerializeToElement(capture.Export());
        Assert.Empty(export.GetProperty("Calls").EnumerateArray()); Assert.Empty(export.GetProperty("Hooks").EnumerateArray());
        Assert.False(export.GetProperty("PermissionDenied").GetBoolean()); Assert.Equal(JsonValueKind.Null, export.GetProperty("FirstInputMismatch").ValueKind);
        var refusal = FirstSchemaRefusal(capture);
        Assert.Equal(2, refusal.GetProperty("Ordinal").GetInt64()); Assert.Equal("ReadProtocol", refusal.GetProperty("Stage").GetString());
        Assert.Equal("TaskMismatch", refusal.GetProperty("Code").GetString()); Assert.Equal("ReadHandover", refusal.GetProperty("ToolCategory").GetString());
        Assert.False(refusal.GetProperty("TaskMatches").GetBoolean()); Assert.Equal(2, capture.Frames.Count);
    }
    private static JsonElement ReadTaskDifference(JsonElement refusal)
    {
        Assert.True(refusal.TryGetProperty("TaskDifference", out var difference), "TaskMismatch lost its bounded numeric difference detail.");
        Assert.Equal(JsonValueKind.Object, difference.ValueKind); return difference;
    }
    private static void AssertMeasuredTaskDifference(JsonElement difference, int actual, int expected, int prefix, int suffix)
    {
        Assert.Equal("measured", difference.GetProperty("Status").GetString());
        Assert.Equal(TaskDifferenceLimit, difference.GetProperty("MaxUtf16CodeUnits").GetInt32());
        Assert.Equal(actual, difference.GetProperty("ActualUtf16Length").GetInt32());
        Assert.Equal(expected, difference.GetProperty("ExpectedUtf16Length").GetInt32());
        Assert.Equal(prefix, difference.GetProperty("CommonPrefixUtf16Length").GetInt32());
        Assert.Equal(suffix, difference.GetProperty("CommonSuffixAfterPrefixUtf16Length").GetInt32());
        Assert.True(prefix + suffix <= Math.Min(actual, expected)); AssertTaskDifferenceMembers(difference);
    }
    private static void AssertTaskDifferenceMembers(JsonElement difference) =>
        Assert.Equal(new[] { "ActualUtf16Length", "CommonPrefixUtf16Length", "CommonSuffixAfterPrefixUtf16Length", "ExpectedUtf16Length", "MaxUtf16CodeUnits", "Status" },
            difference.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
    private static void AssertTaskValueAbsent(JsonElement export, string value)
    {
        var text = export.GetRawText();
        if (value.Length != 0) Assert.DoesNotContain(JsonSerializer.Serialize(value), text, StringComparison.Ordinal);
        Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(value)), text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(value))), text, StringComparison.OrdinalIgnoreCase);
        Inspect(export);
        void Inspect(JsonElement item)
        {
            if (item.ValueKind == JsonValueKind.Object)
                foreach (var property in item.EnumerateObject())
                {
                    Assert.DoesNotContain(TaskValueCanary, property.Name, StringComparison.Ordinal); Inspect(property.Value);
                }
            else if (item.ValueKind == JsonValueKind.Array) foreach (var child in item.EnumerateArray()) Inspect(child);
            else if (item.ValueKind == JsonValueKind.String) Assert.DoesNotContain(TaskValueCanary, item.GetString(), StringComparison.Ordinal);
        }
    }
    private static ClaudeHandoffOptions TaskDifferenceOptions(string expectedTask)
    {
        var source = Options(); var launch = source.Launch;
        return new(launch.Executable, launch.Dotnet, launch.BridgeAssembly, launch.PrivateParent, source.Checkout,
            expectedTask, source.Binding, source.Handoff, source.ObserveStarted, source.ObserveEnded, source.ReadCanonical, source.ReadIssuedPacket)
        { AllowFileTools = source.AllowFileTools, Timeout = source.Timeout, CaptureByteLimit = source.CaptureByteLimit };
    }
}
