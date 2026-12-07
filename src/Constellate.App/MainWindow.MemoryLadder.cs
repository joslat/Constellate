using Constellate.Contracts;

namespace Constellate.App;

/// <summary>
/// The memory ladder in the Inspector (W5): a delivered item says where it came from, "from your personal memory" or "for this
/// task"; an item kept for one task says so; and a personal copy is shown read-only, with whom it was given to here and, when a
/// local item uses its key, that it is overridden. Only what the ledger recorded is drawn.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>How the Inspector of a delivery names one revision it included, with the rung it came from.</summary>
    private string DeliveredLabel(string revision)
    {
        var item = _controller.Scene.RevisionOf(revision);
        if (item?.Scope != DecisionScope.Personal) return TraceLabel(revision) + (MemoryProjection.ScopeOrigin(item) is { } origin ? " · " + origin : "");
        return "Personal " + MemoryProjection.KindName(item.Kind).ToLowerInvariant() + " · " + item.Key + " · " + MemoryProjection.ScopeOrigin(item);
    }

    /// <summary>The line under an item kept for one task: which task, and that only its sessions are given it.</summary>
    private void RenderRuleScope(RuleNode rule)
    {
        if (rule.Scope != DecisionScope.Task) return;
        Detail("For this task only · " + MemoryProjection.TaskLabel(_controller.Scene, rule.Task) +
            ". Only its sessions are given it; it stays in this workspace's working store and is not written to .mind/.", name: "RuleScopeCaption");
    }

    /// <summary>A read-only copy of one of your personal items in this workspace.</summary>
    private void RenderPersonalCopy(RuleNode copy)
    {
        var scene = _controller.Scene;
        Section("◇  PERSONAL " + MemoryProjection.KindName(copy.Kind).ToUpperInvariant() + " · " + copy.Key);
        DetailTitle(copy.Text ?? "Wording not reported");
        FullDetail(copy.Id);
        Detail("From your personal memory · kept by you " + ReplayTime.Format(copy.At) + " · a read-only copy from the home store", name: "PersonalCopyBasis");
        if (copy.PersonalItem is { } item) FullDetail("Home store item: " + item);
        var current = scene.PersonalHeads.GetValueOrDefault(copy.Key) == copy.Id;
        var overriding = current ? scene.OverriddenBy(copy.Key, null) : null;
        Detail(!current ? copy.State == "superseded" ? "Replaced here by newer words you kept as personal." : "Withdrawn here: your personal memory no longer holds it."
            : overriding is not null ? "Overridden by the workspace's " + overriding + ": the workspace's own item is given instead."
            : "Given to this workspace's sessions that read " + copy.Key + ", unless an item kept for their task uses the key.", name: "PersonalCopyState");
        if (overriding is not null && scene.Heads.TryGetValue(overriding, out var local)) { Link("The workspace's " + overriding, local); FullDetail(local); }
        foreach (var older in scene.Predecessors(copy.Id)) Link("Earlier personal words", older);
        Section("GIVEN TO");
        var given = scene.Deliveries.Where(delivery => delivery.Revision == copy.Id).ToArray();
        foreach (var delivery in given) { Link("Given to " + TraceLabel(delivery.Session) + " · " + delivery.Basis, delivery.Packet); FullDetail(delivery.Packet); }
        if (given.Length == 0) Detail("Delivery not reported.");
        Detail("A personal item is never written to .mind/. This workspace's working store, which is not in Git, keeps the copy and whom it was given to.");
    }
}
