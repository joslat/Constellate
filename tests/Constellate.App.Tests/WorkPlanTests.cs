using System.Text;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// W3's plan and draft, read from a scene built by hand: what a draft may quote, where a tick is placed, which files a tick
/// lists, and when no draft can be made. The ledger's own admission of the same rules is tested in RealLedgerFlowTests.
/// </summary>
public sealed class WorkPlanTests
{
    private const string Coding = "session:coding";
    private const string Outside = "session:outside";
    private static readonly DateTimeOffset At = new(2026, 12, 6, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TheDraftQuotesOnlyTheCurrentApprovedWordsOfEachPracticeTheSessionReceived()
    {
        var scene = Scene();
        var plan = Plan(scene, ("- [ ] Write the importer\n", Coding));
        Rule(scene, "testing.style", "p1", "Practice one.", DecisionKind.Practice, head: false);
        Rule(scene, "testing.style", "p2", "Practice two.", DecisionKind.Practice, head: true);
        Rule(scene, "review.tone", "q1", "Say it plainly.", DecisionKind.Preference, head: true);
        Rule(scene, "code.size", "r1", "Keep files small.", DecisionKind.Rule, head: true);

        // Received only the replaced revision: nothing is quoted.
        Deliver(scene, "p1");
        Assert.Empty(Draft(scene, plan).Received);

        // The current revision, a preference and a rule: the practice's current words and the preference are quoted.
        Deliver(scene, "p2");
        Deliver(scene, "q1");
        Deliver(scene, "r1");
        Assert.Equal(new[] { ("p2", "Practice two."), ("q1", "Say it plainly.") }, Draft(scene, plan).Received.Select(item => (item.Revision, item.Text)));

        // Retracted for future delivery: no longer quoted. A retraction only proposed or approved, not yet in effect, changes nothing.
        scene.RuleRetractions[Guid.NewGuid()] = new(Guid.NewGuid(), "q1", "Withdrawn.", At, 9, "approval");
        Assert.Equal(2, Draft(scene, plan).Received.Count);
        scene.RuleRetractions[Guid.NewGuid()] = new(Guid.NewGuid(), "q1", "Withdrawn.", At, 10, "approval", new("o/r", "b", 1, "c", 2));
        Assert.Equal("p2", Assert.Single(Draft(scene, plan).Received).Revision);

        // A waiting proposal of the same key is not quoted either.
        scene.Rules["p3"] = new("p3", "testing.style", "Practice three.", "agent-inferred", "proposed", At, Coding) { Kind = DecisionKind.Practice };
        Deliver(scene, "p3");
        Assert.Equal("p2", Assert.Single(Draft(scene, plan).Received).Revision);
    }

    [Fact]
    public void ATickIsPlacedInTheVersionItFirstAppearsInAndTheFileListsStartAtTheFirstRecordedVersion()
    {
        var scene = Scene();
        Other(scene, "src/Earlier.cs", 1);
        var plan = Plan(scene, ("- [x] Write the importer\n- [ ] Write the exporter\n- [ ] Add the tests\n", Coding),
            ("- [x] Write the importer\n- [x] Write the exporter\n- [ ] Add the tests\n", Coding), startAt: 2,
            between: [("src/Exporter.cs", 4)], after: [("tests/ImporterTests.cs", 7)]);

        var (first, second, third) = (plan.Steps[0], plan.Steps[1], plan.Steps[2]);
        Assert.True(first.TickedWhenFirstRecorded);
        Assert.Empty(first.FilesBefore);
        Assert.False(second.TickedWhenFirstRecorded);
        Assert.Equal(plan.Version, second.TickedIn);
        Assert.Equal(new[] { "src/Exporter.cs" }, second.FilesBefore.Select(file => file.Path));
        Assert.Null(third.TickedIn);
        Assert.Equal(new[] { "tests/ImporterTests.cs" }, plan.FilesSinceLastTick.Select(file => file.Path));
        Assert.False(plan.WrittenOutside);

        // With no tick, the files listed still start at the plan's first recorded version.
        var open = Plan(Scene(), ("- [ ] Write the importer\n", Coding), startAt: 2, between: [], after: [("src/Importer.cs", 5)],
            before: [("src/Earlier.cs", 1)]);
        Assert.Equal(new[] { "src/Importer.cs" }, open.FilesSinceLastTick.Select(file => file.Path));
    }

    [Fact]
    public void APlanWrittenOutsideIsMarkedAndAStepPastTheBoundOrTooManyOpenStepsGetNoDraftAndSayWhy()
    {
        var outside = Plan(Scene(), ("- [ ] Write the importer\n", Outside));
        Assert.True(outside.WrittenOutside);
        Assert.NotNull(Draft(Scene(), outside));

        var lines = string.Concat(Enumerable.Range(1, OverseerPlanFollowUp.MaxStep + 1)
            .Select(number => number <= OverseerPlanFollowUp.MaxStep ? "- [x] Done " + number + "\n" : "- [ ] Past the bound\n"));
        var scene = Scene();
        var past = Plan(scene, (lines, Coding));
        Assert.Null(past.Draft(scene, Coding, Guid.NewGuid(), false, 1, out var why));
        Assert.Equal("No draft: step " + (OverseerPlanFollowUp.MaxStep + 1) + " is open, and a follow-up names steps up to " +
            OverseerPlanFollowUp.MaxStep + " only.", why);

        var many = Plan(scene, (string.Concat(Enumerable.Range(1, OverseerPlanFollowUp.MaxOpen + 1).Select(number => "- [ ] Step " + number + "\n")), Coding));
        Assert.Null(many.Draft(scene, Coding, Guid.NewGuid(), false, 1, out why));
        Assert.Equal("No draft: " + (OverseerPlanFollowUp.MaxOpen + 1) + " steps are open, and one follow-up names at most " +
            OverseerPlanFollowUp.MaxOpen + ".", why);

        var done = Plan(scene, ("- [x] Write the importer\n", Coding));
        Assert.Null(done.Draft(scene, Coding, Guid.NewGuid(), false, 1, out why));
        Assert.Null(why);
    }

    /// <summary>
    /// A step whose words start with its own number ("1. ", "2) ", "Step 3: ") is quoted without repeating it: "Next: step 3:
    /// Queries module.", not "Next: step 3: 3. Queries module." (6 December rehearsal). The step's number stays its place in
    /// the plan, as recorded in the draft; words that start with another number are quoted as written.
    /// </summary>
    [Fact]
    public void TheDraftQuotesAStepThatStartsWithItsOwnNumberWithoutRepeatingIt()
    {
        (string Plan, int Step, string Quoted)[] cases =
        [
            ("- [ ] 1. Relate loader module: load the WASM once.\n- [ ] 2. Recipe data\n", 1, "Relate loader module: load the WASM once."),
            ("- [x] 1. Relate loader module\n- [ ] 2) Recipe data and graph seeding\n", 2, "Recipe data and graph seeding."),
            ("- [x] Loader\n- [x] Data\n- [ ] Step 3: Queries module\n", 3, "Queries module."),
            ("- [x] Loader\n- [ ] step 2. Page UI\n", 2, "Page UI."),
            ("- [x] Loader\n- [ ] 7. Seven is another number\n", 2, "7. Seven is another number."),
            ("- [ ] 1.5x faster pages\n", 1, "1.5x faster pages."),
            ("- [ ] 1.\n", 1, "1.")
        ];
        foreach (var (lines, step, quoted) in cases)
        {
            var scene = Scene();
            var draft = Draft(scene, Plan(scene, (lines, Coding)));
            Assert.Equal(step, draft.Open[0]);
            Assert.Contains(" Next: step " + step + ": " + quoted + "\nPractices you received:", draft.Prompt, StringComparison.Ordinal);
            Assert.Equal(draft.Prompt, OverseerPlanFollowUp.Compose(draft.Open, draft.Step, draft.Received));
        }
    }

    private static ReplayScene Scene()
    {
        var scene = new ReplayScene("workspace");
        scene.TaskBriefs["task:coding"] = "Build the importer.";
        scene.Sessions[Coding] = new(Coding, "Coding", HarnessId.ClaudeCode, At, Task: "task:coding");
        scene.Sessions[Outside] = new(Outside, "Coding", HarnessId.ClaudeCode, At, Task: "task:outside");
        return scene;
    }

    private static OverseerPlanFollowUp Draft(ReplayScene scene, WorkPlan plan) =>
        plan.Draft(scene, Coding, Guid.NewGuid(), false, 1, out _) ?? throw new InvalidOperationException("No draft.");

    private static void Rule(ReplayScene scene, string key, string id, string text, string kind, bool head)
    {
        scene.Rules[id] = new(id, key, text, "user-stated", "approved", At) { Kind = kind };
        if (head) scene.Heads[key] = id;
    }

    private static void Deliver(ReplayScene scene, string revision) =>
        scene.Deliveries.Add(new("packet:" + revision + ":" + scene.Deliveries.Count, Coding, revision, "tool returned", At));

    private static ArtifactNode Other(ReplayScene scene, string path, long sequence) =>
        scene.Artifacts[path + "@" + sequence] = new(path + "@" + sequence, path, "sha256:" + new string('0', 64), Coding, null)
        {
            ObservationSequence = sequence
        };

    /// <summary>The plan from its recorded versions in order, the first at <paramref name="startAt"/> and each next two later,
    /// with other files recorded before the first, between the first two, and after the last.</summary>
    private static WorkPlan Plan(ReplayScene scene, (string Text, string Session) first, (string Text, string Session)? second = null,
        long startAt = 2, (string Path, long Sequence)[]? between = null, (string Path, long Sequence)[]? after = null,
        (string Path, long Sequence)[]? before = null)
    {
        foreach (var (path, sequence) in (before ?? []).Concat(between ?? []).Concat(after ?? [])) Other(scene, path, sequence);
        foreach (var earlier in scene.Artifacts.Values.Where(file => file.Path == OverseerPlanFollowUp.PlanPath).ToArray())
            scene.Artifacts.Remove(earlier.Id);
        var bytes = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        (string Text, string Session)[] written = second is { } next ? [first, next] : [first];
        foreach (var (version, index) in written.Select((version, index) => (version, index)))
        {
            var id = "plan:" + index;
            scene.Artifacts[id] = new(id, OverseerPlanFollowUp.PlanPath, "sha256:" + new string('1', 64), version.Session, null)
            {
                ObservationSequence = startAt + index * 4
            };
            bytes[id] = Encoding.UTF8.GetBytes(version.Text);
        }
        return WorkPlan.From(scene, _ => At, version => bytes.GetValueOrDefault(version.Id)) ?? throw new InvalidOperationException("No plan.");
    }
}
