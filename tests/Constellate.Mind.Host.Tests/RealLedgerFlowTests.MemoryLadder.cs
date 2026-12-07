using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed partial class RealLedgerFlowTests
{
    private const string PersonalKey = "tone";
    private const string PersonalWords = "Short answers, then the detail.";
    private const string TaskKey = "import.rows";
    private const string TaskWords = "For this import, write the checkpoint after every row.";
    private const string TaskRuleKey = "task-html";
    private const string TaskRuleWords = "For this task: one HTML page and plain JavaScript modules, with no build step.";

    /// <summary>
    /// W5 through the real host and store, over the sessions' own tool routes. A form session keeps a practice for its own task;
    /// only the composer keeps it; the task's other sessions are given it marked "task" and another task's sessions are not. A
    /// personal copy written by the host's overlay service is given to every task's sessions marked "personal", until a
    /// workspace item with the same key overrides it.
    /// </summary>
    [Fact]
    public async Task SessionsAreGivenTheirTasksItemsAndYourPersonalItemsEachWithItsScope()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var bootstrap = new WorkspaceBootstrap("Memory ladder", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/memory-ladder")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct);
        await using var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-ladder-observer", "controlled-ladder", "other-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct);
        var tasks = host.WorkspaceTasks;
        var importBrief = tasks.Capture("Write the importer.");
        var exportBrief = tasks.Capture("Write the exporter.");
        using var first = await host.OpenTaskSessionAsync(importBrief, ct);
        await first.RecordAsync(LadderStarted(first.SessionId, importBrief.TaskId), ct);
        using var exporter = await host.OpenTaskSessionAsync(exportBrief, ct);
        await exporter.RecordAsync(LadderStarted(exporter.SessionId, exportBrief.TaskId), ct);
        using var firstClient = Bearer(host.Address, first.Token);
        using var exportClient = Bearer(host.Address, exporter.Token);

        // The person says it is for this task: the session proposes it with scope task. It waits for the composer.
        var proposed = await PostAsync<Revision>(firstClient, "tools/propose_revision",
            new { key = TaskKey, text = TaskWords, evidence = Array.Empty<object>(), kind = "practice", scope = "task" }, ct);
        Assert.Equal((false, DecisionKind.Practice, DecisionScope.Task), (proposed.IsHead, proposed.Kind, proposed.Scope));
        Assert.Empty(await PostAsync<PublicDecision[]>(firstClient, "tools/list_decisions", new { task = importBrief.TaskId }, ct));
        await LadderStatus(firstClient, "tools/propose_revision", new { key = "x", text = "w", evidence = Array.Empty<object>(), scope = "personal" },
            HttpStatusCode.BadRequest, ct);
        var kept = await host.Composer.ApproveAsync(proposed.Id, "ladder-task-words", TaskWords, DateTimeOffset.UtcNow, ct);
        Assert.Equal(TaskWords, kept.Text);

        // The host overlays one of your personal items, with its home revision id and words exactly.
        await host.PersonalOverlay.SaveAsync(host.PersonalOverlay.CaptureCopy(PersonalKey, DecisionKind.Preference, "personal:ladder",
            "instance:ladder-1", PersonalWords, DateTimeOffset.UtcNow.AddMinutes(-5)), ct);

        // The task's session is given both, each with its scope; another task's session is given the personal item only.
        Assert.Equal([(PersonalKey, "preference", "personal")], (await PostAsync<PublicDecision[]>(exportClient, "tools/list_decisions",
            new { task = exportBrief.TaskId }, ct)).Select(item => (item.Key, item.Kind, item.Scope)));
        var listed = await PostAsync<PublicDecision[]>(firstClient, "tools/list_decisions", new { task = importBrief.TaskId }, ct);
        Assert.Equal([(TaskKey, "practice", "task"), (PersonalKey, "preference", "personal")],
            listed.Select(item => (item.Key, item.Kind, item.Scope)).OrderBy(item => item.Scope == "personal"));
        var taskPacket = await PostAsync<Packet>(firstClient, "tools/read_decision", new { key = TaskKey }, ct);
        Assert.Equal((kept.Id, TaskWords, DecisionScope.Task), (taskPacket.Includes[0].Id, taskPacket.Includes[0].Text, taskPacket.Includes[0].Scope));
        var personalPacket = await PostAsync<Packet>(exportClient, "tools/read_decision", new { key = PersonalKey }, ct);
        Assert.Equal(("instance:ladder-1", PersonalWords, DecisionScope.Personal, DecisionKind.Preference),
            (personalPacket.Includes[0].Id, personalPacket.Includes[0].Text, personalPacket.Includes[0].Scope, personalPacket.Includes[0].Kind));

        // Another task's session is not given the task item and cannot propose on its key.
        Assert.DoesNotContain(await PostAsync<PublicDecision[]>(exportClient, "tools/list_decisions", new { task = exportBrief.TaskId }, ct),
            item => item.Key == TaskKey);
        await LadderStatus(exportClient, "tools/read_decision", new { key = TaskKey }, HttpStatusCode.NotFound, ct);

        // A workspace item with the personal item's key: local beats general.
        var workspaceItem = await PostAsync<Revision>(exportClient, "tools/propose_revision",
            new { key = PersonalKey, text = "Answer in full sentences.", evidence = Array.Empty<object>(), kind = "preference" }, ct);
        var workspaceKept = await host.Composer.ApproveAsync(workspaceItem.Id, "ladder-workspace-words", "Answer in full sentences.", DateTimeOffset.UtcNow, ct);
        var local = await PostAsync<Packet>(exportClient, "tools/read_decision", new { key = PersonalKey }, ct);
        Assert.Equal((workspaceKept.Id, DecisionScope.Workspace), (local.Includes[0].Id, local.Includes[0].Scope));
        Assert.Equal([PersonalKey + " | personal | " + PersonalKey, PersonalKey + " | workspace | -"],
            (await Rows(LedgerStatements.Deliverable, new { workspace = Workspace, task = exportBrief.TaskId }))
                .Select(row => row["key"].As<string>() + " | " + row["scope"].As<string>() + " | " + (row["overriddenBy"].As<string?>() ?? "-")));

        // The approval of the task item was not exported; the personal copy was recorded by the host's own owner.
        var events = await AllEventsAsync(store, ct);
        Assert.Equal(ProjectionDisposition.Applied, Assert.Single(events, item => item.Event.Kind == SceneKind.PersonalItemOverlaid).Metadata.Projection);
        Assert.Equal(ExportStatus.NotApplicable, events.Single(item => item.Event.Kind == SceneKind.InputAnswered &&
            item.Event.Payload.GetProperty("Decision").GetProperty("key").GetString() == TaskKey).Metadata.Export);

        async Task<IReadOnlyList<IRecord>> Rows(string query, object parameters)
        {
            var (rows, _, _) = await process.Driver.ExecutableQuery(query).WithParameters(parameters).ExecuteAsync(ct);
            return rows;
        }
    }

    /// <summary>
    /// W5: the Overseer's plan follow-up quotes a personal preference and a practice kept for this task, each with its scope in
    /// the quote, and the store admits it only while the delivery statement still gives each to this session from that rung.
    /// A rule kept for this task is quoted too (7 December walkthrough), and admitted on the same terms.
    /// </summary>
    [Fact]
    public async Task TheLedgerAdmitsAnOverseerPlanFollowUpThatQuotesPersonalAndTaskItemsWithTheirScope()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var ct = deadline.Token;
        var root = RepositoryRoot();
        var binary = FindBinary(root);
        await using var repository = await OwnedSourceRepositoryAsync(root, ct);
        var bootstrap = new WorkspaceBootstrap("Overseer ladder", [], [new(HarnessId.ClaudeCode, "Claude Code")]);
        await using var process = await RelateProcess.StartAsync(new(binary, repository.PathFor(".relate/overseer-ladder")), ct);
        await using var store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap: bootstrap), ct);
        await using var host = await MindHost.StartAsync(store, new(Workspace,
            [new("controlled-ladder-plan", "controlled-plan", "other-session", HarnessId.ClaudeCode, EventCapabilities.Lifecycle)]), ct);
        var tasks = host.WorkspaceTasks;
        var codingBrief = tasks.Capture("Build the importer.");
        var otherBrief = tasks.Capture("Build the exporter.");
        using var coding = await host.OpenTaskSessionAsync(codingBrief, ct);
        using var other = await host.OpenTaskSessionAsync(otherBrief, ct);
        foreach (var (scope, brief) in new[] { (coding, codingBrief), (other, otherBrief) })
        {
            await scope.RecordAsync(LadderStarted(scope.SessionId, brief.TaskId), ct);
            var at = DateTimeOffset.UtcNow;
            var run = "controlled-ladder-run-" + scope.SessionId["session:".Length..];
            await scope.RecordAsync(new SceneEvent(0, SceneEventValidation.CliFrameSourceId(run, 1, SceneKind.HarnessObserved), at, Workspace,
                scope.SessionId, HarnessId.ClaudeCode, SceneKind.HarnessObserved, Observed.Observed, JsonSerializer.SerializeToElement(new
                {
                    Cli = new { protocol = "claude-code-stream-json-v1", run, ordinal = 1, receivedAt = at, frameDigest = LadderDigest('1'),
                        frameBytes = 50, type = "system", subtype = "init", nativeSessionId = "native-" + scope.SessionId["session:".Length..] }
                })), ct);
        }
        var ordinals = new Dictionary<string, long>(StringComparer.Ordinal) { [coding.SessionId] = 1, [other.SessionId] = 1 };
        var codingRef = new SessionRef(Workspace, coding.SessionId);
        var otherRef = new SessionRef(Workspace, other.SessionId);
        var plan = "ladder-plan-version";
        await store.RecordAsync(new SceneEvent(0, "fixture-ladder-plan", DateTimeOffset.UtcNow, Workspace, coding.SessionId, HarnessId.ClaudeCode,
                SceneKind.FileWritten, Observed.Observed, JsonSerializer.SerializeToElement(new
                { Artifact = new { id = plan, path = OverseerPlanFollowUp.PlanPath, digest = LadderDigest('a') } })),
            new(Workspace, coding.SessionId, HarnessId.ClaudeCode, "fixture-evidence", Observed.Observed, EventCapabilities.Files), ct);

        await host.PersonalOverlay.SaveAsync(host.PersonalOverlay.CaptureCopy(PersonalKey, DecisionKind.Preference, "personal:ladder",
            "instance:ladder-1", PersonalWords, DateTimeOffset.UtcNow.AddMinutes(-5)), ct);
        var proposed = await store.ProposeRevisionAsync(codingRef, TaskKey, TaskWords, [], DecisionKind.Practice, DecisionScope.Task, ct);
        var kept = await host.Composer.ApproveAsync(proposed.Id, "ladder-plan-task-words", TaskWords, DateTimeOffset.UtcNow, ct);
        var pageRule = await store.ProposeRevisionAsync(codingRef, TaskRuleKey, TaskRuleWords, [], DecisionKind.Rule, DecisionScope.Task, ct);
        var keptRule = await host.Composer.ApproveAsync(pageRule.Id, "ladder-plan-task-rule-words", TaskRuleWords, DateTimeOffset.UtcNow, ct);
        Assert.Equal(DecisionScope.Personal, Assert.Single((await store.ReadDecisionAsync(codingRef, PersonalKey, ct)).Includes).Scope);
        Assert.Equal(DecisionScope.Task, Assert.Single((await store.ReadDecisionAsync(codingRef, TaskKey, ct)).Includes).Scope);
        Assert.Equal(DecisionScope.Task, Assert.Single((await store.ReadDecisionAsync(codingRef, TaskRuleKey, ct)).Includes).Scope);
        await store.ReadDecisionAsync(otherRef, PersonalKey, ct);

        var personal = new OverseerReceivedItem(PersonalKey, "instance:ladder-1", DecisionKind.Preference, PersonalWords) { Scope = DecisionScope.Personal };
        var task = new OverseerReceivedItem(TaskKey, kept.Id, DecisionKind.Practice, TaskWords) { Scope = DecisionScope.Task };
        var taskRule = new OverseerReceivedItem(TaskRuleKey, keptRule.Id, DecisionKind.Rule, TaskRuleWords) { Scope = DecisionScope.Task };

        // The quote names each rung, and the store admits it.
        var admitted = await Send(coding, codingBrief, Draft(personal, task));
        var text = admitted.Event.Payload.GetProperty("Command").GetProperty("text").GetString()!;
        Assert.EndsWith("\nPractices you received:\n- Personal preference: " + PersonalWords + "\n- For this task, practice: " + TaskWords,
            text, StringComparison.Ordinal);
        Assert.Equal(ProjectionDisposition.Applied, admitted.Metadata.Projection);
        await Finish(coding, admitted);

        // A rule kept for this task, quoted with the practices; its recorded kind must be the one quoted.
        var withRule = await Send(coding, codingBrief, Draft(task, taskRule));
        Assert.EndsWith("\nPractices and rules you received:\n- For this task, practice: " + TaskWords + "\n- For this task, rule: " + TaskRuleWords,
            withRule.Event.Payload.GetProperty("Command").GetProperty("text").GetString()!, StringComparison.Ordinal);
        Assert.Equal(ProjectionDisposition.Applied, withRule.Metadata.Projection);
        await Finish(coding, withRule);
        await LadderRefuses(() => Send(coding, codingBrief, Draft(taskRule with { Kind = DecisionKind.Practice })), MindStoreError.Conflict);

        // The scope must be the one it was given from, and another task's session was never given the task item.
        await LadderRefuses(() => Send(coding, codingBrief, Draft(personal with { Scope = DecisionScope.Workspace })), MindStoreError.Conflict);
        await LadderRefuses(() => Send(coding, codingBrief, Draft(task with { Scope = DecisionScope.Workspace })), MindStoreError.Conflict);
        await LadderRefuses(() => Send(other, otherBrief, Draft(task)), MindStoreError.Conflict);

        // Once a workspace item uses the personal key, the personal words are no longer given, so no longer quoted.
        var workspace = await store.ProposeRevisionAsync(otherRef, PersonalKey, "Answer in full sentences.", [], DecisionKind.Preference, ct);
        await host.Composer.ApproveAsync(workspace.Id, "ladder-plan-workspace-words", "Answer in full sentences.", DateTimeOffset.UtcNow, ct);
        await LadderRefuses(() => Send(coding, codingBrief, Draft(personal)), MindStoreError.Conflict);
        await Finish(coding, await Send(coding, codingBrief, Draft(task)));

        OverseerPlanFollowUp Draft(params OverseerReceivedItem[] items) => new(plan, [1, 2], "Write the importer", items, Guid.NewGuid(), false, 1);

        Task<RecordedEvent> Send(WorkspaceTaskSession scope, WorkspaceTaskAttempt brief, OverseerPlanFollowUp drafted) =>
            tasks.SaveSessionCommandAsync(tasks.CaptureOverseerPlanFollowUp(brief.TaskId, scope.SessionId, drafted), ct);

        async Task Finish(WorkspaceTaskSession scope, RecordedEvent sent)
        {
            var id = sent.Event.Payload.GetProperty("Command").GetProperty("id").GetGuid();
            foreach (var fact in new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.TurnSucceeded })
                await scope.RecordAsync(new SceneEvent(0, SessionCommandEvent.ObservationSource(id, fact), DateTimeOffset.UtcNow, Workspace, scope.SessionId,
                    HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, Observed.Observed, JsonSerializer.SerializeToElement(new
                    {
                        Command = new { id, fact },
                        Native = new { session = "native-" + scope.SessionId["session:".Length..], ordinal = ++ordinals[scope.SessionId], digest = LadderDigest('3') }
                    })), ct);
        }
    }

    private static SceneEvent LadderStarted(string session, string task) => new(0, $"task-run:{session}:{SceneKind.SessionStarted}", DateTimeOffset.UtcNow,
        Workspace, session, HarnessId.ClaudeCode, SceneKind.SessionStarted, Observed.Observed,
        JsonSerializer.SerializeToElement(new { role = "Coding", Task = new { id = task } }));

    private static HttpClient Bearer(Uri address, string token)
    {
        var client = new HttpClient { BaseAddress = address };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task LadderStatus(HttpClient client, string route, object input, HttpStatusCode expected, CancellationToken ct)
    {
        using var response = await client.PostAsJsonAsync(route, input, SceneEventJson.Options, ct);
        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task LadderRefuses(Func<Task> action, MindStoreError expected) =>
        Assert.Equal(expected, (await Assert.ThrowsAsync<MindStoreException>(action)).Error);

    private static string LadderDigest(char value) => "sha256:" + new string(value, 64);
}
