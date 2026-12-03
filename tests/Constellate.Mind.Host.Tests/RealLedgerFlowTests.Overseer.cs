using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public async Task OverseerRuleReadIsBoundToOneOriginalConsentAndAcknowledgedTurn(bool replaceAfterConsent, bool finishBeforeAdmission,
        bool skipAfterAdmission)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        const string key = "review.fixture";
        const string check = "overseer-fixture-check";
        var bootstrap = new WorkspaceBootstrap("Controlled Overseer", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/overseer")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct);
        await using var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-overseer-observer", "controlled-overseer", "fixture", HarnessId.ClaudeCode)]), ct);
        var tasks = host.WorkspaceTasks;
        var brief = tasks.Capture("Review the known fixture rule.");
        using var owner = await host.OpenTaskSessionAsync(brief, ct, ruleReadOnly: true);
        var session = owner.SessionId;
        var caller = new SessionRef(Workspace, session);
        await owner.RecordAsync(Row($"task-run:{session}:{SceneKind.SessionStarted}", SceneKind.SessionStarted, session,
            new { Task = new { id = brief.TaskId } }), ct);
        var observedAt = DateTimeOffset.UtcNow;
        const string run = "controlled-overseer-run";
        var initSource = SceneEventValidation.CliFrameSourceId(run, 1, SceneKind.HarnessObserved);
        await owner.RecordAsync(Row(initSource, SceneKind.HarnessObserved, session, new
        {
            Cli = new { protocol = "claude-code-stream-json-v1", run, ordinal = 1, receivedAt = observedAt,
                frameDigest = "sha256:" + new string('1', 64), frameBytes = 50, type = "system", subtype = "init",
                nativeSessionId = "fixture-native", settings = new { ruleReadOnly = true } }
        }, observedAt), ct);

        var initial = await store.ProposeRevisionAsync(caller, key, "Earlier assumption.", [], ct);
        var earlier = await store.ReadDecisionAsync(caller, key, ct);
        Assert.Equal(initial.Id, Assert.Single(earlier.Includes).Id);
        const string artifact = "overseer-fixture-artifact";
        await store.RecordAsync(Row("fixture-overseer-file", SceneKind.FileWritten, session,
            new { Artifact = new { id = artifact, path = "fixture.txt", digest = "sha256:" + new string('2', 64) } }),
            new(Workspace, session, HarnessId.ClaudeCode, "fixture-evidence", Observed.Observed, EventCapabilities.Files), ct);
        var measured = DateTimeOffset.UtcNow;
        await store.RecordAsync(Row("fixture-overseer-check", SceneKind.CheckRecorded, null,
            new { Check = new { id = check, passed = false, at = measured }, Artifact = new { id = artifact } }, measured),
            new(Workspace, null, HarnessId.ClaudeCode, "fixture-evidence", Observed.Observed, EventCapabilities.Checks), ct);
        var updated = await Approve("fixture-revision-two", "Use exact verified words for review.");
        var grant = new OverseerRuleRead(key, updated.Id, earlier.Id, initSource);
        await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureOverseerRuleRead(brief.TaskId, session,
            grant with { Initialization = "fixture-unbound" }), ct), MindStoreError.Forbidden);
        await Refuses(() => tasks.SaveSessionCommandAsync(tasks.CaptureOverseerRuleRead(brief.TaskId, session,
            grant with { EarlierPacket = "fixture-foreign-packet" }), ct), MindStoreError.Conflict);
        var attempt = tasks.CaptureOverseerRuleRead(brief.TaskId, session, grant);
        if (finishBeforeAdmission)
        {
            await tasks.SaveLifecycleAsync(tasks.CaptureFinish(brief.TaskId, "Human closed this controlled task.", []), ct);
            await Refuses(() => tasks.SaveSessionCommandAsync(attempt, ct), MindStoreError.Conflict);
            return;
        }
        var request = await tasks.SaveSessionCommandAsync(attempt, ct);
        Assert.Equal(attempt.Text, grant.Prompt);
        Assert.Equal(request.Receipt, (await tasks.SaveSessionCommandAsync(attempt, ct)).Receipt);
        if (skipAfterAdmission)
        {
            var skipped = Row(SessionCommandEvent.ObservationSource(attempt.Id, SessionCommandEvent.DispatchSkipped),
                SceneKind.SessionCommandObserved, session, new { Command = new { id = attempt.Id, fact = SessionCommandEvent.DispatchSkipped } });
            Assert.Equal(ProjectionDisposition.Applied, (await owner.RecordAsync(skipped, ct)).Metadata.Projection);
            await Refuses(() => owner.RecordAsync(Fact(attempt.Id, SessionCommandEvent.InputEcho, 2), ct), MindStoreError.Conflict);
            Assert.Equal(ProjectionDisposition.Applied, (await tasks.SaveSessionCommandAsync(
                tasks.CaptureFollowUp(brief.TaskId, session, "Continue manually."), ct)).Metadata.Projection);
            return;
        }
        if (replaceAfterConsent) await Approve("fixture-revision-three", "Use the newer rule for ordinary sessions.");
        var earlyLookup = replaceAfterConsent ? null : store.ReadDecisionAsync(caller, key, ct);
        if (earlyLookup is not null)
        {
            await Task.Delay(120, ct);
            Assert.False(earlyLookup.IsCompleted);
        }
        await owner.RecordAsync(Fact(attempt.Id, SessionCommandEvent.InputEcho, 2), ct);

        var other = await store.ProposeRevisionAsync(caller, "review.other", "An unrelated rule.", [], ct);
        await Refuses(() => store.ReadDecisionAsync(caller, "review.other", ct), MindStoreError.Forbidden);
        if (replaceAfterConsent) await Refuses(() => store.ReadDecisionAsync(caller, key, ct), MindStoreError.Forbidden);
        else
        {
            var reply = await earlyLookup!;
            Assert.Equal(updated.Id, Assert.Single(reply.Includes).Id);
            await Refuses(() => store.ReadDecisionAsync(caller, key, ct), MindStoreError.Forbidden);
        }
        await owner.RecordAsync(Fact(attempt.Id, SessionCommandEvent.TurnSucceeded, 3), ct);
        var original = await AllEventsAsync(store, ct);
        var issued = original.Where(row => row.Event.Kind == SceneKind.ToolReturned && row.Event.Payload.TryGetProperty("OverseerCommand", out _)).ToArray();
        if (replaceAfterConsent) Assert.Empty(issued);
        else Assert.Equal(attempt.Id, Assert.Single(issued).Event.Payload.GetProperty("OverseerCommand").GetGuid());
        await Refuses(() => store.ReadDecisionAsync(caller, "review.other", ct), MindStoreError.Forbidden);
        var manual = tasks.CaptureFollowUp(brief.TaskId, session, "Check a different rule.");
        await tasks.SaveSessionCommandAsync(manual, ct);
        var manualRead = store.ReadDecisionAsync(caller, "review.other", ct);
        await Task.Delay(120, ct);
        Assert.False(manualRead.IsCompleted);
        await owner.RecordAsync(Fact(manual.Id, SessionCommandEvent.InputEcho, 4), ct);
        Assert.Equal(other.Id, Assert.Single((await manualRead).Includes).Id);

        await using var replayProcess = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/overseer-replay")), ct);
        await using var replay = await RelateMindStore.OpenAsync(replayProcess.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct);
        var restored = await RecordingReplay.LoadRecordedAsync(replay, Workspace, original, ct);
        Assert.Equal(original.Select(row => row.Receipt), restored.Select(row => row.Receipt));

        async Task<Revision> Approve(string identity, string words)
        {
            var draft = await store.ProposeRevisionAsync(caller, key, words, [new(check)], ct);
            return await host.Composer.ApproveAsync(draft.Id, identity, words, DateTimeOffset.UtcNow, ct);
        }

        SceneEvent Fact(Guid id, string fact, long ordinal) => Row(SessionCommandEvent.ObservationSource(id, fact),
            SceneKind.SessionCommandObserved, session, new { Command = new { id, fact },
                Native = new { session = "fixture-native", ordinal, digest = "sha256:" + new string('3', 64) } });

        static SceneEvent Row(string source, SceneKind kind, string? session, object payload, DateTimeOffset? at = null) =>
            new(0, source, at ?? DateTimeOffset.UtcNow, Workspace, session, HarnessId.ClaudeCode,
                kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
    }
}
