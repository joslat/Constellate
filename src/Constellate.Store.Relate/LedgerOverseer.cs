using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private async Task RequireOverseerGrantAsync(IAsyncQueryRunner tx, string session, string owner, OverseerRuleRead grant)
    {
        var workspace = options.Workspace;
        var rows = await Rows(tx, """
            MATCH (e:SceneEvent {workspace:$workspace,sourceId:$source,projection:'raw-only'})
            WHERE $replay OR e.owner=$owner
            RETURN e
            """, new { workspace, source = grant.Initialization, replay = options.Replay, owner });
        var initial = rows.Count == 1 ? Recorded(rows[0]["e"].As<INode>()).Event : null;
        if (initial is not { Kind: SceneKind.HarnessObserved, Harness: HarnessId.ClaudeCode, How: Observed.Observed } ||
            initial.Session != session || !initial.Payload.TryGetProperty("Cli", out var cli) || Text(cli, "type") != "system" ||
            OptionalText(cli, "subtype") != "init" || !cli.TryGetProperty("settings", out var settings) ||
            !settings.TryGetProperty("ruleReadOnly", out var limited) || limited.ValueKind != System.Text.Json.JsonValueKind.True)
            throw Error(MindStoreError.Forbidden, "The original Claude session has not confirmed its rule-only tools.");

        var approved = await Rows(tx, """
            MATCH (:Workspace {id:$workspace})-[:HAS_DECISION]->(:Decision {key:$key})-[:HEAD]->
                  (r:Revision {id:$revision,basis:'user-stated',state:'approved'})-[:DERIVED_FROM]->(i:Interaction {author:'you'})
            WHERE i.text=r.text AND (r.deliveryRetracted IS NULL OR r.deliveryRetracted=false)
            RETURN i.id AS interaction
            """, new { workspace, key = grant.Key, revision = grant.Revision });
        if (approved.Count != 1 || !options.Replay && (await Rows(tx, """
            MATCH (e:SceneEvent {workspace:$workspace,interaction:$interaction,composerWords:true,projection:'applied'}) RETURN e.sourceId AS id
            """, new { workspace, interaction = approved[0]["interaction"].As<string>() })).Count != 1)
            throw Error(MindStoreError.Conflict, "The selected rule or its original human approval changed.");
        var holders = await FindStaleInTransactionAsync(tx, grant.Key);
        if (!holders.Any(holder => holder.Session == session && holder.Packet == grant.EarlierPacket))
            throw Error(MindStoreError.Conflict, "The session no longer holds the selected earlier packet.");
        if ((await Rows(tx, """
            MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {overseerRevision:$revision}) RETURN c.id AS id LIMIT 1
            """, new { session, revision = grant.Revision })).Count != 0)
            throw Error(MindStoreError.Conflict, "This session already has an Overseer request for this revision.");
    }

    /// <summary>
    /// The Overseer's drafted plan follow-up (W3). Its words were checked against the payload when the event was validated.
    /// Here: it reads the latest recorded PLAN.md; the session was not started to review shared rules only; it quotes only
    /// what this session received, word for word and of its recorded kind, and only the current, approved revision of each
    /// item, not one replaced or retracted for future delivery; and its permission belongs to this session and admits this
    /// message within its cap. Under the owner's workspace permission (7 December), the grant it names is in force, with its
    /// cap, and the owner has not stopped the Overseer for this session. The step's own words come from the plan file, whose
    /// bytes the ledger does not keep.
    /// </summary>
    private async Task RequireOverseerPlanAsync(IAsyncQueryRunner tx, string session, string owner, OverseerPlanFollowUp plan)
    {
        var workspace = options.Workspace;
        var latest = await Rows(tx, """
            MATCH (:Session)-[:PRODUCED]->(a:Artifact {path:$path}) RETURN a.id AS id,a.observedSequence AS sequence ORDER BY sequence DESC LIMIT 1
            """, new { path = OverseerPlanFollowUp.PlanPath });
        if (latest.Count != 1 || latest[0]["id"].As<string>() != plan.Plan)
            throw Error(MindStoreError.Conflict, "The drafted follow-up must read the latest recorded plan.");
        var initializations = await Rows(tx, """
            MATCH (e:SceneEvent {workspace:$workspace,owner:$owner,projection:'raw-only'}) RETURN e
            """, new { workspace, owner });
        if (initializations.Select(row => Recorded(row["e"].As<INode>()).Event).Any(item => RuleOnlyInitialization(item, session)))
            throw Error(MindStoreError.Forbidden, "A session that reviews shared rules only takes no plan follow-up.");
        // Each quoted item must be what the one delivery statement gives this session now (W5), from the rung the quote names:
        // the workspace's item, this task's own item, or the owner's personal item that no local item overrides. And this
        // session must have received that very revision.
        var deliverable = plan.Received.Count == 0 ? [] : Delivered(await DeliverableAsync(tx, await SessionTaskAsync(tx, session)));
        foreach (var item in plan.Received)
        {
            var current = deliverable.SingleOrDefault(candidate => candidate.Key == item.Key && candidate.Scope == item.Scope &&
                candidate.Revision.Id == item.Revision);
            var received = current is null ? [] : await Rows(tx, """
                MATCH (:Session {id:$session})-[:RECEIVED]->(:Packet)-[:INCLUDES]->(r:Revision {id:$revision}) RETURN r.id AS id LIMIT 1
                """, new { session, revision = item.Revision });
            if (current is null || received.Count != 1 || current.Revision.State != "approved" || current.Kind != item.Kind ||
                current.Revision.Text != item.Text)
                throw Error(MindStoreError.Conflict, "The drafted follow-up quotes only the current approved words this session received.");
        }
        if (plan.Grant is not null) await RequireOverseerWorkspaceGrantAsync(tx, session, plan);
        var sent = await Rows(tx, """
            MATCH (s:Session)-[:HAS_COMMAND]->(c:SessionCommand {overseerPermission:$permission})
            RETURN s.id AS session,c.overseerStanding AS standing,c.overseerCap AS cap,c.overseerGrant AS grant
            """, new { permission = plan.Permission.ToString("D") });
        // Every message under one permission is on this session, with the same standing, cap and grant; a message recorded
        // before caps could be chosen (6 December) carries none and had the cap of five.
        if (sent.Count != plan.Ordinal - 1 || sent.Any(row => row["session"].As<string>() != session || row["standing"].As<bool>() != plan.Standing ||
                plan.Standing && (row["cap"].As<long?>() ?? OverseerPlanFollowUp.StandingCap) != plan.Cap || row["grant"].As<string?>() != plan.Grant))
            throw Error(MindStoreError.Conflict, "The Overseer permission does not admit this message.");

        static bool RuleOnlyInitialization(SceneEvent item, string session) =>
            item is { Kind: SceneKind.HarnessObserved, How: Observed.Observed } && item.Session == session &&
            item.Payload.TryGetProperty("Cli", out var cli) && Text(cli, "type") == "system" && OptionalText(cli, "subtype") == "init" &&
            cli.TryGetProperty("settings", out var settings) && settings.TryGetProperty("ruleReadOnly", out var limited) &&
            limited.ValueKind == System.Text.Json.JsonValueKind.True;
    }

    private async Task<(string? Command, bool AwaitingEcho, string? Turn)> AuthorizedOverseerReadAsync(IAsyncQueryRunner tx, string session,
        string key, string revision)
    {
        var rows = await Rows(tx, """
            MATCH (t:Task)<-[:WORKS_ON]-(s:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {action:'follow-up'})
            WHERE c.sequence IS NOT NULL
            RETURN c.id AS id,c.overseerKey AS key,c.overseerRevision AS revision,c.echoOrdinal AS echo,c.overseerPacket AS packet,
                   c.result AS result,c.dispatchSkipped AS skipped,s.ended AS ended,s.endRequested AS ending,t.finished AS finished,
                   c.sequence AS sequence,c.processEnded AS processEnded
            ORDER BY sequence DESC LIMIT 1
            """, new { session });
        if (rows.Count == 0) return default;
        var command = rows[0];
        var id = command["id"].As<string>();
        if (command["key"] is null)
        {
            // Preserve the previous turn's fence until the original CLI echoes the new manual input.
            var awaiting = command["echo"] is null && (await Rows(tx, """
                MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand)
                WHERE c.overseerKey IS NOT NULL RETURN c.id AS id LIMIT 1
                """, new { session })).Count != 0;
            return (null, awaiting, id);
        }
        if (command["packet"] is not null || command["result"] is not null || command["skipped"] is not null ||
            command["processEnded"] is not null || command["ended"] is not null || command["ending"] is not null ||
            command["finished"] is not null || command["key"].As<string>() != key || command["revision"].As<string>() != revision)
            throw Error(MindStoreError.Forbidden, "This Overseer turn permits one read of the approved revision.");
        return (id, command["echo"] is null, id);
    }

    private static Task BindOverseerPacketAsync(IAsyncQueryRunner tx, string session, string command, string packet) =>
        Run(tx, """
            MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {id:$command}) SET c.overseerPacket=$packet
            """, new { session, command, packet });
}
