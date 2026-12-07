using System.Net;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    /// <summary>
    /// A session that continues an open task (the live walkthrough of 7 December, finding 6), through the real host and store.
    /// The person's instruction for it is recorded beside the task's brief, which stays; it is a new session on the same task,
    /// given the item kept for that task, and the store takes its messages as it does a task's first session's. A new task's
    /// session is not given the item. An unrequested session cannot start on the task and a finished task is not continued.
    /// The reopened store and a replay of its recording hold the same.
    /// </summary>
    [Fact]
    public async Task ASessionThatContinuesATaskKeepsItsOwnInstructionBesideTheBriefAndIsGivenTheTasksItems()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var path = repository.PathFor(".relate/continue-task");
        var bootstrap = new WorkspaceBootstrap("Continue a task", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        const string brief = "Build the cooking page.\nFor this task only: keep the recipes in one JSON file.";
        const string instruction = "  Take the steps in PLAN.md 🔎\r\nKeep the exact line.  ";
        IReadOnlyList<RecordedEvent> original;
        string task, first, second;

        await using (var process = await RelateProcess.StartAsync(new(binary, path), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        await using (var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-continue-observer", "controlled-continue", "other-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct))
        {
            var tasks = host.WorkspaceTasks;
            var created = tasks.Capture(brief);
            task = created.TaskId;
            // A task's first session has the task's own identity, as every owned session had before.
            Assert.Equal(("session:" + task["task:".Length..], false), (created.SessionId, created.Continues));
            using (var one = await host.OpenTaskSessionAsync(created, ct))
            {
                first = one.SessionId;
                await one.RecordAsync(LadderStarted(first, task), ct);
                using var client = Bearer(host.Address, one.Token);
                var proposed = await PostAsync<Revision>(client, "tools/propose_revision",
                    new { key = TaskKey, text = TaskWords, evidence = Array.Empty<object>(), kind = "practice", scope = "task" }, ct);
                await host.Composer.ApproveAsync(proposed.Id, "continue-task-words", TaskWords, DateTimeOffset.UtcNow, ct);
            }

            // The continuation names the task and a session of its own; what the session is told is the instruction, exactly.
            var continued = tasks.CaptureContinuation(task, instruction);
            Assert.Equal((task, instruction, true), (continued.TaskId, continued.Brief, continued.Continues));
            Assert.NotEqual(first, continued.SessionId);
            // An owned credential for a session no continuation requested cannot start that session on the task.
            using (var unrequested = host.ReopenTaskSession(task, "session:" + Guid.NewGuid().ToString("N")))
                await LadderRefuses(() => unrequested.RecordAsync(LadderStarted(unrequested.SessionId, task), ct), MindStoreError.NotFound);
            using (var two = await host.OpenTaskSessionAsync(continued, ct))
            {
                second = two.SessionId;
                Assert.Equal((continued.SessionId, "workspace-task:" + second["session:".Length..]), (second, two.GrantId));
                // Saved once: a retry returns the original receipt, and the same session is not requested twice.
                var retried = await tasks.SaveAsync(continued, ct);
                Assert.Equal(TaskContinuationEvent.Identity(Workspace, second), retried.Event.SourceId);
                await two.RecordAsync(LadderStarted(second, task), ct);
                using var client = Bearer(host.Address, two.Token);
                var packet = await PostAsync<Packet>(client, "tools/read_decision", new { key = TaskKey }, ct);
                Assert.Equal((TaskWords, DecisionScope.Task), (packet.Includes[0].Text, packet.Includes[0].Scope));
                Assert.Contains(await PostAsync<PublicDecision[]>(client, "tools/list_decisions", new { task }, ct), item => item.Key == TaskKey);
                // The store takes a message for it, as for a task's first session; not for a session of the task it did not request.
                await tasks.SaveSessionCommandAsync(tasks.CaptureFollowUp(task, second, "Next step."), ct);
                await LadderRefuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureFollowUp(task, "session:" + Guid.NewGuid().ToString("N"), "Next step."), ct),
                    MindStoreError.NotFound);
            }

            // A new task's session is not given the item kept for the other task.
            var fresh = tasks.Capture("Write the shopping list page.");
            using (var three = await host.OpenTaskSessionAsync(fresh, ct))
            {
                await three.RecordAsync(LadderStarted(three.SessionId, fresh.TaskId), ct);
                using var client = Bearer(host.Address, three.Token);
                await LadderStatus(client, "tools/read_decision", new { key = TaskKey }, HttpStatusCode.NotFound, ct);
                await three.RecordAsync(new(0, $"task-run:{three.SessionId}:{SceneKind.SessionEnded}", DateTimeOffset.UtcNow, Workspace, three.SessionId,
                    HarnessId.ClaudeCode, SceneKind.SessionEnded, Observed.Observed,
                    System.Text.Json.JsonSerializer.SerializeToElement(new { origin = "owned-cli-exit", exitCode = 0 })), ct);
            }
            // A task with an outcome is not continued, nor is an archived one or one that was never created.
            await tasks.SaveLifecycleAsync(tasks.CaptureFinish(fresh.TaskId, "Done.", []), ct);
            await LadderRefuses(() => tasks.SaveAsync(tasks.CaptureContinuation(fresh.TaskId, "More."), ct), MindStoreError.Conflict);
            var archived = await tasks.SaveLifecycleAsync(tasks.CaptureArchive(fresh.TaskId, true, null), ct);
            await LadderRefuses(() => tasks.SaveAsync(tasks.CaptureContinuation(fresh.TaskId, "More."), ct), MindStoreError.Conflict);
            await LadderRefuses(() => tasks.SaveAsync(tasks.CaptureContinuation("task:" + Guid.NewGuid().ToString("N"), "More."), ct), MindStoreError.NotFound);
            Assert.Throws<MindStoreException>(() => tasks.CaptureContinuation(task, " \r\n "));
            Assert.Throws<MindStoreException>(() => tasks.CaptureContinuation("checkpoint-task", "More."));
            Assert.NotNull(archived);

            original = await AllEventsAsync(store, ct);
            Assert.Single(original, item => item.Event.Kind == SceneKind.TaskContinued);
            await RequireContinuation(process.Driver);
        }

        // Opened again: the same receipts and the same graph.
        await using (var process = await RelateProcess.StartAsync(new(binary, path), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        {
            Assert.Equal(original.Select(item => item.Receipt), (await AllEventsAsync(store, ct)).Select(item => item.Receipt));
            await RequireContinuation(process.Driver);
        }
        // A replay of the recording restores it, with its applied dispositions.
        await using (var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/continue-task-replay")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct))
        {
            var restored = await RecordingReplay.LoadRecordedAsync(store, Workspace, original, ct);
            Assert.Equal(original.Select(item => item.Receipt), restored.Select(item => item.Receipt));
            Assert.Equal(original.Select(item => item.Metadata.Projection), restored.Select(item => item.Metadata.Projection));
            await RequireContinuation(process.Driver);
        }

        async Task RequireContinuation(IDriver driver)
        {
            var (rows, _, _) = await driver.ExecutableQuery("""
                MATCH (t:Task {id:$task})-[:HAS_CONTINUATION]->(c:TaskContinuation)
                MATCH (s:Session {id:c.session})-[:WORKS_ON]->(t)
                RETURN t.goal AS goal,c.session AS session,c.instruction AS instruction
                """).WithParameters(new { task }).ExecuteAsync(ct);
            var row = Assert.Single(rows);
            Assert.Equal((brief, second, instruction), (row["goal"].As<string>(), row["session"].As<string>(), row["instruction"].As<string>()));
            var (sessions, _, _) = await driver.ExecutableQuery("MATCH (s:Session)-[:WORKS_ON]->(:Task {id:$task}) RETURN s.id AS id ORDER BY s.started")
                .WithParameters(new { task }).ExecuteAsync(ct);
            Assert.Equal(new[] { first, second }, sessions.Select(item => item["id"].As<string>()));
        }
    }
}
