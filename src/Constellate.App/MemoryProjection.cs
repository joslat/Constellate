using Constellate.Contracts;

namespace Constellate.App;

public sealed record MemoryDecision(string Key, RuleNode? Head, IReadOnlyList<RuleNode> Revisions,
    IReadOnlyList<RuleNode> Pending, int Recipients, IReadOnlyList<CheckNode> Checks);
public sealed record RevisionAssociations(RuleNode Revision, IReadOnlyList<DeliveryNode> Deliveries,
    IReadOnlyList<ArtifactNode> Artifacts, IReadOnlyList<CheckNode> Checks);

/// <summary>Ledger associations only. Nothing here claims model use, search results or a shared-mind file path.</summary>
public static class MemoryProjection
{
    public static IReadOnlyList<MemoryDecision> Decisions(ReplayScene scene) => Decisions(scene, null);

    internal static IReadOnlyList<MemoryDecision> Decisions(ReplayScene scene, HarnessId? filter) => scene.Rules.Values
        .GroupBy(rule => rule.Key, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal)
        .Select(group =>
        {
            var head = scene.Heads.TryGetValue(group.Key, out var id) ? scene.Rules.GetValueOrDefault(id) : null;
            var links = head is null ? null : Associations(scene, head, filter);
            return new MemoryDecision(group.Key, head, group.OrderBy(rule => rule.At ?? DateTimeOffset.MaxValue)
                    .ThenBy(rule => rule.Id, StringComparer.Ordinal).ToArray(),
                scene.PendingProposals.Where(rule => rule.Key == group.Key).ToArray(),
                links?.Deliveries.Select(delivery => delivery.Session).Distinct(StringComparer.Ordinal).Count() ?? 0,
                links?.Checks ?? []);
        }).ToArray();

    public static RevisionAssociations Associations(ReplayScene scene, RuleNode revision) => Associations(scene, revision, null);

    internal static RevisionAssociations Associations(ReplayScene scene, RuleNode revision, HarnessId? filter)
    {
        var deliveries = scene.Deliveries.Where(item => item.Revision == revision.Id &&
            HarnessPresentation.IncludesSession(scene, filter, item.Session)).ToArray();
        var bySession = deliveries.ToLookup(item => item.Session, StringComparer.Ordinal);
        var files = scene.Artifacts.Values.Where(item => bySession[item.Session].Any(delivery => delivery.CanAssociate(item))).ToArray();
        var ids = files.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        return new(revision, deliveries, files, scene.Checks.Values.Where(item => ids.Contains(item.Artifact)).ToArray());
    }

    public static string? SelectedKey(ReplayScene scene, string? selection)
    {
        if (selection is null) return null;
        if (scene.Rules.TryGetValue(selection, out var revision)) return revision.Key;
        var path = scene.Trace(selection);
        if (path.Count > 0) return scene.Rules[path[4]].Key;
        var keys = scene.Deliveries.Where(item => item.Packet == selection)
            .Select(item => scene.Rules.GetValueOrDefault(item.Revision)?.Key).Where(key => key is not null)
            .Distinct(StringComparer.Ordinal).ToArray();
        return keys.Length == 1 ? keys[0] : null;
    }

    public static string Basis(RuleNode? revision, bool packagedRecording = false)
    {
        var basis = revision?.ImportedOrigins is { Count: > 0 } ? "Imported history · source claim" : revision?.Basis switch
        {
            // Where a session proposed these exact words, the label says who worded them. The stored basis stays user-stated.
            "user-stated" when revision.ProposedAsWrittenBy is { } role => (packagedRecording ? "Recorded approval" : "Approved by you") + " · proposed by " + role,
            "user-stated" => packagedRecording ? "Recorded approval" : "Said by you",
            "agent-inferred" => "An assumption", "tool-observed" => "Observed", _ => "not reported"
        };
        // A preference or a practice says what it is first (W4). A rule reads as it always has.
        return revision is null || revision.Kind == DecisionKind.Rule ? basis : KindName(revision.Kind) + " · " + char.ToLowerInvariant(basis[0]) + basis[1..];
    }

    /// <summary>The name of a decision kind as the app shows it.</summary>
    public static string KindName(string kind) => kind switch
    {
        DecisionKind.Preference => "Preference", DecisionKind.Practice => "Practice", _ => "Rule"
    };

    /// <summary>The words that follow an item's kind where it is approved or given (W5): " for this task" for an item kept for
    /// one task, nothing for a workspace item.</summary>
    internal static string ForScope(RuleNode? revision) => revision?.Scope == DecisionScope.Task ? " for this task" : "";

    /// <summary>Where a delivered item came from, as the Inspector says it (W5); null for a workspace item.</summary>
    internal static string? ScopeOrigin(RuleNode? revision) => revision?.Scope switch
    {
        DecisionScope.Personal => "from your personal memory",
        DecisionScope.Task => "for this task",
        _ => null
    };

    /// <summary>The scope line of an item in Memory's Workspace list (W5).</summary>
    internal static string ScopeLine(ReplayScene scene, RuleNode? revision) => revision?.Scope switch
    {
        DecisionScope.Personal => "Personal · from your personal memory · read-only here",
        DecisionScope.Task => "Task · kept for " + TaskLabel(scene, revision.Task) + " only",
        _ => "Workspace · shared through .mind/"
    };

    /// <summary>A task as a line names it: its brief's first line when it was recorded, its id otherwise.</summary>
    internal static string TaskLabel(ReplayScene scene, string? task) => task is null ? "a task not reported"
        : scene.TaskBriefs.TryGetValue(task, out var brief) ? "“" + PersonalMindGraph.Label(brief) + "”" : task;
}
