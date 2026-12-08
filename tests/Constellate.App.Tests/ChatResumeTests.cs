using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// Continuing an opted-in Claude Code chat after the app has been closed, in a live selected workspace. The store, the host,
/// the bridge, the launcher and the window are the product's own. The Claude Code process is
/// <see cref="ControlledOwnedClaudeChild"/>: no model runs, and no real Claude Code session is kept or resumed.
/// </summary>
public sealed partial class ChatResumeTests(ITestOutputHelper output)
{
    private const string RuleKey = "rule";
    private const string Brief = "Review the shared rule named rule.";
    private const string FirstFollowUp = "First follow-up, before the restart.";
    private const string AfterRestart = "And this one after the restart.";
    private const string SecondAfterRestart = "A second one after the restart.";
    private const string AfterSecondRestart = "And one after the second restart.";
    private const string LookupAfterRestart = "Look the rule up again with this exact input: {\"key\":\"rule\"}";
    private const string SecondBrief = "Review the shared rule named rule a second time.";
    private const string SecondNativeSession = "controlled-second-session";
    private const string Busy = "Another owned session is open. Resume is available after it ends.";

    // The product's words, copied from its source. A wording change must fail a test here.
    private const string OptIn = "Keep this chat so it can be continued after a restart";
    private const string OptInNote = "This starts Claude Code without --no-session-persistence, so that it can keep this chat. " +
        "Constellate keeps a note of Claude Code’s session id in its private run folder, not in the repository, the ledger or .mind. " +
        "Verified on 8 December 2026 with a real Claude Code session (Claude Code 2.1.337, Haiku): after the workspace was closed and " +
        "opened again, the kept chat answered with a codeword it had been told only in its earlier turn.";
    private const string Section = "SAVED CHAT";
    private const string Offer = "This chat was started so that Claude Code keeps its own context for it on this machine. " +
        "Its Claude Code is not running now.";
    private const string LedgerNote = "Resume session starts Claude Code again and asks it to continue that saved chat. " +
        "The messages in Conversation are the ledger’s record, not Claude Code’s saved context.";
    private const string ResumeButton = "Resume session";
    private const string Ready = "Claude Code was started with this chat’s saved id and accepts messages. " +
        "It has not yet reported which session it opened.";
    private const string Confirmed = "Claude Code was started again for this chat and reported the saved session id.";
    private const string Recall = "Context recall: not verified";
    private const string Refused = "Claude Code did not resume this chat.";
    private const string RefusedByExit = "Claude Code exited with code 1 before it reported the saved session. " +
        "Constellate started nothing in its place.";
    private const string RefusedByOtherSession = "Claude Code opened a different session than the saved one. " +
        "Your message had already been sent to it. Constellate stopped that process and recorded none of its reply.";
    private const string RefusedEarlier = "Resume session was refused in an earlier run of this app. The cause shown then was not kept.";
    private const string CleanupUnconfirmed = " Claude Code cleanup is unconfirmed.";
    private const string EndUnconfirmed = "The end of this session is not confirmed, so the ledger records none.";
    private const string NoKeptChatEnd = "End Session is not offered here: no confirmed exit of this chat’s last Claude Code process is held.";
    private const string KeptChatEndAfterResume = "It is offered after Resume session.";
    private const string EndRequestedExitUnconfirmed = "End requested. Process exit is unconfirmed.";
    private const string Blocked = "This chat cannot be continued here. A message sent to it has no recorded result, and the end " +
        "of the Claude Code process it was sent to was not observed, so the ledger takes no further turn.";
    private const string Incomplete = "Resume did not complete. Whether Claude Code started is not reported. Resume session can be tried again.";
    // 8 December: a resume that failed before any process was launched says that Claude Code was not started.
    private const string IncompleteNotStarted = "Resume did not complete. Claude Code was not started. Resume session can be tried again.";
    // The message box at the foot of the Conversation (8 December, finding 10).
    private const string ResumeAndSendButton = "Resume and send";
    private const string StartAndSendButton = "Start session and send";
    // A process that ran in an earlier run of the app is only said not to be running; what the button does follows (8 December).
    private const string EndedResumeStatus = "Its Claude Code is not running. Resume and send starts it again on this chat and sends your message.";
    private const string StartOffer = "Start session and send starts a new session on this task with your message as its instruction";
    private const string KeptChatEnded = "End requested. The exit of this chat’s last Claude Code process was recorded.";
    private const string HistoryKept = "The recorded conversation is kept.";
    private const string Marker = "Claude Code was started again here to continue this chat. " +
        "The messages above are the ledger’s record. Claude Code’s saved context is not shown.";
    private const string Policy = "Review only the workspace rules available from Constellate. Use the requested rule keys and report what you find.";

    // What one finished first turn of a rule-review session puts in the ledger today, with or without the opt-in.
    private static readonly string[] FirstTurnLedger =
    [
        "TaskCreated/Applied", "SessionStarted/Applied", "HarnessObserved/RawOnly", "ToolReturned/Applied",
        "HarnessObserved/RawOnly", "TurnEnded/Applied"
    ];

    [AvaloniaFact]
    public async Task TheOptInIsOffByDefaultAndSaysWhatIsKeptAndWhere()
    {
        await using var chat = await Chat.OpenAsync(output);
        Click(chat.Window, "StartOwnedSession");
        var form = Assert.Single(chat.Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
        var keep = Find<CheckBox>(form, "OwnedSessionKeepChat");
        Assert.Equal(OptIn, keep.Content);
        Assert.False(keep.IsChecked);
        Assert.True(keep.IsEffectivelyVisible && keep.IsEffectivelyEnabled);
        var note = Find<TextBlock>(form, "OwnedSessionKeepChatNote");
        Assert.Equal(OptInNote, note.Text);
        Assert.True(note.IsEffectivelyVisible);
        // It sits with the other choice of the same form, and that one is unchanged.
        Assert.Equal(new object?[] { "Review shared rules only", OptIn }, form.GetLogicalDescendants().OfType<CheckBox>().Select(box => box.Content));
        Click(form, "CancelOwnedSession");
        Assert.Empty(chat.Window.OwnedWindows);
        // Opening and closing the form starts nothing and keeps nothing.
        Assert.Empty(chat.Journal("launch"));
        Assert.False(Directory.Exists(Path.Combine(chat.RunRoot, ClaudeChatResumeRecords.Folder)));
    }

    [AvaloniaFact]
    public async Task WithoutTheOptInTheLaunchIsWhatItWasAndNothingIsKeptOrOffered()
    {
        await using var chat = await Chat.OpenAsync(output);
        var before = chat.RepositoryFiles();
        await chat.StartSessionAsync(keepChat: false);
        var session = chat.Session;

        // Argument for argument what the launcher passed before this feature existed.
        Assert.Equal(chat.ExpectedLaunch(["--no-session-persistence"]), chat.Launches().Single());
        Assert.Empty(chat.Journal("kept"));
        Assert.Equal(FirstTurnLedger, chat.Ledger());
        Assert.False(Directory.Exists(Path.Combine(chat.RunRoot, ClaudeChatResumeRecords.Folder)));
        Assert.Equal(before, chat.RepositoryFiles());
        Assert.Null(chat.Owner.ChatResume(session));
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == Section);

        // Closing the app records the exit of the process, as it always has, and reopening offers nothing.
        await chat.ReopenAsync();
        var reopened = chat.Session;
        Assert.Equal(session.Id, reopened.Id);
        Assert.NotNull(reopened.Ended);
        Assert.Equal("SessionEnded/Applied", chat.Ledger().Last());
        Assert.Null(chat.Owner.ChatResume(reopened));
        Assert.False(chat.Owner.CanResumeChat(reopened));
        Assert.Equal(new[] { "Process exited " + ReplayTime.Format(reopened.Ended) }, After(chat.Window, "OwnedSessionBrief", 1));
        Click(chat.Window, "OpenConversationSession");
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Control>(),
            control => control.Name is "ResumeOwnedChat" or "ChatResumeOffer" or "ChatResumeStatus" or "ConversationClosed");
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == Section);
        // The message box stays (8 December): with no kept chat, it starts a session on the task, launched as this one was.
        Assert.Equal((true, StartAndSendButton, "Its Claude Code is not running. " + StartOffer + " (Sonnet · shared rules only)."),
            Box(chat.Window) is var box ? (box.Shown, box.Button, box.Status) : default);
        Assert.Single(chat.Launches());
    }

    [AvaloniaFact]
    public async Task WithTheOptInClaudeCodeKeepsItsSessionAndOnlyThePrivateRunFolderRecordsWhereItIs()
    {
        await using var chat = await Chat.OpenAsync(output);
        var before = chat.RepositoryFiles();
        await chat.StartSessionAsync(keepChat: true);
        var session = chat.Session;

        // The same launch without the one flag that disables Claude Code's own persistence. Nothing is resumed.
        Assert.Equal(chat.ExpectedLaunch([]), chat.Launches().Single());
        Assert.Equal(ControlledOwnedClaudeChild.NativeSession, chat.Journal("kept").Single().GetProperty("session").GetString());

        // The app's private run folder holds one record: where the native session is and how its process was started.
        var folder = Path.Combine(chat.RunRoot, ClaudeChatResumeRecords.Folder);
        var path = Assert.Single(Directory.GetFiles(folder));
        Assert.Equal(ClaudeChatResumeRecords.PathFor(chat.RunRoot, chat.Owner.Workspace, session.Id), path);
        using (var record = JsonDocument.Parse(await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken)))
        {
            var root = record.RootElement;
            Assert.Equal(new[]
            {
                "version", "workspace", "session", "task", "harness", "nativeSession", "checkout", "model", "ruleReadOnly", "lastExitAt", "lastExitCode",
                "lastExitUnsettled", "resumeRefused"
            }, root.EnumerateObject().Select(property => property.Name));
            // No process of this chat has exited yet, and nothing has refused to continue it.
            Assert.Equal((JsonValueKind.Null, JsonValueKind.Null), (root.GetProperty("lastExitAt").ValueKind, root.GetProperty("lastExitCode").ValueKind));
            Assert.Equal((JsonValueKind.False, JsonValueKind.False),
                (root.GetProperty("lastExitUnsettled").ValueKind, root.GetProperty("resumeRefused").ValueKind));
            Assert.Equal(1, root.GetProperty("version").GetInt32());
            Assert.Equal(chat.Owner.Workspace, root.GetProperty("workspace").GetString());
            Assert.Equal(session.Id, root.GetProperty("session").GetString());
            Assert.Equal(session.Task, root.GetProperty("task").GetString());
            Assert.Equal("claude-code", root.GetProperty("harness").GetString());
            Assert.Equal(ControlledOwnedClaudeChild.NativeSession, root.GetProperty("nativeSession").GetString());
            Assert.Equal(chat.Repository, root.GetProperty("checkout").GetString());
            Assert.Equal("sonnet", root.GetProperty("model").GetString());
            Assert.True(root.GetProperty("ruleReadOnly").GetBoolean());
        }
        // It holds none of the conversation.
        var text = await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(Brief, text, StringComparison.Ordinal);
        Assert.DoesNotContain("Controlled reply", text, StringComparison.Ordinal);

        // The workspace repository holds what it held, and nothing of the record. The ledger holds what it holds today.
        Assert.Equal(before, chat.RepositoryFiles());
        Assert.False(Path.GetFullPath(folder).StartsWith(Path.GetFullPath(chat.Repository) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(Directory.EnumerateFileSystemEntries(chat.Repository, "*", SearchOption.AllDirectories),
            entry => Path.GetFileName(entry) is var name && (name == ClaudeChatResumeRecords.Folder || name == Path.GetFileName(path)));
        Assert.Equal(FirstTurnLedger, chat.Ledger());

        // While its own process runs there is nothing to resume.
        Assert.Null(chat.Owner.ChatResume(session));
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "ResumeOwnedChat");
    }

    [AvaloniaFact]
    public async Task AfterClosingAndReopeningTheChatIsOfferedAndResumeContinuesThatExactSessionOnTheSameLedgerSession()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var original = chat.Session;
        Click(chat.Window, "OpenConversationSession");
        await chat.SendAsync(FirstFollowUp);
        Assert.Equal(new[] { Brief, FirstFollowUp }, chat.Messages());
        var deliveries = chat.Controller.Scene.Deliveries.Select(delivery => delivery.Packet).ToArray();
        Assert.Single(deliveries);

        // Closing the app stops the process. The chat is not ended, so the ledger records no session end.
        await chat.ReopenAsync();
        var session = chat.Session;
        Assert.Equal((original.Id, original.Task, original.Started), (session.Id, session.Task, session.Started));
        Assert.Null(session.Ended);
        Assert.DoesNotContain(chat.Ledger(), row => row.StartsWith("SessionEnded", StringComparison.Ordinal));
        // Reopening alone starts no process.
        Assert.Single(chat.Launches());
        Assert.Equal(ChatResumeState.Available, chat.Owner.ChatResume(session)?.State);

        // Inspector: the exit Constellate saw and holds privately, and the offer, where the owner looks at the session.
        Assert.Equal(new[] { LastExit(chat.HeldExit(session)) }, After(chat.Window, "OwnedSessionBrief", 1));
        Assert.Equal(new[] { Offer, LedgerNote, ResumeButton },
            After(chat.Window, chat.Window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Text == Section), 3));
        // Conversation: the turns the ledger recorded, read-only, then the same offer beneath them.
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.",
            "You | " + FirstFollowUp + " | Claude reported a successful turn", "Claude Code | Controlled reply 2.",
            Section, Offer, LedgerNote, ResumeButton
        }, Thread(chat.Window));
        // The message box stays, and says what its button does (8 December).
        Assert.Equal((true, ResumeAndSendButton, EndedResumeStatus), Box(chat.Window) is var box ? (box.Shown, box.Button, box.Status) : default);

        Click(chat.Window, "ResumeOwnedChat");
        await chat.UntilAsync(() => chat.Owner.ChatResume(session)?.State == ChatResumeState.Ready, "the continued process accepted input");

        // Claude Code was started with its own resume mechanism for exactly the saved native session, and nothing else changed.
        var launches = chat.Launches();
        Assert.Equal(2, launches.Length);
        Assert.Equal(chat.ExpectedLaunch(["--resume", ControlledOwnedClaudeChild.NativeSession], launch: 1), launches[1]);
        Assert.Equal(ControlledOwnedClaudeChild.NativeSession, chat.Journal("resumed").Single().GetProperty("session").GetString());

        // The reply box is usable again. The screen says what was started, not that anything is remembered.
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.",
            "You | " + FirstFollowUp + " | Claude reported a successful turn", "Claude Code | Controlled reply 2.",
            Marker, Section, Ready, Recall
        }, Thread(chat.Window));
        var input = Find<TextBox>(chat.Window, "OwnedFollowUpInput");
        Assert.True(input.IsEffectivelyVisible && input.IsEffectivelyEnabled);
        Assert.Equal("Ready", Find<TextBlock>(chat.Window, "ConversationStatus").Text);
        // Starting it sent nothing: the next message is the owner's.
        Assert.Equal(new[] { Brief, FirstFollowUp }, chat.Messages());
        var resumedAt = chat.Controller.Scene.Seq;

        await chat.SendAsync(AfterRestart);
        Assert.Equal(new[] { Brief, FirstFollowUp, AfterRestart }, chat.Messages());
        await chat.UntilAsync(() => chat.Owner.ChatResume(session)?.State == ChatResumeState.Confirmed, "Claude Code reported the saved session");
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.",
            "You | " + FirstFollowUp + " | Claude reported a successful turn", "Claude Code | Controlled reply 2.",
            Marker,
            "You | " + AfterRestart + " | Claude reported a successful turn", "Claude Code | Controlled reply after resume 1.",
            Section, Confirmed, Recall
        }, Thread(chat.Window));

        // The same ledger session: one session, one start, no end, no second delivery. Every new record is on that session.
        var scene = chat.Controller.Scene;
        Assert.Equal(session.Id, Assert.Single(scene.Sessions.Values).Id);
        Assert.Null(chat.Session.Ended);
        var records = chat.Controller.Document.Records;
        Assert.Single(records, record => record.Event.Kind == SceneKind.SessionStarted);
        Assert.DoesNotContain(records, record => record.Event.Kind == SceneKind.SessionEnded);
        Assert.Single(records, record => record.Event.Kind == SceneKind.TaskCreated);
        Assert.Equal(deliveries, scene.Deliveries.Select(delivery => delivery.Packet));
        Assert.Equal(new[] { session.Id, session.Id }, scene.SessionCommands.Values.Select(command => command.Session));
        var added = records.Where(record => record.Event.Seq > resumedAt).ToArray();
        Assert.Equal(new[]
        {
            "SessionCommandRequested/Applied", "HarnessObserved/RawOnly", "SessionCommandObserved/Applied",
            "SessionCommandObserved/Applied", "TurnEnded/Applied"
        }, added.Select(Row));
        Assert.All(added, record => Assert.Equal(session.Id, record.Event.Session ??
            record.Event.Payload.GetProperty("Session").GetProperty("id").GetString()));
        // The native session the continued process reported is the one the first process reported.
        Assert.Equal(new[] { ControlledOwnedClaudeChild.NativeSession }, records.Where(record => record.Event.Kind == SceneKind.HarnessObserved)
            .Select(record => record.Event.Payload.GetProperty("Cli").GetProperty("nativeSessionId").GetString()).Distinct());
        Assert.Equal(2, chat.Launches().Length);
    }

    [AvaloniaFact]
    public async Task AChatContinuedAfterTwoRestartsKeepsEveryTurnOnItsLedgerSessionAndNoFrameOrdinalIsUsedTwice()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        Click(chat.Window, "OpenConversationSession");
        await chat.SendAsync(FirstFollowUp);

        // Each process counts its frames from one. Two turns after the restart reach the ordinals the first process used.
        await chat.ReopenAsync();
        var session = chat.Session;
        await ResumeAsync(chat, session);
        await chat.SendAsync(AfterRestart);
        await chat.SendAsync(SecondAfterRestart);

        // Closing again leaves it open and offered again. The second continuation names the same saved session.
        await chat.ReopenAsync();
        Assert.Null(chat.Session.Ended);
        Assert.Equal(ChatResumeState.Available, chat.Owner.ChatResume(chat.Session)?.State);
        Assert.Equal(2, chat.Launches().Length);
        // The thread still shows where the first continuation began, although this run of the app made none.
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.",
            "You | " + FirstFollowUp + " | Claude reported a successful turn", "Claude Code | Controlled reply 2.",
            Marker,
            "You | " + AfterRestart + " | Claude reported a successful turn", "Claude Code | Controlled reply after resume 1.",
            "You | " + SecondAfterRestart + " | Claude reported a successful turn", "Claude Code | Controlled reply after resume 2.",
            Section, Offer, LedgerNote, ResumeButton
        }, Thread(chat.Window));
        SelectInInspector(chat, chat.Session);
        await ResumeAsync(chat, session);
        await chat.SendAsync(AfterSecondRestart);
        await chat.SendAsync(LookupAfterRestart);
        var launches = chat.Launches();
        Assert.Equal(3, launches.Length);
        Assert.Equal(chat.ExpectedLaunch(["--resume", ControlledOwnedClaudeChild.NativeSession], launch: 1), launches[1]);
        Assert.Equal(chat.ExpectedLaunch(["--resume", ControlledOwnedClaudeChild.NativeSession], launch: 2), launches[2]);
        Assert.Equal(new[] { Brief, FirstFollowUp, AfterRestart, SecondAfterRestart, AfterSecondRestart, LookupAfterRestart }, chat.Messages());

        // Every turn has its recorded result on the one ledger session, and the thread shows them in order.
        var scene = chat.Controller.Scene;
        Assert.Equal(session.Id, Assert.Single(scene.Sessions.Values).Id);
        Assert.Equal(Enumerable.Repeat(session.Id, 5), scene.SessionCommands.Values.Select(command => command.Session));
        Assert.Equal(5, scene.SessionCommandFacts.Count(fact => fact.Fact == SessionCommandEvent.TurnSucceeded));
        // The rule the second continuation looked up was delivered to that same session: one delivery more, not a copy of the first.
        var lookups = chat.Journal("lookup");
        Assert.Equal(new[] { false, false }, lookups.Select(lookup => lookup.GetProperty("error").GetBoolean()));
        Assert.Equal(new[] { session.Id, session.Id }, scene.Deliveries.Select(delivery => delivery.Session));
        Assert.Equal(2, scene.Deliveries.Select(delivery => delivery.Packet).Distinct().Count());
        var records = chat.Controller.Document.Records;
        Assert.Single(records, record => record.Event.Kind == SceneKind.SessionStarted);
        Assert.DoesNotContain(records, record => record.Event.Kind == SceneKind.SessionEnded);
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.",
            "You | " + FirstFollowUp + " | Claude reported a successful turn", "Claude Code | Controlled reply 2.",
            // The first continuation was made in an earlier run of the app. Its mark is read from the ledger's frames.
            Marker,
            "You | " + AfterRestart + " | Claude reported a successful turn", "Claude Code | Controlled reply after resume 1.",
            "You | " + SecondAfterRestart + " | Claude reported a successful turn", "Claude Code | Controlled reply after resume 2.",
            Marker,
            "You | " + AfterSecondRestart + " | Claude reported a successful turn", "Claude Code | Controlled reply after resume 1.",
            "You | " + LookupAfterRestart + " | Claude reported a successful turn", "Claude Code | Controlled reply after resume 2.",
            Section, Confirmed, Recall
        }, Thread(chat.Window));

        // Within the session one ordinal names one frame: the continued processes were numbered after the earlier ones.
        var commandFrames = records.Where(record => record.Event.Kind == SceneKind.SessionCommandObserved)
            .Select(record => record.Event.Payload.GetProperty("Native").GetProperty("ordinal").GetInt64()).ToArray();
        Assert.Equal(10, commandFrames.Length);
        Assert.Equal(commandFrames.Order(), commandFrames);
        Assert.Equal(commandFrames.Length, commandFrames.Distinct().Count());
        var cliFrames = records.Where(record => record.Event.Kind == SceneKind.HarnessObserved)
            .Select(record => record.Event.Payload.GetProperty("Cli")).ToArray();
        Assert.Equal(3, cliFrames.Select(frame => frame.GetProperty("run").GetString()).Distinct().Count());
        var ordinals = cliFrames.Select(frame => frame.GetProperty("ordinal").GetInt64()).ToArray();
        Assert.Equal(ordinals.Order(), ordinals);
        Assert.Equal(ordinals.Length, ordinals.Distinct().Count());

        // Ending it while its process runs closes it, as for any owned session.
        chat.Controller.SetView(ReplayView.Timeline);
        chat.Controller.Select(session.Id, InspectorTab.Inspector);
        Settle();
        Click(chat.Window, "EndOwnedSession");
        await chat.UntilAsync(() => chat.Session.Ended is not null &&
            !File.Exists(ClaudeChatResumeRecords.PathFor(chat.RunRoot, chat.Owner.Workspace, session.Id)), "the end and the exit were recorded");
        Assert.Null(chat.Owner.ChatResume(chat.Session));
        Assert.Equal(3, chat.Launches().Length);
    }

    /// <summary>
    /// The app is closed while Claude Code works on a message of a kept chat (8 December: before, the chat was locked for good).
    /// Constellate stops the process and records that it ended before a result was recorded, with why: it stopped it. Opened
    /// again, the chat says so plainly, offers Resume session, and can still be ended.
    /// </summary>
    [AvaloniaFact]
    public async Task AChatClosedInTheMiddleOfATurnSaysThatTurnHasNoReplyOffersResumeAndCanStillBeEnded()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        Click(chat.Window, "OpenConversationSession");
        chat.Control(ControlledOwnedClaudeChild.HoldFile(2));
        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = FirstFollowUp;
        Settle();
        Click(chat.Window, "SendOwnedFollowUp");
        await chat.UntilAsync(() => chat.Messages().Length == 2 &&
            chat.Controller.Scene.SessionCommandFacts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho), "the turn was under way");

        // The app is closed while Claude Code is working. The turn has no result; the ledger says its process ended first.
        await chat.ReopenAsync();
        var session = chat.Session;
        Assert.Null(session.Ended);
        var ended = Assert.Single(chat.Controller.Scene.SessionCommandFacts, fact => fact.Fact == SessionCommandEvent.ProcessEnded);
        Assert.Equal(SessionCommandEvent.EndedStopped, ended.Reason);
        Assert.DoesNotContain(chat.Controller.Scene.SessionCommandFacts, fact => fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed);
        Assert.Equal(ChatResumeState.Available, chat.Owner.ChatResume(session)?.State);
        Assert.True(chat.Owner.CanResumeChat(session));
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.",
            "You | " + FirstFollowUp + " | Delivered · No reply recorded · Constellate stopped Claude Code",
            Section, Offer, LedgerNote, Unanswered(SessionCommandEvent.EndedStopped), ResumeButton
        }, Thread(chat.Window));
        Assert.Equal((true, ResumeAndSendButton, EndedResumeStatus), Box(chat.Window) is var box ? (box.Shown, box.Button, box.Status) : default);
        Assert.Single(chat.Launches());

        // It can still be ended, without starting anything, and is then a closed session with its history.
        chat.Controller.SetView(ReplayView.Timeline);
        chat.Controller.Select(session.Id, InspectorTab.Inspector);
        Settle();
        Click(chat.Window, "EndKeptChat");
        await chat.UntilAsync(() => chat.Session.Ended is not null &&
            Find<TextBlock>(chat.Window, "OwnedSessionEndStatus").Text == KeptChatEnded, "the end request and the held exit were recorded");
        Assert.Null(chat.Owner.ChatResume(chat.Session));
        Assert.False(File.Exists(ClaudeChatResumeRecords.PathFor(chat.RunRoot, chat.Owner.Workspace, session.Id)));
        Assert.Single(chat.Launches());
    }

    /// <summary>
    /// The fresh-install walkthrough's locked chat (8 December): a kept chat's process ends while a message it was given has no
    /// result. The ledger takes that its process ended first, with what was seen of why (here it exited by itself), and no
    /// outcome of the turn. The chat says so in the message's caption and beside Resume session, and goes on in a new turn.
    /// </summary>
    [AvaloniaFact]
    public async Task AMessageWhoseProcessExitsFirstIsSaidPlainlyAndTheChatGoesOnInANewTurn()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var session = chat.Session;
        chat.Control(ControlledOwnedClaudeChild.ToolFramesFile);
        chat.Control(ControlledOwnedClaudeChild.HoldToolFile(2));
        Click(chat.Window, "OpenConversationSession");
        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = LookupAfterRestart;
        Settle();
        Click(chat.Window, "SendOwnedFollowUp");
        await chat.UntilAsync(() => chat.Controller.Scene.SessionCommandFacts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho) &&
            chat.Controller.ToolCalls.OpenFor(session.Id).Count == 1, "the message was echoed and its lookup is open");
        var message = Assert.Single(chat.Controller.Scene.SessionCommands.Values);

        // The process exits in the middle of the turn, with no result.
        chat.Control(ControlledOwnedClaudeChild.ExitToolFile(2));
        await chat.UntilAsync(() => chat.Owner.ChatResume(chat.Session)?.State == ChatResumeState.Available &&
            chat.Controller.Scene.SessionCommandFacts.Any(fact => fact.Fact == SessionCommandEvent.ProcessEnded), "its end was recorded");
        var facts = chat.Controller.Scene.SessionCommandFacts.Where(fact => fact.Id == message.Id).ToArray();
        Assert.Equal(new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.ProcessEnded }, facts.Select(fact => fact.Fact));
        Assert.Equal(SessionCommandEvent.EndedExited, facts[1].Reason);
        Assert.Equal(chat.HeldExit(session), facts[1].At);
        Assert.Null(chat.Session.Ended);
        Assert.Equal(2, Assert.Single(chat.Journal("exit-with-tool-open")).GetProperty("turn").GetInt32());

        // Said plainly, where the message is and where the chat is continued.
        SelectInInspector(chat, chat.Session);
        Click(chat.Window, "OpenConversationSession");
        var thread = Thread(chat.Window);
        Assert.Contains("You | " + LookupAfterRestart + " | Delivered · No reply recorded · Claude Code’s process exited", thread);
        Assert.Equal(new[] { Section, Offer, LedgerNote, Unanswered(SessionCommandEvent.EndedExited), ResumeButton },
            thread.SkipWhile(row => row != Section));
        Assert.Equal("Claude Code’s process exited before a result was recorded", SessionCommandPresentation.Fact(facts[1]));

        // The chat goes on: Resume session starts Claude Code again, and the next message has its reply.
        SelectInInspector(chat, chat.Session);
        await ResumeAsync(chat, chat.Session);
        await chat.SendAsync(AfterRestart);
        thread = Thread(chat.Window);
        Assert.Contains("You | " + AfterRestart + " | Claude reported a successful turn", thread);
        Assert.Contains("Claude Code | Controlled reply after resume 1.", thread);
        Assert.Equal(2, chat.Launches().Length);
    }

    /// <summary>
    /// A message the ledger holds for a kept chat with no outcome, sent before the exit of the chat's last process that the private
    /// record holds, as in a store written before 8 December or when the end could not be recorded: Resume session is offered
    /// with that said, records at that exit that the process ended first, and the chat goes on. A message saved after that exit
    /// cannot have been given to it: the chat is held, and says why.
    /// </summary>
    [AvaloniaFact]
    public async Task AnEarlierMessageWithNoOutcomeIsEndedAtTheHeldExitWhenResumedAndALaterOneHoldsTheChat()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var session = chat.Session;
        const string Saved = "Saved as its process ended.";
        var early = Host(chat.Owner).WorkspaceTasks.CaptureFollowUp(session.Task!, session.Id, Saved);
        var capturedBy = DateTimeOffset.UtcNow;

        // The app is closed; the process is stopped with nothing outstanding. The request is saved afterwards, with its own time.
        await chat.ReopenAsync();
        var exited = chat.HeldExit(session);
        Assert.True(capturedBy < exited);
        await Host(chat.Owner).WorkspaceTasks.SaveSessionCommandAsync(early, ct);
        await chat.UntilAsync(() => chat.Controller.Scene.SessionCommands.ContainsKey(early.Id), "the request was recorded");
        Assert.Equal(ChatResumeState.Available, chat.Owner.ChatResume(chat.Session)?.State);
        Click(chat.Window, "OpenConversationSession");
        var thread = Thread(chat.Window);
        Assert.Contains("You | " + Saved + " | Requested · delivery unconfirmed", thread);
        Assert.Equal(new[] { Section, Offer, LedgerNote, ChatResumePresentation.EndedEarlier(exited), ResumeButton },
            thread.SkipWhile(row => row != Section));
        // It does not claim the message was delivered: "sent to, or saved for", as the contract says (8 December).
        Assert.StartsWith("A message for this chat has no reply: the Claude Code process it was sent to, or saved for, exited ",
            ChatResumePresentation.EndedEarlier(exited), StringComparison.Ordinal);

        SelectInInspector(chat, chat.Session);
        await ResumeAsync(chat, chat.Session);
        await chat.UntilAsync(() => chat.Controller.Scene.SessionCommandFacts.Any(fact => fact.Id == early.Id), "the earlier message's end was recorded");
        var ended = Assert.Single(chat.Controller.Scene.SessionCommandFacts, fact => fact.Id == early.Id);
        Assert.Equal((SessionCommandEvent.ProcessEnded, exited, (string?)null), (ended.Fact, ended.At, ended.Reason));
        await chat.SendAsync(AfterRestart);
        thread = Thread(chat.Window);
        Assert.Contains("You | " + Saved + " | No reply recorded · Claude Code’s process ended", thread);
        Assert.Contains("You | " + AfterRestart + " | Claude reported a successful turn", thread);

        // Closed again; a request saved after that exit was never given to any process the record knows of.
        await chat.ReopenAsync();
        await Host(chat.Owner).WorkspaceTasks.SaveSessionCommandAsync(
            Host(chat.Owner).WorkspaceTasks.CaptureFollowUp(session.Task!, session.Id, "Saved after the exit."), ct);
        await chat.UntilAsync(() => chat.Controller.Scene.SessionCommands.Count == 3, "the late request was recorded");
        Assert.Equal(ChatResumeState.Blocked, chat.Owner.ChatResume(chat.Session)?.State);
        Assert.False(chat.Owner.CanResumeChat(chat.Session));
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal(new[] { Section, Blocked }, Thread(chat.Window).SkipWhile(row => row != Section));
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "ResumeOwnedChat");
        Assert.Equal(2, chat.Launches().Length);
    }

    /// <summary>
    /// Finding 10 of the fresh-install walkthrough (8 December): "after there was no chat section where I or you could talk to it".
    /// Once a kept chat's process has ended the message box stays; its button says Resume and send before it is pressed, and one
    /// press starts Claude Code again on the saved chat and sends the words as the next turn. They leave the box when the turn takes them.
    /// </summary>
    [AvaloniaFact]
    public async Task AfterItsProcessEndedTheBoxStaysAndResumeAndSendContinuesTheKeptChatWithTheMessage()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        await chat.ReopenAsync();
        var session = chat.Session;
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal((true, ResumeAndSendButton, false, EndedResumeStatus), Box(chat.Window));
        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = AfterRestart;
        Settle();
        Assert.True(Box(chat.Window).Enabled);
        // Typing starts nothing.
        Assert.Single(chat.Launches());

        Click(chat.Window, "SendOwnedFollowUp");
        // While Claude Code starts, the button cannot be pressed again: never a second process for the chat.
        Assert.False(Box(chat.Window).Enabled);
        await chat.UntilAsync(() => chat.Controller.Scene.SessionCommandFacts.Any(fact => fact.Fact == SessionCommandEvent.TurnSucceeded) &&
            chat.Controller.Document.Records.Count(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id) == 2 &&
            Box(chat.Window).Status == "Ready", "the message was the continued chat's next turn and was answered");
        Assert.Equal(chat.ExpectedLaunch(["--resume", ControlledOwnedClaudeChild.NativeSession], launch: 1), Assert.Single(chat.Launches()[1..]));
        Assert.Equal(new[] { Brief, AfterRestart }, chat.Messages());
        Assert.Equal(session.Id, Assert.Single(chat.Controller.Scene.SessionCommands.Values).Session);
        Assert.Equal(session.Id, Assert.Single(chat.Controller.Scene.Sessions.Values).Id);
        var thread = Thread(chat.Window);
        Assert.Contains("You | " + AfterRestart + " | Claude reported a successful turn", thread);
        Assert.Contains("Claude Code | Controlled reply after resume 1.", thread);
        Assert.Equal((true, ChatBoxPresentation.Send, false, "Ready"), Box(chat.Window));
        Assert.Equal("", Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text ?? "");
    }

    /// <summary>
    /// A session whose process has ended and whose chat was not kept (here the owner ended it): the box starts a session on the same
    /// task with the words as that session's instruction, launched as the ended one was, and the Conversation follows it.
    /// </summary>
    [AvaloniaFact]
    public async Task ASessionWithNoProcessStartsASessionOnItsTaskWithTheMessageAsItsInstruction()
    {
        const string Instruction = "Look the rule up once more for this task.";
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: false);
        var first = chat.Session;
        Click(chat.Window, "EndOwnedSession");
        await chat.UntilAsync(() => chat.Session.Ended is not null, "the owner's end was recorded");
        SelectInInspector(chat, chat.Session);
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal((true, StartAndSendButton, false, "This session was ended. " + StartOffer + " (Sonnet · shared rules only)."), Box(chat.Window));
        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = Instruction;
        Settle();
        Click(chat.Window, "SendOwnedFollowUp");
        await chat.UntilAsync(() => chat.Controller.Scene.Sessions.Count == 2 && chat.Controller.Document.Records.Any(record =>
            record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == chat.Session.Id), "the new session answered its instruction");

        var second = chat.Session;
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(first.Task, second.Task);
        Assert.Equal(Instruction, chat.Controller.Scene.TaskContinuations[second.Id].Instruction);
        Assert.Equal(new[] { Brief, Instruction }, chat.Messages());
        // Launched as the first was: rules only, the chat not kept.
        Assert.Equal(chat.ExpectedLaunch(["--no-session-persistence"], launch: 1), Assert.Single(chat.Launches()[1..]));
        // The Conversation went with the words to the new session.
        await chat.UntilAsync(() => Thread(chat.Window).Contains("Claude Code | Controlled reply 1."), "the new session's reply is shown");
        Assert.Equal(new[] { "Task brief | " + Brief, "You · instruction for this session | " + Instruction, "Claude Code | Controlled reply 1." },
            Thread(chat.Window).Take(3));
        Assert.Equal((true, ChatBoxPresentation.Send), Box(chat.Window) is var box ? (box.Shown, box.Button) : default);
        // The first session's box let the words go once the new session's first turn had them.
        Click(chat.Window, "SwitchConversationSession");
        var option = chat.Window.GetLogicalDescendants().OfType<Button>().Single(button =>
            Caption(button) is { } text && text.Contains(ReplayTime.Format(first.Started), StringComparison.Ordinal) && text.Contains("Coding 1", StringComparison.Ordinal));
        option.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
        Assert.Equal("Task brief | " + Brief, Thread(chat.Window)[0]);
        Assert.Equal("", Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text ?? "");
    }

    /// <summary>A session the box asked for that never starts: the words go back to the box they were typed in, which says so.</summary>
    [AvaloniaFact]
    public async Task WhenTheNewSessionCannotStartTheWordsStayInTheBoxTheyWereTypedIn()
    {
        const string Instruction = "Words that must not be lost.";
        var ct = TestContext.Current.CancellationToken;
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: false);
        Click(chat.Window, "EndOwnedSession");
        await chat.UntilAsync(() => chat.Session.Ended is not null, "the owner's end was recorded");
        var first = chat.Session;
        var ledger = chat.Ledger();
        SelectInInspector(chat, first);
        Click(chat.Window, "OpenConversationSession");
        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = Instruction;
        Settle();
        // The checkout no longer names this workspace: the launch is refused before any process starts.
        var identity = Path.Combine(chat.Repository, ".relate", "workspace.identity");
        var original = await File.ReadAllTextAsync(identity, ct);
        await File.WriteAllTextAsync(identity, "live:" + Guid.NewGuid().ToString("N"), ct);
        Click(chat.Window, "SendOwnedFollowUp");
        await chat.UntilAsync(() => Box(chat.Window).Status?.StartsWith(ChatBoxPresentation.StartNotStarted, StringComparison.Ordinal) == true,
            "the box said the new session did not start");
        await File.WriteAllTextAsync(identity, original, ct);
        Assert.Equal("Task brief | " + Brief, Thread(chat.Window)[0]);
        Assert.Equal(Instruction, Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text);
        Assert.Equal((true, StartAndSendButton, true), Box(chat.Window) is var box ? (box.Shown, box.Button, box.Enabled) : default);
        Assert.Single(chat.Launches());
        Assert.Equal(ledger, chat.Ledger());
        Assert.Single(chat.Controller.Scene.Sessions);
    }

    /// <summary>
    /// Finding 11 (8 December): "the chat loaded late and at the start it was not loading". Before a session's start is recorded, the
    /// Conversation shows its brief at once, says whether it is saved, and says what it waits for, with the seconds; with none chosen
    /// it shows that session rather than a list. The state is the one the app holds while a launch has not yet recorded its start.
    /// </summary>
    [AvaloniaFact]
    public async Task BeforeItsStartIsRecordedTheConversationShowsTheBriefAndWhatItWaitsFor()
    {
        const string Words = "Build the cooking page, then its tests.";
        await using var chat = await Chat.OpenAsync(output);
        var owner = chat.Owner;
        var request = new OwnedBriefRequest(Host(owner).WorkspaceTasks.Capture(Words), ClaudeBriefModel.Sonnet);
        var launch = new TaskCompletionSource<OwnedBriefOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        SetField(owner, "startingBrief", (request, System.Diagnostics.Stopwatch.GetTimestamp() - System.Diagnostics.Stopwatch.Frequency * 12));
        SetField(owner, "latestBrief", launch.Task);
        try
        {
            // Where Start a session leaves the window: the Timeline; the owner looks at the Conversation.
            chat.Controller.SetView(ReplayView.Timeline);
            chat.Controller.SetTab(InspectorTab.Conversation);
            Settle();
            Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == "Choose a session");
            Assert.Equal("Claude Code · new session · starting", Find<TextBlock>(chat.Window, "ConversationSessionLabel").Text);
            var thread = Thread(chat.Window);
            Assert.Equal(2, thread.Length);
            Assert.Equal("Task brief | " + Words + " | Saving…", thread[0]);
            Assert.Matches(@"^Starting Claude Code… (1[2-9]|[2-9]\d) s$", thread[1]);
            Assert.Equal((true, ChatBoxPresentation.Send, false, ChatBoxPresentation.Starting), Box(chat.Window));
        }
        finally
        {
            launch.SetException(new OwnedProcessNotStartedException(new IOException("not launched")));
            Settle();
        }
        Assert.Null(owner.Starting);
    }

    /// <summary>With no session chosen, a live window's Conversation shows the newest session that has no recorded end (8 December).</summary>
    [AvaloniaFact]
    public async Task WithNoSessionChosenTheConversationShowsTheNewestLiveSession()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        await chat.ReopenAsync();
        chat.Control(ControlledOwnedClaudeChild.NativeSessionFile, SecondNativeSession);
        await chat.StartSessionAsync(keepChat: true, SecondBrief);
        await chat.ReopenAsync();
        Assert.Equal(2, chat.Controller.Scene.Sessions.Count);
        chat.Controller.Select(null);
        chat.Controller.SetTab(InspectorTab.Conversation);
        Settle();
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == "Choose a session");
        Assert.Equal("Task brief | " + SecondBrief, Thread(chat.Window)[0]);
        Assert.Equal((true, ResumeAndSendButton), Box(chat.Window) is var box ? (box.Shown, box.Button) : default);
    }

    /// <summary>
    /// The first-run check (8 December): Resume pressed in the moment after a process ended, when the store already holds that a message
    /// of the chat ended with its process but the window has not yet taken it. The store refuses the same fact again; Resume treats
    /// that as done, records nothing twice, and the chat goes on.
    /// </summary>
    [AvaloniaFact]
    public async Task ResumePressedBeforeTheWindowTookAMessagesEndTreatsItAsDoneAndTheChatGoesOn()
    {
        const string Saved = "Saved as its process ended.";
        var ct = TestContext.Current.CancellationToken;
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var session = chat.Session;
        var early = Host(chat.Owner).WorkspaceTasks.CaptureFollowUp(session.Task!, session.Id, Saved);
        await chat.ReopenAsync();
        var exited = chat.HeldExit(session);
        await Host(chat.Owner).WorkspaceTasks.SaveSessionCommandAsync(early, ct);
        await chat.UntilAsync(() => chat.Controller.Scene.SessionCommands.ContainsKey(early.Id), "the request was recorded");
        Click(chat.Window, "OpenConversationSession");

        // The owner of the process recorded its end, with what it saw; the window's scene has not taken it when Resume is pressed.
        using (var scope = Host(chat.Owner).ReopenTaskSession(session.Task!, session.Id, ruleReadOnly: true))
            Task.Run(() => scope.RecordAsync(ClaudeBriefSession.ProcessEndedObservation(chat.Owner.Workspace, session.Id, early.Id, exited,
                SessionCommandEvent.EndedStopped), ct), ct).GetAwaiter().GetResult();
        Click(chat.Window, "ResumeOwnedChat");
        await chat.UntilAsync(() => chat.Owner.ChatResume(chat.Session)?.State == ChatResumeState.Ready, "the continued process accepted input");
        // Resume's own attempt to record the end came before its process started, so one read of the ledger now holds every fact
        // of it. The window takes them at its next read, which can come after the process is ready: on Linux it did (8 December).
        Assert.True(await chat.Owner.RefreshAsync(ct));
        Settle();
        var ended = Assert.Single(chat.Controller.Scene.SessionCommandFacts, fact => fact.Id == early.Id);
        Assert.Equal((SessionCommandEvent.ProcessEnded, exited, SessionCommandEvent.EndedStopped), (ended.Fact, ended.At, ended.Reason));
        await chat.SendAsync(AfterRestart);
        Assert.Contains("You | " + AfterRestart + " | Claude reported a successful turn", Thread(chat.Window));
        Assert.DoesNotContain(Named(chat.Window, "ChatResumeStatus"), text => text is Incomplete or IncompleteNotStarted);
        Assert.Equal(2, chat.Launches().Length);
    }

    private static void SetField(object owner, string name, object? value) =>
        owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(owner, value);

    private static MindHost Host(LiveWorkspaceSession owner) =>
        (MindHost)typeof(LiveWorkspaceSession).GetField("host", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner)!;

    [AvaloniaFact]
    public async Task AResumeThatFailsBeforeAnyProcessReportsSaysSoMarksNothingInTheThreadAndCanBeTriedAgain()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        await chat.ReopenAsync();
        var session = chat.Session;
        var ledger = chat.Ledger();
        var record = ClaudeChatResumeRecords.PathFor(chat.RunRoot, chat.Owner.Workspace, session.Id);

        // The checkout no longer names this workspace when the owner presses Resume session: the launch is refused before it starts.
        var identity = Path.Combine(chat.Repository, ".relate", "workspace.identity");
        var original = await File.ReadAllTextAsync(identity, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(identity, "live:" + Guid.NewGuid().ToString("N"), TestContext.Current.CancellationToken);
        Click(chat.Window, "OpenConversationSession");
        Click(chat.Window, "ResumeOwnedChat");
        await chat.UntilAsync(() => chat.Window.GetLogicalDescendants().OfType<TextBlock>()
            .Any(block => block.Name == "ChatResumeStatus" && block.Text == IncompleteNotStarted), "the failed resume was reported");
        await File.WriteAllTextAsync(identity, original, TestContext.Current.CancellationToken);

        // Nothing was started, the thread marks no continuation, the ledger and the record are what they were.
        Assert.Equal(new[]
        {
            // Nothing was launched, so it is known that Claude Code did not start (8 December).
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.", Section, Offer, LedgerNote, IncompleteNotStarted, ResumeButton
        }, Thread(chat.Window));
        Assert.Empty(chat.Owner.ChatContinuations(session.Id));
        Assert.Single(chat.Launches());
        Assert.Equal(ledger, chat.Ledger());
        Assert.True(File.Exists(record));
        Assert.Equal((true, ResumeAndSendButton, EndedResumeStatus), Box(chat.Window) is var box ? (box.Shown, box.Button, box.Status) : default);

        // The same chat is still offered, and the next attempt continues it.
        Assert.True(chat.Owner.CanResumeChat(session));
        Click(chat.Window, "ResumeOwnedChat");
        await chat.UntilAsync(() => chat.Owner.ChatResume(session)?.State == ChatResumeState.Ready, "the continued process accepted input");
        Assert.Equal(chat.ExpectedLaunch(["--resume", ControlledOwnedClaudeChild.NativeSession], launch: 1), chat.Launches()[1]);
        await chat.SendAsync(AfterRestart);
        Assert.Equal(ChatResumeState.Confirmed, chat.Owner.ChatResume(session)?.State);
        Assert.Equal(new[] { Brief, AfterRestart }, chat.Messages());
    }

    [AvaloniaFact]
    public async Task WithTwoKeptChatsResumeContinuesTheOneTheOwnerSelectedAndLeavesTheOtherAsItWas()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        await chat.ReopenAsync();
        // A second kept chat in the same workspace, whose Claude Code session has another native id.
        chat.Control(ControlledOwnedClaudeChild.NativeSessionFile, SecondNativeSession);
        await chat.StartSessionAsync(keepChat: true, SecondBrief);
        await chat.ReopenAsync();
        var sessions = chat.Controller.Scene.Sessions.Values.OrderBy(item => item.Started).ToArray();
        Assert.Equal(2, sessions.Length);
        var (first, second) = (sessions[0], sessions[1]);
        Assert.Equal(new[] { Brief, SecondBrief }, sessions.Select(item => chat.Controller.Scene.TaskBriefs[item.Task!]));
        Assert.All(sessions, item => Assert.Equal(ChatResumeState.Available, chat.Owner.ChatResume(item)?.State));
        Assert.Equal(2, Directory.GetFiles(Path.Combine(chat.RunRoot, ClaudeChatResumeRecords.Folder)).Length);

        // The owner selects the first one and resumes it.
        chat.Controller.Select(first.Id, InspectorTab.Inspector);
        Settle();
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal(first.Id, Find<Button>(chat.Window, "ResumeOwnedChat").Tag);
        Click(chat.Window, "ResumeOwnedChat");
        await chat.UntilAsync(() => chat.Owner.ChatResume(first)?.State == ChatResumeState.Ready, "the selected chat's process accepted input");
        var launches = chat.Launches();
        Assert.Equal(3, launches.Length);
        Assert.Equal(chat.ExpectedLaunch(["--resume", ControlledOwnedClaudeChild.NativeSession], launch: 2), launches[2]);
        Assert.DoesNotContain(SecondNativeSession, launches[2]);
        await chat.SendAsync(AfterRestart, first);
        Assert.Equal(ChatResumeState.Confirmed, chat.Owner.ChatResume(first)?.State);

        // The new turn is on the selected ledger session. The other chat has no new record, is still kept, and waits its turn.
        Assert.Equal(first.Id, Assert.Single(chat.Controller.Scene.SessionCommands.Values).Session);
        Assert.Equal(new[] { Brief, SecondBrief, AfterRestart }, chat.Messages());
        Assert.Equal(ChatResumeState.Available, chat.Owner.ChatResume(second)?.State);
        Assert.False(chat.Owner.CanResumeChat(second));
        chat.Controller.Select(second.Id, InspectorTab.Inspector);
        Settle();
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal(new[]
        {
            "Task brief | " + SecondBrief, "Claude Code | Controlled reply 1.", Section, Offer, LedgerNote, Busy, ResumeButton
        }, Thread(chat.Window));
        Assert.False(Find<Button>(chat.Window, "ResumeOwnedChat").IsEffectivelyEnabled);
        // The box keeps the words and says why it cannot send them yet; never a second process while one is open.
        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = SecondAfterRestart;
        Settle();
        Assert.Equal((true, ResumeAndSendButton, false, "Its Claude Code is not running. Another Claude Code session is open " +
            "here. Your message stays in the box until it ends."), Box(chat.Window) is var box ? (box.Shown, box.Button, box.Enabled, box.Status) : default);
        Assert.Equal(3, chat.Launches().Length);
    }

    [AvaloniaFact]
    public async Task ASessionTheOwnerEndedIsClosedKeepsItsHistoryAndIsNotOffered()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var session = chat.Session;
        var record = ClaudeChatResumeRecords.PathFor(chat.RunRoot, chat.Owner.Workspace, session.Id);
        Assert.True(File.Exists(record));

        Click(chat.Window, "EndOwnedSession");
        await chat.UntilAsync(() => chat.Session.Ended is not null && !File.Exists(record), "the end and the exit were recorded");
        await AssertClosedAsync();

        await chat.ReopenAsync();
        await AssertClosedAsync();
        Assert.Single(chat.Launches());

        async Task AssertClosedAsync()
        {
            var ended = chat.Session;
            var requested = chat.Controller.Scene.SessionEndRequests[ended.Id];
            Assert.NotNull(ended.Ended);
            Assert.False(File.Exists(record));
            Assert.Null(chat.Owner.ChatResume(ended));
            Assert.False(chat.Owner.CanResumeChat(ended));
            await Assert.ThrowsAsync<InvalidOperationException>(() => chat.Owner.ResumeChatAsync(ended, TestContext.Current.CancellationToken));
            chat.Controller.SetView(ReplayView.Timeline);
            chat.Controller.Select(ended.Id, InspectorTab.Inspector);
            Settle();
            Assert.Equal("End requested " + ReplayTime.Format(requested, seconds: true), Find<TextBlock>(chat.Window, "RecordedSessionEndRequest").Text);
            Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == Section);
            Click(chat.Window, "OpenConversationSession");
            // The recorded conversation is still there, it says that it is closed, and nothing offers to continue it.
            var thread = Thread(chat.Window);
            Assert.Equal(new[]
            {
                "Task brief | " + Brief, "Claude Code | Controlled reply 1.",
                "Session closed. End requested " + ReplayTime.Format(requested, seconds: true) + ". " + HistoryKept
            }, thread);
            Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "ResumeOwnedChat");
            // A closed session's box starts a session on its task (8 December); nothing continues this one.
            var box = Box(chat.Window);
            Assert.Equal((true, StartAndSendButton), (box.Shown, box.Button));
            Assert.StartsWith("This session was ended. " + StartOffer + " (Sonnet · shared rules only", box.Status, StringComparison.Ordinal);
        }
    }

    [AvaloniaFact]
    public async Task AKeptChatCanBeEndedWithoutStartingClaudeCodeAgainAndIsThenClosedWithItsLastObservedExit()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var path = ClaudeChatResumeRecords.PathFor(chat.RunRoot, chat.Owner.Workspace, chat.Session.Id);
        await chat.ReopenAsync();
        var session = chat.Session;
        Assert.Null(session.Ended);

        // Closing the app held the observed exit of the process in the private record. The ledger has no end for the open chat.
        DateTimeOffset heldExit;
        using (var record = JsonDocument.Parse(await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken)))
        {
            heldExit = record.RootElement.GetProperty("lastExitAt").GetDateTimeOffset();
            Assert.Equal(0, record.RootElement.GetProperty("lastExitCode").GetInt32());
        }
        Assert.True(chat.Owner.CanEndKeptChat(session));
        Assert.Equal("End Session", Caption(Find<Button>(chat.Window, "EndKeptChat")));
        Click(chat.Window, "EndKeptChat");
        await chat.UntilAsync(() => chat.Session.Ended is not null && !File.Exists(path) &&
            Find<TextBlock>(chat.Window, "OwnedSessionEndStatus").Text == KeptChatEnded,
            "the end request and the held exit were recorded");

        // The owner's request, then the exit that was observed when the app closed. No process was started for it.
        Assert.Equal(new[] { "SessionEndRequested/Applied", "SessionEnded/Applied" }, chat.Ledger().TakeLast(2));
        var exit = chat.Controller.Document.Records[^1].Event;
        Assert.Equal(heldExit, exit.At);
        Assert.Equal(heldExit, chat.Session.Ended);
        Assert.Equal(("owned-cli-exit", 0), (exit.Payload.GetProperty("origin").GetString(), exit.Payload.GetProperty("exitCode").GetInt32()));
        Assert.Single(chat.Launches());
        Assert.Null(chat.Owner.ChatResume(chat.Session));
        Assert.False(chat.Owner.CanEndKeptChat(chat.Session));
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Button>(), button => button.Name is "EndKeptChat" or "ResumeOwnedChat");
        Click(chat.Window, "OpenConversationSession");
        var requested = chat.Controller.Scene.SessionEndRequests[session.Id];
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.",
            "Session closed. End requested " + ReplayTime.Format(requested, seconds: true) + ". " + HistoryKept
        }, Thread(chat.Window));

        await chat.ReopenAsync();
        Assert.Null(chat.Owner.ChatResume(chat.Session));
        Assert.Single(chat.Launches());
    }

    [AvaloniaFact]
    public async Task AResumeThatClaudeCodeRefusesIsSaidPlainlyAndNoFreshChatIsStartedInItsPlace()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var record = ClaudeChatResumeRecords.PathFor(chat.RunRoot, chat.Owner.Workspace, chat.Session.Id);
        chat.Control(ControlledOwnedClaudeChild.RefuseResumeFile);
        await chat.ReopenAsync();
        var session = chat.Session;
        Assert.Null(session.Ended);
        Click(chat.Window, "OpenConversationSession");
        Click(chat.Window, "ResumeOwnedChat");
        await chat.UntilAsync(() => chat.Owner.ChatResume(session)?.State == ChatResumeState.Refused && chat.Session.Ended is not null,
            "the refusal and the exit were recorded");

        // Said plainly, with what was observed, under the recorded turns. No reply box, nothing to press.
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.", Section, Refused, RefusedByExit, HistoryKept
        }, Thread(chat.Window));
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "ResumeOwnedChat");
        // The box offers a new session on the task instead, never a fresh chat in the refused one's place (8 December).
        Assert.Equal((true, StartAndSendButton), Box(chat.Window) is var box ? (box.Shown, box.Button) : default);
        Assert.StartsWith("Claude Code did not resume this chat. " + StartOffer, Box(chat.Window).Status, StringComparison.Ordinal);
        Assert.False(chat.Owner.CanResumeChat(chat.Session));

        // One attempt, with the resume argument, and it was the last process: nothing was started in its place.
        await chat.QuietAsync();
        var launches = chat.Launches();
        Assert.Equal(2, launches.Length);
        Assert.Equal(chat.ExpectedLaunch(["--resume", ControlledOwnedClaudeChild.NativeSession], launch: 1), launches[1]);
        Assert.Equal(ControlledOwnedClaudeChild.NativeSession, chat.Journal("resume-refused").Single().GetProperty("session").GetString());
        Assert.Equal(new[] { Brief }, chat.Messages());
        Assert.Empty(chat.Journal("resumed"));

        // Still one ledger session, now closed by the observed exit of that attempt. Its record is gone.
        var records = chat.Controller.Document.Records;
        Assert.Equal(session.Id, Assert.Single(chat.Controller.Scene.Sessions.Values).Id);
        Assert.Single(records, item => item.Event.Kind == SceneKind.SessionStarted);
        Assert.Single(records, item => item.Event.Kind == SceneKind.TaskCreated);
        var exit = Assert.Single(records, item => item.Event.Kind == SceneKind.SessionEnded).Event.Payload;
        Assert.Equal(("owned-cli-exit", 1), (exit.GetProperty("origin").GetString(), exit.GetProperty("exitCode").GetInt32()));
        Assert.Empty(chat.Controller.Scene.SessionCommands);
        Assert.False(File.Exists(record));

        // After another restart it is a closed session with its history, and it is not offered again.
        await chat.ReopenAsync();
        Assert.Null(chat.Owner.ChatResume(chat.Session));
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal(new[] { "Task brief | " + Brief, "Claude Code | Controlled reply 1." }, Thread(chat.Window));
        Assert.Equal(2, chat.Launches().Length);
    }

    [AvaloniaFact]
    public async Task AContinuedProcessThatOpensAnotherSessionIsStoppedAndItsReplyIsNotRecordedUnderTheOldSession()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        chat.Control(ControlledOwnedClaudeChild.ResumeOtherSessionFile);
        await chat.ReopenAsync();
        var session = chat.Session;
        Click(chat.Window, "OpenConversationSession");
        Click(chat.Window, "ResumeOwnedChat");
        await chat.UntilAsync(() => chat.Owner.ChatResume(session)?.State == ChatResumeState.Ready, "the continued process accepted input");

        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = AfterRestart;
        Settle();
        Click(chat.Window, "SendOwnedFollowUp");
        await chat.UntilAsync(() => chat.Owner.ChatResume(session)?.State == ChatResumeState.Refused && chat.Session.Ended is not null,
            "the other session was refused and the exit was recorded");
        // The refusal shows once the process's run has returned, after it recorded the message's end; the window may have read the
        // ledger last between the session's end and the message's (8 December, on Windows). One read now holds both.
        Assert.True(await chat.Owner.RefreshAsync(TestContext.Current.CancellationToken));
        Settle();

        // The owner's message was requested, and its process ended before a result was recorded: that is all the ledger says
        // about it (8 December). No reply was taken from the other session, and no echo either.
        var ended = Assert.Single(chat.Controller.Scene.SessionCommandFacts);
        Assert.Equal(SessionCommandEvent.ProcessEnded, ended.Fact);
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.",
            "You | " + AfterRestart + " | " + SessionCommandPresentation.NoReply(ended.Reason),
            Section, Refused, RefusedByOtherSession, HistoryKept
        }, Thread(chat.Window));
        var records = chat.Controller.Document.Records;
        Assert.Equal(new[] { ControlledOwnedClaudeChild.NativeSession }, records.Where(item => item.Event.Kind == SceneKind.HarnessObserved)
            .Select(item => item.Event.Payload.GetProperty("Cli").GetProperty("nativeSessionId").GetString()).Distinct());
        Assert.Single(records, item => item.Event.Kind == SceneKind.TurnEnded);
        Assert.Equal(session.Id, Assert.Single(chat.Controller.Scene.Sessions.Values).Id);
        Assert.Equal((true, StartAndSendButton), Box(chat.Window) is var box ? (box.Shown, box.Button) : default);
        Assert.Equal(2, chat.Launches().Length);
    }

    [AvaloniaFact]
    public async Task ARefusalBeforeTheBridgeStartsRecordsNoEndKeepsThePrivateRecordAndSaysTheEndIsNotConfirmed()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var path = ClaudeChatResumeRecords.PathFor(chat.RunRoot, chat.Owner.Workspace, chat.Session.Id);
        // Claude Code refuses before it has started the bridge of its MCP configuration. Which comes first in the real
        // client is not established; in this order the launcher cannot confirm the cleanup of the process.
        chat.Control(ControlledOwnedClaudeChild.RefuseResumeFile);
        chat.Control(ControlledOwnedClaudeChild.RefuseBeforeBridgeFile);
        await chat.ReopenAsync();
        var session = chat.Session;
        var ledger = chat.Ledger();
        Click(chat.Window, "OpenConversationSession");
        chat.UnconfirmedCleanupExpected = true;
        Click(chat.Window, "ResumeOwnedChat");
        await chat.UntilAsync(() => chat.Owner.ChatResume(session)?.State == ChatResumeState.Refused &&
            chat.Record(session).GetProperty("resumeRefused").GetBoolean(), "the refusal was observed and noted");
        await chat.QuietAsync();

        // The thread says what was observed, and that the end is not confirmed. Nothing offers to continue.
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.", Section, Refused, RefusedByExit + CleanupUnconfirmed,
            EndUnconfirmed, HistoryKept
        }, Thread(chat.Window));
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "ResumeOwnedChat");
        // No session starts in this run of the app: the box says so and keeps the words.
        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = AfterRestart;
        Settle();
        Assert.Equal((true, StartAndSendButton, false, "Claude Code did not resume this chat. Claude Code cleanup is unconfirmed, so no session " +
            "starts in this run of the app. Your message stays in the box."), Box(chat.Window) is var box ? (box.Shown, box.Button, box.Enabled, box.Status) : default);
        Find<TextBox>(chat.Window, "OwnedFollowUpInput").Text = "";

        // The ledger has no end for the session and nothing else new: an exit whose cleanup is unconfirmed is not a session end.
        Assert.Equal(ledger, chat.Ledger());
        Assert.Null(chat.Session.Ended);

        // The private record is kept, with what is known: the exit that was seen, that it is unsettled, and the refusal.
        Assert.True(File.Exists(path));
        var record = chat.Record(session);
        Assert.True(HoldsUnsettledExit(chat, session));
        Assert.Equal(1, record.GetProperty("lastExitCode").GetInt32());
        Assert.True(record.GetProperty("resumeRefused").GetBoolean());
        Assert.False(chat.Owner.CanResumeChat(session));
        Assert.False(chat.Owner.CanEndKeptChat(session));
        await Assert.ThrowsAsync<InvalidOperationException>(() => chat.Owner.ResumeChatAsync(session, TestContext.Current.CancellationToken));

        // The Inspector shows the exit that was seen and why End Session is missing.
        SelectInInspector(chat, session);
        Assert.Equal(new[] { LastExitUnconfirmed(record) }, After(chat.Window, "OwnedSessionBrief", 1));
        Assert.Equal(new[] { NoKeptChatEnd }, Named(chat.Window, "KeptChatNoEnd"));
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Button>(),
            button => button.Name is "EndKeptChat" or "EndOwnedSession" or "ResumeOwnedChat");
        Assert.Equal(2, chat.Launches().Length);
        Assert.Equal(new[] { Brief }, chat.Messages());

        // After the app is closed and opened again the chat is still not offered, and it still says that its end is not confirmed.
        await chat.ReopenAsync(cleanupUnconfirmed: true);
        var reopened = chat.Session;
        Assert.Null(reopened.Ended);
        Assert.Equal(ledger, chat.Ledger());
        Assert.True(File.Exists(path));
        Assert.Equal(ChatResumeState.Refused, chat.Owner.ChatResume(reopened)?.State);
        Assert.False(chat.Owner.CanResumeChat(reopened));
        Assert.False(chat.Owner.CanEndKeptChat(reopened));
        Assert.Equal(new[] { LastExitUnconfirmed(record) }, After(chat.Window, "OwnedSessionBrief", 1));
        Assert.Equal(new[] { NoKeptChatEnd }, Named(chat.Window, "KeptChatNoEnd"));
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal(new[]
        {
            "Task brief | " + Brief, "Claude Code | Controlled reply 1.", Section, Refused, RefusedEarlier, EndUnconfirmed, HistoryKept
        }, Thread(chat.Window));
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Button>(),
            button => button.Name is "EndKeptChat" or "EndOwnedSession" or "ResumeOwnedChat");
        Assert.Equal(2, chat.Launches().Length);
    }

    [AvaloniaFact]
    public async Task EndSessionRightAfterResumeKeepsTheRecordSaysTheExitIsUnconfirmedAndOnlyASettledExitBecomesTheEnd()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var path = ClaudeChatResumeRecords.PathFor(chat.RunRoot, chat.Owner.Workspace, chat.Session.Id);
        await chat.ReopenAsync();
        var session = chat.Session;
        await ResumeAsync(chat, session);

        // The owner ends the chat before sending anything. This stand-in starts its bridge with its first message, so the
        // continued process exits without a bridge ever being seen, and the launcher cannot confirm its cleanup.
        SelectInInspector(chat, session);
        chat.UnconfirmedCleanupExpected = true;
        Click(chat.Window, "EndOwnedSession");
        await chat.UntilAsync(() => Named(chat.Window, "OwnedSessionEndStatus").SequenceEqual([EndRequestedExitUnconfirmed]) &&
            HoldsUnsettledExit(chat, session), "the end request was recorded and the unsettled exit was noted");
        await chat.QuietAsync();

        await AssertEndRequestedWithoutAnEndAsync();
        Assert.Equal(new[] { EndRequestedExitUnconfirmed }, Named(chat.Window, "OwnedSessionEndStatus"));

        // After a restart it is the same: asked to end, no end in the ledger, the record still there, and nothing to resume.
        await chat.ReopenAsync(cleanupUnconfirmed: true);
        await AssertEndRequestedWithoutAnEndAsync();
        Click(chat.Window, "OpenConversationSession");
        Assert.Equal(new[] { "Task brief | " + Brief, "Claude Code | Controlled reply 1." }, Thread(chat.Window));
        // Asked to end: nothing continues it; the box starts a session on its task.
        Assert.Equal((true, StartAndSendButton), Box(chat.Window) is var box ? (box.Shown, box.Button) : default);

        // The same state with a settled exit is what an End Session leaves when the exit settled and only its record in the
        // ledger failed. No test can make the ledger fail there, so the record is rewritten by hand to hold the exit as
        // settled. End Session is then offered, records that exit, and asks for no second end request.
        var held = chat.Record(chat.Session);
        await chat.ReopenAsync(whileClosed: () => File.WriteAllText(path,
            File.ReadAllText(path).Replace("\"lastExitUnsettled\":true", "\"lastExitUnsettled\":false", StringComparison.Ordinal)));
        var settled = chat.Session;
        Assert.False(chat.Record(settled).GetProperty("lastExitUnsettled").GetBoolean());
        Assert.Null(chat.Owner.ChatResume(settled));
        Assert.True(chat.Owner.CanEndKeptChat(settled));
        Assert.Equal(new[]
        {
            "Last Claude Code process exited " + ReplayTime.Format(held.GetProperty("lastExitAt").GetDateTimeOffset()) +
            ". That exit is not in the ledger. End Session records it."
        }, After(chat.Window, "OwnedSessionBrief", 1));
        Assert.Empty(Named(chat.Window, "KeptChatNoEnd"));
        Click(chat.Window, "EndKeptChat");
        await chat.UntilAsync(() => chat.Session.Ended is not null && !File.Exists(path) &&
            Named(chat.Window, "OwnedSessionEndStatus").SequenceEqual([KeptChatEnded]), "the held exit was recorded");
        Assert.Single(chat.Ledger(), row => row == "SessionEndRequested/Applied");
        Assert.Equal("SessionEnded/Applied", chat.Ledger().Last());
        var exit = chat.Controller.Document.Records[^1].Event;
        Assert.Equal(held.GetProperty("lastExitAt").GetDateTimeOffset(), exit.At);
        Assert.Equal(("owned-cli-exit", held.GetProperty("lastExitCode").GetInt32()),
            (exit.Payload.GetProperty("origin").GetString(), exit.Payload.GetProperty("exitCode").GetInt32()));
        Assert.False(chat.Owner.CanEndKeptChat(chat.Session));
        Assert.Equal(2, chat.Launches().Length);

        async Task AssertEndRequestedWithoutAnEndAsync()
        {
            var current = chat.Session;
            var requested = chat.Controller.Scene.SessionEndRequests[current.Id];
            Assert.Null(current.Ended);
            Assert.Equal("SessionEndRequested/Applied", chat.Ledger().Last());
            Assert.DoesNotContain(chat.Ledger(), row => row.StartsWith("SessionEnded", StringComparison.Ordinal));
            Assert.True(File.Exists(path));
            Assert.True(HoldsUnsettledExit(chat, current));
            Assert.False(chat.Record(current).GetProperty("resumeRefused").GetBoolean());
            Assert.Null(chat.Owner.ChatResume(current));
            Assert.False(chat.Owner.CanResumeChat(current));
            Assert.False(chat.Owner.CanEndKeptChat(current));
            await Assert.ThrowsAsync<InvalidOperationException>(() => chat.Owner.ResumeChatAsync(current, TestContext.Current.CancellationToken));
            SelectInInspector(chat, current);
            Assert.Equal(new[] { LastExitUnconfirmed(chat.Record(current)) }, After(chat.Window, "OwnedSessionBrief", 1));
            Assert.Equal(new[] { "End requested " + ReplayTime.Format(requested, seconds: true) }, Named(chat.Window, "RecordedSessionEndRequest"));
            Assert.Equal(new[] { NoKeptChatEnd }, Named(chat.Window, "KeptChatNoEnd"));
            Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<TextBlock>(), block => block.Text == Section);
            Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Button>(),
                button => button.Name is "EndKeptChat" or "EndOwnedSession" or "ResumeOwnedChat");
            Assert.Equal(2, chat.Launches().Length);
            Assert.Equal(new[] { Brief }, chat.Messages());
        }
    }

    [AvaloniaFact]
    public async Task ClosingTheAppRightAfterResumeKeepsTheChatOfferedSaysTheExitIsUnconfirmedAndItCanBeContinuedAndEnded()
    {
        await using var chat = await Chat.OpenAsync(output);
        await chat.StartSessionAsync(keepChat: true);
        var path = ClaudeChatResumeRecords.PathFor(chat.RunRoot, chat.Owner.Workspace, chat.Session.Id);
        await chat.ReopenAsync();
        var session = chat.Session;
        var ledger = chat.Ledger();
        await ResumeAsync(chat, session);

        // The app is closed before any message is sent. The continued process exits without a bridge ever being seen, so
        // the closing app says that its cleanup was not confirmed.
        chat.UnconfirmedCleanupExpected = true;
        await chat.ReopenAsync(cleanupUnconfirmed: true);

        // The chat is open and offered as before. The record holds the exit that was seen, as unsettled, and nothing was recorded.
        var reopened = chat.Session;
        Assert.Null(reopened.Ended);
        Assert.Equal(ledger, chat.Ledger());
        Assert.True(HoldsUnsettledExit(chat, reopened));
        Assert.False(chat.Record(reopened).GetProperty("resumeRefused").GetBoolean());
        Assert.Equal(ChatResumeState.Available, chat.Owner.ChatResume(reopened)?.State);
        Assert.True(chat.Owner.CanResumeChat(reopened));
        // That exit cannot become the session's end, so End Session is not offered until a process runs again. The Inspector says so.
        Assert.False(chat.Owner.CanEndKeptChat(reopened));
        Assert.Equal(new[] { LastExitUnconfirmed(chat.Record(reopened)) }, After(chat.Window, "OwnedSessionBrief", 1));
        Assert.Equal(new[] { NoKeptChatEnd + " " + KeptChatEndAfterResume }, Named(chat.Window, "KeptChatNoEnd"));
        Assert.DoesNotContain(chat.Window.GetLogicalDescendants().OfType<Button>(), button => button.Name is "EndKeptChat" or "EndOwnedSession");
        Assert.Equal(2, chat.Launches().Length);

        // It is continued again, takes a turn on the same ledger session, and is then ended with a settled exit.
        await ResumeAsync(chat, reopened);
        Assert.Equal(3, chat.Launches().Length);
        await chat.SendAsync(AfterRestart);
        Assert.Equal(ChatResumeState.Confirmed, chat.Owner.ChatResume(reopened)?.State);
        Assert.Equal(new[] { Brief, AfterRestart }, chat.Messages());
        Assert.Equal(reopened.Id, Assert.Single(chat.Controller.Scene.Sessions.Values).Id);
        SelectInInspector(chat, reopened);
        Click(chat.Window, "EndOwnedSession");
        await chat.UntilAsync(() => chat.Session.Ended is not null && !File.Exists(path), "the end and the exit were recorded");
        Assert.Equal("SessionEnded/Applied", chat.Ledger().Last());
        Assert.Null(chat.Owner.ChatResume(chat.Session));
    }

    /// <summary>
    /// A kept chat's process stops while its call to read_decision is open, later the app is closed and opened again, and the
    /// chat is resumed. Nothing recorded ends the call: the chat is kept, so its exit is held privately. "Working" and the ring
    /// show only while this app runs the call's process, so once it has stopped the call reads "return not reported" and the
    /// hexagon has no ring, at the live moment: already when the process has exited and its run is still settling, in that app
    /// run, after it, and once a later process of the chat has been started, before that process reports anything.
    /// </summary>
    [AvaloniaFact]
    public async Task AKeptChatsOpenCallIsNotDrawnAtWorkOnceItsProcessHasStoppedNorAfterTheAppIsOpenedAgainOrTheChatResumed()
    {
        await using var chat = await Chat.OpenAsync(output);
        chat.Control(ControlledOwnedClaudeChild.ToolFramesFile);
        chat.Control(ControlledOwnedClaudeChild.HoldToolFile(1));
        Click(chat.Window, "StartOwnedSession");
        var form = Assert.Single(chat.Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
        Find<TextBox>(form, "OwnedSessionBriefInput").Text = Brief;
        Find<CheckBox>(form, "OwnedSessionRuleReadOnly").IsChecked = true;
        Find<CheckBox>(form, "OwnedSessionKeepChat").IsChecked = true;
        Settle();
        Click(form, "ConfirmOwnedSession");
        await chat.UntilAsync(() => chat.Controller.Scene.Sessions.Count == 1 &&
            chat.Controller.ToolCalls.OpenFor(chat.Session.Id).Count == 1, "the call to read_decision is open");
        var session = chat.Session;

        // While its own process runs, the call is open: the ring, the tool's name and "Working".
        var canvas = ShowAtWork(chat, session);
        Assert.Equal(new[] { session.Id }, canvas.WorkingSessions);
        Assert.Equal(new[] { "read_decision" }, canvas.VisibleWorkLabels);
        Assert.True(canvas.WorkRingTurns);
        Assert.Matches(@"^Working · read_decision since \d\d:\d\d:\d\d$", Assert.Single(Named(chat.Window, "ConversationToolCall")));

        // The process stops with the call open. Nothing is recorded that ends the call: by the record alone it could still be open.
        // Each time the owner reports a change after the exit, the call is not counted as running, also while the run of that
        // process is still settling (its input is closed, its task has not finished).
        var owner = chat.Owner;
        var open = Assert.Single(chat.Controller.ToolCalls.OpenFor(session.Id));
        Assert.True(owner.OwnedProcessRunning(open));
        var latestBrief = typeof(LiveWorkspaceSession).GetField("latestBrief", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var reports = new List<(bool Exited, bool Running, bool Settled)>();
        void Report()
        {
            var exited = chat.Journal("exit-with-tool-open").Length > 0;
            var running = owner.OwnedProcessRunning(open);
            var settled = ((Task?)latestBrief.GetValue(owner))?.IsCompleted != false;
            lock (reports) reports.Add((exited, running, settled));
        }
        owner.OwnedBriefActivityChanged += Report;
        try
        {
            chat.Control(ControlledOwnedClaudeChild.ExitToolFile(1));
            await chat.UntilAsync(() => chat.Owner.ChatResume(session)?.State == ChatResumeState.Available, "the process exited and the chat is kept");
        }
        finally { owner.OwnedBriefActivityChanged -= Report; }
        lock (reports)
        {
            Assert.Contains(reports, report => report.Exited && !report.Settled);
            Assert.DoesNotContain(reports, report => report.Exited && report.Running);
        }
        await chat.QuietAsync();
        var call = Assert.Single(chat.Controller.Scene.ToolCalls.For(session.Id));
        Assert.Equal((ToolCallProjection.ReadDecision, true, (DateTimeOffset?)null), (call.Tool, call.AwaitingReturn, call.ReturnedAt));
        Assert.Null(chat.Session.Ended);
        Assert.Equal(1, Assert.Single(chat.Journal("exit-with-tool-open")).GetProperty("turn").GetInt32());
        AssertNotAtWork(chat, ShowAtWork(chat, session), session);

        // The app is closed and opened again. The window owns the kept chat and runs no process for it.
        await chat.ReopenAsync();
        Assert.Equal(ChatResumeState.Available, chat.Owner.ChatResume(chat.Session)?.State);
        AssertNotAtWork(chat, ShowAtWork(chat, chat.Session), chat.Session);
        Settle();
        using var frame = chat.Window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered");
        Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, "agent-at-work-kept-chat-reopened.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);

        // Resume starts a later process of the chat on the same ledger session. Until it reports, the record still leaves the
        // call awaiting its return, but the process this app runs now was started after the call, so it did not report it.
        var reopened = chat.Session;
        SelectInInspector(chat, reopened);
        await ResumeAsync(chat, reopened);
        // Closing the app before any message stops the continued process before its bridge is ever seen.
        chat.UnconfirmedCleanupExpected = true;
        var earlier = Assert.Single(chat.Controller.Scene.ToolCalls.For(reopened.Id));
        Assert.True(earlier.AwaitingReturn);
        Assert.Equal(2, chat.Launches().Length);
        Assert.False(chat.Owner.OwnedProcessRunning(earlier));
        AssertNotAtWork(chat, ShowAtWork(chat, reopened), reopened);
    }

    /// <summary>The Workspace canvas, with the session's thread open beside it.</summary>
    private static WorkspaceCanvas ShowAtWork(Chat chat, SessionNode session)
    {
        chat.Controller.SetView(ReplayView.Workspace); Settle();
        // A workspace with a task opens on its task list; Activity is the canvas.
        if (chat.Window.GetLogicalDescendants().OfType<Button>().FirstOrDefault(button => button.Name == "WorkspaceActivity") is
            { IsEffectivelyVisible: true, IsEffectivelyEnabled: true }) Click(chat.Window, "WorkspaceActivity");
        chat.Controller.Select(session.Id, InspectorTab.Conversation); Settle();
        return chat.Window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
    }

    private static void AssertNotAtWork(Chat chat, WorkspaceCanvas canvas, SessionNode session)
    {
        Assert.True(chat.Controller.FollowingLive && chat.Controller.FeedAvailable, "The window follows the live ledger.");
        Assert.Equal(ToolCallState.ReturnNotReported, Assert.Single(chat.Controller.ToolCalls.For(session.Id)).State);
        Assert.Empty(canvas.WorkingSessions);
        Assert.Empty(canvas.VisibleWorkLabels);
        Assert.False(canvas.WorkMotionRunning);
        Assert.Matches(@"^read_decision · \d\d:\d\d:\d\d · return not reported$", Assert.Single(Named(chat.Window, "ConversationToolCall")));
        Assert.Empty(Named(chat.Window, "ConversationWorkingNote"));
    }

    /// <summary>One selected workspace with one shared rule, its window, and the controlled Claude Code child beside it.</summary>
    private sealed class Chat : IAsyncDisposable
    {
        private readonly ITestOutputHelper output;
        private readonly LiveWorkspaceTests.Paths paths;
        private readonly string control;
        private readonly LiveWorkspaceOptions options;

        private Chat(ITestOutputHelper output, LiveWorkspaceTests.Paths paths, string repository, string control, LiveWorkspaceOptions options,
            LiveWorkspaceSession owner, MainWindow window)
        {
            this.output = output; this.paths = paths; Repository = repository; this.control = control; this.options = options;
            Owner = owner; Window = window;
        }

        internal string Repository { get; }
        internal string RunRoot => paths.Root;
        internal LiveWorkspaceSession Owner { get; private set; }
        internal MainWindow Window { get; private set; }
        internal ReplayController Controller => Owner.Controller;
        /// <summary>The session that started last. The tests with one session assert that it is the only one.</summary>
        internal SessionNode Session => Controller.Scene.Sessions.Values.MaxBy(item => item.Started)!;

        internal static async Task<Chat> OpenAsync(ITestOutputHelper output)
        {
            var ct = TestContext.Current.CancellationToken;
            var paths = new LiveWorkspaceTests.Paths(shortPath: true);
            try
            {
                var repository = Path.Combine(paths.Root, "repository");
                await SelectedWorkspaceTests.InitializeAsync(repository);
                await SelectedWorkspaceTests.WriteMindAsync(repository, "Save each row and its checkpoint together.");
                await SelectedWorkspaceTests.GitAsync(repository, "add", ".mind");
                await SelectedWorkspaceTests.GitAsync(repository, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid",
                    "commit", "--quiet", "-m", "Controlled chat source");
                var options = paths.Options with
                {
                    WorkspacePath = repository, Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable
                };
                Assert.True(File.Exists(options.ClaudeExecutablePath), "The controlled Claude Code child is this test project's own host.");
                var control = Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder);
                Directory.CreateDirectory(control);
                await File.WriteAllTextAsync(Path.Combine(control, ControlledOwnedClaudeChild.InitialKeyFile), RuleKey, ct);
                var (owner, window) = await OpenWorkspaceAsync(options);
                Assert.Empty(owner.Controller.Scene.Sessions);
                return new(output, paths, repository, control, options, owner, window);
            }
            catch
            {
                paths.Dispose();
                throw;
            }
        }

        private static async Task<(LiveWorkspaceSession Owner, MainWindow Window)> OpenWorkspaceAsync(LiveWorkspaceOptions options)
        {
            var owner = await LiveWorkspaceSession.OpenAsync(options, action => Dispatcher.UIThread.Post(action),
                inputs => new ClaudeWorkflowTests.ControlledClaude(inputs), TestContext.Current.CancellationToken);
            try
            {
                Assert.True(owner.Status.Ready);
                var window = App.CreateLiveWindow(owner);
                window.Show();
                Settle();
                return (owner, window);
            }
            catch
            {
                await owner.DisposeAsync();
                throw;
            }
        }

        /// <summary>The owner starts a rule-review session from the window's own form and its first turn finishes.</summary>
        internal async Task StartSessionAsync(bool keepChat, string brief = Brief)
        {
            try
            {
                var sessions = Controller.Scene.Sessions.Count;
                Click(Window, "StartOwnedSession");
                var form = Assert.Single(Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
                // Each session here is a new task, as every session from the form was before a task could be continued.
                Find<RadioButton>(form, "OwnedSessionNewTask").IsChecked = true;
                Find<TextBox>(form, "OwnedSessionBriefInput").Text = brief;
                Find<CheckBox>(form, "OwnedSessionRuleReadOnly").IsChecked = true;
                if (keepChat) Find<CheckBox>(form, "OwnedSessionKeepChat").IsChecked = true;
                Settle();
                Click(form, "ConfirmOwnedSession");
                await UntilAsync(() => Controller.Scene.Sessions.Count == sessions + 1 &&
                    Controller.Scene.Deliveries.Any(delivery => delivery.Session == Session.Id), "the session received the rule");
                await UntilAsync(() => Owner.OwnedBriefControls(Session).Activity.CanFollowUp &&
                    Controller.Document.Records.Any(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == Session.Id),
                    "the first turn finished");
                SelectSession();
            }
            catch
            {
                Dump();
                throw;
            }
        }

        /// <summary>
        /// The app is closed and opened again on the same workspace and the same private run root.
        /// With <paramref name="cleanupUnconfirmed"/> the closing app must say that its cleanup was not confirmed, as it does
        /// when an owned process has exited without its bridge ever being seen.
        /// </summary>
        internal async Task ReopenAsync(bool cleanupUnconfirmed = false, Action? whileClosed = null)
        {
            try
            {
                Window.Close();
                await Window.ConnectionShutdown;
                if (cleanupUnconfirmed)
                {
                    var failure = await Assert.ThrowsAsync<IOException>(async () => await Owner.DisposeAsync());
                    Assert.Equal("Live workspace cleanup was not fully confirmed.", failure.Message);
                    ReleaseLease();
                    UnconfirmedCleanupExpected = false;
                }
                else await Owner.DisposeAsync();
                whileClosed?.Invoke();
                (Owner, Window) = await OpenWorkspaceAsync(options);
                await Owner.RefreshAsync(TestContext.Current.CancellationToken);
                Settle();
                SelectSession();
            }
            catch
            {
                Dump();
                throw;
            }
        }

        private void SelectSession()
        {
            Controller.SetView(ReplayView.Timeline);
            Controller.Select(Session.Id, InspectorTab.Inspector);
            Settle();
        }

        /// <summary>
        /// The owner types in the thread's reply box and sends. Returns when Claude Code has reported the end of the turn and
        /// the ledger holds its reply. The reply is a later record than the turn's result, and the thread's caption for the
        /// message depends on it.
        /// </summary>
        internal async Task SendAsync(string words, SessionNode? to = null)
        {
            try
            {
                var session = to ?? Session;
                int Replies() => Controller.Document.Records.Count(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id);
                var turns = Controller.Scene.SessionCommandFacts.Count(fact => fact.Fact == SessionCommandEvent.TurnSucceeded);
                var replies = Replies();
                Find<TextBox>(Window, "OwnedFollowUpInput").Text = words;
                Settle();
                Click(Window, "SendOwnedFollowUp");
                await UntilAsync(() => Controller.Scene.SessionCommandFacts.Count(fact => fact.Fact == SessionCommandEvent.TurnSucceeded) == turns + 1 &&
                    Replies() == replies + 1 && Owner.OwnedBriefControls(session).Activity.CanFollowUp &&
                    Find<TextBlock>(Window, "ConversationStatus").Text == "Ready", "the turn for \"" + words + "\" finished and its reply was recorded");
                Settle();
            }
            catch
            {
                Dump();
                throw;
            }
        }

        internal void Control(string file, string content = "") => File.WriteAllText(Path.Combine(control, file), content);

        /// <summary>Set by a test at the point where it makes an owned process exit without its bridge ever being seen.</summary>
        internal bool UnconfirmedCleanupExpected { get; set; }

        /// <summary>
        /// An app whose cleanup was not confirmed keeps its writer lease on the workspace until its process ends. The test
        /// process does not end, so the lease of the closed owner is dropped here. This stands for the end of the app's process.
        /// </summary>
        private void ReleaseLease() => ((IDisposable)typeof(LiveWorkspaceSession)
            .GetField("storage", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Owner)!).Dispose();

        /// <summary>The private record of a kept chat as it is on disk.</summary>
        internal JsonElement Record(SessionNode session)
        {
            // The app replaces the file in one move. A read that meets the move is tried again.
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    using var file = new FileStream(ClaudeChatResumeRecords.PathFor(RunRoot, Owner.Workspace, session.Id),
                        FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    using var record = JsonDocument.Parse(file);
                    return record.RootElement.Clone();
                }
                catch (Exception error) when (attempt < 40 && error is UnauthorizedAccessException or JsonException ||
                    attempt < 40 && error is IOException and not FileNotFoundException and not DirectoryNotFoundException)
                {
                    System.Threading.Thread.Sleep(25);
                }
            }
        }

        /// <summary>The observed exit of the chat's last process, as the private record holds it.</summary>
        internal DateTimeOffset HeldExit(SessionNode session)
        {
            using var record = JsonDocument.Parse(File.ReadAllText(ClaudeChatResumeRecords.PathFor(RunRoot, Owner.Workspace, session.Id)));
            return record.RootElement.GetProperty("lastExitAt").GetDateTimeOffset();
        }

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

        /// <summary>Every entry the controlled Claude Code processes wrote, in the order they wrote them: "launch", "message", "input-closed"…</summary>
        internal string[] JournalOrder()
        {
            var path = Path.Combine(control, ControlledOwnedClaudeChild.JournalFile);
            if (!File.Exists(path)) return [];
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file, Encoding.UTF8);
            return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => { using var document = JsonDocument.Parse(line); return document.RootElement.GetProperty("entry").GetString()!; }).ToArray();
        }

        internal string[][] Launches() => Journal("launch")
            .Select(entry => entry.GetProperty("args").EnumerateArray().Select(arg => arg.GetString()!).ToArray()).ToArray();

        /// <summary>
        /// The launch of a rule-review session as the launcher wrote it before this feature, with <paramref name="native"/> in the
        /// place of its one persistence flag. The two file arguments are private to each process and are checked for where they are.
        /// </summary>
        internal string[] ExpectedLaunch(string[] native, int launch = 0)
        {
            var actual = Launches()[launch];
            var settings = actual[Array.IndexOf(actual, "--settings") + 1];
            var configuration = actual[Array.IndexOf(actual, "--mcp-config") + 1];
            var run = Path.GetDirectoryName(settings)!;
            Assert.Equal(Path.Combine(run, "settings.json"), settings);
            Assert.Equal(Path.Combine(run, "mcp.json"), configuration);
            Assert.StartsWith("standard-cli-", Path.GetFileName(run), StringComparison.Ordinal);
            Assert.Equal("owned-briefs", Path.GetFileName(Path.GetDirectoryName(run)));
            Assert.StartsWith(Path.GetFullPath(RunRoot) + Path.DirectorySeparatorChar, Path.GetFullPath(run), StringComparison.OrdinalIgnoreCase);
            return
            [
                "--print", "--output-format", "stream-json", "--verbose", "--model", "sonnet", "--effort", "low", "--restricted",
                "--setting-sources", "", "--settings", settings, "--strict-mcp-config", "--mcp-config", configuration, "--tools", "",
                "--allowedTools", "mcp__constellate__read_decision", "--disallowedTools", "mcp__constellate__propose_revision",
                "mcp__constellate__read_evidence", "--permission-mode", "manual", "--permission-prompts", "none", "--disable-slash-commands",
                "--no-chrome", .. native, "--input-format", "stream-json", "--replay-user-messages", "--append-system-prompt", Policy
            ];
        }

        /// <summary>The ledger's records in order, as kind and projection.</summary>
        internal string[] Ledger() => Controller.Document.Records.Select(Row).ToArray();

        /// <summary>Every file of the workspace repository outside Git's own folder and the ignored local store, with its digest.</summary>
        internal string[] RepositoryFiles() => Directory.EnumerateFiles(Repository, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(Repository, path).Replace('\\', '/'))
            .Where(path => !path.StartsWith(".git/", StringComparison.Ordinal) && !path.StartsWith(".relate/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(path => path + " " + Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(Repository, path))))).ToArray();

        internal async Task QuietAsync()
        {
            var ct = TestContext.Current.CancellationToken;
            for (var pass = 0; pass < 8; pass++)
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
            try
            {
                for (var attempt = 0; attempt < 600; attempt++)
                {
                    Settle();
                    if (reached()) return;
                    await Owner.RefreshAsync(ct);
                    Settle();
                    if (reached()) return;
                    await Task.Delay(50, ct);
                }
            }
            catch
            {
                Dump();
                throw;
            }
            Dump();
            Assert.Fail("Timed out waiting until " + what + ".");
        }

        private void Dump()
        {
            var journal = Path.Combine(control, ControlledOwnedClaudeChild.JournalFile);
            if (File.Exists(journal)) output.WriteLine(File.ReadAllText(journal));
            output.WriteLine(string.Join(Environment.NewLine, Ledger()));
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
                catch (IOException) when (UnconfirmedCleanupExpected) { ReleaseLease(); }
                catch (IOException)
                {
                    // This replaces any failure of the test itself, as it did on Linux on 8 December: the journal says what the
                    // controlled processes were given, and so whether the test stopped before its end.
                    Dump();
                    throw;
                }
                finally { paths.Dispose(); }
            }
        }
    }

    private static string Row(RecordedEvent record) => record.Event.Kind + "/" + record.Metadata.Projection;

    /// <summary>The Inspector's words for a chat whose last message has no reply because its process ended first.</summary>
    private static string Unanswered(string? reason) => "The last message sent to this chat has no reply: " + reason switch
    {
        SessionCommandEvent.EndedAtTimeLimit => "Constellate stopped Claude Code at its time limit",
        SessionCommandEvent.EndedStopped => "Constellate stopped Claude Code",
        SessionCommandEvent.EndedExited => "Claude Code’s process exited",
        _ => "Claude Code’s process ended"
    } + " before a reply was recorded. Resume session starts Claude Code again for this chat, and the message can be sent again there.";

    private static string LastExit(DateTimeOffset at) =>
        "Last Claude Code process exited " + ReplayTime.Format(at) + ". The chat is kept, so the ledger records no end.";

    private static string LastExitUnconfirmed(JsonElement record) =>
        "Last Claude Code process exited " + ReplayTime.Format(record.GetProperty("lastExitAt").GetDateTimeOffset()) + " with code " +
        record.GetProperty("lastExitCode").GetInt32() + ". Its cleanup is unconfirmed, so the ledger records no end.";

    /// <summary>The record holds an exit that was seen while the cleanup of its process was not confirmed.</summary>
    private static bool HoldsUnsettledExit(Chat chat, SessionNode session) =>
        chat.Record(session) is var record && record.GetProperty("lastExitUnsettled").GetBoolean() &&
        record.GetProperty("lastExitAt").ValueKind == JsonValueKind.String && record.GetProperty("lastExitCode").ValueKind == JsonValueKind.Number;

    private static void SelectInInspector(Chat chat, SessionNode session)
    {
        chat.Controller.SetView(ReplayView.Timeline);
        chat.Controller.Select(session.Id, InspectorTab.Inspector);
        Settle();
    }

    /// <summary>The message box at the foot of the Conversation: shown, its button's words, whether its button can be pressed, the line under it.</summary>
    private static (bool Shown, string? Button, bool Enabled, string? Status) Box(Window window)
    {
        var send = Find<Button>(window, "SendOwnedFollowUp");
        return (Find<TextBox>(window, "OwnedFollowUpInput").IsEffectivelyVisible, send.Content as string, send.IsEffectivelyEnabled,
            Find<TextBlock>(window, "ConversationStatus").Text);
    }

    private static string?[] Named(Window window, string name) =>
        window.GetLogicalDescendants().OfType<TextBlock>().Where(block => block.Name == name).Select(block => block.Text).ToArray();

    /// <summary>The owner opens the selected session's thread and presses Resume session there.</summary>
    private static async Task ResumeAsync(Chat chat, SessionNode session)
    {
        Click(chat.Window, "OpenConversationSession");
        Click(chat.Window, "ResumeOwnedChat");
        await chat.UntilAsync(() => chat.Owner.ChatResume(session)?.State == ChatResumeState.Ready, "the continued process accepted input");
    }

    /// <summary>The rows of the Conversation tab beneath its session label and its switch control, each bubble on one line.</summary>
    private static string?[] Thread(Window window)
    {
        var label = window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == "ConversationSessionLabel");
        var rows = Assert.IsAssignableFrom<Panel>(label.Parent).Children;
        var first = rows.IndexOf(rows.Single(row => row.Name == "SwitchConversationSession")) + 1;
        return rows.Skip(first).Select(row => row is Border bubble
            ? string.Join(" | ", bubble.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text))
            : Caption(row)).ToArray();
    }

    /// <summary>The rows that follow the named row in the Inspector.</summary>
    private static string?[] After(Window window, string name, int count) =>
        After(window, window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == name), count);

    private static string?[] After(Window window, TextBlock heading, int count)
    {
        var rows = Assert.IsAssignableFrom<Panel>(heading.Parent).Children;
        return rows.Skip(rows.IndexOf(heading) + 1).Take(count).Select(Caption).ToArray();
    }

    private static string? Caption(Control control) => control switch
    {
        TextBlock text => text.Text,
        Button { Content: string caption } => caption,
        Button { Content: TextBlock caption } => caption.Text,
        _ => null
    };

    private static T Find<T>(Window window, string name) where T : Control =>
        window.GetLogicalDescendants().OfType<T>().Single(item => item.Name == name);

    private static void Click(Window window, string name)
    {
        var button = Find<Button>(window, name);
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, name + " is not available.");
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
