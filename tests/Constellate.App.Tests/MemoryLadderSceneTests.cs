using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// W5 in the app's scene, from recorded events: a personal copy and an item kept for one task are known with their scope; the
/// Overseer's draft quotes them with their scope, and only while each is what the session would be given now; a workspace item
/// with the personal key overrides it; and a personal copy replaced by newer words raises the stale notice. The ledger's own
/// admission of the same follow-up is tested in RealLedgerFlowTests.
/// </summary>
public sealed class MemoryLadderSceneTests
{
    private const string Workspace = "workspace";
    private const string Coding = "session:coding";
    private const string Other = "session:other";
    private const string Tone = "tone";
    private const string ToneWords = "Short answers, then the detail.";
    private const string Rows = "import.rows";
    private const string RowsWords = "For this import, write the checkpoint after every row.";
    private static readonly DateTimeOffset At = new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);
    private long seq;

    [Fact]
    public void ThePlanFollowUpQuotesPersonalAndTaskItemsWithTheirScopeWhileEachIsWhatTheSessionIsGiven()
    {
        var scene = new ReplayScene(Workspace);
        scene.TaskBriefs["task:coding"] = "Build the importer.";
        Apply(scene, Start(Coding, "task:coding"));
        Apply(scene, Start(Other, "task:other"));
        Apply(scene, Overlay(Tone, DecisionKind.Preference, "instance:1", ToneWords));
        Apply(scene, Read(Coding, Tone, "instance:1"));
        Apply(scene, Proposal(Coding, Rows, "r1", RowsWords, task: "task:coding"));
        Apply(scene, Approval(Coding, Rows, "r1", RowsWords, "words-1"));
        Apply(scene, Read(Coding, Rows, "r1"));

        var copy = scene.PersonalRevisions["instance:1"];
        Assert.Equal((DecisionScope.Personal, DecisionKind.Preference, ToneWords, "personal:item"), (copy.Scope, copy.Kind, copy.Text, copy.PersonalItem));
        Assert.False(scene.Rules.ContainsKey("instance:1"));
        Assert.Equal(("instance:1", "instance:1"), (scene.PersonalHeads[Tone], scene.RevisionOf("instance:1")!.Id));
        var kept = scene.Rules["r1"];
        Assert.Equal((DecisionScope.Task, "task:coding", DecisionKind.Practice), (kept.Scope, kept.Task, kept.Kind));
        Assert.Equal("for this task", MemoryProjection.ScopeOrigin(kept));
        Assert.Equal("from your personal memory", MemoryProjection.ScopeOrigin(copy));
        Assert.Equal(" for this task", MemoryProjection.ForScope(kept));

        var plan = Plan(scene);
        var draft = plan.Draft(scene, Coding, Guid.NewGuid(), false, 1, out _)!;
        Assert.Equal([(Tone, "instance:1", DecisionScope.Personal), (Rows, "r1", DecisionScope.Task)],
            draft.Received.Select(item => (item.Key, item.Revision, item.Scope)));
        Assert.EndsWith("\nPractices you received:\n- Personal preference: " + ToneWords + "\n- For this task, practice: " + RowsWords,
            draft.Prompt, StringComparison.Ordinal);

        // Another task's session is never quoted this task's item, even where a delivery to it is drawn.
        scene.Deliveries.Add(new("packet:other", Other, "r1", "tool returned", At));
        scene.Deliveries.Add(new("packet:other-tone", Other, "instance:1", "tool returned", At));
        Assert.Equal([Tone], plan.Draft(scene, Other, Guid.NewGuid(), false, 1, out _)!.Received.Select(item => item.Key));

        // A workspace item uses the personal key: local beats general, and the personal words are no longer quoted.
        Apply(scene, Proposal(Other, Tone, "w1", "Answer in full sentences.", kind: DecisionKind.Preference));
        Apply(scene, Approval(Other, Tone, "w1", "Answer in full sentences.", "words-2"));
        Assert.Equal(Tone, scene.OverriddenBy(Tone, "task:coding"));
        Assert.Empty(scene.DeliveredPersonal("task:coding"));
        Assert.Equal([Rows], plan.Draft(scene, Coding, Guid.NewGuid(), false, 1, out _)!.Received.Select(item => item.Key));
    }

    /// <summary>
    /// 7 December walkthrough: "For this task: one HTML page and plain JavaScript modules, with no build step." was approved as
    /// a rule for the task; a session of that task would not have seen it quoted, as the quote took practices and preferences only. Every item kept for the session's
    /// own task is quoted, whatever its kind; a workspace rule is not; and the composed words pass the ledger's own check.
    /// </summary>
    [Fact]
    public void ThePlanFollowUpQuotesARuleKeptForTheSessionsTaskButNotAWorkspaceRule()
    {
        const string page = "For this task: one HTML page and plain JavaScript modules, with no build step.";
        const string relate = "This project is built with Relate.";
        var scene = new ReplayScene(Workspace);
        scene.TaskBriefs["task:coding"] = "Build the page.";
        Apply(scene, Start(Coding, "task:coding"));
        Apply(scene, Start(Other, "task:other"));
        Apply(scene, Proposal(Coding, "testing.style", "p1", "Unit tests for each part.", kind: DecisionKind.Practice));
        Apply(scene, Approval(Coding, "testing.style", "p1", "Unit tests for each part.", "words-1"));
        Apply(scene, Proposal(Coding, "task-html", "t1", page, task: "task:coding", kind: DecisionKind.Rule));
        Apply(scene, Approval(Coding, "task-html", "t1", page, "words-2"));
        Apply(scene, Proposal(Coding, "built-with-relate", "w1", relate, kind: DecisionKind.Rule));
        Apply(scene, Approval(Coding, "built-with-relate", "w1", relate, "words-3"));
        foreach (var (key, revision) in new[] { ("testing.style", "p1"), ("task-html", "t1"), ("built-with-relate", "w1") })
            Apply(scene, Read(Coding, key, revision));
        Assert.Equal((DecisionScope.Task, DecisionKind.Rule), (scene.Rules["t1"].Scope, scene.Rules["t1"].Kind));
        Assert.Equal((DecisionScope.Workspace, DecisionKind.Rule), (scene.Rules["w1"].Scope, scene.Rules["w1"].Kind));

        var plan = Plan(scene);
        var draft = plan.Draft(scene, Coding, Guid.NewGuid(), false, 1, out _)!;
        Assert.Equal([("testing.style", DecisionKind.Practice, DecisionScope.Workspace), ("task-html", DecisionKind.Rule, DecisionScope.Task)],
            draft.Received.Select(item => (item.Key, item.Kind, item.Scope)));
        Assert.EndsWith("\nPractices and rules you received:\n- Practice: Unit tests for each part.\n- For this task, rule: " + page,
            draft.Prompt, StringComparison.Ordinal);

        // The ledger's check of the composed words admits it: the words are the drafted ones, and the payload reads back the same.
        var command = Guid.NewGuid();
        var sent = new SceneEvent(0, SessionCommandEvent.RequestSource(command), At, Workspace, null, HarnessId.None,
            SceneKind.SessionCommandRequested, Observed.Observed, JsonSerializer.SerializeToElement(new
            {
                Task = new { id = "task:coding" }, Session = new { id = Coding },
                Command = new { id = command, action = SessionCommandEvent.FollowUp, text = draft.Prompt, OverseerPlan = draft.ToPayload() }
            }));
        Assert.True(SceneEventValidation.ValidatePayload(sent));
        Assert.Equal(draft.Received, OverseerPlanFollowUp.FromPayload(JsonSerializer.SerializeToElement(draft.ToPayload())).Received);

        // Another task's session is not quoted this task's rule, even where a delivery to it is drawn.
        scene.Deliveries.Add(new("packet:other-page", Other, "t1", "tool returned", At));
        Assert.DoesNotContain(plan.Draft(scene, Other, Guid.NewGuid(), false, 1, out _)?.Received ?? [], item => item.Key == "task-html");
    }

    [Fact]
    public void NewerWordsOfAPersonalItemReplaceTheCopyAndTheOverseerSaysASessionHoldsTheEarlierOne()
    {
        var scene = new ReplayScene(Workspace);
        Apply(scene, Start(Coding, "task:coding"));
        Apply(scene, Overlay("habit", DecisionKind.Practice, "instance:1", "Small commits."));
        Apply(scene, Read(Coding, "habit", "instance:1"));
        Assert.Null(OverseerGuidance.At(scene, scene.Sessions[Coding]));

        var newer = Overlay("habit", DecisionKind.Practice, "instance:2", "Small commits, each with its test.");
        Apply(scene, newer);
        // The Relate write feed names it as yours, copied in read-only.
        var written = RelateWriteFeed.Describe(new(newer with { Seq = seq }, new("receipt", Workspace, newer.SourceId, seq),
            new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)), scene, false);
        Assert.Equal(("your personal item habit copied in, read-only", "instance:2"), (written.Words, written.Node));
        Assert.Equal(("instance:2", "superseded"), (scene.PersonalHeads["habit"], scene.PersonalRevisions["instance:1"].State));
        Assert.Equal(["instance:1"], scene.Predecessors("instance:2"));
        Assert.Equal([Coding], scene.PersonalStaleHolders("habit").Select(session => session.Id));
        var notice = OverseerGuidance.At(scene, scene.Sessions[Coding])!;
        Assert.Equal("Newer words of your personal practice replaced a delivered revision", notice.Title);
        Assert.Equal(("instance:2", "packet:" + Coding + ":instance:1"), (notice.Revision, notice.Packet));
        Assert.Contains("current practice for this exact key: \"habit\"", notice.Draft, StringComparison.Ordinal);

        // Withdrawn from the personal mind: no copy is current, and nothing is said about it.
        Apply(scene, new(++seq, PersonalOverlayEvent.SourcePrefix + seq, At, Workspace, null, HarnessId.None, SceneKind.PersonalItemOverlaid,
            Observed.Observed, JsonSerializer.SerializeToElement(new { personalOverlayProtocol = PersonalOverlayEvent.Protocol, action = "withdraw", Personal = new { key = "habit" } })));
        Assert.False(scene.PersonalHeads.ContainsKey("habit"));
        Assert.Null(OverseerGuidance.At(scene, scene.Sessions[Coding]));
    }

    [Fact]
    public void AnApprovedPracticeKeptForATaskThatReplacedADeliveredRevisionIsNamedAsAPracticeForThisTask()
    {
        var scene = new ReplayScene(Workspace);
        Apply(scene, Start(Coding, "task:coding"));
        Apply(scene, Proposal(Coding, Rows, "r1", RowsWords, task: "task:coding"));
        Apply(scene, Approval(Coding, Rows, "r1", RowsWords, "words-1"));
        Apply(scene, Read(Coding, Rows, "r1"));
        Apply(scene, Proposal(Coding, Rows, "r2", "Checkpoint every ten rows.", task: null, evidence: true));
        Apply(scene, Approval(Coding, Rows, "r2", "Checkpoint every ten rows.", "words-2"));
        Assert.Equal((DecisionScope.Task, "task:coding"), (scene.Rules["r2"].Scope, scene.Rules["r2"].Task));
        var notice = OverseerGuidance.At(scene, scene.Sessions[Coding])!;
        Assert.Equal("An approved practice replaced a delivered revision", notice.Title);
        Assert.Equal("The ledger shows an earlier revision of " + Rows + " for this task delivered to this session.", notice.Detail);
    }

    private void Apply(ReplayScene scene, SceneEvent item) => scene.Apply(item with { Seq = item.Seq == 0 ? ++seq : item.Seq }, true);

    private static SceneEvent Event(string? session, SceneKind kind, object payload, string? source = null, HarnessId harness = HarnessId.ClaudeCode) =>
        new(0, source ?? Guid.NewGuid().ToString("N"), At, Workspace, session, session is null ? HarnessId.None : harness, kind, Observed.Observed,
            JsonSerializer.SerializeToElement(payload));

    private static SceneEvent Start(string session, string task) => Event(session, SceneKind.SessionStarted, new { role = "Coding", Task = new { id = task } });

    private static SceneEvent Overlay(string key, string kind, string revision, string words) => Event(null, SceneKind.PersonalItemOverlaid, new
    {
        personalOverlayProtocol = PersonalOverlayEvent.Protocol, action = "copy", Personal = new { key, kind, item = "personal:item" },
        Revision = new { id = revision, text = words, basis = "user-stated", state = "approved", at = At.AddMinutes(-1) }
    }, PersonalOverlayEvent.SourcePrefix + Guid.NewGuid().ToString("N"));

    private static SceneEvent Read(string session, string key, string revision) => Event(session, SceneKind.ToolReturned, new
    {
        tool = "read_decision", key, Packet = new { id = "packet:" + session + ":" + revision }, Revision = new { id = revision }, basis = "tool returned"
    });

    private static SceneEvent Proposal(string session, string key, string id, string words, string? task = null, string kind = DecisionKind.Practice,
        bool evidence = false) => Event(session, SceneKind.InputNeeded, new
    {
        Decision = evidence ? (object)new { key } : task is null ? new { key, kind } : new { key, kind, scope = "task", task },
        Revision = new { id, text = words, basis = "agent-inferred", state = "proposed", at = At }, PROPOSED_BY = session
    });

    private static SceneEvent Approval(string session, string key, string id, string words, string interaction) => Event(session, SceneKind.InputAnswered, new
    {
        Decision = new { key }, Candidate = new { id }, Revision = new { id, text = words, basis = "user-stated", state = "approved", at = At },
        Interaction = new { id = interaction, author = "you", text = words, at = At }
    });

    private static WorkPlan Plan(ReplayScene scene)
    {
        scene.Artifacts["plan:0"] = new("plan:0", OverseerPlanFollowUp.PlanPath, "sha256:" + new string('1', 64), Coding, null) { ObservationSequence = 2 };
        var bytes = Encoding.UTF8.GetBytes("- [ ] Write the importer\n- [ ] Add the tests\n");
        return WorkPlan.From(scene, _ => At, _ => bytes) ?? throw new InvalidOperationException("No plan.");
    }
}
