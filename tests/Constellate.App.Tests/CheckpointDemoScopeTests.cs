using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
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

        // No brief of its own yet: the demo can still be started here. Its story is not recorded, so its story buttons
        // ("1 Proposal waits", ...) have no moment to go to and do not show; the clock slider takes their room (7 December).
        controller.SetView(ReplayView.Workspace);
        controller.Select(null, InspectorTab.Inspector);
        Settle();
        Assert.Contains(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "StartTaskButton");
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

    private static void AssertNoDemo(Window window, string where)
    {
        var labels = Labels(window);
        Assert.False(labels.Contains("CHECKPOINT TASK"), "CHECKPOINT TASK is shown: " + where);
        Assert.False(labels.Any(label => label.Contains("Generate the importer and control files", StringComparison.Ordinal) ||
            label.Contains("summary-format", StringComparison.Ordinal) || label.Contains("Control ·", StringComparison.Ordinal)),
            "A checkpoint demo line is shown: " + where);
        Assert.False(window.GetLogicalDescendants().OfType<Button>().Any(button => DemoButtons.Contains(button.Name) && button.IsEffectivelyVisible),
            "A checkpoint demo button is shown: " + where);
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
