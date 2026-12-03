using System.Net;
using System.Net.Http.Headers;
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
        const string session = "controlled-original-claude";
        const string recorderToken = "controlled-task-recorder-token";
        const string brief = "  Preserve the résumé 🔎\r\nWrite the requested file.  ";
        WorkspaceTaskAttempt attempt;
        IReadOnlyList<RecordedEvent> events;

        await using (var process = await RelateProcess.StartAsync(new(binary, storePath), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        await using (var host = await MindHost.StartAsync(store, new(Workspace,
            [new(recorderToken, "controlled-recorder", session, HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct))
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
            var started = new SceneEvent(0, "controlled-start", DateTimeOffset.UtcNow, Workspace, session,
                HarnessId.ClaudeCode, SceneKind.SessionStarted, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Task = new { id = attempt.TaskId } }));
            var established = await PostAsync<RecordedEvent>(client, "events", started, ct);
            Assert.Equal(ProjectionDisposition.Applied, established.Metadata.Projection);
            events = await AllEventsAsync(store, ct);
            Assert.Equal(new[] { SceneKind.TaskCreated, SceneKind.SessionStarted }, events.Select(row => row.Event.Kind));
            Assert.Empty(await store.ListDecisionsAsync(null, ct));
            await RequireTaskLink(process.Driver, attempt.TaskId);
        }

        await using (var process = await RelateProcess.StartAsync(new(binary, storePath), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        {
            Assert.Equal(events.Select(row => row.Receipt), (await AllEventsAsync(store, ct)).Select(row => row.Receipt));
            await RequireTaskLink(process.Driver, attempt.TaskId);
        }

        await using (var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/task-replay")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct))
        {
            var restored = await RecordingReplay.LoadRecordedAsync(store, Workspace, events, ct);
            Assert.Equal(events.Select(row => row.Event.SourceId), restored.Select(row => row.Event.SourceId));
            Assert.All(restored, row => Assert.Equal(ProjectionDisposition.Applied, row.Metadata.Projection));
            await RequireTaskLink(process.Driver, attempt.TaskId);
        }

        static async Task RequireTaskLink(IDriver driver, string task)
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
