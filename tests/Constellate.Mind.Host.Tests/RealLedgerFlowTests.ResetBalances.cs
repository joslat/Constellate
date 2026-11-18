using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    [Fact]
    public async Task RecordedResetBalancesRestoreOnlyInFactoryReplayAndPreserveRawDisposition()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token; var root = RepositoryRoot(); var binary = FindBinary(root);
        var directory = Path.Combine(root, ".relate", "reset-replay-tests", Guid.NewGuid().ToString("N"));
        await using var process = await RelateProcess.StartAsync(new(binary, Path.Combine(directory, "live")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace,
            Bootstrap: new("Controlled reset replay", [], [])), ct);
        await using var host = await MindHost.StartAsync(store, Options(), ct);
        var first = await host.ResetBalances.SaveAsync(host.ResetBalances.Capture(new("weekly", 2, "not-reported", null)), ct);
        await host.ResetBalances.SaveAsync(host.ResetBalances.Capture(new("fable", 0, "non-expiring", null)), ct);
        await host.ResetBalances.SaveAsync(host.ResetBalances.Capture(new("weekly", null, "not-reported", null)), ct);
        var claim = first.Event with { Seq = 0, SourceId = "external:raw-reset" };
        await store.RecordAsync(claim, new(Workspace, null, HarnessId.ClaudeCode, "external", Observed.Observed, EventCapabilities.None), ct);
        var original = (await store.ReadEventsAsync(0, 100, ct)).Items;
        Assert.Equal(4, original.Count);
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() =>
            RecordingReplay.LoadRecordedAsync(store, Workspace, [first], ct))).Error);
        Assert.Equal(4, (await store.ReadEventsAsync(0, 100, ct)).Items.Count);
        await using var replayProcess = await RelateProcess.StartAsync(new(binary, Path.Combine(directory, "replay")), ct);
        await using var replayStore = await RelateMindStore.OpenAsync(replayProcess.Driver, new(Workspace, Replay: true,
            Bootstrap: new("Controlled reset replay", [], [])), ct);
        var restored = await RecordingReplay.LoadRecordedAsync(replayStore, Workspace, original, ct);
        Assert.Equal(original.Select(item => SceneEventJson.Serialize(item.Event)), restored.Select(item => SceneEventJson.Serialize(item.Event)));
        Assert.Equal(original.Select(item => item.Metadata.Projection), restored.Select(item => item.Metadata.Projection));
        Assert.Equal(ProjectionDisposition.RawOnly, restored[^1].Metadata.Projection);
        Assert.Empty(await replayStore.ListDecisionsAsync(null, ct));
    }
}
