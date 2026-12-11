using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>
/// A process's file recording stop as its session's observation, and the stops earlier processes left in their run folders, read
/// when a workspace is reopened (issue 2, 11 December 2026: "make it so it can work with a previous timeline").
/// </summary>
public sealed class ClaudeFileCaptureStopsTests : IDisposable
{
    private const string Workspace = "workspace:0123456789abcdef0123456789abcdef";
    private const string Session = "session:00000000000000000000000000000001";
    private readonly string root = Directory.CreateTempSubdirectory("constellate-stops-").FullName;

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    [Fact]
    public void AStopIsItsSessionsObservationInFixedWordsAndReadsBackTheSame()
    {
        var at = DateTimeOffset.Parse("2026-12-10T23:34:39.1234567Z");
        var stop = new ClaudeFileCaptureStop(at, "limit-versions", "InvalidDataException", false, "pre", "Write", 17);
        var observed = stop.Observation("standard-cli-0123456789abcdef0123456789abcdef", Workspace, Session);
        Assert.True(SceneEventValidation.ValidatePayload(observed));
        Assert.Equal((SceneKind.FileCaptureStopped, Observed.Observed, HarnessId.ClaudeCode, Session, at),
            (observed.Kind, observed.How, observed.Harness, observed.Session, observed.At));
        Assert.Equal(FileCaptureStopEvent.Identity("standard-cli-0123456789abcdef0123456789abcdef"), observed.SourceId);
        Assert.Equal(stop, ClaudeFileCaptureStop.From(observed.Payload, at));

        // What the contract does not take is left out, never sent: a stage it does not name is "hook", a message is no name.
        var loose = new ClaudeFileCaptureStop(at, "somewhere", "Could not find 'C:\\secret.txt'", true, "during", "Bash", 0)
            .Observation("standard-cli-0123456789abcdef0123456789abcdef", Workspace, Session);
        Assert.True(SceneEventValidation.ValidatePayload(loose));
        Assert.Equal(new ClaudeFileCaptureStop(at, "hook", null, true, null, null, null), ClaudeFileCaptureStop.From(loose.Payload, at));
        Assert.DoesNotContain("secret", loose.Payload.GetRawText());
        Assert.Null(ClaudeFileCaptureStop.From(JsonSerializer.SerializeToElement(new { Capture = new { stage = "hook" } }), at));
    }

    [Fact]
    public async Task EarlierRunsOfThisWorkspaceWhoseRecordingStoppedAreFoundWithWhyWhenTheHookSaidIt()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(1)); var ct = deadline.Token;
        var said = await RunAsync(Session, Workspace, failed: true, ct);
        var hook = new ClaudeFileCaptureFailure(1, DateTimeOffset.Parse("2026-12-11T00:34:39Z"), "limit-paths", "InvalidDataException",
            false, "pre", "Write", 33);
        await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(said, "file-capture", ClaudeFileCaptureFailure.FileName),
            JsonSerializer.SerializeToUtf8Bytes(hook, ClaudeFileCaptureFiles.Json), ct);
        // A run from before 11 December: the hook marked the stop and said nothing of why.
        var marked = await RunAsync(Session, Workspace, failed: true, ct);
        var when = DateTime.SpecifyKind(DateTime.Parse("2026-12-10T22:10:00"), DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(Path.Combine(marked, "file-capture", "capture.failed"), when);
        // Passed over: a run that recorded to the end, another workspace's run, and a folder whose manifest names another run.
        await RunAsync(Session, Workspace, failed: false, ct);
        await RunAsync(Session, "workspace:ffffffffffffffffffffffffffffffff", failed: true, ct);
        var moved = await RunAsync(Session, Workspace, failed: true, ct);
        var manifest = Path.Combine(moved, "cli-recording", "manifest.json");
        var other = (await File.ReadAllTextAsync(manifest, ct)).Replace(Path.GetFileName(moved), "standard-cli-" + Guid.NewGuid().ToString("N"));
        File.Delete(manifest);
        await ClaudeSubagentHookFiles.WriteNewAsync(manifest, System.Text.Encoding.UTF8.GetBytes(other), ct);

        var found = await ClaudeFileCaptureStops.FindAsync(root, Workspace, ct);
        Assert.Equal(2, found.Count);
        var first = Assert.Single(found, stop => stop.Run == Path.GetFileName(said));
        Assert.Equal((Session, new ClaudeFileCaptureStop(hook.At, "limit-paths", "InvalidDataException", false, "pre", "Write", 33)),
            (first.Session, first.Stop));
        Assert.Equal(FileCaptureStopEvent.Identity(first.Run), first.Identity);
        var second = Assert.Single(found, stop => stop.Run == Path.GetFileName(marked));
        Assert.Equal(new ClaudeFileCaptureStop(new DateTimeOffset(when, TimeSpan.Zero), "hook", null, false, null, null, null), second.Stop);
        Assert.Empty(await ClaudeFileCaptureStops.FindAsync(Path.Combine(root, "missing"), Workspace, ct));
    }

    /// <summary>A run folder as a live run of an owned Claude Code session leaves it, private to its owner: its manifest and its
    /// capture folder.</summary>
    private async Task<string> RunAsync(string session, string workspace, bool failed, CancellationToken ct)
    {
        var live = Path.Combine(root, "run-" + Guid.NewGuid().ToString("N"));
        var run = Path.Combine(live, "owned-briefs", "standard-cli-" + Guid.NewGuid().ToString("N"));
        foreach (var folder in new[] { live, Path.Combine(live, "owned-briefs"), run, Path.Combine(run, "cli-recording"), Path.Combine(run, "file-capture") })
            ClaudeSubagentHookFiles.CreateDirectory(folder);
        var manifest = new CliOutboxManifest(1, run, Path.GetFileName(run), "http://127.0.0.1:1/", workspace, session, "grant");
        await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(run, "cli-recording", "manifest.json"),
            JsonSerializer.SerializeToUtf8Bytes(manifest, SceneEventJson.Options), ct);
        if (failed) await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(run, "file-capture", "capture.failed"), "unconfirmed"u8.ToArray(), ct);
        return run;
    }
}
