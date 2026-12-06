using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private async Task ProjectHandoffAsync(IAsyncQueryRunner tx, SceneEvent observed)
    {
        var payload = observed.Payload; var id = Text(payload.GetProperty("Handoff"), "id");
        if (observed.Kind == SceneKind.HandoffRequested)
        {
            var request = payload.GetProperty("Handoff");
            var task = Text(request, "task"); var goal = Text(request, "goal"); var target = Text(request, "to");
            var harness = Enum.Parse<HarnessId>(Text(request, "targetHarness"));
            await RequireHandoffSessionAsync(tx, observed.Session!, observed.Harness, task, goal);
            await Require(tx, "MATCH (h:Harness {id:$id}) RETURN h", HarnessKey(harness));
            await Absent(tx, "MATCH (h:Handoff {id:$id}) RETURN h", id);
            await Absent(tx, "MATCH (s:Session {id:$id}) RETURN s", target);
            await Absent(tx, "MATCH (h:Handoff {target:$id}) RETURN h", target);
            await Run(tx, "MATCH (source:Session {id:$source}), (t:Task {id:$task}) CREATE (h:Handoff {id:$id,workspace:$workspace,owner:'constellate-handover',source:$source,sourceHarness:$sourceHarness,target:$target,targetHarness:$targetHarness,task:$task,goal:$goal,snapshot:$snapshot,requestSource:$requestSource,requestedAt:datetime($at),requestedSeq:$seq}) CREATE (source)-[:REQUESTED]->(h), (h)-[:FOR_TASK]->(t)",
                new { id, workspace = options.Workspace, source = observed.Session, sourceHarness = observed.Harness.ToString(), target,
                    targetHarness = harness.ToString(), task, goal, snapshot = payload.GetRawText(), requestSource = observed.SourceId, at = observed.At.ToString("O"), seq = observed.Seq });
            return;
        }
        var row = await Require(tx, "MATCH (h:Handoff {id:$id}) RETURN h", id);
        var handoff = row["h"].As<INode>();
        if (Value<string?>(handoff, "workspace") != options.Workspace || Value<string?>(handoff, "owner") != "constellate-handover" ||
            Value<string?>(handoff, "target") != observed.Session || Value<string?>(handoff, "targetHarness") != observed.Harness.ToString())
            throw Error(MindStoreError.Forbidden, "Hand-over belongs to a different recipient scope.");
        var taskId = handoff["task"].As<string>(); var taskGoal = handoff["goal"].As<string>();
        await RequireHandoffSessionAsync(tx, observed.Session!, observed.Harness, taskId, taskGoal);
        await RequireHandoffSessionAsync(tx, handoff["source"].As<string>(), Enum.Parse<HarnessId>(handoff["sourceHarness"].As<string>()), taskId, taskGoal);
        if (observed.Kind == SceneKind.ToolReturned)
        {
            if (Value<string?>(handoff, "contextSource") is not null) throw Error(MindStoreError.Conflict, "Hand-over context already has its immutable receipt.");
            // The context requires every item the task's sessions are given (W5), as list_decisions lists it for the task.
            var keys = Delivered(await DeliverableAsync(tx, taskId)).Select(item => item.Key).Order(StringComparer.Ordinal).ToArray();
            if (keys.Distinct(StringComparer.Ordinal).Count() != keys.Length)
                throw Error(MindStoreError.DataIntegrityError, "Task scope contains ambiguous decision heads.");
            if (keys.Length > ContractLimits.MaxPacketRevisions || !keys.SequenceEqual(payload.GetProperty("requiredKeys").EnumerateArray().Select(item => item.GetString()!).Order(StringComparer.Ordinal)))
                throw Error(MindStoreError.Conflict, "Context keys do not match the current complete task scope.");
            await Run(tx, "MATCH (h:Handoff {id:$id}) SET h.contextSource=$source,h.requiredKeys=$keys,h.contextSeq=$seq", new { id, source = observed.SourceId, keys, seq = observed.Seq });
            return;
        }
        if (Value<string?>(handoff, "continuedSource") is not null) throw Error(MindStoreError.Conflict, "Hand-over already has its continuation receipt.");
        var contextSource = Text(payload.GetProperty("Context"), "sourceId");
        if (Value<string?>(handoff, "contextSource") != contextSource) throw Error(MindStoreError.Conflict, "Continuation does not reference the original issued context.");
        var contextRows = await Rows(tx, "MATCH (e:SceneEvent {workspace:$workspace,sourceId:$source,projection:'applied'}) RETURN e", new { workspace = options.Workspace, source = contextSource });
        if (contextRows.Count != 1) throw Error(MindStoreError.Conflict, "An applied hand-over context receipt is required.");
        var context = Recorded(contextRows[0]["e"].As<INode>());
        if (context.Event.Kind != SceneKind.ToolReturned || context.Event.Session != observed.Session || context.Event.Harness != observed.Harness ||
            !context.Event.Payload.TryGetProperty("handoverProtocol", out _) || Text(context.Event.Payload.GetProperty("Handoff"), "id") != id || context.Event.Seq >= observed.Seq)
            throw Error(MindStoreError.Conflict, "Context receipt does not belong to this recipient hand-over.");
        var required = handoff["requiredKeys"].As<List<string>>().Order(StringComparer.Ordinal).ToArray();
        var packets = payload.GetProperty("Packets").EnumerateArray().ToArray();
        if (!required.SequenceEqual(context.Event.Payload.GetProperty("requiredKeys").EnumerateArray().Select(item => item.GetString()!).Order(StringComparer.Ordinal)) ||
            !required.SequenceEqual(packets.Select(item => Text(item, "key")).Order(StringComparer.Ordinal)))
            throw Error(MindStoreError.Conflict, "Recipient packets must cover the exact original context key set.");
        foreach (var packet in packets)
        {
            var packetId = Text(packet, "id"); var key = Text(packet, "key");
            var receipts = await Rows(tx, "MATCH (e:SceneEvent {workspace:$workspace,packetId:$packet,projection:'applied'}) RETURN e", new { workspace = options.Workspace, packet = packetId });
            if (receipts.Count != 1) throw Error(MindStoreError.Conflict, "A canonical recipient rule receipt is required.");
            var delivery = Recorded(receipts[0]["e"].As<INode>()).Event; var value = delivery.Payload;
            if (delivery.Kind != SceneKind.ToolReturned || delivery.Session != observed.Session || delivery.Harness != observed.Harness ||
                !value.TryGetProperty("tool", out var tool) || tool.GetString() != "read_decision" || Text(value, "key") != key ||
                Text(value.GetProperty("Packet"), "id") != packetId || Text(value, "basis") != "tool returned" || delivery.Seq >= observed.Seq)
                throw Error(MindStoreError.Conflict, "Rule receipt does not match its recipient, key and packet.");
            var links = await Rows(tx, "MATCH (s:Session {id:$session})-[:RECEIVED]->(p:Packet {id:$packet})-[:INCLUDES]->(r:Revision) RETURN r.id AS revision",
                new { session = observed.Session, packet = packetId });
            if (links.Count != 1 || links[0]["revision"].As<string>() != Text(value.GetProperty("Revision"), "id"))
                throw Error(MindStoreError.Conflict, "Packet lacks its exact recipient graph association.");
        }
        await Run(tx, "MATCH (source:Session {id:$source}), (recipient:Session {id:$target}), (h:Handoff {id:$id}) CREATE (source)-[:HANDED_TO {handoff:$id,at:datetime($at)}]->(recipient) SET h.continuedSource=$eventSource,h.continuedSeq=$seq",
            new { id, source = handoff["source"].As<string>(), target = observed.Session, at = observed.At.ToString("O"), eventSource = observed.SourceId, seq = observed.Seq });
    }

    private async Task RequireHandoffSessionAsync(IAsyncQueryRunner tx, string session, HarnessId harness, string task, string goal)
    {
        await RequireSession(tx, session, harness);
        var rows = await Rows(tx, "MATCH (w:Workspace {id:$workspace})-[:HAS_TASK]->(t:Task {id:$task})<-[:WORKS_ON]-(s:Session {id:$session}) RETURN t.goal AS goal", new { workspace = options.Workspace, session, task });
        if (rows.Count != 1) throw Error(MindStoreError.Forbidden, "Session is not assigned to the hand-over task in this workspace.");
        if (rows[0]["goal"].As<string>() != goal) throw Error(MindStoreError.Conflict, "Hand-over goal differs from the stored task definition.");
    }
}
