using System.Globalization;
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
using Constellate.Store.Relate;
using Neo4j.Driver;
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
    private const string NotInRecording = "Personal rules are kept in a home store, by you, from a live workspace. " +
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
    private const string StaysOutside = "The home store is outside this workspace's repository. Keeping these words changes nothing in the workspace.";
    private const string RetractedHere = "In this workspace this rule is retracted for future delivery. Keeping it as a personal rule does not change that.";
    private const string KeepTip = "Keep the selected rule's current words for yourself, in the home store. You confirm the exact words first.";
    private const string RemoveTip = "Delete this personal rule and its instance references from the home store. You confirm first.";
    private const string KeepRefused = "The workspace or the selected rule changed before you confirmed. Nothing was kept.";
    private const string InstanceAdded = "Kept. These words are now the personal rule’s words; its earlier words stay in the home store as history.";
    private const string KeepFailed = "The rule was not kept: the home store could not be written.";
    private const string RemoveMissing = "The home store no longer held that personal rule. Nothing was removed.";
    private const string RemoveFailed = "The personal rule was not removed: the home store could not be written.";
    private const string RecordsWorkspaces = "Opening a workspace live records its name and folder in the home store. " +
        "This version has no control that removes a workspace entry.";
    private const string HowCreated = "A home store is created there when a workspace is opened live or when you keep a rule.";
    private const string NoStoreGraph = "There is no home store to draw.";
    private const string HeadingTip = "The home store. It is not this workspace's ledger, and its folder is outside this workspace's repository.";
    private const string GivenToSessions = "Each workspace you open live gets a read-only copy for its sessions; where a workspace item uses " +
        "the same key, the workspace's item is given instead. The copy is never written to .mind/.";
    private const string OverriddenHere = "Overridden in this workspace by the workspace's rule: its own item is given instead.";
    private const string Kept = "Kept as a personal rule in the home store.";
    private const string AlreadyKept = "This revision is already kept as a personal rule. Nothing was added.";
    private const string Reading = "Reading the home store…";
    private const string ReadFailed = "The home store could not be read. Nothing in it was changed.";
    private const string Empty = "No personal rules yet. To keep one, choose the Workspace scope, select a rule you approved in your own words, " +
        "and choose “Keep as a personal rule…”.";
    private const string NotInThisVersion = "Not in this version: the Overseer proposes no promotion; nothing about a harness is kept here.";
    private const string RulesHeading = "PERSONAL RULES · PROMOTED BY YOU";
    private const string WorkspacesHeading = "Workspaces this home has seen";
    private const string Remove = "Remove…";
    private const string RemoveTitle = "Remove this personal rule";
    private const string RemoveConfirm = "Remove from the home store";
    private const string RemoveLeavesWorkspace = "The rule in the workspace it came from is not changed.";
    private const string Removed = "Personal rule removed from the home store.";
    private const string WorkspaceNotRecorded = "This workspace could not be recorded in the home store.";
    private const string Heading = "Your personal rules";
    private const string Subtitle = "Rules you chose to keep for yourself, read from the home store. This is not the workspace ledger.";
    private const string Source = "Kept by you in the home store. Sessions are given read-only copies; a workspace item with the same key comes first.";
    private const string PersonalRuleLegend = "Personal rule · a sentence you chose to keep, stored word for word";
    private const string InstanceLegend = "Promoted revision · the rule key, revision and words it came from, as stored";
    private const string WorkspaceLegend = "Workspace · one this home has seen, stored with its name and folder";
    private const string HasInstanceLegend = "HAS_INSTANCE · Stored in the home store: the personal rule keeps a reference to this revision as you promoted it.";
    private const string FromWorkspaceLegend = "FROM_WORKSPACE · Stored in the home store: the promoted revision came from this workspace's ledger.";

    /// <summary>A folder as the screen writes it: from "~" when it is inside the profile folder, whole otherwise. The
    /// product's rule, written again here; <see cref="HomeStoreTests"/> pins it with a profile of its own.</summary>
    private static string Folder(string path)
    {
        char[] separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd(separators);
        var comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!Path.IsPathFullyQualified(path) || profile.Length <= (Path.GetPathRoot(profile) ?? "").TrimEnd(separators).Length) return path;
        return path.Equals(profile, comparison) || path.StartsWith(profile + Path.DirectorySeparatorChar, comparison) ? "~" + path[profile.Length..] : path;
    }
    private static string KeptIn(string root) => "It will be kept in the home store at " + Folder(root) + ".";
    private static string RemoveFrom(string root) => "This deletes the personal rule and its instance references from the home store at " + Folder(root) + ".";
    private static string FolderTip(string root) => "The home store's folder: " + root;
    private static string GivenFolderTip(string root) => "The home folder this workspace was given: " + root;
    private static string InsideRepository(string root) => "The home store was not opened: the home folder " + Folder(root) +
        " is inside this workspace's repository. Personal rules are neither read nor kept here.";
    private static string MissingFolder(string root) => "The home folder " + Folder(root) + " does not exist, so there is no home store to read. " + HowCreated;
    private static string EmptyFolder(string root) => "The home folder " + Folder(root) + " is empty: it holds no home store. " + HowCreated;
    private static string Provenance(int rules, int instances, int workspaces, string root) =>
        "Personal mind · " + rules + (rules == 1 ? " personal rule" : " personal rules") + " with " + instances + (instances == 1 ? " instance" : " instances") +
        ", and " + workspaces + (workspaces == 1 ? " workspace" : " workspaces") + " seen, in the home store at " + Folder(root) +
        " · promoted by you · outside this workspace's repository · given to sessions as read-only copies";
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

            // A rule retracted for future delivery can still be kept, and the confirmation then says that it is retracted
            // here. A retraction that is only proposed or approved is not one yet.
            var home = Path.Combine(Path.GetTempPath(), "a-home-that-is-never-created-" + Guid.NewGuid().ToString("N"), ".constellate", "home");
            var retracting = ReplayTests.Story().At(controller.Scene.Seq);
            Assert.False(LiveWorkspaceSession.RetractedForFutureDelivery(retracting, "checkpoint-r2"));
            var retraction = new RuleRetractionNode(Guid.NewGuid(), "checkpoint-r2", "No longer how rows are saved.", DateTimeOffset.UtcNow, 1, "approval");
            retracting.RuleRetractions[retraction.Id] = retraction;
            Assert.False(LiveWorkspaceSession.RetractedForFutureDelivery(retracting, "checkpoint-r2"));
            retracting.RuleRetractions[retraction.Id] = retraction with { Review = new("fixture/repo", "main", 7, "abc", 9) };
            Assert.True(LiveWorkspaceSession.RetractedForFutureDelivery(retracting, "checkpoint-r2"));
            Assert.False(LiveWorkspaceSession.RetractedForFutureDelivery(retracting, "checkpoint-r1"));
            Assert.Null(LiveWorkspaceSession.PersonalIneligibility(retracting, retracting.Rules["checkpoint-r2"]));
            Assert.Equal([KeptIn(home), StaysOutside, GivenToSessions], PersonalMindWords.KeepNotes(home, retracted: false));
            Assert.Equal([KeptIn(home), StaysOutside, RetractedHere, GivenToSessions], PersonalMindWords.KeepNotes(home, retracted: true));
            Assert.False(Directory.Exists(Path.GetDirectoryName(Path.GetDirectoryName(home))));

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
            Assert.Equal(KeepTip, ToolTip.GetTip(keep));
            Click(keep);
            Assert.Equal("checkpoint-r2", requested);
            // While the home store is being written the control waits; afterwards one line says what happened.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, Live: true, Busy: true));
            memory.Refresh();
            Assert.Equal((true, false), (keep.IsVisible, keep.IsEnabled));
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, Live: true) { KeepNotice = ("checkpoint-r2", AlreadyKept) });
            memory.Refresh();
            Assert.Equal((true, true, true, AlreadyKept), (keep.IsVisible, keep.IsEnabled, line.IsVisible, line.Text));
            // A home folder that could not be used did not stop the workspace. The control stands disabled beside the one
            // sentence that says why, and pressing it asks for nothing.
            var unusable = new PersonalMindState(PersonalAvailability.Unusable, root) { Reason = InsideRepository(root) };
            memory.SetPersonalMind(unusable);
            memory.Refresh();
            Assert.Equal((true, false, true, InsideRepository(root)), (keep.IsVisible, keep.IsEnabled, line.IsEffectivelyVisible, line.Text));
            Assert.Equal(GivenFolderTip(root), ToolTip.GetTip(line));
            requested = null;
            keep.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Null(requested);
            // Away from the present the control is absent, and the line says how to get it back.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, Live: false));
            memory.Refresh();
            Assert.Equal((false, true, NotLive), (keep.IsVisible, line.IsVisible, line.Text));
            Assert.Null(ToolTip.GetTip(line));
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
            // One line says what opening a workspace live writes into the home store.
            Assert.Equal(RecordsWorkspaces, Find<TextBlock>(window, "PersonalMindRecordsWorkspaces").Text);
            Assert.True(Find<TextBlock>(window, "PersonalMindRecordsWorkspaces").IsEffectivelyVisible);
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
            Assert.Equal(FolderTip(root), ToolTip.GetTip(provenance));

            // A home folder that does not exist is said in words. No count is written, because no store answered.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, new HomeSnapshot(root, false, [], [])));
            memory.Refresh();
            Assert.False(provenance.IsVisible);
            Assert.Null(provenance.Text);
            Assert.Equal((true, MissingFolder(root)), (status.IsVisible, status.Text));
            Assert.Equal(FolderTip(root), ToolTip.GetTip(status));
            Assert.Empty(Listed(memory));
            foreach (var text in Texts(memory))
                Assert.DoesNotMatch("\\b0 (personal rules?|instances?|workspaces?)\\b", text);
            Click(Find<Button>(window, "MemoryLayoutGraph"));
            Assert.Equal((true, NoStoreGraph), (Find<TextBlock>(window, "MemoryGraphEmpty").IsEffectivelyVisible, Find<TextBlock>(window, "MemoryGraphEmpty").Text));
            Assert.Empty(memory.CurrentGraph.Nodes);
            Click(Find<Button>(window, "MemoryLayoutList"));
            // So is a folder that exists and holds nothing, with what could not be recorded said after it.
            memory.SetPersonalMind(new(PersonalAvailability.Home, root, new HomeSnapshot(root, false, [], []) { EmptyFolder = true }, WorkspaceRecorded: false));
            memory.Refresh();
            Assert.False(provenance.IsVisible);
            Assert.Equal(EmptyFolder(root) + " " + WorkspaceNotRecorded, status.Text);
            Assert.Empty(Listed(memory));

            // A home folder found unusable when the workspace opened: the scope says that personal memory is unavailable
            // and why, with the same sentence as beside the control, and shows nothing of a home store.
            memory.SetPersonalMind(unusable);
            memory.Refresh();
            Assert.False(memory.ShowsPersonalMind);
            Assert.False(panel.IsVisible);
            Assert.Equal([Unavailable, InsideRepository(root)], Listed(memory));
            Assert.Equal(GivenFolderTip(root), ToolTip.GetTip(Find<TextBlock>(window, "PersonalMindUnavailableReason")));
            Click(Find<Button>(window, "MemoryLayoutGraph"));
            Assert.Equal((true, InsideRepository(root)), (Find<TextBlock>(window, "MemoryGraphEmpty").IsEffectivelyVisible, Find<TextBlock>(window, "MemoryGraphEmpty").Text));
            Assert.DoesNotContain(Texts(Find<Expander>(window, "MemoryGraphNodeLegend")), text => text == PersonalRuleLegend);
            Click(Find<Button>(window, "MemoryLayoutList"));
            Assert.Equal(2, asked);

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
            Assert.All(memory.GetLogicalDescendants().OfType<Button>().Where(button => button.Name == "RemovePersonalRule"), button => Assert.Equal(RemoveTip, ToolTip.GetTip(button)));
            // The whole folder of the home store, and of each workspace as stored, is in the line's tooltip.
            Assert.Equal(FolderTip(root), ToolTip.GetTip(provenance));
            Assert.Null(ToolTip.GetTip(status));
            Assert.Equal(["Folder, as stored: C:\\work\\checkpoint-lab", null],
                memory.GetLogicalDescendants().OfType<TextBlock>().Where(block => block.Name == "HomeWorkspace").Select(block => ToolTip.GetTip(block) as string));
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
            Assert.Null(owner.HomeUnusable);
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
            owner = await LiveWorkspaceSession.OpenAsync(plain with { HomeRoot = homeRoot }, action => Dispatcher.UIThread.Post(action),
                inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
            Assert.Null(owner.HomeUnusable);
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

            // From here on nothing under the workspace folder may change, and its ledger gains only the personal overlay (W5).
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

            // The mind host has no tool that keeps a personal rule, so there is no route for a session's credential to be
            // refused at: HomeStoreTests.NoSessionToolReachesTheHomeStore states that. Nothing has been kept so far.
            await NothingKeptAsync();

            // The confirmation: the exact sentence, where it will be kept, that it stays here, and that sessions do not get it.
            stage = "confirmation";
            Assert.True(keep.Focus(NavigationMethod.Tab));
            Click(keep);
            var dialog = Assert.Single(window.OwnedWindows, form => form.Name == "KeepPersonalRuleForm");
            Assert.Equal(KeepTitle, dialog.Title);
            Assert.False(dialog.CanResize);
            Assert.Equal([KeepTitle, RuleKey, OwnWords, KeptIn(homeRoot), StaysOutside, GivenToSessions, KeepConfirm, Cancel], Texts(dialog));
            Assert.Equal(FolderTip(homeRoot), ToolTip.GetTip(Find<TextBlock>(dialog, "PersonalRuleHomeFolder")));
            Assert.Equal(KeepTip, ToolTip.GetTip(keep));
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

            // The owner confirms after the workspace left the present: the workspace refuses, nothing is kept, and back
            // at the present one line says so. The rule and its words did not change, and the line does not say they did.
            stage = "refused";
            Click(keep);
            var late = Assert.Single(window.OwnedWindows, form => form.Name == "KeepPersonalRuleForm");
            controller.Seek(controller.Scene.Seq - 1);
            Settle();
            Assert.True(controller.IsReplay);
            Click(late.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ConfirmKeepPersonalRule"));
            await PersonalSettledAsync(window);
            Assert.Empty(window.OwnedWindows);
            Assert.Empty((await new HomeStore(homeRoot).ReadAsync(ct)).Items);
            Assert.False(keep.IsVisible);
            controller.ReturnToLive();
            Settle();
            Click(Find<Button>(window, "MemoryDecision0"));
            Assert.Equal((head.Id, OwnWords), (controller.Scene.Heads[RuleKey], controller.Scene.Rules[head.Id].Text));
            Assert.Equal((true, true, true, KeepRefused), (keep.IsEffectivelyVisible, keep.IsEffectivelyEnabled, line.IsEffectivelyVisible, line.Text));
            Assert.Empty((await new HomeStore(homeRoot).ReadAsync(ct)).Items);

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
            Assert.Equal(RecordsWorkspaces, Find<TextBlock>(window, "PersonalMindRecordsWorkspaces").Text);
            Assert.True(Find<TextBlock>(window, "PersonalMindRecordsWorkspaces").IsEffectivelyVisible);
            // The item was copied into this workspace too, where the workspace's own rule uses its key (W5).
            Assert.Equal(
            [
                RulesHeading, OwnWords,
                "From repository · rule · revision " + head.Id + " · promoted by you " + Shown(item.PromotedAt), OverriddenHere,
                WorkspacesHeading, "repository · " + Folder(repo) + " · last opened " + Shown(seen.LastOpenedAt)
            ], Listed(memory));
            // The page around the view says this is the home store, not the workspace ledger.
            Assert.Equal(HeadingTip, ToolTip.GetTip(Find<TextBlock>(window, "ViewHeading")));
            Assert.Equal(Heading, Find<TextBlock>(window, "ViewHeading").Text);
            Assert.Equal(Subtitle, Find<TextBlock>(window, "ViewSubtitle").Text);
            Assert.StartsWith(Source, Find<TextBlock>(window, "SourceContext").Text, StringComparison.Ordinal);

            // Another window of the app opened the same workspace later. The scope shows that only after "Read again".
            stage = "read-again";
            await new HomeStore(homeRoot).RecordWorkspaceAsync(owner.Workspace, "repository", repo, DateTimeOffset.UtcNow.AddMinutes(5), ct);
            Settle();
            Assert.Contains("repository · " + Folder(repo) + " · last opened " + Shown(seen.LastOpenedAt), Listed(memory));
            Click(Find<Button>(window, "PersonalMindReadAgain"));
            await PersonalSettledAsync(window);
            var reopened = Assert.Single((await new HomeStore(homeRoot).ReadAsync(ct)).Workspaces);
            Assert.NotEqual(Shown(seen.LastOpenedAt), Shown(reopened.LastOpenedAt));
            seen = reopened;
            Assert.Equal(
            [
                RulesHeading, OwnWords,
                "From repository · rule · revision " + head.Id + " · promoted by you " + Shown(item.PromotedAt), OverriddenHere,
                WorkspacesHeading, "repository · " + Folder(repo) + " · last opened " + Shown(seen.LastOpenedAt)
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
            Assert.Equal(RemoveTip, ToolTip.GetTip(remove));
            Click(remove);
            dialog = Assert.Single(window.OwnedWindows, form => form.Name == "RemovePersonalRuleForm");
            Assert.Equal(RemoveTitle, dialog.Title);
            Assert.Equal([RemoveTitle, OwnWords, RemoveFrom(homeRoot), RemoveLeavesWorkspace, RemoveConfirm, Cancel], Texts(dialog));
            Assert.Equal(FolderTip(homeRoot), ToolTip.GetTip(Find<TextBlock>(dialog, "PersonalRuleHomeFolder")));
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
            Assert.Equal([WorkspacesHeading, "repository · " + Folder(repo) + " · last opened " + Shown(seen.LastOpenedAt)],
                Listed(memory));

            // Leaving the scope brings back the ledger's heading, and the removed rule can be kept again.
            scope.SelectedItem = "Workspace";
            Settle();
            Assert.Equal(ledgerHeading, Find<TextBlock>(window, "ViewHeading").Text);
            Assert.False(Find<StackPanel>(window, "PersonalMindPanel").IsVisible);
            stage = "keep-after-removal";
            Click(Find<Button>(window, "MemoryDecision0"));
            Click(keep);
            Click(Assert.Single(window.OwnedWindows).GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ConfirmKeepPersonalRule"));
            await PersonalSettledAsync(window);
            Assert.Equal(Kept, line.Text);
            Assert.Equal(item.Id, Assert.Single((await new HomeStore(homeRoot).ReadAsync(ct)).Items).Id);

            // Another window of the app removed that rule while this one was asking. Confirming removes nothing more,
            // and the line says the store no longer held it.
            stage = "remove-missing";
            scope.SelectedItem = "Personal";
            await PersonalSettledAsync(window);
            Click(memory.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "RemovePersonalRule"));
            var asking = Assert.Single(window.OwnedWindows, form => form.Name == "RemovePersonalRuleForm");
            Assert.True(await new HomeStore(homeRoot).RemoveAsync(item.Id, ct));
            Click(asking.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "ConfirmRemovePersonalRule"));
            await PersonalSettledAsync(window);
            Assert.Equal(RemoveMissing, Find<TextBlock>(window, "PersonalMindNotice").Text);
            Assert.Equal([WorkspacesHeading, "repository · " + Folder(repo) + " · last opened " + Shown(seen.LastOpenedAt)],
                Listed(memory));
            Assert.Equal(new SortedDictionary<string, long>(StringComparer.Ordinal) { ["ConstellateSchema"] = 1, ["Workspace"] = 1 },
                await HomeStoreTests.CountsAsync(homeRoot, "MATCH (n) UNWIND labels(n) AS name RETURN name, count(*) AS total", ct));
            scope.SelectedItem = "Workspace";
            Settle();
            Assert.Equal(ledgerHeading, Find<TextBlock>(window, "ViewHeading").Text);

            // Nothing under the workspace folder changed. The workspace ledger gained only the personal overlay (W5): a copy on
            // each keep, a withdrawal on each removal, recorded by the host and never exported. Its rules did not change.
            stage = "workspace-untouched";
            Assert.True(await owner.RefreshAsync(ct));
            Settle();
            Assert.Equal(ledger.Item3, controller.Scene.Rules.Count);
            var overlay = controller.Document.Records.Skip(ledger.Item1).ToArray();
            Assert.Equal(["copy", "withdraw", "copy", "withdraw"], overlay.Select(record => record.Event.Kind == SceneKind.PersonalItemOverlaid
                ? record.Event.Payload.GetProperty("action").GetString() : record.Event.Kind.ToString()));
            Assert.All(overlay, record => Assert.Equal((ProjectionDisposition.Applied, ExportStatus.NotApplicable), (record.Metadata.Projection, record.Metadata.Export)));
            Assert.False(controller.Scene.PersonalHeads.ContainsKey(RuleKey));
            Assert.Equal(tree, Tree(repo));
            Assert.False(HomeStore.IsWithin(homeRoot, repo));
            // The profile folder holds the home store and its lease, and nothing else.
            Assert.Equal(["home", "home.lease"],
                Directory.EnumerateFileSystemEntries(Path.Combine(profile, ".constellate")).Select(Path.GetFileName).Order(StringComparer.Ordinal));

            stage = "close";
            var data = owner.DataDirectory;
            window.Close(); await window.ConnectionShutdown; window = null;
            await owner.DisposeAsync(); owner = null;
            // The workspace's own store holds the withdrawn copy's key and no instance: the home store's references stay there.
            var labels = await HomeStoreTests.CountsAsync(data, "MATCH (n) UNWIND labels(n) AS name RETURN name, count(*) AS total", ct);
            Assert.Equal(1, labels["PersonalItem"]);
            Assert.DoesNotContain("Instance", labels.Keys);
            Assert.Empty(await HomeStoreTests.CountsAsync(data, "MATCH (:PersonalItem)-[:HEAD]->(r) RETURN r.id AS name, count(*) AS total", ct));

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

    [AvaloniaFact]
    public async Task AProblemWithTheHomeFolderNeverStopsTheWorkspaceAndTheWindowSaysWhatItFound()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths();
        var stage = "fixture";
        var repo = Path.Combine(paths.Root, "repository");
        var profile = Path.Combine(paths.Root, "profile");
        var homeRoot = HomeStore.DefaultRoot(profile);
        const string elsewhere = "live:eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee";
        LiveWorkspaceSession? owner = null;
        MainWindow? window = null;
        try
        {
            await SelectedWorkspaceTests.InitializeAsync(repo);
            await SelectedWorkspaceTests.WriteMindAsync(repo, ImportedWords);
            await SelectedWorkspaceTests.GitAsync(repo, "add", ".mind");
            await SelectedWorkspaceTests.GitAsync(repo, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
                "commit", "--quiet", "-m", "Controlled personal mind source");
            var plain = paths.Options with { WorkspacePath = repo };

            // The repository is the profile folder, so the profile default for the home store lies inside it. The workspace
            // opens all the same, without a home store, and nothing is created at that folder.
            stage = "home-inside-the-repository";
            var inside = HomeStore.DefaultRoot(repo);
            owner = await LiveWorkspaceSession.OpenAsync(plain with { HomeRoot = inside }, action => Dispatcher.UIThread.Post(action),
                inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
            Assert.True(owner.Status.Ready);
            Assert.Null(owner.HomeRoot);
            Assert.Equal((HomeProblem.InsideWorkspace, inside), owner.HomeUnusable);
            await owner.HomeRegistration;
            Assert.Null(owner.HomeRecordedWorkspace);
            Assert.Throws<InvalidOperationException>(() => { _ = owner.ReadPersonalMindAsync(ct); });
            Assert.Throws<InvalidOperationException>(() => { _ = owner.KeepAsPersonalRuleAsync("r1", ImportedWords, ct); });
            owner.Controller.SetView(ReplayView.Memory);
            window = App.CreateLiveWindow(owner);
            window.Show();
            Settle();
            // "Keep as a personal rule…" stands disabled, with the reason beside it at every level of detail.
            Click(Find<Button>(window, "MemoryDecision0"));
            var disabled = Find<Button>(window, "KeepPersonalRule");
            var why = Find<TextBlock>(window, "KeepPersonalRuleLine");
            Assert.Equal((true, false, Keep), (disabled.IsEffectivelyVisible, disabled.IsEffectivelyEnabled, disabled.Content));
            Assert.Equal((true, InsideRepository(inside)), (why.IsEffectivelyVisible, why.Text));
            Assert.Equal(GivenFolderTip(inside), ToolTip.GetTip(why));
            disabled.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.Empty(window.OwnedWindows);
            // The Personal scope says that personal memory is unavailable, and why, with the same sentence.
            var ledger = Find<TextBlock>(window, "ViewHeading").Text;
            Find<ComboBox>(window, "MemoryScopeChoice").SelectedItem = "Personal";
            Settle();
            Assert.False(Find<MemoryView>(window, "LedgerMemoryView").ShowsPersonalMind);
            Assert.False(Find<StackPanel>(window, "PersonalMindPanel").IsVisible);
            Assert.Equal([Unavailable, InsideRepository(inside)], Listed(Find<MemoryView>(window, "LedgerMemoryView")));
            Assert.Equal(ledger, Find<TextBlock>(window, "ViewHeading").Text);
            Click(Find<Button>(window, "MemoryLayoutGraph"));
            Assert.Equal(InsideRepository(inside), Find<TextBlock>(window, "MemoryGraphEmpty").Text);
            // The workspace itself works.
            Assert.True(await owner.RefreshAsync(ct));
            Settle();
            window.Close(); await window.ConnectionShutdown; window = null;
            await owner.DisposeAsync(); owner = null;
            Assert.False(Directory.Exists(Path.Combine(repo, ".constellate")));
            Assert.False(Directory.Exists(profile));

            // The owner edits the shared rule file while the workspace is closed, so that there is a sentence to answer.
            var note = Path.Combine(repo, ".mind", "Revision", "revision.md");
            await File.WriteAllTextAsync(note, (await File.ReadAllTextAsync(note, ct)).Replace(ImportedWords, EditedWords, StringComparison.Ordinal),
                new UTF8Encoding(false), ct);

            // A home store written by another version: the folder is usable, the store is not. The workspace opens, the
            // workspace is not recorded, and each act on the home store says that it failed.
            stage = "home-of-another-version";
            var earlier = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
            await new HomeStore(homeRoot).RecordWorkspaceAsync(elsewhere, "elsewhere", Path.Combine(paths.Root, "elsewhere"), earlier, ct);
            await SetSchemaVersionAsync(homeRoot, 2, ct);
            owner = await LiveWorkspaceSession.OpenAsync(plain with { HomeRoot = homeRoot }, action => Dispatcher.UIThread.Post(action),
                inputs => new LiveWorkspaceTests.ControlledCoding(inputs), ct);
            Assert.True(owner.Status.Ready);
            Assert.Equal(homeRoot, owner.HomeRoot);
            Assert.Null(owner.HomeUnusable);
            await owner.HomeRegistration.WaitAsync(TimeSpan.FromSeconds(60), ct);
            Assert.False(owner.HomeRecordedWorkspace);
            var controller = owner.Controller;
            controller.SetView(ReplayView.Memory);
            window = App.CreateLiveWindow(owner);
            window.Show();
            Settle();
            var memory = Find<MemoryView>(window, "LedgerMemoryView");
            var keep = Find<Button>(window, "KeepPersonalRule");
            var line = Find<TextBlock>(window, "KeepPersonalRuleLine");
            var scope = Find<ComboBox>(window, "MemoryScopeChoice");
            var status = Find<TextBlock>(window, "PersonalMindStatus");
            var provenance = Find<TextBlock>(window, "PersonalMindProvenance");
            var notice = Find<TextBlock>(window, "PersonalMindNotice");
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

            // Keeping is offered, because the folder is usable. The store refuses, and the line says the rule was not kept.
            stage = "keep-failed";
            await KeepAsync();
            Assert.Equal((true, KeepFailed), (line.IsEffectivelyVisible, line.Text));
            // The Personal scope says the store could not be read and that this workspace is not recorded in it.
            scope.SelectedItem = "Personal";
            await PersonalSettledAsync(window);
            Assert.True(memory.ShowsPersonalMind);
            Assert.Equal((true, ReadFailed + " " + WorkspaceNotRecorded), (status.IsEffectivelyVisible, status.Text));
            Assert.False(provenance.IsVisible);
            Assert.Empty(Listed(memory));
            Assert.Equal(Heading, Find<TextBlock>(window, "ViewHeading").Text);
            Assert.True(await owner.RefreshAsync(ct));
            Settle();
            Assert.True(controller.IsConnected && controller.FeedAvailable);
            // The store is as it was: one workspace entry, none for this workspace, no rule.
            await SetSchemaVersionAsync(homeRoot, HomeStore.SchemaVersion, ct);
            var untouched = await new HomeStore(homeRoot).ReadAsync(ct);
            Assert.Empty(untouched.Items);
            Assert.Equal(elsewhere, Assert.Single(untouched.Workspaces).Id);

            // With the store readable again, "Read again" shows what it holds. This workspace is still not recorded in it.
            stage = "read-again";
            Click(Find<Button>(window, "PersonalMindReadAgain"));
            await PersonalSettledAsync(window);
            Assert.Equal(Empty + " " + WorkspaceNotRecorded, status.Text);
            Assert.Equal(Provenance(0, 0, 1, homeRoot), provenance.Text);
            var elsewhereRow = "elsewhere · " + Folder(Path.Combine(paths.Root, "elsewhere")) + " · last opened " + Shown("2026-12-01T08:00:00.0000000+00:00");
            Assert.Equal([WorkspacesHeading, elsewhereRow], Listed(memory));

            // An earlier revision of the same rule was kept before. Keeping the current one adds an instance, and the line
            // says the personal rule now has these words and keeps the earlier ones as history.
            stage = "instance-added";
            Assert.Equal(PersonalPromotion.Kept, await new HomeStore(homeRoot).PromoteAsync(
                new(owner.Workspace, "repository", RuleKey, "an-earlier-revision", "Earlier words.", earlier.AddDays(1)), ct));
            scope.SelectedItem = "Workspace";
            Settle();
            await KeepAsync();
            Assert.Equal((true, InstanceAdded), (line.IsEffectivelyVisible, line.Text));
            var grown = Assert.Single((await new HomeStore(homeRoot).ReadAsync(ct)).Items);
            Assert.Equal((OwnWords, 2), (grown.Words, grown.Instances.Count));
            scope.SelectedItem = "Personal";
            await PersonalSettledAsync(window);
            Assert.Equal(Provenance(1, 2, 2, homeRoot), provenance.Text);
            Assert.Equal(
            [
                RulesHeading, OwnWords,
                "From repository · rule · revision " + head.Id + " · promoted by you " + Shown(grown.PromotedAt),
                "From repository · rule · revision an-earlier-revision · promoted by you " + Shown("2026-12-02T08:00:00.0000000+00:00"),
                "Earlier words · Earlier words.", OverriddenHere,
                WorkspacesHeading, elsewhereRow, "repository · folder not reported · last opened not reported"
            ], Listed(memory));

            // The store stops answering while the owner removes: nothing is removed, and the line says so.
            stage = "remove-failed";
            await SetSchemaVersionAsync(homeRoot, 2, ct);
            Click(memory.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "RemovePersonalRule"));
            Click(Assert.Single(window.OwnedWindows, form => form.Name == "RemovePersonalRuleForm").GetLogicalDescendants().OfType<Button>()
                .Single(button => button.Name == "ConfirmRemovePersonalRule"));
            await PersonalSettledAsync(window);
            Assert.Equal((true, RemoveFailed), (notice.IsEffectivelyVisible, notice.Text));
            Assert.Equal(ReadFailed + " " + WorkspaceNotRecorded, status.Text);
            await SetSchemaVersionAsync(homeRoot, HomeStore.SchemaVersion, ct);
            Assert.Equal(grown.Id, Assert.Single((await new HomeStore(homeRoot).ReadAsync(ct)).Items).Id);

            // The home folder is deleted while the app runs. "Read again" says that it does not exist: no counts, no
            // list, and nothing is created by looking.
            stage = "folder-missing";
            await DeleteFolderAsync(homeRoot, ct);
            Click(Find<Button>(window, "PersonalMindReadAgain"));
            await PersonalSettledAsync(window);
            Assert.False(provenance.IsVisible);
            Assert.Equal(MissingFolder(homeRoot) + " " + WorkspaceNotRecorded, status.Text);
            Assert.Equal(FolderTip(homeRoot), ToolTip.GetTip(status));
            Assert.Empty(Listed(memory));
            foreach (var text in Texts(memory))
                Assert.DoesNotMatch("\\b0 (personal rules?|instances?|workspaces?)\\b", text);
            Assert.False(Directory.Exists(homeRoot));
            Click(Find<Button>(window, "MemoryLayoutGraph"));
            Assert.Equal(NoStoreGraph, Find<TextBlock>(window, "MemoryGraphEmpty").Text);
            Click(Find<Button>(window, "MemoryLayoutList"));

            // Keeping a rule creates the home store again, as that line says.
            stage = "keep-creates";
            scope.SelectedItem = "Workspace";
            Settle();
            await KeepAsync();
            Assert.Equal(Kept, line.Text);
            var created = await new HomeStore(homeRoot).ReadAsync(ct);
            Assert.True(created.Exists);
            Assert.Equal(OwnWords, Assert.Single(created.Items).Words);
            Assert.True(await owner.RefreshAsync(ct));

            async Task KeepAsync()
            {
                Click(Find<Button>(window!, "MemoryDecision0"));
                Assert.Equal(head.Id, controller.LedgerSelection);
                Click(keep);
                Click(Assert.Single(window!.OwnedWindows, form => form.Name == "KeepPersonalRuleForm").GetLogicalDescendants().OfType<Button>()
                    .Single(button => button.Name == "ConfirmKeepPersonalRule"));
                await PersonalSettledAsync(window);
            }
        }
        catch
        {
            output.WriteLine("Personal mind failure fixture failed at stage=" + stage);
            throw;
        }
        finally
        {
            if (window is not null) { window.Close(); await window.ConnectionShutdown; }
            if (owner is not null) await owner.DisposeAsync();
        }
    }

    /// <summary>Sets the schema version of a home store, as a store written by another version of the app would have it.
    /// The statement is test text.</summary>
    private static async Task SetSchemaVersionAsync(string root, long version, CancellationToken ct)
    {
        await using var process = await RelateProcess.StartAsync(new(ReplayBinary.Resolve(null), root), ct);
        await process.Driver.ExecutableQuery("MATCH (s:ConstellateSchema {id:'constellate-home'}) SET s.version=$version")
            .WithParameters(new { version }).ExecuteAsync(ct);
    }

    /// <summary>Deletes the temporary home folder. A file of the Relate process that just closed may be held for a moment.</summary>
    private static async Task DeleteFolderAsync(string folder, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            try { Directory.Delete(folder, true); return; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException && attempt < 40) { await Task.Delay(250, ct); }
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
