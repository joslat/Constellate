using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>One captured act of the owner on the Overseer's standing permission. Its identity and content stay fixed across retries.</summary>
public sealed class OverseerPermissionAttempt
{
    internal OverseerPermissionAttempt(SceneEvent observed) => Event = observed;

    internal SceneEvent Event { get; }
    public string SourceId => Event.SourceId;
}

/// <summary>
/// The owner's standing permission for the Overseer (7 December 2026; see docs/contract-decisions-overseer-standing.md): a
/// workspace grant, its revocation, or a stop for one session under it. Called by the app after an act of the owner in the
/// window, or once when a workspace opens with the owner's general setting on and no permission fact of its own. This API has
/// no HTTP route and no MCP tool: no session, agent or model can give, change or take back a permission, and the Overseer
/// cannot give itself one.
/// </summary>
public sealed class OverseerPermissionService(IMindStore store, string workspace)
{
    /// <summary>"Let the Overseer keep sessions going in this workspace", with the follow-ups it carries for a session before the
    /// Overseer stops and asks the owner (the contract's cap; there is no limit on messages since 8 December).</summary>
    public OverseerPermissionAttempt CaptureGrant(string origin, int cap, string? previous) => Capture(new
    {
        overseerPermissionProtocol = OverseerPermissionEvent.Protocol, level = OverseerPermissionEvent.Workspace, granted = true,
        origin, cap, previous
    });

    /// <summary>"Take back": the workspace permission in force ends.</summary>
    public OverseerPermissionAttempt CaptureRevocation(string previous) => Capture(new
    {
        overseerPermissionProtocol = OverseerPermissionEvent.Protocol, level = OverseerPermissionEvent.Workspace, granted = false, previous
    });

    /// <summary>"Stop for this session": the Overseer sends nothing more to this session under the grant in force.</summary>
    public OverseerPermissionAttempt CaptureSessionStop(string session, string grant) => Capture(new
    {
        overseerPermissionProtocol = OverseerPermissionEvent.Protocol, level = OverseerPermissionEvent.Session, granted = false,
        Session = new { id = session }, previous = grant
    });

    private OverseerPermissionAttempt Capture(object payload)
    {
        var observed = new SceneEvent(0, OverseerPermissionEvent.NewSource(), DateTimeOffset.UtcNow, workspace, null, HarnessId.None,
            SceneKind.OverseerPermissionChanged, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        SceneEventValidation.ValidatePayload(observed);
        return new(observed);
    }

    public async Task<RecordedEvent> SaveAsync(OverseerPermissionAttempt attempt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        if (attempt.Event.Workspace != workspace)
            throw new MindStoreException(MindStoreError.Forbidden, "The Overseer permission belongs to another workspace.");
        var saved = await store.RecordAsync(attempt.Event, new(workspace, null, HarnessId.None, OverseerPermissionEvent.Owner,
            Observed.Observed, EventCapabilities.OverseerPermission | EventCapabilities.HostIdentity), ct).ConfigureAwait(false);
        if (saved.Metadata is not { Projection: ProjectionDisposition.Applied, Export: ExportStatus.NotApplicable } ||
            saved.Event.Seq <= 0 || saved.Receipt.SourceId != attempt.SourceId || saved.Receipt.Workspace != workspace ||
            SceneEventJson.CanonicalContent(saved.Event, saved.Event.How) != SceneEventJson.CanonicalContent(attempt.Event, Observed.Observed))
            throw new InvalidDataException("The Overseer permission receipt does not identify the original action.");
        return saved;
    }
}
