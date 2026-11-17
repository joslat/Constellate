using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class ReviewRegressionTests
{
    [Fact]
    public async Task VaultRecoveryCannotConfuseDeletedNotesWithTheirBytesAppendedToConfiguration()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var candidate = await Assumption(fixture, "Initial.");
        var at = DateTimeOffset.UtcNow;
        var words = Event(SceneKind.TurnEnded, new { Interaction = new { id = "vault-words", author = "you", text = "Actual sentence.", at } }, at: at);
        await fixture.Store.RecordAsync(words, Context(words, EventCapabilities.Words | EventCapabilities.ComposerWords), default);
        await fixture.Store.ApproveRevisionAsync(candidate.Id, new("vault-words"), default);
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(ExportStatus.Succeeded, approval.Metadata.Export);
        var root = Path.Combine(fixture.Directory, ".mind"); var ignore = Path.Combine(root, ".gitignore");
        using var collapsed = new MemoryStream();
        await collapsed.WriteAsync(await File.ReadAllBytesAsync(ignore));
        var files = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(path => !Path.GetRelativePath(root, path).StartsWith(".cypherlite", StringComparison.Ordinal) && path != ignore)
            .OrderBy(path => Path.GetRelativePath(root, path), StringComparer.Ordinal).ToArray();
        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            await collapsed.WriteAsync(Encoding.UTF8.GetBytes(Path.GetRelativePath(root, file).Replace('\\', '/') + "\0"));
            await collapsed.WriteAsync(await File.ReadAllBytesAsync(file)); File.Delete(file);
        }
        var retained = collapsed.ToArray(); await File.WriteAllBytesAsync(ignore, retained);
        await fixture.Driver.ExecutableQuery("MATCH (e:SceneEvent {sourceId:$id}) SET e.export='pending'").WithParameters(new { id = approval.Event.SourceId }).ExecuteAsync();
        await fixture.Store.RecoverExportsAsync();
        Assert.Equal(ExportStatus.Conflict, (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        Assert.Equal(retained, await File.ReadAllBytesAsync(ignore));
        Assert.All(files, file => Assert.False(File.Exists(file)));
    }

    [Fact]
    public async Task ReplayRetryCannotChangePreservedSequence()
    {
        await using var fixture = await TestStore.StartAsync(replay: true);
        var observed = Event(SceneKind.UsageRead, new { }) with { Seq = 1 };
        var context = Context(observed, EventCapabilities.None);
        var first = await fixture.Store.RecordAsync(observed, context, default);
        Assert.Equal(first.Receipt, (await fixture.Store.RecordAsync(observed, context, default)).Receipt);
        var error = await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(observed with { Seq = 2 }, context, default));
        Assert.Equal(MindStoreError.Conflict, error.Error);
        Assert.Single((await fixture.Store.ReadEventsAsync(0, 10, default)).Items);
    }

    private static SceneEvent Event(SceneKind kind, object payload, string? session = null, DateTimeOffset? at = null) =>
        new(0, Guid.NewGuid().ToString("N"), at ?? DateTimeOffset.UtcNow, "checkpoint-lab", session, HarnessId.Copilot,
            kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
    private static EventContext Context(SceneEvent e, EventCapabilities caps) => new(e.Workspace, e.Session, e.Harness, "test-owner", e.How, caps);
    private static async Task<Revision> Assumption(TestStore fixture, string text)
    {
        var start = Event(SceneKind.SessionStarted, new { }, "s1");
        await fixture.Store.RecordAsync(start, Context(start, EventCapabilities.Lifecycle), default);
        return await fixture.Store.ProposeRevisionAsync(new("checkpoint-lab", "s1"), "rule", text, [], default);
    }

    [Fact]
    public async Task RawOnlyStoreCannotRebindToAnotherWorkspace()
    {
        await using var fixture = await TestStore.StartAsync();
        var observed = Event(SceneKind.UsageRead, new { });
        await fixture.Store.RecordAsync(observed, Context(observed, EventCapabilities.None), default);
        var error = await Assert.ThrowsAsync<MindStoreException>(() => RelateMindStore.OpenAsync(fixture.Driver, new("another-workspace")));
        Assert.Equal(MindStoreError.Forbidden, error.Error);
    }

    [Theory]
    [InlineData("decision")]
    [InlineData("interaction-time")]
    public async Task ApprovalAliasCannotChangeImmutableFacts(string changed)
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var candidate = await Assumption(fixture, "Assumed");
        var at = DateTimeOffset.UtcNow;
        var words = Event(SceneKind.TurnEnded, new { Interaction = new { id = "words", author = "you", text = "Exact", at } }, at: at);
        await fixture.Store.RecordAsync(words, Context(words, EventCapabilities.Words | EventCapabilities.ComposerWords), default);
        await fixture.Store.ApproveRevisionAsync(candidate.Id, new("words"), default);
        var original = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Event;
        var payload = JsonNode.Parse(original.Payload.GetRawText())!;
        if (changed == "decision") payload["Decision"]!["key"] = "another-rule";
        else payload["Interaction"]!["at"] = at.AddSeconds(-1).ToString("O");
        var alias = original with { Seq = 0, SourceId = "alias:" + changed, Payload = JsonSerializer.SerializeToElement(payload) };
        var error = await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(alias, Context(alias, EventCapabilities.Approval), default));
        Assert.Equal(MindStoreError.Conflict, error.Error);
    }

    [Fact]
    public async Task DecisionSummaryPreservesFirstLineAndMarksOmittedContent()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await Assumption(fixture, "Literal first line\r\nSecond line must not appear");
        var summary = Assert.Single(await fixture.Store.ListDecisionsAsync(null, default));
        Assert.Equal("Literal first line", summary.Summary);
        Assert.True(summary.Truncated);
    }

    [Fact]
    public async Task IdenticalCheckUnderAnotherSourceIsRawAndChangedCheckConflicts()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await Assumption(fixture, "Assumed");
        var file = Event(SceneKind.FileWritten, new { Artifact = new { id = "a1", path = "test.cs", digest = "authored-test" } }, "s1");
        await fixture.Store.RecordAsync(file, Context(file, EventCapabilities.Files), default);
        var at = DateTimeOffset.UtcNow;
        var check = Event(SceneKind.CheckRecorded, new { Check = new { id = "check", passed = false, at }, Artifact = new { id = "a1" } }, at: at);
        var original = await fixture.Store.RecordAsync(check, Context(check, EventCapabilities.Checks), default);
        var privateRoute = check with { SourceId = "host:check:private-route" };
        var routeRetry = await fixture.Store.RecordAsync(privateRoute, Context(privateRoute, EventCapabilities.Checks | EventCapabilities.HostIdentity), default);
        Assert.Equal(original.Receipt, routeRetry.Receipt);
        var changedBasis = Context(privateRoute, EventCapabilities.Checks | EventCapabilities.HostIdentity) with { NormalizedHow = Observed.Reported };
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(privateRoute, changedBasis, default))).Error);
        var alias = check with { SourceId = "another-observation" };
        var recorded = await fixture.Store.RecordAsync(alias, Context(alias, EventCapabilities.Checks), default);
        Assert.Equal(ProjectionDisposition.RawOnly, recorded.Metadata.Projection);
        Assert.NotEqual(original.Receipt.Id, recorded.Receipt.Id);
        var retry = await fixture.Store.RecordAsync(alias, Context(alias, EventCapabilities.Checks), default);
        Assert.Equal(recorded.Receipt, retry.Receipt);
        Assert.Equal(recorded.Metadata, retry.Metadata);
        Assert.Equal(SceneEventJson.Serialize(recorded.Event), SceneEventJson.Serialize(retry.Event));
        var changed = Event(SceneKind.CheckRecorded, new { Check = new { id = "check", passed = true, at }, Artifact = new { id = "a1" } }, at: at);
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(changed, Context(changed, EventCapabilities.Checks), default))).Error);
    }

    [Fact]
    public async Task ReplayKeepsDistinctRawCheckObservationAndItsSequence()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await Assumption(fixture, "Assumed");
        var file = Event(SceneKind.FileWritten, new { Artifact = new { id = "a1", path = "test.cs", digest = "test" } }, "s1");
        await fixture.Store.RecordAsync(file, Context(file, EventCapabilities.Files), default);
        var at = DateTimeOffset.UtcNow;
        var check = Event(SceneKind.CheckRecorded, new { Check = new { id = "check", passed = false, at }, Artifact = new { id = "a1" } }, at: at);
        await fixture.Store.RecordAsync(check, Context(check, EventCapabilities.Checks), default);
        check = check with { SourceId = "raw-check-alias" };
        await fixture.Store.RecordAsync(check, Context(check, EventCapabilities.Checks), default);
        var original = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items;
        await using var replay = await TestStore.StartAsync(replay: true, bootstrap: true);
        foreach (var row in original)
            await replay.Store.RecordAsync(row.Event, new(row.Event.Workspace, row.Event.Session, row.Event.Harness, "replay", row.Event.How, EventCapabilities.All), default);
        var actual = (await replay.Store.ReadEventsAsync(0, 100, default)).Items;
        Assert.Equal(original.Count, actual.Count);
        Assert.Equal(ProjectionDisposition.RawOnly, actual.Last().Metadata.Projection);
        Assert.Equal(original.Last().Event.Seq, actual.Last().Event.Seq);
    }

    [Fact]
    public async Task OneElementArtifactArrayCanSupersedeExistingVersion()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        await Assumption(fixture, "Assumed");
        var first = Event(SceneKind.FileWritten, new { Artifact = new { id = "a1", path = "test.cs", digest = "test-1" } }, "s1");
        await fixture.Store.RecordAsync(first, Context(first, EventCapabilities.Files), default);
        var second = Event(SceneKind.FileWritten, new { Artifact = new[] { new { id = "a2", path = "test.cs", digest = "test-2" } }, SUPERSEDES = "a1" }, "s1");
        Assert.Equal(ProjectionDisposition.Applied, (await fixture.Store.RecordAsync(second, Context(second, EventCapabilities.Files), default)).Metadata.Projection);
    }

    [Fact]
    public async Task ReplayBootstrapMayOmitWorkspaceScope()
    {
        await using var fixture = await TestStore.StartAsync(replay: true);
        var at = DateTimeOffset.UtcNow;
        var e = Event(SceneKind.SettingsChanged, new
        {
            Workspace = new { id = "checkpoint-lab", name = "Test workspace" },
            Decision = new { key = "rule" }, Revision = new { id = "r1", text = "Assumed", basis = "agent-inferred", at }
        }, at: at) with { Seq = 1 };
        await fixture.Store.RecordAsync(e, Context(e, EventCapabilities.Bootstrap), default);
        Assert.Equal("Assumed", Assert.Single(await fixture.Store.ListDecisionsAsync(null, default)).Head.Text);
    }

    [Fact]
    public async Task UnsupportedMindFilesRemainVisibleAndExportReportsConflict()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var mind = Path.Combine(fixture.Directory, ".mind");
        Directory.CreateDirectory(mind);
        var userFile = Path.Combine(mind, "user-data.txt");
        await File.WriteAllTextAsync(userFile, "Keep this file exactly.");
        var candidate = await Assumption(fixture, "Assumed");
        var at = DateTimeOffset.UtcNow;
        var words = Event(SceneKind.TurnEnded, new { Interaction = new { id = "words", author = "you", text = "Approved", at } }, at: at);
        await fixture.Store.RecordAsync(words, Context(words, EventCapabilities.Words | EventCapabilities.ComposerWords), default);
        await fixture.Store.ApproveRevisionAsync(candidate.Id, new("words"), default);
        Assert.Equal("Keep this file exactly.", await File.ReadAllTextAsync(userFile));
        Assert.Equal(ExportStatus.Conflict, (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        Assert.Equal("Approved", Assert.Single(await fixture.Store.ListDecisionsAsync(null, default)).Head.Text);
    }

    [Fact]
    public async Task GitIgnoreEditsParticipateInExportConflictDetection()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        var candidate = await Assumption(fixture, "Assumed");
        var at = DateTimeOffset.UtcNow;
        var words = Event(SceneKind.TurnEnded, new { Interaction = new { id = "words", author = "you", text = "Approved", at } }, at: at);
        await fixture.Store.RecordAsync(words, Context(words, EventCapabilities.Words | EventCapabilities.ComposerWords), default);
        await fixture.Store.ApproveRevisionAsync(candidate.Id, new("words"), default);
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last();
        Assert.Equal(ExportStatus.Succeeded, approval.Metadata.Export);
        var ignore = Path.Combine(fixture.Directory, ".mind", ".gitignore");
        await File.AppendAllTextAsync(ignore, "user-pattern\n");
        await fixture.Driver.ExecutableQuery("MATCH (e:SceneEvent {sourceId:$source}) SET e.export='pending'").WithParameters(new { source = approval.Event.SourceId }).ExecuteAsync();
        await fixture.Store.RecoverExportsAsync();
        Assert.Equal(ExportStatus.Conflict, (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Last().Metadata.Export);
        Assert.Contains("user-pattern", await File.ReadAllTextAsync(ignore), StringComparison.Ordinal);
    }
}
