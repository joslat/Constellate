using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// Start session… beside the Overseer (8 December, the independent check of the rehearsal fixes). While Keep going runs, a new turn
/// follows each one at once, so Start session… is never offered: the line beside it says that revoking Keep going frees it. And
/// when your Start comes before the Overseer's next message, the Overseer's notice says the session's Claude Code was stopped so
/// that another session could start, not that its message "could not be sent". The Claude Code process is
/// <see cref="ControlledOwnedClaudeChild"/>: no model runs.
/// </summary>
public sealed class OverseerStartSessionTests(ITestOutputHelper output)
{
    private const string Brief = "Build the importer and the exporter.";
    private const string Plan = "- [ ] Write the importer\n- [ ] Write the exporter\n- [ ] Add the unit tests\n";
    private const string KeepGoingRuns = "Coding 1 is working, and Keep going sends it the next message when this turn ends. " +
        "Revoke Keep going on the Overseer’s card, and you can start another session then.";
    private const string Working = "Coding 1 is working; you can start another session when its turn ends.";

    [AvaloniaFact]
    public async Task WhileKeepGoingRunsTheLineSaysRevokingFreesStartAndAStartThatComesFirstIsWhyKeepGoingStopped()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, control =>
        {
            // The session writes a plan in its first turn and never ticks a step; the Overseer's first message is held.
            control.Writes(1, ("PLAN.md", Plan));
            control.Hold(2);
        });
        var session = await work.StartSessionAsync(Brief);
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");

        // Keep going: its message's turn runs, and the next follows when it ends. The line says what frees Start session….
        work.Press("OverseerPlanKeepGoing");
        await work.UntilAsync(() => work.Messages().Length == 2 && work.Owner.BriefStart.Wait == OwnedStartWait.Turn,
            "the Overseer's message reached the session");
        Assert.Equal(KeepGoingRuns, work.Named("OwnedSessionStatus"));
        var start = Find<Button>(work.Window, "StartOwnedSession");
        Assert.False(start.IsEffectivelyEnabled);
        Assert.Equal(KeepGoingRuns, ToolTip.GetTip(start));

        // Revoked: the turn still runs, and the line says only that.
        work.Press("OverseerPlanRevoke");
        Assert.Equal(Working, work.Named("OwnedSessionStatus"));
        work.Release(2);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null && work.Owner.BriefStart.State == OwnedStartState.EndsIdle,
            "the session stopped again with steps open");
        Assert.True(Find<Button>(work.Window, "StartOwnedSession").IsEffectivelyEnabled);
        Assert.Equal(2, work.Messages().Length);

        // Keep going is given again, and your Start comes before its message is sent: the idle process is stopped for the new session.
        work.Forget(ControlledOwnedClaudeChild.WritesFile(1));
        var request = work.Owner.CaptureBrief("Review the rules this plan relies on.", ClaudeBriefModel.Sonnet, ruleReadOnly: true);
        Find<Button>(work.Window, "OverseerPlanKeepGoing").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var started = work.Owner.StartBriefAsync(request, ct);
        Assert.True(work.Owner.StoppedForAnother(session.Id));
        work.Calm();
        await work.UntilAsync(() => work.Controller.Scene.Sessions.Count == 2 && work.Messages().Length == 3, "the new session took its brief");
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerPlanNotice") is not null, "the Overseer's notice was shown");
        Assert.Equal("Keep going stopped: this session’s Claude Code was stopped so that another session could start.",
            work.Named("OverseerPlanNotice"));
        // The Overseer sent nothing more: the first session took its brief and one message, the new session its own brief.
        await work.QuietAsync();
        Assert.Equal(new[] { Brief, "Review the rules this plan relies on." }, work.Messages().Where((_, index) => index != 1));
        Assert.Single(work.Controller.Scene.SessionCommands.Values, command => command.OverseerPlan is not null);
        Assert.Equal(new OwnedProcessEnd(OwnedProcessEndKind.StoppedForAnother), work.Owner.ProcessEnd(session.Id));
        Assert.False(started.IsFaulted);
    }

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);
}
