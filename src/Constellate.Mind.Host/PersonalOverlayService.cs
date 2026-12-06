using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>One captured overlay action. Its identity and content stay fixed across retries.</summary>
public sealed class PersonalOverlayAttempt
{
    internal SceneEvent Event { get; }
    public string SourceId => Event.SourceId;
    public string Key { get; }
    /// <summary>The copied revision, or null for a withdrawal.</summary>
    public string? Revision { get; }

    internal PersonalOverlayAttempt(SceneEvent observed, string key, string? revision)
    { Event = observed; Key = key; Revision = revision; }
}

/// <summary>
/// The personal overlay (W5): the host writes a read-only copy of one of the owner's personal items into this workspace's
/// working store, or withdraws it. Called by the app after the owner opened the live workspace or kept an item as personal.
/// This API has no HTTP route and no MCP tool; a session cannot reach it. The words travel unchanged as parameters.
/// </summary>
public sealed class PersonalOverlayService(IMindStore store, string workspace)
{
    public PersonalOverlayAttempt CaptureCopy(string key, string kind, string item, string revision, string text, DateTimeOffset keptAt)
    {
        var at = DateTimeOffset.UtcNow;
        if (keptAt > at) keptAt = at;
        return Capture(key, revision, at, new
        {
            personalOverlayProtocol = PersonalOverlayEvent.Protocol, action = PersonalOverlayEvent.Copy,
            Personal = new { key, kind, item }, Revision = new { id = revision, text, basis = "user-stated", state = "approved", at = keptAt }
        });
    }

    public PersonalOverlayAttempt CaptureWithdrawal(string key) => Capture(key, null, DateTimeOffset.UtcNow, new
    {
        personalOverlayProtocol = PersonalOverlayEvent.Protocol, action = PersonalOverlayEvent.Withdraw, Personal = new { key }
    });

    private PersonalOverlayAttempt Capture(string key, string? revision, DateTimeOffset at, object payload)
    {
        var observed = new SceneEvent(0, PersonalOverlayEvent.SourcePrefix + Guid.NewGuid().ToString("N"), at, workspace, null, HarnessId.None,
            SceneKind.PersonalItemOverlaid, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        SceneEventValidation.ValidatePayload(observed);
        return new(observed, key, revision);
    }

    public async Task<RecordedEvent> SaveAsync(PersonalOverlayAttempt attempt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        if (attempt.Event.Workspace != workspace)
            throw new MindStoreException(MindStoreError.Forbidden, "The personal overlay belongs to another workspace.");
        var saved = await store.RecordAsync(attempt.Event, new(workspace, null, HarnessId.None, PersonalOverlayEvent.Owner,
            Observed.Observed, EventCapabilities.PersonalOverlay | EventCapabilities.HostIdentity), ct).ConfigureAwait(false);
        if (saved.Metadata is not { Projection: ProjectionDisposition.Applied, Export: ExportStatus.NotApplicable } ||
            saved.Event.Seq <= 0 || saved.Receipt.SourceId != attempt.SourceId || saved.Receipt.Workspace != workspace ||
            SceneEventJson.CanonicalContent(saved.Event, saved.Event.How) != SceneEventJson.CanonicalContent(attempt.Event, Observed.Observed))
            throw new InvalidDataException("The personal overlay receipt does not identify the original action.");
        return saved;
    }
}
