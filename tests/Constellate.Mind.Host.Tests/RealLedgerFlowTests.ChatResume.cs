using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    [Fact]
    public async Task AnOwnedTaskSessionIsReopenedOnItsOwnLedgerSessionWithAFreshCredentialAndRecordsNothingByItself()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var path = repository.PathFor(".relate/task-reopen");
        var bootstrap = new WorkspaceBootstrap("Reopen test", [new(TaskId, "Existing task")], [new(HarnessId.ClaudeCode, "Claude Code")]);

        await using var process = await RelateProcess.StartAsync(new(binary, path), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct);
        await using var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-reopen-token", "controlled-reopen-observer", "other-source-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct);
        var brief = host.WorkspaceTasks.Capture("Continue this chat later");
        string session;
        string firstToken;
        using (var first = await host.OpenTaskSessionAsync(brief, ct))
        {
            session = first.SessionId;
            firstToken = first.Token;
            await first.RecordAsync(Lifecycle("task-run:" + session + ":" + SceneKind.SessionStarted, SceneKind.SessionStarted, new { Task = new { id = brief.TaskId } }), ct);
        }
        var before = await AllEventsAsync(store, ct);

        // Only an owned task identity and an owned session identity name a session to reopen.
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() => host.ReopenTaskSession(TaskId, session)).Error);
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() => host.ReopenTaskSession("task:not-an-owned-id", session)).Error);
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() => host.ReopenTaskSession(brief.TaskId, "session:not-an-owned-id")).Error);

        using var again = host.ReopenTaskSession(brief.TaskId, session);
        // The same ledger session and the same owner, with a new secret. Reopening wrote nothing.
        Assert.Equal((session, "workspace-task:" + brief.TaskId["task:".Length..]), (again.SessionId, again.GrantId));
        Assert.NotEqual(firstToken, again.Token);
        Assert.Equal(before.Select(item => item.Receipt), (await AllEventsAsync(store, ct)).Select(item => item.Receipt));
        Assert.Equal(MindStoreError.Conflict, Assert.Throws<MindStoreException>(() => host.ReopenTaskSession(brief.TaskId, session)).Error);

        using var client = new HttpClient { BaseAddress = host.Address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", firstToken);
        using (var stale = await client.PostAsJsonAsync("tools/list_decisions", new { task = brief.TaskId }, ct))
            Assert.Equal(HttpStatusCode.Unauthorized, stale.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", again.Token);
        using (var current = await client.PostAsJsonAsync("tools/list_decisions", new { task = brief.TaskId }, ct))
            Assert.Equal(HttpStatusCode.OK, current.StatusCode);

        // The ledger keeps one session: a second start is refused, and a follow-up is taken on the original one.
        var second = await Assert.ThrowsAsync<MindStoreException>(() =>
            again.RecordAsync(Lifecycle("task-run:" + session + ":second-start", SceneKind.SessionStarted, new { Task = new { id = brief.TaskId } }), ct));
        Assert.Equal(MindStoreError.Conflict, second.Error);
        var command = host.WorkspaceTasks.CaptureFollowUp(brief.TaskId, session, "After the restart.");
        Assert.Equal(ProjectionDisposition.Applied, (await host.WorkspaceTasks.SaveSessionCommandAsync(command, ct)).Metadata.Projection);
        await again.RecordAsync(Lifecycle("task-run:" + session + ":" + SceneKind.SessionEnded, SceneKind.SessionEnded, new { origin = "owned-cli-exit", exitCode = 0 }), ct);
        var events = await AllEventsAsync(store, ct);
        Assert.Single(events, item => item.Event.Kind == SceneKind.SessionStarted && item.Event.Session == session);
        Assert.Equal(before.Count + 2, events.Count);

        SceneEvent Lifecycle(string id, SceneKind kind, object payload) => new(0, id, DateTimeOffset.UtcNow, Workspace, session,
            HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
    }
}
