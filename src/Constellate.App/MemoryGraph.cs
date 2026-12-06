using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

internal enum MemoryScope { Workspace, Task, Session, Personal, BuildHistory }
internal enum MemoryGraphKind { Workspace, Task, Decision, Revision, Packet, Session, Harness, Artifact, Check, Interaction, Area, PersonalItem, Instance }

internal readonly record struct MemoryGraphKey(MemoryGraphKind Kind, string Id);
internal sealed record MemoryGraphNode(MemoryGraphKey Key, string Label, string? Words,
    IReadOnlyList<(string Label, string? Value)> Facts);
internal sealed record MemoryGraphEdge(string Type, MemoryGraphKey From, MemoryGraphKey To, string? Basis = null, DateTimeOffset? At = null)
{
    internal bool InputAcknowledged { get; init; }
    /// <summary>The words drawn on the line instead of its type, for example a count the query returned.</summary>
    internal string? Caption { get; init; }
    /// <summary>Where on the line its caption sits, from its source (0) to its target (1).</summary>
    internal double CaptionPosition { get; init; } = .5;
    /// <summary>The caption sits on the line just before its target, where lines to a column of targets are furthest apart.</summary>
    internal bool CaptionAtTarget { get; init; }
    /// <summary>What this relationship is, when it is not described by its type alone.</summary>
    internal string? Description { get; init; }
}

/// <summary>Fixed places for a graph that brings its own layout. Labels of the kinds in <see cref="SideLabels"/> sit beside
/// their node on the given side and are always drawn; other labels are drawn for the selection and its neighbours only,
/// and a neighbour's label that would cover another label is left out.</summary>
internal sealed record MemoryGraphLayout(IReadOnlyDictionary<MemoryGraphKey, Avalonia.Point> Positions,
    IReadOnlyDictionary<MemoryGraphKey, int> SideLabels, double SideLabelWidth);

/// <summary>Only relationships present in the selected ledger prefix and the existing read model.</summary>
internal sealed class MemoryGraph
{
    internal static readonly MemoryGraph Empty = new([], []);
    internal IReadOnlyDictionary<MemoryGraphKey, MemoryGraphNode> Nodes { get; }
    internal IReadOnlyList<MemoryGraphEdge> Edges { get; }
    internal MemoryGraphLayout? Layout { get; }

    private MemoryGraph(IEnumerable<MemoryGraphNode> nodes, IReadOnlyList<MemoryGraphEdge> edges, MemoryGraphLayout? layout = null)
    {
        Nodes = nodes.ToDictionary(node => node.Key);
        Edges = edges;
        Layout = layout;
    }

    internal static MemoryGraph Create(IEnumerable<MemoryGraphNode> nodes, IReadOnlyList<MemoryGraphEdge> edges, MemoryGraphLayout? layout) =>
        new(nodes, edges, layout);

    internal static MemoryGraph At(ReplayScene scene, ReplayDocument document, MemoryScope scope, string? target, HarnessId? harness)
    {
        if (scope is MemoryScope.Personal or MemoryScope.BuildHistory || scope != MemoryScope.Workspace && target is null) return Empty;
        var workspaceWide = scope == MemoryScope.Workspace;
        var sessions = scene.Sessions.Values.Where(session => (harness is null || session.Harness == harness) &&
            (workspaceWide || (scope == MemoryScope.Task ? session.Task : session.Id) == target)).ToDictionary(session => session.Id);
        var deliveries = scene.Deliveries.Where(delivery => sessions.ContainsKey(delivery.Session)).ToArray();
        var delivered = deliveries.Select(delivery => delivery.Revision).ToHashSet(StringComparer.Ordinal);
        var rules = scene.Rules.Values.Where(rule => workspaceWide || delivered.Contains(rule.Id)).ToArray();
        var words = rules.Select(rule => rule.WordsId).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var files = scene.Artifacts.Values.Where(file => sessions.ContainsKey(file.Session)).ToDictionary(file => file.Id);
        var declaredTasks = new Dictionary<string, string>(StringComparer.Ordinal);
        var canonical = document.ProjectedEvents.TakeWhile(observed => observed.Seq <= scene.Seq).ToArray();
        foreach (var update in canonical.Where(observed => observed.Kind == SceneKind.SettingsChanged))
            if (update.Payload.TryGetProperty("Task", out var task) && JsonText(task, "id") is { } id && JsonText(task, "goal") is { } goal)
                declaredTasks[id] = goal;
        if (scene.Task is { } last && scene.Goal is { } lastGoal) declaredTasks[last] = lastGoal;
        foreach (var (task, brief) in scene.TaskBriefs) declaredTasks[task] = brief;
        var manifestTasks = new HashSet<string>(StringComparer.Ordinal);
        if (document.RecordingContext is { } recording)
        {
            // Replay uses this declared bootstrap to create the actual Relate membership. Pair it
            // with a task reference already present at the chosen clock rather than a future assignment.
            var observedTasks = scene.Sessions.Values.Select(session => session.Task).OfType<string>().ToHashSet(StringComparer.Ordinal);
            foreach (var task in recording.Tasks)
                if (observedTasks.Contains(task.Id) && declaredTasks.TryAdd(task.Id, task.Goal)) manifestTasks.Add(task.Id);
        }

        var nodes = new Dictionary<MemoryGraphKey, MemoryGraphNode>();
        var edges = new List<MemoryGraphEdge>();
        var observedEdges = new HashSet<MemoryGraphEdge>();
        void Node(MemoryGraphKind kind, string id, string label, string? text = null, params (string, string?)[] facts)
        {
            var key = new MemoryGraphKey(kind, id);
            nodes.TryAdd(key, new(key, label, text, [("Ledger identity", id), .. facts]));
        }
        void Edge(string type, MemoryGraphKind fromKind, string? from, MemoryGraphKind toKind, string? to,
            string? basis = null, DateTimeOffset? at = null, bool inputAcknowledged = false)
        {
            if (from is null || to is null) return;
            var edge = new MemoryGraphEdge(type, new(fromKind, from), new(toKind, to), basis, at) { InputAcknowledged = inputAcknowledged };
            if (nodes.ContainsKey(edge.From) && nodes.ContainsKey(edge.To) && observedEdges.Add(edge)) edges.Add(edge);
        }

        if (workspaceWide) Node(MemoryGraphKind.Workspace, scene.Workspace, document.RecordingContext?.WorkspaceName ?? scene.WorkspaceName);
        var tasks = sessions.Values.Select(session => session.Task).OfType<string>()
            .Concat(workspaceWide ? declaredTasks.Keys : scope == MemoryScope.Task && declaredTasks.ContainsKey(target!) ? [target!] : [])
            .Distinct(StringComparer.Ordinal);
        foreach (var task in tasks)
        {
            var goal = declaredTasks.GetValueOrDefault(task);
            if (scene.TaskBriefs.TryGetValue(task, out var brief))
            {
                var completion = scene.TaskCompletions.GetValueOrDefault(task);
                Node(MemoryGraphKind.Task, task, ReplayLabels.TaskBrief(brief), brief, ("Goal source", "Recorded task request"),
                    ("Finished", Time(completion?.At)), ("Outcome", completion?.Outcome),
                    ("Archived", scene.IsArchivedTask(task) ? Time(scene.TaskArchives[task].At) : null));
            }
            else
                Node(MemoryGraphKind.Task, task, goal ?? task, null, ("Goal", goal),
                    ("Goal source", manifestTasks.Contains(task) ? "Recording manifest · workspace bootstrap" : null));
            if (goal is not null) Edge("HAS_TASK", MemoryGraphKind.Workspace, scene.Workspace, MemoryGraphKind.Task, task);
        }
        foreach (var session in sessions.Values)
        {
            Node(MemoryGraphKind.Session, session.Id, ReplayLabels.Session(scene, session.Id), null,
                ("Role", session.Role), ("Harness", HarnessPresentation.Name(session.Harness)), ("Started", Time(session.Started)), ("Ended", Time(session.Ended)),
                ("End requested", scene.SessionEndRequests.TryGetValue(session.Id, out var requested) ? Time(requested) : null));
            if (HarnessKey(session.Harness) is { } harnessKey)
            {
                Node(MemoryGraphKind.Harness, harnessKey, HarnessPresentation.Name(session.Harness));
                Edge("RUN_ON", MemoryGraphKind.Session, session.Id, MemoryGraphKind.Harness, harnessKey);
            }
            Edge("WORKS_ON", MemoryGraphKind.Session, session.Id, MemoryGraphKind.Task, session.Task);
        }
        foreach (var rule in rules)
        {
            var head = scene.Heads.GetValueOrDefault(rule.Key) == rule.Id;
            // The part that tells revisions apart comes first: its place in the recorded chain and its state.
            // The rule's name stays in the node card.
            var status = head ? "current" : rule.State == "superseded" ? "replaced" : rule.State;
            // A pending proposal has no recorded predecessor until it is answered, so it takes the number after
            // its rule's current head, as the Workspace graph shows it.
            var number = scene.Ancestors(rule.Id).Count + 1;
            if (!head && rule.State == "proposed" && number == 1 && scene.Heads.TryGetValue(rule.Key, out var keyHead) && keyHead != rule.Id)
                number = scene.Ancestors(keyHead).Count + 2;
            Node(MemoryGraphKind.Revision, rule.Id, "R" + number + " · " + status, rule.Text,
                ("Rule", ReplayLabels.Rule(rule.Key) == rule.Key ? rule.Key : ReplayLabels.Rule(rule.Key) + " · " + rule.Key), ("State", rule.State), ("Basis", rule.ImportedOrigins is { Count: > 0 } ? "Imported source claim · " + rule.Basis : rule.Basis),
                ("Recorded", Time(rule.At)), ("Retention", scene.IsRulePinned(rule.Id) ? "Pinned in this workspace" : null));
        }
        foreach (var key in rules.Select(rule => rule.Key).Distinct(StringComparer.Ordinal))
        {
            if (!scene.Heads.TryGetValue(key, out var head)) continue;
            Node(MemoryGraphKind.Decision, key, ReplayLabels.Rule(key));
            Edge("HAS_DECISION", MemoryGraphKind.Workspace, scene.Workspace, MemoryGraphKind.Decision, key);
            Edge("HEAD", MemoryGraphKind.Decision, key, MemoryGraphKind.Revision, head);
        }
        foreach (var entry in scene.Words.Values.Where(entry => words.Contains(entry.Id)))
            Node(MemoryGraphKind.Interaction, entry.Id, "Recorded words", entry.Text, ("Author", entry.Author), ("Recorded", Time(entry.At)));
        foreach (var delivery in deliveries)
        {
            Node(MemoryGraphKind.Packet, delivery.Packet, ReplayLabels.Session(scene, delivery.Session) + " delivery");
            Edge("RECEIVED", MemoryGraphKind.Session, delivery.Session, MemoryGraphKind.Packet, delivery.Packet,
                delivery.Basis, delivery.At, delivery.InputAcknowledged);
            Edge("INCLUDES", MemoryGraphKind.Packet, delivery.Packet, MemoryGraphKind.Revision, delivery.Revision);
        }
        foreach (var file in files.Values)
        {
            Node(MemoryGraphKind.Artifact, file.Id, file.Path + " · " + ReplayLabels.Session(scene, file.Session), null,
                ("Path", file.Path), ("Digest", file.Digest), ("Commit", file.Commit));
            Edge("PRODUCED", MemoryGraphKind.Session, file.Session, MemoryGraphKind.Artifact, file.Id);
        }
        foreach (var check in scene.Checks.Values.Where(check => files.ContainsKey(check.Artifact)))
        {
            if (check.IsFileDigest)
                Node(MemoryGraphKind.Check, check.Id, ReplayLabels.Result(check), null,
                    ("Observed digest", check.ObservedDigest), ("Recorded version digest", files[check.Artifact].Digest), ("Measured", Time(check.At)));
            else
                Node(MemoryGraphKind.Check, check.Id, ReplayLabels.Result(check), null, ("Result", check.Passed ? "Passed" : "Failed"),
                    ("Recovered rows", check.Rows?.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                    ("Missing rows", check.Missing is { } rows ? rows.Count == 0 ? "None" : string.Join(", ", rows) : null),
                    ("Recorded", Time(check.At)));
            Edge("CHECKED_AGAINST", MemoryGraphKind.Check, check.Id, MemoryGraphKind.Artifact, check.Artifact);
        }
        foreach (var (task, completion) in scene.TaskCompletions)
            foreach (var evidence in completion.Evidence)
            {
                var kind = evidence.Kind switch
                {
                    TaskLifecycleEvent.SessionEvidence => MemoryGraphKind.Session,
                    TaskLifecycleEvent.FileEvidence => MemoryGraphKind.Artifact,
                    TaskLifecycleEvent.CheckEvidence => MemoryGraphKind.Check,
                    _ => throw new InvalidDataException("Unknown completion evidence kind.")
                };
                Edge("COMPLETION_EVIDENCE", MemoryGraphKind.Task, task, kind, evidence.Id, at: completion.At);
            }
        foreach (var rule in rules)
        {
            Edge("PROPOSED_BY", MemoryGraphKind.Revision, rule.Id, MemoryGraphKind.Session, rule.Proposer);
            Edge("SUPPORTED_BY", MemoryGraphKind.Revision, rule.Id, MemoryGraphKind.Check, rule.Evidence);
            Edge("DERIVED_FROM", MemoryGraphKind.Revision, rule.Id, MemoryGraphKind.Interaction, rule.WordsId);
            foreach (var replaced in scene.Predecessors(rule.Id)) Edge("SUPERSEDES", MemoryGraphKind.Revision, rule.Id, MemoryGraphKind.Revision, replaced);
        }
        foreach (var observed in canonical)
        {
            var payload = observed.Payload;
            if (observed.Kind == SceneKind.FileWritten && JsonText(payload, "SUPERSEDES") is { } older && payload.TryGetProperty("Artifact", out var file))
            {
                var artifact = file.ValueKind == JsonValueKind.Array ? file.EnumerateArray().FirstOrDefault() : file;
                Edge("SUPERSEDES", MemoryGraphKind.Artifact, JsonText(artifact, "id"), MemoryGraphKind.Artifact, older);
            }
            if (observed.Kind is (SceneKind.InputNeeded or SceneKind.InputAnswered) && payload.TryGetProperty("Revision", out var revision) &&
                JsonText(revision, "id") is { } revisionId && payload.TryGetProperty("SUPPORTED_BY", out var evidence) && evidence.ValueKind == JsonValueKind.Array)
                foreach (var check in evidence.EnumerateArray())
                    if (check.ValueKind == JsonValueKind.String) Edge("SUPPORTED_BY", MemoryGraphKind.Revision, revisionId, MemoryGraphKind.Check, check.GetString());
        }
        return new(nodes.Values, edges);
    }

    private static string? Time(DateTimeOffset? at) => at?.ToString("O");
    private static string? JsonText(JsonElement value, string name) => value.ValueKind == JsonValueKind.Object &&
        value.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String ? property.GetString() : null;

    internal static string? HarnessKey(HarnessId harness) => harness switch
    {
        HarnessId.ClaudeCode => "claude-code",
        HarnessId.Codex => "codex",
        HarnessId.Copilot => "copilot",
        _ => null
    };

    internal static IReadOnlyDictionary<string, string> Relationships { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["HAS_TASK"] = "The task is recorded in this workspace.",
        ["HAS_DECISION"] = "The decision belongs to this workspace.",
        ["WORKS_ON"] = "The recorded session was assigned to this task.",
        ["RUN_ON"] = "The session ran in this harness.",
        ["HEAD"] = "The decision points to this revision at the selected clock.",
        ["RECEIVED"] = "The host recorded issuing this packet for the session. The receipt shows available acknowledgement evidence.",
        ["INCLUDES"] = "The recorded packet contains this revision.",
        ["PROPOSED_BY"] = "The ledger names this session as the proposer.",
        ["SUPPORTED_BY"] = "The ledger links this check as evidence for the revision.",
        ["SUPERSEDES"] = "The newer version replaces the earlier version. Its arrow is dashed.",
        ["PRODUCED"] = "This session has a recorded file version.",
        ["CHECKED_AGAINST"] = "The check ran against this file version.",
        ["COMPLETION_EVIDENCE"] = "The user selected this evidence when finishing the task.",
        ["DERIVED_FROM"] = "The revision is linked to these exact recorded words."
    };

    internal static string Describe(string relationship) => Relationships.GetValueOrDefault(relationship) ?? "Recorded relationship.";

    internal static string Describe(MemoryGraphEdge edge) => edge.Description ?? (edge.Type == "RECEIVED"
        ? edge.InputAcknowledged ? "Claude acknowledged these exact words. Model use is unreported."
            : "The host recorded issuing this packet. Acknowledgement and model use are unreported."
        : Describe(edge.Type));
}
