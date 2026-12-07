using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Store.Relate.Tests;

/// <summary>
/// W5, the memory ladder, against the pinned Relate binary: a personal item copied into a workspace is delivered marked
/// personal; a workspace item with the same key overrides it; an item kept for one task reaches only that task's sessions;
/// and nothing personal or kept for a task is written to <c>.mind/</c>. One statement decides what is delivered.
/// </summary>
public sealed class MemoryLadderTests(ITestOutputHelper output)
{
    private const string Workspace = "checkpoint-lab";
    private const string Key = "testing.style";
    private const string PersonalWords = "I like DRY, KISS and SRP, with unit and integration tests.";
    private const string PersonalRevision = "instance:0123456789abcdef0123456789abcdef";
    private const string PersonalItem = "personal:fedcba9876543210fedcba9876543210";
    private static readonly WorkspaceBootstrap TwoTasks = new("Checkpoint Lab",
        [new("resume-import", "Recover rows"), new("export-summary", "Export the summary")], [new(HarnessId.Copilot, "GitHub Copilot")]);

    [Fact]
    public async Task APersonalItemCopiedIntoThisWorkspaceIsDeliveredMarkedPersonalWithItsHomeIdAndWords()
    {
        await using var fixture = await TestStore.StartAsync(bootstrapMetadata: TwoTasks);
        await Start(fixture, "live-1", "resume-import");
        await Copy(fixture, Key, DecisionKind.Practice, PersonalRevision, PersonalWords);

        var packet = await fixture.Store.ReadDecisionAsync(new(Workspace, "live-1"), Key, default);
        var given = Assert.Single(packet.Includes);
        Assert.Equal((PersonalRevision, PersonalWords, "user-stated", "approved", DecisionKind.Practice, DecisionScope.Personal),
            (given.Id, given.Text, given.Basis, given.State, given.Kind, given.Scope));
        var listed = Assert.Single(await fixture.Store.ListDecisionsAsync("resume-import", default));
        Assert.Equal((Key, DecisionScope.Personal, PersonalRevision), (listed.Key, listed.Head.Scope, listed.Head.Id));
        // The workspace's own list, which nothing delivers from, holds no personal copy.
        Assert.Empty(await fixture.Store.ListDecisionsAsync(null, default));
        // The delivery is recorded like any other: the session received a packet that includes the personal revision.
        Assert.Equal(["live-1 | " + PersonalRevision + " | personal"], await Strings(fixture.Driver, """
            MATCH (s:Session)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(r:Revision) RETURN s.id + ' | ' + r.id + ' | ' + r.scope AS row
            """));

        // The statement itself, run on the store, with its rows.
        var rows = await Deliverable(fixture.Driver, "resume-import");
        output.WriteLine(string.Join("\n", rows));
        Assert.Equal([Key + " | practice | personal | " + PersonalRevision + " | -"], rows);
    }

    [Fact]
    public async Task AWorkspaceItemWithTheSameKeyOverridesThePersonalItemAndANewerCopyReplacesTheEarlierOne()
    {
        await using var fixture = await TestStore.StartAsync(bootstrapMetadata: TwoTasks);
        await Start(fixture, "live-1", "resume-import");
        await Copy(fixture, Key, DecisionKind.Practice, PersonalRevision, PersonalWords);
        var early = await fixture.Store.ReadDecisionAsync(new(Workspace, "live-1"), Key, default);

        // The owner keeps newer words as personal: the copy is replaced and the earlier one is kept behind it.
        const string newer = "instance:11111111111111111111111111111111";
        await Copy(fixture, Key, DecisionKind.Practice, newer, "DRY, KISS and SRP; unit tests for each part.");
        Assert.Equal(newer, Assert.Single((await fixture.Store.ReadDecisionAsync(new(Workspace, "live-1"), Key, default)).Includes).Id);
        Assert.Equal(["superseded"], await Strings(fixture.Driver, "MATCH (r:Revision {id:$id}) RETURN r.state AS row", new { id = PersonalRevision }));
        Assert.Equal([newer + " > " + PersonalRevision], await Strings(fixture.Driver,
            "MATCH (n:Revision)-[:SUPERSEDES]->(o:Revision) RETURN n.id + ' > ' + o.id AS row"));
        Assert.Equal(PersonalRevision, early.Includes[0].Id);

        // A workspace item uses the same key. Local beats general: the workspace's words are delivered, the personal
        // item is reported as overridden and is not delivered.
        await Start(fixture, "live-2", "resume-import");
        var workspace = await fixture.Store.ProposeRevisionAsync(new(Workspace, "live-2"), Key, "Workspace words.", [], DecisionKind.Practice, default);
        await StoreBehaviorTests.Approve(fixture, workspace.Id, "words-workspace", "The workspace keeps its own testing practice.");
        var packet = await fixture.Store.ReadDecisionAsync(new(Workspace, "live-2"), Key, default);
        Assert.Equal((workspace.Id, DecisionScope.Workspace), (packet.Includes[0].Id, packet.Includes[0].Scope));
        var listed = Assert.Single(await fixture.Store.ListDecisionsAsync("resume-import", default));
        Assert.Equal(DecisionScope.Workspace, listed.Head.Scope);
        var rows = await Deliverable(fixture.Driver, "resume-import");
        output.WriteLine(string.Join("\n", rows));
        Assert.Equal([Key + " | practice | personal | " + newer + " | " + Key, Key + " | practice | workspace | " + workspace.Id + " | -"], rows);

        // A withdrawn copy is delivered nowhere, and the key it named is not a personal item here any more.
        await Withdraw(fixture, "other.key", expectConflict: true);
    }

    [Fact]
    public async Task ATaskItemWaitsForTheComposerAndReachesOnlyItsOwnTasksSessions()
    {
        await using var fixture = await TestStore.StartAsync(bootstrapMetadata: TwoTasks);
        await Start(fixture, "chat-1", "resume-import");
        await Start(fixture, "chat-2", "resume-import");
        await Start(fixture, "other-1", "export-summary");
        const string said = "For this import, write the checkpoint after every row.";

        var proposal = await fixture.Store.ProposeRevisionAsync(new(Workspace, "chat-1"), "import.rows", said, [], DecisionKind.Practice,
            DecisionScope.Task, default);
        Assert.Equal((false, DecisionKind.Practice, DecisionScope.Task), (proposal.IsHead, proposal.Kind, proposal.Scope));
        Assert.Empty(await fixture.Store.ListDecisionsAsync("resume-import", default));
        var recorded = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Single(item => item.Event.Kind == SceneKind.InputNeeded);
        Assert.Equal("""{"key":"import.rows","kind":"practice","scope":"task","task":"resume-import"}""",
            recorded.Event.Payload.GetProperty("Decision").GetRawText());

        // Only the composer approves; the approval is not exported, the item stays in the working store.
        var kept = await StoreBehaviorTests.Approve(fixture, proposal.Id, "words-task", said);
        Assert.Equal((said, DecisionScope.Task), (kept.Text, (await fixture.Store.ReadDecisionAsync(new(Workspace, "chat-2"), "import.rows", default)).Includes[0].Scope));
        var approval = (await fixture.Store.ReadEventsAsync(0, 100, default)).Items.Single(item => item.Event.Kind == SceneKind.InputAnswered);
        Assert.Equal(ExportStatus.NotApplicable, approval.Metadata.Export);

        // Delivered to the task's sessions, and to no session of another task.
        Assert.Equal(DecisionScope.Task, Assert.Single(await fixture.Store.ListDecisionsAsync("resume-import", default)).Head.Scope);
        Assert.Empty(await fixture.Store.ListDecisionsAsync("export-summary", default));
        Assert.Empty(await fixture.Store.ListDecisionsAsync(null, default));
        Assert.Equal(MindStoreError.NotFound, (await Assert.ThrowsAsync<MindStoreException>(() =>
            fixture.Store.ReadDecisionAsync(new(Workspace, "other-1"), "import.rows", default))).Error);
        Assert.Equal(["import.rows | practice | task | " + kept.Id + " | -"], await Deliverable(fixture.Driver, "resume-import"));
        Assert.Empty(await Deliverable(fixture.Driver, "export-summary"));

        // Another task's session cannot propose on that key, and a session with no task keeps nothing for a task.
        await Start(fixture, "live-1", "resume-import");
        await StoreBehaviorTests.RegisterEvidence(fixture);
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() =>
            fixture.Store.ProposeRevisionAsync(new(Workspace, "other-1"), "import.rows", "Other words.", [new("test-check")], null, default))).Error);
        await Start(fixture, "untasked", null);
        Assert.Equal(MindStoreError.Forbidden, (await Assert.ThrowsAsync<MindStoreException>(() =>
            fixture.Store.ProposeRevisionAsync(new(Workspace, "untasked"), "solo.key", "Words.", [], DecisionKind.Practice, DecisionScope.Task, default))).Error);
        // A workspace key cannot be taken over for a task.
        var workspaceItem = await fixture.Store.ProposeRevisionAsync(new(Workspace, "chat-1"), "workspace.key", "Workspace words.", [], DecisionKind.Rule, default);
        Assert.Equal(DecisionScope.Workspace, workspaceItem.Scope);
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() =>
            fixture.Store.ProposeRevisionAsync(new(Workspace, "chat-1"), "workspace.key", "Words.", [new("test-check")], null, DecisionScope.Task, default))).Error);
        // A task item's key keeps its own history: a stale holder is found the same way as for a workspace item.
        Assert.Empty(await fixture.Store.FindStaleAsync("import.rows", default));
    }

    [Fact]
    public async Task NothingPersonalAndNothingKeptForATaskIsWrittenToTheSharedMind()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true, export: true);
        await Start(fixture, "live-1", "resume-import");
        await Copy(fixture, "personal.only", DecisionKind.Preference, PersonalRevision, PersonalWords);
        var task = await fixture.Store.ProposeRevisionAsync(new(Workspace, "live-1"), "task.only", "Task words.", [], DecisionKind.Practice, DecisionScope.Task, default);
        await StoreBehaviorTests.Approve(fixture, task.Id, "words-task", "Kept for this task only.");
        var shared = await fixture.Store.ProposeRevisionAsync(new(Workspace, "live-1"), "shared.rule", "Shared words.", [], DecisionKind.Rule, default);
        await StoreBehaviorTests.Approve(fixture, shared.Id, "words-shared", "Shared with everyone who clones the repository.");
        await fixture.Store.ReadDecisionAsync(new(Workspace, "live-1"), "personal.only", default);

        var mind = fixture.Binding!.MindDirectory;
        var files = Directory.GetFiles(mind, "*", SearchOption.AllDirectories);
        var text = string.Concat(files.Select(File.ReadAllText));
        Assert.Contains("Shared with everyone who clones the repository.", text, StringComparison.Ordinal);
        Assert.DoesNotContain(PersonalWords, text, StringComparison.Ordinal);
        Assert.DoesNotContain(PersonalRevision, text, StringComparison.Ordinal);
        Assert.DoesNotContain("personal.only", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Kept for this task only.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("task.only", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AWithdrawnPersonalItemIsDeliveredNoMoreAndAnOverlayNeedsItsOwnCapability()
    {
        await using var fixture = await TestStore.StartAsync(bootstrapMetadata: TwoTasks);
        await Start(fixture, "live-1", "resume-import");
        await Copy(fixture, Key, DecisionKind.Practice, PersonalRevision, PersonalWords);
        await Withdraw(fixture, Key);
        Assert.Equal(MindStoreError.NotFound, (await Assert.ThrowsAsync<MindStoreException>(() =>
            fixture.Store.ReadDecisionAsync(new(Workspace, "live-1"), Key, default))).Error);
        Assert.Empty(await fixture.Store.ListDecisionsAsync("resume-import", default));
        // Kept again with the same words, the same copy is current again.
        await Copy(fixture, Key, DecisionKind.Practice, PersonalRevision, PersonalWords);
        Assert.Equal(PersonalRevision, Assert.Single((await fixture.Store.ReadDecisionAsync(new(Workspace, "live-1"), Key, default)).Includes).Id);

        // Without the overlay's own owner and capability the event is kept raw and changes nothing.
        var forged = OverlayEvent(new
        {
            personalOverlayProtocol = PersonalOverlayEvent.Protocol, action = PersonalOverlayEvent.Copy,
            Personal = new { key = "forged.key", kind = "practice", item = PersonalItem },
            Revision = new { id = "instance:forged", text = "Forged.", basis = "user-stated", state = "approved", at = DateTimeOffset.UtcNow.AddMinutes(-1) }
        });
        var raw = await fixture.Store.RecordAsync(forged, new(Workspace, null, HarnessId.None, "constellate-rule-retention", Observed.Observed,
            EventCapabilities.RuleRetention | EventCapabilities.HostIdentity), default);
        Assert.Equal(ProjectionDisposition.RawOnly, raw.Metadata.Projection);
        Assert.Empty(await Strings(fixture.Driver, "MATCH (p:PersonalItem {key:'forged.key'}) RETURN p.key AS row"));
    }

    [Fact]
    public async Task TheSavedQueryListsWhatEachSessionReceivedFromEachRung()
    {
        await using var fixture = await TestStore.StartAsync(bootstrapMetadata: TwoTasks);
        await Start(fixture, "chat-1", "resume-import");
        await Start(fixture, "other-1", "export-summary");
        await Copy(fixture, Key, DecisionKind.Practice, PersonalRevision, PersonalWords);
        var task = await fixture.Store.ProposeRevisionAsync(new(Workspace, "chat-1"), "import.rows", "Rows.", [], DecisionKind.Practice, DecisionScope.Task, default);
        await StoreBehaviorTests.Approve(fixture, task.Id, "words-task", "Write the checkpoint after every row.");
        var shared = await fixture.Store.ProposeRevisionAsync(new(Workspace, "other-1"), "shared.rule", "Shared.", [], DecisionKind.Rule, default);
        await StoreBehaviorTests.Approve(fixture, shared.Id, "words-shared", "Every export is one file.");
        foreach (var key in new[] { Key, "import.rows", "shared.rule" }) await fixture.Store.ReadDecisionAsync(new(Workspace, "chat-1"), key, default);
        foreach (var key in new[] { Key, "shared.rule" }) await fixture.Store.ReadDecisionAsync(new(Workspace, "other-1"), key, default);

        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "Constellate.slnx"))) root = root.Parent!;
        var query = await File.ReadAllTextAsync(Path.Combine(root.FullName, "demo", "queries", "05-what-each-session-received-by-rung.cypher"));
        var (rows, _, _) = await fixture.Driver.ExecutableQuery(query).ExecuteAsync();
        var shown = rows.Select(row => string.Join(" | ", row["session"].As<string>(), row["task"].As<string>(), row["rung"].As<string>(),
            row["kind"].As<string>(), row["key"].As<string>(), row["words"].As<string>())).ToArray();
        output.WriteLine(string.Join("\n", shown));
        Assert.Equal(
        [
            "chat-1 | Recover rows | personal | practice | " + Key + " | " + PersonalWords,
            "chat-1 | Recover rows | task | practice | import.rows | Write the checkpoint after every row.",
            "chat-1 | Recover rows | workspace | rule | shared.rule | Every export is one file.",
            "other-1 | Export the summary | personal | practice | " + Key + " | " + PersonalWords,
            "other-1 | Export the summary | workspace | rule | shared.rule | Every export is one file."
        ], shown);
    }

    internal static async Task Copy(TestStore fixture, string key, string kind, string revision, string words)
    {
        var observed = OverlayEvent(new
        {
            personalOverlayProtocol = PersonalOverlayEvent.Protocol, action = PersonalOverlayEvent.Copy,
            Personal = new { key, kind, item = PersonalItem },
            Revision = new { id = revision, text = words, basis = "user-stated", state = "approved", at = DateTimeOffset.UtcNow.AddMinutes(-1) }
        });
        var recorded = await fixture.Store.RecordAsync(observed, OverlayContext, default);
        Assert.Equal((ProjectionDisposition.Applied, ExportStatus.NotApplicable), (recorded.Metadata.Projection, recorded.Metadata.Export));
    }

    private static async Task Withdraw(TestStore fixture, string key, bool expectConflict = false)
    {
        var observed = OverlayEvent(new { personalOverlayProtocol = PersonalOverlayEvent.Protocol, action = PersonalOverlayEvent.Withdraw, Personal = new { key } });
        if (expectConflict)
            Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(observed, OverlayContext, default))).Error);
        else await fixture.Store.RecordAsync(observed, OverlayContext, default);
    }

    private static readonly EventContext OverlayContext = new(Workspace, null, HarnessId.None, PersonalOverlayEvent.Owner, Observed.Observed,
        EventCapabilities.PersonalOverlay | EventCapabilities.HostIdentity);

    private static SceneEvent OverlayEvent(object payload) => new(0, PersonalOverlayEvent.SourcePrefix + Guid.NewGuid().ToString("N"),
        DateTimeOffset.UtcNow, Workspace, null, HarnessId.None, SceneKind.PersonalItemOverlaid, Observed.Observed, JsonSerializer.SerializeToElement(payload));

    internal static async Task Start(TestStore fixture, string session, string? task)
    {
        var start = new SceneEvent(0, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, Workspace, session, HarnessId.Copilot,
            SceneKind.SessionStarted, Observed.Reported, JsonSerializer.SerializeToElement(task is null ? (object)new { } : new { Task = new { id = task } }));
        await fixture.Store.RecordAsync(start, new(start.Workspace, start.Session, start.Harness, "recorder-" + session, Observed.Observed,
            EventCapabilities.Lifecycle), default);
    }

    /// <summary>The rows of <see cref="LedgerStatements.Deliverable"/>, run as written: key | kind | scope | revision | overridden by.</summary>
    internal static async Task<string[]> Deliverable(IDriver driver, string? task)
    {
        var (rows, _, _) = await driver.ExecutableQuery(LedgerStatements.Deliverable).WithParameters(new { workspace = Workspace, task }).ExecuteAsync();
        return rows.Select(row => string.Join(" | ", row["key"].As<string>(), row["kind"].As<string>(), row["scope"].As<string>(),
            row["r"].As<INode>()["id"].As<string>(), row["overriddenBy"].As<string?>() ?? "-")).ToArray();
    }

    private static async Task<string[]> Strings(IDriver driver, string query, object? parameters = null)
    {
        var (rows, _, _) = await driver.ExecutableQuery(query).WithParameters(parameters ?? new { }).ExecuteAsync();
        return rows.Select(row => row["row"].As<string>()).ToArray();
    }
}
