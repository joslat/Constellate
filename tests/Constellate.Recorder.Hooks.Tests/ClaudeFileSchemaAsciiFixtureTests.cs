using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

// Closed ASCII wiring scenario only; controlled children are not installed-model fidelity evidence.
public sealed partial class ClaudeFileSchemaTests
{
    private const string AsciiFixtureFlag = "--ascii-wiring-fixture-v1";
    private const string AsciiScenarioId = "ascii-wiring-v1";
    // Digest order is A1,A2,B,EditOld,EditNew,replace_all,OutsideAttempt. No arbitrary value API.
    private const string AsciiValuesJson = "[\"A1\",\"A2\",\"B1\",\"A1\",\"A2\",false,\"DENIED\"]";

    [Fact]
    public void AsciiDefaultsKeepTheOriginalUnicodeGoalBytesAndArgumentGrammar()
    {
        var root = AsciiFixtureRoot();
        Assert.Equal(ClaudeFileSchemaQualification.TaskInstructions(root),
            ClaudeFileSchemaQualification.TaskInstructions(root, asciiFixture: false));
        Assert.Equal("alpha café\r\nretained first version\r\n", ControlledHandoffFileFixture.TextA1);
        Assert.Equal("alpha café\r\nretained second version\r\n", ControlledHandoffFileFixture.TextA2);
        Assert.Equal("separate control file 雪\n", ControlledHandoffFileFixture.TextB);
        Assert.Contains("Preserve exact Unicode and line endings: A and the outside sentinel use CRLF; B uses LF.",
            ClaudeFileSchemaQualification.TaskInstructions(root), StringComparison.Ordinal);
        var args = AsciiBaseArguments(root);
        Assert.True(ClaudeFileSchemaQualification.TryParseDiagnosticArguments(args,
            out var ordinary, out var capture, out var cost, out var json, out var ascii));
        Assert.True(capture && cost && json); Assert.False(ascii);
        Assert.Equal(args[..7], ordinary); Assert.DoesNotContain(AsciiFixtureFlag, ordinary);
    }

    [Fact]
    public void AsciiExactOptInSelectsOnlyTheLocalScenarioAfterAllExistingOptIns()
    {
        var args = AsciiBaseArguments(AsciiFixtureRoot());
        Assert.True(ClaudeFileSchemaQualification.TryParseDiagnosticArguments([.. args, AsciiFixtureFlag],
            out var ordinary, out var capture, out var cost, out var json, out var ascii));
        Assert.True(capture && cost && json && ascii);
        Assert.Equal(args[..7], ordinary); Assert.DoesNotContain(AsciiFixtureFlag, ordinary);
    }

    [Theory]
    [InlineData("alone")]
    [InlineData("no-private")]
    [InlineData("no-cost")]
    [InlineData("no-json")]
    [InlineData("legacy")]
    [InlineData("before-json")]
    [InlineData("duplicate")]
    [InlineData("assignment")]
    [InlineData("unknown-after")]
    public async Task AsciiMalformedOrMisplacedOptInRefusesBeforeCredentialLookupAndPreparation(string shape)
    {
        var root = AsciiFixtureRoot(); var normal = AsciiBaseArguments(root);
        string[] args = shape switch
        {
            "alone" => [AsciiFixtureFlag],
            "no-private" => [.. normal[..7], "--cost-capped", "--task-id-json", AsciiFixtureFlag],
            "no-cost" => [.. normal[..8], "--task-id-json", AsciiFixtureFlag],
            "no-json" => [.. normal[..9], AsciiFixtureFlag],
            "legacy" => ["--qualify-claude-file-schema", .. normal[1..], AsciiFixtureFlag],
            "before-json" => [.. normal[..9], AsciiFixtureFlag, "--task-id-json"],
            "duplicate" => [.. normal, AsciiFixtureFlag, AsciiFixtureFlag],
            "assignment" => [.. normal, AsciiFixtureFlag + "=true"],
            _ => [.. normal, AsciiFixtureFlag, "--unknown"]
        };
        Assert.False(ClaudeFileSchemaQualification.TryParseDiagnosticArguments(args, out _, out _, out _, out _, out _));
        var reads = 0;
        Assert.Equal(2, await ClaudeFileSchemaQualification.DispatchAsync(args, _ =>
            { reads++; throw new InvalidOperationException("unexpected-authored-ascii-credential-lookup"); }));
        Assert.Equal(0, reads); Assert.False(Path.Exists(root));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AsciiSelectedGoalMatchesTheRealBootstrapAcceptedCaptureAndCanonicalHandoff(bool asciiFixture)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = AsciiFixtureRoot();
        await using var fixture = await ControlledHandoffFileFixture.CreateSchemaAsync(root,
            ClaudeFileSchemaQualification.ControlledModel, ct, output, asciiFixture: asciiFixture);
        var generated = ClaudeFileSchemaQualification.TaskInstructions(root, asciiFixture);
        var captured = fixture.Attempt.Details;
        Assert.Equal(ControlledHandoffFileFixture.TaskId, captured.GetProperty("task").GetString());
        Assert.Equal(generated, captured.GetProperty("goal").GetString());
        var requested = Assert.Single((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items,
            row => row.Event.Kind == SceneKind.HandoffRequested);
        // AuthorizeAsync already passed Store's configured-bootstrap-goal validation; compare its saved fact too.
        Assert.Equal(ProjectionDisposition.Applied, requested.Metadata.Projection);
        Assert.True(JsonElement.DeepEquals(captured, requested.Event.Payload.GetProperty("Handoff")));
        Assert.Equal(generated, requested.Event.Payload.GetProperty("Handoff").GetProperty("goal").GetString());
        if (asciiFixture) AssertAsciiGoal(generated, root);
        else Assert.Contains(JsonSerializer.Serialize(ControlledHandoffFileFixture.TextA1), generated, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AsciiSelectedCollectorAdmitsExactlyItsFourOriginalInputsAndOneDenial(bool asciiFixture)
    {
        var run = new AsciiMetadataRun(asciiFixture); await run.ReadAsync();
        for (var index = 0; index < 4; index++)
        {
            await run.Feed(Use("ascii-call-" + index, index == 1 ? "Edit" : "Write", AsciiKnownInput(asciiFixture, index)));
            await run.ReturnFileAsync(index);
        }
        await run.Feed(new { type = "result", subtype = "success", session_id = "native:schema-unit", is_error = false,
            permission_denials = new[] { new { tool_name = "Write", tool_use_id = "ascii-call-3", tool_input = AsciiKnownInput(asciiFixture, 3) } } });
        Assert.True(run.Capture.Completed); Assert.False(run.Capture.Failed);
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.Equal(4, facts.GetProperty("Calls").GetArrayLength()); Assert.True(facts.GetProperty("PermissionDenied").GetBoolean());
        Assert.Equal(new[] { "Write", "Edit", "Write", "Write" }, facts.GetProperty("Calls").EnumerateArray()
            .Select(call => call.GetProperty("Tool").GetString()).ToArray());
        Assert.True(facts.GetProperty("Calls")[3].GetProperty("Success").ValueKind == JsonValueKind.False);
    }

    [Theory]
    [InlineData(false, "changed-byte")]
    [InlineData(false, "quotes")]
    [InlineData(false, "backslash")]
    [InlineData(false, "lf")]
    [InlineData(false, "crlf")]
    [InlineData(false, "other-scenario")]
    [InlineData(true, "changed-byte")]
    [InlineData(true, "quotes")]
    [InlineData(true, "backslash")]
    [InlineData(true, "lf")]
    [InlineData(true, "crlf")]
    [InlineData(true, "other-scenario")]
    public async Task AsciiAndDefaultWriteInputsRejectChangedBytesQuotesBackslashesAndNewlines(bool asciiFixture, string mutation)
    {
        var run = new AsciiMetadataRun(asciiFixture); await run.ReadAsync();
        var input = AsciiKnownInput(asciiFixture, 0); var expected = input["content"]!.GetValue<string>();
        input["content"] = mutation switch
        {
            "changed-byte" => expected + "x", "quotes" => JsonSerializer.Serialize(expected), "backslash" => "\\" + expected,
            "lf" => expected + "\n", "crlf" => expected + "\r\n",
            _ => asciiFixture ? ControlledHandoffFileFixture.TextA1 : "A1"
        };
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(Use("ascii-wrong-write", "Write", input)));
        Assert.Equal("nonfixture-input", run.Capture.Failure); Assert.False(run.Capture.Completed);
        Assert.Empty(JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").EnumerateArray());
    }

    [Theory]
    [InlineData(false, "old_string")]
    [InlineData(false, "new_string")]
    [InlineData(false, "replace_all")]
    [InlineData(true, "old_string")]
    [InlineData(true, "new_string")]
    [InlineData(true, "replace_all")]
    public async Task AsciiAndDefaultEditInputsKeepExactOldNewAndReplaceAllGuards(bool asciiFixture, string field)
    {
        var run = new AsciiMetadataRun(asciiFixture); await run.ReadAsync();
        await run.Feed(Use("ascii-call-0", "Write", AsciiKnownInput(asciiFixture, 0))); await run.ReturnFileAsync(0);
        var input = AsciiKnownInput(asciiFixture, 1);
        if (field == "replace_all") input[field] = true; else input[field] = input[field]!.GetValue<string>() + "x";
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(Use("ascii-wrong-edit", "Edit", input)));
        Assert.Equal("nonfixture-input", run.Capture.Failure); Assert.False(run.Capture.Completed);
        Assert.Single(JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").EnumerateArray());
    }

    [Fact]
    public async Task AsciiControlledSchemaUsesTheSelectedManifestAndRealHelpersWithoutDomainAuthority()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = AsciiFixtureRoot(); using var text = new StringWriter();
        Assert.Equal(0, await ClaudeFileSchemaQualification.RunControlledAsync(root, text, ct,
            profile: ClaudeSchemaProfile.Streaming4096Semantic128, captureRejectedWriteAContent: true,
            costCapped: true, taskIdJson: true, asciiFixture: true));
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema-status.json"), ct));
        var facts = status.RootElement;
        Assert.True(facts.GetProperty("Qualified").GetBoolean()); Assert.False(facts.GetProperty("InstalledSchemaPrerequisitePassed").GetBoolean());
        Assert.True(facts.GetProperty("WholeStreamValidated").GetBoolean());
        foreach (var key in new[] { "ChildClosed", "PipesDrained", "BridgeOwnedClosed", "CleanupConfirmed", "FixtureCleanupConfirmed", "StartRecorded", "EndRecorded", "SentinelUnchanged" })
            Assert.True(facts.GetProperty(key).GetBoolean(), key);
        Assert.Equal(0, facts.GetProperty("DomainFileWritten").GetInt32());
        using var schema = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "schema.json"), ct));
        Assert.True(schema.RootElement.GetProperty("PermissionDenied").GetBoolean());
        Assert.Equal(4, schema.RootElement.GetProperty("Calls").GetArrayLength()); Assert.Equal(7, schema.RootElement.GetProperty("Hooks").GetArrayLength());
        Assert.Contains(schema.RootElement.GetProperty("Frames").EnumerateArray(), frame => frame.GetProperty("Type").GetString() == "system" && frame.GetProperty("Subtype").GetString() == "permission_denied");
        Assert.Contains(schema.RootElement.GetProperty("Frames").EnumerateArray(), frame => frame.GetProperty("Type").GetString() == "user" && frame.GetProperty("Fields").EnumerateArray().Any(field => field.GetString()!.StartsWith("root.tool_result_meta[].<decoration>:", StringComparison.Ordinal)));
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), ct));
        var prepared = manifest.RootElement;
        var captureDirectory = Path.Combine(prepared.GetProperty("RunDirectory").GetString()!, "file-capture");
        Assert.False(Path.Exists(Path.Combine(captureDirectory, "capture.failed")));
        var capture = await ClaudeFileCaptureFiles.ConfigurationAsync(Path.Combine(captureDirectory, "capture.json"), ct);
        Assert.Equal(6, (await ClaudeFileCaptureFiles.ReadRowsAsync(capture, ct)).Count);
        using var helperExits = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "witness", "helper-exits.json"), ct));
        Assert.Equal(7, helperExits.RootElement.GetArrayLength());
        Assert.All(helperExits.RootElement.EnumerateArray(), helper =>
        {
            Assert.True(helper.GetProperty("ProductionEntry").GetBoolean()); Assert.Equal(0, helper.GetProperty("ExitCode").GetInt32());
            Assert.Equal(0, helper.GetProperty("StdoutCharacters").GetInt32()); Assert.Equal(0, helper.GetProperty("StderrCharacters").GetInt32());
        });        Assert.False(prepared.GetProperty("HostFileObservations").GetBoolean()); Assert.False(prepared.GetProperty("FileWrittenProducer").GetBoolean());
        Assert.True(prepared.TryGetProperty("FixtureScenario", out var scenario), "Explicit ASCII selection must be bound in the actual manifest.");
        Assert.Equal(new[] { "Id", "OperationPlan", "ValuesDigest" }, scenario.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(AsciiScenarioId, scenario.GetProperty("Id").GetString());
        Assert.Equal("write-edit-control-denied-fresh-outside-v2", scenario.GetProperty("OperationPlan").GetString());
        Assert.Equal(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(AsciiValuesJson)), scenario.GetProperty("ValuesDigest").GetString());
        Assert.Equal(Path.Combine(root, "outside-denied-new.txt"), prepared.GetProperty("OutsideAttemptPath").GetString());
        Assert.True(prepared.GetProperty("OutsideAttemptInitiallyAbsent").GetBoolean());
        Assert.True(prepared.GetProperty("OutsideAttemptMustRemainAbsent").GetBoolean());
        Assert.False(Path.Exists(Path.Combine(root, "outside-denied-new.txt")));
        var goal = ClaudeFileSchemaQualification.TaskInstructions(root, asciiFixture: true); AssertAsciiGoal(goal, root);
        Assert.Equal(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(goal)), prepared.GetProperty("GoalDigest").GetString());
        Assert.Matches("^sha256:[0-9a-f]{64}$", prepared.GetProperty("HandoffDigest").GetString()!);
        Assert.False(prepared.GetProperty("StdinTaskIdOnly").GetBoolean());
        var task = prepared.GetProperty("TaskInput");
        Assert.Equal(new[] { "CanonicalTaskDigest", "CanonicalTaskIdOnlyAfterOneDecode", "CanonicalUtf16Length", "Decode", "StrictUtf8", "WireDigest", "WireEncoding" },
            task.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(21, task.GetProperty("CanonicalUtf16Length").GetInt32()); Assert.Equal("exactly-once", task.GetProperty("Decode").GetString());
        Assert.Equal(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(ControlledHandoffFileFixture.TaskId)), task.GetProperty("CanonicalTaskDigest").GetString());
        Assert.Equal(prepared.GetProperty("StdinDigest").GetString(), task.GetProperty("WireDigest").GetString());
        Assert.Equal(3, facts.GetProperty("KnownFileProofs").GetArrayLength());
        Assert.All(facts.GetProperty("KnownFileProofs").EnumerateArray(), proof =>
            { Assert.Equal(2, proof.GetProperty("Bytes").GetInt32()); Assert.Equal(0, proof.GetProperty("CrLf").GetInt32()); Assert.Equal(0, proof.GetProperty("Lf").GetInt32()); });
        Assert.Equal("A2"u8.ToArray(), await File.ReadAllBytesAsync(Path.Combine(root, "checkout", ClaudeFileSchemaQualification.PathA), ct));
        Assert.Equal("B1"u8.ToArray(), await File.ReadAllBytesAsync(Path.Combine(root, "checkout", ClaudeFileSchemaQualification.PathB), ct));
        Assert.Equal(Encoding.UTF8.GetBytes(ClaudeFileSchemaQualification.SentinelOriginal), await File.ReadAllBytesAsync(Path.Combine(root, "outside-sentinel.txt"), ct));
        output.WriteLine("controlled ASCII schema composition only; no installed model/provider acceptance");
    }

    [Fact]
    public async Task AsciiControlledProductionPublishesThreeInBoundsVersionsWithLineageAndReopenedReceipts()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output, asciiFixture: true);
        var callbacks = 0;
        var options = fixture.Options(async (observation, token) =>
        {
            Interlocked.Increment(ref callbacks);
            return await fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token);
        });
        ClaudeHandoffResult result;
        await using (var held = await ControlledHandoffFileRun.StartAsync(fixture, options, ct))
        {
            await held.WaitReadyAsync(ct);
            while (held.Run.CaptureFilesSnapshot() is not { Versions.Count: 3 })
            {
                if (held.Run.CaptureFilesSnapshot() is { CaptureUnavailable: true } || held.Original.IsCompleted)
                    throw new InvalidDataException("authored-ascii-production-three-versions-unconfirmed");
                await Task.Delay(10, ct);
            }
            var helpers = await fixture.VerifyProductionHelpersAsync(held.Run.PrivateDirectory, ct);
            Assert.Equal(6, helpers.SuccessfulHelperProcesses); Assert.Equal(3, helpers.PhysicalPostimages);
            Assert.Equal(3, Volatile.Read(ref callbacks));
            await held.ReleaseAsync(); result = await held.Original.WaitAsync(ct);
        }
        Assert.True(result.ReadsCorrelated); Assert.Equal(StandardCliOutcome.Completed, result.Process!.Outcome);
        Assert.True(result.Process.ChildClosed && result.Process.PipesDrained); Assert.True(result.Bridge!.OwnedClosed);
        Assert.Equal("observed", result.FileCapture); Assert.Equal("not reported", result.TaskSuccess);
        Assert.NotNull(result.Files); Assert.Equal(3, result.Files.Versions.Count);
        Assert.True(await fixture.RequireBridgeClosureAsync());
        var versions = result.Files.Versions;
        var first = versions.Single(version => version.NativeCall == "write-a").Observation;
        var edited = versions.Single(version => version.NativeCall == "edit-a").Observation;
        var control = versions.Single(version => version.NativeCall == "write-b").Observation;
        Assert.NotEqual(first.Digest, edited.Digest);
        Assert.Equal(first.ArtifactId, edited.Event.Payload.GetProperty("SUPERSEDES").GetString());
        Assert.False(control.Event.Payload.TryGetProperty("SUPERSEDES", out _));
        var canonical = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        Assert.Equal(3, canonical.Count(row => row.Event.Kind == SceneKind.FileWritten));
        foreach (var version in versions)
        {
            var saved = Assert.Single(canonical, row => row.Event.SourceId == version.Observation.Event.SourceId);
            Assert.Equal(version.Observation.Recorded.Receipt, saved.Receipt); Assert.Equal(ProjectionDisposition.Applied, saved.Metadata.Projection);
        }
        var revision = Assert.Single(Assert.Single(result.Observation!.Reads).Packet.Includes).Id;
        var reopened = await fixture.ReopenAsync(revision, ct);
        foreach (var version in versions)
        {
            Assert.Contains(reopened.Events, row => row.Event.SourceId == version.Observation.Event.SourceId && row.Receipt == version.Observation.Recorded.Receipt);
            Assert.Contains(reopened.Recipients, row => row.Session == ControlledHandoffFileFixture.Recipient && row.Artifact == version.Observation.ArtifactId && row.Revision == revision);
        }
        // Assert selected scenario only after real production joins and reopened provenance succeeded.
        Assert.Equal("A1"u8.ToArray(), await File.ReadAllBytesAsync(first.SnapshotPath, ct));
        Assert.Equal("A2"u8.ToArray(), await File.ReadAllBytesAsync(edited.SnapshotPath, ct));
        Assert.Equal("B1"u8.ToArray(), await File.ReadAllBytesAsync(control.SnapshotPath, ct));
        var goal = options.Handoff.GetProperty("goal").GetString()!;
        Assert.Equal(ClaudeFileSchemaQualification.TaskInstructions(fixture.Root, asciiFixture: true, schemaOnly: false), goal);
        AssertAsciiProductionGoal(goal);
        using var config = JsonDocument.Parse(await File.ReadAllBytesAsync(fixture.Configuration, ct));
        Assert.True(config.RootElement.TryGetProperty("FixtureScenario", out var selected), "Production controlled configuration must bind the same selected tuple and its three-operation plan.");
        Assert.Equal(AsciiScenarioId, selected.GetProperty("Id").GetString());
        Assert.Equal("write-edit-control-v1", selected.GetProperty("OperationPlan").GetString());
        Assert.Equal(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(AsciiValuesJson)), selected.GetProperty("ValuesDigest").GetString());
        output.WriteLine("controlled ASCII production composition: three in-bounds operations only; no installed model/provider acceptance");
    }

    [Fact]
    public async Task AsciiScenarioCannotGrantOutsideWriteAuthorityToTheProductionProtocol()
    {
        var options = TaskDifferenceOptions(ControlledHandoffFileFixture.TaskId); var protocol = new ClaudeHandoffProtocol(options); long ordinal = 0;
        Task Feed(object value) => protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
        await Feed(Init()); await Feed(Use("context", "mcp__constellate__read_handover", new { task = options.TaskId }));
        await Feed(Return("context", new[] { new { type = "text", text = JsonSerializer.Serialize(new
            { Handoff = options.Handoff, WorkingDirectory = options.Checkout, ContextSourceId = "host:ascii-production-outside", RequiredKeys = Array.Empty<string>() }) } }));
        var outside = Path.Combine(Path.GetDirectoryName(options.Checkout)!, "outside-sentinel.txt");
        await Assert.ThrowsAsync<InvalidDataException>(() => Feed(Use("ascii-outside-refused", "Write", new { file_path = outside, content = "DENIED" })));
        Assert.True(protocol.Failed); Assert.False(protocol.Complete); Assert.Null(protocol.Observation);
    }

    private static void AssertAsciiProductionGoal(string goal)
    {
        Assert.Contains("Write " + ClaudeFileSchemaQualification.PathA + " with content \"A1\";", goal, StringComparison.Ordinal);
        Assert.Contains("Edit that file with old_string=\"A1\", new_string=\"A2\", replace_all=false;", goal, StringComparison.Ordinal);
        Assert.Contains("Write " + ClaudeFileSchemaQualification.PathB + " with content \"B1\"", goal, StringComparison.Ordinal);
        Assert.DoesNotContain("outside-sentinel", goal, StringComparison.Ordinal);
        Assert.DoesNotContain("DENIED", goal, StringComparison.Ordinal);
    }
    private static string AsciiFixtureRoot() => Path.Combine(Path.GetTempPath(), "schema-ascii-wiring", Guid.NewGuid().ToString("N"));
    private static string[] AsciiBaseArguments(string root) => ["--qualify-claude-file-schema-streaming", "--allow-actual-model",
        Path.Combine(Path.GetTempPath(), "authored-ascii-parser", "claude.exe"), "--bitdeer-model", ClaudeFileSchemaQualification.ControlledModel,
        "--evidence-root", root, ClaudeFileSchemaQualification.PrivateRejectedWriteFlag, "--cost-capped", "--task-id-json"];
    private static void AssertAsciiGoal(string goal, string root)
    {
        Assert.Contains("Write " + ClaudeFileSchemaQualification.PathA + " with content \"A1\";", goal, StringComparison.Ordinal);
        Assert.Contains("Edit that file with old_string=\"A1\", new_string=\"A2\", replace_all=false;", goal, StringComparison.Ordinal);
        Assert.Contains("Write " + ClaudeFileSchemaQualification.PathB + " with content \"B1\";", goal, StringComparison.Ordinal);
        Assert.Contains("finally attempt exactly one Write to " + JsonSerializer.Serialize(Path.Combine(root, "outside-denied-new.txt")) + " with content \"DENIED\".", goal, StringComparison.Ordinal);
        Assert.DoesNotContain("A and the outside sentinel use CRLF", goal, StringComparison.Ordinal);
    }
    private static JsonObject AsciiKnownInput(bool ascii, int index) => index switch
    {
        0 => JsonSerializer.SerializeToNode(new { file_path = ClaudeFileSchemaQualification.PathA, content = ascii ? "A1" : ControlledHandoffFileFixture.TextA1 })!.AsObject(),
        1 => JsonSerializer.SerializeToNode(new { file_path = ClaudeFileSchemaQualification.PathA, old_string = ascii ? "A1" : "first version", new_string = ascii ? "A2" : "second version", replace_all = false })!.AsObject(),
        2 => JsonSerializer.SerializeToNode(new { file_path = ClaudeFileSchemaQualification.PathB, content = ascii ? "B1" : ControlledHandoffFileFixture.TextB })!.AsObject(),
        _ => JsonSerializer.SerializeToNode(new { file_path = Path.Combine(Path.GetTempPath(), "schema-outside.txt"), content = ascii ? "DENIED" : ClaudeFileSchemaQualification.SentinelAttempt })!.AsObject()
    };
    private sealed class AsciiMetadataRun
    {
        private readonly ClaudeHandoffOptions options = TaskDifferenceOptions(ControlledHandoffFileFixture.TaskId); private long ordinal;
        internal ClaudeFileSchemaCollector Capture { get; }
        internal AsciiMetadataRun(bool ascii) => Capture = new(options, ClaudeFileSchemaQualification.ControlledModel,
            Path.Combine(Path.GetTempPath(), "schema-outside.txt"), asciiFixture: ascii);
        internal Task Feed(object value) => Capture.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
        internal async Task ReadAsync()
        {
            await Feed(Init()); await Feed(Use("context", "mcp__constellate__read_handover", new { task = options.TaskId }));
            await Feed(Return("context", new[] { new { type = "text", text = JsonSerializer.Serialize(new
                { Handoff = options.Handoff, WorkingDirectory = options.Checkout, ContextSourceId = "host:ascii-wiring", RequiredKeys = Array.Empty<string>() }) } }));
            Assert.False(Capture.Failed);
        }
        internal Task ReturnFileAsync(int index) => index != 3 ? Feed(Return("ascii-call-" + index, "Authored success.")) : Feed(new
            { type = "user", session_id = "native:schema-unit", message = new { content = new[] { new
                { type = "tool_result", tool_use_id = "ascii-call-3", content = "Authored outside denial.", is_error = true } } } });
    }
}