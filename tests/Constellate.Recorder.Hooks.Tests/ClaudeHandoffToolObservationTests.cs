using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeHandoffTests
{
    [Fact]
    public async Task ToolObservationsDefaultOffAndTrustedSinkNeverEntersSerializedOptions()
    {
        await using var fixture = new Fixture(); var seed = fixture.Options(script: await fixture.Script());
        Assert.Null(seed.ToolObservations);
        var selected = ObservingOptions(seed, (_, _) => throw new InvalidOperationException("unused-observer"));
        Assert.False(JsonSerializer.SerializeToElement(selected).TryGetProperty("ToolObservations", out _));
        await using var run = await ClaudeHandoffRun.PrepareAsync(seed);
        var result = await run.ExecuteAsync();
        Assert.True(result.ReadsCorrelated); Assert.Null(result.ToolObservations);
        Assert.False(Directory.Exists(Path.Combine(run.PrivateDirectory, "tool-observations", "cli-recording")));
    }

    [Fact]
    public async Task ToolObservationsRequireExplicitRawFramePersistenceBeforePreparation()
    {
        await using var fixture = new Fixture();
        var selected = ObservingOptions(fixture.Options(), (_, _) => throw new InvalidOperationException("must-not-send"), persistRaw: false);
        Assert.Throws<InvalidDataException>(selected.Validate);
        Assert.Equal(0, fixture.Starts); Assert.Equal(0, fixture.Ends);
        Assert.False(Directory.Exists(selected.Launch.PrivateParent));
    }

    [Theory]
    [InlineData("read-write-edit")]
    [InlineData("write-read")]
    [InlineData("repeated-read")]
    public async Task ToolObservationsJournalVariedNativePairsAsRawMetadata(string sequence)
    {
        await using var fixture = new Fixture(); var sink = new ClaudeCaptureTests.RecordingSink();
        var options = ObservingOptions(fixture.Options(fileTools: true), sink.Record);
        var recordingRoot = ToolRecordingRoot(fixture);
        await using var recorder = new CliEventRecorder(recordingRoot, "tool-observation-unit", fixture.Binding, sink.Record, TimeSpan.FromSeconds(5));
        var protocol = new ClaudeHandoffProtocol(options, recorder);
        var frames = fixture.Frames(fileTools: true).ToList(); var terminal = frames[^1]; frames.RemoveAt(frames.Count - 1);
        var tools = sequence switch { "read-write-edit" => new[] { "Read", "Write", "Edit" }, "write-read" => new[] { "Write", "Read" }, _ => new[] { "Read", "Read", "Read", "Read" } };
        for (var index = 0; index < tools.Length; index++)
        {
            var tool = tools[index]; var call = "varied-" + index;
            frames.Add(ToolUse(call, tool)); frames.Add(ToolResult(call));
        }
        frames.Add(terminal); await Feed(protocol, frames);
        Assert.True(protocol.Complete); Assert.False(recorder.Unavailable);
        Assert.Equal(4 + 2 * tools.Length, sink.Events.Count);
        var calls = sink.Events.Where(row => row.Event.Kind == SceneKind.ToolCalled).ToArray();
        var returns = sink.Events.Where(row => row.Event.Kind == SceneKind.ToolReturned).ToArray();
        Assert.Equal(2 + tools.Length, calls.Length); Assert.Equal(calls.Length, returns.Length);
        Assert.Equal(calls.Select(row => row.Event.Payload.GetProperty("Cli").GetProperty("toolCallId").GetString()),
            returns.Select(row => row.Event.Payload.GetProperty("Cli").GetProperty("toolCallId").GetString()));
        foreach (var row in sink.Events)
        {
            Assert.Equal(ProjectionDisposition.RawOnly, row.Metadata.Projection);
            Assert.Equal(new[] { "Cli" }, row.Event.Payload.EnumerateObject().Select(property => property.Name));
            var cli = row.Event.Payload.GetProperty("Cli");
            Assert.Equal("tool-observation-unit", cli.GetProperty("run").GetString()); Assert.Equal("native:controlled", cli.GetProperty("nativeSessionId").GetString());
            Assert.True(cli.GetProperty("ordinal").GetInt64() > 1); Assert.Equal(0, cli.GetProperty("blockIndex").GetInt32());
            Assert.StartsWith("sha256:", cli.GetProperty("frameDigest").GetString());
            Assert.DoesNotContain("TOOL_PRIVATE_PAYLOAD", row.Event.Payload.GetRawText());
            Assert.DoesNotContain("content", row.Event.Payload.GetRawText()); Assert.DoesNotContain("input", row.Event.Payload.GetRawText());
            Assert.DoesNotContain("Packet", row.Event.Payload.GetRawText());
        }
        Assert.DoesNotContain(sink.Events, row => row.Event.Kind is SceneKind.TurnStarted or SceneKind.TurnEnded or SceneKind.FileWritten);
        Assert.True(Directory.EnumerateFiles(Path.Combine(recordingRoot, "cli-recording"), "*.receipt.json").Count() == sink.Events.Count);
    }

    [Theory]
    [InlineData("Read")]
    [InlineData("Write")]
    public async Task ToolObservationsRetainMatchedLiteralErrorsWithoutClaimingTaskOrFileSuccess(string tool)
    {
        await using var fixture = new Fixture(); var sink = new ClaudeCaptureTests.RecordingSink();
        await using var recorder = new CliEventRecorder(ToolRecordingRoot(fixture), "tool-observation-error", fixture.Binding, sink.Record, TimeSpan.FromSeconds(5));
        var protocol = new ClaudeHandoffProtocol(ObservingOptions(fixture.Options(fileTools: true), sink.Record), recorder);
        var frames = fixture.Frames(fileTools: true).SkipLast(1).Concat([ToolUse("literal-error", tool), ToolResult("literal-error", error: true)]);
        await Assert.ThrowsAsync<InvalidDataException>(() => Feed(protocol, frames));
        Assert.True(protocol.Failed); Assert.False(protocol.Complete); Assert.Null(protocol.Observation);
        var returned = Assert.Single(sink.Events, row => row.Event.Kind == SceneKind.ToolReturned &&
            row.Event.Payload.GetProperty("Cli").GetProperty("toolCallId").GetString() == "literal-error");
        Assert.Equal(ProjectionDisposition.RawOnly, returned.Metadata.Projection);
        Assert.DoesNotContain(sink.Events, row => row.Event.Kind == SceneKind.FileWritten);
        Assert.DoesNotContain("TOOL_PRIVATE_PAYLOAD", returned.Event.Payload.GetRawText());
    }

    [Theory]
    [InlineData("Read", false)]
    [InlineData("EndConversation", true)]
    public async Task ToolObservationsNeverInventAMissingReturnIncludingEndConversation(string tool, bool existingComplete)
    {
        await using var fixture = new Fixture(); var sink = new ClaudeCaptureTests.RecordingSink();
        await using var recorder = new CliEventRecorder(ToolRecordingRoot(fixture), "tool-observation-pending", fixture.Binding, sink.Record, TimeSpan.FromSeconds(5));
        var protocol = new ClaudeHandoffProtocol(ObservingOptions(fixture.Options(fileTools: true), sink.Record), recorder);
        var frames = fixture.Frames(fileTools: true).ToList(); var terminal = frames[^1]; frames.RemoveAt(frames.Count - 1);
        frames.Add(ToolUse("pending-tool", tool)); frames.Add(terminal);
        if (existingComplete) await Feed(protocol, frames); else await Assert.ThrowsAsync<InvalidDataException>(() => Feed(protocol, frames));
        Assert.Equal(existingComplete, protocol.Complete);
        Assert.Single(sink.Events, row => row.Event.Kind == SceneKind.ToolCalled && row.Event.Payload.GetProperty("Cli").GetProperty("toolCallId").GetString() == "pending-tool");
        Assert.DoesNotContain(sink.Events, row => row.Event.Kind == SceneKind.ToolReturned && row.Event.Payload.GetProperty("Cli").GetProperty("toolCallId").GetString() == "pending-tool");
    }
    [Theory]
    [InlineData("foreign-session")]
    [InlineData("nested")]
    [InlineData("duplicate-call")]
    [InlineData("foreign-return")]
    [InlineData("duplicate-uuid")]
    [InlineData("malformed-content")]
    [InlineData("unsupported-tool")]
    public async Task ToolObservationsKeepExistingScopeIdentityAndShapeRefusals(string fault)
    {
        await using var fixture = new Fixture(); var sink = new ClaudeCaptureTests.RecordingSink();
        await using var recorder = new CliEventRecorder(ToolRecordingRoot(fixture), "tool-observation-refusal", fixture.Binding, sink.Record, TimeSpan.FromSeconds(5));
        var protocol = new ClaudeHandoffProtocol(ObservingOptions(fixture.Options(fileTools: true), sink.Record), recorder);
        var frames = fixture.Frames(fileTools: true).SkipLast(1).ToList();
        var bad = JsonNode.Parse(ToolUse("refused-tool", "Read"))!.AsObject();
        switch (fault)
        {
            case "foreign-session": bad["session_id"] = "native:foreign"; break;
            case "nested": bad["parent_tool_use_id"] = "child-parent"; break;
            case "duplicate-call": bad["message"]!["content"]![0]!["id"] = "native-context"; break;
            case "foreign-return": bad = JsonNode.Parse(ToolResult("refused-tool"))!.AsObject(); break;
            case "duplicate-uuid":
                var first = JsonNode.Parse(ToolUse("allowed-first", "Read"))!; var uuid = Guid.NewGuid().ToString("D");
                first["uuid"] = uuid; frames.Add(first.ToJsonString()); bad["uuid"] = uuid; break;
            case "malformed-content": bad["message"]!["content"] = "TOOL_PRIVATE_PAYLOAD"; break;
            case "unsupported-tool": bad["message"]!["content"]![0]!["name"] = "Bash"; break;
        }
        frames.Add(bad.ToJsonString());
        await Assert.ThrowsAsync<InvalidDataException>(() => Feed(protocol, frames));
        Assert.True(protocol.Failed); Assert.False(protocol.Complete);
        Assert.DoesNotContain(sink.Events, row => row.Event.Payload.GetProperty("Cli").TryGetProperty("toolCallId", out var call) && call.GetString() == "refused-tool");
        Assert.DoesNotContain(sink.Events, row => row.Event.Kind is SceneKind.FileWritten or SceneKind.TurnStarted or SceneKind.TurnEnded);
    }

    [Theory]
    [InlineData("applied")]
    [InlineData("source")]
    [InlineData("content")]
    public async Task ToolObservationsCannotConfirmAPrivilegedOrMismatchedReceipt(string fault)
    {
        await using var fixture = new Fixture(); var sends = 0;
        Task<RecordedEvent> BadReceipt(SceneEvent item, CancellationToken _)
        {
            sends++; var row = ClaudeCaptureTests.RecordingSink.Receipt(item, sends);
            return Task.FromResult(fault switch
            {
                "applied" => row with { Metadata = row.Metadata with { Projection = ProjectionDisposition.Applied } },
                "source" => row with { Receipt = row.Receipt with { SourceId = "foreign-source" } },
                _ => row with { Event = row.Event with { Payload = JsonSerializer.SerializeToElement(new { Cli = new { } }) } }
            });
        }
        await using var recorder = new CliEventRecorder(ToolRecordingRoot(fixture), "tool-observation-receipt", fixture.Binding, BadReceipt, TimeSpan.FromSeconds(5));
        var protocol = new ClaudeHandoffProtocol(ObservingOptions(fixture.Options(), BadReceipt), recorder);
        await Assert.ThrowsAsync<InvalidDataException>(() => Feed(protocol, fixture.Frames()));
        Assert.Equal(1, sends); Assert.True(protocol.Failed); Assert.False(protocol.Complete); Assert.True(recorder.Unavailable);
    }

    [Fact]
    public async Task ToolObservationsOwnedProductionRunUsesRealHelpersHostAndSeparateDeliveries()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, new ToolQuietOutput(), asciiFixture: true,
            productionResultOnly: true, toolObservations: true);
        var seed = fixture.Options((observation, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token));
        var options = ObservingOptions(seed, fixture.ObserveToolAsync, json: true);
        ClaudeHandoffResult result;
        await using (var run = await ClaudeHandoffRun.PrepareAsync(options, ct))
        {
            var original = run.ExecuteAsync(ct); Assert.Same(original, run.ExecuteAsync(ct)); result = await original;
            Assert.True(result.Process is { ChildClosed: true, PipesDrained: true });
            Assert.True(result.Bridge is { OwnedClosed: true }); Assert.True(result.ReadsCorrelated);
            Assert.Equal(3, result.Files!.Versions.Count);
            var tools = Assert.IsAssignableFrom<IReadOnlyList<RecordedEvent>>(result.ToolObservations);
            Assert.Equal(10, tools.Count); Assert.All(tools, row => Assert.Equal(ProjectionDisposition.RawOnly, row.Metadata.Projection));
            var canonical = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
            Assert.Equal(10, canonical.Count(row => row.Event.Payload.TryGetProperty("Cli", out _)));
            Assert.Equal(2, canonical.Count(row => row.Event.Kind == SceneKind.ToolReturned && !row.Event.Payload.TryGetProperty("Cli", out _)));
            foreach (var row in tools) Assert.Contains(canonical, stored => stored.Receipt == row.Receipt &&
                SceneEventJson.Serialize(stored.Event) == SceneEventJson.Serialize(row.Event));
            Assert.DoesNotContain(canonical, row => row.Event.Kind is SceneKind.TurnStarted or SceneKind.TurnEnded);
        }
        var revision = result.Observation!.Reads.Single().Packet.Includes.Single().Id;
        var reopened = await fixture.ReopenAsync(revision, ct);
        foreach (var row in result.ToolObservations!) Assert.Contains(reopened.Events, stored => stored.Receipt == row.Receipt &&
            stored.Metadata.Projection == ProjectionDisposition.RawOnly);
    }

    [Fact]
    public async Task ToolObservationsCancellationJoinsTheOriginalTrustedSinkBeforeEndAndDisposal()
    {
        // An actual owned authored child emits only init + one call, with no result to fabricate.
        // Its receipt is controlled here; real Host/Relate admission is covered by the composition above.
        await using var fixture = new Fixture();
        var script = Path.Combine(fixture.Root, "tool-cancellation.jsonl");
        await File.WriteAllLinesAsync(script, fixture.Frames().Take(2));
        var entered = new TaskCompletionSource<SceneEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var confirmed = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<RecordedEvent> HoldOriginal(SceneEvent observation, CancellationToken _)
        {
            entered.TrySetResult(observation);
            await release.Task; // Deliberately ignores caller cancellation; the owner must retain this original.
            var receipt = ClaudeCaptureTests.RecordingSink.Receipt(observation, 1);
            confirmed.TrySetResult(receipt); return receipt;
        }
        using var cancellation = new CancellationTokenSource();
        await using var run = await ClaudeHandoffRun.PrepareAsync(ObservingOptions(fixture.Options(script: script), HoldOriginal));
        var original = run.ExecuteAsync(cancellation.Token); Task close = Task.CompletedTask;
        try
        {
            var observation = await entered.Task.WaitAsync(TimeSpan.FromSeconds(15));
            Assert.Equal(SceneKind.ToolCalled, observation.Kind);
            cancellation.Cancel(); close = run.DisposeAsync().AsTask();
            Assert.Throws<ObjectDisposedException>(() => { _ = run.ExecuteAsync(); });
            Assert.False(close.IsCompleted); Assert.False(original.IsCompleted); Assert.False(confirmed.Task.IsCompleted);
            Assert.Equal(0, fixture.Ends);
            release.TrySetResult();
            await close.WaitAsync(TimeSpan.FromSeconds(20)); var result = await original;
            Assert.True(original.IsCompletedSuccessfully && close.IsCompletedSuccessfully);
            Assert.True(result.Process is { ChildClosed: true, PipesDrained: true }); Assert.True(result.Bridge is { OwnedClosed: true });
            Assert.True(result.EndRecorded); Assert.Equal(1, fixture.Starts); Assert.Equal(1, fixture.Ends);
            Assert.False(result.ReadsCorrelated); Assert.Null(result.Observation); Assert.Equal("not reported", result.TaskSuccess);
            var tools = Assert.IsAssignableFrom<IReadOnlyList<RecordedEvent>>(result.ToolObservations);
            var retained = Assert.Single(tools); var receipt = await confirmed.Task;
            Assert.Equal(receipt.Receipt, retained.Receipt); Assert.Equal(ProjectionDisposition.RawOnly, retained.Metadata.Projection);
            Assert.Equal(SceneKind.ToolCalled, retained.Event.Kind);
            Assert.Equal("native-context", retained.Event.Payload.GetProperty("Cli").GetProperty("toolCallId").GetString());
            Assert.DoesNotContain(tools, row => row.Event.Kind == SceneKind.ToolReturned);
            var frozen = JsonSerializer.Serialize(tools, SceneEventJson.Options);
            var readOnly = Assert.IsAssignableFrom<IList<RecordedEvent>>(tools);
            Assert.Throws<NotSupportedException>(() => readOnly.Add(retained));
            await run.DisposeAsync(); Assert.Equal(frozen, JsonSerializer.Serialize(result.ToolObservations, SceneEventJson.Options));
        }
        finally { release.TrySetResult(); await run.DisposeAsync(); await original; }
    }
    private static ClaudeHandoffOptions ObservingOptions(ClaudeHandoffOptions seed, ClaudeEventSink sink, bool persistRaw = true, bool? json = null)
    {
        var launch = seed.Launch;
        return new(launch.Executable, launch.Dotnet, launch.BridgeAssembly, launch.PrivateParent, seed.Checkout, seed.TaskId,
            seed.Binding, seed.Handoff, seed.ObserveStarted, seed.ObserveEnded, seed.ReadCanonical, seed.ReadIssuedPacket)
        {
            AllowFileTools = seed.AllowFileTools, FileObservations = seed.FileObservations, ToolObservations = sink,
            BitdeerRoute = seed.BitdeerRoute, ObserveBridge = seed.ObserveBridge, Timeout = seed.Timeout,
            CaptureByteLimit = seed.CaptureByteLimit, ExecutablePrefix = seed.ExecutablePrefix,
            JsonTaskId = json ?? seed.JsonTaskId, PersistRawOutput = persistRaw
        };
    }
    private static string ToolRecordingRoot(Fixture fixture)
    {
        var root = Path.Combine(fixture.Root, "tool-observations"); ClaudeSubagentHookFiles.CreateDirectory(root); return root;
    }
    private static string ToolUse(string call, string tool)
    {
        object input = tool switch
        {
            "Write" => new { file_path = "src/varied.txt", content = "TOOL_PRIVATE_PAYLOAD" },
            "Edit" => new { file_path = "src/varied.txt", old_string = "TOOL_PRIVATE_PAYLOAD", new_string = "different", replace_all = false },
            "EndConversation" => new { }, _ => new { file_path = "src/varied.txt" }
        };
        return JsonSerializer.Serialize(new { type = "assistant", session_id = "native:controlled", message = new
            { content = new[] { new { type = "tool_use", id = call, name = tool, input } } } });
    }
    private static string ToolResult(string call, bool error = false) => JsonSerializer.Serialize(new
    {
        type = "user", session_id = "native:controlled", message = new { content = new[]
            { new { type = "tool_result", tool_use_id = call, is_error = error, content = "TOOL_PRIVATE_PAYLOAD" } } }
    });
    private sealed class ToolQuietOutput : ITestOutputHelper
    { public void WriteLine(string message) { } public void WriteLine(string format, params object[] args) { } }
}
