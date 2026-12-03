using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private async Task ProjectTaskLifecycleAsync(IAsyncQueryRunner tx, SceneEvent item)
    {
        var task = Text(item.Payload.GetProperty("Task"), "id");
        var at = item.At.ToString("O");
        var creation = TaskCreationEvent.Identity(options.Workspace, task);
        var targets = await Rows(tx, """
            MATCH (w:Workspace {id:$workspace})-[:HAS_TASK]->(t:Task {id:$task}),
                  (e:SceneEvent {workspace:$workspace,sourceId:$creation,projection:'applied',owner:$owner})
            RETURN t.finished AS finished,t.archived AS archived,t.archiveSource AS archiveSource
            """, new { workspace = options.Workspace, task, creation, owner = TaskCreationEvent.Owner });
        if (targets.Count != 1)
            throw Error(MindStoreError.NotFound, "An owned user task is required.");

        if (item.Kind == SceneKind.TaskArchiveChanged)
        {
            var target = targets[0];
            var archived = item.Payload.GetProperty("archived").GetBoolean();
            var previous = item.Payload.GetProperty("previous").GetString();
            if (target["finished"] is null)
                throw Error(MindStoreError.Conflict, "The task requires a recorded outcome before archiving.");
            if (target["archiveSource"].As<string?>() != previous ||
                (target["archived"] is not null && target["archived"].As<bool>()) == archived)
                throw Error(MindStoreError.Conflict, "The task archive state has changed.");
            if (archived && (await Rows(tx, """
                MATCH (t:Task {id:$task})<-[:WORKS_ON]-(s:Session)
                WHERE s.ended IS NULL RETURN s.id AS session
                """, new { task })).Count != 0)
                throw Error(MindStoreError.Conflict, "A linked session still has an unconfirmed exit.");
            await Run(tx, "MATCH (t:Task {id:$task}) SET t.archived=$archived,t.archiveSource=$source,t.archiveChanged=datetime($at)",
                new { task, archived, source = item.SourceId, at });
            return;
        }

        if (item.Kind == SceneKind.SessionEndRequested)
        {
            var session = Text(item.Payload.GetProperty("Session"), "id");
            var sessions = await Rows(tx, """
                MATCH (s:Session {id:$session})-[:WORKS_ON]->(:Task {id:$task})
                RETURN s.ended AS ended, s.endRequested AS requested
                """, new { session, task });
            if (sessions.Count != 1)
                throw Error(MindStoreError.NotFound, "The session does not belong to the task.");
            if (sessions[0]["ended"] is not null || sessions[0]["requested"] is not null)
                throw Error(MindStoreError.Conflict, "The session already ended or has a recorded end request.");
            await Run(tx, "MATCH (s:Session {id:$session}) SET s.endRequested=datetime($at)", new { session, at });
            return;
        }

        if (targets[0]["finished"] is not null)
            throw Error(MindStoreError.Conflict, "The task already has a recorded outcome.");
        foreach (var reference in item.Payload.GetProperty("Evidence").EnumerateArray())
        {
            var query = Text(reference, "kind") switch
            {
                TaskLifecycleEvent.SessionEvidence => """
                    MATCH (t:Task {id:$task})<-[:WORKS_ON]-(item:Session {id:$id})
                    CREATE (t)-[:COMPLETION_EVIDENCE]->(item) RETURN item.id AS id
                    """,
                TaskLifecycleEvent.FileEvidence => """
                    MATCH (t:Task {id:$task})<-[:WORKS_ON]-(:Session)-[:PRODUCED]->(item:Artifact {id:$id})
                    CREATE (t)-[:COMPLETION_EVIDENCE]->(item) RETURN item.id AS id
                    """,
                TaskLifecycleEvent.CheckEvidence => """
                    MATCH (t:Task {id:$task})<-[:WORKS_ON]-(:Session)-[:PRODUCED]->(:Artifact)<-[:CHECKED_AGAINST]-(item:Check {id:$id})
                    CREATE (t)-[:COMPLETION_EVIDENCE]->(item) RETURN item.id AS id
                    """,
                _ => throw Error(MindStoreError.InvalidInput, "Unknown task evidence kind.")
            };
            var bound = await Rows(tx, query, new { task, id = Text(reference, "id") });
            if (bound.Count != 1)
                throw Error(MindStoreError.NotFound, "Completion evidence does not belong to the task.");
        }
        await Run(tx, "MATCH (t:Task {id:$task}) SET t.finished=datetime($at),t.outcome=$outcome",
            new { task, at, outcome = Text(item.Payload, "outcome") });
    }
}
