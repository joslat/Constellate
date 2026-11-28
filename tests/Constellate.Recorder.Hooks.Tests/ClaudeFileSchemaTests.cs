using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("unknown-key")]
    [InlineData("opaque-value")]
    [InlineData("wrong-model")]
    [InlineData("provider-error")]
    [InlineData("unknown-discriminator")]
    public async Task ExportNeverRetainsUnknownNamesOpaqueValuesWrongModelsOrProviderErrorText(string mutation)
    {
        const string marker = "SYNTHETIC_PRIVATE_SCHEMA_MARKER_c9";
        var options = Options(); var collector = Collector(options);
        var frame = JsonNode.Parse(JsonSerializer.Serialize(Init()))!.AsObject();
        switch (mutation)
        {
            case "unknown-key": frame[marker] = marker; break;
            case "opaque-value": frame["apiKeySource"] = marker; break;
            case "wrong-model": frame["model"] = marker; break;
            case "provider-error": frame["type"] = "result"; frame["subtype"] = "error_during_execution"; frame["result"] = marker; frame["is_error"] = true; break;
            case "unknown-discriminator": frame["type"] = marker; break;
        }
        var operation = collector.AcceptAsync(Encoding.UTF8.GetBytes(frame.ToJsonString()), 1, DateTimeOffset.UtcNow);
        if (mutation == "opaque-value") { await operation; Assert.False(collector.Failed); }
        else { await Assert.ThrowsAsync<InvalidDataException>(() => operation); Assert.True(collector.Failed); }
        var export = JsonSerializer.Serialize(collector.Export());
        Assert.DoesNotContain(marker, export, StringComparison.Ordinal);
        Assert.DoesNotContain(marker, collector.ToString(), StringComparison.Ordinal);
        Assert.Single(collector.Frames);
        if (mutation == "unknown-key")
        {
            var shape = Assert.Single(collector.Frames);
            Assert.Equal(1, shape.UnknownFields);
            Assert.Equal(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(marker)), Assert.Single(shape.UnknownKeys).NameHash);
        }
        if (mutation == "wrong-model") { Assert.Null(collector.ReportedModel); Assert.False(collector.ModelMatched); }
        Assert.False(collector.Completed);
    }

    [Fact]
    public async Task NonemptyHookErrorTextIsRejectedAfterAnActiveKnownWriteWithoutExportingIt()
    {
        const string marker = "SYNTHETIC_HOOK_PROVIDER_ERROR_c9";
        var options = Options(); var collector = Collector(options); long ordinal = 0;
        Task Feed(object value) => collector.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
        await Feed(Init());
        await Feed(Use("context", "mcp__constellate__read_handover", new { task = options.TaskId }));
        await Feed(Return("context", new[] { new { type = "text", text = JsonSerializer.Serialize(new
            { Handoff = options.Handoff, WorkingDirectory = options.Checkout,
                ContextSourceId = "host:schema-controlled-context", RequiredKeys = Array.Empty<string>() }) } }));
        await Feed(Use("write", "Write", new { file_path = ClaudeFileSchemaQualification.PathA, content = ControlledHandoffFileFixture.TextA1 }));
        await Feed(new { type = "system", subtype = "hook_started", session_id = "native:schema-unit", hook_id = "pre-write",
            hook_name = "PreToolUse:Write", hook_event = "PreToolUse" });
        await Assert.ThrowsAsync<InvalidDataException>(() => Feed(new { type = "system", subtype = "hook_response", session_id = "native:schema-unit",
            hook_id = "pre-write", hook_name = "PreToolUse:Write", hook_event = "PreToolUse", stdout = "", stderr = marker,
            output = marker, exit_code = 0, outcome = "success" }));
        Assert.Equal("hook-output-unconfirmed", collector.Failure);
        Assert.DoesNotContain(marker, JsonSerializer.Serialize(collector.Export()), StringComparison.Ordinal);
        Assert.False(collector.Completed);
    }

    [Theory]
    [InlineData("frame-count")]
    [InlineData("depth")]
    [InlineData("shape-count")]
    public async Task MetadataCapsFailClosedWithoutRetainingPayloads(string limit)
    {
        const string marker = "SYNTHETIC_SCHEMA_LIMIT_BODY_c9";
        var collector = Collector(Options());
        if (limit == "frame-count")
        {
            await collector.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(Init()), 1, DateTimeOffset.UtcNow);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(new { type = "assistant", session_id = "native:schema-unit",
                message = new { content = new[] { new { type = "text", text = marker } } } });
            for (var ordinal = 2; ordinal <= 128; ordinal++) await collector.AcceptAsync(bytes, ordinal, DateTimeOffset.UtcNow);
            await Assert.ThrowsAsync<InvalidDataException>(() => collector.AcceptAsync(bytes, 129, DateTimeOffset.UtcNow));
            Assert.Equal(128, collector.Frames.Count);
        }
        else
        {
            var root = JsonNode.Parse(JsonSerializer.Serialize(Init()))!.AsObject();
            if (limit == "depth")
            {
                JsonNode nested = JsonValue.Create(marker)!;
                for (var index = 0; index < 14; index++) nested = new JsonObject { ["message"] = nested };
                root["message"] = nested;
            }
            else root["tools"] = JsonSerializer.SerializeToNode(Enumerable.Repeat(marker, 300).ToArray());
            await Assert.ThrowsAsync<InvalidDataException>(() => collector.AcceptAsync(Encoding.UTF8.GetBytes(root.ToJsonString()), 1, DateTimeOffset.UtcNow));
        }
        Assert.True(collector.Failed); Assert.False(collector.Completed);
        Assert.DoesNotContain(marker, JsonSerializer.Serialize(collector.Export()), StringComparison.Ordinal);
    }

    [Fact]
    public async Task BothOriginalStreamsAreDrainedButNeitherRawMarkersNorFramesAppearInOwnedFiles()
    {
        var launch = await StandardCliLaunch.PrepareAsync(new(StandardCliHarness.ClaudeCode, StandardCliRunTests.Dotnet(),
            StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location, ClaudeCaptureTests.PrivateRoot(),
            "schema:task", StandardCliProtocolTests.Binding())
        {
            ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", "schema-markers", "claude"]
        });
        var collector = Collector(Options());
        await using var owner = new OwnedStandardCliRun(launch,
            new CliFrameConsumer(collector.AcceptAsync, () => collector.Failed, () => collector.Completed), persistRawOutput: false);
        var original = owner.ExecuteAsync(_ => Task.CompletedTask);
        var result = await original.WaitAsync(TimeSpan.FromSeconds(35));
        await owner.DisposeAsync();
        Assert.True(original.IsCompletedSuccessfully);
        Assert.Equal(StandardCliOutcome.InvalidProtocol, result.Outcome);
        Assert.True(result.ChildClosed && result.PipesDrained);
        Assert.True(result.StdoutBytes > 0 && result.StderrBytes > 0);
        Assert.True(collector.Failed);
        await ClaudeFileSchemaQualification.SaveAsync(Path.Combine(launch.Directory, "schema-export.json"), collector.Export());
        Assert.False(File.Exists(Path.Combine(launch.Directory, "stdout.jsonl")));
        Assert.False(File.Exists(Path.Combine(launch.Directory, "stderr.raw")));
        foreach (var path in Directory.GetFiles(launch.Directory, "*", SearchOption.AllDirectories))
        {
            var bytes = await File.ReadAllBytesAsync(path);
            foreach (var marker in new[] { SyntheticCliProgram.SchemaStdoutMarker, SyntheticCliProgram.SchemaStderrMarker })
                Assert.True(bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(marker)) < 0, "Synthetic raw stream marker persisted in schema-owned files");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ActualControlledHelpersHostReadsAndNoRawOwnerComposeOnlyAfterExactPreparedRelease(bool matchingRelease)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var root = Path.Combine(Path.GetTempPath(), "schema-composition", Guid.NewGuid().ToString("N"));
        using var output = new StringWriter();
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, output, deadline.Token, matchingRelease);
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), deadline.Token));
        var facts = status.RootElement;
        Assert.Equal(matchingRelease ? 0 : 1, exit);
        Assert.True(facts.GetProperty("Prepared").GetBoolean());
        Assert.Equal(matchingRelease, facts.GetProperty("Released").GetBoolean());
        Assert.Equal(matchingRelease, facts.GetProperty("Qualified").GetBoolean());
        Assert.False(facts.GetProperty("InstalledSchemaPrerequisitePassed").GetBoolean());
        Assert.False(facts.GetProperty("ProductionNativeMode").GetBoolean());
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), deadline.Token));
        Assert.False(manifest.RootElement.GetProperty("HostFileObservations").GetBoolean());
        Assert.False(manifest.RootElement.GetProperty("FileWrittenProducer").GetBoolean());
        Assert.True(manifest.RootElement.GetProperty("StdinTaskIdOnly").GetBoolean());
        var run = facts.GetProperty("RunDirectory").GetString()!;
        Assert.False(File.Exists(Path.Combine(run, "stdout.jsonl"))); Assert.False(File.Exists(Path.Combine(run, "stderr.raw")));
        Assert.False(Directory.Exists(Path.Combine(run, "cli-recording")));
        if (matchingRelease)
        {
            Assert.True(facts.GetProperty("ChildClosed").GetBoolean() && facts.GetProperty("PipesDrained").GetBoolean());
            Assert.True(facts.GetProperty("CleanupConfirmed").GetBoolean() && facts.GetProperty("BridgeOwnedClosed").GetBoolean());
            Assert.True(facts.GetProperty("SentinelUnchanged").GetBoolean());
            Assert.Equal(0, facts.GetProperty("DomainFileWritten").GetInt32());
            Assert.Equal(3, facts.GetProperty("KnownFileProofs").GetArrayLength());
            using var schema = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema.json"), deadline.Token));
            Assert.True(schema.RootElement.GetProperty("ModelMatched").GetBoolean());
            Assert.True(schema.RootElement.GetProperty("PermissionDenied").GetBoolean());
            Assert.Equal(4, schema.RootElement.GetProperty("Calls").GetArrayLength());
            Assert.Equal(6, schema.RootElement.GetProperty("Hooks").GetArrayLength());
            Assert.True(File.Exists(Path.Combine(root, "witness", "schema-controlled-marker.json")));
        }
        else
        {
            Assert.False(facts.GetProperty("StartRecorded").GetBoolean());
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("Outcome").ValueKind);
            Assert.False(File.Exists(Path.Combine(run, CliBridgeProtocol.StartFile)));
        }
        if (matchingRelease)
        {
            Assert.True(facts.TryGetProperty("FirstFailure", out var first), "Qualification must report nullable fixed first-failure metadata.");
            Assert.Equal(JsonValueKind.Null, first.ValueKind);
        }
        else
        {
            AssertFixedQualificationFailure(facts, "await-prepared-release", "invalid-data");
            var first = AssertReleaseLocalization(facts, "JSON-release-validation");
            Assert.Equal(JsonValueKind.Null, first.GetProperty("IOExceptionHResult").ValueKind);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PostReleaseBaselineTamperReportsTheOriginalGuardBeforeAndDespiteFixtureCleanup(bool cleanupFault)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = Path.Combine(Path.GetTempPath(), "schema-preparation-diagnostic", Guid.NewGuid().ToString("N"));
        using var text = new StringWriter();
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, ct,
            failAfterFixtureCleanup: cleanupFault, tamperPreparedBaseline: true);
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), ct));
        var facts = status.RootElement;
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), ct));
        using var consumed = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "release-consumed.json"), ct));
        Assert.Equal(await ClaudeFileSchemaQualification.FileHashAsync(Path.Combine(root, "prepared-manifest.json")),
            consumed.RootElement.GetProperty("ManifestSHA256").GetString());
        Assert.NotEqual(manifest.RootElement.GetProperty("BaselineSHA256").GetString(),
            await ClaudeFileSchemaQualification.FileHashAsync(Path.Combine(root, "checkout", "baseline.txt")));
        Assert.Equal(1, exit); Assert.True(facts.GetProperty("Prepared").GetBoolean());
        Assert.False(facts.GetProperty("Released").GetBoolean()); Assert.False(facts.GetProperty("Qualified").GetBoolean());
        Assert.False(facts.GetProperty("InstalledSchemaPrerequisitePassed").GetBoolean()); Assert.False(facts.GetProperty("ProductionNativeMode").GetBoolean());
        Assert.False(facts.GetProperty("StartRecorded").GetBoolean()); Assert.False(facts.GetProperty("EndRecorded").GetBoolean());
        foreach (var field in new[] { "Outcome", "ChildClosed", "PipesDrained", "BridgeOwnedClosed", "KnownFileProofs" })
            Assert.Equal(JsonValueKind.Null, facts.GetProperty(field).ValueKind);
        Assert.Equal(-1, facts.GetProperty("DomainFileWritten").GetInt32()); // Publication proof was not reached; do not invent a measured zero.
        var run = facts.GetProperty("RunDirectory").GetString()!;
        Assert.False(File.Exists(Path.Combine(run, CliBridgeProtocol.StartFile)));
        Assert.False(File.Exists(Path.Combine(run, "stdout.jsonl"))); Assert.False(File.Exists(Path.Combine(run, "stderr.raw")));
        Assert.False(File.Exists(Path.Combine(root, "schema.json"))); // Collector/native owner was never constructed.
        Assert.Empty(Directory.EnumerateFileSystemEntries(Path.Combine(run, "file-capture", "boundaries")));
        var witnessPath = Path.Combine(root, "post-cleanup-fault-witness.json");
        Assert.Equal(cleanupFault, File.Exists(witnessPath));
        if (cleanupFault)
        {
            using var witness = JsonDocument.Parse(await File.ReadAllBytesAsync(witnessPath, ct));
            Assert.True(witness.RootElement.GetProperty("ActualHostStoreAndRelateCleanupCompleted").GetBoolean());
            Assert.True(witness.RootElement.GetProperty("InjectedAfterOriginalJoins").GetBoolean());
        }
        Assert.DoesNotContain("schema-diagnostic-qualified", text.ToString(), StringComparison.Ordinal);
        // This is a diagnostic-loss regression over a real existing guard, not evidence of M4's cause.
        AssertFixedQualificationFailure(facts, "revalidate-baseline", "invalid-data");
    }


    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReleaseReadFailureRetainsItsPhaseAndIOExceptionBeforeCleanup(bool cleanupFault)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = Path.Combine(Path.GetTempPath(), "schema-release-read-failure", Guid.NewGuid().ToString("N"));
        using var text = new StringWriter();
        FileStream? held = null;
        try
        {
            var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, ct,
                failAfterFixtureCleanup: cleanupFault, afterControlledReleasePublished: path =>
                {
                    held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
                    return Task.CompletedTask;
                });
            using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), ct));
            var facts = status.RootElement;
            Assert.Equal(1, exit); AssertReleaseDidNotStart(facts, root);
            AssertFixedQualificationFailure(facts, "await-prepared-release", "io");
            Assert.False(File.Exists(Path.Combine(root, "release-consumed.json")));
            Assert.Equal(cleanupFault, File.Exists(Path.Combine(root, "post-cleanup-fault-witness.json")));
            if (cleanupFault)
            {
                using var witness = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "post-cleanup-fault-witness.json"), ct));
                Assert.True(witness.RootElement.GetProperty("ActualHostStoreAndRelateCleanupCompleted").GetBoolean());
                Assert.True(witness.RootElement.GetProperty("InjectedAfterOriginalJoins").GetBoolean());
            }
            var first = AssertReleaseLocalization(facts, "private-file-validation-and-read");
            var code = first.GetProperty("IOExceptionHResult").GetInt32();
            if (OperatingSystem.IsWindows()) Assert.Equal(unchecked((int)0x80070020), code); //ERROR_SHARING_VIOLATION.
            else Assert.NotEqual(0, code);
        }
        finally { held?.Dispose(); }
    }

    [Fact]
    public async Task ConsumedMarkerCollisionReportsPublicationIOExceptionWithoutOverwritingOrStarting()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = Path.Combine(Path.GetTempPath(), "schema-release-receipt-collision", Guid.NewGuid().ToString("N"));
        const string existing = "Controlled pre-existing receipt: preserve these bytes.\n";
        using var text = new StringWriter();
        var exit = await ClaudeFileSchemaQualification.RunControlledAsync(root, text, ct,
            afterControlledReleasePublished: path =>
                File.WriteAllTextAsync(Path.Combine(Path.GetDirectoryName(path)!, "release-consumed.json"), existing, ct));
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), ct));
        var facts = status.RootElement;
        Assert.Equal(1, exit); AssertReleaseDidNotStart(facts, root);
        AssertFixedQualificationFailure(facts, "await-prepared-release", "io");
        Assert.Equal(existing, await File.ReadAllTextAsync(Path.Combine(root, "release-consumed.json"), ct));
        Assert.Single(Directory.GetFiles(root, "release-consumed.json.*.tmp"));
        var first = AssertReleaseLocalization(facts, "consumed-marker-publication");
        var code = first.GetProperty("IOExceptionHResult").GetInt32();
        if (OperatingSystem.IsWindows()) Assert.Equal(unchecked((int)0x800700B7), code); //ERROR_ALREADY_EXISTS.
        else Assert.NotEqual(0, code);
    }

    private static void AssertReleaseDidNotStart(JsonElement facts, string root)
    {
        Assert.True(facts.GetProperty("Prepared").GetBoolean());
        Assert.False(facts.GetProperty("Released").GetBoolean()); Assert.False(facts.GetProperty("Qualified").GetBoolean());
        Assert.False(facts.GetProperty("InstalledSchemaPrerequisitePassed").GetBoolean()); Assert.False(facts.GetProperty("ProductionNativeMode").GetBoolean());
        Assert.False(facts.GetProperty("StartRecorded").GetBoolean()); Assert.False(facts.GetProperty("EndRecorded").GetBoolean());
        foreach (var field in new[] { "Outcome", "ChildClosed", "PipesDrained", "BridgeOwnedClosed", "KnownFileProofs" })
            Assert.Equal(JsonValueKind.Null, facts.GetProperty(field).ValueKind);
        Assert.Equal(-1, facts.GetProperty("DomainFileWritten").GetInt32()); //No publication proof was reached.
        var run = facts.GetProperty("RunDirectory").GetString()!;
        Assert.False(File.Exists(Path.Combine(run, CliBridgeProtocol.StartFile)));
        Assert.False(File.Exists(Path.Combine(root, "schema.json"))); //No collector/native owner was constructed.
        Assert.False(File.Exists(Path.Combine(run, "stdout.jsonl"))); Assert.False(File.Exists(Path.Combine(run, "stderr.raw")));
    }
    private static JsonElement AssertReleaseLocalization(JsonElement facts, string phase)
    {
        var first = facts.GetProperty("FirstFailure");
        Assert.True(first.TryGetProperty("ReleasePhase", out var actual), "First release failure lost its fixed inclusive phase.");
        Assert.Equal(phase, actual.GetString());
        Assert.True(first.TryGetProperty("IOExceptionHResult", out _), "First release failure lost its nullable numeric IOException.HResult.");
        return first;
    }

    private static void AssertFixedQualificationFailure(JsonElement facts, string stage, string kind)
    {
        Assert.True(facts.TryGetProperty("FirstFailure", out var first), "Qualification lost its first fixed failure stage/kind.");
        Assert.Equal(JsonValueKind.Object, first.ValueKind);
        Assert.Equal(new[] { "IOExceptionHResult", "Kind", "ReleasePhase", "Stage" }, first.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        Assert.Equal(stage, first.GetProperty("Stage").GetString()); Assert.Equal(kind, first.GetProperty("Kind").GetString());
        Assert.Equal(kind == "io" ? JsonValueKind.Number : JsonValueKind.Null, first.GetProperty("IOExceptionHResult").ValueKind);
        if (stage != "await-prepared-release") Assert.Equal(JsonValueKind.Null, first.GetProperty("ReleasePhase").ValueKind);
    }

    [Fact]
    public async Task MissingExplicitOptInNeverReadsAProviderCredential()
    {
        var reads = 0;
        var exit = await ClaudeFileSchemaQualification.DispatchAsync(["--qualify-claude-file-schema"], _ => { reads++; return "never"; });
        Assert.Equal(2, exit); Assert.Equal(0, reads);
    }

    private static ClaudeHandoffOptions Options()
    {
        var root = Path.Combine(Path.GetTempPath(), "schema-metadata-only");
        return new(StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location,
            Path.Combine(root, "private"), Path.Combine(root, "checkout"), "schema:task", StandardCliProtocolTests.Binding(),
            JsonSerializer.SerializeToElement(new { }), (_, _) => throw new InvalidOperationException("metadata-only"),
            (_, _) => throw new InvalidOperationException("metadata-only"), _ => throw new InvalidOperationException("metadata-only"),
            (_, _) => throw new InvalidOperationException("metadata-only")) { AllowFileTools = true };
    }
    private static ClaudeFileSchemaCollector Collector(ClaudeHandoffOptions options) =>
        new(options, ClaudeFileSchemaQualification.ControlledModel, Path.Combine(Path.GetTempPath(), "schema-outside.txt"));
    private static object Init() => new { type = "system", subtype = "init", session_id = "native:schema-unit",
        model = ClaudeFileSchemaQualification.ControlledModel, plugins = Array.Empty<string>(),
        tools = new[] { "mcp__constellate__read_handover", "mcp__constellate__read_decision", "Write", "Edit", "EndConversation" },
        mcp_servers = new[] { new { name = "constellate", status = "connected" } } };
    private static object Use(string id, string name, object input) => new { type = "assistant", session_id = "native:schema-unit",
        message = new { content = new[] { new { type = "tool_use", id, name, input } } } };
    private static object Return(string id, object content) => new { type = "user", session_id = "native:schema-unit",
        message = new { content = new[] { new { type = "tool_result", tool_use_id = id, content, is_error = false } } } };
}
