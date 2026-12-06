using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using ModelContextProtocol.Client;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    private const string PracticeKey = "testing.style";
    private const string PracticeSaid = "I like DRY, KISS and SRP, with unit tests for each part and an integration test for the whole.";
    private const string ProjectSaid = "This project is to be built with Relate.";

    /// <summary>
    /// W4 through the real host and store: a session started from the app's form proposes what the person said, with its
    /// kind. Nothing is kept until the composer approves, the session has no way to approve, and a later session of
    /// another task receives the kept item marked with its kind. A rule-review session still only reads.
    /// </summary>
    [Fact]
    public async Task AFormSessionProposesWhatThePersonSaidAndOnlyTheComposerKeepsItWithItsKind()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var bootstrap = new WorkspaceBootstrap("Chat memory", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        IReadOnlyList<RecordedEvent> events;
        string practiceId;

        await using (var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/chat-memory")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        await using (var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-chat-memory-observer", "controlled-observer", "other-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct))
        {
            var tasks = host.WorkspaceTasks;
            var first = tasks.Capture("Write the importer.");
            using (var scope = await host.OpenTaskSessionAsync(first, ct))
            {
                await scope.RecordAsync(Started(scope.SessionId, first.TaskId), ct);
                using var client = Client(host.Address, scope.Token);
                Assert.Equal(new[] { "list_decisions", "propose_revision", "read_decision", "read_evidence" }, await ToolNames(host.Address, scope.Token, ct));

                var practice = await PostAsync<Revision>(client, "tools/propose_revision",
                    new { key = PracticeKey, text = PracticeSaid, evidence = Array.Empty<object>(), kind = "practice" }, ct);
                Assert.Equal((PracticeSaid, "proposed", false, "practice"), (practice.Text, practice.State, practice.IsHead, practice.Kind));
                practiceId = practice.Id;
                // Without a named kind, what this session proposes for a new key waits as a rule. It never stands as an assumption.
                var project = await PostAsync<Revision>(client, "tools/propose_revision",
                    new { key = "project.database", text = ProjectSaid, evidence = Array.Empty<object>() }, ct);
                Assert.Equal((false, "rule"), (project.IsHead, project.Kind));
                await Status(client, "tools/propose_revision", new { key = "other", text = "words", evidence = Array.Empty<object>(), kind = "lesson" },
                    HttpStatusCode.BadRequest, ct);

                // Nothing is kept yet: nothing is listed and nothing can be read.
                Assert.Empty(await PostAsync<PublicDecision[]>(client, "tools/list_decisions", new { task = first.TaskId }, ct));
                await Status(client, "tools/read_decision", new { key = PracticeKey }, HttpStatusCode.NotFound, ct);

                // The session cannot approve: there is no such tool, and words it records are not the composer's.
                var before = (await AllEventsAsync(store, ct)).Count;
                await Status(client, "tools/approve_revision", new { candidate = practice.Id }, HttpStatusCode.Forbidden, ct);
                var at = DateTimeOffset.UtcNow;
                var forged = new SceneEvent(0, "forged-approval", at, Workspace, scope.SessionId, HarnessId.ClaudeCode,
                    SceneKind.InputAnswered, Observed.Observed, JsonSerializer.SerializeToElement(new
                    {
                        Decision = new { key = PracticeKey }, Candidate = new { id = practice.Id },
                        Revision = new { id = practice.Id, text = PracticeSaid, basis = "user-stated", state = "approved", at },
                        Interaction = new { id = "forged-words", author = "you", text = PracticeSaid, at }
                    }));
                Assert.True(SceneEventValidation.ValidatePayload(forged));
                await Status(client, "events", forged, HttpStatusCode.Forbidden, ct);
                Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() => scope.RecordAsync(forged, ct))).Error);
                Assert.Empty(await store.ListDecisionsAsync(null, ct));
                Assert.Equal(before, (await AllEventsAsync(store, ct)).Count);
            }

            // The person approves in the composer. Their sentence is kept word for word, as a practice.
            var kept = await host.Composer.ApproveAsync(practiceId, "chat-memory-words", PracticeSaid, DateTimeOffset.UtcNow, ct);
            Assert.Equal((practiceId, PracticeSaid, "user-stated", "approved", true), (kept.Id, kept.Text, kept.Basis, kept.State, kept.IsHead));

            // A later session, for another task, is listed the practice and receives it marked as one.
            var second = tasks.Capture("Write the exporter.");
            using (var later = await host.OpenTaskSessionAsync(second, ct))
            {
                await later.RecordAsync(Started(later.SessionId, second.TaskId), ct);
                using var client = Client(host.Address, later.Token);
                var listed = Assert.Single(await PostAsync<PublicDecision[]>(client, "tools/list_decisions", new { task = second.TaskId }, ct));
                Assert.Equal((PracticeKey, "user-stated", "approved", "practice"), (listed.Key, listed.Basis, listed.State, listed.Kind));
                var packet = await PostAsync<Packet>(client, "tools/read_decision", new { key = PracticeKey }, ct);
                Assert.Equal((practiceId, PracticeSaid, "practice"), (packet.Includes[0].Id, packet.Includes[0].Text, packet.Includes[0].Kind));
            }

            // A session that only reviews shared rules still only reads.
            var review = tasks.Capture("Review the shared rules.");
            using (var reviewer = await host.OpenTaskSessionAsync(review, ct, ruleReadOnly: true))
            {
                await reviewer.RecordAsync(Started(reviewer.SessionId, review.TaskId), ct);
                Assert.Equal(new[] { "read_decision" }, await ToolNames(host.Address, reviewer.Token, ct));
                using var client = Client(host.Address, reviewer.Token);
                await Status(client, "tools/propose_revision", new { key = "review.key", text = "words", evidence = Array.Empty<object>(), kind = "rule" },
                    HttpStatusCode.Forbidden, ct);
            }
            events = await AllEventsAsync(store, ct);
        }

        // The recorded history replays into an empty store with the same items, kinds and waiting proposal.
        await using (var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/chat-memory-replay")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct))
        {
            var restored = await RecordingReplay.LoadRecordedAsync(store, Workspace, events, ct);
            Assert.Equal(events.Select(item => item.Event.SourceId), restored.Select(item => item.Event.SourceId));
            var head = Assert.Single(await store.ListDecisionsAsync(null, ct));
            Assert.Equal((PracticeKey, practiceId, PracticeSaid, "practice"), (head.Key, head.Head.Id, head.Head.Text, head.Head.Kind));
        }

        static SceneEvent Started(string session, string task) => new(0, $"task-run:{session}:{SceneKind.SessionStarted}", DateTimeOffset.UtcNow,
            Workspace, session, HarnessId.ClaudeCode, SceneKind.SessionStarted, Observed.Observed,
            JsonSerializer.SerializeToElement(new { role = "Coding", Task = new { id = task } }));

        static HttpClient Client(Uri address, string token)
        {
            var client = new HttpClient { BaseAddress = address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        static async Task Status(HttpClient client, string route, object input, HttpStatusCode expected, CancellationToken ct)
        {
            using var response = await client.PostAsJsonAsync(route, input, SceneEventJson.Options, ct);
            Assert.Equal(expected, response.StatusCode);
        }

        static async Task<string[]> ToolNames(Uri address, string token, CancellationToken ct)
        {
            using var http = Client(address, token);
            await using var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(address, "mcp") }, http);
            await using var mcp = await McpClient.CreateAsync(transport, cancellationToken: ct);
            return (await mcp.ListToolsAsync(cancellationToken: ct)).Select(tool => tool.Name).Order(StringComparer.Ordinal).ToArray();
        }
    }
}
