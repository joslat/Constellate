using System.Text.Json;
using System.Collections.ObjectModel;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

public enum ReplayOrigin { AuthoredFixture, StoreRecording, ConnectedLedger }

/// <summary>A presentation read model of canonical observations, never a store or a ledger writer.</summary>
public sealed class ReplayDocument
{
    public IReadOnlyList<SceneEvent> Events { get; }
    public string Workspace { get; }
    public ReplayOrigin Origin { get; } = ReplayOrigin.AuthoredFixture;
    public IReadOnlyList<RecordedEvent> Records { get; } = Array.Empty<RecordedEvent>();
    public RecordedReplayContext? RecordingContext { get; private init; }
    /// <summary>The selected package's original envelopes; replay receipts in Records belong to the new isolated store.</summary>
    public IReadOnlyList<RecordedEvent>? SourceRecording { get; private init; }
    public long LastSequence => Events.Count == 0 ? 0 : Events[^1].Seq;
    private readonly IReadOnlySet<string>? _projectedSources;
    private IReadOnlyDictionary<string, ReadOnlyMemory<byte>>? sourceFiles;
    private SharedMindState? sharedMind;

    private ReplayDocument(IEnumerable<SceneEvent> events, string? emptyWorkspace = null)
    {
        var items = events.ToArray();
        if (items.Length == 0 && emptyWorkspace is null) throw new InvalidDataException("The recording is empty.");
        long previous = 0;
        var sources = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            SceneEventValidation.ValidatePayload(item);
            if (item.Seq <= previous || !sources.Add(item.SourceId))
                throw new InvalidDataException("Recording order or source identity is invalid.");
            if (item.Workspace != items[0].Workspace)
                throw new InvalidDataException("A replay must contain one workspace.");
            previous = item.Seq;
        }
        Events = Array.AsReadOnly(items);
        Workspace = items.Length == 0 ? emptyWorkspace! : items[0].Workspace;
    }

    /// <summary>Store composition retains raw observations but renders domain effects only when applied.</summary>
    public static ReplayDocument FromRecordedEvents(IEnumerable<RecordedEvent> records, ReplayOrigin origin = ReplayOrigin.StoreRecording)
    {
        if (!Enum.IsDefined(origin)) throw new ArgumentOutOfRangeException(nameof(origin));
        return new ReplayDocument(records.ToArray(), origin);
    }

    internal bool HasSameConnectedSnapshot(ReplayDocument other)
    {
        if (Origin != ReplayOrigin.ConnectedLedger || other.Origin != Origin || Workspace != other.Workspace || Records.Count != other.Records.Count) return false;
        for (var i = 0; i < Records.Count; i++)
            if (Records[i].Receipt != other.Records[i].Receipt || Records[i].Metadata != other.Records[i].Metadata ||
                SceneEventJson.Serialize(Records[i].Event) != SceneEventJson.Serialize(other.Records[i].Event)) return false;
        return JsonSerializer.Serialize(sharedMind) == JsonSerializer.Serialize(other.sharedMind);
    }

    internal static ReplayDocument Connected(string workspace, RecordedEvent[] records, SharedMindState? mind = null) =>
        new(records, ReplayOrigin.ConnectedLedger, workspace) { sharedMind = mind is null ? null : CopyMind(mind) };

    internal static ReplayDocument FromPackage(RecordedEvent[] records, RecordedReplayContext context, IReadOnlyList<RecordedEvent> originals,
        IReadOnlyDictionary<string, ReadOnlyMemory<byte>>? sourceFiles = null) => new(records, ReplayOrigin.StoreRecording)
        { RecordingContext = context, SourceRecording = Array.AsReadOnly(originals.ToArray()), sourceFiles = sourceFiles };

    internal ReadOnlyMemory<byte> CapturedSource(ArtifactNode artifact) => RecordingContext?.Artifacts.Any(file => file.ArtifactId == artifact.Id &&
        string.Equals("sha256:" + file.Sha256, artifact.Digest, StringComparison.OrdinalIgnoreCase)) == true
        ? sourceFiles?.GetValueOrDefault(artifact.Id) ?? default : default;

    private static SharedMindState CopyMind(SharedMindState state) => state with
    {
        Sources = Array.AsReadOnly(state.Sources.Select(source => source with { Notes = Array.AsReadOnly(source.Notes.ToArray()) }).ToArray()),
        FileCandidates = Array.AsReadOnly(state.FileCandidates.ToArray()),
        ImportedClaims = Array.AsReadOnly(state.ImportedClaims.Select(imported => imported with
        {
            Claims = imported.Claims with
            {
                Decisions = Array.AsReadOnly(imported.Claims.Decisions.ToArray()),
                Revisions = Array.AsReadOnly(imported.Claims.Revisions.ToArray()),
                Interactions = Array.AsReadOnly(imported.Claims.Interactions.ToArray()),
                Supersedes = Array.AsReadOnly(imported.Claims.Supersedes.ToArray()),
                Derivations = Array.AsReadOnly(imported.Claims.Derivations.ToArray()),
                Notes = Array.AsReadOnly(imported.Claims.Notes.ToArray()),
                Retractions = imported.Claims.Retractions is { } claims ? Array.AsReadOnly(claims.ToArray()) : null
            }
        }).ToArray())
    };

    private ReplayDocument(RecordedEvent[] records, ReplayOrigin origin, string? emptyWorkspace = null) : this(records.Select(item => item.Event), emptyWorkspace)
    {
        Origin = origin;
        Records = Array.AsReadOnly(records);
        _projectedSources = records.Where(item => item.Metadata.Projection == ProjectionDisposition.Applied)
            .Select(item => item.Event.SourceId).ToHashSet(StringComparer.Ordinal);
    }

    public static ReplayDocument FromAuthoredEvents(IEnumerable<SceneEvent> events) => new(events);
    public static ReplayDocument LoadAuthoredFixture(string path) => FromAuthoredLines(File.ReadLines(path));

    public static ReplayDocument FromAuthoredLines(IEnumerable<string> lines)
    {
        var result = new List<SceneEvent>();
        var lineNumber = 0;
        foreach (var line in lines)
        {
            lineNumber++;
            try { result.Add(SceneEventJson.Deserialize(line)); }
            catch (Exception error) when (error is MindStoreException or JsonException)
            {
                throw new InvalidDataException($"Recording line {lineNumber} is invalid; replay stopped.", error);
            }
        }
        return new ReplayDocument(result);
    }

    public IEnumerable<SceneEvent> ProjectedEvents => Events.Where(HasAppliedProjection);

    public bool HasAppliedProjection(SceneEvent item) => IsProjected(item) && SceneEventValidation.ValidatePayload(item);

    private bool IsProjected(SceneEvent item)
    {
        if (item.Kind == SceneKind.RuleRetractionChanged && Origin == ReplayOrigin.AuthoredFixture) return false;
        if (Origin == ReplayOrigin.AuthoredFixture && item.Kind is SceneKind.SessionCommandRequested or SceneKind.SessionCommandObserved)
            return false;
        if (Origin == ReplayOrigin.AuthoredFixture && item.Kind == SceneKind.ToolReturned && item.Payload.TryGetProperty("OverseerCommand", out _))
            return false;
        return _projectedSources?.Contains(item.SourceId) ??
            item.Kind is not (SceneKind.RuleRetentionChanged or SceneKind.TaskCreated or SceneKind.TaskFinished or SceneKind.SessionEndRequested or
                SceneKind.TaskArchiveChanged or SceneKind.TaskContinued or SceneKind.OverseerPermissionChanged);
    }

    public string OriginLabel => Origin switch
    {
        ReplayOrigin.AuthoredFixture => "Authored design preview",
        ReplayOrigin.ConnectedLedger => "Connected ledger",
        _ => "Store recording"
    };

    public string? MetadataSummary(long throughSeq)
    {
        if (Records.Count == 0) return null;
        var items = Records.Where(item => item.Event.Seq <= throughSeq).ToArray();
        return $"{(RecordingContext is null ? "Current metadata" : "Replay metadata")}: {items.Count(item => item.Metadata.Projection == ProjectionDisposition.RawOnly)} raw-only · " +
            $"{items.Count(item => item.Metadata.Late)} late · {items.Count(item => item.Metadata.Export == ExportStatus.Pending)} export pending · " +
            $"{items.Count(item => item.Metadata.Export == ExportStatus.Conflict)} export conflict";
    }

    public ReplayScene At(long seq)
    {
        var scene = new ReplayScene(Workspace);
        foreach (var item in Events.TakeWhile(item => item.Seq <= seq))
            scene.Apply(item, IsProjected(item));
        scene.Runs = ObservedRunProjection.Create(this, scene.Seq);
        scene.Worktrees = WorktreeProjection.Create(this, scene);
        scene.Handovers = ObservedHandovers.At(this, scene.Seq);
        scene.ArtifactCommits = ArtifactCommitProjection.Create(this, scene);
        scene.ToolCalls = ToolCallProjection.Create(this, scene);
        return scene;
    }

    internal ReplayScene LiveAtFence()
    {
        var scene = new ReplayScene(Workspace);
        foreach (var item in Events) scene.Apply(item, IsProjected(item));
        if (sharedMind is not null) scene.Import(sharedMind, ProjectedEvents.ToArray());
        scene.Runs = ObservedRunProjection.Create(this, scene.Seq);
        scene.Worktrees = WorktreeProjection.Create(this, scene);
        scene.Handovers = ObservedHandovers.At(this, scene.Seq);
        scene.ArtifactCommits = ArtifactCommitProjection.Create(this, scene);
        scene.ToolCalls = ToolCallProjection.Create(this, scene);
        return scene;
    }
}

public sealed record RuleNode(string Id, string Key, string? Text, string? Basis, string State,
    DateTimeOffset? At, string? Proposer = null, string? Evidence = null, string? WordsId = null,
    string? Supersedes = null, IReadOnlyList<SharedMindOrigin>? ImportedOrigins = null)
{
    /// <summary>The role of the session that proposed these exact words, when the approved words are identical to
    /// a session's proposal. Null when the owner's sentence differs from every proposal. A label only: the stored
    /// basis is unchanged.</summary>
    internal string? ProposedAsWrittenBy { get; init; }

    /// <summary>The kind of this revision's decision as the ledger recorded it when its key was created (W4); a rule when
    /// none was recorded.</summary>
    internal string Kind { get; init; } = DecisionKind.Rule;

    /// <summary>The rung this item is kept on (W5), as the ledger recorded it: the workspace's, one task's, or a read-only copy
    /// of the owner's personal item.</summary>
    internal string Scope { get; init; } = DecisionScope.Workspace;

    /// <summary>The task an item of scope task is kept for; null otherwise.</summary>
    internal string? Task { get; init; }

    /// <summary>For a personal copy, the home store's item it was copied from; null otherwise.</summary>
    internal string? PersonalItem { get; init; }
}
public sealed record SessionNode(string Id, string? Role, HarnessId Harness, DateTimeOffset Started,
    DateTimeOffset? Ended = null, string? Task = null)
{
    /// <summary>The role a session started from the app's form records (Start session…).</summary>
    internal const string Coding = "Coding";

    /// <summary>For a session whose recorded role is Coding: the place of its recorded start among the workspace's Coding
    /// sessions, from 1. Null for every other role. It is only that order, taken from the recorded starts, so it is the same
    /// in every window, on every reopening and in replay.</summary>
    internal int? Number { get; init; }

    /// <summary>What the screen calls the session: its recorded role, with its number when it has one ("Coding 2"). The role
    /// itself stays as recorded.</summary>
    public string? Name => Number is { } number ? Role + " " + number.ToString(System.Globalization.CultureInfo.InvariantCulture) : Role;
}
internal sealed record TaskCompletion(string Outcome, DateTimeOffset At, IReadOnlyList<TaskEvidenceReference> Evidence);
/// <summary>A session started on a task that already exists: the task it continues and the person's own instruction for it.</summary>
internal sealed record TaskContinuation(string Task, string Instruction, DateTimeOffset At, long Sequence);
internal sealed record TaskArchiveState(bool Archived, string Source, DateTimeOffset At);
/// <summary>One text block an agent wrote while it worked on a turn, as written, in recorded order (see InterimWordsEvent).</summary>
internal sealed record InterimWordsNode(string Id, string Session, string Author, string Text, DateTimeOffset At, long Sequence);
/// <summary>That one process run of a session stopped recording its files, and why, as the session recorded it (issue 2): files
/// that process wrote after <see cref="ClaudeFileCaptureStop.At"/> are not in the ledger.</summary>
internal sealed record CaptureStopNode(string Source, string Session, ClaudeFileCaptureStop Stop, long Sequence);
public sealed record DeliveryNode(string Packet, string Session, string Revision, string Basis, DateTimeOffset At)
{
    internal Guid? OverseerCommand { get; init; }
    internal long? AcknowledgedSequence { get; init; }
    public bool InputAcknowledged => AcknowledgedSequence.HasValue;

    internal bool CanAssociate(ArtifactNode artifact) => artifact.Session == Session &&
        (AcknowledgedSequence is not { } confirmed || confirmed < artifact.ObservationSequence);
}
public sealed record ArtifactNode(string Id, string Path, string Digest, string Session, string? Commit)
{
    internal long ObservationSequence { get; init; }
}
public sealed record CheckNode(string Id, string Artifact, bool Passed, long? Rows, IReadOnlyList<int>? Missing,
    int? FaultRow, string? Boundary, DateTimeOffset At)
{
    internal string? ObservedDigest { get; init; }
    internal bool IsFileDigest => ObservedDigest is not null;
}
public sealed record WordsNode(string Id, string Text, string Author, DateTimeOffset At)
{
    /// <summary>Set with <see cref="RuleNode.ProposedAsWrittenBy"/>: a session proposed this sentence, word for word.</summary>
    internal string? ProposedBy { get; init; }
}

internal sealed record SessionCommandRequest(Guid Id, string Session, string Action, string? Text, Guid? Target,
    string Source, DateTimeOffset At, string? Revision = null, OverseerRuleRead? Overseer = null)
{
    /// <summary>The Overseer's drafted plan follow-up and the permission it was sent under (W3).</summary>
    internal OverseerPlanFollowUp? OverseerPlan { get; init; }
    internal bool ByOverseer => Overseer is not null || OverseerPlan is not null;
    /// <summary>The ledger sequence of the recorded request.</summary>
    internal long Sequence { get; init; }
}
internal sealed record SessionCommandFact(Guid Id, string Fact, string Source, DateTimeOffset At)
{
    /// <summary>For <see cref="SessionCommandEvent.ProcessEnded"/>: what the owner saw of why the process ended, or null.</summary>
    internal string? Reason { get; init; }
}
/// <summary>
/// One recorded act of the owner on the Overseer's standing permission (7 December): a workspace grant with its origin and cap, a
/// workspace revocation, or a stop for one session under the grant it names in <see cref="Previous"/>.
/// </summary>
internal sealed record OverseerPermissionFact(string Source, string Level, bool Granted, string? Origin, int? Cap, string? Session,
    string? Previous, DateTimeOffset At, long Sequence);
internal sealed record RuleRetractionNode(Guid Id, string Revision, string Reason, DateTimeOffset At, long Sequence,
    string? ApprovalSource = null, RuleRetractionReview? Review = null);
internal sealed record RuleRetractionReview(string Repository, string Branch, long PullRequest, string Commit, long ReviewId);

public sealed class ReplayScene(string workspace)
{
    public string Workspace { get; } = workspace;
    public string WorkspaceName { get; private set; } = workspace;
    public string? Task { get; private set; }
    public string? Goal { get; private set; }
    internal Dictionary<string, string> TaskBriefs { get; } = new(StringComparer.Ordinal);
    internal Dictionary<string, TaskCompletion> TaskCompletions { get; } = new(StringComparer.Ordinal);
    /// <summary>The sessions requested on a task that already existed, by session id, each with its own instruction.</summary>
    internal Dictionary<string, TaskContinuation> TaskContinuations { get; } = new(StringComparer.Ordinal);
    internal Dictionary<string, TaskArchiveState> TaskArchives { get; } = new(StringComparer.Ordinal);
    internal bool IsArchivedTask(string? task) => task is not null && TaskArchives.GetValueOrDefault(task)?.Archived == true;

    /// <summary>
    /// The open task, which a new session continues unless the owner starts a new one: of the tasks the owner wrote, the one
    /// whose session started last, while it has no recorded outcome and is not archived. Null when there is none. The
    /// checkpoint demo's task is not one the owner wrote, so it is never offered.
    /// </summary>
    internal string? OpenTask => Sessions.Values.LastOrDefault(session => session.Task is { } task && TaskBriefs.ContainsKey(task) &&
        !TaskCompletions.ContainsKey(task) && !IsArchivedTask(task))?.Task;
    internal Dictionary<string, DateTimeOffset> SessionEndRequests { get; } = new(StringComparer.Ordinal);
    internal Dictionary<Guid, SessionCommandRequest> SessionCommands { get; } = [];
    internal List<SessionCommandFact> SessionCommandFacts { get; } = [];
    internal Dictionary<Guid, RuleRetractionNode> RuleRetractions { get; } = [];
    /// <summary>The owner's recorded grants, revocations and session stops of the Overseer's standing permission, in order.</summary>
    internal List<OverseerPermissionFact> OverseerPermissions { get; } = [];

    /// <summary>The workspace's latest workspace-level permission fact: its grant or its revocation. Null when it has none.</summary>
    internal OverseerPermissionFact? LatestOverseerPermission =>
        OverseerPermissions.LastOrDefault(fact => fact.Level == OverseerPermissionEvent.Workspace);

    /// <summary>The workspace permission in force: "Let the Overseer keep sessions going in this workspace". Null when none is.</summary>
    internal OverseerPermissionFact? OverseerWorkspaceGrant => LatestOverseerPermission is { Granted: true } grant ? grant : null;

    /// <summary>
    /// One cap per session (7 December): how many messages the Overseer sent this session by itself, under the session's own
    /// "Keep going" and under the workspace permission alike, as the ledger records them; up to and including the request
    /// recorded at <paramref name="through"/> when one is given. A message the owner sent with Send is the owner's own and is
    /// not counted.
    /// </summary>
    internal int OverseerSentByItself(string session, long through = long.MaxValue) => SessionCommands.Values.Count(command =>
        command.Session == session && command.OverseerPlan is { Standing: true } && command.Sequence <= through);

    /// <summary>The owner stopped the Overseer for this session under this grant: the narrowest word wins.</summary>
    internal bool OverseerStopped(string session, string grant) => OverseerPermissions.Any(fact =>
        fact.Level == OverseerPermissionEvent.Session && fact.Session == session && fact.Previous == grant);
    public long Seq { get; private set; }
    public DateTimeOffset? At { get; private set; }
    public IReadOnlyList<Observed> Bases => _bases.Order().ToArray();
    public Dictionary<string, RuleNode> Rules { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> Heads { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, SessionNode> Sessions { get; } = new(StringComparer.Ordinal);
    public List<DeliveryNode> Deliveries { get; } = [];
    public Dictionary<string, ArtifactNode> Artifacts { get; } = new(StringComparer.Ordinal);
    public IReadOnlyDictionary<string, IReadOnlyList<ObservedArtifactCommit>> ArtifactCommits { get; internal set; } =
        new ReadOnlyDictionary<string, IReadOnlyList<ObservedArtifactCommit>>(new Dictionary<string, IReadOnlyList<ObservedArtifactCommit>>());
    public Dictionary<string, CheckNode> Checks { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, WordsNode> Words { get; } = new(StringComparer.Ordinal);
    /// <summary>What each session's agent wrote while it worked, in recorded order. Not words of the Timeline's words lane:
    /// those are the turns' final replies and your sentences.</summary>
    internal List<InterimWordsNode> InterimWords { get; } = [];
    /// <summary>Where each session's file recording stopped, one per process run, in recorded order (issue 2). A recording made
    /// before 11 December has none, unless the workspace was reopened with this version while its run folders were still there.</summary>
    internal List<CaptureStopNode> CaptureStops { get; } = [];
    public ObservedRunProjection Runs { get; internal set; } = ObservedRunProjection.Empty;
    public WorktreeProjection Worktrees { get; internal set; } = WorktreeProjection.Empty;
    /// <summary>Recorded tool calls by session: the tool's name, its call id and the facts of its frames, never arguments or output.
    /// A window states them through <see cref="ReplayController.ToolCalls"/>, which knows which processes run.</summary>
    internal ToolCallProjection ToolCalls { get; set; } = ToolCallProjection.Empty;
    public IReadOnlyDictionary<string, ObservedHandover> Handovers { get; internal set; } = new ReadOnlyDictionary<string, ObservedHandover>(new Dictionary<string, ObservedHandover>());
    private readonly Dictionary<string, FileCandidateNode> fileCandidates = new(StringComparer.Ordinal);
    private IReadOnlyDictionary<string, FileCandidateNode>? readOnlyFileCandidates;
    public IReadOnlyDictionary<string, FileCandidateNode> FileCandidates => readOnlyFileCandidates ??= new ReadOnlyDictionary<string, FileCandidateNode>(fileCandidates);
    public HashSet<string> ResolvedCandidates { get; } = new(StringComparer.Ordinal);
    public IEnumerable<RuleNode> PendingProposals => Rules.Values.Where(rule => rule.State == "proposed" &&
        rule.Proposer is not null && Heads.GetValueOrDefault(rule.Key) != rule.Id && !ResolvedCandidates.Contains(rule.Id));
    private readonly HashSet<Observed> _bases = [];
    private readonly Dictionary<string, IReadOnlyList<string>> predecessors = new(StringComparer.Ordinal);
    private readonly HashSet<string> pinnedRules = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> kinds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> taskKeys = new(StringComparer.Ordinal);

    /// <summary>The read-only copies of the owner's personal items in this workspace (W5), by revision id. They are not in
    /// <see cref="Rules"/>: a personal key may also be a workspace key, and the workspace's item is the one that counts.</summary>
    internal Dictionary<string, RuleNode> PersonalRevisions { get; } = new(StringComparer.Ordinal);
    /// <summary>The current personal copy of each key, while the owner's personal mind holds it.</summary>
    internal Dictionary<string, string> PersonalHeads { get; } = new(StringComparer.Ordinal);

    /// <summary>A revision by id: a workspace or task item's, or a personal copy.</summary>
    internal RuleNode? RevisionOf(string id) => Rules.GetValueOrDefault(id) ?? PersonalRevisions.GetValueOrDefault(id);

    /// <summary>The task this key is kept for, when a proposal created it for one task (W5); null for a workspace key.</summary>
    internal string? TaskOf(string key) => taskKeys.GetValueOrDefault(key);

    /// <summary>Local beats general (W5): the key of the workspace's item, or of the given task's own item, that overrides the
    /// personal item of this key; null when no local item with a current revision uses the key.</summary>
    internal string? OverriddenBy(string key, string? task) => Heads.TryGetValue(key, out var head) && Rules.TryGetValue(head, out var local) &&
        (local.Scope != DecisionScope.Task || local.Task == task) ? key : null;

    /// <summary>The personal copies a session of this task is given: the current copy of each key no local item overrides.</summary>
    internal IEnumerable<RuleNode> DeliveredPersonal(string? task) => PersonalHeads
        .Where(pair => OverriddenBy(pair.Key, task) is null && PersonalRevisions.ContainsKey(pair.Value))
        .Select(pair => PersonalRevisions[pair.Value]);

    /// <summary>Sessions that received an earlier copy of this personal key and not its current one.</summary>
    internal IReadOnlyList<SessionNode> PersonalStaleHolders(string key)
    {
        if (!PersonalHeads.TryGetValue(key, out var head)) return [];
        var history = Ancestors(head);
        return Sessions.Values.Where(session =>
            Deliveries.Any(delivery => delivery.Session == session.Id && history.Contains(delivery.Revision)) &&
            !Deliveries.Any(delivery => delivery.Session == session.Id && delivery.Revision == head)).ToArray();
    }
    private int codingStarts;

    public bool IsRulePinned(string revision) => pinnedRules.Contains(revision);

    /// <summary>The kind recorded by the proposal that created this key; a rule when none was recorded (W4).</summary>
    public string KindOf(string key) => kinds.GetValueOrDefault(key) ?? DecisionKind.Rule;

    /// <summary>
    /// A proposal made by a session that the owner started from the app's form, for a task the owner wrote, on a key that
    /// has no head yet. Such a proposal is the person's own statement relayed by the session: it waits for the composer and
    /// needs no check. A proposal against an existing head is a correction, which W4 does not build: it keeps the
    /// evidence gate and any checkpoint-history lock.
    /// </summary>
    internal bool ProposedInChat(RuleNode rule) => rule.Proposer is { } proposer && !Heads.ContainsKey(rule.Key) &&
        Sessions.GetValueOrDefault(proposer)?.Task is { } task && TaskBriefs.ContainsKey(task);

    // Retention keeps a workspace item's revision; an item kept for one task is not pinned (W5).
    internal bool CanRetainRule(string revision) => Rules.TryGetValue(revision, out var rule) && rule.Scope == DecisionScope.Workspace &&
        Heads.TryGetValue(rule.Key, out var head) && (head == revision || Ancestors(head).Contains(revision));

    internal RuleRetractionNode? RuleRetractionFor(string revision) => RuleRetractions.Values
        .Where(item => item.Revision == revision)
        .OrderByDescending(item => item.ApprovalSource is not null).ThenByDescending(item => item.Sequence).FirstOrDefault();

    internal IReadOnlyList<string> Predecessors(string revision) => predecessors.GetValueOrDefault(revision) ?? Array.Empty<string>();

    private void SetPredecessors(string revision, IEnumerable<string> older) =>
        predecessors[revision] = Array.AsReadOnly(older.Order(StringComparer.Ordinal).ToArray());

    internal IReadOnlySet<string> Ancestors(string revision)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal) { revision };
        var pending = new Stack<string>(Predecessors(revision));
        while (pending.TryPop(out var id))
            if (visited.Add(id)) foreach (var older in Predecessors(id)) pending.Push(older);
        visited.Remove(revision);
        return visited;
    }

    internal void Import(SharedMindState state, IReadOnlyList<SceneEvent> canonicalPrefix)
    {
        var composedHeads = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var imported in state.ImportedClaims)
        {
            var source = state.Sources.SingleOrDefault(source => source.Identity.SourceId == imported.SourceId);
            if (source?.Identity.BaselineCommit is not { } commit || source.Identity.Workspace != Workspace)
                throw new InvalidDataException("Imported source scope is unavailable.");
            var graph = imported.Claims;
            // Each immutable source may describe a different historical head/state. Compare only
            // after composing that source with the same actual canonical prefix, never by picking
            // one source's newer-looking claim as current authority.
            var claimed = new ReplayScene(Workspace);
            var revisions = graph.Revisions.ToDictionary(revision => revision.Id, StringComparer.Ordinal);
            foreach (var decision in graph.Decisions)
            {
                claimed.Heads.Add(decision.Key, decision.Head);
                var pending = new Stack<string>(); pending.Push(decision.Head); var visited = new HashSet<string>(StringComparer.Ordinal);
                while (pending.TryPop(out var id))
                {
                    if (!visited.Add(id)) continue;
                    var revision = revisions[id]; var older = graph.Supersedes.Where(edge => edge.Newer == id).Select(edge => edge.Older).ToArray();
                    foreach (var old in older) pending.Push(old);
                    var origin = new SharedMindOrigin(imported.SourceId, commit, imported.SnapshotDigest, imported.ImportId, revision.State);
                    var rule = new RuleNode(id, decision.Key, revision.Text, revision.Basis, revision.State, revision.At,
                        Supersedes: older.Length == 1 ? older[0] : null, ImportedOrigins: Array.AsReadOnly(new[] { origin }));
                    claimed.Rules.Add(id, rule);
                    claimed.SetPredecessors(id, older);
                }
            }
            foreach (var observed in canonicalPrefix) claimed.Apply(observed, true);
            var keys = graph.Decisions.Select(decision => decision.Key).ToHashSet(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                var head = claimed.Heads[key];
                if (composedHeads.TryGetValue(key, out var existingHead) && existingHead != head)
                    throw new InvalidDataException("Imported heads conflict with the canonical prefix.");
                // A baseline-free first InputNeeded is an assumption only for an unimported
                // key. The independently composed imported key may still have its prior head.
                composedHeads[key] = Heads[key] = head;
            }
            foreach (var rule in claimed.Rules.Values.Where(rule => keys.Contains(rule.Key)))
            {
                var known = predecessors.TryGetValue(rule.Id, out var existingOlder);
                if (claimed.predecessors.TryGetValue(rule.Id, out var reportedOlder))
                {
                    if (known && !existingOlder!.SequenceEqual(reportedOlder))
                        throw new InvalidDataException("Imported revision ancestry conflicts with the canonical prefix.");
                    if (!known) SetPredecessors(rule.Id, reportedOlder);
                }
                var older = Predecessors(rule.Id);
                var combined = rule;
                if (Rules.TryGetValue(rule.Id, out var existing))
                {
                    // Imported claims carry no kind. The kind is the ledger's, so it is not compared.
                    if (existing with { ImportedOrigins = null, Supersedes = null, Kind = DecisionKind.Rule } !=
                        rule with { ImportedOrigins = null, Supersedes = null, Kind = DecisionKind.Rule })
                        throw new InvalidDataException("Imported revision claims conflict with the canonical prefix.");
                    var origins = (existing.ImportedOrigins ?? []).Concat(rule.ImportedOrigins ?? []).Distinct().ToArray();
                    combined = rule with { Supersedes = older.Count == 1 ? older[0] : null,
                        ImportedOrigins = origins.Length == 0 ? null : Array.AsReadOnly(origins) };
                }
                Rules[rule.Id] = combined with { Kind = KindOf(rule.Key) };
            }
        }
        foreach (var candidate in state.FileCandidates)
        {
            var source = state.Sources.SingleOrDefault(item => item.Identity.SourceId == candidate.SourceId && item.Identity.Workspace == Workspace);
            var note = source?.Notes.SingleOrDefault(item => item.NoteIdentity == candidate.NoteIdentity);
            var current = note is not null && note.Generation == candidate.NoteGeneration &&
                note.ActiveCandidateId == candidate.Id && note.Resolution is null;
            fileCandidates.Add(candidate.Id, new(candidate, Rules.GetValueOrDefault(candidate.ExpectedHead)?.Key,
                source?.ObservedDigest, source?.PublishedDigest, note?.ObservedContentDigest, source?.PublicationBlocked, current));
        }
    }

    public IReadOnlyList<SessionNode> StaleHolders(string key)
    {
        if (!Heads.TryGetValue(key, out var head)) return [];
        var history = Ancestors(head);
        return Sessions.Values.Where(session =>
            Deliveries.Any(delivery => delivery.Session == session.Id && history.Contains(delivery.Revision)) &&
            !Deliveries.Any(delivery => delivery.Session == session.Id && delivery.Revision == head)).ToArray();
    }

    public IReadOnlyList<string> Trace(string checkId)
    {
        if (!Checks.TryGetValue(checkId, out var check) || !Artifacts.TryGetValue(check.Artifact, out var artifact)) return [];
        // These are recorded associations, not a claim that the model used the rule.
        var paths = Deliveries.Where(item => item.CanAssociate(artifact) &&
                Rules.TryGetValue(item.Revision, out var rule) && rule.WordsId is not null)
            .Select(item => new[] { check.Id, artifact.Id, artifact.Session, item.Packet, item.Revision, Rules[item.Revision].WordsId! })
            .ToArray();
        // The checkpoint UI highlights a unique path; ambiguous associations must not select one arbitrarily.
        return paths.Length == 1 ? paths[0] : [];
    }

    internal void Apply(SceneEvent item, bool project)
    {
        Seq = item.Seq;
        // A file recording stop recorded when a workspace is reopened is filed at its own, older time; the clock does not go back.
        At = item.Kind == SceneKind.FileCaptureStopped && At is { } now && item.At < now ? now : item.At;
        _bases.Add(item.How);
        if (!project || !SceneEventValidation.ValidatePayload(item)) return;
        var p = item.Payload;
        switch (item.Kind)
        {
            case SceneKind.TaskCreated:
                var created = p.GetProperty("Task");
                TaskBriefs.Add(Required(created, "id"), Required(created, "goal"));
                break;
            case SceneKind.TaskContinued:
                TaskContinuations.Add(Required(p.GetProperty("Session"), "id"),
                    new(Required(p.GetProperty("Task"), "id"), Required(p, "instruction"), item.At, item.Seq));
                break;
            case SceneKind.TaskFinished:
                var finished = Required(p.GetProperty("Task"), "id");
                TaskCompletions.Add(finished, new(Required(p, "outcome"), item.At, p.GetProperty("Evidence").EnumerateArray()
                    .Select(reference => new TaskEvidenceReference(Required(reference, "kind"), Required(reference, "id"))).ToArray()));
                break;
            case SceneKind.SessionEndRequested:
                SessionEndRequests.Add(Required(p.GetProperty("Session"), "id"), item.At);
                break;
            case SceneKind.SessionCommandRequested:
                var request = p.GetProperty("Command");
                var commandId = request.GetProperty("id").GetGuid();
                SessionCommands.Add(commandId, new(commandId, Required(p.GetProperty("Session"), "id"), Required(request, "action"),
                    request.TryGetProperty("text", out var commandText) ? commandText.GetString() : null,
                    request.TryGetProperty("target", out var target) && target.ValueKind != JsonValueKind.Null ? target.GetGuid() : null,
                    item.SourceId, item.At, request.TryGetProperty("revision", out var deliveredRule) ? deliveredRule.GetString() : null,
                    request.TryGetProperty("Overseer", out var grant) ? OverseerRuleRead.FromPayload(grant) : null)
                {
                    OverseerPlan = request.TryGetProperty("OverseerPlan", out var drafted) ? OverseerPlanFollowUp.FromPayload(drafted) : null,
                    Sequence = item.Seq
                });
                break;
            case SceneKind.SessionCommandObserved:
                var command = p.GetProperty("Command");
                var observedCommand = command.GetProperty("id").GetGuid();
                var fact = Required(command, "fact");
                SessionCommandFacts.Add(new(observedCommand, fact, item.SourceId, item.At)
                    { Reason = p.TryGetProperty("Ended", out var endedBy) ? Optional(endedBy, "reason") : null });
                if (fact == SessionCommandEvent.InputEcho &&
                    SessionCommands.GetValueOrDefault(observedCommand) is { Revision: { } sentRevision } sentCommand && sentCommand.Session == item.Session)
                    Deliveries.Add(new(SessionCommandEvent.RulePacket(observedCommand), sentCommand.Session, sentRevision, "sent by you", item.At)
                        { AcknowledgedSequence = item.Seq });
                break;
            case SceneKind.TaskArchiveChanged:
                TaskArchives[Required(p.GetProperty("Task"), "id")] = new(p.GetProperty("archived").GetBoolean(), item.SourceId, item.At);
                break;
            case SceneKind.OverseerPermissionChanged:
                OverseerPermissions.Add(new(item.SourceId, Required(p, "level"), p.GetProperty("granted").GetBoolean(), Optional(p, "origin"),
                    p.TryGetProperty("cap", out var permissionCap) ? permissionCap.GetInt32() : null,
                    p.TryGetProperty("Session", out var stopped) ? Required(stopped, "id") : null, Optional(p, "previous"), item.At, item.Seq));
                break;
            case SceneKind.RuleRetentionChanged:
                var retained = Required(p.GetProperty("Revision"), "id");
                if (p.GetProperty("pinned").GetBoolean()) pinnedRules.Add(retained);
                else pinnedRules.Remove(retained);
                break;
            case SceneKind.RuleRetractionChanged:
                var retractionId = p.GetProperty("Retraction").GetProperty("id").GetGuid();
                var retractionAction = Required(p, "action");
                if (retractionAction == RuleRetractionEvent.Propose)
                    RuleRetractions.Add(retractionId, new(retractionId, Required(p.GetProperty("Revision"), "id"),
                        Required(p, "reason"), item.At, item.Seq));
                else if (retractionAction == RuleRetractionEvent.Approve && RuleRetractions.TryGetValue(retractionId, out var originalRetraction))
                    RuleRetractions[retractionId] = originalRetraction with { ApprovalSource = item.SourceId };
                else if (retractionAction == RuleRetractionEvent.Activate && RuleRetractions.TryGetValue(retractionId, out var activating) &&
                    activating.ApprovalSource is not null)
                {
                    var review = p.GetProperty("Review");
                    var pull = review.GetProperty("PullRequest");
                    RuleRetractions[retractionId] = activating with
                    {
                        Review = new(Required(pull, "repository"), Required(pull, "branch"), pull.GetProperty("number").GetInt64(),
                            Required(review, "commit"), pull.GetProperty("reviewId").GetInt64())
                    };
                }
                break;
            case SceneKind.SettingsChanged:
                if (p.TryGetProperty("Workspace", out var workspace)) WorkspaceName = Required(workspace, "name");
                if (p.TryGetProperty("Task", out var task)) { Task = Required(task, "id"); Goal = Required(task, "goal"); }
                if (p.TryGetProperty("Revision", out var initial) && p.TryGetProperty("Decision", out var decision))
                {
                    kinds.TryAdd(Required(decision, "key"), DecisionKind.Rule);
                    var node = Rule(initial, Required(decision, "key"));
                    if (!predecessors.ContainsKey(node.Id)) SetPredecessors(node.Id, []);
                    node = node with { ImportedOrigins = Rules.GetValueOrDefault(node.Id)?.ImportedOrigins };
                    Rules[node.Id] = node;
                    Heads[node.Key] = node.Id;
                }
                break;
            case SceneKind.SessionStarted when item.Session is not null:
                var startedRole = Optional(p, "role");
                // Coding sessions are numbered in the order their starts were recorded; a session keeps its number.
                var number = Sessions.GetValueOrDefault(item.Session)?.Number ?? (startedRole == SessionNode.Coding ? ++codingStarts : null);
                Sessions[item.Session] = new SessionNode(item.Session, startedRole, item.Harness, item.At,
                    Task: p.TryGetProperty("Task", out var sessionTask) ? Required(sessionTask, "id") : null) { Number = number };
                break;
            case SceneKind.SessionEnded when item.Session is not null && Sessions.TryGetValue(item.Session, out var ended):
                Sessions[item.Session] = ended with { Ended = item.At };
                break;
            case SceneKind.ToolReturned when p.TryGetProperty("Packet", out var packet) && item.Session is not null:
                var refs = p.GetProperty("Revision");
                foreach (var revision in refs.ValueKind == JsonValueKind.Array ? refs.EnumerateArray().ToArray() : [refs])
                    Deliveries.Add(new DeliveryNode(Required(packet, "id"), item.Session, Required(revision, "id"), Required(p, "basis"), item.At)
                    { OverseerCommand = p.TryGetProperty("OverseerCommand", out var linkedCommand) ? linkedCommand.GetGuid() : null });
                break;
            case SceneKind.FileWritten when item.Session is not null:
                var files = p.GetProperty("Artifact");
                foreach (var file in files.ValueKind == JsonValueKind.Array ? files.EnumerateArray().ToArray() : [files])
                {
                    var node = new ArtifactNode(Required(file, "id"), Required(file, "path"), Required(file, "digest"), item.Session, Optional(file, "commit"))
                        { ObservationSequence = item.Seq };
                    Artifacts[node.Id] = node;
                }
                break;
            case SceneKind.CheckRecorded:
                var check = p.GetProperty("Check");
                var checkNode = new CheckNode(Required(check, "id"), Required(p.GetProperty("Artifact"), "id"), check.GetProperty("passed").GetBoolean(),
                    check.TryGetProperty("rowCount", out var rows) ? rows.GetInt64() : null,
                    check.TryGetProperty("missing", out var missing) ? missing.EnumerateArray().Select(row => row.GetInt32()).ToArray() : null,
                    check.TryGetProperty("faultRow", out var fault) ? fault.GetInt32() : null, Optional(check, "boundary"), check.GetProperty("at").GetDateTimeOffset())
                { ObservedDigest = Optional(check, "observedDigest") };
                Checks[checkNode.Id] = checkNode;
                break;
            case SceneKind.PersonalItemOverlaid:
                var personal = p.GetProperty("Personal");
                var personalKey = Required(personal, "key");
                if (Required(p, "action") == PersonalOverlayEvent.Withdraw) { PersonalHeads.Remove(personalKey); break; }
                var copy = Rule(p.GetProperty("Revision"), personalKey) with
                { Kind = Required(personal, "kind"), Scope = DecisionScope.Personal, Task = null, PersonalItem = Required(personal, "item") };
                var fresh = !PersonalRevisions.ContainsKey(copy.Id);
                if (PersonalHeads.TryGetValue(personalKey, out var earlierCopy) && earlierCopy != copy.Id)
                {
                    // As in the store: a fresh copy keeps the one it replaces behind it; a copy that returns does not.
                    if (fresh) SetPredecessors(copy.Id, [earlierCopy]);
                    if (PersonalRevisions.TryGetValue(earlierCopy, out var replacedCopy))
                        PersonalRevisions[earlierCopy] = replacedCopy with { State = "superseded" };
                }
                var copiedOlder = Predecessors(copy.Id);
                PersonalRevisions[copy.Id] = copy with { Supersedes = copiedOlder.Count == 1 ? copiedOlder[0] : null };
                PersonalHeads[personalKey] = copy.Id;
                break;
            case SceneKind.InputNeeded when p.TryGetProperty("Revision", out var candidate):
                var proposedDecision = p.GetProperty("Decision");
                var proposedKind = Optional(proposedDecision, "kind");
                // A proposal that keeps a new key for one task records that task (W5); the key keeps it.
                if (Optional(proposedDecision, "task") is { } keptFor) taskKeys.TryAdd(Required(proposedDecision, "key"), keptFor);
                var createdKey = kinds.TryAdd(Required(proposedDecision, "key"), proposedKind ?? DecisionKind.Rule);
                var proposed = Rule(candidate, Required(proposedDecision, "key")) with
                { Proposer = Optional(p, "PROPOSED_BY"), Evidence = EvidenceId(p) };
                proposed = proposed with { ImportedOrigins = Rules.GetValueOrDefault(proposed.Id)?.ImportedOrigins,
                    Supersedes = Rules.GetValueOrDefault(proposed.Id)?.Supersedes };
                Rules[proposed.Id] = proposed;
                // An applied first proposal is the installed assumption; later proposals leave HEAD alone. A proposal
                // that created its key with a kind, and any later one while that key has no head, waits for approval.
                if (createdKey && proposedKind is null) Heads.TryAdd(proposed.Key, proposed.Id);
                break;
            case SceneKind.InputAnswered when p.TryGetProperty("Decision", out var approvedDecision):
                kinds.TryAdd(Required(approvedDecision, "key"), DecisionKind.Rule);
                var approved = Rule(p.GetProperty("Revision"), Required(approvedDecision, "key"));
                var words = ReadWords(p.GetProperty("Interaction"));
                Words[words.Id] = words;
                var candidateId = p.TryGetProperty("Candidate", out var candidateRef) ? Required(candidateRef, "id") : approved.Id;
                var oldProposal = Rules.GetValueOrDefault(candidateId);
                // Who worded the sentence: a session's proposal for this rule that holds exactly the approved words.
                // The answered candidate is looked at first, then the rule's other session proposals, oldest first.
                var worded = new[] { oldProposal }.Concat(Rules.Values.Where(rule => rule.Key == approved.Key).OrderBy(rule => rule.At).ThenBy(rule => rule.Id, StringComparer.Ordinal))
                    .FirstOrDefault(rule => rule is { Proposer: not null, WordsId: null } && rule.Text is not null && string.Equals(rule.Text, approved.Text, StringComparison.Ordinal));
                var wordedBy = worded is null ? null : Sessions.GetValueOrDefault(worded.Proposer!)?.Name ?? "a session";
                if (wordedBy is not null) Words[words.Id] = words with { ProposedBy = wordedBy };
                var previousHead = Heads.GetValueOrDefault(approved.Key);
                if (!predecessors.TryGetValue(approved.Id, out var replaced))
                {
                    var prior = previousHead != approved.Id ? previousHead : Optional(p, "SUPERSEDES");
                    if (prior is not null) SetPredecessors(approved.Id, [prior]);
                    replaced = Predecessors(approved.Id);
                }
                approved = approved with { WordsId = words.Id, Supersedes = replaced.Count == 1 ? replaced[0] : null,
                    ImportedOrigins = Rules.GetValueOrDefault(approved.Id)?.ImportedOrigins,
                    Proposer = Optional(p, "PROPOSED_BY") ?? oldProposal?.Proposer, Evidence = EvidenceId(p) ?? oldProposal?.Evidence,
                    ProposedAsWrittenBy = wordedBy };
                ResolvedCandidates.Add(candidateId);
                foreach (var oldId in replaced)
                    if (Rules.TryGetValue(oldId, out var old)) Rules[old.Id] = old with { State = "superseded" };
                Rules[approved.Id] = approved;
                Heads[approved.Key] = approved.Id;
                break;
            case SceneKind.InputAnswered when p.TryGetProperty("Packet", out var sent) && item.Session is not null:
                Deliveries.Add(new DeliveryNode(Required(sent, "id"), item.Session, Required(p.GetProperty("Revision"), "id"), Required(p, "basis"), item.At));
                break;
            case SceneKind.TurnEnded when p.TryGetProperty("Interaction", out var captured):
                var capturedWords = ReadWords(captured);
                Words[capturedWords.Id] = capturedWords;
                break;
            case SceneKind.InterimWordsObserved when item.Session is { } speaker:
                var said = ReadWords(p.GetProperty("Interaction"));
                InterimWords.Add(new(said.Id, speaker, said.Author, said.Text, said.At, item.Seq));
                break;
            case SceneKind.FileCaptureStopped when item.Session is { } stoppedSession && ClaudeFileCaptureStop.From(p, item.At) is { } captureStop:
                CaptureStops.Add(new(item.SourceId, stoppedSession, captureStop, item.Seq));
                break;
        }
    }

    private RuleNode Rule(JsonElement value, string key) => new(Required(value, "id"), key,
        Optional(value, "text"), Optional(value, "basis"), Optional(value, "state") ?? "proposed",
        value.TryGetProperty("at", out var at) ? at.GetDateTimeOffset() : null)
    { Kind = KindOf(key), Scope = TaskOf(key) is null ? DecisionScope.Workspace : DecisionScope.Task, Task = TaskOf(key) };
    private static WordsNode ReadWords(JsonElement value) => new(Required(value, "id"), Required(value, "text"), Required(value, "author"), value.GetProperty("at").GetDateTimeOffset());
    private static string? EvidenceId(JsonElement value) => value.TryGetProperty("SUPPORTED_BY", out var evidence)
        ? evidence.ValueKind == JsonValueKind.String ? evidence.GetString() : evidence.EnumerateArray().FirstOrDefault().ValueKind == JsonValueKind.String ? evidence[0].GetString() : null : null;
    private static string Required(JsonElement value, string name) => value.GetProperty(name).GetString()!;
    private static string? Optional(JsonElement value, string name) => value.TryGetProperty(name, out var item) && item.ValueKind == JsonValueKind.String ? item.GetString() : null;
}
