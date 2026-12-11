using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

/// <summary>
/// File recording stops of earlier process runs, recorded when the workspace is reopened (issue 2, 11 December 2026; the owner:
/// "make it so it can work with a previous timeline"). A process whose recording stopped before the ledger had a kind for it, or
/// whose own record of the stop did not reach the ledger, left <c>capture.failed</c> in its private run folder. When that folder is
/// still on this machine, the stop is recorded now, as that session's observation, at the time the hook marked it, and the
/// Timeline marks it like any other. Nothing is inferred: a run folder that is gone leaves no mark.
/// </summary>
public sealed partial class LiveWorkspaceSession
{
    private Task? earlierCaptureStops;

    /// <summary>Completes when the earlier runs' stops have been read and recorded, or could not be. It never faults.</summary>
    internal Task EarlierCaptureStopsRead => earlierCaptureStops ?? Task.CompletedTask;

    /// <summary>
    /// Before a kept chat's session is opened again, to continue or end it: the reading of earlier stops opens task sessions under
    /// their owner names while it records, and the same session cannot be opened twice.
    /// </summary>
    private async Task AwaitEarlierCaptureStopsAsync()
    {
        try { await EarlierCaptureStopsRead.ConfigureAwait(false); }
        catch (Exception error) when (error is not OutOfMemoryException) { }
    }

    /// <summary>Begins beside the window and never fails the opening; the ledger's reader shows what it records.</summary>
    private void StartEarlierCaptureStops()
    {
        if (Harness != HarnessId.ClaudeCode || ledger?.Controller is not { } controller) return;
        var scene = controller.Scene;
        var recorded = scene.CaptureStops.Select(stop => stop.Source).ToHashSet(StringComparer.Ordinal);
        var tasks = scene.Sessions.Values.Where(session => session.Task is not null && session.Harness == HarnessId.ClaudeCode)
            .ToDictionary(session => session.Id, session => session.Task!, StringComparer.Ordinal);
        if (tasks.Count == 0) return;
        var runsRoot = Path.GetDirectoryName(RunDirectory)!;
        var lifetime = baselineLifetime.Token;
        earlierCaptureStops = Task.Run(() => RecordEarlierCaptureStopsAsync(runsRoot, recorded, tasks, lifetime), CancellationToken.None);
    }

    private async Task RecordEarlierCaptureStopsAsync(string runsRoot, HashSet<string> recorded, Dictionary<string, string> tasks,
        CancellationToken ct)
    {
        try
        {
            var found = await ClaudeFileCaptureStops.FindAsync(runsRoot, Workspace, ct).ConfigureAwait(false);
            var added = 0;
            foreach (var earlier in found)
            {
                if (recorded.Contains(earlier.Identity) || !tasks.TryGetValue(earlier.Session, out var task)) continue;
                try
                {
                    using var scope = host!.ReopenTaskSession(task, earlier.Session);
                    await scope.RecordAsync(earlier.Stop.Observation(earlier.Run, Workspace, earlier.Session), ct).ConfigureAwait(false);
                    added++;
                    // Fixed words only, as the hook wrote them: never a path, the input or an error's message.
                    RunLog.Warn("capture", "failed-earlier", "An earlier process's file recording had stopped; the stop is now in the ledger.",
                        ("session", earlier.Session), ("at", earlier.Stop.At), ("stage", earlier.Stop.Stage), ("exception", earlier.Stop.Exception),
                        ("timedOut", earlier.Stop.TimedOut));
                }
                catch (Exception error) when (error is not OutOfMemoryException && !ct.IsCancellationRequested)
                {
                    RunLog.Warn("capture", "earlier-not-recorded", "An earlier process's file recording stop could not be recorded.",
                        ("session", earlier.Session), ("error", error.GetType().Name));
                }
            }
            if (found.Count > 0)
                RunLog.Info("capture", "earlier", "Earlier processes' file recording stops were read from their run folders.",
                    ("found", found.Count), ("recorded", added));
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            if (!ct.IsCancellationRequested)
                RunLog.Warn("capture", "earlier-unread", "Earlier processes' run folders could not be read.", ("error", error.GetType().Name));
        }
    }
}
