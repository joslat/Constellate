using System.Collections.Frozen;
using Constellate.Contracts;

namespace Constellate.App;

public sealed record WorktreeSnapshot(string Id, string Repository, string Folder, string? Branch, DateTimeOffset ObservedAt)
{
    public string Caption => Folder + " · " + (Branch is null ? "detached HEAD (observed)" : "branch: " + Branch);
}

public sealed record WorktreeBand(string? Id, string? Repository, string Caption, IReadOnlyList<string> Roots);

/// <summary>Immutable session-time checkout labels, from applied records only. No operational Git authority is restored.</summary>
public sealed record WorktreeProjection(IReadOnlyDictionary<string, WorktreeSnapshot> Sessions, IReadOnlyList<WorktreeBand> Bands)
{
    public static WorktreeProjection Empty { get; } = new(new Dictionary<string, WorktreeSnapshot>().ToFrozenDictionary(StringComparer.Ordinal),
        Array.Empty<WorktreeBand>());

    public static WorktreeProjection Create(ReplayDocument document, ReplayScene scene)
    {
        var roots = new Dictionary<string, (HarnessId Harness, bool Ended)>(StringComparer.Ordinal);
        var snapshots = new Dictionary<string, WorktreeSnapshot>(StringComparer.Ordinal);
        var repositories = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var record in document.Records.Where(record => record.Event.Seq <= scene.Seq && record.Metadata.Projection == ProjectionDisposition.Applied))
        {
            var item = record.Event;
            if (!SceneEventValidation.ValidatePayload(item) || item.Session is not { } root || scene.Runs.Members.ContainsKey(root)) continue;
            if (item.Kind == SceneKind.SessionStarted) { roots.TryAdd(root, (item.Harness, false)); continue; }
            if (!roots.TryGetValue(root, out var registered) || registered.Harness != item.Harness) continue;
            if (item.Kind == SceneKind.SessionEnded) { roots[root] = (registered.Harness, true); continue; }
            if (item.Kind != SceneKind.WorktreeObserved || item.How != Observed.Observed || registered.Ended || snapshots.ContainsKey(root)) continue;
            var value = item.Payload.GetProperty("Worktree");
            var id = value.GetProperty("id").GetString()!; var repository = value.GetProperty("repository").GetString()!;
            if (repositories.TryGetValue(id, out var existing) && existing != repository) continue;
            repositories.TryAdd(id, repository);
            snapshots.Add(root, new(id, repository, value.GetProperty("folder").GetString()!, value.GetProperty("branch").GetString(), item.At));
        }
        if (snapshots.Count == 0) return Empty;
        var sessions = scene.Sessions.Values.Where(session => !scene.Runs.Members.ContainsKey(session.Id)).OrderBy(session => session.Started).ToArray();
        var bands = sessions.Where(session => snapshots.ContainsKey(session.Id)).GroupBy(session =>
        {
            var snapshot = snapshots[session.Id]; return (snapshot.Id, snapshot.Repository);
        }).Select(group =>
        {
            var labels = group.Select(session => snapshots[session.Id].Caption).Distinct(StringComparer.Ordinal).ToArray();
            var caption = labels.Length == 1 ? labels[0] : $"Worktree · varied folder/branch snapshots ({labels.Length})";
            return new WorktreeBand(group.Key.Id, group.Key.Repository, caption, Array.AsReadOnly(group.Select(session => session.Id).ToArray()));
        }).ToList();
        var unknown = sessions.Where(session => !snapshots.ContainsKey(session.Id)).Select(session => session.Id).ToArray();
        if (unknown.Length > 0) bands.Add(new(null, null, "Worktree not reported · folder and branch not reported", Array.AsReadOnly(unknown)));
        return new(snapshots.ToFrozenDictionary(StringComparer.Ordinal), bands.AsReadOnly());
    }
}
