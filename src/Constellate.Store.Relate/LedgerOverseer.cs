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

    private async Task<(string? Command, bool AwaitingEcho, string? Turn)> AuthorizedOverseerReadAsync(IAsyncQueryRunner tx, string session,
        string key, string revision)
    {
        var rows = await Rows(tx, """
            MATCH (t:Task)<-[:WORKS_ON]-(s:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {action:'follow-up'})
            WHERE c.sequence IS NOT NULL
            RETURN c.id AS id,c.overseerKey AS key,c.overseerRevision AS revision,c.echoOrdinal AS echo,c.overseerPacket AS packet,
                   c.result AS result,c.dispatchSkipped AS skipped,s.ended AS ended,s.endRequested AS ending,t.finished AS finished,
                   c.sequence AS sequence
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
            command["ended"] is not null || command["ending"] is not null ||
            command["finished"] is not null || command["key"].As<string>() != key || command["revision"].As<string>() != revision)
            throw Error(MindStoreError.Forbidden, "This Overseer turn permits one read of the approved revision.");
        return (id, command["echo"] is null, id);
    }

    private static Task BindOverseerPacketAsync(IAsyncQueryRunner tx, string session, string command, string packet) =>
        Run(tx, """
            MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {id:$command}) SET c.overseerPacket=$packet
            """, new { session, command, packet });
}
