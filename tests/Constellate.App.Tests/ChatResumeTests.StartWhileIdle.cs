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
        Assert.Equal(new OwnedStart(OwnedStartState.EndsIdle, "Coding 1", KeptChat: true), chat.Owner.BriefStart);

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
        Assert.Equal(new OwnedStart(OwnedStartState.Working, "Coding 1", KeptChat: true), chat.Owner.BriefStart);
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

    private static object? GetField(object owner, string name) =>
        owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner);
}
