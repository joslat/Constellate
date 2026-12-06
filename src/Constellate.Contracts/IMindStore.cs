namespace Constellate.Contracts;

/// <summary>
/// The one workspace-bound store port. No operation accepts an arbitrary database, Cypher or driver.
/// Authorization is established by the host before any operation, including a duplicate receipt lookup.
/// </summary>
public interface IMindStore
{
    Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct);

    Task<Revision> ProposeRevisionAsync(
        SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct);

    // The same operation with a kind (W4). A kind is kept only when the proposal creates its key, and such a proposal
    // waits for the composer: it installs no assumption. For an existing key the kind is not recorded. Without a kind
    // the operation above runs unchanged. A store that keeps no kinds refuses one rather than drop it.
    Task<Revision> ProposeRevisionAsync(
        SessionRef by, string key, string text, EvidenceRef[] evidence, string? kind, CancellationToken ct) =>
        kind is null ? ProposeRevisionAsync(by, key, text, evidence, ct)
            : throw new MindStoreException(MindStoreError.InvalidInput, "This store does not keep decision kinds.");

    // Composer only. Candidate is a session-proposal Revision or a host-created MindFileCandidate.
    // Retry identity is (bound workspace, candidate id, trusted composer Interaction id).
    // File candidates always create a fresh user-stated Revision; their operational record is not a Revision.
    Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct);

    // Live Seq=0; trusted replay is selected by application configuration, never an event field.
    // Canonical event/receipt are immutable. Current projection/export metadata is separate.
    Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct);

    Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct);
    Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct);

    // null reads all heads in the bound workspace; a supplied task must exist in that workspace.
    Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct);
    Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct);
    Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct);
    Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct);
}
