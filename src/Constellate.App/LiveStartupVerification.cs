using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>Headless startup and owned-close verification. Never initializes Avalonia, a dispatcher or a model turn.</summary>
public static class LiveStartupVerification
{
    public static Task<int> RunAsync(LiveWorkspaceOptions options, TextWriter output, TextWriter errors, CancellationToken ct = default)
        => RunAsync(options, output, errors, LiveWorkspaceSession.CreateCodingOwner, ct);

    internal static async Task<int> RunAsync(LiveWorkspaceOptions options, TextWriter output, TextWriter errors,
        Func<LiveCodingInputs, ILiveCodingOwner> codingFactory, CancellationToken ct = default)
    {
        LiveWorkspaceSession? owner = null;
        LiveWorkspaceStatus? startup = null;
        var outcome = "unavailable";
        var disposalReturned = false;
        var partialCleanup = "not reported";
        var exit = 1;
        try
        {
            owner = await LiveWorkspaceSession.OpenAsync(options, action => action(), codingFactory, ct).ConfigureAwait(false);
            startup = owner.Status;
            ct.ThrowIfCancellationRequested();
            outcome = startup.Ready ? "verified" : "unavailable";
            exit = startup.Ready ? 0 : 1;
        }
        catch (OperationCanceledException error) when (ct.IsCancellationRequested)
        { outcome = "cancelled"; exit = 130; if (error.Data["LiveCleanupConfirmed"] is false) partialCleanup = "unconfirmed"; }
        catch (Exception error) when (error is not OutOfMemoryException)
        { outcome = "unavailable"; if (error.Data["LiveCleanupConfirmed"] is false) partialCleanup = "unconfirmed"; }
        finally
        {
            if (owner is not null)
            {
                try { await owner.DisposeAsync().ConfigureAwait(false); disposalReturned = true; }
                catch (Exception error) when (error is not OutOfMemoryException) { outcome = "cleanup-unconfirmed"; exit = 1; }
            }
        }
        var closed = owner?.Status;
        if (closed is not null && !closed.CloseConfirmed(disposalReturned))
        { outcome = "cleanup-unconfirmed"; exit = 1; }
        else if (ct.IsCancellationRequested && exit == 0) { outcome = "cancelled"; exit = 130; }
        // This fixed report contains no registrations, IDs, paths, native/provider text or human words.
        var report = new
        {
            Outcome = outcome, Startup = startup,
            BitdeerClientLimitsConfigured = options.BitdeerRoute?.ClientLimitsEnabled == true,
            Closed = closed is null ? null : new { closed.Ready, DisposalReturned = disposalReturned, closed.Harness, closed.Coding, closed.Recording, closed.Claude },
            PartialStartupCleanup = owner is null ? partialCleanup : "see Closed",
            UiInitialized = false, ModelExecuted = false,
            Notice = "Startup and recording readiness only. No model instruction or approval was sent."
        };
        await output.WriteLineAsync(JsonSerializer.Serialize(report, new JsonSerializerOptions(SceneEventJson.Options) { WriteIndented = true })).ConfigureAwait(false);
        if (exit != 0) await errors.WriteLineAsync("Live startup verification did not complete: " + outcome + ".").ConfigureAwait(false);
        return exit;
    }
}
