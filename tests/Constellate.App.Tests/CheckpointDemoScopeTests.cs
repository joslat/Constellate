using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The checkpoint demo's lines belong to the checkpoint demo (6 December rehearsal). In a live selected workspace where the
/// owner writes task briefs of their own and the demo never ran, the Inspector shows no "CHECKPOINT TASK" and no "Start
/// checkpoint task", and neither the Workspace nor a rule shows the Control line. Before any brief of its own the demo can
/// still be started there, as on a fresh workspace. The store, the host, the window and the launcher are the product's own;
/// Claude Code is <see cref="ControlledOwnedClaudeChild"/>, so no model runs. Where the demo applies it is unchanged:
/// LiveWorkflowTests, WindowTests and RecordedReplayTests.
/// </summary>
public sealed class CheckpointDemoScopeTests(ITestOutputHelper output)
{
    private static readonly string[] DemoButtons = ["StartTaskButton", "StoryStartCheckpointTask", "InspectComparison",
        "WaitingMoment", "ImpactMoment", "PassingMoment"];

    [AvaloniaFact]
    public async Task AWorkspaceWithItsOwnBriefsAndNoCheckpointHistoryShowsNoneOfTheDemosLines()
    {
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, _ => { });
        var (window, controller) = (work.Window, work.Controller);

        // No brief of its own yet: the workspace is fresh, and its first screen offers the demo as a choice, the card a new
        // workspace starts it from. The demo is neither configured nor recorded here, so none of its other lines shows: not the
        // Inspector's CHECKPOINT TASK, not the Control line (7 December). Its story buttons ("1 Proposal waits", ...) have no
        // moment to go to and do not show either; the clock slider takes their room.
        window.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Name == "ReducedMotion").IsChecked = true;
        controller.SetView(ReplayView.Workspace);
        controller.Select(null, InspectorTab.Inspector);
        Settle();
        AssertNoDemo(window, "before any brief", offer: true);
        WalkthroughFixesTests.AssertMoments(window, shown: false, named: true);

        var session = await work.StartSessionAsync("Build the importer and the exporter.");
        Assert.NotEmpty(controller.Scene.TaskBriefs);
        controller.SetView(ReplayView.Timeline);
        Settle();
        WalkthroughFixesTests.AssertMoments(window, shown: false, named: true);
        foreach (var view in new[] { ReplayView.Workspace, ReplayView.Memory, ReplayView.Timeline })
        {
            controller.SetView(view);
            controller.Select(null, InspectorTab.Inspector);
            Settle();
            AssertNoDemo(window, view.ToString());
        }
        // The Workspace's activity graph, whose footer carries the Control line where the demo applies.
        controller.SetView(ReplayView.Workspace);
        var activity = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "WorkspaceActivity");
        activity.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        controller.Select(null, InspectorTab.Inspector);
        Settle();
        Assert.True(window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == "WorkspaceFooterNote").IsEffectivelyVisible);
        AssertNoDemo(window, "Workspace activity");
        OverseerPlanTests.Capture(window, "checkpoint-demo-scope-own-briefs-workspace-activity-1440x900.png");

        // The workspace's own rule: its details end without the demo's Control section.
        var rule = controller.Scene.Heads["rule"];
        controller.SetView(ReplayView.Memory);
        controller.Select(rule, InspectorTab.Inspector);
        Settle();
        Assert.Contains("RECEIVED AN EARLIER REVISION · 0", Labels(window));
        Assert.DoesNotContain(Labels(window), label => label.StartsWith("CONTROL", StringComparison.Ordinal));
        AssertNoDemo(window, "rule");

        // The session the owner started, in the Workspace and in the Timeline.
        foreach (var view in new[] { ReplayView.Workspace, ReplayView.Timeline })
        {
            controller.SetView(view);
            controller.Select(session.Id, InspectorTab.Inspector);
            Settle();
            AssertNoDemo(window, "session in " + view);
        }
    }

    /// <summary>
    /// Finding 9 of 7 December: a fresh workspace that is not the checkpoint demo opened as "Recorded workspace", with "Resume
    /// the checkpoint import safely · current configured task", the CHECKPOINT TASK card and the Control line. The copies of the
    /// owner's personal memory that every opened workspace receives made it look used. It now looks new: its folder's name,
    /// "No sessions yet · Start a session to begin.", and the checkpoint demo only as the first screen's offer, which a judge's
    /// new workspace starts from (docs/setup-windows.md). The demo itself is unchanged: LiveWorkflowTests, DesktopWorkspacesTests.
    /// </summary>
    [AvaloniaFact]
    public async Task AFreshWorkspaceWithOnlyPersonalCopiesLooksNewAndShowsNoneOfTheDemosLines()
    {
        var ct = TestContext.Current.CancellationToken;
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var home = Path.Combine(paths.Root, "profile", ".constellate", "home");
        // A practice kept as personal last night in another workspace: each workspace opened since receives a copy.
        Assert.Equal(PersonalPromotion.Kept, await new HomeStore(home).PromoteAsync(new("live:" + Guid.NewGuid().ToString("N"), "elsewhere",
            "practice-unit-tests", "revision-1", "Unit tests for each part.", DateTimeOffset.UtcNow.AddDays(-1)), ct));
        var checkout = Path.Combine(paths.Root, "cook-book");
        await SelectedWorkspaceTests.InitializeAsync(checkout);
        var options = paths.Options with
        {
            WorkspacePath = checkout, Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath, HomeRoot = home
        };
        await using var owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action),
            inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), ct);
        await owner.PersonalOverlaySync.WaitAsync(TimeSpan.FromSeconds(90), ct);
        Assert.Equal(new PersonalOverlayResult(1, 0, false), owner.PersonalOverlayLast);
        Assert.True(await owner.RefreshAsync(ct));
        var controller = owner.Controller;
        // The ledger holds the personal copy and nothing else.
        Assert.NotEmpty(controller.Document.Events);
        Assert.All(controller.Document.Events, item => Assert.Equal(SceneKind.PersonalItemOverlaid, item.Kind));
        var window = App.CreateLiveWindow(owner);
        window.Show();
        Settle();
        try
        {
            Named<CheckBox>(window, "ReducedMotion").IsChecked = true;
            Settle();
            // The first screen: the folder's name, a neutral line, and the start of a session of its own.
            Assert.Equal("cook-book", Named<TextBlock>(window, "ViewHeading").Text);
            Assert.Equal("Constellate  \u203a  cook-book", Named<TextBlock>(window, "ScopeBreadcrumb").Text);
            Assert.Equal(MainWindow.FreshSubtitle, Named<TextBlock>(window, "ViewSubtitle").Text);
            Assert.True(Named<Button>(window, "StartOwnedSession").IsEffectivelyVisible);
            AssertNoDemo(window, "fresh workspace", offer: true);
            // The demo stays one click away, as the card a new workspace starts it from.
            var story = Named<ScrollViewer>(window, "WorkspaceStory").GetLogicalDescendants().ToArray();
            Assert.Contains(story.OfType<TextBlock>(), label => label.Text == "Checkpoint demo");
            Assert.Single(story.OfType<Button>(), button => button.Name == "StoryStartCheckpointTask" && button.IsEffectivelyVisible);
            OverseerPlanTests.Capture(window, "checkpoint-demo-scope-fresh-workspace-with-personal-copies-1440x900.png");

            // The other views and the Inspector: the folder's name in the breadcrumb, none of the demo's lines.
            foreach (var view in new[] { ReplayView.Timeline, ReplayView.Memory, ReplayView.Workspace })
            {
                controller.SetView(view);
                controller.Select(null, InspectorTab.Inspector);
                Settle();
                Assert.Equal("Constellate  \u203a  cook-book", Named<TextBlock>(window, "ScopeBreadcrumb").Text);
                AssertNoDemo(window, view.ToString(), offer: view == ReplayView.Workspace);
            }
            // The graph instead of the first card: still its own name, and still no Control line.
            Named<Button>(window, "FullDetail").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Settle();
            Assert.Equal("cook-book", Named<TextBlock>(window, "ViewHeading").Text);
            AssertNoDemo(window, "Full detail", offer: false);
        }
        finally { window.Close(); Dispatcher.UIThread.RunJobs(); await window.ConnectionShutdown; }
    }

    private static T Named<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(control => control.Name == name);

    private static void AssertNoDemo(Window window, string where, bool offer)
    {
        var labels = Labels(window);
        Assert.False(labels.Any(label => label is "Recorded workspace" or "Importer recovery" ||
            label.Contains("current configured task", StringComparison.Ordinal) || label.Contains("resume-import", StringComparison.Ordinal) ||
            label.Contains("Explain Control", StringComparison.Ordinal)), "A checkpoint demo title or subtitle is shown: " + where);
        if (offer) Assert.Contains(labels, label => label == "Checkpoint demo");
        AssertNoDemo(window, where, except: offer ? "StoryStartCheckpointTask" : null);
    }

    private static void AssertNoDemo(Window window, string where, string? except = null)
    {
        var labels = Labels(window);
        Assert.False(labels.Contains("CHECKPOINT TASK"), "CHECKPOINT TASK is shown: " + where);
        Assert.False(labels.Any(label => label.Contains("Generate the importer and control files", StringComparison.Ordinal) ||
            label.Contains("summary-format", StringComparison.Ordinal) || label.Contains("Control ·", StringComparison.Ordinal)),
            "A checkpoint demo line is shown: " + where);
        var shown = window.GetLogicalDescendants().OfType<Button>().Where(button => DemoButtons.Contains(button.Name) && button.Name != except &&
            button.IsEffectivelyVisible).Select(button => button.Name).ToArray();
        Assert.True(shown.Length == 0, "A checkpoint demo button is shown: " + where + " (" + string.Join(", ", shown) + ")");
    }

    private static string[] Labels(Window window) => window.GetLogicalDescendants().OfType<TextBlock>()
        .Where(block => block.IsEffectivelyVisible).Select(block => block.Text).OfType<string>().ToArray();

    private static void Settle()
    {
        for (var pass = 0; pass < 3; pass++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }
}
