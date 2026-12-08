using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private async Task ProjectSessionCommandRequestAsync(IAsyncQueryRunner tx, SceneEvent item)
    {
        var task = Text(item.Payload.GetProperty("Task"), "id");
        var session = Text(item.Payload.GetProperty("Session"), "id");
        var command = item.Payload.GetProperty("Command");
        var id = Text(command, "id");
        var action = Text(command, "action");
        var target = OptionalText(command, "target");
        var revision = OptionalText(command, "revision");
        var overseer = command.TryGetProperty("Overseer", out var grant) ? OverseerRuleRead.FromPayload(grant) : null;
        var plan = command.TryGetProperty("OverseerPlan", out var drafted) ? OverseerPlanFollowUp.FromPayload(drafted) : null;
        // An owned session is its task's first ("session:" and the task's identity) or one a recorded continuation requested.
        // Its process's owner name is made from the session's identity, which for a first session is the task's.
        if (After(task, OwnedTaskPrefix) is not { } taskIdentity || After(session, OwnedSessionPrefix) is not { } sessionIdentity)
            throw Error(MindStoreError.NotFound, "The original owned Claude Code session is required.");
        var owner = OwnedSessionOwnerPrefix + sessionIdentity;
        await RequireSession(tx, session, HarnessId.ClaudeCode);
        if (sessionIdentity != taskIdentity && (await Rows(tx,
                "MATCH (:Task {id:$task})-[:HAS_CONTINUATION]->(c:TaskContinuation {session:$session}) RETURN c.session AS session",
                new { task, session })).Count != 1)
            throw Error(MindStoreError.NotFound, "The original owned Claude Code session is required.");
        var binding = await Rows(tx, """
            MATCH (:Workspace {id:$workspace})-[:HAS_TASK]->(t:Task {id:$task})<-[:WORKS_ON]-(s:Session {id:$session}),
                  (:SceneEvent {workspace:$workspace,sourceId:$creation,projection:'applied',owner:$taskOwner}),
                  (started:SceneEvent {workspace:$workspace,sourceId:$start,projection:'applied'})
            WHERE $replay OR started.owner=$owner
            RETURN s.ended AS ended,s.endRequested AS endRequested,t.archived AS archived,t.finished AS finished
            """, new
        {
            workspace = options.Workspace, task, session, owner, replay = options.Replay,
            creation = TaskCreationEvent.Identity(options.Workspace, task), taskOwner = TaskCreationEvent.Owner,
            start = $"task-run:{session}:{SceneKind.SessionStarted}"
        });
        if (binding.Count != 1)
            throw Error(MindStoreError.NotFound, "The original owned Claude Code session is required.");
        var state = binding.Single();
        if (state["ended"] is not null || state["endRequested"] is not null ||
            state["archived"] is not null && state["archived"].As<bool>())
            throw Error(MindStoreError.Conflict, "The session is ending, ended, or archived.");
        if ((overseer is not null || plan is not null) && state["finished"] is not null)
            throw Error(MindStoreError.Conflict, "The task has a recorded outcome.");
        // A command whose process ended with no result recorded for it is concluded (8 December): it holds back no new turn.
        if ((await Rows(tx, """
            MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {action:'interrupt'})
            WHERE c.control IS NULL AND c.dispatchSkipped IS NULL AND c.processEnded IS NULL
            RETURN c.id AS id
            """, new { session })).Count != 0)
            throw Error(MindStoreError.Conflict, "The previous interrupt has no recorded reply or confirmed skip.");

        var followUps = await Rows(tx, """
            MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {action:'follow-up'})
            RETURN c.id AS id,c.result AS result,c.dispatchSkipped AS skipped,c.processEnded AS ended
            """, new { session });
        if (action == SessionCommandEvent.FollowUp && followUps.Any(row => row["result"] is null && row["skipped"] is null && row["ended"] is null))
            throw Error(MindStoreError.Conflict, "A follow-up still has no recorded result.");
        if (action == SessionCommandEvent.Interrupt && (target is null
            ? followUps.Count != 0
            : !followUps.Any(row => row["id"].As<string>() == target && row["result"] is null && row["skipped"] is null && row["ended"] is null)))
            throw Error(MindStoreError.Conflict, "The interrupt target is outside the active turn history.");
        if (revision is not null)
        {
            if (await WorkspaceRuleTextAsync(tx, revision) != Text(command, "text"))
                throw Error(MindStoreError.Conflict, "Delivery text must match the selected revision exactly.");
            await RequireDeliverableAsync(tx, revision);
        }
        if (overseer is not null) await RequireOverseerGrantAsync(tx, session, owner, overseer);
        if (plan is not null) await RequireOverseerPlanAsync(tx, session, owner, plan);

        await Run(tx, """
            MATCH (s:Session {id:$session})
            CREATE (s)-[:HAS_COMMAND]->(c:SessionCommand {id:$id,action:$action,sequence:$sequence})
            SET c.target=$target,c.revision=$revision,c.overseerKey=$overseerKey,c.overseerRevision=$overseerRevision,
                c.overseerPlan=$overseerPlan,c.overseerPermission=$overseerPermission,c.overseerStanding=$overseerStanding,
                c.overseerCap=$overseerCap,c.overseerGrant=$overseerGrant
            """, new
        {
            session, id, action, sequence = item.Seq, target, revision, overseerKey = overseer?.Key, overseerRevision = overseer?.Revision,
            overseerPlan = plan?.Plan, overseerPermission = plan?.Permission.ToString("D"), overseerStanding = plan?.Standing,
            // A standing permission's cap and, under the owner's workspace permission, its recorded grant (7 December).
            overseerCap = plan is { Standing: true } ? (long?)plan.Cap : null, overseerGrant = plan?.Grant
        });
    }

    private async Task ProjectSessionCommandObservationAsync(IAsyncQueryRunner tx, SceneEvent item)
    {
        var command = item.Payload.GetProperty("Command");
        var session = item.Session!;
        var id = Text(command, "id");
        var fact = Text(command, "fact");
        var matches = await Rows(tx, """
            MATCH (s:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {id:$id})
            RETURN c.action AS action,c.target AS target,c.echoOrdinal AS echoOrdinal,c.control AS control,
                   c.dispatchSkipped AS dispatchSkipped,s.commandNativeSession AS nativeSession,c.revision AS revision,
                   c.overseerKey AS overseerKey,c.result AS result,c.overseerPacket AS overseerPacket,c.processEnded AS processEnded
            """, new { session, id });
        if (matches.Count != 1)
            throw Error(MindStoreError.NotFound, "The command does not belong to this owned session.");
        var commandState = matches.Single();
        var action = commandState["action"].As<string>();
        // Once its process has ended, a command takes no further fact: no process is left to report one.
        if (commandState["processEnded"] is not null)
            throw Error(MindStoreError.Conflict, "The command's process ended with no result recorded; it takes no further fact.");
        if (fact == SessionCommandEvent.ProcessEnded)
        {
            // Only a command with no concluding fact: a follow-up with no result and no skip, an interrupt with no reply and no skip.
            var open = commandState["dispatchSkipped"] is null && (action == SessionCommandEvent.FollowUp
                ? commandState["result"] is null : commandState["control"] is null);
            if (!open) throw Error(MindStoreError.Conflict, "The command already has its concluding fact.");
            var reason = item.Payload.TryGetProperty("Ended", out var ended) ? Text(ended, "reason") : null;
            await Run(tx, """
                MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {id:$id})
                SET c.processEnded=true,c.processEndReason=$reason
                """, new { session, id, reason });
            return;
        }
        if (fact == SessionCommandEvent.DispatchSkipped)
        {
            var skippedOverseer = action == SessionCommandEvent.FollowUp && commandState["overseerKey"] is not null &&
                commandState["echoOrdinal"] is null && commandState["result"] is null && commandState["overseerPacket"] is null;
            if (!skippedOverseer && (action != SessionCommandEvent.Interrupt || commandState["control"] is not null))
                throw Error(MindStoreError.Conflict, "Only an unwritten Overseer request or an unresolved interrupt can be skipped.");
            if (!skippedOverseer && commandState["target"].As<string?>() is { } target && (await Rows(tx, """
                MATCH (:Session {id:$session})-[:HAS_COMMAND]->(turn:SessionCommand {id:$target})
                WHERE turn.result IS NOT NULL
                RETURN turn.id AS id
                """, new { session, target })).Count != 1)
                throw Error(MindStoreError.Conflict, "The targeted follow-up has no recorded result.");
            await Run(tx, """
                MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {id:$id})
                SET c.dispatchSkipped=true
                """, new { session, id });
            return;
        }
        if (commandState["dispatchSkipped"] is not null)
            throw Error(MindStoreError.Conflict, "A skipped interrupt cannot have a native response.");
        var native = item.Payload.GetProperty("Native");
        var nativeSession = Text(native, "session");
        var ordinal = native.GetProperty("ordinal").GetInt64();
        if (commandState["nativeSession"].As<string?>() is { } bound && bound != nativeSession)
            throw Error(MindStoreError.Conflict, "The native session does not match its earlier command observations.");
        if ((await Rows(tx, """
            MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand)
            WHERE c.echoOrdinal=$ordinal OR c.controlOrdinal=$ordinal OR c.resultOrdinal=$ordinal
            RETURN c.id AS id
            """, new { session, ordinal })).Count != 0)
            throw Error(MindStoreError.Conflict, "The native frame already identifies a command observation.");

        var update = fact switch
        {
            SessionCommandEvent.InputEcho when action == SessionCommandEvent.FollowUp
                => "SET c.echoOrdinal=$ordinal",
            SessionCommandEvent.ControlAccepted or SessionCommandEvent.ControlRejected when action == SessionCommandEvent.Interrupt
                => "SET c.controlOrdinal=$ordinal,c.control=$fact",
            SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed when action == SessionCommandEvent.FollowUp &&
                commandState["echoOrdinal"] is not null && commandState["echoOrdinal"].As<long>() < ordinal
                => "SET c.resultOrdinal=$ordinal,c.result=$fact",
            _ => throw Error(MindStoreError.Conflict, "The observation does not match its command or prior native evidence.")
        };
        await Run(tx, """
            MATCH (s:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand {id:$id})
            SET s.commandNativeSession=$nativeSession
            """ + Environment.NewLine + update, new { session, id, nativeSession, ordinal, fact });
        if (fact == SessionCommandEvent.InputEcho && commandState["revision"].As<string?>() is { } revision)
        {
            var packet = SessionCommandEvent.RulePacket(command.GetProperty("id").GetGuid());
            await RequireDeliveryInputsAsync(tx, packet, [revision], alreadyAdmitted: true);
            await CreateDeliveryAsync(tx, session, packet, "sent by you", item.At, [revision], item.Seq);
        }
    }
}
