using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    /// <summary>
    /// The personal overlay (W5). A copy is a read-only revision with the home store's revision id and words exactly, marked
    /// scope personal, held by this workspace's <c>PersonalItem</c> for its key. A newer copy of the same key replaces the
    /// earlier one, which is kept with SUPERSEDES so a session that holds it can be found. A withdrawal leaves the key with no
    /// copy. Nothing here is a Decision, so nothing here is exported to <c>.mind/</c>, and no statement is built from text.
    /// </summary>
    private async Task ProjectPersonalOverlayAsync(IAsyncQueryRunner tx, SceneEvent e)
    {
        await RequireWorkspace(tx);
        var p = e.Payload;
        var key = Text(p.GetProperty("Personal"), "key");
        var at = e.At.ToString("O");
        var current = await Rows(tx, """
            MATCH (:Workspace {id:$workspace})-[:HAS_PERSONAL]->(p:PersonalItem {key:$key}) OPTIONAL MATCH (p)-[:HEAD]->(r:Revision) RETURN r.id AS head
            """, new { workspace = options.Workspace, key });
        if (current.Count > 1) throw Error(MindStoreError.DataIntegrityError, "A personal key has more than one copy.");
        var head = current.Count == 0 ? null : current[0]["head"].As<string?>();
        if (Text(p, "action") == PersonalOverlayEvent.Withdraw)
        {
            if (head is null) throw Error(MindStoreError.Conflict, "No personal item is overlaid for this key.");
            await Run(tx, """
                MATCH (:Workspace {id:$workspace})-[:HAS_PERSONAL]->(p:PersonalItem {key:$key})-[h:HEAD]->(:Revision) DELETE h SET p.withdrawnAt=datetime($at)
                """, new { workspace = options.Workspace, key, at });
            return;
        }
        var personal = p.GetProperty("Personal");
        var revision = p.GetProperty("Revision");
        var id = Text(revision, "id");
        if (head == id) throw Error(MindStoreError.Conflict, "This personal revision is already overlaid.");
        var text = Text(revision, "text");
        var existing = await Rows(tx, "MATCH (r:Revision {id:$id}) RETURN r.scope AS scope,r.text AS text,r.personalKey AS key", new { id });
        if (existing.Count != 0 && (existing[0]["scope"].As<string?>() != DecisionScope.Personal || existing[0]["text"].As<string?>() != text ||
            existing[0]["key"].As<string?>() != key))
            throw Error(MindStoreError.Conflict, "This revision id already names different words.");
        await Run(tx, """
            MATCH (w:Workspace {id:$workspace}) MERGE (p:PersonalItem {key:$key}) ON CREATE SET p.firstCopiedAt=datetime($at)
            SET p.kind=$kind, p.item=$item, p.copiedAt=datetime($at) REMOVE p.withdrawnAt MERGE (w)-[:HAS_PERSONAL]->(p)
            """, new { workspace = options.Workspace, key, kind = Text(personal, "kind"), item = Text(personal, "item"), at });
        if (existing.Count == 0)
            await Run(tx, """
                CREATE (r:Revision {id:$id,text:$text,basis:'user-stated',state:'approved',at:datetime($revisionAt),scope:'personal',personalKey:$key,personalItem:$item})
                """, new { id, text, revisionAt = Text(revision, "at"), key, item = Text(personal, "item") });
        if (head is not null)
            await Run(tx, """
                MATCH (:PersonalItem {key:$key})-[h:HEAD]->(old:Revision), (r:Revision {id:$id}) DELETE h SET old.state='superseded'
                FOREACH (_ IN CASE WHEN $fresh THEN [1] ELSE [] END | CREATE (r)-[:SUPERSEDES]->(old))
                """, new { key, id, fresh = existing.Count == 0 });
        var written = await Rows(tx, """
            MATCH (p:PersonalItem {key:$key}), (r:Revision {id:$id}) SET r.state='approved' CREATE (p)-[:HEAD]->(r) RETURN r.id AS id
            """, new { key, id });
        if (written.Count != 1) throw Error(MindStoreError.DataIntegrityError, "The personal copy lost its key or its revision.");
    }
}

/// <summary>The personal copy this workspace holds for one key (W5): its current revision, or none after a withdrawal.</summary>
public sealed record PersonalCopy(string Key, string? Head);

/// <summary>What this workspace's personal overlay holds, and how many distinct sessions were given a copy of each home item.</summary>
public sealed record PersonalOverlayState(IReadOnlyList<PersonalCopy> Copies, IReadOnlyDictionary<string, long> SessionsGiven);

public sealed partial class RelateMindStore
{
    /// <summary>Reads the personal overlay for the app's own act of bringing it up to date. Read-only; fixed statements.</summary>
    public async Task<PersonalOverlayState> ReadPersonalOverlayAsync(CancellationToken ct)
    {
        var copies = await ReadAsync("""
            MATCH (:Workspace {id:$workspace})-[:HAS_PERSONAL]->(p:PersonalItem) OPTIONAL MATCH (p)-[:HEAD]->(r:Revision)
            RETURN p.key AS key, r.id AS head ORDER BY key
            """, new { workspace = options.Workspace }, ct);
        var given = await ReadAsync("""
            MATCH (s:Session)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(r:Revision {scope:'personal'})
            RETURN r.personalItem AS item, count(DISTINCT s) AS sessions ORDER BY item
            """, null, ct);
        return new(copies.Select(row => new PersonalCopy(row["key"].As<string>(), row["head"].As<string?>())).ToArray(),
            given.Where(row => row["item"] is not null).ToDictionary(row => row["item"].As<string>(), row => row["sessions"].As<long>(), StringComparer.Ordinal));
    }
}
