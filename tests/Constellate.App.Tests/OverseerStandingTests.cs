using System.Reflection;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The Overseer's standing permission per workspace and in general (7 December 2026), in a live selected workspace: the store,
/// the host, the bridge, the launcher, the file hooks and the window are the product's own. The Claude Code process is
/// <see cref="ControlledOwnedClaudeChild"/>: no model runs, and it writes and ticks PLAN.md only as a test tells it to.
/// </summary>
public sealed class OverseerStandingTests(ITestOutputHelper output)
{
    private const string Brief = "Build the importer and the exporter.";
    private const string Questions = "Are you done with the plan? Is the code simple, without repetition, one job per part (KISS, DRY, SRP)? " +
        "Where are the unit and integration tests?";
    private const string GiveWorkspace = "Let the Overseer keep sessions going in this workspace";
    private const string KeepGoing = "Keep going until every step is ticked";
    private const string Overseer = "OVERSEER · PLAN";
    private const string Ticked = "Every step in PLAN.md is ticked. The Overseer stopped; nothing more is sent to this session by itself.";
    private const string Unavailable = "The recorded plan's text is not available. The Overseer stopped; nothing more is sent to this session by itself.";
    private const string WrittenOutside =
        "The latest PLAN.md was written by a session Constellate did not start. The Overseer does not send it by itself; Send is yours.";
    private const string TwoAsked = "The Overseer sent 2 follow-ups and steps remain, so it stopped to ask you.";
    private const string StoppedHere = "You stopped the Overseer for this session. Your workspace permission still applies to the others.";
    private const string OutsideSession = "outside-session";
    private const string OutsidePlan = "outside-plan";

    private static string Plan(params bool[] ticked)
    {
        string[] words = ["Write the importer", "Write the exporter", "Add the tests"];
        return string.Concat(words.Take(ticked.Length).Select((step, index) => "- [" + (ticked[index] ? "x" : " ") + "] " + step + "\n"));
    }

    private static string Draft(params int[] open)
    {
        string[] words = ["Write the importer", "Write the exporter", "Add the tests"];
        var steps = open.Length == 1 ? "step " + open[0] : "steps " + string.Join(", ", open[..^1]) + " and " + open[^1];
        return "You stopped with " + steps + " open. " + Questions + " Next: step " + open[0] + ": " + words[open[0] - 1] + ".\n" +
            "Practices you received: none current.";
    }

    /// <summary>
    /// Given once on the Overseer card, the permission is recorded in the ledger, the header says so, and each later stop with
    /// steps open is answered with no click, until every step is ticked: that ends the run for the session. Each message is
    /// captioned as sent under the workspace permission, message n for this session. After an owner's message the session adds a step and stops with
    /// it open: nothing is sent by itself, and Send stays the owner's. Take back, beside the header line, records the revocation.
    /// </summary>
    [AvaloniaFact]
    public async Task GivenOnceTheOverseerSendsWithNoClickUntilEveryStepIsTickedWhichEndsItsRunAndTakeBackEndsIt()
    {
        const string Docs = "- [ ] Write the docs\n";
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, control =>
        {
            control.Writes(1, ("PLAN.md", Plan(false, false, false)));
            control.Writes(2, ("src/Importer.cs", "class Importer {}\n"), ("PLAN.md", Plan(true, false, false)));
            control.Writes(3, ("src/Exporter.cs", "class Exporter {}\n"), ("PLAN.md", Plan(true, true, false)));
            control.Writes(4, ("tests/RoundTripTests.cs", "class RoundTripTests {}\n"), ("PLAN.md", Plan(true, true, true)));
            // The owner's own message, the fifth turn: the session adds a step and leaves it open.
            control.Writes(5, ("PLAN.md", Plan(true, true, true) + Docs));
        });
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");

        // No permission yet: nothing under the header, the card offers it beside Send and Keep going, and nothing is sent.
        Assert.False(Row(work).IsVisible);
        Assert.Equal(new[] { Overseer, "The session stopped with plan steps open", Draft(1, 2, 3), "Send", KeepGoing },
            work.OverseerRows().Take(5));
        Assert.Contains(GiveWorkspace, work.OverseerRows());
        await work.QuietAsync();
        Assert.Empty(Sent(controller));

        // Given here, once: recorded in the ledger with its origin, and the most follow-ups the ledger records under one
        // permission, after which the Overseer asks (no limit on messages, 8 December; before, a cap of five).
        work.Press("OverseerPlanGiveWorkspace");
        await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is not null, "the permission was recorded");
        var grant = controller.Scene.OverseerWorkspaceGrant!;
        Assert.Equal((OverseerPermissionEvent.Here, (int?)OverseerPlanFollowUp.MaxCap, (string?)null), (grant.Origin, grant.Cap, grant.Previous));
        Assert.True(Row(work).IsVisible);
        Assert.Equal("Overseer · keeps sessions going in this workspace · given here ·", work.Named("OverseerStandingLine"));

        // Each stop with steps open is answered with no click: three messages, one permission for this session, under the grant.
        await work.TurnAsync(3, "the third message's turn ended");
        await work.UntilAsync(() => work.Named("OverseerWorkspaceNotice") == Ticked, "the plan was all ticked");
        var sent = Sent(controller);
        Assert.Equal(3, sent.Length);
        Assert.All(sent, command => Assert.Equal((grant.Source, true, 10), (command.OverseerPlan!.Grant, command.OverseerPlan.Standing, command.OverseerPlan.Cap)));
        Assert.Equal(new[] { 1, 2, 3 }, sent.Select(command => command.OverseerPlan!.Ordinal));
        Assert.Single(sent.Select(command => command.OverseerPlan!.Permission).Distinct());
        Assert.Equal(new[] { Draft(1, 2, 3), Draft(2, 3), Draft(3) }, sent.Select(command => command.Text));
        Assert.Equal(new[] { Brief }.Concat(sent.Select(command => command.Text!)), work.Messages());
        Assert.Equal("Keeps this session going under your workspace permission · 3 messages sent", work.Named("OverseerPlanWorkspace"));
        Assert.DoesNotContain(KeepGoing, work.OverseerRows());
        Assert.Contains("Overseer plan follow-up authorized · under your workspace permission, message 2 for this session · " +
            ReplayTime.Format(sent[1].At, seconds: true), work.Texts());
        await work.QuietAsync();
        Assert.Equal(3, Sent(controller).Length);

        // In the chat each one says who sent it, under which permission, and its place among the session's messages.
        controller.Select(session.Id, InspectorTab.Inspector);
        work.Calm();
        work.Press("OpenConversationSession");
        Assert.Equal(new[] { 1, 2, 3 }.Select(n => "Overseer · sent on your behalf · under your workspace permission · message " + n + " for this session"),
            work.Bubbles("RecordedFollowUpText").Select(bubble => bubble[0]));
        OverseerPlanTests.Capture(work.Window, "overseer-standing-chat-under-workspace-permission-1440x900.png");

        // Every step ticked ended the run: after the owner's message the session stops with a new step open, and nothing is
        // sent by itself within the cap. The draft is offered for Send, which the owner presses once.
        await work.SendAsync(session, "Add a step for the docs.");
        var docs = "You stopped with step 4 open. " + Questions + " Next: step 4: Write the docs.\nPractices you received: none current.";
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") == docs, "the new open step was offered to the owner");
        for (var pass = 0; pass < 3; pass++) await work.QuietAsync();
        Assert.Equal(3, Sent(controller).Length);
        Assert.Equal(Ticked, work.Named("OverseerWorkspaceNotice"));
        Assert.Contains("Send", work.OverseerRows());
        Assert.DoesNotContain(KeepGoing, work.OverseerRows());
        work.Press("OverseerPlanSend");
        var once = await work.TurnAsync(4, "the owner's Send turn ended");
        Assert.Equal((docs, false, 1, (string?)null), (once.Text, once.OverseerPlan!.Standing, once.OverseerPlan.Ordinal, once.OverseerPlan.Grant));
        for (var pass = 0; pass < 2; pass++) await work.QuietAsync();
        Assert.Equal(4, Sent(controller).Length);

        // Take back, beside the header line: the revocation is recorded and the line goes.
        work.Inspect(session);
        work.Press("OverseerStandingTakeBack");
        await work.UntilAsync(() => controller.Scene.LatestOverseerPermission is { Granted: false }, "the permission was taken back");
        Assert.Equal(grant.Source, controller.Scene.LatestOverseerPermission!.Previous);
        Assert.False(Row(work).IsVisible);
        Assert.Null(controller.Scene.OverseerWorkspaceGrant);
        Assert.Equal(new[] { true, false }, Permissions(controller).Select(fact => fact.Granted));

        // Read after the session's process has ended, as in the fresh-install take (8 December): the chat still speaks of your own
        // workspace. Before, it said "sent on the operator’s behalf · under the workspace permission" once no process ran.
        await work.EndAsync(session);
        controller.Select(session.Id, InspectorTab.Inspector);
        work.Calm();
        work.Press("OpenConversationSession");
        Assert.Equal(new[] { 1, 2, 3 }.Select(n => "Overseer · sent on your behalf · under your workspace permission · message " + n + " for this session")
                .Concat(["You", "Overseer · sent on your behalf"]),
            work.Bubbles("RecordedFollowUpText").Select(bubble => bubble[0]));
    }

    /// <summary>
    /// Given in Settings, here carrying two follow-ups before the Overseer asks (the window's own number, ten, is made smaller
    /// for the test). The first session gets two and then the Overseer stops and asks; the second's first message ends as a
    /// failed turn and the Overseer sends nothing more to it; the owner stops the Overseer for the third while its message works,
    /// and nothing more is sent to it, while the permission stays in force for the workspace and that session is offered Send and
    /// the per-session Keep going: the narrowest word wins.
    /// </summary>
    [AvaloniaFact]
    public async Task TheWorkspacePermissionAsksAfterItsFollowUpsAfterAFailedTurnAndForASessionYouStopped()
    {
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, control => control.Writes(1, ("PLAN.md", Plan(false, false, false))));
        work.Window.OverseerFollowUpsBeforeAsking = 2;
        var controller = work.Controller;
        var first = await work.StartSessionAsync(Brief);

        // Settings: the gear, "In this workspace", and the one act that gives it.
        work.Press("SettingsButton");
        Assert.Equal("Not given here. The Overseer sends only when you press Send or Keep going.", work.Named("SettingsOverseerWorkspaceState"));
        Assert.Equal(GiveWorkspace, ButtonText(work, "SettingsOverseerGive"));
        work.Press("SettingsOverseerGive");
        await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is not null, "the permission was recorded");
        var grant = controller.Scene.OverseerWorkspaceGrant!;
        Assert.Equal((OverseerPermissionEvent.Here, (int?)2), (grant.Origin, grant.Cap));
        Assert.Equal("In force · given here · no limit on messages · since " + ReplayTime.Format(grant.At, seconds: true),
            work.Named("SettingsOverseerWorkspaceState"));
        OverseerPlanTests.Capture(work.Window, "settings-panel-workspace-permission-in-force-1440x900.png");
        work.Press("CloseSettings");

        // Two messages to the first session, then the Overseer stops and asks.
        work.Inspect(first);
        await work.TurnAsync(2, "the second message's turn ended");
        await work.UntilAsync(() => work.Named("OverseerWorkspaceNotice") == TwoAsked, "the Overseer asked");
        Assert.Contains("Continue", work.OverseerRows());
        await work.QuietAsync();
        Assert.Equal(2, For(controller, first).Length);
        Assert.Equal(new[] { 1, 2 }, For(controller, first).Select(command => command.OverseerPlan!.Ordinal));

        // A failed turn: the second session's first message fails, and nothing more is sent to it.
        await work.EndAsync(first);
        work.Forget(ControlledOwnedClaudeChild.WritesFile(1));
        work.Control.Fail(2);
        var second = await work.StartSessionAsync("Carry on with the plan.");
        work.Inspect(second);
        await work.UntilAsync(() => work.Named("OverseerWorkspaceNotice") ==
            "The Overseer stopped after a failed or interrupted turn. Nothing more is sent to this session by itself.", "the failed turn ended it");
        var failed = Assert.Single(For(controller, second));
        Assert.Equal(new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.TurnFailed }, work.Facts(failed));
        Assert.Contains("Send", work.OverseerRows());
        await work.QuietAsync();
        await work.QuietAsync();
        Assert.Single(For(controller, second));

        // The narrowest word: the owner stops the Overseer for the third session while its message works.
        await work.EndAsync(second);
        work.Forget(ControlledOwnedClaudeChild.FailFile(2));
        work.Control.Hold(2);
        // Its first stop is answered at once, so the start does not wait for it to be ready for a follow-up.
        var third = await work.StartSessionAsync("Carry on with the plan, once more.", ready: false);
        work.Inspect(third);
        await work.UntilAsync(() => For(controller, third).Length == 1 && work.Messages().Length == 7, "the third session's message reached it");
        Assert.Equal("Keeps this session going under your workspace permission · 1 message sent", work.Named("OverseerPlanWorkspace"));
        work.Press("OverseerPlanStopSession");
        await work.UntilAsync(() => controller.Scene.OverseerStopped(third.Id, grant.Source), "the stop was recorded");
        Assert.Equal(StoppedHere, work.Named("OverseerWorkspaceStopped"));
        work.Release(2);
        await work.TurnAsync(4, "the held message's turn ended");
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") == Draft(1, 2, 3), "the stop was offered to the owner");
        Assert.Contains(KeepGoing, work.OverseerRows());
        await work.QuietAsync();
        await work.QuietAsync();
        Assert.Single(For(controller, third));
        Assert.Equal(grant.Source, controller.Scene.OverseerWorkspaceGrant?.Source);
        Assert.Equal(new[] { (OverseerPermissionEvent.Workspace, true), (OverseerPermissionEvent.Session, false) },
            Permissions(controller).Select(fact => (fact.Level, fact.Granted)));
    }

    /// <summary>
    /// One count per session (7 December): "Keep going" for a session, carrying two follow-ups here, sends two messages and then
    /// stops and asks. The workspace permission, given afterwards with the same number, counts those two for that session from
    /// the ledger's recorded messages: it does not give the session a fresh count, sends it nothing more by itself, and asks.
    /// (Continue, the owner's own new word, has its own count: OverseerPlanTests.)
    /// </summary>
    [AvaloniaFact]
    public async Task KeepGoingAndTheWorkspacePermissionCountTowardOneCountPerSession()
    {
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, control => control.Writes(1, ("PLAN.md", Plan(false, false, false))));
        work.Window.OverseerFollowUpsBeforeAsking = 2;
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");

        // Keep going for this session: two messages, then it stops and asks.
        work.Press("OverseerPlanKeepGoing");
        await work.TurnAsync(2, "the second Keep going message's turn ended");
        await work.UntilAsync(() => work.Named("OverseerPlanNotice") == TwoAsked, "Keep going stopped and asked");
        Assert.Equal(new[] { (1, (string?)null), (2, null) }, Sent(controller).Select(command => (command.OverseerPlan!.Ordinal, command.OverseerPlan.Grant)));

        // The workspace permission, with the same number: the two already sent count for this session, so nothing more is sent.
        work.Press("SettingsButton");
        work.Press("SettingsOverseerGive");
        await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is not null, "the permission was recorded");
        Assert.Equal(2, controller.Scene.OverseerWorkspaceGrant!.Cap);
        work.Press("CloseSettings");
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerWorkspaceNotice") == TwoAsked, "the one count was used");
        Assert.Equal("Keeps this session going under your workspace permission · 2 messages sent", work.Named("OverseerPlanWorkspace"));
        for (var pass = 0; pass < 3; pass++) await work.QuietAsync();
        Assert.Equal(2, Sent(controller).Length);
        Assert.Equal(2, work.Messages().Length - 1);
    }

    /// <summary>
    /// The caption tells the session's truth under one count per session (7 December): "Keep going", carrying one follow-up here,
    /// sends one message and asks; the workspace permission, given afterwards carrying two, sends the session one more, its
    /// second, and then asks. The chat captions that message "message 2 for this session", and the Inspector and the Timeline
    /// say the same; the ledger keeps its ordinal under the grant, 1, as recorded.
    /// </summary>
    [AvaloniaFact]
    public async Task AMessageUnderTheWorkspacePermissionIsCaptionedWithTheSessionsOwnCount()
    {
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, control => control.Writes(1, ("PLAN.md", Plan(false, false, false))));
        work.Window.OverseerFollowUpsBeforeAsking = 1;
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");

        // Keep going carrying one follow-up: one message, then it stops and asks.
        work.Press("OverseerPlanKeepGoing");
        await work.TurnAsync(1, "the Keep going message's turn ended");
        await work.UntilAsync(() => work.Named("OverseerPlanNotice") == "The Overseer sent 1 follow-up and steps remain, so it stopped to ask you.",
            "Keep going stopped and asked");

        // The workspace permission carrying two: one more message, the session's second, then the one count is used.
        work.Window.OverseerFollowUpsBeforeAsking = 2;
        work.Press("SettingsButton");
        work.Press("SettingsOverseerGive");
        await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is not null, "the permission was recorded");
        var grant = controller.Scene.OverseerWorkspaceGrant!;
        Assert.Equal(2, grant.Cap);
        work.Press("CloseSettings");
        work.Inspect(session);
        var underGrant = await work.TurnAsync(2, "the message under the workspace permission's turn ended");
        await work.UntilAsync(() => work.Named("OverseerWorkspaceNotice") == TwoAsked, "the one count was used");
        for (var pass = 0; pass < 2; pass++) await work.QuietAsync();

        // The ledger: the ordinals as recorded, each under its own permission.
        var sent = Sent(controller);
        Assert.Equal(new[] { (1, (string?)null, 1), (1, grant.Source, 2) },
            sent.Select(command => (command.OverseerPlan!.Ordinal, command.OverseerPlan.Grant, command.OverseerPlan.Cap)));
        Assert.Equal(sent[1].Id, underGrant.Id);

        // The Inspector and the Timeline: the session's count.
        work.Inspect(session);
        var texts = work.Texts();
        Assert.Contains("Overseer plan follow-up authorized · keep going, message 1 · " + ReplayTime.Format(sent[0].At, seconds: true), texts);
        Assert.Contains("Overseer plan follow-up authorized · under your workspace permission, message 2 for this session · " +
            ReplayTime.Format(sent[1].At, seconds: true), texts);
        Assert.Equal("Overseer plan follow-up authorized · under your workspace permission, message 2 for this session",
            TimelineProjection.Create(controller.Document, controller.Scene).Marks
                .Single(mark => mark.ObservationSource == sent[1].Source && !mark.IsCommandFact).Label);

        // The chat: "message 2 for this session", not "message 1": the session's count, never a count out of a limit.
        controller.Select(session.Id, InspectorTab.Inspector);
        work.Calm();
        work.Press("OpenConversationSession");
        Assert.Equal(new[] { "Overseer · sent on your behalf", "Overseer · sent on your behalf · under your workspace permission · message 2 for this session" },
            work.Bubbles("RecordedFollowUpText").Select(bubble => bubble[0]));
    }

    /// <summary>
    /// The narrowest word wins over "Keep going" too: the owner gives "Keep going" to a session, then the workspace permission,
    /// then revokes "Keep going". The revocation is recorded as the owner's stop for that session under the grant, so the
    /// workspace permission does not take the session over with no click; it stays in force for the others, and the owner keeps
    /// Send and Keep going there.
    /// </summary>
    [AvaloniaFact]
    public async Task RevokingKeepGoingUnderTheWorkspacePermissionStopsTheOverseerForThatSession()
    {
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, control =>
        {
            control.Writes(1, ("PLAN.md", Plan(false, false, false)));
            control.Hold(2);
        });
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");

        // Keep going for this session; its first message is held by the session.
        work.Press("OverseerPlanKeepGoing");
        await work.UntilAsync(() => Sent(controller).Length == 1 && work.Messages().Length == 2, "the first message reached the session");

        // The workspace permission, given in Settings while Keep going holds this session.
        work.Press("SettingsButton");
        work.Press("SettingsOverseerGive");
        // Recorded, and the window is ready for the owner's next change to the permission.
        await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is not null && Row(work).IsVisible &&
            work.Window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "OverseerStandingTakeBack").IsEnabled,
            "the permission was recorded");
        var grant = controller.Scene.OverseerWorkspaceGrant!;
        work.Press("CloseSettings");
        work.Inspect(session);
        Assert.Equal(KeepGoing + " · allowed · 1 message sent", work.Named("OverseerPlanStanding"));
        Assert.Null(work.Named("OverseerPlanWorkspace"));

        // Revoked: the window holds the stop at once, and the ledger records it as the owner's stop for this session.
        work.Press("OverseerPlanRevoke");
        Assert.Null(work.Named("OverseerPlanStanding"));
        Assert.Contains(StoppedHere, new[] { work.Named("OverseerWorkspaceNotice"), work.Named("OverseerWorkspaceStopped") });
        await work.UntilAsync(() => controller.Scene.OverseerStopped(session.Id, grant.Source), "the stop was recorded");
        Assert.Equal(StoppedHere, work.Named("OverseerWorkspaceStopped"));
        Assert.Equal(new[] { (OverseerPermissionEvent.Workspace, true, (string?)null), (OverseerPermissionEvent.Session, false, session.Id) },
            Permissions(controller).Select(fact => (fact.Level, fact.Granted, fact.Session)));

        // The held turn ends with every step open: nothing is sent by itself, and the stop is offered to the owner.
        work.Release(2);
        await work.TurnAsync(1, "the held message's turn ended");
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") == Draft(1, 2, 3), "the stop was offered to the owner");
        for (var pass = 0; pass < 3; pass++) await work.QuietAsync();
        Assert.Single(Sent(controller));
        Assert.Equal(grant.Source, controller.Scene.OverseerWorkspaceGrant?.Source);
        Assert.Contains("Send", work.OverseerRows());
        Assert.Contains(KeepGoing, work.OverseerRows());
    }

    /// <summary>
    /// No cap of five (the final take of 8 December: the Overseer spent its fifth message and stopped with step 5 open, and the
    /// session sat idle). A seven-step plan, one step ticked in each turn: under the workspace permission the Overseer sends seven
    /// follow-ups by itself, one permission and one count for the session, and stops only when every step is ticked. The session
    /// was told at its launch to tick each step as it finishes it; the follow-up keeps its fixed words.
    /// </summary>
    [AvaloniaFact]
    public async Task TheOverseerSendsMoreThanFiveFollowUpsWhileStepsGetTickedAndStopsWhenEveryStepIsTicked()
    {
        const int Steps = 7;
        static string Seven(int ticked) => string.Concat(Enumerable.Range(1, Steps).Select(step =>
            "- [" + (step <= ticked ? "x" : " ") + "] Build part " + step + "\n"));
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, control =>
        {
            control.Writes(1, ("PLAN.md", Seven(0)));
            for (var turn = 2; turn <= Steps + 1; turn++)
                control.Writes(turn, ("src/Part" + (turn - 1) + ".cs", "class Part" + (turn - 1) + " {}\n"), ("PLAN.md", Seven(turn - 1)));
        });
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");
        // The session's standing text asks it to tick each step as it finishes it.
        var launch = work.Journal("launch").Single().GetProperty("args").EnumerateArray().Select(arg => arg.GetString()!).ToArray();
        Assert.Contains("When PLAN.md lists steps as \"- [ ] step\" lines, tick each step (\"- [x]\") in PLAN.md as soon as you finish it, " +
            "before you go on to the next.", launch[Array.IndexOf(launch, "--append-system-prompt") + 1], StringComparison.Ordinal);

        work.Press("OverseerPlanGiveWorkspace");
        await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is not null, "the permission was recorded");
        var grant = controller.Scene.OverseerWorkspaceGrant!;
        await work.TurnAsync(Steps, "the seventh message's turn ended");
        await work.UntilAsync(() => work.Named("OverseerWorkspaceNotice") == Ticked, "every step was ticked");
        for (var pass = 0; pass < 2; pass++) await work.QuietAsync();
        var sent = Sent(controller);
        Assert.Equal(Enumerable.Range(1, Steps), sent.Select(command => command.OverseerPlan!.Ordinal));
        Assert.All(sent, command => Assert.Equal((grant.Source, true), (command.OverseerPlan!.Grant, command.OverseerPlan.Standing)));
        Assert.Single(sent.Select(command => command.OverseerPlan!.Permission).Distinct());
        Assert.Equal(Enumerable.Range(1, Steps).Select(step => "Next: step " + step + ": Build part " + step + "."),
            sent.Select(command => command.Text!.Split('\n')[0][(command.Text!.IndexOf("Next: ", StringComparison.Ordinal))..]));
        Assert.Equal("Keeps this session going under your workspace permission · 7 messages sent", work.Named("OverseerPlanWorkspace"));
        Assert.False(Row(work, "OverseerAlertRow").IsVisible);
    }

    private static StackPanel Row(OverseerPlanTests.PlanWork work, string name) =>
        work.Window.GetLogicalDescendants().OfType<StackPanel>().Single(panel => panel.Name == name);

    /// <summary>
    /// A PLAN.md written by a session Constellate did not start, whose text no reader here can read: with the permission in
    /// force there is nothing to quote, so the run ends for the session Constellate started, and nothing is sent by itself to it
    /// or to the outside session.
    /// </summary>
    [AvaloniaFact]
    public async Task APlanWrittenBySessionConstellateDidNotStartIsNeverSentByItself()
    {
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, control => control.Writes(1, ("PLAN.md", Plan(false, false))));
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        await RecordOutsidePlanAsync(work);

        work.Press("SettingsButton");
        work.Press("SettingsOverseerGive");
        await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is not null, "the permission was recorded");
        work.Press("CloseSettings");
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerWorkspaceNotice") is not null, "the Overseer looked at the stop");
        Assert.Equal(Unavailable, work.Named("OverseerWorkspaceNotice"));
        for (var pass = 0; pass < 3; pass++) await work.QuietAsync();
        Assert.Empty(Sent(controller));
        Assert.DoesNotContain(controller.Scene.SessionCommands.Values, command => command.Session == OutsideSession);
        Assert.Equal(new[] { Brief }, work.Messages());
    }

    /// <summary>
    /// The outside branch itself: the latest PLAN.md, written by a session Constellate did not start, can be read, so the
    /// Overseer has a draft with a step open. With the permission in force it still sends nothing by itself and says why, and
    /// Send stays the owner's. No reader in the app reads a file such a session wrote, so the test hands the window those bytes.
    /// </summary>
    [AvaloniaFact]
    public async Task AReadablePlanWrittenBySessionConstellateDidNotStartGetsSendOnlyUnderTheWorkspacePermission()
    {
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, control => control.Writes(1, ("PLAN.md", Plan(false, false))));
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        await RecordOutsidePlanAsync(work);

        // The window tries the outside version and cannot read it; then it is handed what the outside session wrote.
        work.Inspect(session);
        await work.UntilAsync(() => PlanBytes(work.Window).ContainsKey(OutsidePlan) && work.Named("PlanUnavailable") is not null,
            "the window tried the outside version");
        Assert.Equal("The recorded plan's text: not reported.", work.Named("PlanUnavailable"));
        PlanBytes(work.Window)[OutsidePlan] = Encoding.UTF8.GetBytes(Plan(true, false));

        work.Press("SettingsButton");
        work.Press("SettingsOverseerGive");
        await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is not null, "the permission was recorded");
        work.Press("CloseSettings");
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerWorkspaceNotice") is not null, "the Overseer looked at the stop");
        Assert.Equal(WrittenOutside, work.Named("OverseerWorkspaceNotice"));
        Assert.Equal("The latest PLAN.md was written by a session Constellate did not start. Read its step before you send it.",
            work.Named("OverseerPlanOutside"));
        Assert.Equal(Draft(2), work.Named("OverseerPlanDraft"));
        Assert.Contains("Send", work.OverseerRows());
        Assert.DoesNotContain(KeepGoing, work.OverseerRows());
        for (var pass = 0; pass < 3; pass++) await work.QuietAsync();
        Assert.Empty(Sent(controller));
        Assert.DoesNotContain(controller.Scene.SessionCommands.Values, command => command.Session == OutsideSession);
        Assert.Equal(new[] { Brief }, work.Messages());
        Assert.Equal(WrittenOutside, work.Named("OverseerWorkspaceNotice"));
    }

    /// <summary>A session started outside Constellate, as a hook recorder reports one, writes the latest PLAN.md.</summary>
    private static async Task RecordOutsidePlanAsync(OverseerPlanTests.PlanWork work)
    {
        var ct = TestContext.Current.CancellationToken;
        var store = work.Owner.Ledger.Store;
        var started = await store.RecordAsync(Outside(work, SceneKind.SessionStarted, "outside:start", new { role = "Coding" }),
            new(work.Owner.Workspace, OutsideSession, HarnessId.ClaudeCode, "outside-observer", Observed.Observed, EventCapabilities.Lifecycle), ct);
        var written = await store.RecordAsync(Outside(work, SceneKind.FileWritten, "outside:plan",
                new { Artifact = new { id = OutsidePlan, path = OverseerPlanFollowUp.PlanPath, digest = "sha256:" + new string('d', 64) } }),
            new(work.Owner.Workspace, OutsideSession, HarnessId.ClaudeCode, "outside-observer", Observed.Observed, EventCapabilities.Files), ct);
        Assert.Equal((ProjectionDisposition.Applied, ProjectionDisposition.Applied), (started.Metadata.Projection, written.Metadata.Projection));
        await work.UntilAsync(() => WorkPlan.Versions(work.Controller.Scene)[^1].Session == OutsideSession, "the outside plan was recorded");
    }

    /// <summary>The window's recorded plan bytes, by version. The app has no reader for a file an outside session wrote.</summary>
    private static Dictionary<string, byte[]?> PlanBytes(MainWindow window) => (Dictionary<string, byte[]?>)typeof(MainWindow)
        .GetField("_planBytes", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;

    /// <summary>
    /// "For every workspace": with the general setting on, opening a workspace with no permission of its own records one grant
    /// "from your general settings", once, with no limit on messages. Taken back in that workspace, it is never recorded there
    /// again, though the general setting stays on: a reopened window records nothing.
    /// </summary>
    [AvaloniaFact]
    public async Task TheGeneralSettingIsRecordedOnceWhenAWorkspaceOpensAndNotAgainAfterItIsTakenBack()
    {
        var settings = new AppSettings(null, _ => null);
        settings.Set(SettingsCatalog.OverseerEveryWorkspace, "on");
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, _ => { }, settings);
        var ct = TestContext.Current.CancellationToken;
        await work.UntilAsync(() => work.Controller.Scene.OverseerWorkspaceGrant is not null, "the general setting was applied");
        var grant = work.Controller.Scene.OverseerWorkspaceGrant!;
        Assert.Equal((OverseerPermissionEvent.General, (int?)OverseerPlanFollowUp.MaxCap, (string?)null), (grant.Origin, grant.Cap, grant.Previous));
        Assert.Equal("Overseer · keeps sessions going in this workspace · from your general settings ·", work.Named("OverseerStandingLine"));
        await work.QuietAsync();
        await work.QuietAsync();
        Assert.Single(Permissions(work.Controller));
        Assert.Equal(OverseerPermissionStatus.Unchanged, await work.Owner.ApplyGeneralOverseerPermissionAsync(4, ct));
        OverseerPlanTests.Capture(work.Window, "overseer-standing-header-from-general-settings-1440x900.png");

        // Taken back in Settings, in this workspace alone.
        work.Press("SettingsButton");
        Assert.StartsWith("In force · from your general settings · no limit on messages · since ", work.Named("SettingsOverseerWorkspaceState"));
        work.Press("SettingsOverseerTakeBack");
        await work.UntilAsync(() => work.Controller.Scene.LatestOverseerPermission is { Granted: false }, "the permission was taken back");
        Assert.Equal("Taken back here at " + ReplayTime.Format(work.Controller.Scene.LatestOverseerPermission!.At, seconds: true) +
            ". Your general setting is not applied here again.", work.Named("SettingsOverseerWorkspaceState"));
        Assert.False(Row(work).IsVisible);

        // Reopened with the general setting still on: nothing more is recorded here.
        Assert.True(settings.IsOn(SettingsCatalog.OverseerEveryWorkspace));
        await work.ReopenAsync(settings);
        for (var pass = 0; pass < 3; pass++) await work.QuietAsync();
        Assert.Equal(new[] { (OverseerPermissionEvent.General, true), ((string?)null, false) },
            Permissions(work.Controller).Select(fact => (fact.Origin, fact.Granted)));
        Assert.Null(work.Controller.Scene.OverseerWorkspaceGrant);
        Assert.False(Row(work).IsVisible);
        Assert.Equal(OverseerPermissionStatus.Unchanged, await work.Owner.ApplyGeneralOverseerPermissionAsync(4, ct));
    }

    /// <summary>
    /// A grant recorded before 8 December carries five follow-ups, and keeps them: the header and Settings say it asks after
    /// every five, not the window's ten. Settings offers Give it again, the owner's own act, which records today's permission in
    /// its place (its previous is the old grant); then nothing more is offered, and every text says ten.
    /// </summary>
    [AvaloniaFact]
    public async Task AGrantRecordedWithFiveSaysFiveAndGiveItAgainRecordsTodaysPermissionInItsPlace()
    {
        await using var work = await OverseerPlanTests.PlanWork.OpenAsync(output, _ => { });
        var controller = work.Controller;
        var ct = TestContext.Current.CancellationToken;
        Assert.Equal(OverseerPlanFollowUp.MaxCap, work.Window.OverseerFollowUpsBeforeAsking);

        // As a build before 8 December recorded it: given here with five.
        Assert.Equal(OverseerPermissionStatus.Saved, await work.Owner.GiveOverseerPermissionAsync(OverseerPermissionEvent.DefaultCap, ct));
        await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is not null && Row(work).IsVisible, "the old grant was shown");
        var old = controller.Scene.OverseerWorkspaceGrant!;
        Assert.Equal(5, old.Cap);
        const string AsksAtFive = "It stops and asks you, with Continue or Take over, when 3 follow-ups in a row bring no new tick in PLAN.md, " +
            "and after every 5 follow-ups.";
        Assert.Contains(AsksAtFive, Assert.IsType<string>(ToolTip.GetTip(Row(work))), StringComparison.Ordinal);

        work.Press("SettingsButton");
        Assert.Equal("This permission was given to ask you after every 5 follow-ups. Give it again to be asked after every 10.",
            work.Named("SettingsOverseerOlder"));
        Assert.Contains(work.Texts(), text => text?.Contains(AsksAtFive, StringComparison.Ordinal) == true);
        Assert.DoesNotContain(work.Texts(), text => text?.Contains("after every 10 follow-ups.", StringComparison.Ordinal) == true);
        Assert.Equal("Give it again", ButtonText(work, "SettingsOverseerGiveAgain"));

        work.Press("SettingsOverseerGiveAgain");
        await work.UntilAsync(() => controller.Scene.OverseerWorkspaceGrant is { } now && now.Source != old.Source &&
            work.Named("SettingsOverseerOlder") is null, "the permission was given again");
        var renewed = controller.Scene.OverseerWorkspaceGrant!;
        Assert.Equal((OverseerPermissionEvent.Here, (int?)OverseerPlanFollowUp.MaxCap, (string?)old.Source), (renewed.Origin, renewed.Cap, renewed.Previous));
        Assert.Equal(new[] { (true, (int?)5), (true, (int?)10) }, Permissions(controller).Select(fact => (fact.Granted, fact.Cap)));
        Assert.DoesNotContain(work.Window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "SettingsOverseerGiveAgain");
        Assert.Contains(work.Texts(), text => text?.Contains("after every 10 follow-ups.", StringComparison.Ordinal) == true);
        Assert.DoesNotContain(work.Texts(), text => text?.Contains(AsksAtFive, StringComparison.Ordinal) == true);
        Assert.Contains("and after every 10 follow-ups.", Assert.IsType<string>(ToolTip.GetTip(Row(work))), StringComparison.Ordinal);
    }

    private static StackPanel Row(OverseerPlanTests.PlanWork work) =>
        work.Window.GetLogicalDescendants().OfType<StackPanel>().Single(panel => panel.Name == "OverseerStandingRow");

    private static string? ButtonText(OverseerPlanTests.PlanWork work, string name) =>
        work.Window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == name).Content as string;

    private static SessionCommandRequest[] Sent(ReplayController controller) =>
        controller.Scene.SessionCommands.Values.Where(command => command.OverseerPlan is not null).ToArray();

    private static SessionCommandRequest[] For(ReplayController controller, SessionNode session) =>
        Sent(controller).Where(command => command.Session == session.Id).ToArray();

    private static OverseerPermissionFact[] Permissions(ReplayController controller) => controller.Scene.OverseerPermissions.ToArray();

    private static SceneEvent Outside(OverseerPlanTests.PlanWork work, SceneKind kind, string source, object payload) =>
        new(0, source, DateTimeOffset.UtcNow, work.Owner.Workspace, OutsideSession, HarnessId.ClaudeCode, kind, Observed.Observed,
            JsonSerializer.SerializeToElement(payload));
}
