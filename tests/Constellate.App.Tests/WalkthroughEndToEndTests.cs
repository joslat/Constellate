using System.Net;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Store.Relate;
using Neo4j.Driver;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The film's walkthrough, end to end, through the product's own store (the pinned Relate binary), mind host, bridge, launcher,
/// file hooks, home store and window, the way the film shows it. Each step is asserted on the screen and in the store.
/// The Claude Code process is <see cref="ControlledOwnedClaudeChild"/>: no model runs. It proposes, reads and writes only what this
/// test tells it to, so this shows what the product does with each act of a session, not that a model would act so.
/// <see cref="TheWalkWithTheRealClaudeCode"/> runs the model's part once with the real Claude Code, only when asked.
/// </summary>
public sealed class WalkthroughEndToEndTests(ITestOutputHelper output)
{
    // What the owner says in session 1's brief, and the keys the session proposes them under.
    private const string RuleKey = "project.database";
    private const string RuleSaid = "This is to be built with Relate.";
    /// <summary>The owner approves the rule in other words than the session proposed: the words kept are the ones typed.</summary>
    private const string RuleApproved = "Build it on Relate: Relate is the only database.";
    private const string PreferenceKey = "code.style";
    private const string PreferenceSaid = "I like DRY, KISS and SRP.";
    private const string PracticeKey = "testing.practice";
    private const string PracticeSaid = "Write a unit test for every part and an integration test for the page.";
    private const string TaskKey = "recipes.file";
    private const string TaskSaid = "Keep the recipes in one JSON file, recipes.json.";
    private const string BriefTitle = "Build the cooking page.";
    private const string Brief = BriefTitle + "\n" + RuleSaid + " " + PreferenceSaid + " " + PracticeSaid + " For this task only: " +
        "keep the recipes in one JSON file, recipes.json. Write the plan in PLAN.md first.";
    private const string ReadBack = "Read back what was kept.";
    private const string ReadEach = "Quote each one's words.";
    private const string NextBrief = "Take the steps in PLAN.md.";
    private const string LaterBrief = "Also list the recipes I am one ingredient short of.";
    private const string OtherBrief = "Write the shopping list page.";

    // The product's words, copied from its source. A wording change must fail a test here.
    private const string Questions = "Are you done with the plan? Is the code simple, without repetition, one job per part (KISS, DRY, SRP)? " +
        "Where are the unit and integration tests?";
    private const string OverseerAuthor = "Overseer · sent on your behalf";
    private const string Done = "Keep going ended: every step in PLAN.md is ticked.";
    private const string KeepGoing = "Keep going until every step is ticked";
    private const string Kept = "Kept as a personal rule in the home store.";
    private const string FromPersonal = "from your personal memory";
    private const string ListGivesNoWords = "The list names each item without its words: to know, follow or quote an item's words, read it with read_decision.";
    private const string WorkspaceScope = "Workspace · shared through .mind/";
    private const string TaskScope = "Task · kept for “" + BriefTitle + "” only";

    private static readonly string[] Steps =
    [
        "Write the recipes in recipes.json", "Write the matcher in src/match.js", "Write the page in index.html and src/app.js",
        "Add a unit test for each part", "Add an integration test for the page", "List the recipes one ingredient short", "Test the one-short list"
    ];

    private const string Page = "<!doctype html><title>What can I cook?</title><script type=\"module\" src=\"src/app.js\"></script>";
    private const string AppModule = "import { match } from './match.js';\ndocument.title = match(['eggs', 'flour', 'milk', 'butter']);\n";
    private const string MatchModule = "export const match = have => have.includes('eggs') ? 'Pancakes' : 'Nothing yet';\n";

    [AvaloniaFact]
    public async Task TheWalkthroughFromTheFirstSentenceToASecondWorkspaceAsTheFilmShowsIt()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var script = new Script(Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder));
        var home = Path.Combine(paths.Root, "profile", ".constellate", "home");
        var options = paths.Options with
        {
            Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable, HomeRoot = home
        };
        var first = WorkspaceSelection.New(paths.Root, "cooking-a");
        Walk? walk = null;
        try
        {
            // ── Workspace A, fresh: a new Git workspace and a new store, with nothing in its memory. ──────────────────────────
            walk = await Walk.OpenAsync(output, options with { WorkspacePath = first.Checkout, DesktopSelection = first }, script, controlled: true);
            await walk.Owner.PersonalOverlaySync.WaitAsync(TimeSpan.FromSeconds(90), ct);
            Assert.Equal(new PersonalOverlayResult(0, 0, false), walk.Owner.PersonalOverlayLast);
            Assert.Empty(walk.Controller.Scene.Rules);
            Assert.Empty(walk.Controller.Scene.Sessions);

            // ── Session 1, its chat kept: the brief says a rule, a preference, a practice and one thing for this task only. ──
            // The session proposes the four, with their kinds and scopes, and writes the plan: five open steps.
            script.Reset();
            script.SkipLookup(1);
            script.Calls(1,
                Propose(RuleKey, RuleSaid, "rule"), Propose(PreferenceKey, PreferenceSaid, "preference"),
                Propose(PracticeKey, PracticeSaid, "practice"), Propose(TaskKey, TaskSaid, "practice", "task"));
            script.Writes(1, ("PLAN.md", Plan(0, 5)));
            var one = await walk.StartSessionAsync(Brief, keepChat: true);
            Assert.Equal(new[] { "propose_revision", "propose_revision", "propose_revision", "propose_revision" },
                walk.Journal("call").Select(call => call.GetProperty("name").GetString()));
            Assert.All(walk.Journal("call"), call => Assert.False(call.GetProperty("error").GetBoolean()));
            // The launch kept the chat: Claude Code was not told to drop its session.
            Assert.DoesNotContain("--no-session-persistence", walk.Launches().Single());
            var pending = walk.Controller.Scene.PendingProposals;
            Assert.Equal(new[]
            {
                (PreferenceKey, (string?)PreferenceSaid, DecisionKind.Preference, DecisionScope.Workspace, (string?)null),
                (RuleKey, RuleSaid, DecisionKind.Rule, DecisionScope.Workspace, null),
                (TaskKey, TaskSaid, DecisionKind.Practice, DecisionScope.Task, one.Task),
                (PracticeKey, PracticeSaid, DecisionKind.Practice, DecisionScope.Workspace, null)
            }, pending.OrderBy(rule => rule.Key, StringComparer.Ordinal).Select(rule => (rule.Key, rule.Text, rule.Kind, rule.Scope, rule.Task)));
            Assert.Empty(walk.Controller.Scene.Heads);
            // Its first stop, with the plan's five steps open: the Overseer drafts and sends nothing. It received nothing yet.
            walk.Inspect(one);
            Assert.Equal(Draft([1, 2, 3, 4, 5]), await walk.DraftAsync());
            await walk.QuietAsync();
            Assert.Empty(walk.OverseerCommands(one));

            // Each proposal is approved in the composer with the owner's exact words. Memory lists each with its kind and scope.
            walk.Controller.SetView(ReplayView.Memory);
            walk.Settle();
            Assert.Equal(new[] { "Rule", "Preference", "Practice", "Practice" }, new[] { RuleKey, PreferenceKey, PracticeKey, TaskKey }.Select(walk.Kind));
            Assert.Equal(TaskScope, walk.Scope(TaskKey));
            await walk.ApproveAsync(RuleKey, RuleApproved, "Approve rule");
            await walk.ApproveAsync(PreferenceKey, PreferenceSaid, "Approve preference");
            await walk.ApproveAsync(PracticeKey, PracticeSaid, "Approve practice");
            await walk.ApproveAsync(TaskKey, TaskSaid, "Approve practice for this task");
            RuleNode Head(string key) => walk.Controller.Scene.Rules[walk.Controller.Scene.Heads[key]];
            Assert.Equal(new[]
            {
                (RuleApproved, DecisionKind.Rule, DecisionScope.Workspace), (PreferenceSaid, DecisionKind.Preference, DecisionScope.Workspace),
                (PracticeSaid, DecisionKind.Practice, DecisionScope.Workspace), (TaskSaid, DecisionKind.Practice, DecisionScope.Task)
            }, new[] { RuleKey, PreferenceKey, PracticeKey, TaskKey }.Select(key => (Head(key).Text!, Head(key).Kind, Head(key).Scope)));
            Assert.All(new[] { RuleKey, PreferenceKey, PracticeKey, TaskKey }, key => Assert.Equal(("user-stated", "approved"), (Head(key).Basis, Head(key).State)));
            // The words are kept exactly, byte for byte: the rule's are the owner's own, not the session's proposal.
            Assert.Equal(Encoding.UTF8.GetBytes(RuleApproved), Encoding.UTF8.GetBytes(Head(RuleKey).Text!));
            Assert.Empty(walk.Controller.Scene.PendingProposals);
            walk.Controller.SetView(ReplayView.Memory);
            walk.Settle();
            Assert.Equal(new[] { "Rule", "Preference", "Practice", "Practice" }, new[] { RuleKey, PreferenceKey, PracticeKey, TaskKey }.Select(walk.Kind));
            Assert.Equal(new[] { WorkspaceScope, WorkspaceScope, WorkspaceScope, TaskScope }, new[] { RuleKey, PreferenceKey, PracticeKey, TaskKey }.Select(walk.Scope));
            // "Shared through .mind/": the workspace's three are written there, in the owner's words; the task's item is not.
            await walk.UntilAsync(() => walk.Controller.Document.Records.Count(record => record.Event.Kind == SceneKind.InputAnswered &&
                record.Event.Payload.TryGetProperty("Decision", out _) && record.Metadata.Export == ExportStatus.Succeeded) == 3, "the workspace's items were written to .mind/");
            var mind = Path.Combine(first.Checkout, ".mind");
            var shared = Directory.GetFiles(mind, "*", SearchOption.AllDirectories).Select(File.ReadAllText).ToArray();
            Assert.All(new[] { RuleApproved, PreferenceSaid, PracticeSaid }, words => Assert.Contains(shared, text => text.Contains(words, StringComparison.Ordinal)));
            Assert.DoesNotContain(shared, text => text.Contains(TaskSaid, StringComparison.Ordinal));

            // Asked to read back what was kept, session 1 first lists (finding 8, LN1). It is named the four items, each with its
            // kind, scope, state and head revision, and given none of their words. Listing is not receiving: the ledger records
            // no delivery and the screen draws none. The launch told it that words come only from read_decision.
            Assert.Contains(ListGivesNoWords, walk.Launches().Single()[Array.IndexOf(walk.Launches().Single(), "--append-system-prompt") + 1], StringComparison.Ordinal);
            script.Calls(2, List(one.Task!));
            await walk.SendAsync(one, ReadBack);
            var list = walk.Journal("call").Last();
            Assert.Equal("list_decisions", list.GetProperty("name").GetString());
            Assert.False(list.GetProperty("error").GetBoolean());
            var listedText = list.GetProperty("content").GetString()!;
            Assert.All(new[] { RuleSaid, RuleApproved, PreferenceSaid, PracticeSaid, TaskSaid, "Relate", "DRY", "recipes.json" },
                words => Assert.DoesNotContain(words, listedText, StringComparison.Ordinal));
            using (var listing = JsonDocument.Parse(listedText))
            {
                Assert.All(listing.RootElement.EnumerateArray(), row => Assert.Equal(new[] { "Key", "Kind", "Scope", "State", "Basis", "Revision" },
                    row.EnumerateObject().Select(property => property.Name)));
                Assert.Equal(new[]
                {
                    (PreferenceKey, DecisionKind.Preference, DecisionScope.Workspace, Head(PreferenceKey).Id),
                    (RuleKey, DecisionKind.Rule, DecisionScope.Workspace, Head(RuleKey).Id),
                    (TaskKey, DecisionKind.Practice, DecisionScope.Task, Head(TaskKey).Id),
                    (PracticeKey, DecisionKind.Practice, DecisionScope.Workspace, Head(PracticeKey).Id)
                }, listing.RootElement.EnumerateArray().Select(row => (row.GetProperty("Key").GetString()!, row.GetProperty("Kind").GetString()!,
                    row.GetProperty("Scope").GetString()!, row.GetProperty("Revision").GetString()!)).OrderBy(row => row.Item1, StringComparer.Ordinal));
                Assert.All(listing.RootElement.EnumerateArray(), row => Assert.Equal(("approved", "user-stated"),
                    (row.GetProperty("State").GetString(), row.GetProperty("Basis").GetString())));
            }
            Assert.DoesNotContain(walk.Controller.Scene.Deliveries, delivery => delivery.Session == one.Id);
            Assert.Empty(walk.GivenLines(one));
            Assert.DoesNotContain(walk.TimelineMarks(), mark => mark.StartsWith("packet:", StringComparison.Ordinal));

            // Asked for the words, session 1 reads each item and is given all four; the task's own item is marked "for this task".
            script.Calls(3, Read(RuleKey), Read(PreferenceKey), Read(PracticeKey), Read(TaskKey));
            await walk.SendAsync(one, ReadEach);
            Assert.All(walk.Journal("call").TakeLast(4), call => Assert.False(call.GetProperty("error").GetBoolean()));
            // Each read is a delivery, drawn on the Timeline.
            Assert.Equal(4, walk.Controller.Scene.Deliveries.Count(delivery => delivery.Session == one.Id));
            Assert.All(walk.Controller.Scene.Deliveries.Where(delivery => delivery.Session == one.Id),
                delivery => Assert.Contains(delivery.Packet, walk.TimelineMarks()));
            Assert.Equal(new[] { "Rule · " + RuleKey, "Preference · " + PreferenceKey, "Practice · " + PracticeKey, "Practice · " + TaskKey + " · for this task" },
                walk.GivenLines(one));
            // The Overseer quotes what this session received, each with its scope.
            walk.Inspect(one);
            Assert.Equal(Draft([1, 2, 3, 4, 5], ("Preference", PreferenceSaid), ("Practice", PracticeSaid), ("For this task, practice", TaskSaid)),
                await walk.DraftAsync());

            // ── The preference and the practice are kept as personal, with the window's own control and its confirmation. ──
            await walk.KeepAsPersonalAsync(PreferenceKey);
            await walk.KeepAsPersonalAsync(PracticeKey);
            var kept = await new HomeStore(home).ReadAsync(ct);
            Assert.Equal(new[] { (PreferenceKey, PreferenceSaid, DecisionKind.Preference), (PracticeKey, PracticeSaid, DecisionKind.Practice) },
                kept.Items.Select(item => (item.Key!, item.Words, item.Kind)).OrderBy(item => item.Item1 == PracticeKey));
            // Copied into this workspace too, where the workspace's own item uses each key: overridden here, and not given.
            await walk.UntilAsync(() => walk.Controller.Scene.PersonalHeads.ContainsKey(PreferenceKey) && walk.Controller.Scene.PersonalHeads.ContainsKey(PracticeKey),
                "the personal copies are in workspace A");
            Assert.Equal((PreferenceKey, PracticeKey), (walk.Controller.Scene.OverriddenBy(PreferenceKey, null), walk.Controller.Scene.OverriddenBy(PracticeKey, null)));
            // The Personal scope shows them.
            var listed = await walk.PersonalScopeAsync();
            Assert.Contains(PreferenceSaid, listed);
            Assert.Contains(PracticeSaid, listed);
            Assert.Equal(new[]
            {
                "Overridden in this workspace by the workspace's " + PreferenceKey + ": its own item is given instead.",
                "Overridden in this workspace by the workspace's " + PracticeKey + ": its own item is given instead."
            }, walk.NamedAll("PersonalRuleOverriddenHere").Order(StringComparer.Ordinal));
            walk.WorkspaceScope();
            await walk.EndAsync(one);

            // ── Session 2 continues the open task: given the rule, the preference, the practice and the task's own item. ───────
            // It ticks steps 1 and 2 and stops.
            script.Reset();
            script.SkipLookup(1);
            script.Calls(1, Read(RuleKey), Read(PreferenceKey), Read(PracticeKey), Read(TaskKey));
            script.Writes(1, ("recipes.json", "{\"recipes\":[{\"name\":\"Pancakes\",\"needs\":[\"eggs\",\"flour\",\"milk\",\"butter\"]}]}\n"),
                ("PLAN.md", Plan(1, 5)), ("src/match.js", MatchModule), ("PLAN.md", Plan(2, 5)));
            // Sent the Overseer's drafts under "Keep going", it takes step 3, then 4, then 5.
            script.Writes(2, ("index.html", Page), ("src/app.js", AppModule), ("PLAN.md", Plan(3, 5)));
            script.Writes(3, ("tests/match.test.js", "import { match } from '../src/match.js';\n"), ("PLAN.md", Plan(4, 5)));
            script.Writes(4, ("tests/page.test.js", "// The page answers Pancakes.\n"), ("PLAN.md", Plan(5, 5)));
            // The form's default is to continue the open task, session 1's: session 2 works on the same task, with its own words.
            var two = await walk.StartSessionAsync(NextBrief);
            Assert.Equal(one.Task, two.Task);
            Assert.NotEqual(one.Id, two.Id);
            // What it was told is its own instruction; the task's brief stays as session 1's owner wrote it.
            Assert.Equal((1, NextBrief), (walk.Journal("message").Last().GetProperty("turn").GetInt32(), walk.Journal("message").Last().GetProperty("text").GetString()));
            Assert.Equal(Brief, walk.Controller.Scene.TaskBriefs[one.Task!]);
            walk.ShowsTaskAndInstruction(two, Brief, NextBrief);
            walk.ShowsTaskAndInstruction(one, Brief, null);
            // The item kept "for this task" reaches it: all four reads are answered, the fourth marked for this task.
            Assert.All(walk.Journal("call").TakeLast(4), call => Assert.False(call.GetProperty("error").GetBoolean()));
            Assert.Contains(walk.Controller.Scene.Deliveries, delivery => delivery.Session == two.Id && delivery.Revision == Head(TaskKey).Id);
            Assert.Equal(new[] { "Rule · " + RuleKey, "Preference · " + PreferenceKey, "Practice · " + PracticeKey, "Practice · " + TaskKey + " · for this task" },
                walk.GivenLines(two));
            // Each delivery is drawn on the Timeline, in session 2's lane.
            Assert.All(walk.Controller.Scene.Deliveries.Where(delivery => delivery.Session == two.Id),
                delivery => Assert.Contains(delivery.Packet, walk.TimelineMarks()));
            // A workspace key wins over the personal copy: nothing given to it says "from your personal memory".
            Assert.All(walk.Controller.Scene.Deliveries.Where(delivery => delivery.Session == two.Id),
                delivery => Assert.NotEqual(DecisionScope.Personal, walk.Controller.Scene.RevisionOf(delivery.Revision)!.Scope));
            Assert.DoesNotContain(walk.InspectorTexts(), text => text?.Contains(FromPersonal, StringComparison.Ordinal) == true);

            // The Overseer's draft names steps 3 to 5, quotes the items with their scope, the task's own among them, and asks about
            // KISS, DRY, SRP and the tests.
            walk.Inspect(two);
            var second = Draft([3, 4, 5], ("Preference", PreferenceSaid), ("Practice", PracticeSaid), ("For this task, practice", TaskSaid));
            Assert.Equal(second, await walk.DraftAsync());
            Assert.Contains("(KISS, DRY, SRP)? Where are the unit and integration tests?", second, StringComparison.Ordinal);
            await walk.QuietAsync();
            Assert.Empty(walk.OverseerCommands(two));

            // Keep going: a follow-up after each stop, each recorded as sent on the owner's behalf, until every step is ticked.
            walk.Press("OverseerPlanKeepGoing");
            // No limit on messages (8 December): the count is what the ledger holds, and the first message may be recorded already.
            Assert.Matches("^" + KeepGoing + " · allowed · (0 messages|1 message) sent$", walk.Named("OverseerPlanStanding"));
            await walk.UntilAsync(() => walk.Named("OverseerPlanNotice") == Done, "keep going ended");
            await walk.QuietAsync();
            var sent = walk.OverseerCommands(two);
            Assert.Equal(new[] { second, Draft([4, 5], ("Preference", PreferenceSaid), ("Practice", PracticeSaid), ("For this task, practice", TaskSaid)),
                Draft([5], ("Preference", PreferenceSaid), ("Practice", PracticeSaid), ("For this task, practice", TaskSaid)) }, sent.Select(command => command.Text));
            Assert.Equal(new[] { 1, 2, 3 }, sent.Select(command => command.OverseerPlan!.Ordinal));
            Assert.All(sent, command => Assert.True(command.OverseerPlan!.Standing && command.ByOverseer));
            Assert.Single(sent.Select(command => command.OverseerPlan!.Permission).Distinct());
            Assert.InRange(sent.Length, 1, OverseerPlanFollowUp.StandingCap);
            Assert.All(Enumerable.Range(1, 5), step => Assert.StartsWith("[x] ", walk.Named("PlanStep" + step)));
            Assert.Null(walk.Named("OverseerPlanDraft"));
            walk.Inspect(two);
            walk.Click("OpenConversationSession");
            var overseer = walk.Bubbles("RecordedFollowUpText").Where(bubble => sent.Any(command => command.Text == bubble[1])).ToArray();
            Assert.Equal(sent.Length, overseer.Length);
            Assert.All(overseer, bubble => Assert.Equal(OverseerAuthor, bubble[0]));

            // ── Open on index.html: the page is served from the workspace on 127.0.0.1 and the browser is sent there. ─────────
            var page = Assert.Single(walk.Controller.Scene.Artifacts.Values, file => file.Path == "index.html");
            Assert.Equal(two.Id, page.Session);
            var opened = new List<string>();
            walk.Window.OpenWithShell = opened.Add;
            walk.Controller.SetView(ReplayView.Timeline);
            walk.Controller.Select(page.Id, InspectorTab.Inspector);
            walk.Settle();
            walk.Click("OpenRecordedFile");
            await walk.Window.FileOpenCompletion.WaitAsync(TimeSpan.FromSeconds(30), ct);
            // The Inspector shows the page's recorded source, read from the ledger, under what Open did.
            await walk.UntilAsync(() => walk.Window.GetLogicalDescendants().OfType<TextBox>().SingleOrDefault(box => box.Name == "RecordedArtifactSource")?.Text == Page,
                "the page's recorded source was shown");
            var server = Assert.IsType<WorkspacePageServer>(walk.Window.PageServer);
            Assert.Equal(IPAddress.Loopback, server.Endpoint.Address);
            var address = $"http://127.0.0.1:{server.Endpoint.Port}/index.html";
            Assert.Equal([address], opened);
            Assert.Equal($"Served from this workspace on this computer only ({address}) and opened in your browser. index.html matches its " +
                "recorded version; the files it loads are served as they are on disk now.", walk.Named("RecordedFileOpenNote"));
            using (var http = new HttpClient(new SocketsHttpHandler { UseProxy = false }))
            {
                Assert.Equal(Page, await http.GetStringAsync(address, ct));
                using var module = await http.GetAsync($"http://127.0.0.1:{server.Endpoint.Port}/src/app.js", ct);
                Assert.Equal((HttpStatusCode.OK, "text/javascript", AppModule),
                    (module.StatusCode, module.Content.Headers.ContentType?.MediaType, await module.Content.ReadAsStringAsync(ct)));
                Assert.Equal(MatchModule, await http.GetStringAsync($"http://127.0.0.1:{server.Endpoint.Port}/src/match.js", ct));
            }

            // ── Timeline: the sessions are Coding 1 and Coding 2. A words mark opens that turn in the Conversation tab. ─────────
            walk.Controller.SetView(ReplayView.Timeline);
            walk.Controller.Select(two.Id, InspectorTab.Inspector);
            walk.Settle();
            Assert.Equal(("Coding 1", "Coding 2"), (walk.Controller.Scene.Sessions[one.Id].Name, walk.Controller.Scene.Sessions[two.Id].Name));
            Assert.All(new[] { one, two }, session => Assert.Equal("Coding", walk.Controller.Scene.Sessions[session.Id].Role));
            Assert.Equal(new[] { "Coding 1", "Coding 2" }, walk.TimelineLanes(one, two));
            Assert.Contains("Coding 2", walk.InspectorTexts());
            foreach (var (session, reply) in new[] { (one, 2), (two, 3) })
            {
                var turn = walk.Reply(session, reply);
                Assert.Equal("Controlled reply " + reply + ".", turn.Text);
                walk.OpenTurnInConversation(turn, session);
            }
            // Go to start, then Play recording, then Go to end leave the scene as it was.
            await walk.ReplayTransportLeavesTheSceneAsItWasAsync();

            // ── Session 3, started as a new task, is told nothing about the practices. ─────────────────────────────────────────
            await walk.EndAsync(two);
            script.Reset();
            script.SkipLookup(1);
            script.Calls(1, Read(RuleKey), Read(PreferenceKey), Read(PracticeKey), Read(TaskKey));
            script.Writes(1, ("PLAN.md", Plan(5, 7)));
            script.Writes(2, ("src/short.js", "export const short = () => [];\n"), ("PLAN.md", Plan(6, 7)));
            script.Writes(3, ("tests/short.test.js", "import { short } from '../src/short.js';\n"), ("PLAN.md", Plan(7, 7)));
            var three = await walk.StartSessionAsync(LaterBrief, newTask: true);
            Assert.NotEqual(one.Task, three.Task);
            // What it was told is its brief, which names none of the four.
            var told = walk.Journal("message").Last();
            Assert.Equal((1, LaterBrief), (told.GetProperty("turn").GetInt32(), told.GetProperty("text").GetString()));
            Assert.All(new[] { RuleSaid, RuleApproved, PreferenceSaid, PracticeSaid, TaskSaid, "DRY", "unit test" },
                said => Assert.DoesNotContain(said, LaterBrief, StringComparison.Ordinal));
            // It receives the workspace's items, and no personal one, since each personal key is the workspace's too; task 1's item is refused.
            Assert.Equal(new[] { "Rule · " + RuleKey, "Preference · " + PreferenceKey, "Practice · " + PracticeKey }, walk.GivenLines(three));
            var notGiven = walk.Journal("call").Last();
            Assert.True(notGiven.GetProperty("error").GetBoolean());
            Assert.Contains("not_found", notGiven.GetProperty("content").GetString(), StringComparison.Ordinal);
            Assert.DoesNotContain(walk.Controller.Scene.Deliveries, delivery => delivery.Session == three.Id && delivery.Revision == Head(TaskKey).Id);
            Assert.Equal("Coding 3", walk.Controller.Scene.Sessions[three.Id].Name);
            // The Overseer keeps it going.
            walk.Inspect(three);
            var third = Draft([6, 7], ("Preference", PreferenceSaid), ("Practice", PracticeSaid));
            Assert.Equal(third, await walk.DraftAsync());
            walk.Press("OverseerPlanKeepGoing");
            await walk.UntilAsync(() => walk.Named("OverseerPlanNotice") == Done, "keep going ended for session 3");
            await walk.QuietAsync();
            Assert.Equal(new[] { third, Draft([7], ("Preference", PreferenceSaid), ("Practice", PracticeSaid)) },
                walk.OverseerCommands(three).Select(command => command.Text));
            Assert.All(Enumerable.Range(1, 7), step => Assert.StartsWith("[x] ", walk.Named("PlanStep" + step)));

            // What each session received, from each rung, as the screen shows it.
            var shown = new[] { one, two, three }.ToDictionary(session => walk.Controller.Scene.Sessions[session.Id].Name!,
                session => walk.GivenItems(session));
            // Nothing personal or kept for a task is written to .mind/.
            Assert.DoesNotContain(Directory.GetFiles(mind, "*", SearchOption.AllDirectories), file => File.ReadAllText(file).Contains(TaskSaid, StringComparison.Ordinal));
            var store = walk.Owner.DataDirectory;
            var workspaceA = walk.Owner.Workspace;
            var ruleIdsA = walk.Controller.Scene.Rules.Values.Where(rule => rule.Scope != DecisionScope.Personal)
                .Select(rule => rule.Id).ToHashSet(StringComparer.Ordinal);
            Assert.NotEmpty(ruleIdsA);
            await walk.DisposeAsync();
            walk = null;

            // ── demo/queries/05 on workspace A's store returns, per session, exactly what the screen showed. ──────────────────
            var rows = await QueryAsync(store, "05-what-each-session-received-by-rung.cypher");
            output.WriteLine(string.Join(Environment.NewLine, rows.Select(row => string.Join(" | ", row))));
            Assert.Equal(new[] { "Coding 1", "Coding 2", "Coding 3" }, rows.Select(row => row[0]).Distinct());
            foreach (var (name, items) in shown)
                Assert.Equal(items.OrderBy(item => item.Rung, StringComparer.Ordinal).ThenBy(item => item.Key, StringComparer.Ordinal).ThenBy(item => item.Words, StringComparer.Ordinal),
                    rows.Where(row => row[0] == name).Select(row => new GivenItem(row[2], row[3], row[4], row[5])));
            // Sessions 1 and 2 worked on one task, whose brief is session 1's; session 3 on its own.
            Assert.Equal(new[] { Brief, LaterBrief }, rows.Select(row => row[1]).Distinct());
            // The task rung appears for each session of that task, and for no other; the rule's words are the owner's, as approved.
            Assert.Equal(new[] { new[] { "Coding 1", Brief, "task", "practice", TaskKey, TaskSaid }, new[] { "Coding 2", Brief, "task", "practice", TaskKey, TaskSaid } },
                rows.Where(row => row[2] == "task"));
            Assert.Equal(RuleApproved, Assert.Single(rows, row => row[0] == "Coding 3" && row[4] == RuleKey)[5]);
            Assert.DoesNotContain(rows, row => row[2] == "personal");

            // ── Workspace A, opened again: the same sessions on the same tasks, and session 2's own words beside the brief. ──────
            var existing = await WorkspaceSelection.OpenAsync(first.Checkout, ct);
            walk = await Walk.OpenAsync(output, options with { WorkspacePath = existing.Checkout, DesktopSelection = existing }, script, controlled: true);
            await walk.Owner.PersonalOverlaySync.WaitAsync(TimeSpan.FromSeconds(90), ct);
            var again = walk.Controller.Scene;
            Assert.Equal(new[] { ((string?)"Coding 1", one.Task), ("Coding 2", one.Task), ("Coding 3", three.Task) },
                new[] { one, two, three }.Select(session => (again.Sessions[session.Id].Name, again.Sessions[session.Id].Task)));
            Assert.Equal((one.Task, NextBrief), (again.TaskContinuations[two.Id].Task, again.TaskContinuations[two.Id].Instruction));
            Assert.Equal(new[] { two.Id }, again.TaskContinuations.Keys);
            walk.ShowsTaskAndInstruction(two, Brief, NextBrief);
            walk.ShowsTaskAndInstruction(one, Brief, null);
            walk.ShowsTaskAndInstruction(three, LaterBrief, null);
            // The open task now is session 3's: its session started last and it has no outcome. The form offers to continue it.
            Assert.Equal(three.Task, again.OpenTask);
            Assert.Equal("Continue: " + LaterBrief, walk.FormDefault());
            // Replay: at the moment session 2 started, the clock shows the same task, brief and instruction, read-only.
            var startedTwo = walk.Controller.Document.Records.Single(record => record.Event.Kind == SceneKind.SessionStarted && record.Event.Session == two.Id).Event.Seq;
            walk.Controller.Seek(startedTwo);
            walk.Settle();
            Assert.True(walk.Controller.IsReplay);
            Assert.Equal((one.Task, NextBrief), (walk.Controller.Scene.Sessions[two.Id].Task, walk.Controller.Scene.TaskContinuations[two.Id].Instruction));
            Assert.Equal(one.Task, walk.Controller.Scene.OpenTask);
            walk.ShowsTaskAndInstruction(two, Brief, NextBrief);
            // Before the continuation was recorded, the session and its words are not there.
            walk.Controller.Seek(again.TaskContinuations[two.Id].Sequence - 1);
            walk.Settle();
            Assert.False(walk.Controller.Scene.TaskContinuations.ContainsKey(two.Id));
            Assert.False(walk.Controller.Scene.Sessions.ContainsKey(two.Id));
            walk.Click("LiveButton");
            Assert.False(walk.Controller.IsReplay);
            await walk.DisposeAsync();
            walk = null;

            // ── Workspace B, fresh, with the same home store: its first session is given your preference and practice. ─────────
            var other = WorkspaceSelection.New(paths.Root, "cooking-b");
            walk = await Walk.OpenAsync(output, options with { WorkspacePath = other.Checkout, DesktopSelection = other }, script, controlled: true);
            await walk.Owner.PersonalOverlaySync.WaitAsync(TimeSpan.FromSeconds(90), ct);
            Assert.Equal(new PersonalOverlayResult(2, 0, false), walk.Owner.PersonalOverlayLast);
            Assert.NotEqual(workspaceA, walk.Owner.Workspace);
            await walk.UntilAsync(() => walk.Controller.Scene.PersonalHeads.Count == 2, "the personal copies are in workspace B");
            Assert.Empty(walk.Controller.Scene.Heads);
            script.Reset();
            script.SkipLookup(1);
            script.Calls(1, Read(PreferenceKey), Read(PracticeKey), Read(RuleKey), Read(TaskKey));
            script.Writes(1, ("PLAN.md", "- [ ] " + OtherBrief.TrimEnd('.') + "\n"));
            var elsewhere = await walk.StartSessionAsync(OtherBrief);
            Assert.Equal("Coding 1", walk.Controller.Scene.Sessions[elsewhere.Id].Name);
            Assert.Equal(new[] { "Personal preference · " + PreferenceKey + " · " + FromPersonal, "Personal practice · " + PracticeKey + " · " + FromPersonal },
                walk.GivenLines(elsewhere));
            var given = walk.Controller.Scene.Deliveries.Where(delivery => delivery.Session == elsewhere.Id)
                .Select(delivery => walk.Controller.Scene.RevisionOf(delivery.Revision)!).ToArray();
            Assert.Equal(new[] { (PreferenceSaid, DecisionScope.Personal), (PracticeSaid, DecisionScope.Personal) }, given.Select(item => (item.Text!, item.Scope)));
            // Nothing from workspace A's ledger: its rule and its task's item are not found here, and no revision of A's is in B.
            var refusedHere = walk.Journal("call").TakeLast(2).ToArray();
            Assert.All(refusedHere, call => Assert.True(call.GetProperty("error").GetBoolean()));
            Assert.All(refusedHere, call => Assert.Contains("not_found", call.GetProperty("content").GetString(), StringComparison.Ordinal));
            Assert.DoesNotContain(walk.Controller.Scene.Rules.Keys, ruleIdsA.Contains);
            Assert.DoesNotContain(walk.Controller.Scene.Deliveries, delivery => ruleIdsA.Contains(delivery.Revision));
            // The Overseer quotes them as yours.
            walk.Inspect(elsewhere);
            Assert.Equal(Draft([1], ("Personal preference", PreferenceSaid), ("Personal practice", PracticeSaid), step: OtherBrief.TrimEnd('.')),
                await walk.DraftAsync());
            var mindB = Path.Combine(other.Checkout, ".mind");
            if (Directory.Exists(mindB))
                Assert.DoesNotContain(Directory.GetFiles(mindB, "*", SearchOption.AllDirectories), file =>
                    File.ReadAllText(file) is var text && (text.Contains(PreferenceSaid, StringComparison.Ordinal) || text.Contains(PracticeSaid, StringComparison.Ordinal)));
        }
        finally
        {
            if (walk is not null) await walk.DisposeAsync();
        }
    }

    /// <summary>
    /// The model's part of the walk, once, with the real Claude Code (sonnet at low effort, as the app launches it) and the real
    /// mind host. Runs only when CONSTELLATE_REAL_CLAUDE=1; it spends model use, so it is never part of a normal test run. What the
    /// model actually did (its proposals, their kinds and scopes, what it read and what it answered) is written to the test output.
    /// </summary>
    [AvaloniaFact]
    public async Task TheWalkWithTheRealClaudeCode()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("CONSTELLATE_REAL_CLAUDE") == "1",
            "Runs the real Claude Code and spends model use: set CONSTELLATE_REAL_CLAUDE=1 to run it.");
        var claude = RealClaude.Find();
        Assert.True(claude is not null, "The real Claude Code executable was not found the way demo/live.ps1 finds it (the claude command on PATH, " +
            "its npm package's bin/claude.exe, or ~/.local/bin/claude.exe). Set CONSTELLATE_CLAUDE_EXECUTABLE to its path.");
        output.WriteLine("Claude Code: " + claude);
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var home = Path.Combine(paths.Root, "profile", ".constellate", "home");
        var options = paths.Options with { Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = claude, HomeRoot = home };
        var first = WorkspaceSelection.New(paths.Root, "cooking-a");
        const string Ask = "Read the shared rules, preferences and practices and list them, saying which are personal and which are for this task; change no file.";
        // The same four statements as the controlled walk; the plan is written and the steps are not started, to keep the run small.
        const string RealBrief = BriefTitle + "\n" + RuleSaid + " " + PreferenceSaid + " " + PracticeSaid + " For this task only: " +
            "keep the recipes in one JSON file, recipes.json. Write the plan in PLAN.md as five \"- [ ] step\" lines, then stop; do not start the steps.";
        Walk? walk = null;
        try
        {
            walk = await Walk.OpenAsync(output, options with { WorkspacePath = first.Checkout, DesktopSelection = first }, script: null, controlled: false);

            // Session 1: the four statements and "write the plan".
            var one = await walk.StartSessionAsync(RealBrief, keepChat: true);
            var proposals = walk.Controller.Scene.PendingProposals.ToArray();
            output.WriteLine("Session 1 proposed:");
            foreach (var rule in proposals) output.WriteLine("  " + rule.Key + " | kind " + rule.Kind + " | scope " + rule.Scope + " | " + rule.Text);
            output.WriteLine("Session 1 wrote: " + string.Join(", ", walk.Controller.Scene.Artifacts.Values.Select(file => file.Path)));
            output.WriteLine("Session 1 tools: " + string.Join(", ", walk.Tools(one)));
            output.WriteLine("Session 1 answered: " + walk.LastReply(one));
            var forTask = Assert.Single(proposals, rule => rule.Scope == DecisionScope.Task);
            Assert.Equal(one.Task, forTask.Task);
            var shared = proposals.Where(rule => rule.Scope == DecisionScope.Workspace).ToArray();
            Assert.Equal(new[] { DecisionKind.Practice, DecisionKind.Preference, DecisionKind.Rule }, shared.Select(rule => rule.Kind).Order(StringComparer.Ordinal));

            // The owner approves each in the composer, in the owner's own words.
            foreach (var rule in proposals)
            {
                var (words, button) = rule.Scope == DecisionScope.Task ? (TaskSaid, "Approve " + MemoryProjection.KindName(rule.Kind).ToLowerInvariant() + " for this task")
                    : rule.Kind == DecisionKind.Rule ? (RuleApproved, "Approve rule")
                    : rule.Kind == DecisionKind.Preference ? (PreferenceSaid, "Approve preference") : (PracticeSaid, "Approve practice");
                await walk.ApproveAsync(rule.Key, words, button);
                Assert.Equal(words, walk.Controller.Scene.Rules[walk.Controller.Scene.Heads[rule.Key]].Text);
            }
            var preference = shared.Single(rule => rule.Kind == DecisionKind.Preference).Key;
            var practice = shared.Single(rule => rule.Kind == DecisionKind.Practice).Key;
            await walk.KeepAsPersonalAsync(preference);
            await walk.KeepAsPersonalAsync(practice);
            var heads = proposals.Select(rule => walk.Controller.Scene.Heads[rule.Key]).ToHashSet(StringComparer.Ordinal);

            // The same task, asked in session 1's chat: is it given all four, the task's item for this task?
            await walk.SendAsync(one, Ask);
            output.WriteLine("Session 1, asked to read back: tools " + string.Join(", ", walk.Tools(one)));
            output.WriteLine("Session 1 was given: " + string.Join("; ", walk.GivenLines(one)));
            output.WriteLine("Session 1 answered: " + walk.LastReply(one));
            Assert.Subset(walk.Controller.Scene.Deliveries.Where(delivery => delivery.Session == one.Id).Select(delivery => delivery.Revision).ToHashSet(StringComparer.Ordinal), heads);
            Assert.Contains("task", walk.LastReply(one), StringComparison.OrdinalIgnoreCase);
            await walk.EndAsync(one);

            // Session 2 continues the open task (the form's default since the continue-task change), with the short brief:
            // the workspace's items and the task's own item, which a later session of the same task now receives.
            var two = await walk.StartSessionAsync(Ask);
            Assert.Equal(one.Task, two.Task);
            output.WriteLine("Session 2 tools: " + string.Join(", ", walk.Tools(two)));
            output.WriteLine("Session 2 was given: " + string.Join("; ", walk.GivenLines(two)));
            output.WriteLine("Session 2 answered: " + walk.LastReply(two));
            var givenTwo = walk.Controller.Scene.Deliveries.Where(delivery => delivery.Session == two.Id).Select(delivery => delivery.Revision).ToHashSet(StringComparer.Ordinal);
            Assert.Subset(givenTwo, shared.Select(rule => walk.Controller.Scene.Heads[rule.Key]).Append(walk.Controller.Scene.Heads[forTask.Key]).ToHashSet(StringComparer.Ordinal));
            Assert.DoesNotContain(walk.Controller.Scene.Artifacts.Values, file => file.Session == two.Id);
            await walk.EndAsync(two);
            await walk.DisposeAsync();
            walk = null;

            // Workspace B, same home store: the personal preference and practice, marked personal.
            var other = WorkspaceSelection.New(paths.Root, "cooking-b");
            walk = await Walk.OpenAsync(output, options with { WorkspacePath = other.Checkout, DesktopSelection = other }, script: null, controlled: false);
            await walk.Owner.PersonalOverlaySync.WaitAsync(TimeSpan.FromSeconds(90), ct);
            output.WriteLine("Workspace B overlay: " + walk.Owner.PersonalOverlayLast);
            var b = await walk.StartSessionAsync(Ask);
            output.WriteLine("Workspace B session tools: " + string.Join(", ", walk.Tools(b)));
            output.WriteLine("Workspace B session was given: " + string.Join("; ", walk.GivenLines(b)));
            output.WriteLine("Workspace B session answered: " + walk.LastReply(b));
            var givenB = walk.Controller.Scene.Deliveries.Where(delivery => delivery.Session == b.Id)
                .Select(delivery => walk.Controller.Scene.RevisionOf(delivery.Revision)!).ToArray();
            Assert.Equal(new[] { practice, preference }.Order(StringComparer.Ordinal), givenB.Select(item => item.Key).Distinct().Order(StringComparer.Ordinal));
            Assert.All(givenB, item => Assert.Equal(DecisionScope.Personal, item.Scope));
            Assert.Contains("personal", walk.LastReply(b), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            if (walk is not null) await walk.DisposeAsync();
        }
    }

    /// <summary>One item a session was given: the rung it came from, its kind, its key and its words.</summary>
    internal sealed record GivenItem(string Rung, string Kind, string Key, string Words);

    private static object Propose(string key, string text, string kind, string? scope = null) => scope is null
        ? new { name = "propose_revision", arguments = new { key, text, evidence = Array.Empty<object>(), kind } }
        : new { name = "propose_revision", arguments = new { key, text, evidence = Array.Empty<object>(), kind, scope } };

    private static object Read(string key) => new { name = "read_decision", arguments = new { key } };

    private static object List(string task) => new { name = "list_decisions", arguments = new { task } };

    /// <summary>PLAN.md with the first <paramref name="count"/> steps, the first <paramref name="ticked"/> of them ticked.</summary>
    private static string Plan(int ticked, int count) =>
        string.Concat(Steps.Take(count).Select((step, index) => "- [" + (index < ticked ? "x" : " ") + "] " + step + "\n"));

    /// <summary>The Overseer's draft as the product composes it: the open steps, the next step's words, the items received.</summary>
    private static string Draft(int[] open, params (string As, string Words)[] received) => Draft(open, received, null);

    private static string Draft(int[] open, (string As, string Words) first, (string As, string Words) second, string step) => Draft(open, [first, second], step);

    private static string Draft(int[] open, (string As, string Words)[] received, string? step)
    {
        var steps = open.Length == 1 ? "step " + open[0] : "steps " + string.Join(", ", open[..^1]) + " and " + open[^1];
        return "You stopped with " + steps + " open. " + Questions + " Next: step " + open[0] + ": " + (step ?? Steps[open[0] - 1]) + ".\n" +
            "Practices you received:" + (received.Length == 0 ? " none current." : string.Concat(received.Select(item => "\n- " + item.As + ": " + item.Words)));
    }

    /// <summary>Runs one saved demo query on a stopped workspace's store with the pinned Relate binary: session | task | rung | kind | key | words.</summary>
    private static async Task<string[][]> QueryAsync(string store, string file)
    {
        var ct = TestContext.Current.CancellationToken;
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "demo", "queries", file))) root = root.Parent ?? throw new FileNotFoundException(file);
        var query = await File.ReadAllTextAsync(Path.Combine(root.FullName, "demo", "queries", file), ct);
        await using var relate = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), store), ct);
        await using var session = relate.Driver.AsyncSession();
        var records = await (await session.RunAsync(query)).ToListAsync(ct);
        return records.Select(row => new[]
        {
            row["session"].As<string>(), row["task"].As<string>(), row["rung"].As<string>(), row["kind"].As<string>(), row["key"].As<string>(), row["words"].As<string>()
        }).ToArray();
    }

    /// <summary>The files that tell the controlled Claude Code child what to do in each turn of the next session it runs.</summary>
    internal sealed class Script(string folder)
    {
        internal string Folder { get; } = folder;

        /// <summary>Forgets every turn's instructions. Each session's process numbers its turns from 1 again.</summary>
        internal void Reset()
        {
            Directory.CreateDirectory(Folder);
            foreach (var file in Directory.EnumerateFiles(Folder).Where(file => Path.GetFileName(file) is var name &&
                (name.StartsWith("calls-turn-", StringComparison.Ordinal) || name.StartsWith("writes-turn-", StringComparison.Ordinal) ||
                 name.StartsWith("skip-lookup-turn-", StringComparison.Ordinal))).ToArray())
                File.Delete(file);
            File.WriteAllText(Path.Combine(Folder, ControlledOwnedClaudeChild.InitialKeyFile), "none", new UTF8Encoding(false));
        }

        internal void SkipLookup(int turn) => File.WriteAllText(Path.Combine(Folder, ControlledOwnedClaudeChild.SkipLookupFile(turn)), "");

        internal void Calls(int turn, params object[] calls) =>
            File.WriteAllText(Path.Combine(Folder, ControlledOwnedClaudeChild.CallsFile(turn)), JsonSerializer.Serialize(calls), new UTF8Encoding(false));

        internal void Writes(int turn, params (string Path, string Content)[] files) =>
            File.WriteAllText(Path.Combine(Folder, ControlledOwnedClaudeChild.WritesFile(turn)),
                JsonSerializer.Serialize(files.Select(file => new { path = file.Path, content = file.Content })), new UTF8Encoding(false));

        /// <summary>That turn's files are edited as Claude Code's Edit tool does it: one occurrence of the old words replaced.</summary>
        internal void Edits(int turn, params (string Path, string Old, string New)[] edits) =>
            File.WriteAllText(Path.Combine(Folder, ControlledOwnedClaudeChild.WritesFile(turn)),
                JsonSerializer.Serialize(edits.Select(edit => new { path = edit.Path, old = edit.Old, @new = edit.New })), new UTF8Encoding(false));
    }

    /// <summary>One live workspace in one window, and what the owner does in it, as a person would: with the window's own controls.</summary>
    internal sealed class Walk : IAsyncDisposable
    {
        private readonly ITestOutputHelper output;
        private readonly Script? script;
        private readonly int attempts;

        private Walk(ITestOutputHelper output, Script? script, LiveWorkspaceSession owner, MainWindow window, int attempts)
        {
            this.output = output; this.script = script; Owner = owner; Window = window; this.attempts = attempts;
        }

        internal LiveWorkspaceSession Owner { get; }
        internal MainWindow Window { get; }
        internal ReplayController Controller => Owner.Controller;

        /// <summary>Opens the workspace live. A controlled walk runs the stand-in; a real one runs the product's own coding owner.</summary>
        internal static async Task<Walk> OpenAsync(ITestOutputHelper output, LiveWorkspaceOptions options, Script? script, bool controlled)
        {
            var ct = TestContext.Current.CancellationToken;
            script?.Reset();
            var owner = controlled
                ? await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action), inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), ct)
                : await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action), ct);
            try
            {
                Assert.True(owner.Status.Ready, owner.Status.Message);
                var window = App.CreateLiveWindow(owner);
                window.Width = 1440; window.Height = 900;
                window.Show();
                var walk = new Walk(output, script, owner, window, controlled ? 900 : 6000);
                walk.Settle();
                return walk;
            }
            catch
            {
                await owner.DisposeAsync();
                throw;
            }
        }

        /// <summary>
        /// The owner starts a session from the window's form, with file tools, and its first turn finishes. The form's default
        /// place is kept (the open task when there is one, a new task otherwise) unless <paramref name="newTask"/> chooses a
        /// new task. The default is checked on every start. With <paramref name="firstTurn"/> false it returns once the session
        /// is recorded, without waiting for its first turn (the W14 lab watches the turns itself, for up to 12 minutes).
        /// </summary>
        internal async Task<SessionNode> StartSessionAsync(string brief, bool keepChat = false, bool newTask = false, bool firstTurn = true)
        {
            Controller.SetView(ReplayView.Timeline);
            Settle();
            var earlier = Controller.Scene.Sessions.Keys.ToHashSet(StringComparer.Ordinal);
            var open = Controller.Scene.OpenTask;
            Click("StartOwnedSession");
            var form = Assert.Single(Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
            var (continueChoice, newChoice) = (Find<RadioButton>(form, "OwnedSessionContinueTask"), Find<RadioButton>(form, "OwnedSessionNewTask"));
            // Both places are shown and reachable with the keyboard; continuing is the default when there is an open task.
            Assert.All(new[] { continueChoice, newChoice }, choice => Assert.True(choice.IsVisible && choice.Focusable && KeyboardNavigation.GetIsTabStop(choice)));
            Assert.Equal((open is not null, open is not null, open is null), (continueChoice.IsChecked == true, continueChoice.IsEnabled, newChoice.IsChecked == true));
            Assert.Equal(open is null ? "Continue: no open task" : "Continue: " + ReplayLabels.TaskBrief(Controller.Scene.TaskBriefs[open]), continueChoice.Content);
            Assert.Equal(open is null ? "Task brief" : "Instruction for this session", Find<TextBlock>(form, "OwnedSessionBriefLabel").Text);
            if (newTask)
            {
                newChoice.IsChecked = true;
                Settle();
                Assert.Equal("Task brief", Find<TextBlock>(form, "OwnedSessionBriefLabel").Text);
            }
            Find<TextBox>(form, "OwnedSessionBriefInput").Text = brief;
            Assert.NotEqual(true, Find<CheckBox>(form, "OwnedSessionRuleReadOnly").IsChecked);
            Assert.Equal(0, Find<ComboBox>(form, "OwnedSessionModel").SelectedIndex); // Sonnet, which the app launches at low effort.
            Find<CheckBox>(form, "OwnedSessionKeepChat").IsChecked = keepChat;
            Settle();
            Click(Find<Button>(form, "ConfirmOwnedSession"));
            SessionNode? Started() => Controller.Scene.Sessions.Values.SingleOrDefault(session => !earlier.Contains(session.Id));
            if (firstTurn)
                await UntilAsync(() => Started() is { } session && Owner.OwnedBriefControls(session).Activity.CanFollowUp &&
                    Controller.Document.Records.Any(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id),
                    "the session's first turn finished");
            else await UntilAsync(() => Started() is not null, "the session started");
            var started = Started()!;
            if (open is not null && !newTask)
            {
                // On the open task, with this session's own words beside the task's brief, which stays as it was.
                Assert.Equal(open, started.Task);
                Assert.Equal((open, brief), (Controller.Scene.TaskContinuations[started.Id].Task, Controller.Scene.TaskContinuations[started.Id].Instruction));
            }
            else
            {
                Assert.Equal(brief, Controller.Scene.TaskBriefs[started.Task!]);
                Assert.False(Controller.Scene.TaskContinuations.ContainsKey(started.Id));
            }
            return started;
        }

        /// <summary>Opens the Start a session form, reads its default place (the checked choice's words) and cancels it.</summary>
        internal string? FormDefault()
        {
            Controller.SetView(ReplayView.Timeline);
            Settle();
            Click("StartOwnedSession");
            var form = Assert.Single(Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
            var chosen = new[] { Find<RadioButton>(form, "OwnedSessionContinueTask"), Find<RadioButton>(form, "OwnedSessionNewTask") }
                .Single(choice => choice.IsChecked == true).Content as string;
            Click(Find<Button>(form, "CancelOwnedSession"));
            Assert.DoesNotContain(Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
            return chosen;
        }

        /// <summary>
        /// The Inspector and the Conversation of the session show its task's brief and, for a session that continued the task,
        /// its own instruction; for any other session, no instruction.
        /// </summary>
        internal void ShowsTaskAndInstruction(SessionNode session, string brief, string? instruction)
        {
            Controller.SetView(ReplayView.Timeline);
            Controller.Select(session.Id, InspectorTab.Inspector);
            Settle();
            Assert.Equal((brief, instruction), (Named("OwnedSessionBrief"), Named("OwnedSessionInstruction")));
            Click("OpenConversationSession");
            Assert.Equal(InspectorTab.Conversation, Controller.Tab);
            Assert.Equal(brief, Assert.Single(Bubbles("ConversationBrief"))[1]);
            if (instruction is null) Assert.Empty(Bubbles("ConversationInstruction"));
            else Assert.Equal(instruction, Assert.Single(Bubbles("ConversationInstruction"))[1]);
            Controller.SetTab(InspectorTab.Inspector);
            Settle();
        }

        /// <summary>The owner writes in the session's thread and sends. Returns when the turn's reply is recorded.</summary>
        internal async Task SendAsync(SessionNode session, string words)
        {
            Inspect(session);
            Click("OpenConversationSession");
            int Replies() => Controller.Document.Records.Count(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id);
            var replies = Replies();
            Find<TextBox>(Window, "OwnedFollowUpInput").Text = words;
            Settle();
            Click("SendOwnedFollowUp");
            await UntilAsync(() => Replies() > replies && Owner.OwnedBriefControls(session).Activity.CanFollowUp, "the turn finished");
            Inspect(session);
        }

        /// <summary>The owner ends the session from the Inspector. Returns when its end is recorded and another can start.</summary>
        internal async Task EndAsync(SessionNode session)
        {
            Inspect(session);
            Click("EndOwnedSession");
            await UntilAsync(() => Controller.Scene.Sessions[session.Id].Ended is not null && Owner.CanStartBrief, "the session ended");
        }

        /// <summary>The owner selects the waiting proposal in Memory, writes the exact sentence in the composer and approves it.</summary>
        internal async Task ApproveAsync(string key, string words, string button)
        {
            Controller.SetView(ReplayView.Memory);
            Settle();
            Click(Row(key));
            Assert.Contains(Controller.Scene.PendingProposals, rule => rule.Id == Controller.LedgerSelection);
            var send = Find<Button>(Window, "SendButton");
            Assert.Equal(button, send.Content);
            Find<TextBox>(Window, "ComposerInput").Text = words;
            Settle();
            Click(send);
            await Window.ActionCompletion.WaitAsync(TimeSpan.FromSeconds(60), TestContext.Current.CancellationToken);
            await UntilAsync(() => Controller.Scene.Heads.ContainsKey(key), "the item was kept");
        }

        /// <summary>"Keep as a personal rule…" on the item's current revision in Memory, confirmed in its dialog.</summary>
        internal async Task KeepAsPersonalAsync(string key)
        {
            Controller.SetView(ReplayView.Memory);
            Settle();
            WorkspaceScope();
            Click(Row(key));
            Assert.Equal(Controller.Scene.Heads[key], Controller.LedgerSelection);
            Click("KeepPersonalRule");
            var dialog = Assert.Single(Window.OwnedWindows, form => form.Name == "KeepPersonalRuleForm");
            Click(dialog.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ConfirmKeepPersonalRule"));
            await PersonalSettledAsync();
            Assert.Equal(Kept, Named("KeepPersonalRuleLine"));
            await UntilAsync(() => Controller.Scene.PersonalHeads.ContainsKey(key), "the personal copy reached this workspace");
        }

        /// <summary>The Personal scope of Memory: the lines it lists.</summary>
        internal async Task<string[]> PersonalScopeAsync()
        {
            Controller.SetView(ReplayView.Memory);
            Settle();
            Find<ComboBox>(Window, "MemoryScopeChoice").SelectedItem = "Personal";
            Settle();
            await PersonalSettledAsync();
            var memory = Find<MemoryView>(Window, "LedgerMemoryView");
            Assert.True(memory.ShowsPersonalMind);
            return memory.Children.OfType<ScrollViewer>().Single().GetLogicalDescendants().OfType<TextBlock>()
                .Select(block => block.Text ?? "").ToArray();
        }

        internal void WorkspaceScope()
        {
            var scope = Find<ComboBox>(Window, "MemoryScopeChoice");
            if (!Equals(scope.SelectedItem, "Workspace")) { scope.SelectedItem = "Workspace"; Settle(); }
        }

        private async Task PersonalSettledAsync()
        {
            var ct = TestContext.Current.CancellationToken;
            for (var pass = 0; pass < 8; pass++)
            {
                var current = Window.PersonalMindCompletion;
                await current.WaitAsync(TimeSpan.FromSeconds(60), ct);
                Settle();
                if (ReferenceEquals(current, Window.PersonalMindCompletion)) return;
            }
            Assert.Fail("The home store's work did not settle.");
        }

        /// <summary>The Inspector's line for each item given to the session, packet by packet, in the order given.</summary>
        internal string[] GivenLines(SessionNode session)
        {
            var lines = new List<string>();
            foreach (var delivery in Controller.Scene.Deliveries.Where(delivery => delivery.Session == session.Id).ToArray())
            {
                Controller.SetView(ReplayView.Timeline);
                Controller.Select(delivery.Packet, InspectorTab.Inspector);
                Settle();
                var link = Window.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Tag, delivery.Revision) &&
                    button.Content is TextBlock && button.FindLogicalAncestorOfType<ScrollViewer>()?.Name == "ContextDetailsScroll");
                lines.Add(((TextBlock)link.Content!).Text!);
            }
            return lines.ToArray();
        }

        /// <summary>What the screen shows the session was given: the rung, kind and key from each delivery line, the words from the item.</summary>
        internal GivenItem[] GivenItems(SessionNode session) => GivenLines(session).Zip(Controller.Scene.Deliveries.Where(delivery => delivery.Session == session.Id))
            .Select(pair =>
            {
                var parts = pair.First.Split(" · ");
                var (rung, kind) = parts[0].StartsWith("Personal ", StringComparison.Ordinal) ? ("personal", parts[0]["Personal ".Length..])
                    : parts.Length > 2 && parts[2] == "for this task" ? ("task", parts[0]) : ("workspace", parts[0]);
                return new GivenItem(rung, kind.ToLowerInvariant(), parts[1], Controller.Scene.RevisionOf(pair.Second.Revision)!.Text!);
            }).ToArray();

        /// <summary>The Overseer's draft for the inspected session, once the plan's recorded versions are read.</summary>
        internal async Task<string?> DraftAsync()
        {
            await UntilAsync(() => Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");
            return Named("OverseerPlanDraft");
        }

        internal SessionCommandRequest[] OverseerCommands(SessionNode session) => Controller.Scene.SessionCommands.Values
            .Where(command => command.Session == session.Id && command.OverseerPlan is not null).ToArray();

        /// <summary>The Timeline's session lanes, as the window draws them, for these sessions.</summary>
        internal string?[] TimelineLanes(params SessionNode[] sessions)
        {
            var lanes = TimelineProjection.Create(Controller.Document, Controller.Scene, false, null, Controller.ToolCalls).Lanes;
            return sessions.Select(session => Assert.Single(lanes, lane => lane.SessionId == session.Id).Role).ToArray();
        }

        /// <summary>The marks the Timeline drew in its last frame.</summary>
        internal IReadOnlyList<string> TimelineMarks()
        {
            Controller.SetView(ReplayView.Timeline);
            Settle();
            return Window.GetLogicalDescendants().OfType<TimelineCanvas>().Single().VisibleNodeIds;
        }

        /// <summary>The session's nth recorded reply, a words mark on the Timeline.</summary>
        internal Constellate.Memory.MemoryTurn Reply(SessionNode session, int nth) => MemorySearchPresentation.Sources(Controller.Document, Controller.Scene.Seq)
            .Where(turn => turn.Session == session.Id && turn.Kind == SceneKind.TurnEnded && turn.Author == "claude-code").ElementAt(nth - 1);

        /// <summary>Selects the words mark of a recorded turn as a click on it does, presses "Open in Conversation", and checks that
        /// the Conversation tab shows that session with that turn marked and in view.</summary>
        internal void OpenTurnInConversation(Constellate.Memory.MemoryTurn turn, SessionNode session)
        {
            Controller.SetView(ReplayView.Timeline);
            Controller.SetTab(InspectorTab.Inspector);
            Settle();
            var timeline = Window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            Assert.Contains(turn.InteractionId, timeline.VisibleNodeIds);
            Controller.SelectVisual(turn.InteractionId, ReplaySelectionKind.RecordedTurn, null);
            Settle();
            Assert.Equal((turn.InteractionId, ReplaySelectionKind.RecordedTurn), (Controller.Selection, Controller.SelectionKind));
            Assert.Contains("Recorded source turn", InspectorTexts());
            Assert.Contains(turn.Text, InspectorTexts());
            Click("OpenRecordedTurnConversation");
            Settle();
            Assert.Equal(InspectorTab.Conversation, Controller.Tab);
            Assert.StartsWith("Claude Code · " + Controller.Scene.Sessions[session.Id].Name + " · ", Named("ConversationSessionLabel"));
            var marked = Assert.Single(Window.GetLogicalDescendants().OfType<Border>(), row => row.Classes.Contains("conversation-current"));
            var replies = Window.GetLogicalDescendants().OfType<Control>().Where(block => block.Name == "ConversationReply").ToArray();
            var own = Assert.Single(marked.GetLogicalDescendants().OfType<Control>(), block => block.Name == "ConversationReply");
            Assert.Equal(turn.Text, ChatMarkdown.GetWords(own));
            // The marked reply is this turn, not another with the same words in the same chat.
            var index = Array.IndexOf(replies, own);
            Assert.Equal(MemorySearchPresentation.Sources(Controller.Document, Controller.Scene.Seq)
                .Where(item => item.Session == session.Id && item.Kind == SceneKind.TurnEnded).Select(item => item.InteractionId).ToList().IndexOf(turn.InteractionId), index);
        }

        /// <summary>From the live end, Go to start (which leaves live following, as moving the clock does), Play recording and Go to
        /// end; the scene at the end, and back at Latest, is the scene as it was.</summary>
        internal async Task ReplayTransportLeavesTheSceneAsItWasAsync()
        {
            Controller.SetView(ReplayView.Timeline);
            Settle();
            await QuietAsync();
            var before = Snapshot();
            Assert.False(Controller.IsReplay);
            Assert.True(Find<Button>(Window, "ReplayStart").IsEnabled); // The 7 December fix: Go to start works from live.
            Click("ReplayStart");
            Assert.True(Controller.IsReplay);
            Assert.Equal(0, Controller.Scene.Seq);
            Click("ReplayPlayPause");
            Window.AdvanceReplayPlayback(TimeSpan.FromSeconds(1));
            Settle();
            Assert.InRange(Controller.Scene.Seq, 1, Controller.Document.LastSequence - 1);
            Click("ReplayEnd");
            Assert.Equal(Controller.Document.LastSequence, Controller.Scene.Seq);
            Assert.Equal(before, Snapshot());
            Click("LiveButton");
            Assert.False(Controller.IsReplay);
            Assert.Equal(before, Snapshot());
        }

        private string Snapshot()
        {
            var scene = Controller.Scene;
            return string.Join("\n", new[]
            {
                "seq " + scene.Seq,
                "heads " + string.Join(",", scene.Heads.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + "=" + pair.Value)),
                "personal " + string.Join(",", scene.PersonalHeads.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + "=" + pair.Value)),
                "sessions " + string.Join(",", scene.Sessions.Values.OrderBy(session => session.Started).Select(session => session.Name + "/" + (session.Ended is null ? "open" : "ended"))),
                "given " + string.Join(",", scene.Deliveries.Select(delivery => delivery.Session + ">" + delivery.Revision)),
                "files " + string.Join(",", scene.Artifacts.Values.OrderBy(file => file.ObservationSequence).Select(file => file.Path + "@" + file.Digest)),
                "words " + scene.Words.Count, "commands " + scene.SessionCommands.Count
            });
        }

        internal void Inspect(SessionNode session)
        {
            Controller.SetView(ReplayView.Timeline);
            Controller.Select(session.Id, InspectorTab.Inspector);
            Settle();
        }

        internal string? Kind(string key) => Named("MemoryDecisionKind" + Row(key).Name!["MemoryDecision".Length..]);

        internal string? Scope(string key) => Named("MemoryDecisionScope" + Row(key).Name!["MemoryDecision".Length..]);

        private Button Row(string key) => Window.GetLogicalDescendants().OfType<Button>()
            .Single(button => button.Name?.StartsWith("MemoryDecision", StringComparison.Ordinal) == true && Equals(button.Tag, key));

        internal string? Named(string name)
        {
            Settle();
            return Window.GetLogicalDescendants().OfType<TextBlock>().SingleOrDefault(block => block.Name == name)?.Text;
        }

        internal string[] NamedAll(string name) =>
            Window.GetLogicalDescendants().OfType<TextBlock>().Where(block => block.Name == name).Select(block => block.Text ?? "").ToArray();

        internal string?[] InspectorTexts() => Find<ScrollViewer>(Window, "ContextDetailsScroll").GetLogicalDescendants().OfType<TextBlock>()
            .Select(block => block.Text).ToArray();

        /// <summary>Each bubble whose words are in a control of this name: its rows, the words as recorded where they are styled (8 December).</summary>
        internal string?[][] Bubbles(string name) => Window.GetLogicalDescendants().OfType<Control>().Where(block => block.Name == name)
            .Select(block => Assert.IsAssignableFrom<Panel>(block.Parent).Children.Select(row => ChatMarkdown.GetWords(row) ?? (row as TextBlock)?.Text).ToArray()).ToArray();

        internal string[] Tools(SessionNode session) => Controller.ToolCalls.For(session.Id).Select(call => call.Tool ?? "not reported").ToArray();

        internal string LastReply(SessionNode session) => MemorySearchPresentation.Sources(Controller.Document, Controller.Scene.Seq)
            .LastOrDefault(turn => turn.Session == session.Id && turn.Kind == SceneKind.TurnEnded && turn.Author == "claude-code")?.Text ?? "(no reply recorded)";

        internal JsonElement[] Journal(string entry)
        {
            var path = Path.Combine(script!.Folder, ControlledOwnedClaudeChild.JournalFile);
            if (!File.Exists(path)) return [];
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file, Encoding.UTF8);
            return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => { using var document = JsonDocument.Parse(line); return document.RootElement.Clone(); })
                .Where(line => line.GetProperty("entry").GetString() == entry).ToArray();
        }

        internal string[][] Launches() => Journal("launch")
            .Select(entry => entry.GetProperty("args").EnumerateArray().Select(arg => arg.GetString()!).ToArray()).ToArray();

        internal void Press(string name) => Click(name);

        internal void Click(string name) => Click(Find<Button>(Window, name));

        private void Click(Button button)
        {
            Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, button.Name + " is not available.");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
        }

        /// <summary>Long enough for a request that had been made to reach the ledger and the process.</summary>
        internal async Task QuietAsync()
        {
            var ct = TestContext.Current.CancellationToken;
            for (var pass = 0; pass < 12; pass++)
            {
                Settle();
                await Task.Delay(50, ct);
            }
            await Owner.RefreshAsync(ct);
            Settle();
        }

        internal async Task UntilAsync(Func<bool> reached, string what)
        {
            var ct = TestContext.Current.CancellationToken;
            for (var attempt = 0; attempt < attempts; attempt++)
            {
                Settle();
                if (reached()) return;
                await Owner.RefreshAsync(ct);
                Settle();
                if (reached()) return;
                await Task.Delay(50, ct);
            }
            if (script is not null && File.Exists(Path.Combine(script.Folder, ControlledOwnedClaudeChild.JournalFile)))
                output.WriteLine(File.ReadAllText(Path.Combine(script.Folder, ControlledOwnedClaudeChild.JournalFile)));
            output.WriteLine(string.Join(Environment.NewLine, Controller.Document.Records.Select(record =>
                record.Event.Seq + " " + record.Event.Kind + "/" + record.Metadata.Projection)));
            output.WriteLine(string.Join(Environment.NewLine, InspectorTexts()));
            Assert.Fail("Timed out waiting until " + what + ".");
        }

        internal void Settle()
        {
            for (var pass = 0; pass < 3; pass++)
            {
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }
        }

        internal static T Find<T>(Window window, string name) where T : Control =>
            window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);

        public async ValueTask DisposeAsync()
        {
            try
            {
                Window.Close();
                await Window.ConnectionShutdown;
            }
            finally { await Owner.DisposeAsync(); }
        }
    }

    /// <summary>Finds the native Claude Code executable as demo/live.ps1 does: the claude command on PATH (on Windows an .exe, or the
    /// native binary in the npm package beside a script shim), else Anthropic's installer's ~/.local/bin/claude.exe; links resolved.</summary>
    internal static class RealClaude
    {
        internal static string? Find()
        {
            if (Environment.GetEnvironmentVariable("CONSTELLATE_CLAUDE_EXECUTABLE") is { Length: > 0 } configured)
                return File.Exists(configured) ? Resolve(configured) : null;
            var candidates = new List<string>();
            var names = OperatingSystem.IsWindows()
                ? (Environment.GetEnvironmentVariable("PATHEXT") ?? ".EXE;.CMD;.BAT;.PS1").Split(';', StringSplitOptions.RemoveEmptyEntries)
                    .Select(extension => "claude" + extension.ToLowerInvariant()).Append("claude.ps1").Distinct().ToArray()
                : ["claude"];
            foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
                foreach (var name in names)
                {
                    var path = Path.Combine(directory.Trim('"'), name);
                    if (!File.Exists(path)) continue;
                    candidates.Add(!OperatingSystem.IsWindows() || Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase) ? path
                        : Path.Combine(Path.GetDirectoryName(path)!, "node_modules", "@anthropic-ai", "claude-code", "bin", "claude.exe"));
                }
            if (OperatingSystem.IsWindows())
                candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin", "claude.exe"));
            return candidates.Where(File.Exists).Select(Resolve).FirstOrDefault();
        }

        private static string Resolve(string path) => File.ResolveLinkTarget(path, returnFinalTarget: true)?.FullName ?? Path.GetFullPath(path);
    }
}
