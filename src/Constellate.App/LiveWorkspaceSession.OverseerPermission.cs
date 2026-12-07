using Constellate.Contracts;
using Constellate.Mind.Host;

namespace Constellate.App;

/// <summary>How an act of the owner on the Overseer's standing permission ended.</summary>
internal enum OverseerPermissionStatus { Saved, Unchanged, Refused, Unconfirmed }

/// <summary>
/// The owner's standing permission for the Overseer in this workspace (7 December 2026; see
/// docs/contract-decisions-overseer-standing.md). Every method here is called by the window after an act of the owner, or once
/// when the workspace opens with the owner's general setting on. The host records each act; the mind host's routes and tools,
/// a session and a model have no reference to any of it.
/// </summary>
public sealed partial class LiveWorkspaceSession
{
    private Task<OverseerPermissionStatus>? overseerPermissionTask;

    /// <summary>True while an act on the Overseer's permission is being recorded.</summary>
    internal bool OverseerPermissionPending
    {
        get { lock (sync) return overseerPermissionTask is { IsCompleted: false }; }
    }

    /// <summary>The permission facts the ledger holds now, whatever time the window shows.</summary>
    internal ReplayScene OverseerPermissionsNow()
    {
        var scene = new ReplayScene(Workspace);
        foreach (var item in Controller.Document.ProjectedEvents.Where(item => item.Kind == SceneKind.OverseerPermissionChanged))
            scene.Apply(item, project: true);
        return scene;
    }

    /// <summary>"Let the Overseer keep sessions going in this workspace", given here with the owner's cap.</summary>
    internal Task<OverseerPermissionStatus> GiveOverseerPermissionAsync(int cap, CancellationToken ct = default) =>
        RecordOverseerPermission(now => now.OverseerWorkspaceGrant is { Origin: OverseerPermissionEvent.Here } held && held.Cap == cap ? null
            : host!.OverseerPermission.CaptureGrant(OverseerPermissionEvent.Here, cap, now.LatestOverseerPermission?.Source), ct);

    /// <summary>"Take back": the workspace permission in force ends, in this workspace alone.</summary>
    internal Task<OverseerPermissionStatus> TakeBackOverseerPermissionAsync(CancellationToken ct = default) =>
        RecordOverseerPermission(now => now.OverseerWorkspaceGrant is { } grant ? host!.OverseerPermission.CaptureRevocation(grant.Source) : null, ct);

    /// <summary>"Stop for this session": nothing more is sent to it by itself while the grant in force lasts.</summary>
    internal Task<OverseerPermissionStatus> StopOverseerForSessionAsync(string session, CancellationToken ct = default) =>
        RecordOverseerPermission(now => now.OverseerWorkspaceGrant is { } grant && !now.OverseerStopped(session, grant.Source)
            ? host!.OverseerPermission.CaptureSessionStop(session, grant.Source) : null, ct);

    /// <summary>
    /// The owner's general setting, applied when this workspace opens: one grant with origin "from your general settings",
    /// only for a workspace where the owner starts sessions and that has no permission fact of its own. The store refuses it
    /// once the workspace has one, so it is recorded once and never after a revocation.
    /// </summary>
    internal Task<OverseerPermissionStatus> ApplyGeneralOverseerPermissionAsync(int cap, CancellationToken ct = default) =>
        !SupportsBriefs ? Task.FromResult(OverseerPermissionStatus.Unchanged) :
        RecordOverseerPermission(now => now.LatestOverseerPermission is null
            ? host!.OverseerPermission.CaptureGrant(OverseerPermissionEvent.General, cap, null) : null, ct);

    private Task<OverseerPermissionStatus> RecordOverseerPermission(Func<ReplayScene, OverseerPermissionAttempt?> capture, CancellationToken ct)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            ct.ThrowIfCancellationRequested();
            if (!Controller.IsConnected || !Controller.FeedAvailable)
                throw new InvalidOperationException("The live workspace feed is unavailable.");
            if (overseerPermissionTask is { IsCompleted: false }) throw new InvalidOperationException("An Overseer permission change is still pending.");
            if (capture(OverseerPermissionsNow()) is not { } attempt) return Task.FromResult(OverseerPermissionStatus.Unchanged);
            overseerPermissionTask = Task.Run(() => SaveOverseerPermissionAsync(attempt, ct), CancellationToken.None);
            return overseerPermissionTask;
        }
    }

    private async Task<OverseerPermissionStatus> SaveOverseerPermissionAsync(OverseerPermissionAttempt attempt, CancellationToken ct)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
        try
        {
            await host!.OverseerPermission.SaveAsync(attempt, cancellation.Token).ConfigureAwait(false);
            await ledger!.RefreshAsync(cancellation.Token).ConfigureAwait(false);
            return OverseerPermissionStatus.Saved;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { throw; }
        catch (MindStoreException error) when (error.Error is MindStoreError.NotFound or MindStoreError.Forbidden or MindStoreError.Conflict)
        {
            return OverseerPermissionStatus.Refused;
        }
        catch (Exception error) when (error is not OutOfMemoryException) { return OverseerPermissionStatus.Unconfirmed; }
    }
}
