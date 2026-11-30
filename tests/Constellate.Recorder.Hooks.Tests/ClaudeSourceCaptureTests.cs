using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeSourceCaptureTests
{
    [Theory]
    [InlineData("changed")]
    [InlineData("no-result")]
    [InlineData("not-closed")]
    [InlineData("no-bridge")]
    [InlineData("extra")]
    [InlineData("api-changed")]
    [InlineData("invalid-utf8")]
    [InlineData("oversized")]
    public async Task UnconfirmedOrChangedQuiescentBytesCannotProduceAnArtifact(string mutation)
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var options = ClaudeCaptureTests.CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        var path = Path.Combine(launch.WorkspaceDirectory, "ImportBatch.cs"); var expected = Encoding.UTF8.GetBytes("// Unicode café 🌟\r\nclass Literal {}\r\n");
        await File.WriteAllBytesAsync(path, mutation switch { "changed" => Encoding.UTF8.GetBytes("changed"), "invalid-utf8" => [0xff], "oversized" => new byte[1_048_577], _ => expected });
        if (mutation == "extra") await File.WriteAllTextAsync(Path.Combine(launch.WorkspaceDirectory, "SummaryExport.cs"), "unpermitted");
        if (mutation == "api-changed") await File.WriteAllTextAsync(Path.Combine(launch.WorkspaceDirectory, "FixtureApi.md"), "changed");
        await using var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), options.Launch.Binding, sink.Record, TimeSpan.FromSeconds(1));
        var process = new StandardCliResult(StandardCliOutcome.Completed, 0, mutation != "not-closed", true, 0, 0, null, false);
        await Assert.ThrowsAnyAsync<Exception>(() => ClaudeSourceCapture.CaptureAsync(launch, options,
            new("call", path, expected, 1, mutation == "no-result" ? 1 : 2), process, new(mutation != "no-bridge", true, 1, null, false), recorder, default));
        Assert.Empty(sink.Events);
    }

    [Fact]
    public async Task NativeWriteAndQuiescentSnapshotPreserveFullBytesAndExactReceipt()
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var options = ClaudeCaptureTests.CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        var path = Path.Combine(launch.WorkspaceDirectory, "ImportBatch.cs");
        var bytes = new byte[] { 0xef, 0xbb, 0xbf }.Concat(Encoding.UTF8.GetBytes("// café 🌟\r\nclass Unicode {}\r\n")).ToArray();
        await File.WriteAllBytesAsync(path, bytes);
        await using var recorder = new CliEventRecorder(launch.Directory, Path.GetFileName(launch.Directory), options.Launch.Binding, sink.Record, TimeSpan.FromSeconds(1));
        var source = await ClaudeSourceCapture.CaptureAsync(launch, options, new("call", path, bytes, 1, 2),
            new(StandardCliOutcome.Completed, 0, true, true, 0, 0, null, false), new(true, true, 1, null, false), recorder, default);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(source.SnapshotPath)); Assert.Equal(71, source.Digest.Length);
        Assert.Equal(ClaudeSourceCapture.Digest(bytes), source.Digest); Assert.Equal("ImportBatch.cs", source.Event.Payload.GetProperty("Artifact").GetProperty("path").GetString());
        Assert.Equal(source.Recorded.Receipt, Assert.Single(sink.Events).Receipt);
        Assert.DoesNotContain(path, source.Event.Payload.GetRawText(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ClaudeCodingRole.Importer)]
    [InlineData(ClaudeCodingRole.Control)]
    public async Task CompletedWriteCanBeReadBackOnlyWithinTheRolesExactOutput(ClaudeCodingRole role)
    {
        var sink = new ClaudeCaptureTests.RecordingSink();
        var launchOptions = ClaudeCaptureTests.LaunchOptions("coding", key: role == ClaudeCodingRole.Control ? "summary.format" : "import.checkpoint");
        var options = new ClaudeCodingOptions(launchOptions, role, "qualification", "Use only the fixture ABI and the current rule.",
            Encoding.UTF8.GetBytes("Fixture ABI signatures only."), sink.Record,
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>(sink.Events.ToArray())) { ExpectedRevision = ClaudeCaptureTests.Rule };
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        await using var recorder = new CliEventRecorder(launch.Directory, "run:own-source-read", launchOptions.Binding, sink.Record, TimeSpan.FromSeconds(3));
        var protocol = new ClaudeCodingProtocol(launch, options, recorder, Task.CompletedTask); long ordinal = 0;
        Task Feed(object frame) => protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(frame), ++ordinal, DateTimeOffset.UtcNow);
        await Feed(new { type = "system", subtype = "init", session_id = "native:own-source-read", plugins = Array.Empty<object>(),
            tools = options.MindTools.Select(tool => "mcp__constellate__" + tool).Concat(["Read", "Write", "EndConversation"]),
            mcp_servers = new[] { new { name = "constellate", status = "connected" } } });
        await Feed(ClaudeCaptureTests.Use("api", "Read", new { file_path = "FixtureApi.md" }));
        await Feed(ClaudeCaptureTests.Return("api", "Fixture ABI signatures only."));
        if (role == ClaudeCodingRole.Importer)
        {
            await Feed(ClaudeCaptureTests.Use("discover", "mcp__constellate__list_decisions", new { task = "qualification" }));
            await Feed(ClaudeCaptureTests.Return("discover", new[] { new { Key = options.DecisionKey } }));
        }
        await Feed(ClaudeCaptureTests.Use("rule", "mcp__constellate__read_decision", new { key = options.DecisionKey }));
        await Feed(ClaudeCaptureTests.Return("rule", new Packet("packet:own-source-read", [ClaudeCaptureTests.Rule])));
        var path = Path.Combine(launch.WorkspaceDirectory, options.Target!);
        const string content = "// Controlled written source; never executed.\r\nclass Literal {}\r\n";
        await Feed(ClaudeCaptureTests.Use("write", "Write", new { file_path = path, content }));
        await File.WriteAllTextAsync(path, content, new UTF8Encoding(false));
        await Feed(ClaudeCaptureTests.Return("write", "Write completed."));
        var original = Assert.IsType<ClaudeWriteProof>(protocol.Write);
        await Feed(ClaudeCaptureTests.Use("verify", "Read", new { file_path = path })); // The actual j4 follow-up shape.
        await Feed(ClaudeCaptureTests.Return("verify", content));
        Assert.Same(original, protocol.Write);
        await Feed(new { type = "result", subtype = "success", session_id = "native:own-source-read", is_error = false });
        Assert.True(protocol.Complete);
        var captured = await ClaudeSourceCapture.CaptureAsync(launch, options, original,
            new(StandardCliOutcome.Completed, 0, true, true, 0, 0, null, false), new(true, true, 0, true, false), recorder, default);
        Assert.Equal(Encoding.UTF8.GetBytes(content), await File.ReadAllBytesAsync(captured.SnapshotPath));
        Assert.Equal(ClaudeSourceCapture.Digest(original.Bytes), captured.Digest);
        var foreign = role == ClaudeCodingRole.Importer ? "SummaryExport.cs" : "ImportBatch.cs";
        Assert.Throws<InvalidDataException>(() => ClaudeSourceCapture.ResolveReadPath(launch, options, foreign));
        Assert.Throws<InvalidDataException>(() => ClaudeSourceCapture.ResolveReadPath(launch, options, "../outside.cs"));
        var allowed = launch.StartInfo().ArgumentList.SkipWhile(arg => arg != "--allowedTools").Skip(1).TakeWhile(arg => !arg.StartsWith("--", StringComparison.Ordinal)).ToArray();
        Assert.Contains("Read(./" + options.Target + ")", allowed);
        Assert.DoesNotContain("Read(./" + foreign + ")", allowed); Assert.DoesNotContain("Read", allowed);
    }

    [Fact]
    public async Task RedirectedTargetIsRejectedBeforeReadingOrWriting()
    {
        var sink = new ClaudeCaptureTests.RecordingSink(); var options = ClaudeCaptureTests.CodingOptions(sink);
        var launch = await StandardCliLaunch.PrepareCodingAsync(options, default);
        var target = Path.Combine(launch.WorkspaceDirectory, "ImportBatch.cs");
        var outside = Path.Combine(launch.Directory, "outside.cs"); await File.WriteAllTextAsync(outside, "outside");
        try { File.CreateSymbolicLink(target, outside); }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException) { return; } // Symlink privilege is not assumed on Windows.
        Assert.Throws<InvalidDataException>(() => ClaudeSourceCapture.ResolveWritePath(launch, options, target));
        Assert.Throws<InvalidDataException>(() => ClaudeSourceCapture.ResolveReadPath(launch, options, target));
        Assert.Equal("outside", await File.ReadAllTextAsync(outside));
    }
}
