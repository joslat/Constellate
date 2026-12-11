using Constellate.Contracts;

namespace Constellate.App;

public enum TimelineMarkKind { Words, Delivery, Artifact, Check, Proposal, Task, TaskFinished, SessionEndRequest, TaskArchived, TaskRestored, SessionCommand, ToolCall, CaptureStopped }
public enum TimelineLaneKind { Words, Session, Unattributed }
public sealed record TimelineLane(string Id, string Label, string? Role, DateTimeOffset? Started, DateTimeOffset? Ended,
    TimelineLaneKind Kind, string? SessionId = null, string? Author = null);
public sealed record TimelineMark(string Id, string Lane, TimelineMarkKind Kind, DateTimeOffset? At,
    string Label, IReadOnlyList<string> Revisions, bool? Passed = null)
{
    internal string? ObservationSource { get; init; }
    internal bool IsCommandFact { get; init; }
    /// <summary>A tool call: when its own return frame was received, if that is recorded, and its state at the clock.</summary>
    internal DateTimeOffset? Until { get; init; }
    internal ToolCallState? CallState { get; init; }
}
public sealed record RevisionSpan(RuleNode Revision, DateTimeOffset? ReplacedAt);

/// <summary>Time placement is an observation, separate from graph association and replay sequence.</summary>
public sealed record TimelineProjection(IReadOnlyList<TimelineLane> Lanes, IReadOnlyList<TimelineMark> Marks,
    IReadOnlyList<RevisionSpan> Rules, DateTimeOffset? From, DateTimeOffset? Through, DateTimeOffset? Clock, DateTimeOffset? ObservedThrough,
    string TimingNote)
{
    public ObservedRunProjection Runs { get; init; } = ObservedRunProjection.Empty;
    internal int AxisTickSeconds { get; init; } = 600;
    private const string UnattributedLane = "missing:session";
    private static string SessionLane(string id) => "session:" + id;
    private static string WordsLane(string author) => "words:" + author;

    public static TimelineProjection Create(ReplayDocument document, ReplayScene scene, bool replacedDeliveriesOnly = false) =>
        Create(document, scene, replacedDeliveriesOnly, null);

    internal static TimelineProjection Create(ReplayDocument document, ReplayScene scene, bool replacedDeliveriesOnly, HarnessId? filter,
        ToolCallProjection? toolCalls = null)
    {
        var prefix = document.ProjectedEvents.Where(item => item.Seq <= scene.Seq).ToArray();
        var marks = new List<TimelineMark>();
        foreach (var words in scene.Words.Values)
            marks.Add(new(words.Id, WordsLane(words.Author), TimelineMarkKind.Words, words.At, words.Text, []));
        foreach (var created in prefix.Where(item => item.Kind == SceneKind.TaskCreated))
        {
            var task = created.Payload.GetProperty("Task").GetProperty("id").GetString()!;
            marks.Add(new(task, WordsLane("you"), TimelineMarkKind.Task, created.At, ReplayLabels.Item(scene, task), []));
        }
        foreach (var (task, completion) in scene.TaskCompletions)
            marks.Add(new(task, WordsLane("you"), TimelineMarkKind.TaskFinished, completion.At, "Task finished", []));
        foreach (var change in prefix.Where(item => item.Kind == SceneKind.TaskArchiveChanged))
        {
            var task = change.Payload.GetProperty("Task").GetProperty("id").GetString()!;
            var archived = change.Payload.GetProperty("archived").GetBoolean();
            marks.Add(new(task, WordsLane("you"), archived ? TimelineMarkKind.TaskArchived : TimelineMarkKind.TaskRestored,
                change.At, archived ? "Task archived" : "Task restored", []) { ObservationSource = change.SourceId });
        }
        foreach (var (session, requested) in scene.SessionEndRequests)
            if (filter is null || scene.Sessions.GetValueOrDefault(session)?.Harness == filter)
                marks.Add(new(session, WordsLane("you"), TimelineMarkKind.SessionEndRequest, requested, "Session end requested", []));
        foreach (var command in scene.SessionCommands.Values)
            if (filter is null || scene.Sessions.GetValueOrDefault(command.Session)?.Harness == filter)
                marks.Add(new(command.Session, SessionLane(command.Session), TimelineMarkKind.SessionCommand, command.At,
                    SessionCommandPresentation.Request(command, scene), []) { ObservationSource = command.Source });
        foreach (var fact in scene.SessionCommandFacts)
            if (scene.SessionCommands.TryGetValue(fact.Id, out var observedCommand) &&
                (filter is null || scene.Sessions.GetValueOrDefault(observedCommand.Session)?.Harness == filter))
                marks.Add(new(observedCommand.Session, SessionLane(observedCommand.Session), TimelineMarkKind.SessionCommand, fact.At,
                    SessionCommandPresentation.Fact(fact, observedCommand.Revision is not null, observedCommand.ByOverseer), [])
                    { ObservationSource = fact.Source, IsCommandFact = true });
        // Where a session's file recording stopped (issue 2): one mark in its lane, at the time the stop was observed.
        foreach (var stop in scene.CaptureStops)
            if (scene.Sessions.TryGetValue(stop.Session, out var stoppedSession) && (filter is null || stoppedSession.Harness == filter))
                marks.Add(new(stop.Session, SessionLane(stop.Session), TimelineMarkKind.CaptureStopped, stop.Stop.At,
                    "File recording stopped: " + stop.Stop.Why, []) { ObservationSource = stop.Source });
        // One small bead per recorded tool call, in its session's lane: from the call to its own return, hollow while open.
        foreach (var call in (toolCalls ?? scene.ToolCalls).Calls)
            if (scene.Sessions.ContainsKey(call.Session))
                marks.Add(new(call.Id, SessionLane(call.Session), TimelineMarkKind.ToolCall, call.CalledAt, call.Label, [])
                    { Until = call.ReturnedAt, CallState = call.State });
        foreach (var group in scene.Deliveries.GroupBy(item => (item.Session, item.Packet)))
        {
            var revisions = group.Select(item => item.Revision).Distinct(StringComparer.Ordinal).ToArray();
            if (replacedDeliveriesOnly && !revisions.Any(id => scene.Rules.GetValueOrDefault(id)?.State == "superseded")) continue;
            var delivery = group.First();
            marks.Add(new(delivery.Packet, SessionLane(delivery.Session), TimelineMarkKind.Delivery, delivery.At,
                string.Join(", ", revisions), revisions));
        }
        foreach (var file in scene.Artifacts.Values)
        {
            var observed = prefix.FirstOrDefault(item => item.Kind == SceneKind.FileWritten && ArtifactIds(item).Contains(file.Id, StringComparer.Ordinal));
            marks.Add(new(file.Id, SessionLane(file.Session), TimelineMarkKind.Artifact, observed?.At, file.Id, []));
        }
        foreach (var check in scene.Checks.Values)
        {
            var lane = scene.Artifacts.GetValueOrDefault(check.Artifact)?.Session is { } session ? SessionLane(session) : UnattributedLane;
            marks.Add(new(check.Id, lane, TimelineMarkKind.Check, check.At,
                check.IsFileDigest ? ReplayLabels.Result(check) : check.Rows is null ? "row count not reported" : $"{check.Rows} rows", [], check.Passed));
        }
        foreach (var observed in prefix.Where(item => item.Kind == SceneKind.InputNeeded && item.Payload.TryGetProperty("Revision", out _)))
        {
            var candidate = observed.Payload.GetProperty("Revision");
            var id = candidate.GetProperty("id").GetString()!;
            // A first proposal installs an assumption; it is not a waiting replacement gate.
            if (!document.At(observed.Seq).PendingProposals.Any(rule => rule.Id == id)) continue;
            var at = candidate.TryGetProperty("at", out var reported) ? reported.GetDateTimeOffset() : (DateTimeOffset?)null;
            marks.Add(new(id, observed.Session is { } session ? SessionLane(session) : UnattributedLane, TimelineMarkKind.Proposal, at,
                at is null ? "proposal time not reported" : "proposes " + id, [id]));
        }

        var authorLabel = ReplayLabels.WordsAuthor("you", document.RecordingContext is not null);
        var lanes = new List<TimelineLane> { new(WordsLane("you"), authorLabel, document.RecordingContext is null ? "your sentences" : "recorded sentences", null, null, TimelineLaneKind.Words, Author: "you") };
        lanes.AddRange(scene.Words.Values.Select(words => words.Author).Where(author => author != "you")
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)
            .Select(author => new TimelineLane(WordsLane(author), "Author: " + author, "recorded words", null, null, TimelineLaneKind.Words, Author: author)));
        lanes.AddRange(scene.Sessions.Values.Where(item => !scene.Runs.Members.ContainsKey(item.Id)).OrderBy(item => item.Started).ThenBy(item => item.Id, StringComparer.Ordinal)
            .Select(item => new TimelineLane(SessionLane(item.Id), item.Id, item.Name, item.Started, item.Ended, TimelineLaneKind.Session, item.Id)));
        if (marks.Any(item => item.Lane == UnattributedLane)) lanes.Add(new(UnattributedLane, "Session not reported", null, null, null, TimelineLaneKind.Unattributed));
        var installed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var head in scene.Heads.Values)
        {
            installed.Add(head);
            installed.UnionWith(scene.Ancestors(head));
        }
        DateTimeOffset? ReplacedAt(string id)
        {
            var replacements = scene.Rules.Values.Where(newer => scene.Predecessors(newer.Id).Contains(id, StringComparer.Ordinal)).ToArray();
            // Multiple reported replacements do not identify a unique span end.
            return replacements.Length == 1 ? replacements[0].At : null;
        }
        var rules = scene.Rules.Values.Where(rule => installed.Contains(rule.Id))
            .OrderBy(rule => rule.Key, StringComparer.Ordinal).ThenBy(rule => rule.At).ThenBy(rule => rule.Id, StringComparer.Ordinal)
            .Select(rule => new RevisionSpan(rule, ReplacedAt(rule.Id))).ToArray();
        var times = prefix.Select(item => item.At).Concat(marks.Where(item => item.At is not null).Select(item => item.At!.Value))
            .Concat(marks.Where(item => item.Until is not null).Select(item => item.Until!.Value))
            .Concat(scene.At is { } observation ? [observation] : Array.Empty<DateTimeOffset>()).ToArray();
        DateTimeOffset? from = null, through = null, clock = null, observedThrough = null;
        var axisTickSeconds = 600;
        if (times.Length > 0)
        {
            clock = scene.At?.ToUniversalTime();
            observedThrough = times.Max().ToUniversalTime();
            var earliest = times.Min().UtcDateTime;
            var latest = observedThrough.Value.UtcDateTime;
            var span = (latest - earliest).TotalSeconds;
            if (scene.TaskBriefs.Count > 0 && span <= 120) axisTickSeconds = span <= 30 ? 5 : 20;
            from = new DateTimeOffset(earliest.Date.AddSeconds(Math.Floor(earliest.TimeOfDay.TotalSeconds / axisTickSeconds) * axisTickSeconds), TimeSpan.Zero);
            through = new DateTimeOffset(latest.Date.AddSeconds(Math.Ceiling(latest.TimeOfDay.TotalSeconds / axisTickSeconds) * axisTickSeconds), TimeSpan.Zero);
            if (through <= from) through = from.Value.AddSeconds(axisTickSeconds);
        }
        var note = document.Origin == ReplayOrigin.AuthoredFixture
            ? "File marks use authored staging anchors; actual write times and proposal duration are not reported."
            : "Marks use recorded observation times. Missing ends stay open; recording gaps are not filled.";
        var runs = scene.Runs;
        if (filter is { } harness)
        {
            var scopedLanes = scene.Sessions.Values.Where(session => session.Harness == harness)
                .Select(session => SessionLane(session.Id)).ToHashSet(StringComparer.Ordinal);
            lanes.RemoveAll(lane => lane.Kind == TimelineLaneKind.Session && !scopedLanes.Contains(lane.Id));
            marks.RemoveAll(mark => mark.Lane.StartsWith("session:", StringComparison.Ordinal) && !scopedLanes.Contains(mark.Lane));
            var hiddenWords = MemorySearchPresentation.WordsOutsideHarness(document, scene, harness);
            marks.RemoveAll(mark => mark.Kind == TimelineMarkKind.Words && hiddenWords.Contains(mark.Id));
            var shownWordsLanes = marks.Where(mark => mark.Kind == TimelineMarkKind.Words).Select(mark => mark.Lane).ToHashSet(StringComparer.Ordinal);
            lanes.RemoveAll(lane => lane.Kind == TimelineLaneKind.Words && lane.Author != "you" && !shownWordsLanes.Contains(lane.Id));
            var groups = runs.Groups.Where(group => group.Harness == harness).ToArray();
            runs = new(groups, groups.SelectMany(group => group.Members).ToDictionary(member => member.Id, StringComparer.Ordinal));
        }
        return new(lanes, marks, rules, from, through, clock, observedThrough, note) { Runs = runs, AxisTickSeconds = axisTickSeconds };
    }

    private static IEnumerable<string> ArtifactIds(SceneEvent item)
    {
        var value = item.Payload.GetProperty("Artifact");
        return value.ValueKind == System.Text.Json.JsonValueKind.Array
            ? value.EnumerateArray().Select(file => file.GetProperty("id").GetString()!).ToArray()
            : [value.GetProperty("id").GetString()!];
    }
}
