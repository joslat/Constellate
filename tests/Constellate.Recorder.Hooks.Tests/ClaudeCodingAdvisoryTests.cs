using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeCodingAdvisoryTests
{
    [Fact]
    public async Task ThinkingHeavyInterleavingRetainsAllFramesWithoutAddingSemanticReceipts()
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var options = ClaudeCaptureTests.CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        await using var recorder = new CliEventRecorder(launch.Directory, "run:advisory", launch.Options.Binding, sink.Record, TimeSpan.FromSeconds(5));
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask);
        var retained = new List<(byte[] Bytes, DateTimeOffset At, bool Advisory)>();
        async Task Feed(object item, bool advisory = false)
        {
            var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(item) + "\r"); var at = DateTimeOffset.UtcNow;
            retained.Add((bytes, at, advisory)); await protocol.AcceptAsync(bytes, retained.Count, at);
        }
        await Feed(Init());
        for (var batch = 0; batch < 3; batch++)
        {
            var before = sink.Events.ToArray();
            for (var index = 0; index < 12; index++)
            {
                var advisory = Thinking();
                if (batch == 2 && index == 11) advisory["timestamp"] = "2026-11-30T12:34:56.123456789+01:00";
                await Feed(advisory, true);
                Assert.Equal(before, sink.Events); // Existing semantic receipts stay exact, with no advisory sink attempt.
            }
            if (batch == 0) await Feed(ClaudeCaptureTests.Use("api", "Read", new { file_path = "FixtureApi.md" }));
            if (batch == 1) await Feed(ClaudeCaptureTests.Return("api", "Fixture ABI signatures only."));
        }
        Assert.Equal(39, recorder.FrameCount); Assert.False(protocol.Failed); Assert.False(protocol.Complete);
        Assert.Equal(new[] { SceneKind.HarnessObserved, SceneKind.HarnessObserved, SceneKind.ToolCalled, SceneKind.HarnessObserved, SceneKind.ToolReturned }, sink.Events.Select(row => row.Event.Kind));
        var journal = Path.Combine(launch.Directory, "cli-recording");
        Assert.Equal(39, Directory.GetFiles(journal, "*.frame").Length);
        Assert.Equal(5, Directory.GetFiles(journal, "*.pending.json").Length); Assert.Equal(5, Directory.GetFiles(journal, "*.receipt.json").Length);
        for (var index = 0; index < retained.Count; index++)
        {
            var (bytes, at, _) = retained[index];
            Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(journal, (index + 1).ToString("D20") + ".frame")));
            var exact = await recorder.RetainFrameAsync(bytes, index + 1, at);
            Assert.Equal("sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes)), exact.Digest);
        }
        var snapshot = Assert.IsType<ClaudeFrameReceiptLatencySnapshot>(recorder.CaptureFrameLatencySnapshot());
        Assert.Equal(39, snapshot.EnteredCallbacks); Assert.Equal(3, snapshot.ConfirmedFrames);
        foreach (var frame in snapshot.Frames.Where(frame => retained[(int)frame.Ordinal - 1].Advisory))
        {
            Assert.Equal(ClaudeFrameReceiptState.TimingUnavailable, frame.State);
            Assert.Empty(frame.Observations); Assert.Null(frame.DurationMilliseconds);
        }
        var receipts = sink.Events.ToArray(); await recorder.FlushAsync();
        Assert.Equal(receipts, sink.Events); Assert.True(recorder.ReceiptsConfirmed);
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("duplicate")]
    [InlineData("uuid")]
    [InlineData("parent")]
    [InlineData("timestamp")]
    public async Task ThinkingStillUsesExistingMetadataAndIdentityRefusals(string fault)
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var options = ClaudeCaptureTests.CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        await using var recorder = new CliEventRecorder(launch.Directory, "run:advisory-invalid", launch.Options.Binding, sink.Record, TimeSpan.FromSeconds(5));
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask); long ordinal = 0;
        Task Feed(object frame) => protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(frame), ++ordinal, DateTimeOffset.UtcNow);
        await Feed(Init());
        var advisory = Thinking();
        switch (fault)
        {
            case "foreign": advisory["session_id"] = "native:foreign"; break;
            case "duplicate": await Feed(advisory); break;
            case "uuid": advisory["uuid"] = "not-a-guid"; break;
            case "parent": advisory["parent_tool_use_id"] = "nested:call"; break;
            case "timestamp": advisory["timestamp"] = 123; break;
        }
        var before = sink.Events.ToArray();
        await Assert.ThrowsAsync<InvalidDataException>(() => Feed(advisory));
        Assert.True(protocol.Failed); Assert.False(protocol.Complete);
        var additional = fault is "foreign" or "duplicate" or "parent" ? 1 : 0;
        Assert.Equal(before.Length + additional, sink.Events.Count);
        Assert.Equal(before, sink.Events.Take(before.Length));
        Assert.All(sink.Events.Skip(before.Length), row => Assert.Equal(SceneKind.HarnessObserved, row.Event.Kind));
        Assert.Equal(ordinal, recorder.FrameCount); // Refusal never drops the original bytes.
    }

    [Theory]
    [InlineData("extension")]
    [InlineData("tokens")]
    [InlineData("before-init")]
    [InlineData("missing-uuid")]
    public async Task NoneligibleThinkingKeepsTheOrdinaryRawRecordingPath(string shape)
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var options = ClaudeCaptureTests.CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        await using var recorder = new CliEventRecorder(launch.Directory, "run:advisory-fallback", launch.Options.Binding, sink.Record, TimeSpan.FromSeconds(5));
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask); long ordinal = 0;
        if (shape != "before-init") await protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(Init()), ++ordinal, DateTimeOffset.UtcNow);
        var advisory = Thinking();
        if (shape == "extension") advisory["unused_metadata"] = true;
        if (shape == "tokens") advisory["estimated_tokens_delta"] = "decorative";
        if (shape == "missing-uuid") advisory.Remove("uuid");
        var before = sink.Events.Count;
        await protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(advisory), ++ordinal, DateTimeOffset.UtcNow);
        var recorded = Assert.Single(sink.Events.Skip(before));
        Assert.Equal(SceneKind.HarnessObserved, recorded.Event.Kind); Assert.Equal(ProjectionDisposition.RawOnly, recorded.Metadata.Projection);
        Assert.False(protocol.Failed); Assert.False(protocol.Complete); Assert.Null(protocol.Write); Assert.Equal(0, protocol.MindReads);
        Assert.Equal(ordinal, recorder.FrameCount);
    }

    [Theory]
    [InlineData("bytes", false)]
    [InlineData("bytes", true)]
    [InlineData("acl", false)]
    [InlineData("acl", true)]
    [InlineData("catalog", false)]
    [InlineData("catalog", true)]
    public async Task AdvisoryTamperIsRejectedBeforeNextSemanticSendOrFinalConfirmation(string mutation, bool final)
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var options = ClaudeCaptureTests.CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        await using var recorder = new CliEventRecorder(launch.Directory, "run:advisory-tamper", launch.Options.Binding, sink.Record, TimeSpan.FromSeconds(5));
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask);
        await protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(Init()), 1, DateTimeOffset.UtcNow);
        await protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(Thinking()), 2, DateTimeOffset.UtcNow);
        var journal = Path.Combine(launch.Directory, "cli-recording"); var path = Path.Combine(journal, "00000000000000000002.frame");
        switch (mutation)
        {
            case "bytes": await File.AppendAllTextAsync(path, " "); break;
            case "catalog": await CliOutboxJournal.WriteNewAsync(Path.Combine(journal, "unpublished.json"), "{}"u8.ToArray()); break;
            case "acl":
                if (OperatingSystem.IsWindows())
                {
                    var info = new FileInfo(path); var acl = System.IO.FileSystemAclExtensions.GetAccessControl(info);
                    acl.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(new System.Security.Principal.SecurityIdentifier("S-1-5-11"),
                        System.Security.AccessControl.FileSystemRights.ReadData, System.Security.AccessControl.AccessControlType.Allow));
                    System.IO.FileSystemAclExtensions.SetAccessControl(info, acl);
                }
                else File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
                break;
        }
        var before = sink.Events.ToArray();
        await Assert.ThrowsAsync<InvalidDataException>(() => final ? recorder.FlushAsync() :
            protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(ClaudeCaptureTests.Use("api", "Read", new { file_path = "FixtureApi.md" })), 3, DateTimeOffset.UtcNow));
        Assert.Equal(before, sink.Events); Assert.True(recorder.Unavailable); Assert.False(recorder.ReceiptsConfirmed);
    }

    private static JsonObject Init()
    {
        var item = JsonNode.Parse(JsonSerializer.Serialize(ClaudeCaptureTests.Init()))!.AsObject();
        item["session_id"] = "native:advisory"; return item;
    }
    private static JsonObject Thinking() => new()
    {
        ["type"] = "system", ["subtype"] = "thinking_tokens", ["session_id"] = "native:advisory", ["uuid"] = Guid.NewGuid().ToString("D"),
        ["estimated_tokens"] = 12, ["estimated_tokens_delta"] = 1
    };
}
