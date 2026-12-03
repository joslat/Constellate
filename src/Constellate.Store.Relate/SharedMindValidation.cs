using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Store.Relate;

internal static class SharedMindValidation
{
    internal static MindSnapshot Snapshot(MindSnapshot snapshot, MindSourceContext source)
    {
        if (snapshot is null || source is null || source.Identity is null || source.ExpectedCheckpointVersion < 0) throw Invalid();
        var identity = source.Identity;
        foreach (var id in new[] { identity.Workspace, identity.SourceId, identity.RepositoryIdentity, identity.WorktreeIdentity }) SceneEventValidation.Identifier(id);
        if (identity.RelativeMindPath != ".mind" || identity.BaselineCommit is null && identity.BaselineTree is not null ||
            identity.BaselineCommit is { } commit && !Oid(commit) || identity.BaselineTree is { } tree && !Oid(tree)) throw Invalid();
        Digest(snapshot.BaselineDigest); Digest(snapshot.ObservedDigest);
        var baseline = Graph(snapshot.Baseline, requireWordLinks: true);
        var observed = Graph(snapshot.Observed, requireWordLinks: false);
        if (baseline.Notes.Count + observed.Notes.Count > SharedMindLimits.MaxFiles ||
            Nodes(baseline) + Nodes(observed) > SharedMindLimits.MaxNodes || Edges(baseline) + Edges(observed) > SharedMindLimits.MaxEdges ||
            JsonSerializer.SerializeToUtf8Bytes(snapshot).Length > SharedMindLimits.MaxMaterializedBytes) throw Invalid();
        if (identity.BaselineCommit is null || identity.BaselineTree is null)
        {
            if (Nodes(baseline) != 0 || baseline.Notes.Count != 0 || snapshot.BaselineDigest != SharedMindSourceBinding.Digest(new Dictionary<string, byte[]>())) throw Invalid();
        }
        return snapshot with { Baseline = baseline, Observed = observed };
    }

    internal static MindGraph Graph(MindGraph graph, bool requireWordLinks)
    {
        if (graph is null || graph.Decisions is null || graph.Revisions is null || graph.Interactions is null || graph.Supersedes is null ||
            graph.Derivations is null || graph.Notes is null || Nodes(graph) > SharedMindLimits.MaxNodes || Edges(graph) > SharedMindLimits.MaxEdges ||
            graph.Notes.Count > SharedMindLimits.MaxFiles) throw Invalid();
        var decisions = Unique(graph.Decisions, item => item.Key);
        var revisions = Unique(graph.Revisions, item => item.Id);
        var interactions = Unique(graph.Interactions, item => item.Id);
        var retractions = Unique(graph.Retractions ?? [], item => item.Id.ToString("D"));
        foreach (var decision in decisions.Values)
        {
            SceneEventValidation.Identifier(decision.Key); SceneEventValidation.Identifier(decision.Head);
            if (decision.Scope != "workspace" || !revisions.TryGetValue(decision.Head, out var head) || head.State != "approved") throw Invalid();
        }
        foreach (var revision in revisions.Values)
        {
            SceneEventValidation.Identifier(revision.Id); Text(revision.Text);
            if (revision.Basis is not ("user-stated" or "agent-inferred" or "tool-observed") || revision.State is not ("approved" or "superseded") || revision.At == default) throw Invalid();
        }
        foreach (var interaction in interactions.Values)
        {
            SceneEventValidation.Identifier(interaction.Id); Text(interaction.Text);
            if (interaction.Author != "you" || interaction.At == default) throw Invalid();
        }
        foreach (var retraction in retractions.Values)
        {
            SceneEventValidation.Identifier(retraction.Revision);
            if (retraction.Id == Guid.Empty || retraction.ApprovedAt == default ||
                !revisions.ContainsKey(retraction.Revision)) throw Invalid();
            Text(retraction.Reason);
        }
        var edges = new HashSet<(string, string)>();
        var older = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var edge in graph.Supersedes)
        {
            if (edge is null || !revisions.ContainsKey(edge.Newer) || !revisions.ContainsKey(edge.Older) || !edges.Add((edge.Newer, edge.Older))) throw Invalid();
            if (!older.TryGetValue(edge.Newer, out var list)) older.Add(edge.Newer, list = []);
            list.Add(edge.Older);
        }
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        var visiting = new HashSet<string>(StringComparer.Ordinal);
        void Visit(string root, string key)
        {
            var stack = new Stack<(string Id, bool Exit)>(); stack.Push((root, false));
            while (stack.TryPop(out var step))
            {
                if (step.Exit) { visiting.Remove(step.Id); continue; }
                if (visiting.Contains(step.Id)) throw Invalid();
                if (owners.TryGetValue(step.Id, out var prior)) { if (prior != key) throw Invalid(); continue; }
                owners.Add(step.Id, key); visiting.Add(step.Id); stack.Push((step.Id, true));
                if (older.TryGetValue(step.Id, out var list)) foreach (var old in list) stack.Push((old, false));
            }
        }
        foreach (var decision in decisions.Values) Visit(decision.Head, decision.Key);
        if (owners.Count != revisions.Count) throw Invalid();
        var derivations = new HashSet<string>(StringComparer.Ordinal);
        var linkedWords = new HashSet<string>(StringComparer.Ordinal);
        foreach (var edge in graph.Derivations)
        {
            if (edge is null || !revisions.TryGetValue(edge.Revision, out var revision) || !interactions.TryGetValue(edge.Interaction, out var words) ||
                !derivations.Add(edge.Revision) || revision.Basis != "user-stated" || requireWordLinks && revision.Text != words.Text) throw Invalid();
            linkedWords.Add(edge.Interaction);
        }
        if (linkedWords.Count != interactions.Count) throw Invalid();
        var notes = new HashSet<(string, string)>(); var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var note in graph.Notes)
        {
            if (note is null || !notes.Add((note.Label, note.Identity)) || !paths.Add(note.RelativePath)) throw Invalid();
            var exists = note.Label switch
            {
                "Decision" => decisions.ContainsKey(note.Identity),
                "Revision" => revisions.ContainsKey(note.Identity),
                "Interaction" => interactions.ContainsKey(note.Identity),
                "Retraction" => retractions.ContainsKey(note.Identity),
                _ => false
            };
            if (!exists) throw Invalid();
            Digest(note.ContentDigest);
            SharedMindSourceBinding.RequireNotePath(note.RelativePath);
            if (!note.RelativePath.StartsWith(note.Label + "/", StringComparison.Ordinal)) throw Invalid();
        }
        if (notes.Count != Nodes(graph)) throw Invalid();
        return Canonical(graph);
    }

    internal static MindGraph Canonical(MindGraph graph) => new(
        graph.Decisions.OrderBy(item => item.Key, StringComparer.Ordinal).ToArray(),
        graph.Revisions.OrderBy(item => item.Id, StringComparer.Ordinal).ToArray(),
        graph.Interactions.OrderBy(item => item.Id, StringComparer.Ordinal).ToArray(),
        graph.Supersedes.OrderBy(item => item.Newer, StringComparer.Ordinal).ThenBy(item => item.Older, StringComparer.Ordinal).ToArray(),
        graph.Derivations.OrderBy(item => item.Revision, StringComparer.Ordinal).ThenBy(item => item.Interaction, StringComparer.Ordinal).ToArray(),
        graph.Notes.OrderBy(item => item.Label, StringComparer.Ordinal).ThenBy(item => item.Identity, StringComparer.Ordinal).ToArray())
        {
            Retractions = graph.Retractions is { Count: > 0 }
                ? graph.Retractions.OrderBy(item => item.Id).ToArray() : null
        };

    private static Dictionary<string, T> Unique<T>(IEnumerable<T> values, Func<T, string> key) where T : class
    {
        var result = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var value in values) if (value is null || key(value) is not { } identity || !result.TryAdd(identity, value)) throw Invalid();
        return result;
    }
    internal static string Json<T>(T value) => JsonSerializer.Serialize(value);
    internal static T Parse<T>(string value) => JsonSerializer.Deserialize<T>(value) ?? throw Invalid();
    internal static string Key(params string[] pieces) => SharedMindSourceBinding.Hash(Encoding.UTF8.GetBytes(string.Join('\0', pieces)));
    internal static string NoteId(MindNoteClaim note) => note.Label + ":" + SharedMindSourceBinding.Hash(Encoding.UTF8.GetBytes(note.Identity));
    internal static void Digest(string digest) { if (digest is null || digest.Length != 64 || !digest.All(char.IsAsciiHexDigit)) throw Invalid(); }
    private static bool Oid(string value) => value.Length is 40 or 64 && value.All(char.IsAsciiHexDigit);
    private static void Text(string text) { if (string.IsNullOrWhiteSpace(text) || text.Length > ContractLimits.MaxRevisionTextLength) throw Invalid(); }
    private static int Nodes(MindGraph graph) => graph.Decisions.Count + graph.Revisions.Count + graph.Interactions.Count + (graph.Retractions?.Count ?? 0);
    private static int Edges(MindGraph graph) => graph.Decisions.Count + graph.Supersedes.Count + graph.Derivations.Count + (graph.Retractions?.Count ?? 0);
    private static MindStoreException Invalid() => new(MindStoreError.InvalidInput, "Shared-mind snapshot is invalid or exceeds its bounds.");
}
