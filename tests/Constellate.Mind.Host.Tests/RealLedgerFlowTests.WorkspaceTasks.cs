using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    [Fact]
    public async Task OwnedTaskSessionKeepsItsToolCallsAsRawFramesAndCannotGiveItselfARuleThroughThem()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var bootstrap = new WorkspaceBootstrap("Tool call test", [new(TaskId, "Existing task")], [new(HarnessId.ClaudeCode, "Claude Code")]);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/task-tools")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct);
        await using var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-tools-token", "controlled-tools-observer", "other-source-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct);
        var brief = host.WorkspaceTasks.Capture("Read the importer");
        using var scope = await host.OpenTaskSessionAsync(brief, ct);
        await scope.RecordAsync(new(0, "tools-start", DateTimeOffset.UtcNow, Workspace, scope.SessionId, HarnessId.ClaudeCode, SceneKind.SessionStarted,
            Observed.Observed, JsonSerializer.SerializeToElement(new { Task = new { id = brief.TaskId } })), ct);
        SceneEvent Frame(SceneKind kind, long ordinal, string type)
        {
            var at = DateTimeOffset.UtcNow;
            return new(0, SceneEventValidation.CliFrameSourceId("standard-cli-tools", ordinal, kind, 0), at, Workspace, scope.SessionId,
                HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(new
                {
                    Cli = new
                    {
                        protocol = "claude-code-stream-json-v1", run = "standard-cli-tools", ordinal, receivedAt = at,
                        frameDigest = "sha256:" + new string('c', 64), frameBytes = 64, type, blockIndex = 0, toolCallId = "toolu_1", toolName = "Read"
                    }
                }));
        }
        // A call and its return are kept as the raw native frames they are: they never project.
        Assert.Equal(ProjectionDisposition.RawOnly, (await scope.RecordAsync(Frame(SceneKind.ToolCalled, 1, "assistant"), ct)).Metadata.Projection);
        Assert.Equal(ProjectionDisposition.RawOnly, (await scope.RecordAsync(Frame(SceneKind.ToolReturned, 2, "user"), ct)).Metadata.Projection);
        // A session cannot record a delivery to itself through its own observations: only the host's read_decision gives a rule.
        var forged = new SceneEvent(0, "tools-forged-delivery", DateTimeOffset.UtcNow, Workspace, scope.SessionId, HarnessId.ClaudeCode,
            SceneKind.ToolReturned, Observed.Observed, JsonSerializer.SerializeToElement(new
            {
                tool = "read_decision", key = "import.checkpoint", Packet = new { id = "forged-packet" }, Revision = new { id = "forged-revision" },
                basis = "tool returned"
            }));
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() => scope.RecordAsync(forged, ct))).Error);
        Assert.DoesNotContain(await AllEventsAsync(store, ct), row => row.Event.SourceId == forged.SourceId);
    }

    [Fact]
    public async Task OwnedTaskArchiveTogglesWithoutDroppingItsOutcomeOrEvidence()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var path = repository.PathFor(".relate/task-archive");
        var bootstrap = new WorkspaceBootstrap("Archive test", [new(TaskId, "Existing task")],
            [new(HarnessId.ClaudeCode, "Claude Code")]);
        IReadOnlyList<RecordedEvent> original;
        string task;
        string session;
        string restoreSource;
        const string outcome = "  Outcome recorded before archive.  ";

        await using (var process = await RelateProcess.StartAsync(new(binary, path), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        await using (var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-archive-token", "controlled-archive-observer", "other-source-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct))
        {
            var tasks = host.WorkspaceTasks;
            var brief = tasks.Capture("Archive the outcome");
            task = brief.TaskId;
            using var scope = await host.OpenTaskSessionAsync(brief, ct);
            session = scope.SessionId;
            await scope.RecordAsync(Observation("archive-start", SceneKind.SessionStarted, new { Task = new { id = task } }), ct);
            await Assert.ThrowsAsync<MindStoreException>(() => tasks.SaveLifecycleAsync(tasks.CaptureArchive(task, true, null), ct));
            await tasks.SaveLifecycleAsync(tasks.CaptureFinish(task, outcome, [new(TaskLifecycleEvent.SessionEvidence, session)]), ct);
            await Assert.ThrowsAsync<MindStoreException>(() => tasks.SaveLifecycleAsync(tasks.CaptureArchive(task, true, null), ct));
            await scope.RecordAsync(Observation("archive-exit", SceneKind.SessionEnded, new { origin = "owned-cli-exit", exitCode = 0 }), ct);

            var attempt = tasks.CaptureArchive(task, true, null);
            using var client = new HttpClient { BaseAddress = host.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", scope.Token);
            using (var forged = await client.PostAsJsonAsync("events", attempt.Event, SceneEventJson.Options, ct))
                Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
            var archived = await tasks.SaveLifecycleAsync(attempt, ct);
            Assert.Equal(archived.Receipt, (await tasks.SaveLifecycleAsync(attempt, ct)).Receipt);
            await RequireArchiveState(process.Driver, true, archived.Event.SourceId);
            var late = new SceneEvent(0, "archive-delayed-start", DateTimeOffset.UtcNow, Workspace, "session:after-restore",
                HarnessId.ClaudeCode, SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { Task = new { id = task } }));
            var lateScope = new EventContext(Workspace, late.Session, late.Harness, "controlled-late-session", Observed.Observed, EventCapabilities.Lifecycle);
            Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() =>
                store.RecordAsync(late, lateScope, ct))).Error);
            await Assert.ThrowsAsync<MindStoreException>(() => tasks.SaveLifecycleAsync(tasks.CaptureArchive(task, false, null), ct));
            var restored = await tasks.SaveLifecycleAsync(tasks.CaptureArchive(task, false, archived.Event.SourceId), ct);
            restoreSource = restored.Event.SourceId;
            await RequireArchiveState(process.Driver, false, restoreSource);
            await Assert.ThrowsAsync<MindStoreException>(() =>
                tasks.SaveLifecycleAsync(tasks.CaptureArchive(task, true, archived.Event.SourceId), ct));
            Assert.Equal(ProjectionDisposition.Applied, (await store.RecordAsync(late, lateScope, ct)).Metadata.Projection);
            original = await AllEventsAsync(store, ct);

            SceneEvent Observation(string id, SceneKind kind, object payload) =>
                new(0, id, DateTimeOffset.UtcNow, Workspace, session, HarnessId.ClaudeCode, kind, Observed.Observed,
                    JsonSerializer.SerializeToElement(payload));
        }
        Assert.Equal(new[] { true, false }, original.Where(item => item.Event.Kind == SceneKind.TaskArchiveChanged)
            .Select(item => item.Event.Payload.GetProperty("archived").GetBoolean()));

        await using (var process = await RelateProcess.StartAsync(new(binary, path), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        {
            Assert.Equal(original.Select(item => item.Receipt), (await AllEventsAsync(store, ct)).Select(item => item.Receipt));
            await RequireArchiveState(process.Driver, false, restoreSource);
        }
        await using (var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/archive-replay")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct))
        {
            var restored = await RecordingReplay.LoadRecordedAsync(store, Workspace, original, ct);
            Assert.Equal(original.Select(item => item.Receipt), restored.Select(item => item.Receipt));
            await RequireArchiveState(process.Driver, false, restoreSource);
        }

        async Task RequireArchiveState(IDriver driver, bool expected, string source)
        {
            var (rows, _, _) = await driver.ExecutableQuery("""
                MATCH (t:Task {id:$task})-[:COMPLETION_EVIDENCE]->(s:Session {id:$session})
                RETURN t.archived AS archived,t.archiveSource AS source,t.outcome AS outcome,s.ended AS ended
                """).WithParameters(new { task, session }).ExecuteAsync(ct);
            var row = Assert.Single(rows);
            Assert.Equal(expected, row["archived"].As<bool>());
            Assert.Equal(source, row["source"].As<string>());
            Assert.Equal(outcome, row["outcome"].As<string>());
            Assert.NotNull(row["ended"]);
        }
    }

    [Fact]
    public async Task OwnedTaskFinishAndEndRequestPersistWithBoundEvidenceAndIndependentExit()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var storePath = repository.PathFor(".relate/task-lifecycle");
        var bootstrap = new WorkspaceBootstrap("Task lifecycle test", [new(TaskId, "Existing task")],
            [new(HarnessId.ClaudeCode, "Claude Code")]);
        const string outcome = "  Résultat vérifié 🔎\r\nKeep the exact outcome.  ";
        IReadOnlyList<RecordedEvent> events;
        string task;
        string session;

        await using (var process = await RelateProcess.StartAsync(new(binary, storePath), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        await using (var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-lifecycle-token", "controlled-observer", "other-source-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct))
        {
            var tasks = host.WorkspaceTasks;
            var captured = tasks.Capture("Verify a file");
            task = captured.TaskId;
            using var scope = await host.OpenTaskSessionAsync(captured, ct);
            session = scope.SessionId;
            await scope.RecordAsync(Event("lifecycle-start", session, SceneKind.SessionStarted, new { Task = new { id = task } }), ct);
            var context = new EventContext(Workspace, session, HarnessId.ClaudeCode, "controlled-files", Observed.Observed, EventCapabilities.Files);
            var foreign = tasks.Capture("Separate task");
            using var foreignScope = await host.OpenTaskSessionAsync(foreign, ct);
            await foreignScope.RecordAsync(Event("foreign-start", foreignScope.SessionId, SceneKind.SessionStarted,
                new { Task = new { id = foreign.TaskId } }), ct);
            await store.RecordAsync(Event("lifecycle-file", session, SceneKind.FileWritten,
                new { Artifact = new { id = "task-file", path = "proof.txt", digest = "sha256:" + new string('a', 64) } }), context, ct);
            var measured = DateTimeOffset.UtcNow;
            var check = Event("lifecycle-check", null, SceneKind.CheckRecorded,
                new { Check = new { id = "task-check", passed = true, at = measured }, Artifact = new { id = "task-file" } }) with { At = measured };
            await store.RecordAsync(check, new(Workspace, null, HarnessId.ClaudeCode, "controlled-checks",
                Observed.Observed, EventCapabilities.Checks), ct);

            await Assert.ThrowsAsync<MindStoreException>(() =>
                tasks.SaveLifecycleAsync(tasks.CaptureEndRequest(task, foreignScope.SessionId), ct));
            var request = tasks.CaptureEndRequest(task, session);
            using var client = new HttpClient { BaseAddress = host.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", scope.Token);
            using (var forged = await client.PostAsJsonAsync("events", request.Event, SceneEventJson.Options, ct))
                Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
            var requested = await tasks.SaveLifecycleAsync(request, ct);
            Assert.Equal(requested.Receipt, (await tasks.SaveLifecycleAsync(request, ct)).Receipt);
            var (pending, _, _) = await process.Driver.ExecutableQuery(
                "MATCH (s:Session {id:$session}) RETURN s.endRequested AS requested,s.ended AS ended")
                .WithParameters(new { session }).ExecuteAsync(ct);
            Assert.NotNull(Assert.Single(pending)["requested"]);
            Assert.Null(pending[0]["ended"]);

            await scope.RecordAsync(Event("lifecycle-exit", session, SceneKind.SessionEnded, new { origin = "owned-cli-exit", exitCode = 1 }), ct);
            await Assert.ThrowsAsync<MindStoreException>(() => tasks.SaveLifecycleAsync(tasks.CaptureEndRequest(task, session), ct));
            await Assert.ThrowsAsync<MindStoreException>(() => tasks.SaveLifecycleAsync(tasks.CaptureFinish(TaskId, outcome, []), ct));
            await Assert.ThrowsAsync<MindStoreException>(() => tasks.SaveLifecycleAsync(tasks.CaptureFinish(task, outcome,
                [new(TaskLifecycleEvent.SessionEvidence, session), new(TaskLifecycleEvent.SessionEvidence, foreignScope.SessionId)]), ct));
            Assert.DoesNotContain(await AllEventsAsync(store, ct), row => row.Event.Kind == SceneKind.TaskFinished);
            var finish = tasks.CaptureFinish(task, outcome,
                [new(TaskLifecycleEvent.SessionEvidence, session), new(TaskLifecycleEvent.FileEvidence, "task-file"),
                    new(TaskLifecycleEvent.CheckEvidence, "task-check")]);
            using (var forged = await client.PostAsJsonAsync("events", finish.Event, SceneEventJson.Options, ct))
                Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
            var finished = await tasks.SaveLifecycleAsync(finish, ct);
            Assert.Equal(finished.Receipt, (await tasks.SaveLifecycleAsync(finish, ct)).Receipt);
            Assert.Equal(outcome, finished.Event.Payload.GetProperty("outcome").GetString());
            Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() =>
                tasks.SaveLifecycleAsync(tasks.CaptureFinish(task, "Replacement outcome", []), ct))).Error);
            events = await AllEventsAsync(store, ct);
            await RequireOutcome(process.Driver);
        }

        await using (var process = await RelateProcess.StartAsync(new(binary, storePath), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        {
            Assert.Equal(events.Select(row => row.Receipt), (await AllEventsAsync(store, ct)).Select(row => row.Receipt));
            await RequireOutcome(process.Driver);
        }

        await using (var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/task-lifecycle-replay")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct))
        {
            var restored = await RecordingReplay.LoadRecordedAsync(store, Workspace, events, ct);
            Assert.Equal(events.Select(row => row.Receipt), restored.Select(row => row.Receipt));
            await RequireOutcome(process.Driver);
        }

        SceneEvent Event(string id, string? identity, SceneKind kind, object payload) =>
            new(0, id, DateTimeOffset.UtcNow, Workspace, identity, HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));

        async Task RequireOutcome(IDriver driver)
        {
            var (rows, _, _) = await driver.ExecutableQuery("""
                MATCH (t:Task {id:$task})-[:COMPLETION_EVIDENCE]->(item)
                RETURN t.outcome AS outcome,item.id AS evidence
                """).WithParameters(new { task }).ExecuteAsync(ct);
            Assert.Equal(new[] { session, "task-check", "task-file" }.Order(StringComparer.Ordinal),
                rows.Select(row => row["evidence"].As<string>()).Order(StringComparer.Ordinal));
            Assert.All(rows, row => Assert.Equal(outcome, row["outcome"].As<string>()));
        }
    }

    [Fact]
    public async Task OwnedTaskBriefPersistsAndLinksTheObservedSessionAcrossReopenAndReplay()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var storePath = repository.PathFor(".relate/task-test");
        var bootstrap = new WorkspaceBootstrap("Task receipt test", [new(TaskId, "Retain the existing task")],
            [new(HarnessId.ClaudeCode, "Claude Code")]);
        string session;
        const string recorderToken = "controlled-task-recorder-token";
        const string brief = "  Preserve the résumé 🔎\r\nWrite the requested file.  ";
        WorkspaceTaskAttempt attempt;
        IReadOnlyList<RecordedEvent> events;

        await using (var process = await RelateProcess.StartAsync(new(binary, storePath), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        await using (var host = await MindHost.StartAsync(store, new(Workspace,
            [new(recorderToken, "controlled-recorder", "other-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct))
        {
            attempt = host.WorkspaceTasks.Capture(brief);
            Assert.Throws<MindStoreException>(() => host.WorkspaceTasks.Capture("\ud800"));
            Assert.Empty(await AllEventsAsync(store, ct));
            var wrongWorkspace = new WorkspaceTaskService(store, "other-workspace");
            Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() => wrongWorkspace.SaveAsync(attempt, ct))).Error);

            using var client = new HttpClient { BaseAddress = host.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", recorderToken);
            using var forged = new StringContent(SceneEventJson.Serialize(attempt.Event), Encoding.UTF8, "application/json");
            using var response = await client.PostAsync("events", forged, ct);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Empty(await AllEventsAsync(store, ct));

            var created = await host.WorkspaceTasks.SaveAsync(attempt, ct);
            Assert.Equal(brief, created.Event.Payload.GetProperty("Task").GetProperty("goal").GetString());
            Assert.Equal(created.Receipt, (await host.WorkspaceTasks.SaveAsync(attempt, ct)).Receipt);
            Assert.Single(await AllEventsAsync(store, ct));
            using var scope = await host.OpenTaskSessionAsync(attempt, ct);
            session = scope.SessionId;
            Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() => host.OpenTaskSessionAsync(attempt, ct))).Error);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", scope.Token);
            var started = new SceneEvent(0, "controlled-start", DateTimeOffset.UtcNow, Workspace, session,
                HarnessId.ClaudeCode, SceneKind.SessionStarted, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Task = new { id = attempt.TaskId } }));
            using (var forgedStart = await client.PostAsJsonAsync("events", started, SceneEventJson.Options, ct))
                Assert.Equal(HttpStatusCode.Forbidden, forgedStart.StatusCode);
            var established = await scope.RecordAsync(started, ct);
            Assert.Equal(ProjectionDisposition.Applied, established.Metadata.Projection);
            Assert.Empty(await PostAsync<PublicDecision[]>(client, "tools/list_decisions", new { task = attempt.TaskId }, ct));
            using (var crossTask = await client.PostAsJsonAsync("tools/list_decisions", new { task = TaskId }, ct))
                Assert.Equal(HttpStatusCode.Forbidden, crossTask.StatusCode);
            // Since W4 this scope may propose (RealLedgerFlowTests.ChatProposals); a tool outside its scope is still refused.
            using (var outside = await client.PostAsJsonAsync("tools/read_handover", new { task = attempt.TaskId }, ct))
                Assert.Equal(HttpStatusCode.Forbidden, outside.StatusCode);
            scope.Dispose();
            using (var revoked = await client.PostAsJsonAsync("tools/list_decisions", new { task = attempt.TaskId }, ct))
                Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
            events = await AllEventsAsync(store, ct);
            Assert.Equal(new[] { SceneKind.TaskCreated, SceneKind.SessionStarted }, events.Select(row => row.Event.Kind));
            Assert.Empty(await store.ListDecisionsAsync(null, ct));
            await RequireTaskLink(process.Driver, attempt.TaskId, session);
        }

        await using (var process = await RelateProcess.StartAsync(new(binary, storePath), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        {
            Assert.Equal(events.Select(row => row.Receipt), (await AllEventsAsync(store, ct)).Select(row => row.Receipt));
            await RequireTaskLink(process.Driver, attempt.TaskId, session);
        }

        await using (var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/task-replay")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct))
        {
            var restored = await RecordingReplay.LoadRecordedAsync(store, Workspace, events, ct);
            Assert.Equal(events.Select(row => row.Event.SourceId), restored.Select(row => row.Event.SourceId));
            Assert.All(restored, row => Assert.Equal(ProjectionDisposition.Applied, row.Metadata.Projection));
            await RequireTaskLink(process.Driver, attempt.TaskId, session);
        }

        static async Task RequireTaskLink(IDriver driver, string task, string session)
        {
            var (rows, _, _) = await driver.ExecutableQuery("""
                MATCH (w:Workspace {id:$workspace})-[:HAS_TASK]->(t:Task {id:$task})<-[:WORKS_ON]-(s:Session)
                RETURN t.goal AS goal, s.id AS session
                """).WithParameters(new { workspace = Workspace, task }).ExecuteAsync();
            var row = Assert.Single(rows);
            Assert.Equal(brief, row["goal"].As<string>());
            Assert.Equal(session, row["session"].As<string>());
        }
    }
}
