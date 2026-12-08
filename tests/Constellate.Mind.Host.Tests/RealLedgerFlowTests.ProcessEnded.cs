using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    /// <summary>
    /// A command whose process ended with no result recorded for it (8 December; docs/contract-decisions-process-ended.md). The
    /// owner records that once, from the process's own scope or after it is gone; the command is then concluded, so the next turn
    /// is admitted, and no fact can follow it. A command that already has its concluding fact takes none. The same graph is
    /// restored from the recording.
    /// </summary>
    [Fact]
    public async Task AProcessEndConcludesItsCommandOnceAndTheNextTurnIsAdmitted()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var path = repository.PathFor(".relate/process-ended");
        var bootstrap = new WorkspaceBootstrap("Process ended test", [new(TaskId, "Existing task")], [new(HarnessId.ClaudeCode, "Claude Code")]);
        IReadOnlyList<RecordedEvent> original;
        string session;
        Guid unanswered, answered, stranded, interrupt;

        await using (var process = await RelateProcess.StartAsync(new(binary, path), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        await using (var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-ended-token", "controlled-ended-observer", "other-source-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct))
        {
            var tasks = host.WorkspaceTasks;
            var brief = tasks.Capture("Initial task brief");
            var scope = await host.OpenTaskSessionAsync(brief, ct);
            session = scope.SessionId;
            await scope.RecordAsync(new(0, $"task-run:{session}:{SceneKind.SessionStarted}", DateTimeOffset.UtcNow,
                Workspace, session, HarnessId.ClaudeCode, SceneKind.SessionStarted, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Task = new { id = brief.TaskId } })), ct);
            await scope.RecordAsync(Initialization(1), ct);

            // A message echoed by the process, then the process stopped at its time limit before its result.
            var first = tasks.CaptureFollowUp(brief.TaskId, session, "First message.");
            unanswered = first.Id;
            await tasks.SaveSessionCommandAsync(first, ct);
            await scope.RecordAsync(Observation(unanswered, SessionCommandEvent.InputEcho, 3), ct);
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureFollowUp(brief.TaskId, session, "Too early."), ct), MindStoreError.Conflict);
            var ended = Ended(unanswered, SessionCommandEvent.EndedAtTimeLimit);
            Assert.Equal((await scope.RecordAsync(ended, ct)).Receipt, (await scope.RecordAsync(ended, ct)).Receipt);
            // No process is left to report anything for it: a late result, a skip or a second end is refused.
            await Refuses(() => scope.RecordAsync(Observation(unanswered, SessionCommandEvent.TurnSucceeded, 5), ct), MindStoreError.Conflict);
            await Refuses(() => scope.RecordAsync(Skipped(unanswered), ct), MindStoreError.Conflict);
            await Refuses(() => scope.RecordAsync(Ended(unanswered, SessionCommandEvent.EndedExited, DateTimeOffset.UtcNow.AddSeconds(1)), ct),
                MindStoreError.Conflict);
            await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureInterrupt(brief.TaskId, session, unanswered), ct), MindStoreError.Conflict);

            // The next turn is admitted and answered; its end cannot be rewritten as a process end.
            var second = tasks.CaptureFollowUp(brief.TaskId, session, "Second message, in a new turn.");
            answered = second.Id;
            await tasks.SaveSessionCommandAsync(second, ct);
            await scope.RecordAsync(Observation(answered, SessionCommandEvent.InputEcho, 6), ct);
            await scope.RecordAsync(Observation(answered, SessionCommandEvent.TurnSucceeded, 7), ct);
            await Refuses(() => scope.RecordAsync(Ended(answered, SessionCommandEvent.EndedStopped), ct), MindStoreError.Conflict);

            // A message saved but never given to the process, and an interrupt with no reply: the process ends, its scope is gone,
            // and the owner records both from a reopened scope, before any process of it reports a session.
            var third = tasks.CaptureFollowUp(brief.TaskId, session, "Third message, saved as the process ended.");
            stranded = third.Id;
            await tasks.SaveSessionCommandAsync(third, ct);
            await scope.RecordAsync(Observation(stranded, SessionCommandEvent.InputEcho, 8), ct);
            var stop = tasks.CaptureInterrupt(brief.TaskId, session, stranded);
            interrupt = stop.Id;
            await tasks.SaveSessionCommandAsync(stop, ct);
            scope.Dispose();
            using (var reopened = host.ReopenTaskSession(brief.TaskId, session))
            {
                // A native fact still needs the process's own session; that the process ended does not.
                await Refuses(() => reopened.RecordAsync(Observation(stranded, SessionCommandEvent.TurnSucceeded, 9), ct), MindStoreError.Forbidden);
                await reopened.RecordAsync(Ended(stranded, null), ct);
                await reopened.RecordAsync(Ended(interrupt, SessionCommandEvent.EndedExited), ct);
                await Refuses(() => reopened.RecordAsync(Observation(interrupt, SessionCommandEvent.ControlAccepted, 9), ct), MindStoreError.Forbidden);
            }
            await tasks.SaveSessionCommandAsync(tasks.CaptureFollowUp(brief.TaskId, session, "After the process ended."), ct);
            await RequireEnds(process.Driver);
            original = await AllEventsAsync(store, ct);
        }
        Assert.Equal(3, original.Count(item => item.Event.Kind == SceneKind.SessionCommandObserved &&
            item.Event.SourceId.EndsWith(":end", StringComparison.Ordinal)));
        Assert.All(original.Where(item => item.Event.Kind is SceneKind.SessionCommandRequested or SceneKind.SessionCommandObserved),
            item => Assert.Equal(ProjectionDisposition.Applied, item.Metadata.Projection));
        await using (var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/process-ended-replay")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct))
        {
            var restored = await RecordingReplay.LoadRecordedAsync(store, Workspace, original, ct);
            Assert.Equal(original.Select(item => item.Receipt), restored.Select(item => item.Receipt));
            await RequireEnds(process.Driver);
        }

        SceneEvent Ended(Guid id, string? reason, DateTimeOffset? at = null) =>
            new(0, SessionCommandEvent.ObservationSource(id, SessionCommandEvent.ProcessEnded), at ?? DateTimeOffset.UtcNow, Workspace, session,
                HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, Observed.Observed, reason is null
                    ? JsonSerializer.SerializeToElement(new { Command = new { id, fact = SessionCommandEvent.ProcessEnded } })
                    : JsonSerializer.SerializeToElement(new { Command = new { id, fact = SessionCommandEvent.ProcessEnded }, Ended = new { reason } }));

        SceneEvent Observation(Guid id, string fact, long ordinal) =>
            new(0, SessionCommandEvent.ObservationSource(id, fact), DateTimeOffset.UtcNow, Workspace, session,
                HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, Observed.Observed,
                JsonSerializer.SerializeToElement(new
                {
                    Command = new { id, fact },
                    Native = new { session = "native-original", ordinal, digest = "sha256:" + new string('a', 64) }
                }));

        SceneEvent Skipped(Guid id) =>
            new(0, SessionCommandEvent.ObservationSource(id, SessionCommandEvent.DispatchSkipped), DateTimeOffset.UtcNow, Workspace,
                session, HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Command = new { id, fact = SessionCommandEvent.DispatchSkipped } }));

        SceneEvent Initialization(long ordinal)
        {
            var at = DateTimeOffset.UtcNow;
            const string run = "process-ended-test";
            return new(0, SceneEventValidation.CliFrameSourceId(run, ordinal, SceneKind.HarnessObserved), at, Workspace,
                session, HarnessId.ClaudeCode, SceneKind.HarnessObserved, Observed.Observed,
                JsonSerializer.SerializeToElement(new
                {
                    Cli = new
                    {
                        protocol = "claude-code-stream-json-v1", run, ordinal, receivedAt = at, frameDigest = "sha256:" + new string('b', 64),
                        frameBytes = 200, type = "system", subtype = "init", nativeSessionId = "native-original"
                    }
                }));
        }

        async Task RequireEnds(IDriver driver)
        {
            var (rows, _, _) = await driver.ExecutableQuery("""
                MATCH (:Session {id:$session})-[:HAS_COMMAND]->(c:SessionCommand)
                RETURN c.id AS id,c.processEnded AS ended,c.processEndReason AS reason,c.result AS result
                """).WithParameters(new { session }).ExecuteAsync(ct);
            var byId = rows.ToDictionary(row => row["id"].As<string>());
            Assert.Equal(5, byId.Count);
            Assert.Equal((true, SessionCommandEvent.EndedAtTimeLimit), (byId[unanswered.ToString("D")]["ended"].As<bool>(),
                byId[unanswered.ToString("D")]["reason"].As<string>()));
            Assert.Null(byId[unanswered.ToString("D")]["result"]);
            Assert.Null(byId[answered.ToString("D")]["ended"]);
            Assert.Equal(SessionCommandEvent.TurnSucceeded, byId[answered.ToString("D")]["result"].As<string>());
            Assert.True(byId[stranded.ToString("D")]["ended"].As<bool>());
            Assert.Null(byId[stranded.ToString("D")]["reason"]);
            Assert.Equal(SessionCommandEvent.EndedExited, byId[interrupt.ToString("D")]["reason"].As<string>());
        }
    }
}
