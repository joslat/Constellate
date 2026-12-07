using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

/// <summary>
/// W5, the memory ladder: a proposal may keep a new key for its session's own task; a personal item is copied into a workspace
/// only by the host's own overlay event, with its home revision id and words; and the Overseer quotes a task or a personal item
/// with its scope, while a workspace item is quoted, and recorded, as it always was.
/// </summary>
public sealed class MemoryLadderContractTests
{
    private const string TaskProposal = """{"Decision":{"key":"import.rows","kind":"practice","scope":"task","task":"task-1"},"Revision":{"id":"r1","text":"Write the checkpoint after every row.","basis":"agent-inferred","state":"proposed","at":"2026-12-06T10:47:00Z"},"PROPOSED_BY":"chat-1","SUPPORTED_BY":[]}""";
    private const string Copy = """{"personalOverlayProtocol":"personal-overlay-v1","action":"copy","Personal":{"key":"testing.style","kind":"practice","item":"personal:1"},"Revision":{"id":"instance:1","text":"I like DRY, KISS and SRP.","basis":"user-stated","state":"approved","at":"2026-12-06T09:00:00Z"}}""";

    [Fact]
    public void AProposalMayKeepANewKeyForItsTaskAndNamesThatTask()
    {
        Assert.True(SceneEventValidation.ValidatePayload(Proposal(TaskProposal)));
        Assert.True(SceneEventValidation.ValidatePayload(Proposal(TaskProposal.Replace("\"scope\":\"task\"", "\"scope\":\"workspace\"").Replace(",\"task\":\"task-1\"", ""))));
        // A task item names its task; nothing else does; no proposal keeps a personal item; an approval names no task.
        Invalid(() => SceneEventValidation.ValidatePayload(Proposal(TaskProposal.Replace(",\"task\":\"task-1\"", ""))));
        Invalid(() => SceneEventValidation.ValidatePayload(Proposal(TaskProposal.Replace("\"scope\":\"task\",", ""))));
        Invalid(() => SceneEventValidation.ValidatePayload(Proposal(TaskProposal.Replace("\"scope\":\"task\"", "\"scope\":\"personal\""))));
        Invalid(() => SceneEventValidation.ValidatePayload(Event(SceneKind.InputAnswered,
            """{"Decision":{"key":"import.rows","scope":"task","task":"task-1"},"Revision":{"id":"r1","text":"Keep it.","basis":"user-stated","state":"approved","at":"2026-12-06T10:47:00Z"},"Interaction":{"id":"words-1","author":"you","text":"Keep it.","at":"2026-12-06T10:46:00Z"}}""")));
        Assert.True(DecisionScope.IsProposable(DecisionScope.Task));
        Assert.False(DecisionScope.IsProposable(DecisionScope.Personal));
        Assert.Equal(DecisionScope.Workspace, DecisionScope.Read(null));
    }

    [Fact]
    public void APersonalCopyCarriesItsHomeRevisionAndWordsAndIsTheHostsOwnAct()
    {
        var copy = Overlay(Copy);
        Assert.True(SceneEventValidation.ValidatePayload(copy));
        Assert.True(SceneEventValidation.ValidatePayload(Overlay("""{"personalOverlayProtocol":"personal-overlay-v1","action":"withdraw","Personal":{"key":"testing.style"}}""")));
        // Only the owner's own approved words are copied, never before they were kept, and only as a sessionless host action.
        Invalid(() => SceneEventValidation.ValidatePayload(Overlay(Copy.Replace("\"user-stated\"", "\"agent-inferred\""))));
        Invalid(() => SceneEventValidation.ValidatePayload(Overlay(Copy.Replace("\"approved\"", "\"proposed\""))));
        Invalid(() => SceneEventValidation.ValidatePayload(Overlay(Copy.Replace("2026-12-06T09:00:00Z", "2026-12-06T11:00:00Z"))));
        Invalid(() => SceneEventValidation.ValidatePayload(Overlay(Copy.Replace(",\"item\":\"personal:1\"", ""))));
        Invalid(() => SceneEventValidation.ValidatePayload(Overlay(Copy.Replace("\"action\":\"copy\"", "\"action\":\"withdraw\""))));
        Invalid(() => SceneEventValidation.ValidatePayload(copy with { Session = "chat-1", Harness = HarnessId.ClaudeCode }));
        Invalid(() => SceneEventValidation.ValidatePayload(copy with { SourceId = "host:rule-retention:1" }));
        Invalid(() => SceneEventValidation.ValidatePayload(copy with { How = Observed.Reported }));

        // It projects only with the overlay's own owner and capability.
        Assert.True(Context(PersonalOverlayEvent.Owner, EventCapabilities.PersonalOverlay | EventCapabilities.HostIdentity).CanProject(copy));
        Assert.False(Context(PersonalOverlayEvent.Owner, EventCapabilities.RuleRetention | EventCapabilities.HostIdentity).CanProject(copy));
        Assert.False(Context("constellate-composer", EventCapabilities.All).CanProject(copy));
    }

    [Fact]
    public void TheOverseerQuotesATaskOrAPersonalItemWithItsScopeAndAWorkspaceItemAsBefore()
    {
        OverseerReceivedItem[] received =
        [
            new("testing.style", "r1", DecisionKind.Practice, "DRY, KISS and SRP."),
            new("tone", "instance:1", DecisionKind.Preference, "Short answers.") { Scope = DecisionScope.Personal },
            new("import.rows", "r2", DecisionKind.Practice, "Checkpoint every row.") { Scope = DecisionScope.Task }
        ];
        var text = OverseerPlanFollowUp.Compose([3], "Add the tests", received);
        Assert.EndsWith("\nPractices you received:\n- Practice: DRY, KISS and SRP.\n- Personal preference: Short answers.\n" +
            "- For this task, practice: Checkpoint every row.", text, StringComparison.Ordinal);

        var plan = new OverseerPlanFollowUp("plan-1", [3], "Add the tests", received, Guid.Parse("5d1b6a2e-8c1f-4b9a-9a55-1f6e3c2b7d10"), false, 1);
        var payload = JsonSerializer.SerializeToElement(plan.ToPayload());
        // A workspace item keeps the original recorded shape; the others name their scope.
        Assert.False(payload.GetProperty("received")[0].TryGetProperty("scope", out _));
        Assert.Equal("personal", payload.GetProperty("received")[1].GetProperty("scope").GetString());
        Assert.Equal(received, OverseerPlanFollowUp.FromPayload(payload).Received);
        var command = JsonSerializer.SerializeToElement(new
        {
            Task = new { id = "task-1" }, Session = new { id = "chat-1" },
            Command = new { id = "6d1b6a2e-8c1f-4b9a-9a55-1f6e3c2b7d10", action = "follow-up", text, OverseerPlan = plan.ToPayload() }
        });
        var observed = new SceneEvent(0, SessionCommandEvent.RequestSource(Guid.Parse("6d1b6a2e-8c1f-4b9a-9a55-1f6e3c2b7d10")),
            DateTimeOffset.Parse("2026-12-06T10:47:00Z"), "checkpoint-lab", null, HarnessId.None, SceneKind.SessionCommandRequested,
            Observed.Observed, command);
        Assert.True(SceneEventValidation.ValidatePayload(observed));
        // The scope is one of the two that are quoted differently; a workspace item says none.
        var named = JsonSerializer.Serialize(command).Replace("\"scope\":\"personal\"", "\"scope\":\"workspace\"");
        Invalid(() => SceneEventValidation.ValidatePayload(observed with { Payload = JsonDocument.Parse(named).RootElement.Clone() }));
    }

    /// <summary>
    /// 7 December walkthrough: a rule kept for the session's own task is quoted as such ("For this task, rule: …"), and the
    /// follow-up names rules beside practices. A workspace or a personal rule is still not a quotable item. A follow-up that
    /// quotes no rule reads, and was recorded, exactly as before.
    /// </summary>
    [Fact]
    public void TheOverseerQuotesARuleKeptForTheTaskAndNoOtherRule()
    {
        var command = Guid.Parse("7d1b6a2e-8c1f-4b9a-9a55-1f6e3c2b7d10");
        var practice = new OverseerReceivedItem("testing.style", "r1", DecisionKind.Practice, "DRY, KISS and SRP.");
        var taskRule = new OverseerReceivedItem("task-html", "r2", DecisionKind.Rule,
            "For this task: one HTML page and plain JavaScript modules, with no build step.") { Scope = DecisionScope.Task };
        var text = OverseerPlanFollowUp.Compose([2], "Write the page", [practice, taskRule]);
        Assert.EndsWith("Next: step 2: Write the page.\nPractices and rules you received:\n- Practice: DRY, KISS and SRP.\n" +
            "- For this task, rule: For this task: one HTML page and plain JavaScript modules, with no build step.", text, StringComparison.Ordinal);
        Assert.True(SceneEventValidation.ValidatePayload(Sent(practice, taskRule)));
        Assert.Equal([practice, taskRule], OverseerPlanFollowUp.FromPayload(JsonSerializer.SerializeToElement(Plan(practice, taskRule).ToPayload())).Received);

        // Older recorded follow-ups: the same words as before, still valid.
        Assert.EndsWith("Next: step 2: Write the page.\nPractices you received:\n- Practice: DRY, KISS and SRP.",
            OverseerPlanFollowUp.Compose([2], "Write the page", [practice]), StringComparison.Ordinal);
        Assert.True(SceneEventValidation.ValidatePayload(Sent(practice)));

        // A rule of the workspace or of the personal memory is not quoted; nor are words other than the drafted ones.
        Invalid(() => SceneEventValidation.ValidatePayload(Sent(practice, taskRule with { Scope = DecisionScope.Workspace })));
        Invalid(() => SceneEventValidation.ValidatePayload(Sent(practice, taskRule with { Scope = DecisionScope.Personal })));
        Invalid(() => SceneEventValidation.ValidatePayload(Sent(practice, taskRule with { Kind = "habit" })));
        var plan = Plan(practice, taskRule);
        Invalid(() => SceneEventValidation.ValidatePayload(Request(plan, OverseerPlanFollowUp.Compose([2], "Write the page", [practice]))));

        OverseerPlanFollowUp Plan(params OverseerReceivedItem[] items) =>
            new("plan-1", [2], "Write the page", items, Guid.Parse("5d1b6a2e-8c1f-4b9a-9a55-1f6e3c2b7d10"), false, 1);
        SceneEvent Sent(params OverseerReceivedItem[] items) => Request(Plan(items), Plan(items).Prompt);
        SceneEvent Request(OverseerPlanFollowUp drafted, string words) => new(0, SessionCommandEvent.RequestSource(command),
            DateTimeOffset.Parse("2026-12-07T03:00:00Z"), "checkpoint-lab", null, HarnessId.None, SceneKind.SessionCommandRequested,
            Observed.Observed, JsonSerializer.SerializeToElement(new
            {
                Task = new { id = "task-1" }, Session = new { id = "chat-1" },
                Command = new { id = command.ToString("D"), action = "follow-up", text = words, OverseerPlan = drafted.ToPayload() }
            }));
    }

    [Fact]
    public async Task AStoreThatKeepsNoTaskItemsRefusesOneAndRunsUnchangedWithoutOne()
    {
        IMindStore store = new NoScopes();
        var by = new SessionRef("workspace", "chat-1");
        Assert.Equal("unchanged", (await store.ProposeRevisionAsync(by, "rule", "words", [], null, DecisionScope.Workspace, default)).Id);
        Assert.Equal("unchanged", (await store.ProposeRevisionAsync(by, "rule", "words", [], null, null, default)).Id);
        var refused = await Assert.ThrowsAsync<MindStoreException>(() => store.ProposeRevisionAsync(by, "rule", "words", [], null, DecisionScope.Task, default));
        Assert.Equal(MindStoreError.InvalidInput, refused.Error);
        // A delivered revision says its scope; one that does not report it keeps the original wire shape.
        var revision = new Revision("r1", "words", "user-stated", "approved", DateTimeOffset.UnixEpoch, true);
        Assert.DoesNotContain("Scope", JsonSerializer.Serialize(revision, SceneEventJson.Options), StringComparison.Ordinal);
        Assert.Contains("\"Scope\":\"personal\"", JsonSerializer.Serialize(revision with { Scope = DecisionScope.Personal }, SceneEventJson.Options), StringComparison.Ordinal);
    }

    private static SceneEvent Proposal(string payload) => Event(SceneKind.InputNeeded, payload);

    private static SceneEvent Event(SceneKind kind, string payload) => new(
        0, "test:ladder-1", DateTimeOffset.Parse("2026-12-06T10:47:00Z"), "checkpoint-lab", "chat-1",
        HarnessId.ClaudeCode, kind, Observed.Observed, Element(payload));

    private static SceneEvent Overlay(string payload) => new(
        0, PersonalOverlayEvent.SourcePrefix + "1", DateTimeOffset.Parse("2026-12-06T10:47:00Z"), "checkpoint-lab", null,
        HarnessId.None, SceneKind.PersonalItemOverlaid, Observed.Observed, Element(payload));

    private static EventContext Context(string owner, EventCapabilities capabilities) =>
        new("checkpoint-lab", null, HarnessId.None, owner, Observed.Observed, capabilities);

    private static JsonElement Element(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static void Invalid(Action action)
    {
        var error = Assert.Throws<MindStoreException>(action);
        Assert.Equal(MindStoreError.InvalidInput, error.Error);
    }

    /// <summary>A store port written before scopes existed: it implements only the original proposal operation.</summary>
    private sealed class NoScopes : IMindStore
    {
        public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) =>
            Task.FromResult(new Revision("unchanged", text, "agent-inferred", "proposed", DateTimeOffset.UnixEpoch, true));
        public Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct) => throw new NotSupportedException();
        public Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Provenance>> TraceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DecisionSummary>> ListDecisionsAsync(string? taskId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Evidence> ReadEvidenceAsync(string checkId, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RevisionRecipient>> FindRecipientsAsync(string revisionId, CancellationToken ct) => throw new NotSupportedException();
        public Task<EventPage> ReadEventsAsync(long afterSeq, int pageSize, CancellationToken ct) => throw new NotSupportedException();
    }
}
