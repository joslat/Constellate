using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>A process run of a workspace session whose file recording stopped, as its private run folder still shows.</summary>
public sealed record ClaudeEarlierCaptureStop(string Session, string Run, ClaudeFileCaptureStop Stop)
{
    public string Identity => FileCaptureStopEvent.Identity(Run);
}

/// <summary>
/// The file recording stops that earlier process runs left in their private run folders (issue 2, 11 December 2026). A run whose
/// hook stopped it wrote <c>capture.failed</c>; since 11 December the hook also writes why. A workspace reopened with this version
/// can so mark a stop that happened before the ledger had a kind for it, or that the ledger missed. Read only: nothing is changed.
/// </summary>
public static class ClaudeFileCaptureStops
{
    /// <summary>At most this many run folders are read, the newest, so a long-lived install cannot make an open slow.</summary>
    internal const int MaxRuns = 512;

    /// <summary>
    /// Each run of <paramref name="workspace"/> under <paramref name="runsRoot"/> whose file recording stopped. A run folder that
    /// is not one Constellate made, or that names another workspace, is passed over.
    /// </summary>
    public static async Task<IReadOnlyList<ClaudeEarlierCaptureStop>> FindAsync(string runsRoot, string workspace, CancellationToken ct)
    {
        var found = new List<ClaudeEarlierCaptureStop>();
        if (!Directory.Exists(runsRoot)) return found;
        var runs = new List<(string Path, DateTime Created)>();
        foreach (var liveRun in Directory.EnumerateDirectories(runsRoot, "run-*"))
        {
            var briefs = Path.Combine(liveRun, "owned-briefs");
            if (!IsRun(liveRun, "run-") || !Directory.Exists(briefs)) continue;
            try
            {
                foreach (var run in Directory.EnumerateDirectories(briefs, "standard-cli-*"))
                    if (IsRun(run, "standard-cli-")) runs.Add((run, Directory.GetCreationTimeUtc(run)));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
        foreach (var (run, _) in runs.OrderByDescending(item => item.Created).Take(MaxRuns).OrderBy(item => item.Created))
        {
            ct.ThrowIfCancellationRequested();
            if (await ReadAsync(run, workspace, ct).ConfigureAwait(false) is { } stop) found.Add(stop);
        }
        return found;
    }

    private static async Task<ClaudeEarlierCaptureStop?> ReadAsync(string run, string workspace, CancellationToken ct)
    {
        try
        {
            var capture = Path.Combine(run, "file-capture");
            var failed = Path.Combine(capture, "capture.failed");
            var manifestPath = Path.Combine(run, "cli-recording", "manifest.json");
            if (!File.Exists(failed) || !File.Exists(manifestPath)) return null;
            var manifest = CliOutboxJournal.Read<CliOutboxManifest>(
                await ClaudeFileCaptureFiles.ReadPrivateAsync(manifestPath, 16384, ct).ConfigureAwait(false));
            var name = Path.GetFileName(run);
            if (manifest.Version != 1 || manifest.Workspace != workspace || manifest.Run != name ||
                !ClaudeFileCaptureFiles.Same(manifest.Directory, run) || !IsSession(manifest.Session)) return null;
            return await FromCaptureFolderAsync(capture, ct).ConfigureAwait(false) is { } stop ? new(manifest.Session, name, stop) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or
            System.Text.Json.JsonException or ArgumentException or NotSupportedException) { return null; }
    }

    /// <summary>
    /// The stop the hook marked in a capture folder, read the same way by the live process and by a reopen, so both name the same
    /// stop: why, when the hook said it (since 11 December); else only that it stopped, at the time the hook wrote its marker.
    /// Null when the hook marked nothing. Never throws for the folder's state.
    /// </summary>
    internal static async Task<ClaudeFileCaptureStop?> FromCaptureFolderAsync(string capture, CancellationToken ct)
    {
        var failed = Path.Combine(capture, "capture.failed");
        if (!File.Exists(failed)) return null;
        if (await ClaudeFileCaptureFailure.ReadAsync(capture, ct).ConfigureAwait(false) is { } hook)
            return new(hook.At, hook.Stage, hook.Exception, hook.TimedOut, hook.Phase, hook.Tool, hook.Ordinal);
        DateTimeOffset marked;
        try { marked = new DateTimeOffset(File.GetLastWriteTimeUtc(failed), TimeSpan.Zero); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { marked = DateTimeOffset.UtcNow; }
        return new(marked, "hook", null, false, null, null, null);
    }

    private static bool IsSession(string? value) =>
        value is not null && value.StartsWith("session:", StringComparison.Ordinal) && Guid.TryParseExact(value["session:".Length..], "N", out _);

    private static bool IsRun(string path, string prefix)
    {
        var name = Path.GetFileName(path);
        return name.StartsWith(prefix, StringComparison.Ordinal) && Guid.TryParseExact(name[prefix.Length..], "N", out _);
    }
}
