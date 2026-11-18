using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private static bool IsRunObservation(SceneEvent observed) => observed.Kind is
        SceneKind.RunStarted or SceneKind.RunMemberStarted or SceneKind.RunMemberEnded or SceneKind.RunEnded;

    private async Task<List<IRecord>> RunRowsAsync(IAsyncQueryRunner tx, string run) =>
        await Rows(tx, "MATCH (r:Run {id:$run}) OPTIONAL MATCH (root:Session)-[:STARTED]->(r) RETURN r,collect(root.id) AS roots", new { run });

    private async Task ValidateRunAccessAsync(IAsyncQueryRunner tx, SceneEvent observed, EventContext context)
    {
        await RequireSession(tx, observed.Session!, observed.Harness);
        var id = context.Run!.RunId;
        var groups = await RunRowsAsync(tx, id);
        if (groups.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Run identity is ambiguous.");
        if (groups.Count == 1)
        {
            var group = groups[0]["r"].As<INode>();
            var roots = groups[0]["roots"].As<List<string>>();
            if (Value<string?>(group, "workspace") != options.Workspace || Value<string?>(group, "root") != observed.Session ||
                Value<string?>(group, "owner") != context.SourceOwner || roots.Count != 1 || roots[0] != observed.Session)
                throw Error(MindStoreError.Forbidden, "Run belongs to a different registered scope.");
        }
        if (context.Run.MemberSession is not { } child) return;
        var members = await Rows(tx, "MATCH (child:Session {id:$child}) OPTIONAL MATCH (group:Run)-[:HAS_MEMBER]->(child) RETURN group.id AS run", new { child });
        if (members.Count == 0) return; // A member start may create one positively bound fresh child.
        if (groups.Count != 1 || members.Count != 1 || members[0]["run"].As<string?>() != id)
            throw Error(MindStoreError.Forbidden, "Session is not a member of this registered group.");
        await RequireSession(tx, child, observed.Harness);
    }

    private async Task ProjectRunAsync(IAsyncQueryRunner tx, SceneEvent observed, EventContext context)
    {
        var run = context.Run!.RunId;
        var values = new { run, root = observed.Session, owner = context.SourceOwner, workspace = options.Workspace,
            at = observed.At.ToString("O"), seq = observed.Seq };
        var groups = await RunRowsAsync(tx, run);
        if (observed.Kind == SceneKind.RunStarted)
        {
            if (groups.Count != 0) throw Error(MindStoreError.Conflict, "Run already began.");
            await Run(tx, "MATCH (root:Session {id:$root}) CREATE (group:Run {id:$run,workspace:$workspace,root:$root,owner:$owner,origin:'derived-session-group',started:datetime($at)}) CREATE (root)-[:STARTED]->(group)", values);
            return;
        }
        if (groups.Count != 1) throw Error(MindStoreError.NotFound, "Run has not begun.");
        if (Value<object?>(groups[0]["r"].As<INode>(), "ended") is not null)
            throw Error(MindStoreError.Conflict, "Run observations are closed.");
        if (observed.Kind == SceneKind.RunEnded)
        {
            await Run(tx, "MATCH (group:Run {id:$run}) SET group.ended=datetime($at)", values);
            return; // Neither zero members nor owner closure supplies missing child stops.
        }
        var child = context.Run.MemberSession!;
        var members = await Rows(tx, "MATCH (group:Run {id:$run})-[member:HAS_MEMBER]->(child:Session {id:$child}) RETURN member", new { run, child });
        if (observed.Kind == SceneKind.RunMemberStarted)
        {
            var role = OptionalText(observed.Payload.GetProperty("Member"), "role");
            if (members.Count == 0)
                await Run(tx, "MATCH (group:Run {id:$run}),(h:Harness {id:$harness}) CREATE (child:Session {id:$child,started:datetime($at)}) SET child.role=$role CREATE (child)-[:RUN_ON]->(h) CREATE (group)-[:HAS_MEMBER {started:datetime($at),lastStarted:datetime($at),state:'active',lastSeq:$seq}]->(child)",
                    new { run, child, harness = HarnessKey(observed.Harness), role, values.at, values.seq });
            else
                await Run(tx, "MATCH (group:Run {id:$run})-[member:HAS_MEMBER]->(child:Session {id:$child}) SET member.lastStarted=datetime($at),member.state='active',member.lastSeq=$seq,child.role=coalesce($role,child.role)",
                    new { run, child, role, values.at, values.seq });
        }
        else
        {
            if (members.Count != 1) throw Error(MindStoreError.NotFound, "Member has no observed start.");
            await Run(tx, "MATCH (group:Run {id:$run})-[member:HAS_MEMBER]->(child:Session {id:$child}) SET member.lastStopped=datetime($at),member.state='stopped',member.lastSeq=$seq",
                new { run, child, values.at, values.seq });
        }
    }
}
