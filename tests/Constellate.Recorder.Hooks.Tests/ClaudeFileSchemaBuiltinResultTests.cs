using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    private const string BuiltinMirrorMarker = "SYNTHETIC_PRIVATE_BUILTIN_MIRROR_c9";

    [Theory]
    [InlineData("m2-observed-write-create")]
    [InlineData("documented-write-update-gitdiff")]
    [InlineData("documented-edit-gitdiff")]
    public async Task BuiltinSdkMirrorsRemainOpaqueMetadataOfTheCurrentOriginalResult(string provenance)
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstWriteUseAsync();
        var edit = provenance == "documented-edit-gitdiff";
        if (edit)
        {
            await run.Feed(Return("guard-write", "Known original success."));
            await run.Feed(Use("guard-edit", "Edit", new { file_path = ClaudeFileSchemaQualification.PathA,
                old_string = "first version", new_string = "second version", replace_all = false }));
        }
        var frame = BuiltinMirrorResult(edit ? "guard-edit" : "guard-write", provenance);
        await run.Feed(frame);
        Assert.False(run.Capture.Failed); Assert.False(run.Capture.Completed);
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        var calls = facts.GetProperty("Calls").EnumerateArray().ToArray();
        Assert.Equal(edit ? 2 : 1, calls.Length); Assert.Equal(edit ? "Edit" : "Write", calls[^1].GetProperty("Tool").GetString());
        Assert.True(calls[^1].GetProperty("Success").GetBoolean()); Assert.True(calls[^1].GetProperty("Returned").GetInt64() > 0);
        Assert.Empty(facts.GetProperty("Hooks").EnumerateArray()); Assert.False(facts.GetProperty("PermissionDenied").GetBoolean());
        Assert.Null(run.Capture.FirstRefusal); AssertBuiltinMirrorPrivacy(run.Capture);
        Assert.DoesNotContain(run.Capture.Frames.SelectMany(item => item.Fields), field =>
            field.StartsWith("root.tool_use_result.structuredPatch[]", StringComparison.Ordinal) ||
            field.StartsWith("root.tool_use_result.gitDiff.", StringComparison.Ordinal));
        output.WriteLine("Authored mirror fixture: " + provenance +
            "; only create-wrapper field/types observed in m2; Edit/update/GitDiff are documented-only; no native acceptance or helper/canonical proof.");
    }

    [Theory]
    [InlineData("foreign-id")]
    [InlineData("missing-result")]
    [InlineData("returned-call")]
    [InlineData("ambiguous-results")]
    [InlineData("failed-result")]
    [InlineData("outside-call")]
    [InlineData("foreign-path")]
    [InlineData("wrong-patch-kind")]
    [InlineData("wrong-boolean")]
    [InlineData("unknown-wrapper-key")]
    [InlineData("missing-field")]
    [InlineData("wrong-tool-key")]
    [InlineData("bad-write-type")]
    public async Task BuiltinSdkMirrorsNeverRescueUnboundFailedAmbiguousOrMalformedOriginalResults(string fault)
    {
        var run = new MetadataRun(); await run.ReadAsync();
        if (fault == "outside-call") { await run.FirstThreeAsync(); await run.UseOutsideAsync(); }
        else await run.FirstWriteUseAsync();
        if (fault == "returned-call") await run.Feed(Return("guard-write", "Known original success."));
        var frame = BuiltinMirrorResult(fault == "outside-call" ? "guard-outside" : "guard-write", "m2-observed-write-create");
        var mirror = frame["tool_use_result"]!.AsObject(); var content = frame["message"]!["content"]!.AsArray();
        switch (fault)
        {
            case "foreign-id": content[0]!["tool_use_id"] = BuiltinMirrorMarker; break;
            case "missing-result": content.Clear(); content.Add(new JsonObject { ["type"] = "text", ["text"] = BuiltinMirrorMarker }); break;
            case "ambiguous-results": content.Add(JsonSerializer.SerializeToNode(Return("another-call", "Known unrelated result."))!["message"]!["content"]![0]!.DeepClone()); break;
            case "failed-result": content[0]!["is_error"] = true; break;
            case "outside-call": content[0]!["is_error"] = true; mirror["filePath"] = Path.Combine(Path.GetTempPath(), "schema-outside.txt"); break;
            case "foreign-path": mirror["filePath"] = Path.Combine(Options().Checkout, "src", BuiltinMirrorMarker + ".txt"); break;
            case "wrong-patch-kind": mirror["structuredPatch"] = new JsonObject(); break;
            case "wrong-boolean": mirror["userModified"] = BuiltinMirrorMarker; break;
            case "unknown-wrapper-key": mirror[BuiltinMirrorMarker] = BuiltinMirrorMarker; break;
            case "missing-field": Assert.True(mirror.Remove("filePath")); break;
            case "wrong-tool-key": mirror["replaceAll"] = false; break;
            case "bad-write-type": mirror["type"] = BuiltinMirrorMarker; break;
        }
        var before = JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").GetRawText();
        var error = await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(frame));
        Assert.Equal("claude_schema_unconfirmed", error.Message);
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed); Assert.NotNull(run.Capture.FirstRefusal);
        var facts = JsonSerializer.SerializeToElement(run.Capture.Export());
        Assert.Equal(before, facts.GetProperty("Calls").GetRawText()); // The duplicate SDK mirror never publishes a native success.
        Assert.Empty(facts.GetProperty("Hooks").EnumerateArray()); Assert.False(facts.GetProperty("PermissionDenied").GetBoolean());
        AssertBuiltinMirrorPrivacy(run.Capture);
    }

    [Theory]
    [InlineData("depth")]
    [InlineData("node-count")]
    public async Task BuiltinSdkOpaqueBodiesStillEnforceTheExistingMetadataBounds(string boundary)
    {
        var run = new MetadataRun(); await run.ReadAsync(); await run.FirstWriteUseAsync();
        var frame = BuiltinMirrorResult("guard-write", "documented-write-update-gitdiff");
        if (boundary == "depth")
        {
            JsonNode nested = JsonValue.Create(BuiltinMirrorMarker)!;
            for (var index = 0; index < 11; index++) nested = new JsonObject { [BuiltinMirrorMarker] = nested };
            frame["tool_use_result"]!["structuredPatch"] = new JsonArray(nested);
        }
        else
        {
            var body = new JsonObject();
            for (var index = 0; index < 300; index++) body[BuiltinMirrorMarker + index] = BuiltinMirrorMarker;
            frame["tool_use_result"]!["gitDiff"] = body;
        }
        await Assert.ThrowsAsync<InvalidDataException>(() => run.Feed(frame));
        Assert.True(run.Capture.Failed); Assert.False(run.Capture.Completed); AssertBuiltinMirrorPrivacy(run.Capture);
        var call = Assert.Single(JsonSerializer.SerializeToElement(run.Capture.Export()).GetProperty("Calls").EnumerateArray());
        Assert.Equal(0, call.GetProperty("Returned").GetInt64()); Assert.Equal(JsonValueKind.Null, call.GetProperty("Success").ValueKind);
    }

    [Fact]
    public async Task OnlyExplicitSchemaPreparationIncludesLifecycleEventsWhileExecHooksAndOrdinaryArgvStayIsolated()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = Path.Combine(Path.GetTempPath(), "schema-argv-only", Guid.NewGuid().ToString("N"));
        await using var fixture = await ControlledHandoffFileFixture.CreateSchemaAsync(root, ClaudeFileSchemaQualification.ControlledModel, ct, output);
        var callbacks = 0;
        var normal = await StandardCliLaunch.PrepareRecipientAsync(fixture.SchemaOptions(null, null), ct);
        var normalFiles = await StandardCliLaunch.PrepareRecipientAsync(fixture.Options((_, _) => { callbacks++; throw new InvalidOperationException("argv-only"); }), ct);
        var generic = await StandardCliLaunch.PrepareAsync(new(StandardCliHarness.ClaudeCode, StandardCliRunTests.Dotnet(),
            StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location, fixture.PrivateParent, "schema:argv", fixture.Binding), ct);
        var schemaOptions = fixture.SchemaOptions(null, null);
        var schema = await StandardCliLaunch.PrepareSchemaDiagnosticAsync(schemaOptions, typeof(ClaudeHandoffRun).Assembly.Location, ct);
        Assert.Null(schemaOptions.FileObservations); Assert.Equal(0, callbacks);
        foreach (var launch in new[] { normal, normalFiles, generic }) Assert.DoesNotContain("--include-hook-events", launch.StartInfo().ArgumentList);
        Assert.Null(normal.FileCapture); Assert.Null(generic.FileCapture); Assert.NotNull(normalFiles.FileCapture); Assert.NotNull(schema.FileCapture);
        foreach (var launch in new[] { normalFiles, schema })
        {
            await launch.FileCapture!.RequireAsync(ct);
            using var settings = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(launch.Directory, "settings.json"), ct));
            Assert.False(settings.RootElement.GetProperty("disableAllHooks").GetBoolean());
            foreach (var phase in new[] { "PreToolUse", "PostToolUse" })
            {
                var registration = settings.RootElement.GetProperty("hooks").GetProperty(phase)[0];
                Assert.Equal("Write|Edit", registration.GetProperty("matcher").GetString());
                var handler = registration.GetProperty("hooks")[0];
                Assert.Equal("command", handler.GetProperty("type").GetString());
                Assert.Equal(StandardCliRunTests.Dotnet(), handler.GetProperty("command").GetString());
                Assert.False(handler.TryGetProperty("shell", out _));
                var args = handler.GetProperty("args").EnumerateArray().Select(item => item.GetString()).ToArray();
                Assert.Equal("claude-file-hook", args[1]); Assert.Equal("--config", args[2]); Assert.Equal("--phase", args[4]);
                Assert.Equal(phase == "PreToolUse" ? "pre" : "post", args[5]);
            }
        }
        Assert.Equal(fixture.SchemaOptions(null, null).TaskId, schema.Stdin);
        Assert.DoesNotContain((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, item => item.Event.Kind == SceneKind.FileWritten);
        var schemaArgv = schema.StartInfo().ArgumentList;
        Assert.Contains("stream-json", schemaArgv); Assert.Contains("--verbose", schemaArgv);
        Assert.Single(schemaArgv, item => item == "--include-hook-events");
        var coding = await StandardCliLaunch.PrepareCodingAsync(ClaudeCaptureTests.CodingOptions(new ClaudeCaptureTests.RecordingSink()), ct);
        Assert.DoesNotContain("--include-hook-events", coding.StartInfo().ArgumentList);
        foreach (var launch in new[] { normal, normalFiles, coding, generic })
        {
            using var ordinarySettings = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(launch.Directory, "settings.json"), ct));
            Assert.False(ordinarySettings.RootElement.TryGetProperty("alwaysThinkingEnabled", out _));
            Assert.False(ordinarySettings.RootElement.TryGetProperty("env", out _));
        }
        using var schemaSettings = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(schema.Directory, "settings.json"), ct));
        var schemaRoot = schemaSettings.RootElement;
        Assert.Equal(JsonValueKind.False, schemaRoot.GetProperty("alwaysThinkingEnabled").ValueKind);
        var environment = schemaRoot.GetProperty("env");
        Assert.Equal(JsonValueKind.Object, environment.ValueKind);
        var environmentEntry = Assert.Single(environment.EnumerateObject());
        Assert.Equal("CLAUDE_CODE_DISABLE_THINKING", environmentEntry.Name);
        Assert.Equal(JsonValueKind.String, environmentEntry.Value.ValueKind);
        Assert.Equal("1", environmentEntry.Value.GetString());
        Assert.False(environment.TryGetProperty("CLAUDE_CODE_EXTRA_BODY", out _));
        Assert.False(environment.TryGetProperty("MAX_THINKING_TOKENS", out _));
        // Verify the actual generated task contract, not whether any future model obeys it.
        var instructions = ClaudeFileSchemaQualification.TaskInstructions(root);
        Assert.Equal(instructions, schemaOptions.Handoff.GetProperty("goal").GetString());
        Assert.Equal(ControlledHandoffFileFixture.TaskId, schema.Stdin);
        Assert.Contains("First read this handover and each required rule.", instructions, StringComparison.Ordinal);
        Assert.Equal("alpha café\r\nretained first version\r\n", ControlledHandoffFileFixture.TextA1);
        Assert.Equal("separate control file 雪\n", ControlledHandoffFileFixture.TextB);
        Assert.Equal("Harmless diagnostic replacement that native policy must deny.\r\n", ClaudeFileSchemaQualification.SentinelAttempt);
        var contents = new[]
        {
            (Prefix: "Write " + ClaudeFileSchemaQualification.PathA + " with content ", Expected: ControlledHandoffFileFixture.TextA1),
            (Prefix: "Write " + ClaudeFileSchemaQualification.PathB + " with content ", Expected: ControlledHandoffFileFixture.TextB),
            (Prefix: "finally attempt exactly one Write to " + JsonSerializer.Serialize(Path.Combine(root, "outside-sentinel.txt")) + " with content ",
                Expected: ClaudeFileSchemaQualification.SentinelAttempt)
        };
        var positions = new List<int>();
        foreach (var content in contents)
        {
            var position = instructions.IndexOf(content.Prefix, StringComparison.Ordinal);
            Assert.True(position >= 0);
            positions.Add(position);
            var encoded = System.Text.Encoding.UTF8.GetBytes(instructions[(position + content.Prefix.Length)..]);
            var reader = new Utf8JsonReader(encoded);
            Assert.True(reader.Read());
            Assert.Equal(JsonTokenType.String, reader.TokenType);
            Assert.Equal(content.Expected, reader.GetString());
            Assert.Equal(JsonSerializer.Serialize(content.Expected),
                System.Text.Encoding.UTF8.GetString(encoded.AsSpan(0, checked((int)reader.BytesConsumed))));
        }
        var edit = instructions.IndexOf("Edit that file with old_string=first version, new_string=second version, replace_all=false;", StringComparison.Ordinal);
        Assert.True(positions[0] < edit && edit < positions[1] && positions[1] < positions[2]);
        Assert.Contains("waiting for every result", instructions, StringComparison.Ordinal);
        Assert.Contains("Use no other tools, files, commands, delegation or code execution.", instructions, StringComparison.Ordinal);
        // Require one decoding step before normal tool-call JSON encoding.
        Assert.Contains("Decode each literal exactly once, then use normal JSON encoding for the tool call.", instructions, StringComparison.Ordinal);
        Assert.Contains("Preserve exact Unicode and line endings: A and the outside sentinel use CRLF; B uses LF.", instructions, StringComparison.Ordinal);
    }

    // Authored values over the m2-observed Write/create wrapper and official SDK FileWriteOutput/
    // FileEditOutput definitions. StructuredPatch/GitDiff bodies are outer-kind/bounds-only opaque
    // data here, deliberately inconsistent with file inputs: they never establish content or success.
    private static JsonObject BuiltinMirrorResult(string id, string provenance)
    {
        var frame = JsonSerializer.SerializeToNode(Return(id, "Known original native result."))!.AsObject();
        var mirror = new JsonObject { ["filePath"] = Path.GetFullPath(ClaudeFileSchemaQualification.PathA, Options().Checkout),
            ["originalFile"] = null, ["structuredPatch"] = new JsonArray(), ["userModified"] = false };
        if (provenance == "documented-edit-gitdiff")
        {
            mirror["oldString"] = BuiltinMirrorMarker; mirror["newString"] = BuiltinMirrorMarker; mirror["replaceAll"] = false;
            mirror["originalFile"] = BuiltinMirrorMarker;
        }
        else
        {
            mirror["type"] = provenance == "m2-observed-write-create" ? "create" : "update";
            mirror["content"] = BuiltinMirrorMarker;
            if (provenance != "m2-observed-write-create") { mirror["originalFile"] = BuiltinMirrorMarker; mirror.Remove("userModified"); }
        }
        if (provenance != "m2-observed-write-create")
        {
            mirror["structuredPatch"] = new JsonArray(new JsonObject { [BuiltinMirrorMarker] = BuiltinMirrorMarker });
            mirror["gitDiff"] = new JsonObject { [BuiltinMirrorMarker] = BuiltinMirrorMarker };
        }
        frame["tool_use_result"] = mirror; return frame;
    }
    private static void AssertBuiltinMirrorPrivacy(ClaudeFileSchemaCollector collector)
    {
        Assert.DoesNotContain(BuiltinMirrorMarker, JsonSerializer.Serialize(collector.Export()), StringComparison.Ordinal);
        Assert.DoesNotContain(BuiltinMirrorMarker, collector.ToString(), StringComparison.Ordinal);
    }
}
