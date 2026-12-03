using System.Text.Json.Serialization;

namespace Constellate.Contracts;

/// <summary>
/// Trusted application lifecycle, implemented by the same workspace-bound store/writer as IMindStore.
/// Never exposed through MCP, recorder ingress or a caller-selected database/query/path.
/// See docs/contract-decisions-mind-restore.md. A data field never grants import/approval authority.
/// </summary>
public interface ISharedMindLifecycle
{
    Task<MindLoadResult> ReconcileMindAsync(MindSnapshot snapshot, MindSourceContext source, CancellationToken ct);
    Task<SharedMindState> ReadSharedMindStateAsync(CancellationToken ct);
}

/// <summary>
/// Verified host bindings, not note attestations. BaselineTree is the selected .mind subtree.
/// Verified unborn HEAD is null/null; known commit without that subtree is commit/null.
/// Neither absence nor a Git error grants historical import authority. Physical paths stay private.
/// </summary>
public sealed record MindSourceIdentity(
    string Workspace, string SourceId, string RepositoryIdentity, string WorktreeIdentity,
    string RelativeMindPath, string? BaselineCommit, string? BaselineTree);

/// <summary>The expected source version distinguishes a new observation from an old immutable retry.</summary>
public sealed record MindSourceContext(MindSourceIdentity Identity, long ExpectedCheckpointVersion);

/// <summary>Keep pinned source claims separate from current edited content. Digests bind the materialized source bytes.</summary>
public sealed record MindSnapshot(
    string BaselineDigest, MindGraph Baseline, string ObservedDigest, MindGraph Observed);

public sealed record MindGraph(
    IReadOnlyList<MindDecisionClaim> Decisions,
    IReadOnlyList<MindRevisionClaim> Revisions,
    IReadOnlyList<MindInteractionClaim> Interactions,
    IReadOnlyList<MindSupersedes> Supersedes,
    IReadOnlyList<MindDerivation> Derivations,
    IReadOnlyList<MindNoteClaim> Notes)
{
    /// <summary>Committed note claims carry proposal content and no live approval or activation authority.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<MindRetractionClaim>? Retractions { get; init; }
}

public sealed record MindDecisionClaim(string Key, string Scope, string Head);
public sealed record MindRevisionClaim(string Id, string Text, string Basis, string State, DateTimeOffset At);
public sealed record MindInteractionClaim(string Id, string Author, string Text, DateTimeOffset At);
public sealed record MindSupersedes(string Newer, string Older);
public sealed record MindDerivation(string Revision, string Interaction);
public sealed record MindRetractionClaim(Guid Id, string Revision, string Reason, DateTimeOffset ApprovedAt);

/// <summary>The label/identity selects an allowed graph record; the filename remains a source projection.</summary>
public sealed record MindNoteClaim(string Label, string Identity, string RelativePath, string ContentDigest);

/// <summary>
/// Immutable imported provenance. OriginalState is a source claim; Revision.State may later supersede through real approval.
/// This record contains no composerWords, capability, live actor, approval receipt or authority selector.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SharedMindOrigin(
    string SourceId, string BaselineCommit, string SnapshotDigest, string ImportId, string OriginalState);

/// <summary>Operational reconciliation receipt, distinct from EventReceipt. It does not allocate a canonical Seq.</summary>
public sealed record MindLoadReceipt(
    string Id, string Workspace, string SourceId, long ExpectedCheckpointVersion,
    string SnapshotDigest, long CheckpointVersion, DateTimeOffset At);

[JsonConverter(typeof(StrictStringEnumConverter<MindLoadDisposition>))]
public enum MindLoadDisposition
{
    Imported, Unchanged, PendingReview
}

/// <summary>Invalid/conflicting input uses MindStoreException; it never returns a successful partial import.</summary>
public sealed record MindLoadResult(
    MindLoadReceipt Receipt, MindLoadDisposition Disposition,
    IReadOnlyList<string> ImportedRevisionIds, IReadOnlyList<string> CandidateIds);

[JsonConverter(typeof(StrictStringEnumConverter<MindFileCandidateState>))]
public enum MindFileCandidateState
{
    Pending, Superseded, Retired, Resolved
}

/// <summary>
/// File-origin operational record, not a proposed Revision or a fabricated Session/Check.
/// Generation changes only for this note's edit episode; approval always creates a fresh real Revision.
/// </summary>
public sealed record MindFileCandidate(
    string Id, string SourceId, string NoteIdentity, long NoteGeneration, string ExpectedHead,
    string ProposedText, string TextDigest, MindFileCandidateState State,
    string? ResultRevision, string? Interaction);

/// <summary>Keep resolution of unpublished bytes so unrelated note edits cannot reopen an approved candidate.</summary>
public sealed record MindNoteResolution(
    string CandidateId, long NoteGeneration, string ObservedContentDigest,
    string ResultRevision, string Interaction);

public sealed record MindNoteCheckpoint(
    string NoteIdentity, long Generation, string ObservedContentDigest, string? PublishedContentDigest,
    string? ActiveCandidateId, MindNoteResolution? Resolution);

/// <summary>Observed dirty bytes never become a publication grant. A blocked intent stays attached to this source.</summary>
public sealed record MindSourceCheckpoint(
    MindSourceIdentity Identity, long Version, string PublishedDigest, string ObservedDigest,
    IReadOnlyList<MindNoteCheckpoint> Notes, bool PublicationBlocked);

public sealed record ImportedMindClaims(string SourceId, string ImportId, string SnapshotDigest, MindGraph Claims);

/// <summary>
/// Consistent current-live snapshot at CanonicalSeq. Never overlay it onto historical Replay.
/// Includes current candidates and unresolved/unpublished resolutions, not a fabricated historical event stream.
/// </summary>
public sealed record SharedMindState(
    long LifecycleVersion, long CanonicalSeq,
    IReadOnlyList<MindSourceCheckpoint> Sources,
    IReadOnlyList<ImportedMindClaims> ImportedClaims,
    IReadOnlyList<MindFileCandidate> FileCandidates);

public static class SharedMindLimits
{
    public const int MaxMaterializedBytes = 8 * 1024 * 1024;
    public const int MaxFiles = 4_096;
    public const int MaxNodes = 10_000;
    public const int MaxEdges = 20_000;
}
