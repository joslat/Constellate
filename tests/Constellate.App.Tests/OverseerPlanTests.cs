using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// W3, the Overseer keeps the work moving on the plan, in a live selected workspace. The store, the host, the bridge, the
/// launcher, the file hooks and the window are the product's own. The Claude Code process is
/// <see cref="ControlledOwnedClaudeChild"/>: no model runs. It writes and ticks PLAN.md only as a test tells it to, so this
/// shows what the product does with a plan and a stop, not that a model would keep one.
/// </summary>
public sealed class OverseerPlanTests(ITestOutputHelper output)
{
    private const string PracticeKey = "testing.style";
    private const string Said = "I like DRY, KISS and SRP, with unit tests for each part and an integration test for the whole.";
    private const string Brief = "Build the importer and the exporter.";
    private const string AskForPlan = "Write the plan in PLAN.md as steps, then take the first step.";

    // The product's words, copied from its source. A wording change must fail a test here.
    private const string Questions = "Are you done with the plan? Is the code simple, without repetition, one job per part (KISS, DRY, SRP)? " +
        "Where are the unit and integration tests?";
    private const string OverseerAuthor = "Overseer · sent on your behalf";
    private const string Plan = "PLAN · PLAN.md";
    private const string Overseer = "OVERSEER · PLAN";
    private const string Stopped = "The session stopped with plan steps open";
    private const string Asks = "Overseer asks. It does not grade the code, approve a rule or tick a step.";
    private const string Done = "Keep going ended: every step in PLAN.md is ticked.";
    private const string KeepGoing = "Keep going until every step is ticked";
    private const string NoProgress = "The Overseer sent 3 follow-ups and no step was ticked, so it stopped.";

    /// <summary>
    /// The plan's lines. Three of them start with their own number, written as sessions write them ("1. ", "Step 3: ", "4) "):
    /// the plan shows each number once and the Overseer quotes the words without it (6 December rehearsal), so every
    /// expectation below reads as for unnumbered steps.
    /// </summary>
    private static string Steps(params bool[] ticked)
    {
        string[] words = ["1. Write the importer", "Write the exporter", "Step 3: Add the unit tests", "4) Add the integration test"];
        return string.Concat(words.Take(ticked.Length).Select((step, index) => "- [" + (ticked[index] ? "x" : " ") + "] " + step + "\n"));
    }

    [AvaloniaFact]
    public async Task ADraftFollowsAStopWithStepsOpenSendSendsItOnceAndKeepGoingRunsUntilEveryStepIsTicked()
    {
        await using var work = await PlanWork.OpenAsync(output, control =>
        {
            // The brief's turn: the person's practice, proposed in the chat. The owner approves it before the plan is written.
            control.Calls(1, new { name = "propose_revision", arguments = new { key = PracticeKey, text = Said, evidence = Array.Empty<object>(), kind = "practice" } });
            // Asked to plan, the session reads the practice, writes the plan, takes step 1 and ticks it.
            control.Calls(2, new { name = "read_decision", arguments = new { key = PracticeKey } });
            control.Writes(2, ("PLAN.md", Steps(false, false, false, false)), ("src/Importer.cs", "class Importer {}\n"),
                ("PLAN.md", Steps(true, false, false, false)));
            // Sent the Overseer's draft, it takes step 2. Then step 3 and step 4, under "Keep going".
            control.Writes(3, ("src/Exporter.cs", "class Exporter {}\n"), ("PLAN.md", Steps(true, true, false, false)));
            control.Writes(4, ("tests/ImporterTests.cs", "class ImporterTests {}\n"), ("PLAN.md", Steps(true, true, true, false)));
            control.Writes(5, ("tests/RoundTripTests.cs", "class RoundTripTests {}\n"), ("PLAN.md", Steps(true, true, true, true)));
        });
        var (window, controller) = (work.Window, work.Controller);
        var ct = TestContext.Current.CancellationToken;

        var session = await work.StartSessionAsync(Brief);
        // No plan was written: no plan and no Overseer.
        work.Inspect(session);
        Assert.DoesNotContain(Plan, work.Texts());
        Assert.DoesNotContain(Overseer, work.Texts());
        await work.ApproveAsync(PracticeKey, Said);

        await work.SendAsync(session, AskForPlan);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");
        var practice = controller.Scene.Rules[controller.Scene.Heads[PracticeKey]];
        Assert.Contains(controller.Scene.Deliveries, delivery => delivery.Session == session.Id && delivery.Revision == practice.Id);

        // The plan, from the latest recorded version: each step, its tick, who ticked it and when, and the files made before it.
        var versions = Versions(controller);
        Assert.Equal(2, versions.Length);
        var importer = Assert.Single(controller.Scene.Artifacts.Values, file => file.Path == "src/Importer.cs");
        Assert.Equal("Latest recorded version · written by Session · Coding 1 · " + At(controller, versions[1]), work.Named("PlanVersion"));
        Assert.Equal("[x] 1. Write the importer", work.Named("PlanStep1"));
        Assert.Equal("ticked in the version written by Session · Coding 1 at " + At(controller, versions[1]), work.Named("PlanTick1"));
        Assert.Equal("Files recorded before this tick: src/Importer.cs", work.Named("PlanFiles1"));
        Assert.Equal(new[] { "[ ] 2. Write the exporter", "[ ] 3. Add the unit tests", "[ ] 4. Add the integration test" },
            new[] { work.Named("PlanStep2"), work.Named("PlanStep3"), work.Named("PlanStep4") });
        Assert.Null(work.Named("PlanTick2"));
        // A tick is the session's claim: the plan never calls a step done or verified.
        Assert.DoesNotContain(work.PlanRows(), text => text is not null &&
            (text.Contains("done", StringComparison.OrdinalIgnoreCase) || text.Contains("verified", StringComparison.OrdinalIgnoreCase)));
        // The recorded role stays Coding; the screen numbers the session by the order of its recorded start.
        Assert.Equal(("Coding", "Coding 1"), (controller.Scene.Sessions[importer.Session].Role, controller.Scene.Sessions[importer.Session].Name));

        // The draft: the open steps, the next step's own words, and the practice this session received, word for word.
        var first = "You stopped with steps 2, 3 and 4 open. " + Questions + " Next: step 2: Write the exporter.\n" +
            "Practices you received:\n- Practice: " + Said;
        Assert.Equal(new[] { Overseer, Stopped, first, "Send", KeepGoing }, work.OverseerRows().Take(5));
        Assert.Contains(Asks, work.OverseerRows());
        Capture(window, "overseer-plan-stopped-timeline-and-plan-1440x900.png", reveal: "PlanStep1");
        // Shown, not sent.
        await work.QuietAsync();
        Assert.Empty(Commands(controller));
        Assert.Equal(new[] { Brief, AskForPlan }, work.Messages());

        // Send: this message, once, recorded as the Overseer's on the owner's behalf.
        work.Press("OverseerPlanSend");
        var sent = await work.TurnAsync(1, "the sent draft's turn ended");
        Assert.Equal(first, sent.Text);
        Assert.Equal((false, 1, versions[1].Id), (sent.OverseerPlan!.Standing, sent.OverseerPlan.Ordinal, sent.OverseerPlan.Plan));
        Assert.Equal(new[] { Brief, AskForPlan, first }, work.Messages());
        Assert.Equal(new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.TurnSucceeded }, work.Facts(sent));
        controller.Select(session.Id, InspectorTab.Inspector);
        work.Calm();
        Click(window, "OpenConversationSession");
        Assert.Equal(OverseerAuthor, Assert.Single(work.Bubbles("RecordedFollowUpText"), bubble => bubble[1] == first)[0]);
        work.Inspect(session);
        Assert.Contains("Overseer plan follow-up authorized once · " + ReplayTime.Format(sent.At, seconds: true), work.Texts());

        // The next stop: a new draft, and again nothing is sent without permission.
        var second = "You stopped with steps 3 and 4 open. " + Questions + " Next: step 3: Add the unit tests.\n" +
            "Practices you received:\n- Practice: " + Said;
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") == second, "the Overseer drafted the next follow-up");
        Assert.Equal("ticked in the version written by Session · Coding 1 at " + At(controller, Versions(controller)[2]), work.Named("PlanTick2"));
        Assert.Equal("Files recorded before this tick: src/Exporter.cs", work.Named("PlanFiles2"));
        await work.QuietAsync();
        Assert.Single(Commands(controller));

        // At a selected time the plan is shown as it was, and the Overseer offers nothing.
        controller.Seek(controller.Scene.Seq - 1);
        work.Calm();
        Assert.True(controller.IsReplay);
        Assert.Contains(Plan, work.Texts());
        Assert.DoesNotContain(Overseer, work.Texts());
        controller.ReturnToLive();
        work.Inspect(session);

        // Keep going: the draft goes now, and the next one after each stop, until every step is ticked.
        work.Press("OverseerPlanKeepGoing");
        await work.TurnAsync(3, "the second standing message's turn ended");
        await work.UntilAsync(() => work.Named("OverseerPlanNotice") == Done, "keep going ended");
        var commands = Commands(controller);
        Assert.Equal(3, commands.Length);
        var standing = commands.Skip(1).Select(command => command.OverseerPlan!).ToArray();
        Assert.All(standing, item => Assert.True(item.Standing));
        Assert.Equal(new[] { 1, 2 }, standing.Select(item => item.Ordinal));
        Assert.Equal(standing[0].Permission, standing[1].Permission);
        Assert.Equal(new[] { second, "You stopped with step 4 open. " + Questions + " Next: step 4: Add the integration test.\n" +
            "Practices you received:\n- Practice: " + Said }, commands.Skip(1).Select(command => command.Text));
        Assert.Equal(new[] { Brief, AskForPlan }.Concat(commands.Select(command => command.Text!)), work.Messages());
        Assert.All(Enumerable.Range(1, 4), step => Assert.StartsWith("[x] ", work.Named("PlanStep" + step)));
        Assert.Null(work.Named("OverseerPlanDraft"));
        Capture(window, "overseer-plan-done-timeline-and-plan-1440x900.png", reveal: "PlanStep1");
        await work.QuietAsync();
        Assert.Equal(3, Commands(controller).Length);

        // The store admits a drafted follow-up only from the latest recorded plan.
        var stale = new OverseerPlanFollowUp(Versions(controller)[^2].Id, [4], "Add the integration test",
            [new(PracticeKey, practice.Id, "practice", Said)], Guid.NewGuid(), false, 1);
        var refused = await Assert.ThrowsAsync<MindStoreException>(() =>
            work.Owner.DispatchOwnedCommandAsync(session, stale.Prompt, retry: false, ct, plan: stale));
        Assert.Equal(MindStoreError.Conflict, refused.Error);
        await work.QuietAsync();
        Assert.Equal(3, Commands(controller).Length);
    }

    /// <summary>
    /// Issue 2 (the rented Mac, 11 December 2026): the session ticks a step in a turn whose file recording stopped, so the tick
    /// never reaches the ledger. The Overseer must not draft from the older plan, nor say that no step was ticked.
    /// </summary>
    [AvaloniaFact]
    public async Task WhenFileRecordingStopsTheOverseerStopsAndSaysSoNeverThatNoStepWasTicked()
    {
        await using var work = await PlanWork.OpenAsync(output, control =>
        {
            control.Writes(1, ("PLAN.md", Steps(false, false, false)));
            control.FailHook(2);
            control.Writes(2, ("PLAN.md", Steps(true, false, false)));
            control.Hold(5);
        });
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");
        Assert.Null(work.Named("SessionCaptureStopped"));
        work.Press("OverseerPlanKeepGoing");
        await work.TurnAsync(1, "the first standing message's turn ended");
        await work.UntilAsync(() => work.Named("OverseerPlanNotice") is not null, "keep going stopped");
        Assert.Equal(MainWindow.CaptureStoppedText, work.Named("OverseerPlanNotice"));
        await work.QuietAsync();
        // One follow-up, then nothing more: the tick it asked for was made, but could not be seen.
        Assert.Single(Commands(controller));
        Assert.DoesNotContain(NoProgress, work.OverseerRows());
        // The header, the Inspector and the chat say that recording stopped, when and why; Continue is not offered, Take over is.
        var line = work.Named("CaptureStoppedLine");
        Assert.NotNull(line);
        Assert.StartsWith("File recording stopped for " + session.Name + " at ", line);
        Assert.EndsWith(": the file hook could not record a change. Files written after this are not in the ledger.", line);
        Assert.Equal(line, work.Named("SessionCaptureStopped"));
        Assert.Equal(session.Name + ": " + MainWindow.CaptureStoppedText, work.Named("OverseerAlertLine"));
        Assert.False(Find<Button>(work.Window, "OverseerAlertContinue").IsVisible);
        Assert.True(Find<Button>(work.Window, "OverseerAlertTakeOver").IsVisible);
        Assert.Equal(new[] { "Send", "Take over" }, work.OverseerRows().SkipWhile(row => row != "Send").Take(2));
        Assert.NotNull(work.Named("OverseerPlanCaptureStopped"));
        // The plan the session wrote in the failed turn is not in the ledger: only the first one is.
        Assert.Single(Versions(controller));

        // The ledger keeps the stop (11 December): one event of the session, why in fixed words, marked in the session's lane on the
        // Timeline. The Inspector says it once, as the running process's stop.
        await work.UntilAsync(() => controller.Scene.CaptureStops.Count == 1, "the stop was recorded");
        var recorded = Assert.Single(controller.Scene.CaptureStops);
        Assert.Equal((session.Id, "validate", false), (recorded.Session, recorded.Stop.Stage, recorded.Stop.TimedOut));
        var mark = Assert.Single(TimelineProjection.Create(controller.Document, controller.Scene).Marks, item => item.Kind == TimelineMarkKind.CaptureStopped);
        Assert.Equal(("session:" + session.Id, recorded.Source, recorded.Stop.At), (mark.Lane, mark.ObservationSource, mark.At));
        Assert.Null(work.Named("SessionRecordedCaptureStop"));

        // Reopened: the mark is still there, from the ledger, said of the process that was running then, and the run folder's
        // marker of the same stop adds no second one.
        await work.ReopenAsync();
        await work.Owner.EarlierCaptureStopsRead;
        await work.Owner.RefreshAsync();
        var kept = Assert.Single(work.Controller.Scene.CaptureStops);
        Assert.Equal((recorded.Source, recorded.Stop), (kept.Source, kept.Stop));
        Assert.Single(TimelineProjection.Create(work.Controller.Document, work.Controller.Scene).Marks, item => item.Kind == TimelineMarkKind.CaptureStopped);
        work.Inspect(work.Controller.Scene.Sessions[session.Id]);
        Assert.Null(work.Named("SessionCaptureStopped"));
        Assert.Equal(MainWindow.RecordedCaptureStopLine(kept.Stop), work.Named("SessionRecordedCaptureStop"));
    }

    /// <summary>
    /// A previous timeline (11 December; the owner: "make it so it can work with a previous timeline"): a process whose recording
    /// stopped before the ledger had a kind for it left only the hook's marker in its run folder. Reopened with this version, the
    /// workspace records that stop at the time the hook marked it, once, and the Timeline and the Inspector show it.
    /// </summary>
    [AvaloniaFact]
    public async Task AStopAnEarlierVersionLeftInItsRunFolderIsMarkedOnceWhenTheWorkspaceIsReopened()
    {
        await using var work = await PlanWork.OpenAsync(output, control =>
        {
            control.Writes(1, ("PLAN.md", Steps(false, false, false)));
            control.Hold(2);
        });
        var session = await work.StartSessionAsync(Brief);
        await work.EndAsync(session);
        Assert.Empty(work.Controller.Scene.CaptureStops);
        // What the hook of a version before 11 December left: the marker, with nothing of why.
        var run = Assert.Single(Directory.GetDirectories(Path.Combine(work.Owner.RunDirectory, "owned-briefs"), "standard-cli-*"));
        var marker = Path.Combine(run, "file-capture", "capture.failed");
        Assert.False(File.Exists(marker));
        await File.WriteAllTextAsync(marker, "unconfirmed", TestContext.Current.CancellationToken);
        // Marked just before the session wrote its plan, as the recorded write says: a fast machine writes it within a second.
        var planned = work.Controller.Document.ProjectedEvents.First(item => item.Kind == SceneKind.FileWritten && item.Session == session.Id).At;
        var marked = planned.UtcDateTime.AddMilliseconds(-1);
        File.SetLastWriteTimeUtc(marker, marked);

        await work.ReopenAsync();
        await work.Owner.EarlierCaptureStopsRead;
        await work.UntilAsync(() => work.Controller.Scene.CaptureStops.Count == 1, "the earlier stop is in the ledger");
        var stop = Assert.Single(work.Controller.Scene.CaptureStops);
        Assert.Equal((session.Id, "hook", new DateTimeOffset(marked, TimeSpan.Zero)), (stop.Session, stop.Stop.Stage, stop.Stop.At));
        var mark = Assert.Single(TimelineProjection.Create(work.Controller.Document, work.Controller.Scene).Marks, item => item.Kind == TimelineMarkKind.CaptureStopped);
        Assert.Equal("session:" + session.Id, mark.Lane);
        work.Inspect(work.Controller.Scene.Sessions[session.Id]);
        Assert.Equal("File recording stopped at " + ReplayTime.Format(stop.Stop.At, seconds: true) +
            ": the file hook could not record a change. Files the process wrote after this are not in the ledger.", work.Named("SessionRecordedCaptureStop"));
        // Filed late, at its own time: the clock does not go back to it, and the chat shows it where it happened, before the plan
        // the session wrote after it, not at the bottom.
        Assert.True(work.Controller.Scene.At >= work.Controller.Scene.Sessions[session.Id].Ended);
        // A click on the Timeline's mark, with the Conversation showing, goes to the stop's own row.
        Assert.Equal(((string, (SceneKind, string)?)?)(session.Id, (SceneKind.FileCaptureStopped, stop.Source)),
            ConversationTarget.Find(work.Controller, session.Id, ReplaySelectionKind.LedgerItem, SceneKind.FileCaptureStopped, stop.Source));
        work.Controller.OpenConversationAt(session.Id, (SceneKind.FileCaptureStopped, stop.Source));
        Settle();
        var stopRow = work.Window.GetLogicalDescendants().OfType<Button>().Single(row => row.Classes.Contains(MainWindow.CaptureStopRowClass));
        var rows = Assert.IsAssignableFrom<Panel>(stopRow.Parent).Children.ToList();
        var planRow = rows.OfType<Button>().First(row => row.Content is TextBlock { Text: "PLAN.md" });
        Assert.True(rows.IndexOf(stopRow) < rows.IndexOf(planRow), "the stop's row comes before the plan written after it");

        // Once: opened again, the marker is found again and adds nothing.
        await work.ReopenAsync();
        await work.Owner.EarlierCaptureStopsRead;
        await work.Owner.RefreshAsync();
        Assert.Single(work.Controller.Scene.CaptureStops);
    }

    /// <summary>
    /// No limit on messages (8 December): Keep going stops only when follow-ups bring no new tick. The session never ticks a step,
    /// so after three follow-ups the Overseer stops and asks, with Continue and Take over; Continue is a new permission of the
    /// owner's, with its own count. The owner revokes it while its message works, and the session cannot give one to itself.
    /// </summary>
    [AvaloniaFact]
    public async Task KeepGoingStopsAndAsksAfterThreeFollowUpsWithNoTickContinueIsANewPermissionAndTheSessionCannotGiveItToItself()
    {
        await using var work = await PlanWork.OpenAsync(output, control =>
        {
            // The session writes a plan in its first turn and never ticks a step.
            control.Writes(1, ("PLAN.md", Steps(false, false, false)));
            control.Hold(5);
        });
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");
        var draft = "You stopped with steps 1, 2 and 3 open. " + Questions + " Next: step 1: Write the importer.\n" +
            "Practices you received: none current.";
        Assert.Equal(draft, work.Named("OverseerPlanDraft"));

        // Keep going sends after each stop, with no limit on messages, and the count is what the ledger holds.
        work.Press("OverseerPlanKeepGoing");
        var standing = work.Named("OverseerPlanStanding");
        Assert.Equal(KeepGoing + " · allowed · " + Commands(controller).Length + (Commands(controller).Length == 1 ? " message" : " messages") + " sent", standing);
        // Three follow-ups and no step ticked: the Overseer stops and asks.
        await work.TurnAsync(3, "the third standing message's turn ended");
        await work.UntilAsync(() => work.Named("OverseerPlanNotice") is not null, "keep going stopped and asked");
        Assert.Equal(NoProgress, work.Named("OverseerPlanNotice"));
        await work.QuietAsync();
        var asked = Commands(controller);
        Assert.Equal(new[] { 1, 2, 3 }, asked.Select(command => command.OverseerPlan!.Ordinal));
        Assert.Single(asked.Select(command => command.OverseerPlan!.Permission).Distinct());
        Assert.All(asked, command => Assert.Equal(draft, command.Text));
        Assert.Null(work.Named("OverseerPlanStanding"));
        Assert.Equal(draft, work.Named("OverseerPlanDraft"));
        // The card, the header and the chat say so, each with Continue and Take over; Keep going is not offered beside Continue.
        Assert.Equal(new[] { "Send", "Continue", "Take over" }, work.OverseerRows().SkipWhile(row => row != "Send").Take(3));
        Assert.DoesNotContain(KeepGoing, work.OverseerRows());
        Assert.Equal(session.Name + ": " + NoProgress, work.Named("OverseerAlertLine"));
        Assert.True(Find<StackPanel>(work.Window, "OverseerAlertRow").IsVisible);
        Click(work.Window, "OpenConversationSession");
        Assert.Equal(NoProgress, work.Named("ConversationOverseerAlert"));
        Assert.True(Find<StackPanel>(work.Window, "ConversationOverseerAlertRow").IsVisible);
        work.Inspect(session);
        await work.QuietAsync();
        Assert.Equal(3, Commands(controller).Length);

        // Continue, a new permission. Its first message is held by the session, which meanwhile posts that very request itself,
        // once as the host would record it and once in its own name. The owner revokes the permission while it works.
        work.Press("OverseerPlanContinue");
        await work.UntilAsync(() => Commands(controller).Length == 4 && work.Messages().Length == 5, "the fourth message reached the session");
        Assert.False(Find<StackPanel>(work.Window, "OverseerAlertRow").IsVisible);
        var held = Commands(controller)[^1];
        Assert.Equal((true, 1), (held.OverseerPlan!.Standing, held.OverseerPlan.Ordinal));
        Assert.NotEqual(asked[0].OverseerPlan!.Permission, held.OverseerPlan.Permission);
        Assert.Equal(KeepGoing + " · allowed · 1 message sent", work.Named("OverseerPlanStanding"));
        var id = Guid.NewGuid();
        var forged = held.OverseerPlan! with { Permission = Guid.NewGuid() };
        var asHost = new SceneEvent(0, SessionCommandEvent.RequestSource(id), DateTimeOffset.UtcNow, work.Owner.Workspace, null,
            HarnessId.None, SceneKind.SessionCommandRequested, Observed.Observed, JsonSerializer.SerializeToElement(new
            {
                Task = new { id = session.Task }, Session = new { id = session.Id },
                Command = new { id, action = SessionCommandEvent.FollowUp, text = forged.Prompt, OverseerPlan = forged.ToPayload() }
            }));
        Assert.True(SceneEventValidation.ValidatePayload(asHost));
        var hostForm = SceneEventJson.Serialize(asHost);
        var sessionForm = JsonNode.Parse(hostForm)!.AsObject();
        sessionForm["Session"] = session.Id;
        sessionForm["Harness"] = "ClaudeCode";
        work.Forge("forged-1-as-host.json", hostForm);
        work.Forge("forged-2-as-session.json", sessionForm.ToJsonString());
        await work.UntilAsync(() => work.Journal("forged").Length == 2, "the session posted both requests");
        var statuses = work.Journal("forged").Select(entry => entry.GetProperty("status").GetInt32()).ToArray();
        output.WriteLine("Session-posted statuses: " + string.Join(", ", statuses));
        Assert.Equal(403, statuses[0]);
        Assert.Equal(403, statuses[1]);
        Click(work.Window, "OverseerPlanRevoke");
        Assert.Null(work.Named("OverseerPlanStanding"));

        work.Release(5);
        await work.TurnAsync(4, "the held message's turn ended");
        await work.QuietAsync();
        await work.QuietAsync();
        Assert.Equal(4, Commands(controller).Length);
        Assert.Equal(draft, work.Named("OverseerPlanDraft"));
        Assert.DoesNotContain(controller.Document.Records, record => record.Metadata.Projection == ProjectionDisposition.Applied &&
            record.Event.Kind == SceneKind.SessionCommandRequested && record.Event.SourceId == SessionCommandEvent.RequestSource(id));
    }

    [AvaloniaFact]
    public async Task AFailedTurnEndsKeepGoingSendStaysAndASessionThatReviewsRulesOnlyGetsNoDraft()
    {
        await using var work = await PlanWork.OpenAsync(output, control =>
        {
            control.Writes(1, ("PLAN.md", Steps(false, false, false)));
            // The first message sent under "Keep going" ends as a failed turn, as an interrupted or capped turn does.
            control.Fail(2);
        });
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        work.Inspect(session);
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") is not null, "the Overseer drafted a follow-up");
        var draft = "You stopped with steps 1, 2 and 3 open. " + Questions + " Next: step 1: Write the importer.\n" +
            "Practices you received: none current.";
        Assert.Equal(draft, work.Named("OverseerPlanDraft"));

        work.Press("OverseerPlanKeepGoing");
        await work.UntilAsync(() => work.Named("OverseerPlanNotice") is not null, "keep going stopped");
        var failed = Assert.Single(Commands(controller));
        Assert.Equal(new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.TurnFailed }, work.Facts(failed));
        Assert.Equal("Keep going stopped after a failed or interrupted turn. Nothing more is sent without your permission.",
            work.Named("OverseerPlanNotice"));
        // What was recorded, and no more: the ledger holds that Claude reported a failed turn, not why.
        Assert.Equal("The last turn failed: Claude reported a failed turn; why: not reported. " +
            "The Overseer does not continue on its own after a failed turn or an interrupt request.", work.Named("OverseerPlanFailed"));
        Assert.Null(work.Named("OverseerPlanStanding"));
        Assert.Equal(draft, work.Named("OverseerPlanDraft"));
        Assert.Contains("Send", work.OverseerRows());
        Assert.DoesNotContain(KeepGoing, work.OverseerRows());
        await work.QuietAsync();
        await work.QuietAsync();
        Assert.Single(Commands(controller));

        // Send stays: the owner sends the draft once. Its turn succeeds, and the next stop offers both again.
        work.Press("OverseerPlanSend");
        var sent = await work.TurnAsync(2, "the sent draft's turn ended");
        Assert.Equal((draft, false, 1), (sent.Text, sent.OverseerPlan!.Standing, sent.OverseerPlan.Ordinal));
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") == draft && work.Named("OverseerPlanFailed") is null,
            "the next stop was offered");
        Assert.Contains(KeepGoing, work.OverseerRows());

        // A session started to review shared rules only gets no draft, though the plan is shown beside it.
        await work.EndAsync(session);
        work.Forget(ControlledOwnedClaudeChild.WritesFile(1), ControlledOwnedClaudeChild.FailFile(2));
        var review = await work.StartSessionAsync("Review the rules this plan relies on.", reviewOnly: true);
        work.Inspect(review);
        await work.QuietAsync();
        Assert.Contains(Plan, work.Texts());
        Assert.Equal("[ ] 1. Write the importer", work.Named("PlanStep1"));
        Assert.DoesNotContain(Overseer, work.Texts());
        Assert.Equal(2, Commands(controller).Length);
    }

    /// <summary>
    /// Problem 6 of the final take (8 December): the owner approved a practice minutes after the session started, and the
    /// Overseer's follow-up said "Practices you received: none current", because the session had read the rules only at its
    /// start. With no contract change, the session's launch tells it to look the rules up again before each step, and the
    /// stand-in does as it is told. The practice approved after the session started is not quoted at the first stop; it reaches
    /// the session on its next lookup, as a delivery the ledger records (tool returned), after a list that names it without its
    /// words; and the Overseer's next follow-up quotes it, word for word.
    /// </summary>
    [AvaloniaFact]
    public async Task AnItemApprovedAfterTheSessionStartedIsDeliveredOnItsNextLookupAndQuotedInTheNextFollowUp()
    {
        const string LookUpAgain = "Before you start each step, look the rules up again: list them with list_decisions for the same " +
            "task, then read with read_decision each item that applies, so that items approved since you started reach you.";
        await using var work = await PlanWork.OpenAsync(output, control =>
        {
            // The brief's turn: the person's practice, proposed in the chat, and the plan with every step open.
            control.Calls(1, new { name = "propose_revision", arguments = new { key = PracticeKey, text = Said, evidence = Array.Empty<object>(), kind = "practice" } });
            control.Writes(1, ("PLAN.md", Steps(false, false, false)));
            // Then one step a turn, ticked as it is finished.
            control.Writes(2, ("src/Importer.cs", "class Importer {}\n"), ("PLAN.md", Steps(true, false, false)));
            control.Writes(3, ("src/Exporter.cs", "class Exporter {}\n"), ("PLAN.md", Steps(true, true, false)));
            control.Writes(4, ("tests/ImporterTests.cs", "class ImporterTests {}\n"), ("PLAN.md", Steps(true, true, true)));
        });
        var controller = work.Controller;
        var session = await work.StartSessionAsync(Brief);
        var launch = work.Journal("launch").Single().GetProperty("args").EnumerateArray().Select(arg => arg.GetString()!).ToArray();
        Assert.Contains(LookUpAgain, launch[Array.IndexOf(launch, "--append-system-prompt") + 1], StringComparison.Ordinal);

        // Approved after the session started: the session has not received it, so the first stop's draft quotes none.
        await work.ApproveAsync(PracticeKey, Said);
        var practice = controller.Scene.Rules[controller.Scene.Heads[PracticeKey]];
        var none = "You stopped with steps 1, 2 and 3 open. " + Questions + " Next: step 1: Write the importer.\n" +
            "Practices you received: none current.";
        await work.UntilAsync(() => work.Named("OverseerPlanDraft") == none, "the Overseer drafted a follow-up");
        Assert.DoesNotContain(controller.Scene.Deliveries, delivery => delivery.Session == session.Id && delivery.Revision == practice.Id);

        // Before its next step the session looks the rules up again, as its launch told it: the list, then the practice.
        work.Control.Calls(2, new { name = "list_decisions", arguments = new { task = session.Task } },
            new { name = "read_decision", arguments = new { key = PracticeKey } });
        work.Press("OverseerPlanKeepGoing");
        await work.TurnAsync(3, "the third follow-up's turn ended");
        await work.UntilAsync(() => work.Named("OverseerPlanNotice") == Done, "keep going ended");

        // The list named the practice without its words; read_decision returned them, and the ledger records that delivery.
        var calls = work.Journal("call").Where(call => call.GetProperty("turn").GetInt32() == 2).ToArray();
        Assert.Equal(new[] { "list_decisions", "read_decision" }, calls.Select(call => call.GetProperty("name").GetString()));
        Assert.All(calls, call => Assert.False(call.GetProperty("error").GetBoolean()));
        Assert.Contains(PracticeKey, calls[0].GetProperty("content").GetString()!, StringComparison.Ordinal);
        Assert.DoesNotContain(Said, calls[0].GetProperty("content").GetString()!, StringComparison.Ordinal);
        Assert.Contains(Said, calls[1].GetProperty("content").GetString()!, StringComparison.Ordinal);
        var delivered = Assert.Single(controller.Scene.Deliveries, delivery => delivery.Session == session.Id && delivery.Revision == practice.Id);
        Assert.Equal("tool returned", delivered.Basis);

        // The first follow-up was sent before that lookup and quotes none; each one after it quotes the practice, word for word.
        var commands = Commands(controller);
        Assert.Equal(new[]
        {
            none,
            "You stopped with steps 2 and 3 open. " + Questions + " Next: step 2: Write the exporter.\nPractices you received:\n- Practice: " + Said,
            "You stopped with step 3 open. " + Questions + " Next: step 3: Add the unit tests.\nPractices you received:\n- Practice: " + Said
        }, commands.Select(command => command.Text));
        Assert.Equal(new[] { 0, 1, 1 }, commands.Select(command => command.OverseerPlan!.Received.Count));
        Assert.All(commands.Skip(1), command => Assert.Equal(practice.Id, Assert.Single(command.OverseerPlan!.Received).Revision));
    }

    private static ArtifactNode[] Versions(ReplayController controller) => WorkPlan.Versions(controller.Scene).ToArray();

    private static string At(ReplayController controller, ArtifactNode version) => ReplayTime.Format(
        controller.Document.Records.Single(record => record.Event.Seq == version.ObservationSequence).Event.At, seconds: true);

    private static SessionCommandRequest[] Commands(ReplayController controller) =>
        controller.Scene.SessionCommands.Values.Where(command => command.OverseerPlan is not null).ToArray();

    internal sealed class Script(string folder)
    {
        internal void Calls(int turn, params object[] calls) =>
            File.WriteAllText(Path.Combine(folder, ControlledOwnedClaudeChild.CallsFile(turn)), JsonSerializer.Serialize(calls), new UTF8Encoding(false));

        internal void Writes(int turn, params (string Path, string Content)[] files) =>
            File.WriteAllText(Path.Combine(folder, ControlledOwnedClaudeChild.WritesFile(turn)),
                JsonSerializer.Serialize(files.Select(file => new { path = file.Path, content = file.Content })), new UTF8Encoding(false));

        internal void Hold(int turn) => File.WriteAllText(Path.Combine(folder, ControlledOwnedClaudeChild.HoldFile(turn)), "");

        internal void FailHook(int turn) => File.WriteAllText(Path.Combine(folder, ControlledOwnedClaudeChild.FailHookFile(turn)), "");

        internal void Fail(int turn) => File.WriteAllText(Path.Combine(folder, ControlledOwnedClaudeChild.FailFile(turn)), "");
    }

    internal sealed class PlanWork : IAsyncDisposable
    {
        private readonly ITestOutputHelper output;
        private readonly LiveWorkspaceTests.Paths paths;
        private readonly string control;
        private readonly LiveWorkspaceOptions options;

        private PlanWork(ITestOutputHelper output, LiveWorkspaceTests.Paths paths, string control, LiveWorkspaceOptions options,
            LiveWorkspaceSession owner, MainWindow window)
        {
            this.output = output; this.paths = paths; this.control = control; this.options = options; Owner = owner; Window = window;
        }

        internal LiveWorkspaceSession Owner { get; private set; }
        internal MainWindow Window { get; private set; }
        internal ReplayController Controller => Owner.Controller;

        /// <summary>Closes the window and the workspace, then opens the same workspace again in a new window.</summary>
        internal async Task ReopenAsync(AppSettings? settings = null)
        {
            Window.Close();
            await Window.ConnectionShutdown;
            await Owner.DisposeAsync();
            Owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action),
                inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), TestContext.Current.CancellationToken);
            Assert.True(Owner.Status.Ready);
            Window = App.CreateLiveWindow(Owner, settings);
            Window.Show();
            Settle();
        }

        /// <param name="settings">The app settings the window uses; the defaults in memory when null.</param>
        internal static async Task<PlanWork> OpenAsync(ITestOutputHelper output, Action<Script> configure, AppSettings? settings = null)
        {
            var ct = TestContext.Current.CancellationToken;
            var paths = new LiveWorkspaceTests.Paths(shortPath: true);
            LiveWorkspaceSession? owner = null;
            try
            {
                var repository = Path.Combine(paths.Root, "repository");
                await SelectedWorkspaceTests.InitializeAsync(repository);
                await SelectedWorkspaceTests.WriteMindAsync(repository, "Save each row and its checkpoint together.");
                await SelectedWorkspaceTests.GitAsync(repository, "add", ".mind");
                await SelectedWorkspaceTests.GitAsync(repository, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
                    "commit", "--quiet", "-m", "Controlled plan source");
                var options = paths.Options with
                {
                    WorkspacePath = repository, Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable
                };
                var folder = Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder);
                Directory.CreateDirectory(folder);
                await File.WriteAllTextAsync(Path.Combine(folder, ControlledOwnedClaudeChild.InitialKeyFile), "rule", ct);
                configure(new Script(folder));
                owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action),
                    inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), ct);
                Assert.True(owner.Status.Ready);
                var window = App.CreateLiveWindow(owner, settings);
                window.Show();
                Settle();
                return new(output, paths, folder, options, owner, window);
            }
            catch
            {
                if (owner is not null) await owner.DisposeAsync();
                paths.Dispose();
                throw;
            }
        }

        /// <summary>
        /// The owner starts a session from the window's own form, with file tools unless it reviews shared rules only, and its
        /// first turn finishes.
        /// </summary>
        /// <param name="ready">Also wait until the session can take a follow-up; false when something else may send it one at once.</param>
        internal async Task<SessionNode> StartSessionAsync(string brief, bool reviewOnly = false, bool ready = true)
        {
            var earlier = Controller.Scene.Sessions.Keys.ToHashSet(StringComparer.Ordinal);
            Click(Window, "StartOwnedSession");
            var form = Assert.Single(Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
            // Each session here is a new task, as every session from the form was before a task could be continued.
            Find<RadioButton>(form, "OwnedSessionNewTask").IsChecked = true;
            Find<TextBox>(form, "OwnedSessionBriefInput").Text = brief;
            var limited = Find<CheckBox>(form, "OwnedSessionRuleReadOnly");
            Assert.NotEqual(true, limited.IsChecked);
            limited.IsChecked = reviewOnly;
            Settle();
            Click(form, "ConfirmOwnedSession");
            SessionNode? Started() => Controller.Scene.Sessions.Values.SingleOrDefault(session => !earlier.Contains(session.Id));
            await UntilAsync(() => Started() is { } session && (!ready || Owner.OwnedBriefControls(session).Activity.CanFollowUp) &&
                Controller.Document.Records.Any(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id),
                "the session's first turn finished");
            latest = Started()!.Id;
            return Started()!;
        }

        private string? latest;
        private SessionNode Session => Controller.Scene.Sessions[latest!];

        /// <summary>The owner ends the session from the Inspector. Returns when its end is recorded and another can start.</summary>
        internal async Task EndAsync(SessionNode session)
        {
            Inspect(session);
            OverseerPlanTests.Click(Window, "EndOwnedSession");
            await UntilAsync(() => Controller.Scene.Sessions[session.Id].Ended is not null && Owner.CanStartBrief, "the session ended");
        }

        /// <summary>The controlled child's script, for a turn of the next session.</summary>
        internal Script Control => new(control);

        internal void Forget(params string[] files)
        {
            foreach (var file in files) File.Delete(Path.Combine(control, file));
        }

        /// <summary>The owner answers the session's proposal in the composer, with the same words.</summary>
        internal async Task ApproveAsync(string key, string words)
        {
            Controller.SetView(ReplayView.Memory);
            Settle();
            Click(Window.GetLogicalDescendants().OfType<Button>()
                .Single(button => button.Name?.StartsWith("MemoryDecision", StringComparison.Ordinal) == true && Equals(button.Tag, key)));
            Find<TextBox>(Window, "ComposerInput").Text = words;
            Settle();
            Click(Window, "SendButton");
            await Window.ActionCompletion.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
            await UntilAsync(() => Controller.Scene.Heads.ContainsKey(key), "the practice was kept");
            Inspect(Session);
        }

        /// <summary>The owner writes in the session's thread and sends. Returns when the turn's reply is recorded.</summary>
        internal async Task SendAsync(SessionNode session, string words)
        {
            Inspect(session);
            Click(Window, "OpenConversationSession");
            int Replies() => Controller.Document.Records.Count(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id);
            var replies = Replies();
            Find<TextBox>(Window, "OwnedFollowUpInput").Text = words;
            Settle();
            Click(Window, "SendOwnedFollowUp");
            await UntilAsync(() => Replies() == replies + 1 && Owner.OwnedBriefControls(session).Activity.CanFollowUp, "the turn finished");
            Inspect(session);
        }

        /// <summary>Returns the nth Overseer plan message once its turn's result and reply are recorded.</summary>
        internal async Task<SessionCommandRequest> TurnAsync(int count, string what)
        {
            await UntilAsync(() => Commands(Controller) is { } sent && sent.Length >= count && sent[count - 1] is var command &&
                Controller.Scene.SessionCommandFacts.Any(fact => fact.Id == command.Id && fact.Fact == SessionCommandEvent.TurnSucceeded) &&
                MemorySearchPresentation.Sources(Controller.Document, Controller.Scene.Seq).Any(turn =>
                    turn.Kind == SceneKind.TurnEnded && turn.InteractionId == "claude-reply:" + command.Id.ToString("N")), what);
            return Commands(Controller)[count - 1];
        }

        internal void Inspect(SessionNode session)
        {
            Controller.SetView(ReplayView.Timeline);
            Controller.Select(session.Id, InspectorTab.Inspector);
            Settle();
        }

        internal string? Named(string name)
        {
            Settle();
            return Window.GetLogicalDescendants().OfType<TextBlock>().SingleOrDefault(block => block.Name == name)?.Text;
        }

        internal string?[] Texts() => Window.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text).ToArray();

        /// <summary>The Inspector's plan rows, from the plan heading to the Overseer's.</summary>
        internal string?[] PlanRows()
        {
            var heading = Window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Text == Plan);
            var rows = Assert.IsAssignableFrom<Panel>(heading.Parent).Children;
            return rows.Skip(rows.IndexOf(heading)).TakeWhile(row => row is not TextBlock { Text: Overseer })
                .Select(row => row switch { TextBlock text => text.Text, Button { Content: TextBlock caption } => caption.Text, _ => null }).ToArray();
        }

        /// <summary>The Inspector's rows from the Overseer's plan heading on, in order.</summary>
        internal string?[] OverseerRows()
        {
            var heading = Window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Text == Overseer);
            var rows = Assert.IsAssignableFrom<Panel>(heading.Parent).Children;
            return rows.Skip(rows.IndexOf(heading)).Select(row => row switch
            {
                TextBlock text => text.Text,
                Button { Content: string caption } => caption,
                Button { Content: TextBlock caption } => caption.Text,
                _ => null
            }).ToArray();
        }

        /// <summary>Each bubble whose words are in a control of this name: its rows, the words as recorded where they are styled (8 December).</summary>
        internal string?[][] Bubbles(string name) => Window.GetLogicalDescendants().OfType<Control>().Where(block => block.Name == name)
            .Select(block => Assert.IsAssignableFrom<Panel>(block.Parent).Children.Select(row => ChatMarkdown.GetWords(row) ?? (row as TextBlock)?.Text).ToArray()).ToArray();

        internal void Press(string name) => OverseerPlanTests.Click(Window, name);

        internal string[] Facts(SessionCommandRequest command) =>
            Controller.Scene.SessionCommandFacts.Where(fact => fact.Id == command.Id).Select(fact => fact.Fact).ToArray();

        internal JsonElement[] Journal(string entry)
        {
            var path = Path.Combine(control, ControlledOwnedClaudeChild.JournalFile);
            if (!File.Exists(path)) return [];
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file, Encoding.UTF8);
            return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => { using var document = JsonDocument.Parse(line); return document.RootElement.Clone(); })
                .Where(line => line.GetProperty("entry").GetString() == entry).ToArray();
        }

        internal string[] Messages() => Journal("message").Select(entry => entry.GetProperty("text").GetString()!).ToArray();

        internal void Release(int turn) => File.WriteAllText(Path.Combine(control, ControlledOwnedClaudeChild.ReleaseFile(turn)), "");

        internal void Forge(string file, string json)
        {
            var staged = Path.Combine(control, file + ".staged");
            File.WriteAllText(staged, json, new UTF8Encoding(false));
            File.Move(staged, Path.Combine(control, file));
        }

        internal void Calm() => OverseerPlanTests.Settle();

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
            for (var attempt = 0; attempt < 900; attempt++)
            {
                Settle();
                if (reached()) return;
                await Owner.RefreshAsync(ct);
                Settle();
                if (reached()) return;
                await Task.Delay(50, ct);
            }
            var journal = Path.Combine(control, ControlledOwnedClaudeChild.JournalFile);
            if (File.Exists(journal)) output.WriteLine(File.ReadAllText(journal));
            output.WriteLine(string.Join(Environment.NewLine, Controller.Document.Records.Select(record =>
                record.Event.Seq + " " + record.Event.Kind + "/" + record.Metadata.Projection)));
            output.WriteLine(string.Join(Environment.NewLine, Texts()));
            Assert.Fail("Timed out waiting until " + what + ".");
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                Window.Close();
                await Window.ConnectionShutdown;
            }
            finally
            {
                try { await Owner.DisposeAsync(); }
                finally { paths.Dispose(); }
            }
        }
    }

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);

    private static void Click(Window window, string name) => Click(Find<Button>(window, name));

    private static void Click(Button button)
    {
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, button.Name + " is not available.");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    /// <summary>A headless frame of the window at 1440 by 900, beside the other rendered test frames; no desktop window is opened.</summary>
    internal static void Capture(Window window, string name, string? reveal = null)
    {
        (window.Width, window.Height) = (1440, 900);
        Settle();
        if (reveal is not null) { window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == reveal).BringIntoView(); Settle(); }
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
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
