using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

/// <summary>
/// The owner's standing permission for the Overseer (7 December 2026; see docs/contract-decisions-overseer-standing.md).
/// Each grant, revocation and session stop is kept as
/// <c>(:Workspace)-[:HAS_OVERSEER_PERMISSION]-&gt;(:OverseerPermission {source, level, granted, origin, cap, session, previous,
/// sequence, at})</c>. The workspace's permission in force is its latest workspace-level fact when that fact is a grant.
/// Every value is a parameter; the statements are fixed.
/// </summary>
public sealed partial class RelateMindStore
{
    /// <summary>The workspace's latest workspace-level permission fact: its source, whether it grants, and its cap.</summary>
    private async Task<(string Source, bool Granted, long? Cap)?> LatestOverseerPermissionAsync(IAsyncQueryRunner tx)
    {
        var rows = await Rows(tx, """
            MATCH (:Workspace {id:$workspace})-[:HAS_OVERSEER_PERMISSION]->(p:OverseerPermission {level:$level})
            RETURN p.source AS source,p.granted AS granted,p.cap AS cap ORDER BY p.sequence DESC LIMIT 1
            """, new { workspace = options.Workspace, level = OverseerPermissionEvent.Workspace });
        return rows.Count == 0 ? null : (rows[0]["source"].As<string>(), rows[0]["granted"].As<bool>(), rows[0]["cap"].As<long?>());
    }

    /// <summary>
    /// Admits one recorded act of the owner. <c>previous</c> must name the workspace's latest workspace-level fact, or be null
    /// when it has none: a grant from the general settings is therefore the workspace's first fact, recorded once, and never
    /// after a grant or a revocation of its own. A revocation and a session stop need the grant in force; a session is stopped
    /// at most once under one grant, and only a session of a task in this workspace.
    /// </summary>
    private async Task ProjectOverseerPermissionAsync(IAsyncQueryRunner tx, SceneEvent item)
    {
        await RequireWorkspace(tx);
        var payload = item.Payload;
        var level = Text(payload, "level");
        var granted = payload.GetProperty("granted").GetBoolean();
        var previous = OptionalText(payload, "previous");
        var latest = await LatestOverseerPermissionAsync(tx);
        if (previous != latest?.Source)
            throw Error(MindStoreError.Conflict, "The workspace's Overseer permission changed since it was shown.");
        if (!granted && latest is not { Granted: true })
            throw Error(MindStoreError.Conflict, "No workspace permission for the Overseer is in force.");
        string? session = null;
        if (level == OverseerPermissionEvent.Session)
        {
            session = Text(payload.GetProperty("Session"), "id");
            if (After(session, OwnedSessionPrefix) is null || (await Rows(tx, """
                    MATCH (:Workspace {id:$workspace})-[:HAS_TASK]->(:Task)<-[:WORKS_ON]-(s:Session {id:$session}) RETURN s.id AS id
                    """, new { workspace = options.Workspace, session })).Count != 1)
                throw Error(MindStoreError.NotFound, "A session Constellate started in this workspace is required.");
            if (await OverseerStoppedAsync(tx, session, previous!))
                throw Error(MindStoreError.Conflict, "The Overseer is already stopped for this session.");
        }
        await Run(tx, """
            MATCH (w:Workspace {id:$workspace})
            CREATE (w)-[:HAS_OVERSEER_PERMISSION]->(p:OverseerPermission {source:$source,level:$level,granted:$granted,
                sequence:$sequence,at:datetime($at)})
            SET p.origin=$origin,p.cap=$cap,p.session=$session,p.previous=$previous
            """, new
        {
            workspace = options.Workspace, source = item.SourceId, level, granted, sequence = item.Seq, at = item.At.ToString("O"),
            origin = OptionalText(payload, "origin"), cap = payload.TryGetProperty("cap", out var cap) ? (long?)cap.GetInt64() : null,
            session, previous
        });
    }

    /// <summary>The owner stopped the Overseer for this session under this grant.</summary>
    private async Task<bool> OverseerStoppedAsync(IAsyncQueryRunner tx, string session, string grant) => (await Rows(tx, """
        MATCH (:Workspace {id:$workspace})-[:HAS_OVERSEER_PERMISSION]->(p:OverseerPermission {level:$level,session:$session,previous:$grant})
        RETURN p.source AS source LIMIT 1
        """, new { workspace = options.Workspace, level = OverseerPermissionEvent.Session, session, grant })).Count != 0;

    /// <summary>
    /// A plan follow-up sent with no click under the owner's workspace permission (7 December): the grant it names is the one
    /// in force, with the cap it carries; the owner has not stopped the Overseer for this session under it; and every earlier
    /// message to this session under that grant used the same permission, so that the cap counts per session.
    /// </summary>
    private async Task RequireOverseerWorkspaceGrantAsync(IAsyncQueryRunner tx, string session, OverseerPlanFollowUp plan)
    {
        var latest = await LatestOverseerPermissionAsync(tx);
        if (latest is not { Granted: true } grant || grant.Source != plan.Grant)
            throw Error(MindStoreError.Conflict, "The workspace permission for the Overseer is not in force.");
        if (grant.Cap != plan.Cap)
            throw Error(MindStoreError.Conflict, "The message does not carry its workspace permission's cap.");
        if (await OverseerStoppedAsync(tx, session, grant.Source))
            throw Error(MindStoreError.Conflict, "You stopped the Overseer for this session.");
        var earlier = await Rows(tx, """
            MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {overseerGrant:$grant}) RETURN c.overseerPermission AS permission
            """, new { session, grant = grant.Source });
        if (earlier.Any(row => row["permission"].As<string>() != plan.Permission.ToString("D")))
            throw Error(MindStoreError.Conflict, "One session takes one permission under a workspace grant.");
    }
}
