using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The personal mind on screen: the Personal scope, the one control that promotes, and removal. The live tests use the
/// product's own store, host and window with a controlled coding owner, so no model runs. Each uses a temporary home
/// folder beside its temporary repository; the profile's own home folder is never opened.
/// </summary>
public sealed class PersonalMindTests(ITestOutputHelper output)
{
    private const string RuleKey = "rule";
    private const string ImportedWords = "Original imported rule.";
    private const string EditedWords = "Observed file edit awaiting the owner.";
    private const string OwnWords = "  Save each row and its checkpoint together — café 雪 e\u0301.\r\n  Second line.  ";

    // The product's words, copied from its source. A wording change must fail a test here.
    private const string Unavailable = "Personal memory is unavailable in this workspace.";
    private const string NotInRecording = "Personal rules are kept in a home store on your own machine, by you, from a live workspace. " +
        "A recording holds none and never opens or creates that store.";
    private const string NotInRecordingGraph = "Personal memory is not part of a recording.";
    private const string NoHome = "This workspace was opened without a home store, so personal rules are neither read nor kept here.";
    private const string NoHomeGraph = "This workspace was opened without a home store.";
    private const string RecordingReason = "Personal rules are kept from a live workspace, not from a recording.";
    private const string NoHomeReason = "This workspace was opened without a home store, so a rule cannot be kept as personal here.";
    private const string NotYourWords = "Only a rule you approved in your own words can be kept as personal.";
    private const string NotCurrent = "Only the current revision of a rule can be kept as personal.";
    private const string NotLive = "Return to Live to keep a rule as personal.";
    private const string Keep = "Keep as a personal rule…";
    private const string KeepTitle = "Keep as a personal rule";
    private const string KeepConfirm = "Keep these words";
    private const string Cancel = "Cancel";
    private const string StaysHere = "It stays on this machine and never enters the repository.";
    private const string NotGivenYet = "Sessions are not given personal rules yet.";
    private const string Kept = "Kept as a personal rule in the home store.";
    private const string AlreadyKept = "This revision is already kept as a personal rule. Nothing was added.";
    private const string Reading = "Reading the home store…";
    private const string ReadFailed = "The home store could not be read. Nothing in it was changed.";
    private const string Empty = "No personal rules yet. To keep one, choose the Workspace scope, select a rule you approved in your own words, " +
        "and choose “Keep as a personal rule…”.";
    private const string NotInThisVersion = "Not in this version: personal rules are not overlaid into a workspace and are not given to sessions; " +
        "the Overseer proposes no promotion; nothing about a harness is kept here.";
    private const string RulesHeading = "PERSONAL RULES · PROMOTED BY YOU";
    private const string WorkspacesHeading = "Workspaces this home has seen";
    private const string Remove = "Remove…";
    private const string RemoveTitle = "Remove this personal rule";
    private const string RemoveConfirm = "Remove from the home store";
    private const string RemoveLeavesWorkspace = "The rule in the workspace it came from is not changed.";
    private const string Removed = "Personal rule removed from the home store.";
    private const string WorkspaceNotRecorded = "This workspace could not be recorded in the home store.";
    private const string Heading = "Your personal rules";
    private const string Subtitle = "Rules you chose to keep for yourself, read from the home store on this machine. This is not the workspace ledger.";
    private const string Source = "Kept by you in the home store. No session is given these rules.";
    private const string PersonalRuleLegend = "Personal rule · a sentence you chose to keep, stored word for word";
    private const string InstanceLegend = "Promoted revision · the rule key, revision and words it came from, as stored";
    private const string WorkspaceLegend = "Workspace · one this home has seen, stored with its name and folder";
    private const string HasInstanceLegend = "HAS_INSTANCE · Stored in the home store: the personal rule keeps a reference to this revision as you promoted it.";
    private const string FromWorkspaceLegend = "FROM_WORKSPACE · Stored in the home store: the promoted revision came from this workspace's ledger.";

    private static string KeptIn(string root) => "It will be kept in the home store at " + root + ".";
    private static string RemoveFrom(string root) => "This deletes the personal rule and its instance references from the home store at " + root + ".";
    private static string Provenance(int rules, int instances, int workspaces, string root) =>
        "Personal mind · " + rules + (rules == 1 ? " personal rule" : " personal rules") + " with " + instances + (instances == 1 ? " instance" : " instances") +
        ", and " + workspaces + (workspaces == 1 ? " workspace" : " workspaces") + " seen, in the home store at " + root +
        " · promoted by you · kept on this machine · not in any repository · not given to sessions yet";
    private static string Shown(string? stored) =>
        DateTimeOffset.Parse(stored!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);

    [AvaloniaFact]
    public void InARecordingPersonalMemoryIsUnavailableAndNoRuleCanBeKept()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Memory);
        controller.Select("checkpoint-r2");
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Settle();
            // The selected rule's current revision is one the owner approved in their own words: live, it would qualify.
            var head = controller.Scene.Rules[controller.Scene.Heads["import.checkpoint"]];
            Assert.Equal(("checkpoint-r2", "user-stated", "approved"), (head.Id, head.Basis, head.State));
            Assert.Null(LiveWorkspaceSession.PersonalIneligibility(controller.Scene, head));
            Assert.Equal(NotCurrent, LiveWorkspaceSession.PersonalIneligibility(controller.Scene, controller.Scene.Rules["checkpoint-r1"]));

            // In a recording the control is absent. The reason is one line, shown at Full detail.
            var keep = Find<Button>(window, "KeepPersonalRule");
            var line = Find<TextBlock>(window, "KeepPersonalRuleLine");
            Assert.Equal(Keep, keep.Content);
            Assert.False(keep.IsVisible);
            Assert.False(line.IsVisible);
            Find<ToggleButton>(window, "FullDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.False(keep.IsVisible);
            Assert.True(line.IsEffectivelyVisible);
            Assert.Equal(RecordingReason, line.Text);
            // Even raised by hand, the absent control opens nothing.
            keep.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.Empty(window.OwnedWindows);
            Find<ToggleButton>(window, "EssentialDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.False(line.IsVisible);

            // The Personal scope keeps its first sentence and says, truly, that a recording has no personal memory.
            var heading = Find<TextBlock>(window, "ViewHeading").Text;
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            Find<ComboBox>(window, "MemoryScopeChoice").SelectedItem = "Personal";
            Settle();
            Assert.False(memory.ShowsPersonalMind);
            Assert.False(Find<StackPanel>(window, "PersonalMindPanel").IsVisible);
            Assert.Equal([Unavailable, NotInRecording],
                Listed(memory));
            Assert.DoesNotContain(memory.GetLogicalDescendants().OfType<Button>(), button => button.Name == "RemovePersonalRule");
            Assert.Equal(heading, Find<TextBlock>(window, "ViewHeading").Text);
            Click(Find<Button>(window, "MemoryLayoutGraph"));
            var empty = Find<TextBlock>(window, "MemoryGraphEmpty");
            Assert.True(empty.IsEffectivelyVisible);
            Assert.Equal(NotInRecordingGraph, empty.Text);
            Assert.Empty(memory.CurrentGraph.Nodes);
            Assert.DoesNotContain(Texts(Find<Expander>(window, "MemoryGraphNodeLegend")), text => text == PersonalRuleLegend);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ThePersonalScopeShowsWhatTheHomeStoreAnsweredAndSaysWhatItDoesNotDo()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        controller.SetView(ReplayView.Memory);
        var memory = new MemoryView(controller);
        var window = new Window { Width = 1200, Height = 800, Content = memory };
        var root = Path.Combine(Path.GetTempPath(), "a-home-that-is-never-created-" + Guid.NewGuid().ToString("N"), ".constellate", "home");
        var asked = 0;
        var readingOnAsk = false;
        memory.PersonalReadRequested += () =>
        {
            asked++;
            // The window answers a request by saying that the home store is being read.
            if (readingOnAsk) memory.SetPersonalMind(new(PersonalAvailability.Home, root, Loading: true));
        };
        PersonalItem? removal = null;
        memory.RemovePersonalRequested += item => removal = item;
        const string first = "live:11111111111111111111111111111111";
        const string second = "live:22222222222222222222222222222222";
        var earlier = new PersonalInstance("instance:a", first, "checkpoint-lab", "import.checkpoint", "revision-1", "Save each row.", "2026-12-01T08:00:00.0000000+00:00");
        var later = new PersonalInstance("instance:b", first, "checkpoint-lab", "import.checkpoint", "revision-2", "Save each row and its checkpoint together.",
            "2026-12-03T09:15:00.0000000+00:00");
        var other = new PersonalInstance("instance:c", second, null, "summary.format", "revision-7", "Totals come last.", null);
        var snapshot = new HomeSnapshot(root, true,
        [
            new("personal:a", later.Words, later.PromotedAt, [earlier, later]),
            new("personal:b", other.Words, "2026-12-04T10:00:00.0000000+00:00", [other])
        ],
        [
            new(first, "checkpoint-lab", @"C:\work\checkpoint-lab", "2026-12-05T07:45:00.0000000+00:00"),
            new(second, null, null, null)
        ]);
        window.Show();
        try
        {
            memory.Refresh();
            Settle();
            var panel = Find<StackPanel>(window, "PersonalMindPanel");
            var status = Find<TextBlock>(window, "PersonalMindStatus");
            var provenance = Find<TextBlock>(window, "PersonalMindProvenance");
            var scope = Find<ComboBox>(window, "MemoryScopeChoice");

            // The one control, in the Workspace scope. It is offered for the selected rule's current revision when the owner
            // approved it in their own words, in a live workspace that follows the present.
            var keep = Find<Button>(window, "KeepPersonalRule");
            var line = Find<TextBlock>(window, "KeepPersonalRuleLine");
            string? requested = null;
            memory.KeepPersonalRequested += revision => requested = revision;
            var decisions = MemoryProjection.Decisions(controller.Scene).Select(decision => decision.Key).ToArray();
            var checkpoint = Find<Button>(window, "MemoryDecision" + Array.IndexOf(decisions, "import.checkpoint"));
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, Live: true));
            Click(checkpoint);
            memory.Refresh();
            Assert.Equal("checkpoint-r2", controller.LedgerSelection);
            Assert.Equal((true, true, Keep, false), (keep.IsVisible, keep.IsEnabled, keep.Content, line.IsVisible));
            Click(keep);
            Assert.Equal("checkpoint-r2", requested);
            // While the home store is being written the control waits; afterwards one line says what happened.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, Live: true, Busy: true));
            memory.Refresh();
            Assert.Equal((true, false), (keep.IsVisible, keep.IsEnabled));
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, Live: true) { KeepNotice = ("checkpoint-r2", AlreadyKept) });
            memory.Refresh();
            Assert.Equal((true, true, true, AlreadyKept), (keep.IsVisible, keep.IsEnabled, line.IsVisible, line.Text));
            // Away from the present the control is absent, and the line says how to get it back.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, Live: false));
            memory.Refresh();
            Assert.Equal((false, true, NotLive), (keep.IsVisible, line.IsVisible, line.Text));
            // An assumption is not the owner's sentence: before the owner's answer the same rule cannot be kept.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, Live: true));
            controller.Seek(6);
            controller.Select("checkpoint-r1");
            memory.Refresh();
            Assert.Equal(("checkpoint-r1", "agent-inferred"), (controller.Scene.Heads["import.checkpoint"], controller.Scene.Rules["checkpoint-r1"].Basis));
            Assert.Equal((false, true, NotYourWords), (keep.IsVisible, line.IsVisible, line.Text));
            requested = null;
            keep.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Null(requested);
            controller.ShowMoment(StoryMoment.Passing);
            controller.Select(null);
            memory.Refresh();
            Assert.Equal((false, false), (keep.IsVisible, line.IsVisible));

            // With a home store that has not been read, choosing the scope asks for one read and says so.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root));
            scope.SelectedItem = "Personal";
            Settle();
            Assert.True(memory.ShowsPersonalMind);
            Assert.Equal(1, asked);
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, Loading: true));
            memory.Refresh();
            Assert.Equal(1, asked);
            Assert.True(panel.IsVisible);
            Assert.Equal((true, Reading), (status.IsVisible, status.Text));
            Assert.False(provenance.IsVisible);
            Assert.False(Find<Button>(window, "PersonalMindReadAgain").IsEnabled);
            Assert.Equal(NotInThisVersion, Find<TextBlock>(window, "PersonalMindNotInThisVersion").Text);
            Assert.True(Find<TextBlock>(window, "PersonalMindNotInThisVersion").IsEffectivelyVisible);
            Assert.Empty(Listed(memory));

            // A failed read is one sentence and is not asked again by itself; "Read again" asks.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, Failure: ReadFailed, WorkspaceRecorded: false));
            memory.Refresh();
            Assert.Equal(1, asked);
            Assert.Equal(ReadFailed + " " + WorkspaceNotRecorded, status.Text);
            readingOnAsk = true;
            Click(Find<Button>(window, "PersonalMindReadAgain"));
            readingOnAsk = false;
            Assert.Equal(2, asked);
            // The view shows the read it asked for at once: the failure is gone and the button waits.
            Assert.Equal(Reading, status.Text);
            Assert.False(Find<Button>(window, "PersonalMindReadAgain").IsEnabled);

            // An empty store says so, and how a personal rule is made.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, new HomeSnapshot(root, true, [], [])));
            memory.Refresh();
            Assert.Equal(Empty, status.Text);
            Assert.Equal(Provenance(0, 0, 0, root), provenance.Text);
            Assert.Equal([WorkspacesHeading, "No workspace is recorded in this home store."],
                Listed(memory));

            // What the store answered: each rule word for word, its instances, earlier words as history, then the workspaces.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, snapshot));
            memory.Refresh();
            Assert.Equal(2, asked);
            Assert.False(status.IsVisible);
            Assert.True(provenance.IsEffectivelyVisible);
            Assert.Equal(Provenance(2, 3, 2, root), provenance.Text);
            Assert.Equal(
            [
                RulesHeading,
                "Save each row and its checkpoint together.",
                "From checkpoint-lab · import.checkpoint · revision revision-2 · promoted by you 2026-12-03 09:15 UTC",
                "From checkpoint-lab · import.checkpoint · revision revision-1 · promoted by you 2026-12-01 08:00 UTC",
                "Earlier words · Save each row.",
                "Totals come last.",
                "From a workspace whose name is not reported · summary.format · revision revision-7 · promoted by you not reported",
                WorkspacesHeading,
                @"checkpoint-lab · C:\work\checkpoint-lab · last opened 2026-12-05 07:45 UTC",
                "name not reported · folder not reported · last opened not reported"
            ], Listed(memory));
            Assert.Equal([Remove, Remove], memory.GetLogicalDescendants().OfType<Button>().Where(button => button.Name == "RemovePersonalRule").Select(button => button.Content));
            // Nothing on screen says an agent learned, remembered, read, used or followed a personal rule.
            foreach (var text in Texts(memory))
                Assert.DoesNotMatch("(?i)\\b(learned|remembered|read by|used by|followed)\\b", text);
            Click(memory.GetLogicalDescendants().OfType<Button>().First(button => button.Name == "RemovePersonalRule"));
            Assert.Same(snapshot.Items[0], removal);

            // The graph draws the same answer: one node for each item, instance and workspace, and the stored relationships.
            Click(Find<Button>(window, "MemoryLayoutGraph"));
            var graph = memory.CurrentGraph;
            Assert.Equal(
                [(MemoryGraphKind.Workspace, first), (MemoryGraphKind.Workspace, second), (MemoryGraphKind.PersonalItem, "personal:a"),
                 (MemoryGraphKind.Instance, "instance:a"), (MemoryGraphKind.Instance, "instance:b"), (MemoryGraphKind.PersonalItem, "personal:b"),
                 (MemoryGraphKind.Instance, "instance:c")],
                graph.Nodes.Keys.Select(key => (key.Kind, key.Id)));
            Assert.Equal(
                [("HAS_INSTANCE", "personal:a", "instance:a"), ("FROM_WORKSPACE", "instance:a", first), ("HAS_INSTANCE", "personal:a", "instance:b"),
                 ("FROM_WORKSPACE", "instance:b", first), ("HAS_INSTANCE", "personal:b", "instance:c"), ("FROM_WORKSPACE", "instance:c", second)],
                graph.Edges.Select(edge => (edge.Type, edge.From.Id, edge.To.Id)));
            Assert.Equal("Save each row and its checkpoint together.", graph.Nodes[new(MemoryGraphKind.PersonalItem, "personal:a")].Words);
            Assert.Equal("Save each row.", graph.Nodes[new(MemoryGraphKind.Instance, "instance:a")].Words);
            Assert.Contains(("Folder", @"C:\work\checkpoint-lab"), graph.Nodes[new(MemoryGraphKind.Workspace, first)].Facts);
            Assert.False(Find<TextBlock>(window, "MemoryGraphEmpty").IsVisible);
            Assert.Equal(["Larger nodes have more recorded relationships.", "P", PersonalRuleLegend, "I", InstanceLegend, "W", WorkspaceLegend],
                Texts(Find<Expander>(window, "MemoryGraphNodeLegend")).Skip(1));
            Assert.Equal(["Arrows point from source to target.", HasInstanceLegend, FromWorkspaceLegend],
                Texts(Find<Expander>(window, "MemoryGraphRelationshipLegend")).Skip(1));

            // The graph's records name what each node is, and a selected personal rule shows its exact words.
            Click(Find<Button>(window, "MemoryLayoutMixed"));
            var rows = memory.GetLogicalDescendants().OfType<Button>().Where(button => button.Name == "MemoryGraphRecord").ToArray();
            Assert.Equal(["Workspace", "Workspace", "Personal rule", "Promoted revision", "Promoted revision", "Personal rule", "Promoted revision"],
                rows.Select(row => Texts(row)[1]));
            Click(rows[2]);
            Assert.Equal("Save each row and its checkpoint together.",
                memory.GetLogicalDescendants().OfType<SelectableTextBlock>().Single(block => block.Name == "MemoryGraphExactWords").Text);

            // The clock does not move the personal graph, and leaving the scope brings back the ledger's legends.
            controller.Seek(6);
            memory.Refresh();
            Assert.Same(graph, memory.CurrentGraph);
            scope.SelectedItem = "Workspace";
            Settle();
            Assert.False(panel.IsVisible);
            Assert.DoesNotContain(memory.CurrentGraph.Nodes.Keys, key => key.Kind is MemoryGraphKind.PersonalItem or MemoryGraphKind.Instance);
            Assert.DoesNotContain(Texts(Find<Expander>(window, "MemoryGraphNodeLegend")), text => text is PersonalRuleLegend or InstanceLegend or WorkspaceLegend);
            Assert.Contains(Texts(Find<Expander>(window, "MemoryGraphRelationshipLegend")), text => text.StartsWith("HAS_DECISION · ", StringComparison.Ordinal));
            Assert.False(Directory.Exists(Path.GetDirectoryName(Path.GetDirectoryName(root))));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public async Task InALiveWorkspaceTheOwnerKeepsShowsAndRemovesAPersonalRuleAndTheWorkspaceIsUntouched()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths();
        var stage = "fixture";
        var repo = Path.Combine(paths.Root, "repository");
        var homeRoot = Path.Combine(paths.Root, "profile", ".constellate", "home");
        var profile = Path.Combine(paths.Root, "profile");
        LiveWorkspaceSession? owner = null;
        MainWindow? window = null;
        try
        {
            await SelectedWorkspaceTests.InitializeAsync(repo);
            await SelectedWorkspaceTests.WriteMindAsync(repo, ImportedWords);
            await SelectedWorkspaceTests.GitAsync(repo, "add", ".mind");
            await SelectedWorkspaceTests.GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
                "commit", "--quiet", "-m", "Controlled personal mind source");

            // Opened without a home folder, a live workspace has no personal memory, says so, and creates no home store.
            stage = "open-without-home";
            var plain = paths.Options with { WorkspacePath = repo };
            owner = await LiveWorkspaceSession.OpenAsync(plain, action => Dispatcher.UIThread.Post(action), inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
            Assert.Null(owner.HomeRoot);
            await owner.HomeRegistration;
            Assert.Null(owner.HomeRecordedWorkspace);
            owner.Controller.SetView(ReplayView.Memory);
            window = App.CreateLiveWindow(owner);
            window.Show();
            Settle();
            Click(Find<Button>(window, "MemoryDecision0"));
            Assert.False(Find<Button>(window, "KeepPersonalRule").IsVisible);
            Assert.False(Find<TextBlock>(window, "KeepPersonalRuleLine").IsVisible);
            Find<ToggleButton>(window, "FullDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.Equal((true, NoHomeReason), (Find<TextBlock>(window, "KeepPersonalRuleLine").IsEffectivelyVisible, Find<TextBlock>(window, "KeepPersonalRuleLine").Text));
            Find<ComboBox>(window, "MemoryScopeChoice").SelectedItem = "Personal";
            Settle();
            Assert.Equal([Unavailable, NoHome],
                Listed(Find<MemoryView>(window, "LedgerMemoryView")));
            Click(Find<Button>(window, "MemoryLayoutGraph"));
            Assert.Equal(NoHomeGraph, Find<TextBlock>(window, "MemoryGraphEmpty").Text);
            Assert.Throws<InvalidOperationException>(() => { _ = owner.ReadPersonalMindAsync(ct); });
            Assert.Throws<InvalidOperationException>(() => { _ = owner.KeepAsPersonalRuleAsync("r1", ImportedWords, ct); });
            window.Close(); await window.ConnectionShutdown; window = null;
            await owner.DisposeAsync(); owner = null;
            Assert.False(Directory.Exists(profile));

            // The owner edits the shared rule file while the workspace is closed. Reopening observes the edit.
            var note = Path.Combine(repo, ".mind", "Revision", "revision.md");
            await File.WriteAllTextAsync(note, (await File.ReadAllTextAsync(note, ct)).Replace(ImportedWords, EditedWords, StringComparison.Ordinal),
                new UTF8Encoding(false), ct);

            // Opening the workspace live, with a home folder, records it there: its stable id, its name, its folder, and when.
            stage = "open-with-home";
            var before = DateTimeOffset.UtcNow.AddSeconds(-1);
            LiveCodingInputs? coding = null;
            owner = await LiveWorkspaceSession.OpenAsync(plain with { HomeRoot = homeRoot }, action => Dispatcher.UIThread.Post(action),
                inputs => { coding = inputs; return new LiveWorkspaceTests.ControlledCoding(inputs); }, ct);
            Assert.Equal(homeRoot, owner.HomeRoot);
            await owner.HomeRegistration.WaitAsync(TimeSpan.FromSeconds(60), ct);
            Assert.True(owner.HomeRecordedWorkspace);
            var opened = await new HomeStore(homeRoot).ReadAsync(ct);
            Assert.Empty(opened.Items);
            var seen = Assert.Single(opened.Workspaces);
            Assert.Equal((owner.Workspace, "repository", repo), (seen.Id, seen.Name, seen.Path));
            Assert.StartsWith("live:", seen.Id, StringComparison.Ordinal);
            Assert.InRange(DateTimeOffset.Parse(seen.LastOpenedAt!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind), before, DateTimeOffset.UtcNow.AddSeconds(1));

            var controller = owner.Controller;
            controller.SetView(ReplayView.Memory);
            window = App.CreateLiveWindow(owner);
            window.Show();
            Settle();
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            var keep = Find<Button>(window, "KeepPersonalRule");
            var line = Find<TextBlock>(window, "KeepPersonalRuleLine");

            // The imported rule is not the owner's sentence: the control is absent and one line says why.
            stage = "imported-rule";
            Click(Find<Button>(window, "MemoryDecision0"));
            Assert.Equal("r1", controller.LedgerSelection);
            Assert.False(keep.IsVisible);
            Assert.Equal((true, NotYourWords), (line.IsEffectivelyVisible, line.Text));
            Assert.Throws<InvalidOperationException>(() => { _ = owner.KeepAsPersonalRuleAsync("r1", ImportedWords, ct); });

            // The owner answers the observed file edit in the composer. That sentence becomes the rule, as typed.
            stage = "approval";
            Click(Find<Button>(window, "MemoryFileCandidate0"));
            Find<TextBox>(window, "ComposerInput").Text = OwnWords;
            Settle();
            Click(Find<Button>(window, "SendButton"));
            await window.ActionCompletion.WaitAsync(TimeSpan.FromSeconds(30), ct);
            Settle();
            var head = controller.Scene.Rules[controller.Scene.Heads[RuleKey]];
            Assert.Equal((OwnWords, "user-stated", "approved"), (head.Text, head.Basis, head.State));
            Assert.True(await owner.RefreshAsync(ct));
            Settle();

            // From here on nothing under the workspace folder may change, and its ledger gains nothing.
            var tree = Tree(repo);
            var ledger = (controller.Document.Records.Count, controller.Document.LastSequence, controller.Scene.Rules.Count);
            Assert.Contains(".mind/Revision/revision.md", tree.Keys);

            // Now the selected rule's current revision qualifies, and the one control is offered with its exact words.
            stage = "offer";
            Click(Find<Button>(window, "MemoryDecision0"));
            Assert.Equal(head.Id, controller.LedgerSelection);
            Assert.True(keep.IsEffectivelyVisible && keep.IsEffectivelyEnabled);
            Assert.Equal(Keep, keep.Content);
            Assert.False(line.IsVisible);
            // At an earlier time the control is absent and the workspace refuses to keep anything.
            var live = controller.Scene.Seq;
            controller.Seek(live - 1);
            Settle();
            Assert.True(controller.IsReplay);
            Assert.False(keep.IsVisible);
            Assert.Throws<InvalidOperationException>(() => { _ = owner.KeepAsPersonalRuleAsync(head.Id, OwnWords, ct); });
            controller.ReturnToLive();
            Settle();
            Click(Find<Button>(window, "MemoryDecision0"));
            Assert.True(keep.IsEffectivelyVisible);
            // The earlier revision of the same rule is not the current one, and words other than those shown are refused.
            Assert.Throws<InvalidOperationException>(() => { _ = owner.KeepAsPersonalRuleAsync("r1", ImportedWords, ct); });
            Assert.Throws<InvalidOperationException>(() => { _ = owner.KeepAsPersonalRuleAsync(head.Id, OwnWords.Trim(), ct); });

            // A session's credential cannot keep a personal rule. The mind host answers that credential's own tool, and it
            // has no tool that promotes: every such name is refused and the home store holds no item afterwards.
            stage = "session-credential";
            using (var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = coding!.HostAddress })
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", coding.Scopes[CodingRole.Importer].Secret);
                using (var accepted = await client.PostAsJsonAsync("tools/list_decisions", new { task = coding.TaskId }, ct))
                    Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
                foreach (var session in coding.Scopes.Values)
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Secret);
                    foreach (var name in new[] { "keep_as_personal_rule", "promote_revision", "promote", "approve_revision" })
                    {
                        using var refused = await client.PostAsJsonAsync("tools/" + name, new { key = RuleKey, revision = head.Id, text = OwnWords }, ct);
                        Assert.Contains(refused.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.Forbidden });
                    }
                }
            }
            await NothingKeptAsync();

            // The confirmation: the exact sentence, where it will be kept, that it stays here, and that sessions do not get it.
            stage = "confirmation";
            Assert.True(keep.Focus(NavigationMethod.Tab));
            Click(keep);
            var dialog = Assert.Single(window.OwnedWindows, form => form.Name == "KeepPersonalRuleForm");
            Assert.Equal(KeepTitle, dialog.Title);
            Assert.False(dialog.CanResize);
            Assert.Equal([KeepTitle, RuleKey, OwnWords, KeptIn(homeRoot), StaysHere, NotGivenYet, KeepConfirm, Cancel], Texts(dialog));
            var buttons = dialog.GetLogicalDescendants().OfType<Button>().ToArray();
            Assert.Equal(["ConfirmKeepPersonalRule", "CancelPersonalRule"], buttons.Select(button => button.Name));
            // Cancel is the default button and has the keyboard.
            Assert.False(buttons[0].IsDefault);
            Assert.True(buttons[1].IsDefault);
            Assert.Same(buttons[1], dialog.FocusManager?.GetFocusedElement());

            // Enter on Cancel, Escape, the Cancel button and closing the dialog each keep nothing.
            dialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            await NothingKeptAsync();
            Assert.Same(keep, window.FocusManager?.GetFocusedElement());
            Click(keep);
            Assert.Single(window.OwnedWindows).KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            await NothingKeptAsync();
            Click(keep);
            Click(Assert.Single(window.OwnedWindows).GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "CancelPersonalRule"));
            await NothingKeptAsync();
            Click(keep);
            Assert.Single(window.OwnedWindows).Close();
            await NothingKeptAsync();

            // Confirming keeps exactly one item: the sentence byte for byte, and one reference to this workspace, rule and revision.
            stage = "keep";
            Click(keep);
            Click(Assert.Single(window.OwnedWindows).GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ConfirmKeepPersonalRule"));
            await PersonalSettledAsync(window);
            Assert.Empty(window.OwnedWindows);
            Assert.Equal((true, Kept), (line.IsEffectivelyVisible, line.Text));
            var kept = await new HomeStore(homeRoot).ReadAsync(ct);
            var item = Assert.Single(kept.Items);
            Assert.Equal(Encoding.UTF8.GetBytes(head.Text!), Encoding.UTF8.GetBytes(item.Words));
            var instance = Assert.Single(item.Instances);
            Assert.Equal((owner.Workspace, "repository", RuleKey, head.Id, OwnWords), (instance.Workspace, instance.WorkspaceName, instance.Key, instance.Revision, instance.Words));
            Assert.Equal(item.PromotedAt, instance.PromotedAt);
            Assert.Equal(seen, Assert.Single(kept.Workspaces));

            // Keeping the same revision again adds nothing, and the line says so.
            stage = "keep-again";
            Click(keep);
            Click(Assert.Single(window.OwnedWindows).GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ConfirmKeepPersonalRule"));
            await PersonalSettledAsync(window);
            Assert.Equal(AlreadyKept, line.Text);
            Assert.Equal(kept.Items, (await new HomeStore(homeRoot).ReadAsync(ct)).Items, (left, right) => left.Id == right.Id && left.Words == right.Words &&
                left.PromotedAt == right.PromotedAt && left.Instances.SequenceEqual(right.Instances));

            // The Personal scope lists what the home store holds, under a line that says what and where it is.
            stage = "personal-scope";
            var ledgerHeading = Find<TextBlock>(window, "ViewHeading").Text;
            var scope = Find<ComboBox>(window, "MemoryScopeChoice");
            scope.SelectedItem = "Personal";
            await PersonalSettledAsync(window);
            Assert.True(memory.ShowsPersonalMind);
            Assert.Equal(Provenance(1, 1, 1, homeRoot), Find<TextBlock>(window, "PersonalMindProvenance").Text);
            Assert.True(Find<TextBlock>(window, "PersonalMindProvenance").IsEffectivelyVisible);
            Assert.False(Find<TextBlock>(window, "PersonalMindStatus").IsVisible);
            Assert.Equal(NotInThisVersion, Find<TextBlock>(window, "PersonalMindNotInThisVersion").Text);
            Assert.Equal(
            [
                RulesHeading, OwnWords,
                "From repository · rule · revision " + head.Id + " · promoted by you " + Shown(item.PromotedAt),
                WorkspacesHeading, "repository · " + repo + " · last opened " + Shown(seen.LastOpenedAt)
            ], Listed(memory));
            // The page around the view says this is the home store, not the workspace ledger.
            Assert.Equal(Heading, Find<TextBlock>(window, "ViewHeading").Text);
            Assert.Equal(Subtitle, Find<TextBlock>(window, "ViewSubtitle").Text);
            Assert.StartsWith(Source, Find<TextBlock>(window, "SourceContext").Text, StringComparison.Ordinal);

            // Another window of the app opened the same workspace later. The scope shows that only after "Read again".
            stage = "read-again";
            await new HomeStore(homeRoot).RecordWorkspaceAsync(owner.Workspace, "repository", repo, DateTimeOffset.UtcNow.AddMinutes(5), ct);
            Settle();
            Assert.Contains("repository · " + repo + " · last opened " + Shown(seen.LastOpenedAt), Listed(memory));
            Click(Find<Button>(window, "PersonalMindReadAgain"));
            await PersonalSettledAsync(window);
            var reopened = Assert.Single((await new HomeStore(homeRoot).ReadAsync(ct)).Workspaces);
            Assert.NotEqual(Shown(seen.LastOpenedAt), Shown(reopened.LastOpenedAt));
            seen = reopened;
            Assert.Equal(
            [
                RulesHeading, OwnWords,
                "From repository · rule · revision " + head.Id + " · promoted by you " + Shown(item.PromotedAt),
                WorkspacesHeading, "repository · " + repo + " · last opened " + Shown(seen.LastOpenedAt)
            ], Listed(memory));
            Assert.Equal(Provenance(1, 1, 1, homeRoot), Find<TextBlock>(window, "PersonalMindProvenance").Text);

            // The graph draws the item, its instance and the workspace, with the stored relationships between them.
            stage = "personal-graph";
            Click(Find<Button>(window, "MemoryLayoutGraph"));
            var graph = memory.CurrentGraph;
            Assert.Equal([(MemoryGraphKind.Workspace, owner.Workspace), (MemoryGraphKind.PersonalItem, item.Id), (MemoryGraphKind.Instance, instance.Id)],
                graph.Nodes.Keys.Select(key => (key.Kind, key.Id)));
            Assert.Equal([("HAS_INSTANCE", item.Id, instance.Id), ("FROM_WORKSPACE", instance.Id, owner.Workspace)],
                graph.Edges.Select(edge => (edge.Type, edge.From.Id, edge.To.Id)));
            Assert.Equal(OwnWords, graph.Nodes[new(MemoryGraphKind.PersonalItem, item.Id)].Words);
            Assert.Contains(PersonalRuleLegend, Texts(Find<Expander>(window, "MemoryGraphNodeLegend")));
            Assert.Contains(HasInstanceLegend, Texts(Find<Expander>(window, "MemoryGraphRelationshipLegend")));
            Assert.Contains(FromWorkspaceLegend, Texts(Find<Expander>(window, "MemoryGraphRelationshipLegend")));
            Assert.Equal(Provenance(1, 1, 1, homeRoot), Find<TextBlock>(window, "PersonalMindProvenance").Text);
            Click(Find<Button>(window, "MemoryLayoutList"));

            // Removal asks first, with Cancel focused; cancelling removes nothing.
            stage = "remove";
            var remove = memory.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "RemovePersonalRule");
            Assert.Equal(Remove, remove.Content);
            Click(remove);
            dialog = Assert.Single(window.OwnedWindows, form => form.Name == "RemovePersonalRuleForm");
            Assert.Equal(RemoveTitle, dialog.Title);
            Assert.Equal([RemoveTitle, OwnWords, RemoveFrom(homeRoot), RemoveLeavesWorkspace, RemoveConfirm, Cancel], Texts(dialog));
            Assert.Same(dialog.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "CancelPersonalRule"), dialog.FocusManager?.GetFocusedElement());
            dialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Settle();
            Assert.Empty(window.OwnedWindows);
            Assert.Single((await new HomeStore(homeRoot).ReadAsync(ct)).Items);
            // Confirming deletes the item and its instance reference from the home store. The workspace entry stays.
            Click(memory.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "RemovePersonalRule"));
            Click(Assert.Single(window.OwnedWindows).GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ConfirmRemovePersonalRule"));
            await PersonalSettledAsync(window);
            var removed = await new HomeStore(homeRoot).ReadAsync(ct);
            Assert.Empty(removed.Items);
            Assert.Equal(seen, Assert.Single(removed.Workspaces));
            Assert.Equal(new SortedDictionary<string, long>(StringComparer.Ordinal) { ["ConstellateSchema"] = 1, ["Workspace"] = 1 },
                await HomeStoreTests.CountsAsync(homeRoot, "MATCH (n) UNWIND labels(n) AS name RETURN name, count(*) AS total", ct));
            Assert.Equal(Removed, Find<TextBlock>(window, "PersonalMindNotice").Text);
            Assert.Equal(Empty, Find<TextBlock>(window, "PersonalMindStatus").Text);
            Assert.Equal(Provenance(0, 0, 1, homeRoot), Find<TextBlock>(window, "PersonalMindProvenance").Text);
            Assert.Equal([WorkspacesHeading, "repository · " + repo + " · last opened " + Shown(seen.LastOpenedAt)],
                Listed(memory));

            // Leaving the scope brings back the ledger's heading, and the removed rule can be kept again.
            scope.SelectedItem = "Workspace";
            Settle();
            Assert.Equal(ledgerHeading, Find<TextBlock>(window, "ViewHeading").Text);
            Assert.False(Find<StackPanel>(window, "PersonalMindPanel").IsVisible);

            // Nothing under the workspace folder changed, and the workspace ledger gained nothing.
            stage = "workspace-untouched";
            Assert.True(await owner.RefreshAsync(ct));
            Settle();
            Assert.Equal(ledger, (controller.Document.Records.Count, controller.Document.LastSequence, controller.Scene.Rules.Count));
            Assert.Equal(tree, Tree(repo));
            Assert.False(HomeStore.IsWithin(homeRoot, repo));
            // The profile folder holds the home store and its lease, and nothing else.
            Assert.Equal(["home", "home.lease"],
                Directory.EnumerateFileSystemEntries(Path.Combine(profile, ".constellate")).Select(Path.GetFileName).Order(StringComparer.Ordinal));

            stage = "close";
            var data = owner.DataDirectory;
            window.Close(); await window.ConnectionShutdown; window = null;
            await owner.DisposeAsync(); owner = null;
            // The workspace's own store holds no personal item and no instance.
            var labels = await HomeStoreTests.CountsAsync(data, "MATCH (n) UNWIND labels(n) AS name RETURN name, count(*) AS total", ct);
            Assert.DoesNotContain("PersonalItem", labels.Keys);
            Assert.DoesNotContain("Instance", labels.Keys);

            async Task NothingKeptAsync()
            {
                Settle();
                Assert.Empty(window!.OwnedWindows);
                await window.PersonalMindCompletion.WaitAsync(TimeSpan.FromSeconds(30), ct);
                Settle();
                Assert.False(line.IsVisible);
                var read = await new HomeStore(homeRoot).ReadAsync(ct);
                Assert.Empty(read.Items);
                Assert.Equal(seen, Assert.Single(read.Workspaces));
            }
        }
        catch
        {
            output.WriteLine("Personal mind fixture failed at stage=" + stage);
            throw;
        }
        finally
        {
            if (window is not null) { window.Close(); await window.ConnectionShutdown; }
            if (owner is not null) await owner.DisposeAsync();
        }
    }

    /// <summary>Every folder and file under the workspace folder, each file with its digest: the checkout, .git, .mind and
    /// .relate. Only .relate/store is left out, and the open lease is listed by name: those files belong to the running
    /// Relate server of the working store and to the open workspace, and the ledger's own counts are compared apart.</summary>
    private static SortedDictionary<string, string> Tree(string repo)
    {
        var entries = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFileSystemEntries(repo, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(repo, path).Replace('\\', '/');
            if (relative == ".relate/store" || relative.StartsWith(".relate/store/", StringComparison.Ordinal)) continue;
            if (Directory.Exists(path)) { entries[relative + "/"] = "folder"; continue; }
            // The live workspace holds its lease open and unshared for as long as it is open.
            if (relative == ".relate/live-workspace.lease") { entries[relative] = "the open workspace's lease"; continue; }
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            entries[relative] = Convert.ToHexString(SHA256.HashData(file));
        }
        return entries;
    }

    private static async Task PersonalSettledAsync(MainWindow window)
    {
        var ct = TestContext.Current.CancellationToken;
        for (var pass = 0; pass < 8; pass++)
        {
            var current = window.PersonalMindCompletion;
            await current.WaitAsync(TimeSpan.FromSeconds(60), ct);
            Settle();
            if (ReferenceEquals(current, window.PersonalMindCompletion)) return;
        }
        Assert.Fail("The home store's work did not settle.");
    }

    private static string[] Texts(Control root) => root.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text).OfType<string>().ToArray();
    private static T Find<T>(Control root, string name) where T : Control => root.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);
    /// <summary>The lines of the scope's list, top to bottom, without the captions of its buttons.</summary>
    private static string[] Listed(MemoryView memory) => memory.Children.OfType<ScrollViewer>().Single().GetLogicalDescendants().OfType<TextBlock>()
        .Where(block => block.FindLogicalAncestorOfType<Button>() is null).Select(block => block.Text ?? "").ToArray();

    private static void Click(Button button)
    {
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, (button.Name ?? button.Content?.ToString()) + " is not available.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    private static void Settle()
    {
        for (var pass = 0; pass < 3; pass++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }
}
