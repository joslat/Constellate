using System.Text.Json.Serialization;

namespace Constellate.Contracts;

public sealed record SessionRef(string Workspace, string Session);
public sealed record EvidenceRef(string Check);
public sealed record InteractionRef(string Id);

public sealed record Revision(
    string Id, string Text, string Basis, string State, DateTimeOffset At, bool IsHead = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SharedMindOrigin? Origin = null)
{
    /// <summary>
    /// The kind of the decision this revision belongs to, as read_decision, list_decisions, propose_revision and the
    /// composer's approval report it. Null where a result does not report it, and in a stored approval snapshot.
    /// A decision written without a kind is a <see cref="DecisionKind.Rule"/>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Kind { get; init; }
}

/// <summary>
/// What a decision holds (W4): a rule, a preference or a practice. A kind is kept only by the proposal that creates its key.
/// Every decision written without one, including every store written before kinds existed, reads as a rule.
/// </summary>
public static class DecisionKind
{
    public const string Rule = "rule";
    public const string Preference = "preference";
    public const string Practice = "practice";

    public static bool IsKnown(string? kind) => kind is Rule or Preference or Practice;

    /// <summary>The stored kind, or a rule when none was stored.</summary>
    public static string Read(string? stored) => stored ?? Rule;
}
public sealed record Packet(string Id, IReadOnlyList<Revision> Includes);

public sealed record StaleHolder(
    string Session, string? Role, string Holds, string Packet,
    IReadOnlyList<string> Produced, IReadOnlyList<bool> Checks);

public sealed record Provenance(
    bool Passed, string Artifact, string Session, string Packet, string Revision,
    string SaidBy, string Words, string? ProposedBy, string? Evidence);

public sealed record DecisionSummary(string Key, Revision Head, string Summary, bool Truncated);

public sealed record RevisionRecipient(string Session, string Packet, string Revision, string Artifact);

/// <summary>Absent supplemental observations remain null, rather than fabricated zero/false values.</summary>
public sealed record Check(
    string Id, bool? Passed = null, int? FaultRow = null, string? Boundary = null,
    long? RowCount = null, IReadOnlyList<int>? Missing = null, DateTimeOffset? At = null)
{
    public const string FileDigestKind = "file-digest";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Kind { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ObservedDigest { get; init; }
}

public sealed record Artifact(string Id, string? Path = null, string? Digest = null, string? Commit = null);
public sealed record Evidence(Check Check, Artifact Artifact);

/// <summary>One durable committed identity. Retrying does not change these fields.</summary>
public sealed record EventReceipt(string Id, string Workspace, string SourceId, long Seq)
{
    public string State => "committed";
}

/// <summary>Mutable recovery/disposition observations do not participate in canonical request equality.</summary>
public sealed record EventMetadata(ProjectionDisposition Projection, ExportStatus Export, bool Late);

public sealed record RecordedEvent(SceneEvent Event, EventReceipt Receipt, EventMetadata Metadata);

/// <summary>NextAfterSeq is null at the current end; subsequent tail reads may reuse the last seen Seq.</summary>
public sealed record EventPage(IReadOnlyList<RecordedEvent> Items, long? NextAfterSeq);

[JsonConverter(typeof(StrictStringEnumConverter<ProjectionDisposition>))]
public enum ProjectionDisposition
{
    [JsonStringEnumMemberName("applied")] Applied,
    [JsonStringEnumMemberName("raw-only")] RawOnly
}

[JsonConverter(typeof(StrictStringEnumConverter<ExportStatus>))]
public enum ExportStatus
{
    [JsonStringEnumMemberName("not-applicable")] NotApplicable,
    [JsonStringEnumMemberName("pending")] Pending,
    [JsonStringEnumMemberName("succeeded")] Succeeded,
    [JsonStringEnumMemberName("conflict")] Conflict
}
