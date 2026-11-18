using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class EnteredResetBalanceTests
{
    private static SceneEvent Entry(string kind = "weekly", long? count = 2, DateTimeOffset? at = null)
    {
        var capturedAt = at ?? DateTimeOffset.UtcNow;
        return new(0, "host:reset-balance:" + Guid.NewGuid().ToString("N"), capturedAt, "checkpoint-lab", null,
            HarnessId.ClaudeCode, SceneKind.SettingsChanged, Observed.Observed,
            JsonSerializer.SerializeToElement(new { resetBalanceProtocol = "claude-user-reset-v1", ResetBalance = new
                { kind, count, expiry = "not-reported", expiresAt = (DateTimeOffset?)null, basis = "user-entered", enteredAt = capturedAt } }));
    }
    private static EventContext Context(EventCapabilities capabilities = EventCapabilities.EnteredResetBalances | EventCapabilities.HostIdentity,
        string owner = "constellate-reset-balances") => new("checkpoint-lab", null, HarnessId.ClaudeCode, owner, Observed.Observed, capabilities);
    private static Task<RecordedEvent> Save(TestStore f, SceneEvent entry) => f.Store.RecordAsync(entry, Context(), default);

    private static async Task<long> StoryNodes(IDriver driver)
    {
        var (rows, _, _) = await driver.ExecutableQuery("MATCH (n) WHERE n:Workspace OR n:Task OR n:Harness OR n:Session OR n:Decision OR n:Revision OR n:Packet OR n:Artifact OR n:Check OR n:Interaction RETURN count(n) AS total").ExecuteAsync();
        return Assert.Single(rows)["total"].As<long>();
    }

    [Fact]
    public async Task CanonicalEntriesKeepHistoryAndReopenAfterOwnedProcessRestart()
    {
        var f = await TestStore.StartAsync(bootstrap: true); var disposed = false;
        try
        {
            var nodes = await StoryNodes(f.Driver);
            var first = await Save(f, Entry(count: long.MaxValue));
            var zero = await Save(f, Entry("fable", 0));
            var later = await Save(f, Entry(count: 1, at: first.Event.At.AddHours(-1)));
            var cleared = await Save(f, Entry(count: null));
            var raw = Entry(count: 999) with { SourceId = "external:claim" };
            var ignored = await f.Store.RecordAsync(raw, Context(EventCapabilities.None, "observer"), default);
            Assert.Equal(ProjectionDisposition.RawOnly, ignored.Metadata.Projection);
            Assert.All(new[] { first, zero, later, cleared }, item =>
            { Assert.Equal(ProjectionDisposition.Applied, item.Metadata.Projection); Assert.Equal(ExportStatus.NotApplicable, item.Metadata.Export); });
            Assert.True(later.Metadata.Late);
            Assert.Equal(nodes, await StoryNodes(f.Driver));
            var expected = new[] { first, zero, later, cleared, ignored };
            var directory = Path.Combine(f.Directory, ".relate", "store");
            await f.DisposeAsync(); disposed = true;
            await using var reopenedProcess = await RelateProcess.StartAsync(new(f.BinaryPath, directory));
            await using var reopened = await RelateMindStore.OpenAsync(reopenedProcess.Driver, new("checkpoint-lab"));
            var page1 = await reopened.ReadEventsAsync(0, 2, default);
            var page2 = await reopened.ReadEventsAsync(page1.NextAfterSeq!.Value, 100, default);
            var actual = page1.Items.Concat(page2.Items).ToArray();
            Assert.Equal(expected.Select(item => item.Receipt), actual.Select(item => item.Receipt));
            Assert.Equal(expected.Select(item => SceneEventJson.Serialize(item.Event)), actual.Select(item => SceneEventJson.Serialize(item.Event)));
            Assert.Equal(expected.Select(item => item.Metadata), actual.Select(item => item.Metadata));
            Assert.Equal(nodes, await StoryNodes(reopenedProcess.Driver));
            Assert.Empty(await reopened.ListDecisionsAsync(null, default));
        }
        finally { if (!disposed) await f.DisposeAsync(); }
    }

    [Fact]
    public async Task DuplicateReceiptsRequireCurrentAuthorityAndChangedContentConflicts()
    {
        await using var f = await TestStore.StartAsync(bootstrap: true);
        var entry = Entry(); var first = await Save(f, entry);
        Assert.Equal(first.Receipt, (await Save(f, entry)).Receipt);
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() =>
            f.Store.RecordAsync(entry, Context(EventCapabilities.HostIdentity), default))).Error);
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() =>
            f.Store.RecordAsync(entry, Context(owner: "other"), default))).Error);
        var changed = Entry(count: 3, at: entry.At) with { SourceId = entry.SourceId };
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() => Save(f, changed))).Error);
        Assert.Single((await f.Store.ReadEventsAsync(0, 100, default)).Items);
    }

    [Fact]
    public async Task RawReceiptCannotUpgradeAndMissingWorkspaceCommitsNothing()
    {
        await using (var f = await TestStore.StartAsync(bootstrap: true))
        {
            var entry = Entry();
            var raw = await f.Store.RecordAsync(entry, Context(EventCapabilities.HostIdentity), default);
            Assert.Equal(ProjectionDisposition.RawOnly, raw.Metadata.Projection);
            Assert.Equal(ProjectionDisposition.RawOnly, (await Save(f, entry)).Metadata.Projection);
            Assert.Single((await f.Store.ReadEventsAsync(0, 100, default)).Items);
        }
        await using var uninitialized = await TestStore.StartAsync();
        Assert.Equal(MindStoreError.NotFound, (await Assert.ThrowsAsync<MindStoreException>(() => Save(uninitialized, Entry()))).Error);
        Assert.Empty((await uninitialized.Store.ReadEventsAsync(0, 100, default)).Items);
    }
}
