using System.Collections.Frozen;
using Constellate.Contracts;

namespace Constellate.App;

public sealed record ObservedMemberNode(string Id, string GroupId, string RootSession, string? Role,
    DateTimeOffset FirstStarted, DateTimeOffset LastStarted, DateTimeOffset? LastStopped, bool LatestIsStart, long LastSequence)
{
    public string Activity => LatestIsStart ? "response start latest · stop not reported for this response" : "response stop latest";
}

public sealed record ObservedGroupNode(string Id, string RootSession, HarnessId Harness, DateTimeOffset Attached,
    DateTimeOffset? Closed, IReadOnlyList<ObservedMemberNode> Members)
{
    public int LatestStarts => Members.Count(member => member.LatestIsStart);
    public int LatestStops => Members.Count - LatestStarts;
    public bool Folded => Members.Count > 40;
    public string Counts => $"{Members.Count} observed members · {LatestStarts} latest start · {LatestStops} latest stop";
}

/// <summary>Read-only observed membership at one applied-record fence. Grouping supplies no child authority or inherited facts.</summary>
public sealed record ObservedRunProjection(IReadOnlyList<ObservedGroupNode> Groups,
    IReadOnlyDictionary<string, ObservedMemberNode> Members)
{
    public static ObservedRunProjection Empty { get; } = new(Array.Empty<ObservedGroupNode>(),
        new Dictionary<string, ObservedMemberNode>().ToFrozenDictionary(StringComparer.Ordinal));

    public static ObservedRunProjection Create(ReplayDocument document, long throughSeq)
    {
        // Authored events do not carry a canonical Applied disposition for this additive protocol.
        var prefix = document.Records.Where(record => record.Event.Seq <= throughSeq &&
            record.Metadata.Projection == ProjectionDisposition.Applied).Select(record => record.Event).ToArray();
        var standalone = prefix.Where(item => item.Kind == SceneKind.SessionStarted && item.Session is not null)
            .Select(item => item.Session!).ToHashSet(StringComparer.Ordinal);
        var roots = new Dictionary<string, HarnessId>(StringComparer.Ordinal);
        var groups = new Dictionary<string, (string Root, HarnessId Harness, DateTimeOffset Attached, DateTimeOffset? Closed)>(StringComparer.Ordinal);
        var members = new Dictionary<string, ObservedMemberNode>(StringComparer.Ordinal);
        foreach (var item in prefix)
        {
            if (!SceneEventValidation.ValidatePayload(item)) continue;
            if (item.Kind == SceneKind.SessionStarted && item.Session is { } session)
            { roots.TryAdd(session, item.Harness); continue; }
            if (item.How != Observed.Observed || item.Session is not { } root || !roots.TryGetValue(root, out var harness) || harness != item.Harness ||
                !item.Payload.TryGetProperty("runProtocol", out var protocol) || protocol.GetString() != "observed-subagents-v1" ||
                item.Kind is not (SceneKind.RunStarted or SceneKind.RunMemberStarted or SceneKind.RunMemberEnded or SceneKind.RunEnded)) continue;
            var id = item.Payload.GetProperty("Run").GetProperty("id").GetString()!;
            if (item.Kind == SceneKind.RunStarted)
            {
                if (id == root || standalone.Contains(id) || members.ContainsKey(id) || groups.ContainsKey(id)) continue;
                groups.Add(id, (root, harness, item.At, null)); continue;
            }
            if (!groups.TryGetValue(id, out var group) || group.Root != root || group.Harness != item.Harness || group.Closed is not null) continue;
            if (item.Kind == SceneKind.RunEnded)
            { groups[id] = (group.Root, group.Harness, group.Attached, item.At); continue; }
            var member = item.Payload.GetProperty("Member"); var child = member.GetProperty("id").GetString()!;
            if (child == root || child == id || standalone.Contains(child) || groups.ContainsKey(child)) continue;
            var known = members.GetValueOrDefault(child);
            if (known is not null && known.GroupId != id) continue;
            if (item.Kind == SceneKind.RunMemberStarted)
            {
                var role = member.TryGetProperty("role", out var reported) ? reported.GetString() : known?.Role;
                members[child] = new(child, id, root, role, known?.FirstStarted ?? item.At, item.At, known?.LastStopped, true, item.Seq);
            }
            else if (known is not null) members[child] = known with { LastStopped = item.At, LatestIsStart = false, LastSequence = item.Seq };
        }
        var observed = groups.Select(pair => new ObservedGroupNode(pair.Key, pair.Value.Root, pair.Value.Harness, pair.Value.Attached, pair.Value.Closed,
            Array.AsReadOnly(members.Values.Where(member => member.GroupId == pair.Key).OrderBy(member => member.FirstStarted)
                .ThenBy(member => member.Id, StringComparer.Ordinal).ToArray()))).ToArray();
        return new(Array.AsReadOnly(observed), members.ToFrozenDictionary(StringComparer.Ordinal));
    }
}
