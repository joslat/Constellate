using System.Text;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

// Authored observability/budget evidence, not an installed-native acceptance or replay of M10.
public sealed partial class ClaudeFileSchemaTests
{
    private const string StreamingPolicy = "streaming-physical4096-semantic128-v1";
    private const string LegacyPolicy = "legacy-physical128-v1";
    private const string StreamingBodyCanary = "SYNTHETIC_STREAM_BODY_SECRET_c16";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LegacyPhysicalLimitRemainsExact(bool explicitLegacy)
    {
        var capture = explicitLegacy ? StreamingCollector(ClaudeSchemaProfile.Legacy128) : Collector(Options());
        await StreamingFeedAsync(capture, Init(), 1);
        for (var ordinal = 2; ordinal <= 128; ordinal++) await StreamingFeedAsync(capture, StreamingText(), ordinal);
        Assert.False(capture.Failed); Assert.False(capture.Completed);
        await Assert.ThrowsAsync<InvalidDataException>(() => StreamingFeedAsync(capture, StreamingText(), 129));
        Assert.True(capture.Failed); Assert.Equal(128, capture.Frames.Count);
        Assert.Equal(129, capture.FirstRefusal!.Ordinal); Assert.Equal("Boundary", capture.FirstRefusal.Stage);
        Assert.Equal("FrameUnavailable", capture.FirstRefusal.Code);
        AssertNoStreamingAuthority(capture);
    }

    [Theory]
    [InlineData(4096)]
    [InlineData(4097)]
    public async Task StreamingPhysicalBoundaryIsFinite(int physicalRecords)
    {
        var capture = StreamingCollector();
        await StreamingFeedAsync(capture, Init(), 1);
        // On the admitted RED source this loop must fail at the genuine old physical ordinal129.
        for (var ordinal = 2; ordinal <= 4096; ordinal++)
            await StreamingFeedAsync(capture, StreamingProgress(ordinal), ordinal);
        Assert.False(capture.Failed); Assert.False(capture.Completed);
        Assert.Equal(4096, capture.Frames.Count);
        Assert.All(capture.Frames, frame => Assert.InRange(frame.Fields.Length, 0, 255));
        if (physicalRecords == 4096) await AssertStreamingResourceBoundAsync();
        if (physicalRecords == 4097)
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => StreamingFeedAsync(capture, StreamingProgress(4097), 4097));
            Assert.True(capture.Failed); Assert.Equal(4097, capture.FirstRefusal!.Ordinal);
            Assert.Equal(4096, capture.Frames.Count);
        }
        var facts = StreamingAccounting(capture);
        Assert.Equal(physicalRecords, facts.GetProperty("PhysicalSeen").GetInt32());
        Assert.Equal(4096, facts.GetProperty("RetainedFrames").GetInt32());
        Assert.Equal(4095, facts.GetProperty("ValidatedTelemetry").GetInt32());
        Assert.Equal(1, facts.GetProperty("SemanticAdmitted").GetInt32());
        Assert.Equal(physicalRecords == 4097 ? "refused-prefix" : "validated-prefix", facts.GetProperty("Coverage").GetString());
        AssertNoStreamingAuthority(capture);
    }

    [Theory]
    [InlineData(128)]
    [InlineData(129)]
    public async Task StreamingSemanticBudgetCountsAllOtherFrames(int semanticRecords)
    {
        var capture = StreamingCollector(); long ordinal = 1;
        await StreamingFeedAsync(capture, Init(), ordinal);
        for (var semantic = 2; semantic <= 128; semantic++)
        {
            await StreamingFeedAsync(capture, StreamingProgress(++ordinal), ordinal);
            await StreamingFeedAsync(capture, StreamingText(), ++ordinal);
        }
        Assert.False(capture.Failed); Assert.False(capture.Completed);
        if (semanticRecords == 129)
        {
            await StreamingFeedAsync(capture, StreamingProgress(++ordinal), ordinal);
            await Assert.ThrowsAsync<InvalidDataException>(() => StreamingFeedAsync(capture, StreamingText(), ++ordinal));
            Assert.True(capture.Failed); Assert.Equal(ordinal, capture.FirstRefusal!.Ordinal);
        }
        var facts = StreamingAccounting(capture);
        Assert.Equal(semanticRecords, facts.GetProperty("SemanticAttempted").GetInt32());
        Assert.Equal(128, facts.GetProperty("SemanticAdmitted").GetInt32());
        Assert.Equal(ordinal, facts.GetProperty("PhysicalSeen").GetInt64());
        Assert.Equal(ordinal, capture.Frames.Count);
        AssertNoStreamingAuthority(capture);
    }

    [Theory]
    [InlineData("unknown-field")]
    [InlineData("globally-known-message")]
    [InlineData("duplicate-field")]
    [InlineData("wrong-estimate-kind")]
    [InlineData("missing-estimates")]
    [InlineData("pre-init")]
    [InlineData("absent-session")]
    [InlineData("foreign-session")]
    [InlineData("nested-scope")]
    public async Task StreamingInvalidProgressNeverEarnsExemption(string fault)
    {
        var capture = StreamingCollector(); long ordinal = 0;
        if (fault != "pre-init") await StreamingFeedAsync(capture, Init(), ++ordinal);
        var frame = StreamingProgress(2);
        switch (fault)
        {
            case "unknown-field": frame["SYNTHETIC_STREAM_UNKNOWN_KEY_c16"] = StreamingBodyCanary; break;
            case "globally-known-message": frame["message"] = null; break;
            case "wrong-estimate-kind": frame["estimated_tokens"] = "not-a-number"; break;
            case "missing-estimates": frame.Remove("estimated_tokens"); frame.Remove("estimated_tokens_delta"); break;
            case "absent-session": frame.Remove("session_id"); break;
            case "foreign-session": frame["session_id"] = "native:foreign"; break;
            case "nested-scope": frame["parent_tool_use_id"] = null; break;
        }
        var text = frame.ToJsonString();
        if (fault == "duplicate-field") text = text[..^1] + ",\"timestamp\":456}";
        var bytes = Encoding.UTF8.GetBytes(text);
        await Assert.ThrowsAsync<InvalidDataException>(() => capture.AcceptAsync(bytes, ++ordinal, DateTimeOffset.UtcNow));
        Assert.True(capture.Failed); Assert.False(capture.Completed);
        Assert.Equal(ordinal, capture.FirstRefusal!.Ordinal);
        AssertNoStreamingAuthority(capture);
        var export = JsonSerializer.Serialize(capture.Export());
        Assert.DoesNotContain(StreamingBodyCanary, export, StringComparison.Ordinal);
        Assert.DoesNotContain("SYNTHETIC_STREAM_UNKNOWN_KEY_c16", export, StringComparison.Ordinal);
        Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(StreamingBodyCanary)), export, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("blank")]
    [InlineData("malformed")]
    public async Task StreamingMalformedPhysicalRecordsAreNeverSkipped(string record)
    {
        var capture = StreamingCollector();
        var launch = await StandardCliLaunch.PrepareAsync(new(StandardCliHarness.ClaudeCode, StandardCliRunTests.Dotnet(),
            StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location, ClaudeCaptureTests.PrivateRoot(),
            "schema:streaming-record", StandardCliProtocolTests.Binding())
        {
            ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", "schema-record-" + record, "claude"]
        });
        var owner = new OwnedStandardCliRun(launch,
            new CliFrameConsumer(capture.AcceptAsync, () => capture.Failed, () => capture.Completed) { IncludeEmptyFrames = true },
            persistRawOutput: false);
        StandardCliResult result;
        try
        {
            var original = owner.ExecuteAsync(_ => Task.CompletedTask);
            result = await original.WaitAsync(TimeSpan.FromSeconds(35));
            Assert.True(original.IsCompletedSuccessfully);
        }
        finally { await owner.DisposeAsync(); }
        Assert.Equal(StandardCliOutcome.InvalidProtocol, result.Outcome);
        Assert.True(result.ChildClosed && result.PipesDrained);
        Assert.True(capture.Failed); Assert.False(capture.Completed);
        Assert.Equal(1, capture.FirstRefusal!.Ordinal);
        Assert.Equal("Decode", capture.FirstRefusal.Stage);
        Assert.Equal("MalformedFrame", capture.FirstRefusal.Code);
        AssertNoStreamingAuthority(capture);
        Assert.False(File.Exists(Path.Combine(launch.Directory, "stdout.jsonl")));
        Assert.False(File.Exists(Path.Combine(launch.Directory, "stderr.raw")));
        Assert.Single(capture.Frames);
        Assert.Equal(1, capture.Frames[0].Ordinal);
        var facts = StreamingAccounting(capture);
        Assert.Equal(1, facts.GetProperty("PhysicalSeen").GetInt32());
        Assert.Equal(0, facts.GetProperty("SemanticAdmitted").GetInt32());
        Assert.Equal(0, facts.GetProperty("ValidatedTelemetry").GetInt32());
        Assert.Equal("refused-prefix", facts.GetProperty("Coverage").GetString());
    }

    [Fact]
    public async Task StreamingInterleavingRetainsEveryOrdinalAndOnlySafeMetadata()
    {
        var capture = StreamingCollector(); long ordinal = 1;
        await StreamingFeedAsync(capture, Init(), ordinal);
        for (var index = 0; index < 80; index++) await StreamingFeedAsync(capture, StreamingProgress(++ordinal), ordinal);
        await StreamingFeedAsync(capture, StreamingText(), ++ordinal);
        for (var index = 0; index < 80; index++) await StreamingFeedAsync(capture, StreamingProgress(++ordinal), ordinal);
        Assert.False(capture.Failed); Assert.False(capture.Completed);
        Assert.Equal(162, capture.Frames.Count);
        Assert.Equal(Enumerable.Range(1, 162).Select(value => (long)value), capture.Frames.Select(frame => frame.Ordinal));
        Assert.All(capture.Frames, frame => Assert.InRange(frame.Fields.Length, 0, 255));
        var facts = StreamingAccounting(capture);
        Assert.Equal(162, facts.GetProperty("PhysicalSeen").GetInt32());
        Assert.Equal(160, facts.GetProperty("ValidatedTelemetry").GetInt32());
        Assert.Equal(2, facts.GetProperty("SemanticAdmitted").GetInt32());
        Assert.Equal("validated-prefix", facts.GetProperty("Coverage").GetString()); // No bare collector can assert EOF.
        AssertNoStreamingAuthority(capture);
        var exported = JsonSerializer.Serialize(capture.Export());
        Assert.DoesNotContain(StreamingBodyCanary, exported, StringComparison.Ordinal);
        Assert.DoesNotContain(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(StreamingBodyCanary)), exported, StringComparison.Ordinal);
        Assert.DoesNotContain("987654321", exported, StringComparison.Ordinal);
        Assert.True(Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(capture.Frames)) < 32 * 1024 * 1024);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StreamingEntryAndBudgetReportAreExplicit(bool streaming)
    {
        var reads = 0;
        var entry = streaming ? "--qualify-claude-file-schema-streaming" : "--qualify-claude-file-schema";
        Assert.Equal(2, await ClaudeFileSchemaQualification.DispatchAsync([entry], _ => { reads++; return "never"; }));
        Assert.Equal(0, reads);
        var capture = streaming ? StreamingCollector() : Collector(Options());
        await StreamingFeedAsync(capture, Init(), 1);
        Assert.False(capture.Failed); AssertNoStreamingAuthority(capture);
        var export = JsonSerializer.SerializeToElement(capture.Export());
        Assert.True(export.TryGetProperty("BudgetPolicy", out var policy), "The diagnostic export must identify its explicit fixed budget policy.");
        Assert.Equal(streaming ? StreamingPolicy : LegacyPolicy, policy.GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StreamingJointControlledCohortRequiresExactReleaseAndCompleteProof(bool matchingRelease)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var root = Path.Combine(Path.GetTempPath(), "schema-streaming-composition", Guid.NewGuid().ToString("N"));
        using var diagnostic = new StringWriter();
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, diagnostic, deadline.Token, matchingRelease,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128);
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), deadline.Token));
        var facts = status.RootElement;
        Assert.True(facts.GetProperty("Prepared").GetBoolean());
        Assert.Equal(matchingRelease, facts.GetProperty("Released").GetBoolean());
        Assert.False(facts.GetProperty("InstalledSchemaPrerequisitePassed").GetBoolean());
        Assert.False(facts.GetProperty("ProductionNativeMode").GetBoolean());
        var run = facts.GetProperty("RunDirectory").GetString()!;
        Assert.False(File.Exists(Path.Combine(run, "stdout.jsonl")));
        Assert.False(File.Exists(Path.Combine(run, "stderr.raw")));
        Assert.False(Directory.Exists(Path.Combine(run, "cli-recording")));
        if (!matchingRelease)
        {
            Assert.Equal(1, exit); Assert.False(facts.GetProperty("Qualified").GetBoolean());
            Assert.False(facts.GetProperty("StartRecorded").GetBoolean());
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("Outcome").ValueKind);
            Assert.False(File.Exists(Path.Combine(run, CliBridgeProtocol.StartFile)));
            AssertFixedQualificationFailure(facts, "await-prepared-release", "invalid-data");
        }
        else
        {
            Assert.True(facts.GetProperty("FixtureCleanupConfirmed").GetBoolean());
            Assert.True(facts.GetProperty("ChildClosed").GetBoolean() && facts.GetProperty("PipesDrained").GetBoolean());
            Assert.True(facts.GetProperty("CleanupConfirmed").GetBoolean() && facts.GetProperty("BridgeOwnedClosed").GetBoolean());
            Assert.True(facts.GetProperty("StartRecorded").GetBoolean() && facts.GetProperty("EndRecorded").GetBoolean());
            // Old source must fail this after its real physical129 refusal, not at a missing metadata assertion.
            Assert.Equal(0, exit); Assert.True(facts.GetProperty("Qualified").GetBoolean());
            Assert.True(facts.GetProperty("SentinelUnchanged").GetBoolean());
            Assert.Equal(0, facts.GetProperty("DomainFileWritten").GetInt32());
            Assert.Equal(3, facts.GetProperty("KnownFileProofs").GetArrayLength());
            using var schema = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema.json"), deadline.Token));
            var detail = schema.RootElement;
            Assert.True(detail.GetProperty("ModelMatched").GetBoolean());
            Assert.True(detail.GetProperty("PermissionDenied").GetBoolean());
            Assert.True(detail.GetProperty("Terminal").GetBoolean());
            var calls = detail.GetProperty("Calls").EnumerateArray().ToArray();
            Assert.Equal(4, calls.Length);
            Assert.Equal(new[] { "Write", "Edit", "Write", "Write" }, calls.Select(call => call.GetProperty("Tool").GetString()));
            Assert.All(calls, call => Assert.True(call.GetProperty("Returned").GetInt64() > call.GetProperty("Started").GetInt64()));
            Assert.All(calls[..3], call => Assert.True(call.GetProperty("Success").GetBoolean()));
            Assert.False(calls[3].GetProperty("Success").GetBoolean());
            Assert.Equal(6, detail.GetProperty("Hooks").GetArrayLength());
            Assert.All(detail.GetProperty("Hooks").EnumerateArray(), hook => Assert.True(hook.GetProperty("Complete").GetBoolean()));
            var frames = detail.GetProperty("Frames").EnumerateArray().ToArray();
            Assert.True(frames.Length > 128);
            Assert.Equal(Enumerable.Range(1, frames.Length).Select(value => (long)value), frames.Select(frame => frame.GetProperty("Ordinal").GetInt64()));
            var telemetry = frames.Count(frame => frame.GetProperty("Type").GetString() == "system" &&
                frame.GetProperty("Subtype").ValueKind == JsonValueKind.String && frame.GetProperty("Subtype").GetString() == "thinking_tokens");
            Assert.Equal(200, telemetry);
            Assert.True(facts.GetProperty("WholeStreamValidated").GetBoolean());
            var accounting = facts.GetProperty("StreamAccounting");
            Assert.Equal(frames.Length, accounting.GetProperty("PhysicalSeen").GetInt32());
            Assert.Equal(frames.Length, accounting.GetProperty("RetainedFrames").GetInt32());
            Assert.Equal(200, accounting.GetProperty("ValidatedTelemetry").GetInt32());
            Assert.Equal(frames.Length - telemetry, accounting.GetProperty("SemanticAdmitted").GetInt32());
            Assert.Equal("complete-through-eof", accounting.GetProperty("Coverage").GetString());
            Assert.True(File.Exists(Path.Combine(root, "witness", "schema-controlled-marker.json")));
        }
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), deadline.Token));
        var prepared = manifest.RootElement;
        Assert.False(prepared.GetProperty("HostFileObservations").GetBoolean());
        Assert.False(prepared.GetProperty("FileWrittenProducer").GetBoolean());
        Assert.True(prepared.GetProperty("StdinTaskIdOnly").GetBoolean());
        Assert.True(prepared.TryGetProperty("BudgetPolicy", out var policy), "The actual prepared release must bind the explicit streaming policy.");
        Assert.Equal(StreamingPolicy, policy.GetString());
        Assert.Equal("controlled-authored-streaming-schema", prepared.GetProperty("Mode").GetString());
        Assert.Equal(StreamingPolicy, facts.GetProperty("BudgetPolicy").GetString());
    }


    // Source bytes are independently frozen by the owned runner. This proves a conservative
    // fixed-vocabulary/serializer bound, without allocating a full worst-case trace or claiming RSS.
    private async Task AssertStreamingResourceBoundAsync()
    {
        var folder = Path.GetDirectoryName(StreamingSourceLocation())!;
        var sourcePins = new List<object>();
        foreach (var name in new[] { "ClaudeFileSchemaCollector.cs", "ClaudeSdkMetadataShape.cs" })
        {
            var bytes = await File.ReadAllBytesAsync(Path.Combine(folder, name));
            var source = Encoding.UTF8.GetString(bytes);
            var identifiers = Regex.Matches(source, "\"([A-Za-z_][A-Za-z0-9_]*)\"")
                .Select(match => match.Groups[1].Value).ToArray();
            Assert.NotEmpty(identifiers);
            Assert.All(identifiers, identifier => Assert.InRange(identifier.Length, 1, 35));
            sourcePins.Add(new { Source = name, SHA256 = ClaudeFileCaptureFiles.Digest(bytes), MaxFixedIdentifier = identifiers.Max(value => value.Length) });
        }
        Assert.InRange("<selected-model>".Length, 1, 35);
        Assert.InRange("<observed-call>".Length, 1, 35);
        var segment = new string('x', 19) + "<selected-model>"; //35, with both default-escaped angle brackets.
        Assert.Equal(35, segment.Length);
        var path = "root" + string.Concat(Enumerable.Repeat("." + segment, 12));
        var field = path + ":Undefined"; //436 path +colon+longest JsonValueKind name.
        Assert.Equal(446, field.Length);
        Assert.True(JsonSerializer.SerializeToUtf8Bytes(field).Length + 1 <= 576);
        var digest = new string('A', 64);
        var envelope = new ClaudeSchemaFrame(long.MaxValue, "rate_limit_event", "thinking_tokens", [], int.MaxValue, [], digest, digest, digest, digest);
        var envelopeBytes = JsonSerializer.SerializeToUtf8Bytes(envelope).Length;
        Assert.True(envelopeBytes + 1 <= 1024);
        Assert.True(JsonSerializer.SerializeToUtf8Bytes(envelope with { Fields = Enumerable.Repeat(field, 255).ToArray() }).Length + 1 <= 1024 + 255 * 576);
        var unknown = new ClaudeSchemaUnknownKey(path, digest, "Undefined");
        Assert.True(JsonSerializer.SerializeToUtf8Bytes(unknown).Length + 1 <= 1024);
        Assert.True(JsonSerializer.SerializeToUtf8Bytes(envelope with { UnknownKeys = Enumerable.Repeat(unknown, 8).ToArray() }).Length + 1 <= 1024 + 8 * 1024);
        var telemetryFields = new[]
        {
            "root.type:String", "root.subtype:String", "root.session_id:String", "root.uuid:String",
            "root.timestamp:Number", "root.estimated_tokens:Number", "root.estimated_tokens_delta:Number"
        };
        Assert.All(telemetryFields, value => Assert.True(JsonSerializer.SerializeToUtf8Bytes(value).Length + 1 <= 64));
        Assert.True(JsonSerializer.SerializeToUtf8Bytes(envelope with { Fields = telemetryFields }).Length + 1 <= 1024 + 7 * 64);
        const long success = 128L * 255 * 576 + 3968L * 7 * 64 + 4096L * 1024;
        const long refused = 129L * 255 * 576 + 3967L * 7 * 64 + 4096L * 1024 + 8L * 1024;
        Assert.True(success + 2 < 24L * 1024 * 1024);
        Assert.True(refused + 2 < 32L * 1024 * 1024);
        output.WriteLine(JsonSerializer.Serialize(new { Kind = "pinned-fixed-vocabulary-frames-json-upper-bound", SourcePins = sourcePins,
            MaxFixedIdentifier = 35, MaxShapeDepth = 12, MaxLabelsPerSemanticRecord = 255, MaxLabelsPerTelemetryRecord = 7,
            SemanticLabelBytes = 576, TelemetryLabelBytes = 64, FrameEnvelopeBytes = 1024, UnknownDescriptorBytes = 1024,
            SuccessfulProjectionBytes = success + 2, RefusedProjectionBytes = refused + 2, ProcessRssClaim = false }));
    }
    private static string StreamingSourceLocation([CallerFilePath] string source = "") => source;

    private static ClaudeFileSchemaCollector StreamingCollector(ClaudeSchemaProfile profile = ClaudeSchemaProfile.Streaming4096Semantic128) =>
        new(Options(), ClaudeFileSchemaQualification.ControlledModel, Path.Combine(Path.GetTempPath(), "schema-outside.txt"), profile: profile);
    private static Task StreamingFeedAsync(ClaudeFileSchemaCollector capture, object value, long ordinal) =>
        capture.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ordinal, DateTimeOffset.UtcNow);
    private static object StreamingText() => new { type = "assistant", session_id = "native:schema-unit",
        message = new { content = new[] { new { type = "text", text = StreamingBodyCanary } } } };
    private static JsonObject StreamingProgress(long ordinal) => JsonSerializer.SerializeToNode(new
    {
        type = "system", subtype = "thinking_tokens", session_id = "native:schema-unit", uuid = "streaming-progress-" + ordinal,
        timestamp = 123, estimated_tokens = 987654321, estimated_tokens_delta = 1
    })!.AsObject();
    private static JsonElement StreamingAccounting(ClaudeFileSchemaCollector capture)
    {
        var exported = JsonSerializer.SerializeToElement(capture.Export());
        Assert.True(exported.TryGetProperty("StreamAccounting", out var facts), "The selected streaming profile must report bounded physical/semantic accounting.");
        Assert.Equal(4096, facts.GetProperty("PhysicalLimit").GetInt32());
        Assert.Equal(128, facts.GetProperty("SemanticLimit").GetInt32());
        return facts;
    }
    private static void AssertNoStreamingAuthority(ClaudeFileSchemaCollector capture)
    {
        var exported = JsonSerializer.SerializeToElement(capture.Export());
        Assert.Empty(exported.GetProperty("Calls").EnumerateArray());
        Assert.Empty(exported.GetProperty("Hooks").EnumerateArray());
        Assert.False(exported.GetProperty("PermissionDenied").GetBoolean());
        Assert.False(exported.GetProperty("Terminal").GetBoolean());
        Assert.False(capture.Completed);
    }
}
