using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

/// <summary>
/// A session started on an owned task that already exists (see docs/contract-decisions-continue-task.md). The task's brief
/// stays as it was written; the person's instruction for this one session is kept beside it, for the session it names.
/// </summary>
public sealed partial class RelateMindStore
{
    private const string OwnedTaskPrefix = "task:";
    private const string OwnedSessionPrefix = "session:";
    private const string OwnedSessionOwnerPrefix = "workspace-task:";

    /// <summary>The identity in an owned id ("task:…" or "session:…"): a canonical lowercase UUID without hyphens, or null.</summary>
    private static string? OwnedIdentity(string id, string prefix) =>
        id.StartsWith(prefix, StringComparison.Ordinal) && id.Length == prefix.Length + 32 &&
        Guid.TryParseExact(id.AsSpan(prefix.Length), "N", out var parsed) && parsed.ToString("N") == id[prefix.Length..]
            ? id[prefix.Length..] : null;

    /// <summary>What follows the prefix, or null when the id does not start with it.</summary>
    private static string? After(string id, string prefix) => id.StartsWith(prefix, StringComparison.Ordinal) ? id[prefix.Length..] : null;

    private async Task ProjectTaskContinuationAsync(IAsyncQueryRunner tx, SceneEvent item)
    {
        var task = Text(item.Payload.GetProperty("Task"), "id");
        var session = Text(item.Payload.GetProperty("Session"), "id");
        var taskIdentity = OwnedIdentity(task, OwnedTaskPrefix);
        var sessionIdentity = OwnedIdentity(session, OwnedSessionPrefix);
        if (item.SourceId != TaskContinuationEvent.Identity(options.Workspace, session) || taskIdentity is null ||
            sessionIdentity is null || sessionIdentity == taskIdentity)
            throw Error(MindStoreError.InvalidInput, "A continuing session needs its own owned session identity.");
        var targets = await Rows(tx, """
            MATCH (:Workspace {id:$workspace})-[:HAS_TASK]->(t:Task {id:$task}),
                  (:SceneEvent {workspace:$workspace,sourceId:$creation,projection:'applied',owner:$owner})
            RETURN t.finished AS finished,t.archived AS archived
            """, new { workspace = options.Workspace, task, creation = TaskCreationEvent.Identity(options.Workspace, task), owner = TaskCreationEvent.Owner });
        if (targets.Count != 1)
            throw Error(MindStoreError.NotFound, "An owned user task is required.");
        if (targets[0]["finished"] is not null)
            throw Error(MindStoreError.Conflict, "The task has a recorded outcome.");
        if (targets[0]["archived"] is true)
            throw Error(MindStoreError.Conflict, "Restore the task before attaching another session.");
        await Absent(tx, "MATCH (s:Session {id:$id}) RETURN s", session);
        await Absent(tx, "MATCH (c:TaskContinuation {session:$id}) RETURN c", session);
        await Run(tx, """
            MATCH (t:Task {id:$task})
            CREATE (t)-[:HAS_CONTINUATION]->(:TaskContinuation {session:$session,instruction:$instruction,requested:datetime($at),sequence:$sequence})
            """, new { task, session, instruction = Text(item.Payload, "instruction"), at = item.At.ToString("O"), sequence = item.Seq });
    }

    /// <summary>
    /// A session that starts on a task: when a continuation requested it, the task must be the one it continues. An owned
    /// process of the host (live, not a replay) may start only its task's first session or a session a continuation requested.
    /// </summary>
    private async Task RequireRequestedSessionAsync(IAsyncQueryRunner tx, string session, string task, EventContext context)
    {
        var requested = await Rows(tx, "MATCH (t:Task)-[:HAS_CONTINUATION]->(:TaskContinuation {session:$session}) RETURN t.id AS task", new { session });
        if (requested.Count > 1) throw Error(MindStoreError.DataIntegrityError, "The session was requested more than once.");
        if (requested.Count == 1 && requested[0]["task"].As<string>() != task)
            throw Error(MindStoreError.Conflict, "The session was requested for another task.");
        if (requested.Count == 0 && !options.Replay && context.SourceOwner.StartsWith(OwnedSessionOwnerPrefix, StringComparison.Ordinal) &&
            After(session, OwnedSessionPrefix) != After(task, OwnedTaskPrefix))
            throw Error(MindStoreError.NotFound, "A session that continues a task requires its recorded request.");
    }
}
