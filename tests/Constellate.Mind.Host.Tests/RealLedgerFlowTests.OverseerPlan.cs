using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    /// <summary>
    /// W3 through the real host and store. The ledger admits the Overseer's drafted plan follow-up only from the latest
    /// recorded plan; only when each quoted item is the current approved revision this session received, with that text and
    /// kind, not replaced and not retracted; only under a permission whose earlier messages are all on this session, with
    /// the same standing, numbering ordinal - 1, at most five; and never for a session started to review shared rules only.
    /// </summary>
    [Fact]
    public async Task TheLedgerAdmitsAnOverseerPlanFollowUpOnlyWithinWhatTheSessionReceivedAndItsPermission()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        const string practiceKey = "testing.style";
        const string practiceWords = "Unit tests for each part and an integration test for the whole.";
        const string toneKey = "review.tone";
        var bootstrap = new WorkspaceBootstrap("Overseer plan", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/overseer-plan")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct);
        await using var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-plan-observer", "controlled-plan", "other-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct);
        var tasks = host.WorkspaceTasks;
        var codingBrief = tasks.Capture("Build the importer.");
        var otherBrief = tasks.Capture("Build the exporter.");
        var reviewBrief = tasks.Capture("Review the shared rules.");
        using var coding = await host.OpenTaskSessionAsync(codingBrief, ct);
        using var other = await host.OpenTaskSessionAsync(otherBrief, ct);
        using var review = await host.OpenTaskSessionAsync(reviewBrief, ct, ruleReadOnly: true);
        var ordinals = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var (scope, brief, ruleOnly) in new[] { (coding, codingBrief, false), (other, otherBrief, false), (review, reviewBrief, true) })
        {
            await scope.RecordAsync(Row($"task-run:{scope.SessionId}:{SceneKind.SessionStarted}", SceneKind.SessionStarted, scope.SessionId,
                new { Task = new { id = brief.TaskId } }), ct);
            var at = DateTimeOffset.UtcNow;
            var run = "controlled-plan-run-" + scope.SessionId["session:".Length..];
            await scope.RecordAsync(Row(SceneEventValidation.CliFrameSourceId(run, 1, SceneKind.HarnessObserved), SceneKind.HarnessObserved,
                scope.SessionId, new
                {
                    Cli = ruleOnly
                        ? (object)new { protocol = "claude-code-stream-json-v1", run, ordinal = 1, receivedAt = at, frameDigest = Digest('1'),
                            frameBytes = 50, type = "system", subtype = "init", nativeSessionId = Native(scope), settings = new { ruleReadOnly = true } }
                        : new { protocol = "claude-code-stream-json-v1", run, ordinal = 1, receivedAt = at, frameDigest = Digest('1'),
                            frameBytes = 50, type = "system", subtype = "init", nativeSessionId = Native(scope) }
                }, at), ct);
            ordinals[scope.SessionId] = 1;
        }
        var (codingRef, otherRef) = (new SessionRef(Workspace, coding.SessionId), new SessionRef(Workspace, other.SessionId));

        // The plan, a practice the coding session received, and a preference only the other session received.
        var plan = await PlanVersionAsync('a');
        var practice = await KeepAsync(codingRef, practiceKey, practiceWords, DecisionKind.Practice, "fixture-practice-words");
        var tone = await KeepAsync(otherRef, toneKey, "Say it plainly.", DecisionKind.Preference, "fixture-tone-words");
        Assert.Equal(practice.Id, Assert.Single((await store.ReadDecisionAsync(codingRef, practiceKey, ct)).Includes).Id);
        Assert.Equal(tone.Id, Assert.Single((await store.ReadDecisionAsync(otherRef, toneKey, ct)).Includes).Id);
        var received = new OverseerReceivedItem(practiceKey, practice.Id, DecisionKind.Practice, practiceWords);

        // A session that reviews shared rules only takes no plan follow-up.
        await Refuses(() => Send(review, reviewBrief, Draft(plan, Guid.NewGuid(), false, 1)), MindStoreError.Forbidden);
        // Each quoted item was received by this session, with that text and that kind.
        await Refuses(() => Send(coding, codingBrief, Draft(plan, Guid.NewGuid(), false, 1,
            new OverseerReceivedItem(toneKey, tone.Id, DecisionKind.Preference, "Say it plainly."))), MindStoreError.Conflict);
        await Refuses(() => Send(coding, codingBrief, Draft(plan, Guid.NewGuid(), false, 1, received with { Text = "Other words." })),
            MindStoreError.Conflict);
        await Refuses(() => Send(coding, codingBrief, Draft(plan, Guid.NewGuid(), false, 1, received with { Kind = DecisionKind.Preference })),
            MindStoreError.Conflict);

        // A standing permission: its first message is admitted, and the same number is not admitted twice.
        var standing = Guid.NewGuid();
        await SendAndFinish(coding, codingBrief, Draft(plan, standing, true, 1, received));
        await Refuses(() => Send(coding, codingBrief, Draft(plan, standing, true, 1, received)), MindStoreError.Conflict);
        // It belongs to its session: the other session cannot use it.
        await Refuses(() => Send(other, otherBrief, Draft(plan, standing, true, 2)), MindStoreError.Conflict);
        // A permission given once cannot become a standing one.
        var once = Guid.NewGuid();
        await SendAndFinish(coding, codingBrief, Draft(plan, once, false, 1, received));
        await Refuses(() => Send(coding, codingBrief, Draft(plan, once, true, 2, received)), MindStoreError.Conflict);
        // The cap: five messages under one standing permission, and no sixth.
        for (var ordinal = 2; ordinal <= OverseerPlanFollowUp.StandingCap; ordinal++)
            await SendAndFinish(coding, codingBrief, Draft(plan, standing, true, ordinal, received));
        await Refuses(() => Send(coding, codingBrief, Draft(plan, standing, true, OverseerPlanFollowUp.StandingCap, received)), MindStoreError.Conflict);
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() =>
            tasks.CaptureOverseerPlanFollowUp(codingBrief.TaskId, coding.SessionId, Draft(plan, standing, true, OverseerPlanFollowUp.StandingCap + 1, received))).Error);

        // Replaced: the words the session received are no longer the current ones, so they are not quoted.
        const string check = "overseer-plan-check";
        await store.RecordAsync(Row("fixture-plan-source", SceneKind.FileWritten, coding.SessionId,
                new { Artifact = new { id = "overseer-plan-source", path = "src/Importer.cs", digest = Digest('5') } }),
            new(Workspace, coding.SessionId, HarnessId.ClaudeCode, "fixture-evidence", Observed.Observed, EventCapabilities.Files), ct);
        var measured = DateTimeOffset.UtcNow;
        await store.RecordAsync(Row("fixture-plan-check", SceneKind.CheckRecorded, null,
                new { Check = new { id = check, passed = true, at = measured }, Artifact = new { id = "overseer-plan-source" } }, measured),
            new(Workspace, null, HarnessId.ClaudeCode, "fixture-evidence", Observed.Observed, EventCapabilities.Checks), ct);
        var correction = await store.ProposeRevisionAsync(codingRef, practiceKey, "Unit tests for each part.", [new(check)], ct);
        var replaced = await host.Composer.ApproveAsync(correction.Id, "fixture-practice-words-2", "Unit tests for each part.", DateTimeOffset.UtcNow, ct);
        await Refuses(() => Send(coding, codingBrief, Draft(plan, Guid.NewGuid(), false, 1, received)), MindStoreError.Conflict);
        Assert.Equal(replaced.Id, Assert.Single((await store.ReadDecisionAsync(codingRef, practiceKey, ct)).Includes).Id);
        var current = new OverseerReceivedItem(practiceKey, replaced.Id, DecisionKind.Practice, "Unit tests for each part.");
        await SendAndFinish(coding, codingBrief, Draft(plan, Guid.NewGuid(), false, 1, current));

        // Retracted for future delivery: no longer quoted either.
        await process.Driver.ExecutableQuery("MATCH (r:Revision {id:$id}) SET r.deliveryRetracted=true")
            .WithParameters(new { id = replaced.Id }).ExecuteAsync(ct);
        await Refuses(() => Send(coding, codingBrief, Draft(plan, Guid.NewGuid(), false, 1, current)), MindStoreError.Conflict);

        // Only the latest recorded plan.
        var stale = plan;
        plan = await PlanVersionAsync('c');
        await Refuses(() => Send(coding, codingBrief, Draft(stale, Guid.NewGuid(), false, 1)), MindStoreError.Conflict);
        await SendAndFinish(coding, codingBrief, Draft(plan, Guid.NewGuid(), false, 1));

        var (rows, _, _) = await process.Driver.ExecutableQuery("""
            MATCH (s:Session)-[:HAS_COMMAND]->(c:SessionCommand) WHERE c.overseerPermission IS NOT NULL
            RETURN s.id AS session,c.overseerPermission AS permission,c.overseerStanding AS standing
            """).ExecuteAsync(ct);
        Assert.Equal(8, rows.Count);
        Assert.All(rows, row => Assert.Equal(coding.SessionId, row["session"].As<string>()));
        Assert.Equal(OverseerPlanFollowUp.StandingCap, rows.Count(row => row["permission"].As<string>() == standing.ToString("D")));

        OverseerPlanFollowUp Draft(string version, Guid permission, bool standing, int ordinal, params OverseerReceivedItem[] items) =>
            new(version, [1, 2], "Write the importer", items, permission, standing, ordinal);

        Task<RecordedEvent> Send(WorkspaceTaskSession scope, WorkspaceTaskAttempt brief, OverseerPlanFollowUp drafted) =>
            tasks.SaveSessionCommandAsync(tasks.CaptureOverseerPlanFollowUp(brief.TaskId, scope.SessionId, drafted), ct);

        async Task SendAndFinish(WorkspaceTaskSession scope, WorkspaceTaskAttempt brief, OverseerPlanFollowUp drafted)
        {
            var attempt = tasks.CaptureOverseerPlanFollowUp(brief.TaskId, scope.SessionId, drafted);
            Assert.Equal(ProjectionDisposition.Applied, (await tasks.SaveSessionCommandAsync(attempt, ct)).Metadata.Projection);
            foreach (var fact in new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.TurnSucceeded })
                await scope.RecordAsync(Row(SessionCommandEvent.ObservationSource(attempt.Id, fact), SceneKind.SessionCommandObserved, scope.SessionId,
                    new { Command = new { id = attempt.Id, fact }, Native = new { session = Native(scope), ordinal = ++ordinals[scope.SessionId], digest = Digest('3') } }), ct);
        }

        async Task<string> PlanVersionAsync(char digest)
        {
            var id = "overseer-plan-version-" + digest;
            await store.RecordAsync(Row("fixture-plan-" + digest, SceneKind.FileWritten, coding.SessionId,
                    new { Artifact = new { id, path = OverseerPlanFollowUp.PlanPath, digest = Digest(digest) } }),
                new(Workspace, coding.SessionId, HarnessId.ClaudeCode, "fixture-evidence", Observed.Observed, EventCapabilities.Files), ct);
            return id;
        }

        async Task<Revision> KeepAsync(SessionRef by, string key, string words, string kind, string interaction)
        {
            var proposed = await store.ProposeRevisionAsync(by, key, words, [], kind, ct);
            Assert.False(proposed.IsHead);
            return await host.Composer.ApproveAsync(proposed.Id, interaction, words, DateTimeOffset.UtcNow, ct);
        }

        static string Native(WorkspaceTaskSession scope) => "native-" + scope.SessionId["session:".Length..];

        static string Digest(char value) => "sha256:" + new string(value, 64);

        static SceneEvent Row(string source, SceneKind kind, string? session, object payload, DateTimeOffset? at = null) =>
            new(0, source, at ?? DateTimeOffset.UtcNow, Workspace, session, HarnessId.ClaudeCode,
                kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
    }
}
