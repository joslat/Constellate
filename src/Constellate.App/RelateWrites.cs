using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>The three Relate stores the app writes to. Session and task are views of the workspace ledger, not stores.</summary>
internal enum RelateStore { WorkspaceLedger, PersonalStore, SharedMind }

/// <summary>Who caused a write, for the colour of its pulse: a harness's session, you, or neither (a check recorder, a
/// setting).</summary>
internal enum RelateWriteSource { Session, You, Neither }

/// <summary>Which clock a write's time comes from: the ledger's recorded observation of its event, or the moment this
/// window saw the store report the write.</summary>
internal enum RelateWriteClock { Recorded, SeenReported }

/// <summary>One write a Relate store reported done: a committed ledger receipt from the feed, a home-store result, or a
/// shared-mind publication the ledger reports as succeeded. Nothing here is inferred from an attempt. A write whose time
/// was not recorded has none: a replayed publication.</summary>
internal sealed record RelateWrite(RelateStore Store, string Words, DateTimeOffset? At, string? Node = null,
    SceneKind? Observation = null, RelateWriteSource Source = RelateWriteSource.Neither, HarnessId Harness = HarnessId.None,
    bool Replayed = false, bool Late = false, RelateWriteClock Clock = RelateWriteClock.SeenReported)
{
    internal const string TimeNotReported = "time not reported";

    /// <summary>The list's time: hours, minutes and seconds in UTC, or "time not reported".</summary>
    internal string Time => At?.ToUniversalTime().ToString("HH:mm:ss") ?? TimeNotReported;

    /// <summary>What the time means, for its tooltip and for assistive technology.</summary>
    internal string TimeMeaning => At is null ? "The record holds no time for this write."
        : Clock == RelateWriteClock.Recorded ? "Observed at " + Time + " UTC, as the ledger recorded it."
        : "Seen reported by its store at " + Time + " UTC, in this window.";

    internal string StoreName => Store switch
    {
        RelateStore.WorkspaceLedger => "workspace ledger",
        RelateStore.PersonalStore => "your personal store",
        _ => "shared mind"
    };

    /// <summary>The line beside the Relate mark, for example "Relate · workspace ledger · ImportBatch.cs recorded".</summary>
    internal string Line => "Relate · " + StoreName + " · " + Words + (Replayed ? " · replayed" : "") + (Late ? " · filed late" : "");
}

/// <summary>
/// Finds the writes each frame of the controller adds, and keeps the last twenty. A live write is a ledger receipt that
/// was not in the previous connected snapshot, or an approval whose export the ledger now reports as succeeded. A
/// replayed write is a recorded receipt the clock passed while replaying. The first frame is the baseline: what was
/// already in the store when the window opened is not announced as new.
/// </summary>
internal sealed class RelateWriteFeed
{
    internal const int Capacity = 20;
    private readonly List<RelateWrite> recent = [];
    private ReplayDocument? document;
    private long sequence;
    private HashSet<string> unpublished = new(StringComparer.Ordinal);

    /// <summary>Newest first, at most <see cref="Capacity"/>.</summary>
    internal IReadOnlyList<RelateWrite> Recent => recent;

    /// <summary>Adds a write a store reported outside the ledger feed: the home store's result.</summary>
    internal void Add(RelateWrite write)
    {
        recent.Insert(0, write);
        if (recent.Count > Capacity) recent.RemoveRange(Capacity, recent.Count - Capacity);
    }

    /// <summary>The writes this frame adds, oldest first. They are also kept in <see cref="Recent"/>.</summary>
    internal IReadOnlyList<RelateWrite> Observe(ReplayController controller)
    {
        var current = controller.Document;
        var scene = controller.Scene;
        // Most frames change neither the document nor the clock.
        if (ReferenceEquals(document, current) && scene.Seq == sequence) return [];
        var found = new List<RelateWrite>();
        if (document is { } previous && SameSource(previous, current))
        {
            if (!ReferenceEquals(previous, current) && current.Origin == ReplayOrigin.ConnectedLedger)
            {
                var last = previous.LastSequence;
                var fresh = current.Records.Where(record => record.Event.Seq > last).ToArray();
                var published = current.Records.Where(record => record.Metadata.Export == ExportStatus.Succeeded &&
                    (record.Event.Seq > last || unpublished.Contains(record.Receipt.Id))).ToArray();
                if (fresh.Length + published.Length > 0)
                {
                    // Words come from the latest frame of the store, whatever moment the clock shows. The record holds no
                    // publication time, so a publication is timed when this window saw the feed report it.
                    var latest = scene.Seq == current.LastSequence ? scene : current.At(current.LastSequence);
                    var reported = DateTimeOffset.UtcNow;
                    foreach (var record in fresh)
                    {
                        found.Add(Describe(record, Moment(current, record, latest), replayed: false));
                        if (published.Contains(record)) found.Add(Published(record, latest, reported, replayed: false));
                    }
                    found.AddRange(published.Where(record => !fresh.Contains(record)).Select(record => Published(record, latest, reported, replayed: false)));
                }
            }
            // The clock passed recorded writes while replaying; a return to the latest moment is not a pass.
            else if (controller.IsReplay && scene.Seq > sequence && ReferenceEquals(previous, current))
                foreach (var record in current.Records.Where(record => record.Event.Seq > sequence && record.Event.Seq <= scene.Seq))
                {
                    found.Add(Describe(record, Moment(current, record, scene), replayed: true));
                    // The record holds no publication time, and none is made up for it.
                    if (record.Metadata.Export == ExportStatus.Succeeded) found.Add(Published(record, scene, null, replayed: true));
                }
        }
        if (!ReferenceEquals(document, current))
            unpublished = current.Records.Where(record => record.Metadata.Export is ExportStatus.Pending or ExportStatus.Conflict)
                .Select(record => record.Receipt.Id).ToHashSet(StringComparer.Ordinal);
        document = current;
        sequence = scene.Seq;
        foreach (var write in found) Add(write);
        return found;
    }

    /// <summary>A proposal is described as it stood when it was written: waiting, or installed as the first revision.</summary>
    private static ReplayScene Moment(ReplayDocument document, RecordedEvent record, ReplayScene later) =>
        record.Event.Kind == SceneKind.InputNeeded && later.Seq != record.Event.Seq ? document.At(record.Event.Seq) : later;

    private static bool SameSource(ReplayDocument a, ReplayDocument b) => a.Workspace == b.Workspace && a.Origin == b.Origin &&
        ReferenceEquals(a.RecordingContext, b.RecordingContext);

    /// <summary>The shared mind's write: an approved rule, or an approved retraction note, published to .mind.</summary>
    internal static RelateWrite Published(RecordedEvent record, ReplayScene scene, DateTimeOffset? at, bool replayed)
    {
        var item = record.Event;
        var revision = Reference(item.Payload, "Revision");
        var key = revision is not null && scene.Rules.TryGetValue(revision, out var rule) ? rule.Key : Key(item.Payload);
        var words = (item.Kind == SceneKind.RuleRetractionChanged ? "retraction note written" : "rule written") + (key is null ? "" : ": " + key);
        return new(RelateStore.SharedMind, words, at, revision, Source: RelateWriteSource.You, Replayed: replayed);
    }

    /// <summary>One ledger receipt in plain words. Only what the record and the store's frame hold is named; a session
    /// without a reported role says so.</summary>
    internal static RelateWrite Describe(RecordedEvent record, ReplayScene scene, bool replayed)
    {
        var item = record.Event;
        var payload = item.Payload;
        var actor = item.Session is { } id ? scene.Sessions.GetValueOrDefault(id) : null;
        var role = actor?.Name;
        var sessionName = "session " + (role ?? "(role not reported)");
        // What a session did is named inside the session; an observation without one is named alone.
        string Of(string what) => item.Session is null ? what : sessionName + " · " + what;
        // A role names one session ("the Importer"); a numbered one is named as a session ("session Coding 2").
        var recipient = role is null ? "a session whose role is not reported" : actor!.Number is null ? "the " + role : sessionName;
        var source = item.Session is not null && item.Harness is HarnessId.Copilot or HarnessId.ClaudeCode or HarnessId.Codex
            ? RelateWriteSource.Session : RelateWriteSource.Neither;
        RelateWrite Write(string words, string? node = null, SceneKind? observation = null, RelateWriteSource? by = null) =>
            new(RelateStore.WorkspaceLedger, words, item.At, node, observation, by ?? source, item.Harness, replayed, record.Metadata.Late,
                RelateWriteClock.Recorded);
        var sessionNode = item.Session;
        var sessionMark = sessionNode is null ? (SceneKind?)null : SceneKind.SessionStarted;
        // A raw observation was kept as received; it establishes no rule fact, and the line does not suggest one.
        if (record.Metadata.Projection != ProjectionDisposition.Applied)
            return Write(Of(item.Kind == SceneKind.ToolCalled ? "tool call recorded" : "an observation kept without rule facts"), sessionNode, sessionMark);
        var you = RelateWriteSource.You;
        switch (item.Kind)
        {
            case SceneKind.SessionStarted: return Write(sessionName + " started", sessionNode, SceneKind.SessionStarted);
            case SceneKind.SessionEnded: return Write(sessionName + " ended", sessionNode, SceneKind.SessionStarted);
            case SceneKind.SessionContinued: return Write(sessionName + " continued", sessionNode, SceneKind.SessionStarted);
            case SceneKind.TurnStarted: return Write(Of("turn started"), sessionNode, sessionMark);
            case SceneKind.TurnEnded when payload.TryGetProperty("Interaction", out var sentence) && Text(sentence, "author") == "you":
                return Write("your sentence recorded", Text(sentence, "id"), SceneKind.TurnEnded, you);
            case SceneKind.TurnEnded: return Write(Of("turn ended"), sessionNode, sessionMark);
            case SceneKind.InterimWordsObserved: return Write(Of("words while working recorded"), sessionNode, sessionMark);
            case SceneKind.FileCaptureStopped: return Write(Of("file recording stopped"), sessionNode, sessionMark);
            case SceneKind.ToolCalled: return Write(Of("tool call recorded"), sessionNode, sessionMark);
            case SceneKind.ToolReturned when payload.TryGetProperty("Packet", out var packet):
                return Write(recipient + " received " + Revisions(payload, scene), Text(packet, "id"));
            case SceneKind.ToolReturned: return Write(Of("tool result recorded"), sessionNode, sessionMark);
            // The first proposal for a rule is installed as its first revision; a later one waits on you.
            case SceneKind.InputNeeded when Reference(payload, "Revision") is { } proposal:
                return Write(scene.PendingProposals.Any(rule => rule.Id == proposal) ? "a proposal for " + (Key(payload) ?? "a rule") + " is waiting"
                    : scene.Heads.ContainsValue(proposal) ? Installed(proposal, scene, Key(payload))
                    : "a proposal for " + (Key(payload) ?? "a rule") + " recorded", proposal);
            case SceneKind.InputNeeded: return Write(Of("a question recorded"), sessionNode, sessionMark);
            case SceneKind.InputAnswered when payload.TryGetProperty("Decision", out _) && Reference(payload, "Revision") is { } approved:
                return Write(Revision(approved, scene, Key(payload)) + " approved", approved, by: you);
            case SceneKind.InputAnswered when payload.TryGetProperty("Packet", out var sent):
                return Write(recipient + " received " + Revisions(payload, scene), Text(sent, "id"), by: you);
            case SceneKind.InputAnswered: return Write(Of("an answer recorded"), sessionNode, sessionMark, you);
            case SceneKind.FileWritten:
                var files = Items(payload, "Artifact");
                var first = files.Length == 0 ? null : Text(files[0], "id");
                var words = files.Length == 1 && Text(files[0], "path") is { } path
                    ? System.IO.Path.GetFileName(path.Replace('\\', '/')) + " recorded" : files.Length + " file versions recorded";
                return Write(words, first, SceneKind.FileWritten);
            case SceneKind.CheckRecorded:
                var checkId = Text(payload.GetProperty("Check"), "id");
                var check = checkId is null ? null : scene.Checks.GetValueOrDefault(checkId);
                var result = check is null ? "check recorded"
                    : check.IsFileDigest ? check.Passed ? "file digest matches" : "file digest differs"
                    : (check.Passed ? "check passed" : "check failed") + (check.Rows is { } rows ? ", " + rows + " rows" : ", row count not reported");
                return Write(result, checkId, SceneKind.CheckRecorded);
            case SceneKind.RunStarted or SceneKind.RunMemberStarted or SceneKind.RunMemberEnded or SceneKind.RunEnded:
                return Write(Of("sub-agent observation recorded"), sessionNode, sessionMark);
            case SceneKind.SettingsChanged when Reference(payload, "Revision") is { } initial:
                return Write(Installed(initial, scene, Key(payload)), initial);
            case SceneKind.SettingsChanged: return Write("workspace settings recorded");
            case SceneKind.UsageRead: return Write("usage reading recorded");
            case SceneKind.HarnessObserved: return Write("harness observation recorded");
            case SceneKind.WorktreeObserved: return Write("worktree observation recorded");
            case SceneKind.HandoffRequested: return Write(Of("hand-over request recorded"), sessionNode, sessionMark);
            case SceneKind.ArtifactCommitObserved: return Write("file commit recorded");
            case SceneKind.RuleRetentionChanged when Reference(payload, "Revision") is { } pinned:
                var pin = payload.TryGetProperty("pinned", out var flag) && flag.ValueKind == JsonValueKind.True;
                return Write(Revision(pinned, scene, null) + (pin ? " pinned" : " unpinned"), pinned, by: you);
            case SceneKind.PersonalItemOverlaid:
                // The host's copy of one of your personal items, written after you opened the workspace or kept or removed it (W5).
                var personalKey = payload.TryGetProperty("Personal", out var personal) ? Text(personal, "key") : null;
                var withdrawn = payload.TryGetProperty("action", out var overlay) && overlay.GetString() == PersonalOverlayEvent.Withdraw;
                return Write("your personal item " + (personalKey ?? "(key not reported)") + (withdrawn ? " withdrawn here" : " copied in, read-only"),
                    withdrawn ? null : Reference(payload, "Revision"), by: you);
            case SceneKind.TaskCreated: return Write("task " + (Reference(payload, "Task") ?? "(not reported)") + " created", by: you);
            case SceneKind.TaskContinued:
                return Write("your instruction for a new session on task " + (Reference(payload, "Task") ?? "(not reported)") + " recorded", by: you);
            case SceneKind.TaskFinished: return Write("task " + (Reference(payload, "Task") ?? "(not reported)") + " finished");
            case SceneKind.SessionEndRequested:
                var ending = Reference(payload, "Session");
                var endingRole = ending is null ? null : scene.Sessions.GetValueOrDefault(ending)?.Name;
                return Write("end of session " + (endingRole ?? "(role not reported)") + " requested", ending, SceneKind.SessionStarted, you);
            case SceneKind.TaskArchiveChanged:
                var archived = payload.TryGetProperty("archived", out var archive) && archive.ValueKind == JsonValueKind.True;
                return Write("task " + (Reference(payload, "Task") ?? "(not reported)") + (archived ? " archived" : " restored"), by: you);
            case SceneKind.OverseerPermissionChanged:
                // Your standing permission for the Overseer (7 December): given, taken back, or stopped for one session.
                var permissionLevel = Text(payload, "level");
                var given = payload.TryGetProperty("granted", out var grantedFlag) && grantedFlag.ValueKind == JsonValueKind.True;
                var stoppedFor = Reference(payload, "Session");
                return permissionLevel == OverseerPermissionEvent.Session
                    ? Write("the Overseer stopped for " + (stoppedFor is null ? "a session" : scene.Sessions.GetValueOrDefault(stoppedFor)?.Name ?? "a session") +
                        " under your workspace permission", stoppedFor, SceneKind.SessionStarted, you)
                    : Write(given ? "your workspace permission for the Overseer recorded" +
                        (Text(payload, "origin") == OverseerPermissionEvent.General ? ", from your general settings" : "")
                        : "your workspace permission for the Overseer taken back", by: you);
            case SceneKind.SessionCommandRequested: return Write("a message for " + sessionName + " recorded", sessionNode, SceneKind.SessionStarted, you);
            case SceneKind.SessionCommandObserved: return Write(Of("message outcome recorded"), sessionNode, sessionMark);
            case SceneKind.RuleRetractionChanged:
                var retracted = Reference(payload, "Revision");
                var action = payload.TryGetProperty("action", out var named) ? named.GetString() : null;
                var target = retracted is null ? "a rule" : Revision(retracted, scene, null);
                return Write("retraction of " + target + (action switch
                    { RuleRetractionEvent.Propose => " proposed", RuleRetractionEvent.Approve => " approved", _ => " recorded" }), retracted, by: you);
            default: return Write(Of("observation recorded"), sessionNode, sessionMark);
        }
    }

    /// <summary>"revision 1 of import.checkpoint recorded, an assumption" when an agent inferred it.</summary>
    private static string Installed(string id, ReplayScene scene, string? key) => Revision(id, scene, key) + " recorded" +
        (scene.Rules.GetValueOrDefault(id)?.Basis == "agent-inferred" ? ", an assumption" : "");

    /// <summary>"revision 2 of import.checkpoint": the number is the revision's place in its recorded chain.</summary>
    private static string Revision(string id, ReplayScene scene, string? key) => scene.Rules.TryGetValue(id, out var rule)
        ? "revision " + (scene.Ancestors(id).Count + 1) + " of " + rule.Key
        : scene.PersonalRevisions.TryGetValue(id, out var copy) ? "your personal " + MemoryProjection.KindName(copy.Kind).ToLowerInvariant() + " " + copy.Key
        : "a revision of " + (key ?? "a rule");

    private static string Revisions(JsonElement payload, ReplayScene scene)
    {
        var revisions = Items(payload, "Revision").Select(value => Text(value, "id")).OfType<string>().ToArray();
        var key = payload.TryGetProperty("key", out var named) && named.ValueKind == JsonValueKind.String ? named.GetString() : null;
        return revisions.Length == 1 ? Revision(revisions[0], scene, key) : revisions.Length + " revisions";
    }

    private static JsonElement[] Items(JsonElement payload, string name) => !payload.TryGetProperty(name, out var value) ? []
        : value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : [value];
    private static string? Reference(JsonElement payload, string name) =>
        payload.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object ? Text(value, "id") : null;
    private static string? Key(JsonElement payload) =>
        payload.TryGetProperty("Decision", out var decision) && decision.ValueKind == JsonValueKind.Object ? Text(decision, "key") : null;
    private static string? Text(JsonElement value, string name) =>
        value.TryGetProperty(name, out var item) && item.ValueKind == JsonValueKind.String ? item.GetString() : null;
}
