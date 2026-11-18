using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ControlledHandoverUsesRealGitRelateMcpAndExactTaskGoalThenReadOnlyReplay(bool wrongGoal)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2)); var ct = deadline.Token;
        const string task = "task:opaque:handover"; const string goal = "Resume the selected opaque task safely.";
        var root = RepositoryRoot(); var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        await File.WriteAllTextAsync(repository.PathFor("task.txt"), "Controlled hand-over fixture.\n", ct);
        await repository.GitAsync("add", "--", "task.txt");
        await repository.GitAsync("-c", "user.name=Controlled test", "-c", "user.email=controlled@example.invalid", "-c", "commit.gpgsign=false", "commit", "--no-verify", "-m", "Controlled hand-over baseline");
        var bootstrap = new WorkspaceBootstrap("Controlled hand-over", [new(task, goal)], [new(HarnessId.Copilot, "GitHub Copilot"), new(HarnessId.ClaudeCode, "Claude Code")]);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/live-store")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct);
        var donor = new SceneEvent(0, "host:controlled-donor-start", DateTimeOffset.UtcNow, Workspace, "donor", HarnessId.Copilot,
            SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { role = "Controlled donor", Task = new { id = task } }));
        await store.RecordAsync(donor, new(Workspace, donor.Session, donor.Harness, "controlled-fixture", Observed.Observed,
            EventCapabilities.Lifecycle | EventCapabilities.HostIdentity), ct);
        await store.ProposeRevisionAsync(new(Workspace, "donor"), "controlled.rule", "First controlled rule.", [], ct);
        await using var host = await MindHost.StartAsync(store, new(Workspace,
            [new(Token("handover-donor"), "handover-donor", "donor", HarnessId.Copilot, canUseTools: true),
             new(Token("handover-target"), "handover-target", "recipient", HarnessId.ClaudeCode, canUseTools: true)])
        { Handoff = new(repository.Workspace, task, wrongGoal ? "A different task goal." : goal, "handover-target", ["donor"], _ => true) }, ct);
        var service = host.Handoffs!;
        var captured = await service.CaptureAsync("donor", "", ct: ct);
        if (wrongGoal)
        {
            await Assert.ThrowsAsync<MindStoreException>(() => service.AuthorizeAsync(captured, ct));
            Assert.DoesNotContain((await store.ReadEventsAsync(0, 100, ct)).Items, item => item.Event.Kind == SceneKind.HandoffRequested);
            Assert.Equal(HandoffPhase.Prepared, service.Status.Phase);
            return;
        }
        var authorized = await service.AuthorizeAsync(captured, ct);
        Assert.Equal(authorized.Receipt, (await service.AuthorizeAsync(captured, ct)).Receipt);
        await service.AdmitLaunchAsync(captured, ct);
        // Controlled callbacks exercise this protocol; no native harness or physical user is claimed.
        await service.ObserveStartedAsync(captured, DateTimeOffset.UtcNow, ct);
        await using var target = await McpAgent.StartAsync(host.Address, "handover-target", ct);
        Assert.Equal(new[] { "read_decision", "read_handover" }, (await target.ToolNamesAsync(ct)).Order(StringComparer.Ordinal));
        var context = await target.ToolAsync<HandoffContext>("read_handover", new { task }, ct);
        Assert.Equal(goal, context.Handoff.GetProperty("goal").GetString());
        Assert.Equal("", context.Handoff.GetProperty("note").GetString());
        Assert.Equal(new[] { "controlled.rule" }, context.RequiredKeys);
        var packet = await target.ToolAsync<Packet>("read_decision", new { key = "controlled.rule" }, ct);
        var (before, _, _) = await process.Driver.ExecutableQuery("MATCH ()-[r:HANDED_TO]->() RETURN count(r) AS count").ExecuteAsync(ct);
        Assert.Equal(0L, Assert.Single(before)["count"].As<long>());
        var linked = await service.ConfirmNativeReadsAsync(captured, context.ContextSourceId, [new("controlled.rule", packet.Id)], ct);
        Assert.Equal(linked.Receipt, (await service.ConfirmNativeReadsAsync(captured, context.ContextSourceId, [new("controlled.rule", packet.Id)], ct)).Receipt);
        await service.ObserveEndedAsync(captured, DateTimeOffset.UtcNow, ct);
        var records = (await store.ReadEventsAsync(0, 100, ct)).Items;
        Assert.Single(records, item => item.Event.Kind == SceneKind.SessionContinued);
        Assert.All(records.Where(item => item.Event.Payload.TryGetProperty("handoverProtocol", out _)), item => Assert.Equal(ExportStatus.NotApplicable, item.Metadata.Export));
        using var recipientHttp = Client(host.Address, "handover-target");
        using var noStart = await recipientHttp.PostAsJsonAsync("tools/start_handover", new { task }, SceneEventJson.Options, ct);
        Assert.Equal(HttpStatusCode.Forbidden, noStart.StatusCode);
        await using var replayProcess = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/replay-store")), ct);
        await using var replay = await RelateMindStore.OpenAsync(replayProcess.Driver, new(Workspace, Replay: true, Bootstrap: bootstrap), ct);
        var restored = await RecordingReplay.LoadRecordedAsync(replay, Workspace, records, ct);
        Assert.Equal(records.Select(item => SceneEventJson.Serialize(item.Event)), restored.Select(item => SceneEventJson.Serialize(item.Event)));
        Assert.Equal(records.Select(item => item.Metadata.Projection), restored.Select(item => item.Metadata.Projection));
        var (after, _, _) = await replayProcess.Driver.ExecutableQuery("MATCH ()-[r:HANDED_TO]->() RETURN count(r) AS count").ExecuteAsync(ct);
        Assert.Equal(1L, Assert.Single(after)["count"].As<long>());
        output.WriteLine("Controlled callbacks: real Git/Relate/HTTP/MCP, exact goal, own packet, one hand-over link and read-only recorded replay. Native model/UI/human typing not run.");
    }
}
