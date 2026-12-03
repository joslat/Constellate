using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    [Fact]
    public async Task OwnedSessionCommandsRetainOneTargetResultAndIndependentLateControl()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var path = repository.PathFor(".relate/owned-session-commands");
        var bootstrap = new WorkspaceBootstrap("Session commands test", [new(TaskId, "Existing task")],
            [new(HarnessId.ClaudeCode, "Claude Code")]);
        IReadOnlyList<RecordedEvent> original;
        string session;
        Guid followUp;
        Guid interrupt;
        Guid ruleCommand = default;
        string revision = "";
        const string afterFile = "after.txt";
        const string text = "  Continue the résumé 🔎\r\nKeep the original inputs.  ";

        await using (var process = await RelateProcess.StartAsync(new(binary, path), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        await using (var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-command-token", "controlled-command-observer", "other-source-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct))
        {
            var tasks = host.WorkspaceTasks;
            var brief = tasks.Capture("Initial task brief");
            using var scope = await host.OpenTaskSessionAsync(brief, ct);
            session = scope.SessionId;
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureFollowUp(brief.TaskId, session, text), ct), MindStoreError.NotFound);
            await scope.RecordAsync(new(0, $"task-run:{session}:{SceneKind.SessionStarted}", DateTimeOffset.UtcNow,
                Workspace, session, HarnessId.ClaudeCode, SceneKind.SessionStarted, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Task = new { id = brief.TaskId } })), ct);
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureFollowUp(brief.TaskId, "foreign", text), ct), MindStoreError.NotFound);

            var request = tasks.CaptureFollowUp(brief.TaskId, session, text);
            followUp = request.Id;
            using var client = new HttpClient { BaseAddress = host.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", scope.Token);
            using (var forged = await client.PostAsJsonAsync("events", request.Event, SceneEventJson.Options, ct))
                Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
            var saved = await tasks.SaveSessionCommandAsync(request, ct);
            Assert.Equal(text, saved.Event.Payload.GetProperty("Command").GetProperty("text").GetString());
            Assert.Equal(saved.Receipt, (await tasks.SaveSessionCommandAsync(request, ct)).Receipt);
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureFollowUp(brief.TaskId, session, text), ct), MindStoreError.Conflict);
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureInterrupt(brief.TaskId, session, null), ct), MindStoreError.Conflict);

            using (var forged = await client.PostAsJsonAsync("events", Observation(followUp, SessionCommandEvent.InputEcho, 3), SceneEventJson.Options, ct))
                Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
            await Refuses(() => scope.RecordAsync(Observation(followUp, SessionCommandEvent.InputEcho, 3), ct), MindStoreError.Forbidden);
            var initialized = scope.RecordAsync(Initialization(1, "native-original"), ct);
            await Refuses(() => scope.RecordAsync(Initialization(2, "foreign-native"), ct), MindStoreError.Conflict);
            await initialized;
            await Refuses(() => scope.RecordAsync(Observation(followUp, SessionCommandEvent.InputEcho, 1), ct), MindStoreError.Forbidden);
            await Refuses(() => scope.RecordAsync(Observation(followUp, SessionCommandEvent.InputEcho, 3, "foreign-native"), ct), MindStoreError.Forbidden);
            await Refuses(() => scope.RecordAsync(Observation(followUp, SessionCommandEvent.TurnSucceeded, 5), ct), MindStoreError.Conflict);
            var echo = Observation(followUp, SessionCommandEvent.InputEcho, 3);
            Assert.Equal((await scope.RecordAsync(echo, ct)).Receipt, (await scope.RecordAsync(echo, ct)).Receipt);
            await Refuses(() => scope.RecordAsync(Observation(followUp, SessionCommandEvent.TurnSucceeded, 2), ct), MindStoreError.Conflict);
            await Refuses(() => scope.RecordAsync(Observation(followUp, SessionCommandEvent.TurnSucceeded, 5, "foreign-native"), ct), MindStoreError.Forbidden);

            var stop = tasks.CaptureInterrupt(brief.TaskId, session, followUp);
            interrupt = stop.Id;
            await tasks.SaveSessionCommandAsync(stop, ct);
            await Refuses(() => scope.RecordAsync(Observation(interrupt, SessionCommandEvent.ControlAccepted, 3), ct), MindStoreError.Conflict);
            await scope.RecordAsync(Observation(followUp, SessionCommandEvent.TurnSucceeded, 5), ct);
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureFollowUp(brief.TaskId, session, text), ct), MindStoreError.Conflict);
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureInterrupt(brief.TaskId, session, followUp), ct), MindStoreError.Conflict);
            var control = Observation(interrupt, SessionCommandEvent.ControlAccepted, 6);
            Assert.Equal((await scope.RecordAsync(control, ct)).Receipt, (await scope.RecordAsync(control, ct)).Receipt);
            await Refuses(() => scope.RecordAsync(Skipped(interrupt), ct), MindStoreError.Conflict);
            await Refuses(() => scope.RecordAsync(Observation(interrupt, SessionCommandEvent.TurnFailed, 7), ct), MindStoreError.Conflict);
            await Refuses(() => scope.RecordAsync(Observation(followUp, SessionCommandEvent.TurnFailed, 7), ct), MindStoreError.Conflict);
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureInterrupt(brief.TaskId, session, followUp), ct), MindStoreError.Conflict);
            await RequireCommandGraph(process.Driver, expectEnded: false);

            var rule = await store.ProposeRevisionAsync(new(Workspace, session), "delivery.exact", text, [], ct);
            revision = rule.Id;
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureRuleDelivery(brief.TaskId, session, "missing-revision", text), ct), MindStoreError.NotFound);
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureRuleDelivery(brief.TaskId, session, revision, text.Trim()), ct), MindStoreError.Conflict);
            var next = tasks.CaptureRuleDelivery(brief.TaskId, session, revision, text);
            ruleCommand = next.Id;
            using (var forged = await client.PostAsJsonAsync("events", next.Event, SceneEventJson.Options, ct))
                Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
            await tasks.SaveSessionCommandAsync(next, ct);
            await scope.RecordAsync(File("before.txt", 'c'), ct);
            await RequireRuleDelivery(process.Driver, count: 0);
            var echoedRule = Observation(next.Id, SessionCommandEvent.InputEcho, 7);
            Assert.Equal((await scope.RecordAsync(echoedRule, ct)).Receipt, (await scope.RecordAsync(echoedRule, ct)).Receipt);
            await RequireRuleDelivery(process.Driver, count: 1);
            Assert.Empty(await store.FindRecipientsAsync(revision, ct));
            await scope.RecordAsync(File(afterFile, 'd'), ct);
            Assert.Equal(FileId('d'), Assert.Single(await store.FindRecipientsAsync(revision, ct)).Artifact);
            var withheld = tasks.CaptureInterrupt(brief.TaskId, session, next.Id);
            await tasks.SaveSessionCommandAsync(withheld, ct);
            await Refuses(() => scope.RecordAsync(Skipped(withheld.Id), ct), MindStoreError.Conflict);
            await scope.RecordAsync(Observation(next.Id, SessionCommandEvent.TurnSucceeded, 8), ct);
            var skipped = Skipped(withheld.Id);
            Assert.Equal((await scope.RecordAsync(skipped, ct)).Receipt, (await scope.RecordAsync(skipped, ct)).Receipt);
            await Refuses(() => scope.RecordAsync(Observation(withheld.Id, SessionCommandEvent.ControlAccepted, 9), ct), MindStoreError.Conflict);
            await tasks.SaveSessionCommandAsync(tasks.CaptureFollowUp(brief.TaskId, session, "After the confirmed skip"), ct);

            await tasks.SaveLifecycleAsync(tasks.CaptureEndRequest(brief.TaskId, session), ct);
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureFollowUp(brief.TaskId, session, text), ct), MindStoreError.Conflict);
            await scope.RecordAsync(new(0, $"task-run:{session}:{SceneKind.SessionEnded}", DateTimeOffset.UtcNow,
                Workspace, session, HarnessId.ClaudeCode, SceneKind.SessionEnded, Observed.Observed,
                JsonSerializer.SerializeToElement(new { origin = "owned-cli-exit", exitCode = 0 })), ct);
            original = await AllEventsAsync(store, ct);
        }
        Assert.Equal(11, original.Count(item => item.Event.Kind is SceneKind.SessionCommandRequested or SceneKind.SessionCommandObserved));
        Assert.All(original.Where(item => item.Event.Kind is SceneKind.SessionCommandRequested or SceneKind.SessionCommandObserved),
            item => Assert.Equal(new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false), item.Metadata));
        var firstFrame = Assert.Single(original, item => item.Event.Kind == SceneKind.HarnessObserved);
        var firstEcho = original.First(item => item.Event.Kind == SceneKind.SessionCommandObserved);
        Assert.Throws<MindStoreException>(() =>
            RecordingReplay.ValidateRecorded(Workspace, original.Where(item => item.Receipt != firstFrame.Receipt).ToArray(), ct));
        var reportedInitialization = original.Select(item => item.Receipt == firstFrame.Receipt
            ? item with { Event = item.Event with { How = Observed.Reported } } : item).ToArray();
        Assert.Throws<MindStoreException>(() => RecordingReplay.ValidateRecorded(Workspace, reportedInitialization, ct));
        foreach (var contradictory in new[]
        {
            Observation(followUp, SessionCommandEvent.InputEcho, 1),
            Observation(followUp, SessionCommandEvent.InputEcho, 3, "foreign-native")
        })
        {
            var changed = original.Select(item => item.Receipt == firstEcho.Receipt
                ? item with { Event = contradictory with { At = firstEcho.Event.At, Seq = firstEcho.Event.Seq } } : item).ToArray();
            Assert.Throws<MindStoreException>(() => RecordingReplay.ValidateRecorded(Workspace, changed, ct));
        }

        await using (var process = await RelateProcess.StartAsync(new(binary, path), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        {
            Assert.Equal(original.Select(item => item.Receipt), (await AllEventsAsync(store, ct)).Select(item => item.Receipt));
            await RequireCommandGraph(process.Driver, expectEnded: true);
            await RequireRuleDelivery(process.Driver, count: 1);
            Assert.Equal(FileId('d'), Assert.Single(await store.FindRecipientsAsync(revision, ct)).Artifact);
        }
        await using (var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/commands-replay")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct))
        {
            var restored = await RecordingReplay.LoadRecordedAsync(store, Workspace, original, ct);
            Assert.Equal(original.Select(item => item.Receipt), restored.Select(item => item.Receipt));
            await RequireCommandGraph(process.Driver, expectEnded: true);
            await RequireRuleDelivery(process.Driver, count: 1);
            Assert.Equal(FileId('d'), Assert.Single(await store.FindRecipientsAsync(revision, ct)).Artifact);
        }

        static string FileId(char identity) => "claude:" + new string(identity, 64) + ":sha256:" + new string('a', 64);

        SceneEvent File(string path, char identity) => new(0, "cli:file:" + new string(identity, 64), DateTimeOffset.UtcNow,
            Workspace, session, HarnessId.ClaudeCode, SceneKind.FileWritten, Observed.Observed,
            JsonSerializer.SerializeToElement(new { Artifact = new { id = FileId(identity), path, digest = "sha256:" + new string('a', 64) } }));

        SceneEvent Observation(Guid id, string fact, long ordinal, string native = "native-original") =>
            new(0, SessionCommandEvent.ObservationSource(id, fact), DateTimeOffset.UtcNow, Workspace, session,
                HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, Observed.Observed,
                JsonSerializer.SerializeToElement(new
                {
                    Command = new { id, fact },
                    Native = new { session = native, ordinal, digest = "sha256:" + new string('a', 64) }
                }));

        SceneEvent Skipped(Guid id) =>
            new(0, SessionCommandEvent.ObservationSource(id, SessionCommandEvent.DispatchSkipped), DateTimeOffset.UtcNow, Workspace,
                session, HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Command = new { id, fact = SessionCommandEvent.DispatchSkipped } }));

        SceneEvent Initialization(long ordinal, string nativeSessionId)
        {
            var at = DateTimeOffset.UtcNow;
            const string run = "owned-command-test";
            return new(0, SceneEventValidation.CliFrameSourceId(run, ordinal, SceneKind.HarnessObserved), at, Workspace,
                session, HarnessId.ClaudeCode, SceneKind.HarnessObserved, Observed.Observed,
                JsonSerializer.SerializeToElement(new
                {
                    Cli = new
                    {
                        protocol = "claude-code-stream-json-v1", run, ordinal, receivedAt = at, frameDigest = "sha256:" + new string('b', 64),
                        frameBytes = 200, type = "system", subtype = "init", nativeSessionId
                    }
                }));
        }

        async Task RequireCommandGraph(IDriver driver, bool expectEnded)
        {
            var (rows, _, _) = await driver.ExecutableQuery("""
                MATCH (s:Session {id:$session})-[:HAS_COMMAND]->(turn:SessionCommand {id:$followUp}),
                      (s)-[:HAS_COMMAND]->(cancel:SessionCommand {id:$interrupt})
                RETURN turn.result AS result,turn.resultOrdinal AS resultOrdinal,cancel.control AS control,
                       cancel.controlOrdinal AS controlOrdinal,cancel.target AS target,cancel.result AS interruptResult,
                       s.ended AS ended
                """).WithParameters(new { session, followUp = followUp.ToString("D"), interrupt = interrupt.ToString("D") }).ExecuteAsync(ct);
            var row = Assert.Single(rows);
            Assert.Equal(SessionCommandEvent.TurnSucceeded, row["result"].As<string>());
            Assert.Equal(5, row["resultOrdinal"].As<long>());
            Assert.Equal(SessionCommandEvent.ControlAccepted, row["control"].As<string>());
            Assert.Equal(6, row["controlOrdinal"].As<long>());
            Assert.Equal(followUp.ToString("D"), row["target"].As<string>());
            Assert.Null(row["interruptResult"]);
            Assert.Equal(expectEnded, row["ended"] is not null);
        }

        async Task RequireRuleDelivery(IDriver driver, int count)
        {
            var (rows, _, _) = await driver.ExecutableQuery("""
                MATCH (s:Session)-[receipt:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision)
                RETURN s.id AS session,p.id AS packet,r.id AS revision,receipt.basis AS basis
                """).ExecuteAsync(ct);
            Assert.Equal(count, rows.Count);
            if (count == 0) return;
            var row = Assert.Single(rows);
            Assert.Equal(session, row["session"].As<string>());
            Assert.Equal(SessionCommandEvent.RulePacket(ruleCommand), row["packet"].As<string>());
            Assert.Equal(revision, row["revision"].As<string>());
            Assert.Equal("sent by you", row["basis"].As<string>());
        }
    }

    private static async Task Refuses(Func<Task> operation, MindStoreError code) =>
        Assert.Equal(code, (await Assert.ThrowsAsync<MindStoreException>(operation)).Error);
}
