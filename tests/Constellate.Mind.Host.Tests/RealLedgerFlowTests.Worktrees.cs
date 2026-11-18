using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    /// <summary>Test-owned Git/Relate and controlled root callbacks/MCP. No native harness or model claim.</summary>
    [Fact]
    public async Task TwoPhysicalCheckoutsShareOneStoreAndStopOnlyRequestsARealLatestHeadRead()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var repositoryRoot = RepositoryRoot(); var binary = FindBinary(repositoryRoot);
        var ownedBase = Path.Combine(repositoryRoot, ".relate", "worktrees", "host"); Directory.CreateDirectory(ownedBase);
        await using var repo = await WorkspaceInitializationTests.Repository.CreateAsync(ownedBase);
        await repo.GitAsync("-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "commit", "--quiet", "--allow-empty", "-m", "controlled worktrees");
        var linked = Path.Combine(repo.Root, "feature"); await repo.GitAsync("worktree", "add", "--quiet", "-b", "feature", linked);
        var at = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(5.5));
        var firstBinding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, repo.Workspace, at, ct);
        var secondBinding = await WorktreeObservationBinding.DiscoverAsync(repo.Workspace, linked, at.AddSeconds(1), ct);
        var one = WorktreeSource("checkout-one", "worktree-root-one", "native-one", firstBinding);
        var two = WorktreeSource("checkout-two", "worktree-root-two", "native-two", secondBinding);
        var closed = WorktreeSource("checkout-closed", "closed-without-checkout", "native-closed", firstBinding);
        var options = WorktreeOptions(repo.Workspace, one, two, closed);
        var bootstrap = new WorkspaceBootstrap("Controlled shared worktree store", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        var directory = repo.PathFor(".relate/owned-store");
        RecordedEvent original; IReadOnlyList<RecordedEvent> recording; string child;
        await using (var process = await RelateProcess.StartAsync(new(binary, directory), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        await using (var host = await MindHost.StartAsync(store, options, ct))
        {
            using var lifeOne = Client(host.Address, "worktree-life-one");
            using var lifeTwo = Client(host.Address, "worktree-life-two");
            await HostFixture.PostAsync<RecordedEvent>(lifeOne, "events", WorktreeRootEvent("one-start", one.Session!, SceneKind.SessionStarted));
            await HostFixture.PostAsync<RecordedEvent>(lifeTwo, "events", WorktreeRootEvent("two-start", two.Session!, SceneKind.SessionStarted));
            original = await host.ObserveWorktreeAsync(one, ct);
            var observedTwo = await host.ObserveWorktreeAsync(two, ct);
            Assert.NotEqual(firstBinding.Snapshot.Id, secondBinding.Snapshot.Id); Assert.Equal(firstBinding.Snapshot.Repository, secondBinding.Snapshot.Repository);
            Assert.Equal(ProjectionDisposition.Applied, original.Metadata.Projection); Assert.Equal(ProjectionDisposition.Applied, observedTwo.Metadata.Projection);
            await repo.GitAsync("-C", linked, "branch", "-m", "changed-after-observation");
            Assert.Equal(observedTwo.Receipt, (await host.ObserveWorktreeAsync(two, ct)).Receipt);

            await using var mindOne = await McpAgent.StartAsync(host.Address, "worktree-mind-one", ct);
            await using var mindTwo = await McpAgent.StartAsync(host.Address, "worktree-mind-two", ct);
            var r1 = await mindOne.ToolAsync<Revision>("propose_revision", new { key = "worktree.rule", text = "Controlled initial assumption.", evidence = Array.Empty<object>() }, ct);
            await mindOne.ToolAsync<Packet>("read_decision", new { key = "worktree.rule" }, ct);
            await mindTwo.ToolAsync<Packet>("read_decision", new { key = "worktree.rule" }, ct);
            const string exact = "  Keep the exact shared correction.\r\nNo notification is a delivery.  ";
            var approved = await host.Composer.ApproveAsync(r1.Id, "worktree-human-words", exact, DateTimeOffset.UtcNow, ct);
            Assert.NotEqual(r1.Id, approved.Id);
            Assert.Equal(2, (await store.FindStaleAsync("worktree.rule", ct)).Count);
            var before = await AllEventsAsync(store, ct);
            using var stopOne = Client(host.Address, one.Owner); using var stopTwo = Client(host.Address, two.Owner);
            var notification = await HostFixture.PostAsync<JsonElement>(stopOne, "hooks/claude/stop", RootStop("native-one"));
            Assert.Equal("block", notification.GetProperty("decision").GetString());
            Assert.Contains("[\"worktree.rule\"]", notification.GetProperty("reason").GetString());
            Assert.DoesNotContain(exact, notification.ToString()); Assert.DoesNotContain(approved.Id, notification.ToString());
            Assert.Equal(notification.GetRawText(), (await HostFixture.PostAsync<JsonElement>(stopOne, "hooks/claude/stop", RootStop("native-one"))).GetRawText());
            Assert.Equal("{}", (await HostFixture.PostAsync<JsonElement>(stopTwo, "hooks/claude/stop", RootStop("native-two", active: true))).GetRawText());
            Assert.Equal(before.Select(item => item.Receipt), (await AllEventsAsync(store, ct)).Select(item => item.Receipt));
            Assert.Equal(2, (await store.FindStaleAsync("worktree.rule", ct)).Count);

            // Only this actual subsequent MCP read supplies the head/words and clears this root's stale delivery.
            var delivered = await mindTwo.ToolAsync<Packet>("read_decision", new { key = "worktree.rule" }, ct);
            Assert.Equal(approved.Id, Assert.Single(delivered.Includes).Id); Assert.Equal(exact, delivered.Includes[0].Text);
            Assert.Equal(one.Session, Assert.Single(await store.FindStaleAsync("worktree.rule", ct)).Session);
            Assert.Equal("{}", (await HostFixture.PostAsync<JsonElement>(stopTwo, "hooks/claude/stop", RootStop("native-two"))).GetRawText());

            // Actual derived-member and ended-root Store guards remain authoritative for in-process observation.
            var hook = new { invocationId = "worktree-child", nativeRootId = "native-one", @event = "SubagentStart", nativeAgentId = "controlled-child", observedAt = DateTimeOffset.UtcNow };
            var group = await HostFixture.PostAsync<ClaudeSubagentObservationReceipt>(stopOne, "hooks/claude/subagents", hook);
            child = group.Observation.Event.Payload.GetProperty("Member").GetProperty("id").GetString()!;
            await HostFixture.PostAsync<RecordedEvent>(lifeOne, "events", WorktreeRootEvent("one-end", one.Session!, SceneKind.SessionEnded));
            using var ended = await stopOne.PostAsJsonAsync("hooks/claude/stop", RootStop("native-one"));
            Assert.Equal(HttpStatusCode.Conflict, ended.StatusCode);
            Assert.Equal(original.Receipt, (await host.ObserveWorktreeAsync(one, ct)).Receipt);
            using var closedLife = Client(host.Address, "worktree-life-closed");
            await HostFixture.PostAsync<RecordedEvent>(closedLife, "events", WorktreeRootEvent("closed-start", closed.Session!, SceneKind.SessionStarted));
            await HostFixture.PostAsync<RecordedEvent>(closedLife, "events", WorktreeRootEvent("closed-end", closed.Session!, SceneKind.SessionEnded));
            Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() => host.ObserveWorktreeAsync(closed, ct))).Error);
            recording = await AllEventsAsync(store, ct);
        }
        // Reopen exactly the same native store and original immutable observation; no second live owner/store.
        var childSource = WorktreeSource("checkout-child", child, "native-child", firstBinding);
        await using (var process = await RelateProcess.StartAsync(new(binary, directory), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        await using (var host = await MindHost.StartAsync(store, WorktreeOptions(repo.Workspace, one, two, childSource), ct))
        {
            Assert.Equal(original.Receipt, (await host.ObserveWorktreeAsync(one, ct)).Receipt);
            Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() => host.ObserveWorktreeAsync(childSource, ct))).Error);
            Assert.Equal(recording.Select(item => item.Receipt), (await AllEventsAsync(store, ct)).Select(item => item.Receipt));
        }
        await using (var process = await RelateProcess.StartAsync(new(binary, repo.PathFor(".relate/replay-store")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct))
        {
            var replayed = await RecordingReplay.LoadRecordedAsync(store, Workspace, recording, ct);
            Assert.Equal(recording.Select(item => item.Metadata.Projection), replayed.Select(item => item.Metadata.Projection));
            Assert.Equal(2, replayed.Count(item => item.Event.Kind == SceneKind.WorktreeObserved && item.Metadata.Projection == ProjectionDisposition.Applied));
        }
        output.WriteLine("Controlled Git/common home + one Relate owner: immutable worktrees, Stop/no writes, actual MCP replacement delivery, closed/child guards, restart/replay.");
    }

    private static SourceRegistration WorktreeSource(string owner, string session, string native, WorktreeObservationBinding binding) =>
        new(Token(owner), owner, session, HarnessId.ClaudeCode)
        { WorktreeObserver = binding, ClaudeRootStop = new(native), SubagentObserver = new(native, binding.Snapshot.ObservedAt) };
    private static MindHostOptions WorktreeOptions(string home, params SourceRegistration[] observers) => new(Workspace,
        [.. observers,
         new(Token("worktree-life-one"), "worktree-life-one", "worktree-root-one", HarnessId.ClaudeCode, EventCapabilities.Lifecycle),
         new(Token("worktree-life-two"), "worktree-life-two", "worktree-root-two", HarnessId.ClaudeCode, EventCapabilities.Lifecycle),
         new(Token("worktree-life-closed"), "worktree-life-closed", "closed-without-checkout", HarnessId.ClaudeCode, EventCapabilities.Lifecycle),
         new(Token("worktree-mind-one"), "worktree-mind-one", "worktree-root-one", HarnessId.ClaudeCode, canUseTools: true),
         new(Token("worktree-mind-two"), "worktree-mind-two", "worktree-root-two", HarnessId.ClaudeCode, canUseTools: true)])
        { WorktreeHome = home, ComposerHarness = HarnessId.ClaudeCode };
    private static object RootStop(string nativeRootId, bool active = false) => new { nativeRootId, hook_event_name = "Stop", stop_hook_active = active };
    private static SceneEvent WorktreeRootEvent(string source, string session, SceneKind kind) =>
        new(0, source, DateTimeOffset.UtcNow, Workspace, session, HarnessId.ClaudeCode, kind, Observed.Reported, JsonSerializer.SerializeToElement(new { }));
}
