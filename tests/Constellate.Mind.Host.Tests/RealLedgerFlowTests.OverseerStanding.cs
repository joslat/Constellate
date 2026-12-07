using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    /// <summary>
    /// The Overseer's standing permission per workspace (7 December 2026), through the real host and store. A grant from the
    /// general settings is the workspace's first permission fact and is recorded once; a revocation ends the grant in force and
    /// beats the general default for good; a session stop keeps one session stopped under the grant; a message sent with no
    /// click names the grant in force and its cap, one permission per session, never past the cap; and only the host's
    /// permission owner records any of it.
    /// </summary>
    [Fact]
    public async Task TheLedgerKeepsTheOwnersWorkspacePermissionItsOriginAndThatTheNarrowestWordWins()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var bootstrap = new WorkspaceBootstrap("Overseer standing", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/overseer-standing")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct);
        await using var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-standing-observer", "controlled-standing", "other-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct);
        var tasks = host.WorkspaceTasks;
        var permissions = host.OverseerPermission;
        var codingBrief = tasks.Capture("Build the importer.");
        var otherBrief = tasks.Capture("Build the exporter.");
        using var coding = await host.OpenTaskSessionAsync(codingBrief, ct);
        using var other = await host.OpenTaskSessionAsync(otherBrief, ct);
        var ordinals = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var (scope, brief) in new[] { (coding, codingBrief), (other, otherBrief) })
        {
            await scope.RecordAsync(Row($"task-run:{scope.SessionId}:{SceneKind.SessionStarted}", SceneKind.SessionStarted, scope.SessionId,
                new { Task = new { id = brief.TaskId } }), ct);
            var at = DateTimeOffset.UtcNow;
            var run = "controlled-standing-run-" + scope.SessionId["session:".Length..];
            await scope.RecordAsync(Row(SceneEventValidation.CliFrameSourceId(run, 1, SceneKind.HarnessObserved), SceneKind.HarnessObserved,
                scope.SessionId, new
                {
                    Cli = new { protocol = "claude-code-stream-json-v1", run, ordinal = 1, receivedAt = at, frameDigest = Digest('1'),
                        frameBytes = 50, type = "system", subtype = "init", nativeSessionId = Native(scope) }
                }, at), ct);
            ordinals[scope.SessionId] = 1;
        }
        const string planVersion = "overseer-standing-plan";
        await store.RecordAsync(Row("fixture-standing-plan", SceneKind.FileWritten, coding.SessionId,
                new { Artifact = new { id = planVersion, path = OverseerPlanFollowUp.PlanPath, digest = Digest('a') } }),
            new(Workspace, coding.SessionId, HarnessId.ClaudeCode, "fixture-evidence", Observed.Observed, EventCapabilities.Files), ct);

        // Nothing is in force yet: no message names a grant, and there is nothing to take back or stop.
        const string invented = "host:overseer-permission:00000000000000000000000000000001";
        await Refuses(() => Send(coding, codingBrief, Draft(Guid.NewGuid(), 1, invented, 3)), MindStoreError.Conflict);
        await Refuses(() => permissions.SaveAsync(permissions.CaptureRevocation(invented), ct), MindStoreError.Conflict);

        // Only the host's permission owner records a permission: the same act under another owner stays raw-only.
        var forged = permissions.CaptureGrant(OverseerPermissionEvent.Here, 10, null);
        var raw = await store.RecordAsync(ForgedEvent(forged), new(Workspace, null, HarnessId.None, SessionCommandEvent.Owner, Observed.Observed,
            EventCapabilities.TaskLifecycle | EventCapabilities.HostIdentity), ct);
        Assert.Equal(ProjectionDisposition.RawOnly, raw.Metadata.Projection);
        Assert.Equal(0, await CountAsync("MATCH (p:OverseerPermission) RETURN count(p) AS n"));

        // The general settings: the workspace's first permission fact, recorded once.
        var general = await permissions.SaveAsync(permissions.CaptureGrant(OverseerPermissionEvent.General, 3, null), ct);
        await Refuses(() => permissions.SaveAsync(permissions.CaptureGrant(OverseerPermissionEvent.General, 3, null), ct), MindStoreError.Conflict);
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() =>
            permissions.CaptureGrant(OverseerPermissionEvent.General, 3, general.Event.SourceId)).Error);

        // Under it, a message with no click names the grant and its cap: one permission for each session, never past the cap.
        var codingPermission = Guid.NewGuid();
        var grant = general.Event.SourceId;
        await Refuses(() => Send(coding, codingBrief, Draft(codingPermission, 1, grant, 5)), MindStoreError.Conflict);
        for (var ordinal = 1; ordinal <= 3; ordinal++)
            await SendAndFinish(coding, codingBrief, Draft(codingPermission, ordinal, grant, 3));
        Assert.Equal(MindStoreError.InvalidInput, Assert.Throws<MindStoreException>(() =>
            tasks.CaptureOverseerPlanFollowUp(codingBrief.TaskId, coding.SessionId, Draft(codingPermission, 4, grant, 3))).Error);
        await Refuses(() => Send(coding, codingBrief, Draft(Guid.NewGuid(), 1, grant, 3)), MindStoreError.Conflict);

        // The narrowest word: the owner stops the Overseer for the other session, once; the grant stays in force for the rest.
        var otherPermission = Guid.NewGuid();
        await SendAndFinish(other, otherBrief, Draft(otherPermission, 1, grant, 3));
        await permissions.SaveAsync(permissions.CaptureSessionStop(other.SessionId, grant), ct);
        await Refuses(() => permissions.SaveAsync(permissions.CaptureSessionStop(other.SessionId, grant), ct), MindStoreError.Conflict);
        await Refuses(() => Send(other, otherBrief, Draft(otherPermission, 2, grant, 3)), MindStoreError.Conflict);
        await Refuses(() => permissions.SaveAsync(permissions.CaptureSessionStop("session:" + new string('f', 32), grant), ct), MindStoreError.NotFound);
        // A stop names the grant in force, not an earlier one.
        await Refuses(() => permissions.SaveAsync(permissions.CaptureSessionStop(coding.SessionId, invented), ct), MindStoreError.Conflict);

        // Take back: the grant ends, its messages stop, and the general default is never applied here again.
        var revoked = await permissions.SaveAsync(permissions.CaptureRevocation(grant), ct);
        await Refuses(() => Send(other, otherBrief, Draft(Guid.NewGuid(), 1, grant, 3)), MindStoreError.Conflict);
        await Refuses(() => permissions.SaveAsync(permissions.CaptureRevocation(revoked.Event.SourceId), ct), MindStoreError.Conflict);
        await Refuses(() => permissions.SaveAsync(permissions.CaptureGrant(OverseerPermissionEvent.General, 3, null), ct), MindStoreError.Conflict);
        await Refuses(() => permissions.SaveAsync(permissions.CaptureSessionStop(coding.SessionId, grant), ct), MindStoreError.Conflict);

        // Given again here, with its own cap: a new grant, read against the latest fact; a stale one is refused.
        var again = await permissions.SaveAsync(permissions.CaptureGrant(OverseerPermissionEvent.Here, 2, revoked.Event.SourceId), ct);
        await Refuses(() => permissions.SaveAsync(permissions.CaptureGrant(OverseerPermissionEvent.Here, 4, revoked.Event.SourceId), ct), MindStoreError.Conflict);
        // The grant that was taken back admits nothing more, whatever the session.
        await Refuses(() => Send(coding, codingBrief, Draft(Guid.NewGuid(), 1, grant, 3)), MindStoreError.Conflict);
        var fresh = Guid.NewGuid();
        await SendAndFinish(other, otherBrief, Draft(fresh, 1, again.Event.SourceId, 2));
        await SendAndFinish(other, otherBrief, Draft(fresh, 2, again.Event.SourceId, 2));

        // A permission given in the window for one session still works beside it, with the cap you chose, the same for each message.
        var once = Guid.NewGuid();
        await SendAndFinish(coding, codingBrief, Draft(once, 1, null, 7));
        await Refuses(() => Send(coding, codingBrief, Draft(once, 2, null, 5)), MindStoreError.Conflict);
        await SendAndFinish(coding, codingBrief, Draft(once, 2, null, 7));

        var (facts, _, _) = await process.Driver.ExecutableQuery("""
            MATCH (:Workspace {id:$workspace})-[:HAS_OVERSEER_PERMISSION]->(p:OverseerPermission)<-[:RECORDS]-(:SceneEvent)
            RETURN p.level AS level,p.granted AS granted,p.origin AS origin,p.cap AS cap,p.session AS session ORDER BY p.sequence
            """).WithParameters(new { workspace = Workspace }).ExecuteAsync(ct);
        Assert.Equal(new[] { "workspace:True:general:3:", "session:False:::" + other.SessionId, "workspace:False:::", "workspace:True:here:2:" },
            facts.Select(row => string.Join(':', row["level"].As<string>(), row["granted"].As<bool>(), row["origin"].As<string?>(),
                row["cap"].As<long?>(), row["session"].As<string?>())));
        var (commands, _, _) = await process.Driver.ExecutableQuery("""
            MATCH (s:Session)-[:HAS_COMMAND]->(c:SessionCommand) WHERE c.overseerPermission IS NOT NULL
            RETURN s.id AS session,c.overseerGrant AS grant,c.overseerCap AS cap ORDER BY c.sequence
            """).ExecuteAsync(ct);
        Assert.Equal(new (string, string?, long)[] { (coding.SessionId, grant, 3L), (coding.SessionId, grant, 3L), (coding.SessionId, grant, 3L), (other.SessionId, grant, 3L),
                (other.SessionId, again.Event.SourceId, 2L), (other.SessionId, again.Event.SourceId, 2L), (coding.SessionId, null, 7L),
                (coding.SessionId, null, 7L) },
            commands.Select(row => (row["session"].As<string>(), row["grant"].As<string?>(), row["cap"].As<long>())));

        OverseerPlanFollowUp Draft(Guid permission, int ordinal, string? grantSource, int cap) =>
            new(planVersion, [1, 2], "Write the importer", [], permission, true, ordinal) { Grant = grantSource, Cap = cap };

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

        async Task<long> CountAsync(string query) =>
            (await process.Driver.ExecutableQuery(query).ExecuteAsync(ct)).Result.Single()["n"].As<long>();

        static SceneEvent ForgedEvent(OverseerPermissionAttempt attempt) => new(0, attempt.SourceId, DateTimeOffset.UtcNow, Workspace, null,
            HarnessId.None, SceneKind.OverseerPermissionChanged, Observed.Observed, JsonSerializer.SerializeToElement(new
            {
                overseerPermissionProtocol = OverseerPermissionEvent.Protocol, level = OverseerPermissionEvent.Workspace, granted = true,
                origin = OverseerPermissionEvent.Here, cap = 10, previous = (string?)null
            }));

        static string Native(WorkspaceTaskSession scope) => "native-" + scope.SessionId["session:".Length..];

        static string Digest(char value) => "sha256:" + new string(value, 64);

        static SceneEvent Row(string source, SceneKind kind, string? session, object payload, DateTimeOffset? at = null) =>
            new(0, source, at ?? DateTimeOffset.UtcNow, Workspace, session, HarnessId.ClaudeCode,
                kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
    }
}
