using System.Text;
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
        Assert.Equal("outside", await File.ReadAllTextAsync(outside));
    }
}
