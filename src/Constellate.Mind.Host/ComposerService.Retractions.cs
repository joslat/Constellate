using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

public sealed class RuleRetractionAttempt
{
    internal RuleRetractionAttempt(SceneEvent observed) => Event = observed;
    internal SceneEvent Event { get; }
    public Guid Id => Event.Payload.GetProperty("Retraction").GetProperty("id").GetGuid();
    public string SourceId => Event.SourceId;
    public bool IsApproval => Event.Payload.GetProperty("action").GetString() == RuleRetractionEvent.Approve;
}

public sealed partial class ComposerService
{
    public RuleRetractionAttempt CaptureRetractionProposal(string revision, string reason)
    {
        var id = Guid.NewGuid();
        var attempt = CaptureRetraction(id, RuleRetractionEvent.Propose,
            new { Retraction = new { id }, action = RuleRetractionEvent.Propose, Revision = new { id = revision }, reason });
        if (attempt.Event.Payload.GetProperty("reason").GetString() != reason)
            throw new MindStoreException(MindStoreError.InvalidInput, "The retraction reason must contain valid Unicode text.");
        return attempt;
    }

    public RuleRetractionAttempt CaptureRetractionApproval(Guid id) =>
        CaptureRetraction(id, RuleRetractionEvent.Approve, new { Retraction = new { id }, action = RuleRetractionEvent.Approve });

    public async Task<RecordedEvent> SaveRetractionAsync(RuleRetractionAttempt attempt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        var item = attempt.Event;
        if (item.Workspace != workspace)
            throw new MindStoreException(MindStoreError.Forbidden, "The retraction belongs to another workspace.");
        var saved = await store.RecordAsync(item, new(workspace, null, HarnessId.None, RuleRetractionEvent.Owner,
            Observed.Observed, EventCapabilities.RuleRetraction | EventCapabilities.HostIdentity), ct).ConfigureAwait(false);
        var exportMatchesAction = attempt.IsApproval
            ? saved.Metadata.Export is ExportStatus.Pending or ExportStatus.Conflict or ExportStatus.Succeeded
            : saved.Metadata.Export == ExportStatus.NotApplicable;
        if (saved.Metadata.Projection != ProjectionDisposition.Applied || !exportMatchesAction ||
            saved.Event.Seq <= 0 || saved.Receipt.Seq != saved.Event.Seq || saved.Receipt.SourceId != item.SourceId ||
            saved.Receipt.Workspace != workspace || saved.Event.SourceId != item.SourceId || saved.Event.Workspace != workspace ||
            !saved.Event.At.EqualsExact(item.At) ||
            SceneEventJson.CanonicalContent(saved.Event, saved.Event.How) != SceneEventJson.CanonicalContent(item, item.How))
            throw new InvalidDataException("The retraction receipt does not identify the original action.");
        return saved;
    }

    private RuleRetractionAttempt CaptureRetraction(Guid id, string action, object payload)
    {
        var item = new SceneEvent(0, RuleRetractionEvent.Source(id, action), DateTimeOffset.UtcNow, workspace, null,
            HarnessId.None, SceneKind.RuleRetractionChanged, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        SceneEventValidation.ValidatePayload(item);
        return new(item);
    }
}
