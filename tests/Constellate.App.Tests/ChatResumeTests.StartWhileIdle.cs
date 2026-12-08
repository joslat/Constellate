using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The rehearsal of 8 December, finding 1: a new session could not start for up to 15 minutes after the last one's turn ended,
/// and nothing said why. Start session… is now enabled whenever no turn runs: an idle owned process is ended first, as its idle
/// limit would end it, and the new one starts once its exit has been seen; never two at once, never one ended mid-turn, never a
/// kept chat lost, and never a message sent to, or recorded for, a process being ended. And U3's check, item d: words typed in
/// the box of a session that never starts stay in a box.
/// </summary>
public sealed partial class ChatResumeTests
{
    private const string StoppedForAnother = "Its Claude Code was stopped so that another session could start.";
    private const string BusyBox = "Another Claude Code session is open here. Your message stays in the box until it ends.";

    [AvaloniaFact]
    public async Task StartSessionWhileAKeptChatIdlesEndsItFirstAndItsChatCanBeResumedLater()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var first = chat.Session;
        Assert.Equal(new OwnedStart(OwnedStartState.EndsIdle, "Coding 1", KeptChat: true, first.Id), chat.Owner.BriefStart);

        // The form says, before you press, what starting does. Cancelling it stops nothing.
        Click(chat.Window, "StartOwnedSession");
        var form = Assert.Single(chat.Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
        var note = Find<TextBlock>(form, "OwnedSessionReleaseNote");
        Assert.True(note.IsEffectivelyVisible);
        Assert.Equal("Starting this ends Coding 1’s idle Claude Code; its chat can be resumed later.", note.Text);
        Click(form, "CancelOwnedSession");
        Assert.True(chat.Owner.OwnedBriefControls(first).Activity.CanFollowUp);
        Assert.Single(chat.Launches());

        chat.Control(ControlledOwnedClaudeChild.NativeSessionFile, SecondNativeSession);
        await chat.StartSessionAsync(keepChat: true, SecondBrief);
        var second = chat.Session;
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(2, chat.Launches().Length);
        Assert.Equal(new[] { Brief, SecondBrief }, chat.Messages());
        // Never two at once: the first process's exit was seen before the second session's start was recorded.
        var heldExit = chat.HeldExit(first);
        Assert.True(heldExit <= second.Started, $"The first process exited at {heldExit:O}, after the second started at {second.Started:O}.");

        // The kept chat stays kept and open, nothing was left without a result, and it can be resumed once the second session ends.
        var kept = chat.Controller.Scene.Sessions[first.Id];
        Assert.Null(kept.Ended);
        Assert.Equal(ChatResumeState.Available, chat.Owner.ChatResume(kept)?.State);
        Assert.DoesNotContain(chat.Controller.Scene.SessionCommandFacts, fact => fact.Fact == SessionCommandEvent.ProcessEnded);
        Assert.Equal(new OwnedProcessEnd(OwnedProcessEndKind.StoppedForAnother), chat.Owner.ProcessEnd(first.Id));
        // Its chat says why its Claude Code stopped, and why the box waits.
        SelectInInspector(chat, kept);
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal((true, ResumeAndSendButton, false, StoppedForAnother + " " + BusyBox), Box(chat.Window));
    }

    [AvaloniaFact]
    public async Task StartSessionWhileAChatThatWasNotKeptIdlesEndsThatSessionWithItsProcessAndItsChatSaysWhy()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: false);
        var first = chat.Session;
        Click(chat.Window, "StartOwnedSession");
        var form = Assert.Single(chat.Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
        Assert.Equal("Starting this ends Coding 1’s idle Claude Code; its chat was not kept, so that session ends, and its task can be continued.",
            Find<TextBlock>(form, "OwnedSessionReleaseNote").Text);
        Click(form, "CancelOwnedSession");

        await chat.StartSessionAsync(keepChat: false, SecondBrief);
        var ended = chat.Controller.Scene.Sessions[first.Id];
        Assert.NotNull(ended.Ended);
        Assert.True(ended.Ended <= chat.Session.Started, "The first session ended after the second started.");
        Assert.Equal(2, chat.Launches().Length);
        SelectInInspector(chat, ended);
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal((true, StartAndSendButton, false, StoppedForAnother + " " + BusyBox), Box(chat.Window));
    }

    [AvaloniaFact]
    public async Task WhileATurnRunsStartSessionWaitsTheLineBesideItSaysWhyAndAStartAskedBeforeTheTurnStopsNothing()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var first = chat.Session;
        // A start asked for while it idled, and started only after a turn began (an Overseer message, or yours, came first).
        var request = chat.Owner.CaptureBrief(SecondBrief, ClaudeBriefModel.Sonnet, ruleReadOnly: true);
        Click(chat.Window, "OpenConversationSession");
        chat.Control(ControlledOwnedClaudeChild.HoldFile(2));
        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = FirstFollowUp;
        Settle();
        Click(chat.Window, "SendOwnedFollowUp");
        await chat.UntilAsync(() => chat.Controller.Scene.SessionCommandFacts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho),
            "the turn was under way");

        const string Working = "Coding 1 is working; you can start another session when its turn ends.";
        Assert.Equal(new OwnedStart(OwnedStartState.Working, "Coding 1", KeptChat: true, first.Id, OwnedStartWait.Turn), chat.Owner.BriefStart);
        var start = Find<Button>(chat.Window, "StartOwnedSession");
        Assert.True(start.IsEffectivelyVisible);
        Assert.False(start.IsEffectivelyEnabled);
        var line = Find<TextBlock>(chat.Window, "OwnedSessionStatus");
        Assert.True(line.IsEffectivelyVisible);
        Assert.Equal(Working, line.Text);
        Assert.Equal(Working, ToolTip.GetTip(start));

        var refused = await Assert.ThrowsAsync<OwnedProcessBusyException>(() => chat.Owner.StartBriefAsync(request, ct));
        Assert.Equal("Coding 1", refused.Session);
        // Nothing was stopped, saved or started: the turn goes on.
        Assert.Single(chat.Launches());
        Assert.Single(chat.Controller.Scene.Sessions);
        Assert.False(chat.Controller.Scene.TaskBriefs.ContainsKey(request.Task.TaskId));
        Assert.True(chat.Owner.OwnsActiveConversation(first));

        chat.Control(ControlledOwnedClaudeChild.ReleaseFile(2));
        await chat.UntilAsync(() => chat.Controller.Scene.SessionCommandFacts.Any(fact => fact.Fact == SessionCommandEvent.TurnSucceeded) &&
            chat.Owner.OwnedBriefControls(first).Activity.CanFollowUp, "the turn ended");
        Assert.True(Find<Button>(chat.Window, "StartOwnedSession").IsEffectivelyEnabled);
        Assert.Equal(OwnedStartState.EndsIdle, chat.Owner.BriefStart.State);
        Assert.NotEqual(Working, Find<TextBlock>(chat.Window, "OwnedSessionStatus").Text);
        Assert.Null(ToolTip.GetTip(Find<Button>(chat.Window, "StartOwnedSession")));
    }

    /// <summary>Once Start was pressed, the idle process takes no message: one that comes then is refused before it is saved.</summary>
    [AvaloniaFact]
    public async Task AMessageForTheIdleSessionAfterStartWasPressedIsNeitherSentNorRecorded()
    {
        const string Late = "Words that come after the start was pressed.";
        var ct = TestContext.Current.CancellationToken;
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var first = chat.Session;
        chat.Control(ControlledOwnedClaudeChild.NativeSessionFile, SecondNativeSession);
        var request = chat.Owner.CaptureBrief(SecondBrief, ClaudeBriefModel.Sonnet, ruleReadOnly: true, keepChat: true);
        _ = chat.Owner.StartBriefAsync(request, ct);

        Assert.False(chat.Owner.OwnedBriefControls(first).Activity.CanFollowUp);
        Assert.False(chat.Owner.CanSendOverseerPlan(first));
        Assert.False(chat.Owner.OwnsActiveConversation(first));
        await Assert.ThrowsAsync<InvalidOperationException>(() => chat.Owner.DispatchOwnedCommandAsync(first, Late, retry: false, ct));
        Assert.Equal(OwnedStartState.Working, chat.Owner.BriefStart.State);

        await chat.UntilAsync(() => chat.Controller.Scene.Sessions.Count == 2 && chat.Controller.Document.Records.Any(record =>
            record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == chat.Session.Id), "the second session answered its brief");
        Assert.Empty(chat.Controller.Scene.SessionCommands);
        Assert.Equal(new[] { Brief, SecondBrief }, chat.Messages());
        Assert.True(chat.HeldExit(first) <= chat.Session.Started, "The first process exited after the second started.");
    }

    /// <summary>
    /// U3's check, item d: words typed in the box of a session that is starting, whose start then fails, are not lost. The Conversation
    /// goes back to a session that exists, and its box holds them, with a line that says so.
    /// </summary>
    [AvaloniaFact]
    public async Task WordsTypedForASessionThatNeverStartsStayInTheBoxTheConversationShowsNext()
    {
        const string Typed = "Typed while the new session was starting.";
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: false);
        var first = chat.Session;
        var owner = chat.Owner;
        var request = owner.CaptureBrief(SecondBrief, ClaudeBriefModel.Sonnet, ruleReadOnly: true);
        // The app's own state while a launch has not yet recorded its start, held here until the test lets it fail.
        var launch = new TaskCompletionSource<OwnedBriefOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        var running = GetField(owner, "latestBrief");
        ((Dictionary<string, Task<OwnedBriefOutcome>>)GetField(owner, "briefAttempts")!)[request.Task.SessionId] = launch.Task;
        SetField(owner, "startingBrief", (request, System.Diagnostics.Stopwatch.GetTimestamp()));
        SetField(owner, "latestBrief", launch.Task);
        try
        {
            // As Start Claude Code does: the Conversation follows the new session, and the window waits for its launch.
            SetField(chat.Window, "_conversationSession", request.Task.SessionId);
            SetField(chat.Window, "_latestBriefRequest", request.Task.SessionId);
            var presented = (Task)typeof(MainWindow).GetMethod("PresentBriefAsync", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(chat.Window, [owner, request, null])!;
            chat.Controller.SetTab(InspectorTab.Conversation);
            Settle();
            Assert.Equal("Claude Code · new session · starting", Find<TextBlock>(chat.Window, "ConversationSessionLabel").Text);
            Assert.True(Box(chat.Window).Shown);
            Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = Typed;
            Settle();

            launch.SetException(new OwnedProcessNotStartedException(new IOException("not launched")));
            await presented;
            Settle();
            Settle();
            Assert.StartsWith("Claude Code · " + first.Name + " · ", Find<TextBlock>(chat.Window, "ConversationSessionLabel").Text, StringComparison.Ordinal);
            Assert.Equal(Typed, Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text);
            Assert.StartsWith(ChatBoxPresentation.CarriedDraft, Box(chat.Window).Status, StringComparison.Ordinal);
            Assert.Single(chat.Launches());
        }
        finally
        {
            SetField(owner, "latestBrief", running);
            Settle();
        }
    }

    /// <summary>
    /// The independent check of 8 December: with Start session… offered while a session idles, the form opened with that session's
    /// brief, ready to start it again. The brief is let go once its session's start is in the ledger; a start refused because the
    /// session that ran began a turn first, and a start that failed, keep it, and the next start that does begin lets it go.
    /// </summary>
    [AvaloniaFact]
    public async Task TheFormOpensEmptyWhileTheLastSessionIdlesAndABriefThatDidNotStartIsKept()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var first = chat.Session;
        var owner = chat.Owner;
        Assert.Equal(OwnedStartState.EndsIdle, owner.BriefStart.State);

        var form = OpenForm(chat);
        Assert.True(string.IsNullOrEmpty(Find<TextBox>(form, "OwnedSessionBriefInput").Text));
        Assert.False(Find<Button>(form, "ConfirmOwnedSession").IsEffectivelyEnabled);
        // The owner writes the next brief and closes the form for now: the words are kept.
        Find<TextBox>(form, "OwnedSessionBriefInput").Text = SecondBrief;
        Settle();
        Click(form, "CancelOwnedSession");
        form = OpenForm(chat);
        Assert.Equal(SecondBrief, Find<TextBox>(form, "OwnedSessionBriefInput").Text);
        Click(form, "CancelOwnedSession");

        // Start Claude Code was pressed while it idled, and your message began a turn before the start: it is refused, the brief kept.
        var refused = owner.CaptureBrief(SecondBrief, ClaudeBriefModel.Sonnet, ruleReadOnly: true);
        chat.Control(ControlledOwnedClaudeChild.HoldFile(2));
        Click(chat.Window, "OpenConversationSession");
        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = FirstFollowUp;
        Settle();
        Click(chat.Window, "SendOwnedFollowUp");
        await chat.UntilAsync(() => chat.Controller.Scene.SessionCommandFacts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho),
            "the turn was under way");
        Begin(chat, refused);
        await chat.UntilAsync(() => GetField(chat.Window, "_briefStatus") is string said && said.StartsWith("Claude Code was not started", StringComparison.Ordinal),
            "the refused start was said");
        Assert.Equal("Claude Code was not started: Coding 1 is working; you can start another session when its turn ends. Your brief is kept.",
            GetField(chat.Window, "_briefStatus"));
        Assert.Single(chat.Launches());
        Assert.Single(chat.Controller.Scene.Sessions);
        chat.Control(ControlledOwnedClaudeChild.ReleaseFile(2));
        await chat.UntilAsync(() => owner.BriefStart.State == OwnedStartState.EndsIdle, "the turn ended");
        await UntilStartEnabledAsync(chat);
        form = OpenForm(chat);
        Assert.Equal(SecondBrief, Find<TextBox>(form, "OwnedSessionBriefInput").Text);
        Click(form, "CancelOwnedSession");

        // A start whose launch failed keeps it too.
        var failed = owner.CaptureBrief(SecondBrief, ClaudeBriefModel.Sonnet, ruleReadOnly: true);
        var launch = new TaskCompletionSource<OwnedBriefOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        ((Dictionary<string, Task<OwnedBriefOutcome>>)GetField(owner, "briefAttempts")!)[failed.Task.SessionId] = launch.Task;
        Begin(chat, failed);
        launch.SetException(new OwnedProcessNotStartedException(new IOException("not launched")));
        await chat.UntilAsync(() => (string?)GetField(chat.Window, "_briefStatus") == "Claude Code was not started.", "the failed start was said");
        form = OpenForm(chat);
        Assert.Equal(SecondBrief, Find<TextBox>(form, "OwnedSessionBriefInput").Text);

        // Started for real: once the new session is in the ledger, the form opens empty again while it idles.
        Find<RadioButton>(form, "OwnedSessionNewTask").IsChecked = true;
        Find<CheckBox>(form, "OwnedSessionRuleReadOnly").IsChecked = true;
        Settle();
        Click(form, "ConfirmOwnedSession");
        await chat.UntilAsync(() => chat.Controller.Scene.Sessions.Count == 2 && owner.BriefStart is { State: OwnedStartState.EndsIdle, Session: "Coding 2" },
            "the second session idles");
        await UntilStartEnabledAsync(chat);
        Assert.Equal(new[] { Brief, FirstFollowUp, SecondBrief }, chat.Messages());
        Assert.NotEqual(first.Id, chat.Session.Id);
        form = OpenForm(chat);
        Assert.True(string.IsNullOrEmpty(Find<TextBox>(form, "OwnedSessionBriefInput").Text));
        Click(form, "CancelOwnedSession");
    }

    /// <summary>
    /// The independent check of 8 December: the line beside Start session… said "is working" also when no turn ran. It now says what
    /// holds the start: a message that was not confirmed, an end request that was not confirmed, an end under way, a chat resuming.
    /// </summary>
    [AvaloniaFact]
    public async Task TheLineBesideStartSessionSaysWhatHoldsItWhenNoTurnRuns()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var first = chat.Session;
        var owner = chat.Owner;
        Assert.Equal(OwnedStartState.EndsIdle, owner.BriefStart.State);

        // The app's own state in each case, set here and put back: what the window shows for it is under test.
        Holds("pendingSessionCommand", Host(owner).WorkspaceTasks.CaptureFollowUp(first.Task!, first.Id, FirstFollowUp), OwnedStartWait.Retry,
            "Coding 1 has a message that was not confirmed: confirm it in its chat, or end that session, before you start another.");
        Holds("pendingEnd", Host(owner).WorkspaceTasks.CaptureEndRequest(first.Task!, first.Id), OwnedStartWait.EndUnconfirmed,
            "Coding 1’s end request was not confirmed: confirm it in its Inspector before you start another session.");
        Holds("endDispatched", true, OwnedStartWait.Ending, "Coding 1 is ending; you can start another session once its Claude Code has exited.");
        var running = GetField(owner, "activeBriefInteraction");
        SetField(owner, "activeBriefInteraction", ClaudeBriefSession.Continue("native-not-acknowledged"));
        try
        {
            Holds("resumingChat", first.Id, OwnedStartWait.Resuming,
                "Coding 1’s chat is resuming; you can start another session once Claude Code is ready for it.");
        }
        finally { SetField(owner, "activeBriefInteraction", running); }
        Redraw(chat);
        Assert.Equal(OwnedStartState.EndsIdle, owner.BriefStart.State);
        Assert.True(Find<Button>(chat.Window, "StartOwnedSession").IsEffectivelyEnabled);

        void Holds(string field, object value, OwnedStartWait wait, string line)
        {
            var before = GetField(owner, field);
            SetField(owner, field, value);
            try
            {
                Redraw(chat);
                Assert.Equal(new OwnedStart(OwnedStartState.Working, "Coding 1", KeptChat: true, first.Id, wait), owner.BriefStart);
                var start = Find<Button>(chat.Window, "StartOwnedSession");
                Assert.False(start.IsEffectivelyEnabled);
                Assert.Equal(line, Find<TextBlock>(chat.Window, "OwnedSessionStatus").Text);
                Assert.Equal(line, ToolTip.GetTip(start));
            }
            finally { SetField(owner, field, before); }
        }
    }

    private static Window OpenForm(Chat chat)
    {
        Click(chat.Window, "StartOwnedSession");
        return Assert.Single(chat.Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
    }

    /// <summary>
    /// The session's state changes on a background thread; the button follows on the window's next refresh, on the UI thread. Wait
    /// for the button itself, so that a click never lands before that refresh (the independent check of 8 December saw it once).
    /// </summary>
    private static Task UntilStartEnabledAsync(Chat chat) =>
        chat.UntilAsync(() => Find<Button>(chat.Window, "StartOwnedSession").IsEffectivelyEnabled, "Start session… is enabled");

    /// <summary>As the form does once Start Claude Code is pressed, for a request taken while the session idled.</summary>
    private static void Begin(Chat chat, OwnedBriefRequest request)
    {
        typeof(MainWindow).GetMethod("BeginBrief", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(chat.Window, [chat.Owner, request]);
        Settle();
    }

    private static void Redraw(Chat chat)
    {
        typeof(MainWindow).GetMethod("Refresh", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(chat.Window, [chat.Window, EventArgs.Empty]);
        Settle();
    }

    private static object? GetField(object owner, string name) =>
        owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner);
}
