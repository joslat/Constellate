using System.Net.Http.Json;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    /// <summary>Controlled hook inputs, real HTTP/Relate/outbox. No native agent or physical root exit is claimed.</summary>
    [Fact]
    public async Task ControlledSubagentHooksPersistRetryAndReplayWithoutInheritingRootRules()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var binary = FindBinary(RepositoryRoot());
        var run = Path.Combine(RepositoryRoot(), ".relate", "subagents", "integration-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(run);
        var outbox = Path.Combine(run, "private-outbox"); CreatePrivateObserverOutbox(outbox);
        var attachedAt = DateTimeOffset.UtcNow;
        var bootstrap = new WorkspaceBootstrap("Controlled observed subagents", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        const string rootSession = "controlled-observed-root", nativeRoot = "controlled-native-root", owner = "controlled-observer";
        MindHostOptions OptionsForObserver() => SubagentObserverOptions(rootSession, nativeRoot, owner, attachedAt);
        SceneEvent RootEvent(string id, SceneKind kind, object payload) => new(0, id, DateTimeOffset.UtcNow,
            Workspace, rootSession, HarnessId.ClaudeCode, kind, Observed.Reported, JsonSerializer.SerializeToElement(payload));
        MemoryStream NativeHook(string kind) => new(JsonSerializer.SerializeToUtf8Bytes(new
        {
            session_id = nativeRoot, hook_event_name = kind, agent_id = "controlled-child", agent_type = kind == "SubagentStart" ? "Explore" : "",
            transcript_path = "SENSITIVE-TRANSCRIPT-PATH", last_assistant_message = "SENSITIVE-ASSISTANT-WORDS"
        }));
        ClaudeSubagentHookInvocation firstInvocation;
        ClaudeSubagentHookReceipt firstReceipt;
        IReadOnlyList<RecordedEvent> original;
        string childId;

        await using (var process = await RelateProcess.StartAsync(new(binary, Path.Combine(run, "store")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        {
            var options = OptionsForObserver();
            await using var host = await MindHost.StartAsync(store, options, ct);
            using var lifecycle = Client(host.Address, "subagent-lifecycle");
            await HostFixture.PostAsync<RecordedEvent>(lifecycle, "events", RootEvent("controlled-root-start", SceneKind.SessionStarted, new { }));
            using var mind = Client(host.Address, "subagent-mind");
            // An ordinary controlled initial assumption, not replay bootstrap or human approval.
            var assumption = await HostFixture.PostAsync<Revision>(mind, "tools/propose_revision",
                new { key = "controlled.subagent.rule", text = "Controlled fixture rule.", evidence = Array.Empty<object>() });
            Assert.True(assumption.IsHead);
            await HostFixture.PostAsync<Packet>(mind, "tools/read_decision", new { key = "controlled.subagent.rule" });

            var hook = new ClaudeSubagentHook(new(new Uri(host.Address, "hooks/claude/subagents"), Workspace, owner,
                rootSession, nativeRoot, attachedAt, Token(owner)), outbox);
            await using (var input = NativeHook("SubagentStart")) firstInvocation = await hook.CaptureAsync(input, ct);
            firstReceipt = await hook.SubmitAsync(firstInvocation.InvocationId, ct);
            Assert.Equal(firstReceipt.Observation.Receipt, (await hook.SubmitAsync(firstInvocation.InvocationId, ct)).Observation.Receipt);
            childId = firstReceipt.Observation.Event.Payload.GetProperty("Member").GetProperty("id").GetString()!;
            await using (var repeatedInput = NativeHook("SubagentStart"))
            {
                var repeated = await hook.CaptureAsync(repeatedInput, ct);
                Assert.NotEqual(firstInvocation.InvocationId, repeated.InvocationId);
                var receipt = await hook.SubmitAsync(repeated.InvocationId, ct);
                Assert.NotEqual(firstReceipt.Observation.Event.SourceId, receipt.Observation.Event.SourceId);
                Assert.Equal(childId, receipt.Observation.Event.Payload.GetProperty("Member").GetProperty("id").GetString());
            }
            await using (var stopInput = NativeHook("SubagentStop"))
            {
                var stopped = await hook.CaptureAsync(stopInput, ct);
                Assert.Null(stopped.AgentType);
                await hook.SubmitAsync(stopped.InvocationId, ct);
            }

            var current = await AllEventsAsync(store, ct);
            Assert.DoesNotContain(current, record => record.Event.Kind == SceneKind.RunEnded);
            Assert.Single(current, record => record.Event.Kind == SceneKind.ToolReturned && record.Event.Session == rootSession);
            var (members, _, _) = await process.Driver.ExecutableQuery("MATCH (r:Run)-[m:HAS_MEMBER]->(s:Session) OPTIONAL MATCH (s)-[:RECEIVED]->(p:Packet) RETURN s.id AS id,s.ended AS ended,m.state AS state,count(p) AS packets").ExecuteAsync(ct);
            var member = Assert.Single(members);
            Assert.Equal(childId, member["id"].As<string>());
            Assert.Equal("stopped", member["state"].As<string>());
            Assert.Null(member["ended"]);
            Assert.Equal(0, member["packets"].As<long>());

            // Explicit controlled owner notification; zero active members above did not end the group.
            await HostFixture.PostAsync<RecordedEvent>(lifecycle, "events", RootEvent("controlled-root-end", SceneKind.SessionEnded, new { }));
            await host.ObserveSubagentRootClosedAsync(options.Sources[0], DateTimeOffset.UtcNow, ct);
            using var observer = Client(host.Address, owner);
            var legacy = await HostFixture.PostAsync<RecordedEvent>(observer, "events",
                RootEvent("controlled-legacy-run", SceneKind.RunStarted, new { Run = new { id = "legacy-group" } }));
            Assert.Equal(ProjectionDisposition.RawOnly, legacy.Metadata.Projection);
            original = await AllEventsAsync(store, ct);
            Assert.Single(original, record => record.Event.Kind == SceneKind.RunStarted && record.Metadata.Projection == ProjectionDisposition.Applied);
            Assert.Single(original, record => record.Event.Kind == SceneKind.RunEnded);
            Assert.All(original, record => Assert.DoesNotContain("SENSITIVE-", SceneEventJson.Serialize(record.Event)));
        }

        await using (var process = await RelateProcess.StartAsync(new(binary, Path.Combine(run, "store")), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace), ct))
        await using (var host = await MindHost.StartAsync(store, OptionsForObserver(), ct))
        {
            // Submit the original retained invocation over HTTP, bypassing the local receipt cache.
            using var observer = Client(host.Address, owner);
            var retried = await HostFixture.PostAsync<ClaudeSubagentHookReceipt>(observer, "hooks/claude/subagents", firstInvocation);
            Assert.Equal(firstReceipt.Group.Receipt, retried.Group.Receipt);
            Assert.Equal(firstReceipt.Observation.Receipt, retried.Observation.Receipt);
            Assert.Equal(original.Select(record => record.Receipt), (await AllEventsAsync(store, ct)).Select(record => record.Receipt));
        }

        await using (var process = await RelateProcess.StartAsync(new(binary, Path.Combine(run, "replay")), ct))
        await using (var replay = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct))
        {
            var restored = await RecordingReplay.LoadRecordedAsync(replay, Workspace, original, ct);
            Assert.Equal(original.Select(record => SceneEventJson.Serialize(record.Event)), restored.Select(record => SceneEventJson.Serialize(record.Event)));
            Assert.Equal(original.Select(record => record.Metadata.Projection), restored.Select(record => record.Metadata.Projection));
            var (members, _, _) = await process.Driver.ExecutableQuery("MATCH (:Run)-[:HAS_MEMBER]->(s:Session) OPTIONAL MATCH (s)-[:RECEIVED]->(p:Packet) RETURN s.id AS id,count(p) AS packets").ExecuteAsync(ct);
            var member = Assert.Single(members);
            Assert.Equal(childId, member["id"].As<string>());
            Assert.Equal(0, member["packets"].As<long>());
        }
    }

    [Fact]
    public async Task ControlledRootCloseBeforeFirstChildSealsObservationAcrossNativeStoreReopen()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token; var binary = FindBinary(RepositoryRoot());
        var storePath = Path.Combine(RepositoryRoot(), ".relate", "subagents", "closed-empty-" + Guid.NewGuid().ToString("N"));
        var attachedAt = DateTimeOffset.UtcNow;
        const string rootSession = "controlled-closed-root", nativeRoot = "controlled-closed-native", owner = "controlled-observer";
        var bootstrap = new WorkspaceBootstrap("Controlled empty observation group", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        var notification = new { invocationId = "controlled-late-invocation", nativeRootId = nativeRoot,
            @event = "SubagentStart", nativeAgentId = "late-child", observedAt = attachedAt, agentType = "Explore" };
        IReadOnlyList<RecordedEvent> sealedRecords;
        RecordedEvent? closed;
        DateTimeOffset closedAt;
        await using (var process = await RelateProcess.StartAsync(new(binary, storePath), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct))
        {
            var options = SubagentObserverOptions(rootSession, nativeRoot, owner, attachedAt);
            await using var host = await MindHost.StartAsync(store, options, ct);
            using var lifecycle = Client(host.Address, "subagent-lifecycle");
            foreach (var kind in new[] { SceneKind.SessionStarted, SceneKind.SessionEnded })
                await HostFixture.PostAsync<RecordedEvent>(lifecycle, "events", new SceneEvent(0, "controlled-empty-" + kind,
                    DateTimeOffset.UtcNow, Workspace, rootSession, HarnessId.ClaudeCode, kind, Observed.Reported, JsonSerializer.SerializeToElement(new { })));
            closedAt = DateTimeOffset.UtcNow;
            // Controlled caller reports closure; no native process or child was launched by this test.
            closed = await host.ObserveSubagentRootClosedAsync(options.Sources[0], closedAt, ct);
            var beforeLateStart = await AllEventsAsync(store, ct);
            using var observer = Client(host.Address, owner);
            using var rejected = await observer.PostAsJsonAsync("hooks/claude/subagents", notification, SceneEventJson.Options, ct);
            Assert.Equal(System.Net.HttpStatusCode.Conflict, rejected.StatusCode);
            Assert.Equal(beforeLateStart.Select(record => record.Receipt), (await AllEventsAsync(store, ct)).Select(record => record.Receipt));
            Assert.NotNull(closed);
            Assert.Equal(ProjectionDisposition.Applied, closed.Metadata.Projection);
            Assert.Equal(closed.Receipt, (await host.ObserveSubagentRootClosedAsync(options.Sources[0], closedAt, ct))!.Receipt);
            var changedTime = await Assert.ThrowsAsync<MindStoreException>(() => host.ObserveSubagentRootClosedAsync(options.Sources[0], closedAt.AddSeconds(1), ct));
            Assert.Equal(MindStoreError.Conflict, changedTime.Error);
            sealedRecords = await AllEventsAsync(store, ct);
            Assert.Single(sealedRecords, record => record.Event.Kind == SceneKind.RunStarted);
            Assert.Single(sealedRecords, record => record.Event.Kind == SceneKind.RunEnded);
            Assert.DoesNotContain(sealedRecords, record => record.Event.Kind is SceneKind.RunMemberStarted or SceneKind.RunMemberEnded);
        }
        await using (var process = await RelateProcess.StartAsync(new(binary, storePath), ct))
        await using (var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace), ct))
        {
            var options = SubagentObserverOptions(rootSession, nativeRoot, owner, attachedAt);
            await using var host = await MindHost.StartAsync(store, options, ct);
            using var observer = Client(host.Address, owner);
            using var rejected = await observer.PostAsJsonAsync("hooks/claude/subagents", notification, SceneEventJson.Options, ct);
            Assert.Equal(System.Net.HttpStatusCode.Conflict, rejected.StatusCode);
            Assert.Equal(closed.Receipt, (await host.ObserveSubagentRootClosedAsync(options.Sources[0], closedAt, ct))!.Receipt);
            Assert.Equal(sealedRecords.Select(record => record.Receipt), (await AllEventsAsync(store, ct)).Select(record => record.Receipt));
        }
    }

    private static MindHostOptions SubagentObserverOptions(string rootSession, string nativeRoot, string owner, DateTimeOffset attachedAt) => new(Workspace,
    [
        new SourceRegistration(Token(owner), owner, rootSession, HarnessId.ClaudeCode)
        { SubagentObserver = new ClaudeSubagentObserverBinding(nativeRoot, attachedAt) },
        new SourceRegistration(Token("subagent-lifecycle"), "subagent-lifecycle", rootSession, HarnessId.ClaudeCode, EventCapabilities.Lifecycle),
        new SourceRegistration(Token("subagent-mind"), "subagent-mind", rootSession, HarnessId.ClaudeCode, canUseTools: true)
    ]);

    private static void CreatePrivateObserverOutbox(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            using var identity = WindowsIdentity.GetCurrent();
            var owner = identity.User ?? throw new InvalidOperationException("A current owner is required.");
            var acl = new DirectorySecurity(); acl.SetOwner(owner); acl.SetAccessRuleProtection(true, false);
            acl.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(path).Create(acl);
        }
        else Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
}
