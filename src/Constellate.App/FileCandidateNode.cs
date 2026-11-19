using Constellate.Contracts;

namespace Constellate.App;

public enum ReplaySelectionKind { LedgerItem, FileCandidate, ObservedRun, ObservedMember, RecordedTurn }

internal readonly record struct ComposerTarget(ReplaySelectionKind Kind, string Id);

/// <summary>Current operational file observation; never a Revision or a historical event.</summary>
public sealed record FileCandidateNode(
    MindFileCandidate Candidate, string? Key, string? ObservedSourceDigest, string? PublishedSourceDigest,
    string? ObservedNoteDigest, bool? PublicationBlocked, bool IsCurrentNote)
{
    public string Id => Candidate.Id;
    public string SourceId => Candidate.SourceId;
    public bool IsPending => Candidate.State == MindFileCandidateState.Pending;
}
