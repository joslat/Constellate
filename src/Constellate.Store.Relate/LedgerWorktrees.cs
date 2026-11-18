using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private static Task<List<IRecord>> WorktreeAssociationsAsync(IAsyncQueryRunner tx, string session) =>
        Rows(tx, "MATCH (s:Session {id:$session})-[snapshot:IN_WORKTREE]->(w:Worktree) RETURN snapshot,w.id AS id,w.repository AS repository", new { session });

    private async Task<bool> ValidateWorktreeAccessAsync(IAsyncQueryRunner tx, SceneEvent observed, EventContext context)
    {
        await RequireSession(tx, observed.Session!, observed.Harness);
        var children = await Rows(tx, "MATCH (:Run)-[:HAS_MEMBER]->(s:Session {id:$session}) RETURN count(s) AS count", new { session = observed.Session });
        if (children.Single()["count"].As<long>() != 0)
            throw Error(MindStoreError.Forbidden, "A derived member cannot attest a root checkout.");
        var binding = context.Worktree!;
        var existing = await Rows(tx, "MATCH (w:Worktree {id:$id}) RETURN w.repository AS repository", new { id = binding.Id });
        if (existing.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Checkout identity is ambiguous.");
        if (existing.Count == 1 && existing[0]["repository"].As<string?>() != binding.Repository)
            throw Error(MindStoreError.Forbidden, "Checkout belongs to another repository.");
        var associations = await WorktreeAssociationsAsync(tx, observed.Session!);
        if (associations.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Session has multiple checkout observations.");
        if (associations.Count == 0) return false;
        var row = associations[0];
        var snapshot = row["snapshot"].As<IRelationship>();
        if (!snapshot.Properties.TryGetValue("owner", out var owner) || owner.As<string>() != context.SourceOwner ||
            row["repository"].As<string?>() != binding.Repository)
            throw Error(MindStoreError.Forbidden, "Checkout observation belongs to another registered scope.");
        if (row["id"].As<string>() != binding.Id || !snapshot.Properties.TryGetValue("folder", out var folder) ||
            folder.As<string>() != binding.Folder ||
            (snapshot.Properties.TryGetValue("branch", out var branch) ? branch.As<string?>() : null) != binding.Branch ||
            !snapshot.Properties.TryGetValue("at", out var at) || !Date(at).EqualsExact(binding.ObservedAt))
            throw Error(MindStoreError.Conflict, "Session checkout observation is immutable.");
        return true;
    }

    private async Task ProjectWorktreeAsync(IAsyncQueryRunner tx, SceneEvent observed, EventContext context)
    {
        var sessions = await Rows(tx, "MATCH (s:Session {id:$session}) RETURN s.ended AS ended", new { session = observed.Session });
        if (sessions.Single()["ended"] is not null)
            throw Error(MindStoreError.Conflict, "New checkout observations require a live root session.");
        if ((await WorktreeAssociationsAsync(tx, observed.Session!)).Count != 0)
            throw Error(MindStoreError.Conflict, "Session already has its immutable checkout observation.");
        var binding = context.Worktree!;
        await Run(tx, "MATCH (s:Session {id:$session}) MERGE (w:Worktree {id:$id}) ON CREATE SET w.repository=$repository CREATE (s)-[:IN_WORKTREE {folder:$folder,at:datetime($at),owner:$owner}]->(w)",
            new { session = observed.Session, id = binding.Id, repository = binding.Repository, folder = binding.Folder,
                at = binding.ObservedAt.ToString("O"), owner = context.SourceOwner });
        if (binding.Branch is not null)
            await Run(tx, "MATCH (s:Session {id:$session})-[snapshot:IN_WORKTREE]->(:Worktree {id:$id}) SET snapshot.branch=$branch",
                new { session = observed.Session, id = binding.Id, branch = binding.Branch });
    }
}
