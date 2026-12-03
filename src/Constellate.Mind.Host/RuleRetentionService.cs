using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>A captured local action. Its identity and target stay fixed across retries.</summary>
public sealed class RuleRetentionAttempt
{
    internal SceneEvent Event { get; }
    public string SourceId => Event.SourceId;
    public string Revision { get; }
    public bool Pinned { get; }

    internal RuleRetentionAttempt(SceneEvent observed, string revision, bool pinned)
    { Event = observed; Revision = revision; Pinned = pinned; }
}

/// <summary>Owned application actions. This API has no HTTP route or MCP tool.</summary>
public sealed class RuleRetentionService(IMindStore store, string workspace)
{
    public RuleRetentionAttempt Capture(string revision, bool pinned)
    {
        var observed = new SceneEvent(0, MindDispatcher.StableIdentity("rule-retention", workspace, Guid.NewGuid().ToString("N")),
            DateTimeOffset.UtcNow, workspace, null, HarnessId.None, SceneKind.RuleRetentionChanged, Observed.Observed,
            JsonSerializer.SerializeToElement(new { ruleRetentionProtocol = RuleRetentionEvent.Protocol, Revision = new { id = revision }, pinned }));
        SceneEventValidation.ValidatePayload(observed);
        return new(observed, revision, pinned);
    }

    public async Task<RecordedEvent> SaveAsync(RuleRetentionAttempt attempt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        if (attempt.Event.Workspace != workspace)
            throw new MindStoreException(MindStoreError.Forbidden, "Rule retention belongs to another workspace.");
        var saved = await store.RecordAsync(attempt.Event, new(workspace, null, HarnessId.None, RuleRetentionEvent.Owner,
            Observed.Observed, EventCapabilities.RuleRetention | EventCapabilities.HostIdentity), ct).ConfigureAwait(false);
        if (saved.Metadata is not { Projection: ProjectionDisposition.Applied, Export: ExportStatus.NotApplicable } ||
            saved.Event.Seq <= 0 || saved.Receipt.Seq != saved.Event.Seq || saved.Receipt.SourceId != attempt.SourceId ||
            saved.Receipt.Workspace != workspace || saved.Event.SourceId != attempt.SourceId ||
            !saved.Event.At.EqualsExact(attempt.Event.At) ||
            SceneEventJson.CanonicalContent(saved.Event, saved.Event.How) != SceneEventJson.CanonicalContent(attempt.Event, Observed.Observed))
            throw new InvalidDataException("Rule retention receipt does not identify the original action.");
        return saved;
    }
}
