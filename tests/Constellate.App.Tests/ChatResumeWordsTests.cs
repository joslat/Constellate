using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The sentences a person reads when Claude Code did not continue a kept chat, and the Inspector's line about the exit of a
/// kept chat's last process. Each is built from what the launcher observed, so each case here is one set of observations.
/// </summary>
public sealed class ChatResumeWordsTests
{
    private const string NothingStarted = " Constellate started nothing in its place.";
    private const string CleanupUnconfirmed = " Claude Code cleanup is unconfirmed.";
    private static readonly DateTimeOffset At = new(2026, 12, 6, 10, 46, 25, TimeSpan.Zero);

    [Fact]
    public void ADifferentSessionIsSaidAsObservedAndPromisesNothingAboutWhatClaudeCodeStarted()
    {
        // The owner's message had been written to the process before it reported which session it opened.
        var sent = ChatResumePresentation.RefusalCause(Refusal(StandardCliOutcome.InvalidProtocol, -1) with
        {
            ResumeSessionMismatch = true, MessageWritten = true
        });
        Assert.Equal("Claude Code opened a different session than the saved one. Your message had already been sent to it. " +
            "Constellate stopped that process and recorded none of its reply.", sent);
        // Nothing here says that no new chat was started, or that nothing of that process was recorded: its exit is.
        Assert.DoesNotContain("No new chat", sent, StringComparison.Ordinal);
        Assert.DoesNotContain("nothing", sent, StringComparison.OrdinalIgnoreCase);

        // Without a message there is no reply to speak of.
        Assert.Equal("Claude Code opened a different session than the saved one. Constellate stopped that process.",
            ChatResumePresentation.RefusalCause(Refusal(StandardCliOutcome.InvalidProtocol, -1) with { ResumeSessionMismatch = true }));
        Assert.Equal("Claude Code did not resume this chat.", ChatResumePresentation.Refused);
    }

    [Fact]
    public void AnExitBeforeTheSavedSessionWasReportedIsSaidWithItsOwnCodeAndNothingIsCalledStopped()
    {
        Assert.Equal("Claude Code exited with code 1 before it reported the saved session." + NothingStarted,
            ChatResumePresentation.RefusalCause(Refusal(StandardCliOutcome.NativeFailure, 1)));
        // The process ended by itself with code 0 and no frame of it failed: nothing was stopped and there was no reply.
        var clean = ChatResumePresentation.RefusalCause(Refusal(StandardCliOutcome.InvalidProtocol, 0));
        Assert.Equal("Claude Code exited with code 0 before it reported the saved session." + NothingStarted, clean);
        Assert.DoesNotContain("stopped", clean, StringComparison.Ordinal);
        Assert.DoesNotContain("reply", clean, StringComparison.Ordinal);
        // A frame that was not accepted is said as that.
        Assert.Equal("Claude Code sent output that Constellate did not accept, before the saved session was confirmed." + NothingStarted,
            ChatResumePresentation.RefusalCause(Refusal(StandardCliOutcome.InvalidProtocol, 0) with { ResumeFrameRefused = true }));
        // An exit code that a stop may have produced is not reported as Claude Code's own exit.
        Assert.Equal("Claude Code’s process ended before it reported the saved session." + NothingStarted,
            ChatResumePresentation.RefusalCause(Refusal(StandardCliOutcome.InvalidProtocol, -1)));
        // Unconfirmed cleanup is added to whatever was observed.
        Assert.Equal("Claude Code exited with code 1 before it reported the saved session." + NothingStarted + CleanupUnconfirmed,
            ChatResumePresentation.RefusalCause(Refusal(StandardCliOutcome.NativeFailure, 1, cleanupConfirmed: false)));
    }

    [Fact]
    public void TheInspectorSaysWhichExitTheLedgerHoldsWhichIsHeldAndWhichIsUnconfirmed()
    {
        var time = ReplayTime.Format(At);
        Assert.Equal("Process exited " + time, ChatResumePresentation.ExitLine(At, null));
        // The ledger's own end comes first, whatever is held.
        Assert.Equal("Process exited " + time, ChatResumePresentation.ExitLine(At, new(At.AddMinutes(-1), 1, Settled: false, Open: false)));
        Assert.Equal("Process exit not reported", ChatResumePresentation.ExitLine(null, null));
        Assert.Equal("Process exit not reported", ChatResumePresentation.ExitLine(null, new(null, null, Settled: false, Open: true)));
        Assert.Equal("Last Claude Code process exited " + time + ". The chat is kept, so the ledger records no end.",
            ChatResumePresentation.ExitLine(null, new(At, 0, Settled: true, Open: true)));
        Assert.Equal("Last Claude Code process exited " + time + ". That exit is not in the ledger. End Session records it.",
            ChatResumePresentation.ExitLine(null, new(At, 0, Settled: true, Open: false)));
        Assert.Equal("Last Claude Code process exited " + time + " with code 1. Its cleanup is unconfirmed, so the ledger records no end.",
            ChatResumePresentation.ExitLine(null, new(At, 1, Settled: false, Open: true)));
    }

    [Fact]
    public void TheOptInSaysWhatTheOptionDoesAndWhatARealSessionShowedWithItsDate()
    {
        // ChatResumeRealTests showed it on 8 December 2026 (docs/reviews/2026-12-08-chat-resume-real.md).
        Assert.Equal("This starts Claude Code without --no-session-persistence, so that it can keep this chat. " +
            "Constellate keeps a note of Claude Code’s session id in its private run folder, not in the repository, the ledger or .mind. " +
            "Verified on 8 December 2026 with a real Claude Code session (Claude Code 2.1.337, Haiku): after the workspace was closed and " +
            "opened again, the kept chat answered with a codeword it had been told only in its earlier turn.", ChatResumePresentation.OptInNote);
        // Of the chat in front of the owner, nothing a person reads says that its model recalls anything: only what Constellate did.
        Assert.Equal("Claude Code was started again for this chat and reported the saved session id.", ChatResumePresentation.Confirmed);
        Assert.Equal("Claude Code was started with this chat’s saved id and accepts messages. It has not yet reported which session it opened.",
            ChatResumePresentation.Ready);
        Assert.Equal("Resume session starts Claude Code again and asks it to continue that saved chat. " +
            "The messages in Conversation are the ledger’s record, not Claude Code’s saved context.", ChatResumePresentation.LedgerNote);
        Assert.Equal("Context recall: not verified", ChatResumePresentation.Recall);
    }

    /// <summary>
    /// U3's check, items a and c (8 December): when a session's Claude Code has ended, its chat says why, as the owner saw it (the
    /// idle limit and the cap with their own length, a stop so that another session could start, another stop, an exit), then what
    /// its button does. A process this run of the app did not see end is only said not to be running.
    /// </summary>
    [Fact]
    public void WhenItsProcessEndedTheChatSaysWhyInPlainWordsAndThenWhatTheButtonDoes()
    {
        var limits = (Idle: TimeSpan.FromMinutes(15), Cap: TimeSpan.FromMinutes(120));
        var stopped = Ended(StandardCliOutcome.Cancelled, 0);
        var cases = new (ClaudeBriefResult Facts, OwnedProcessEnd? End, string Words, string? Reason)[]
        {
            (stopped with { TimeLimitReached = true, IdleLimitReached = true }, new(OwnedProcessEndKind.IdleLimit, limits.Idle),
                "Its Claude Code stopped after 15 minutes with no new message.", "time-limit"),
            (stopped with { TimeLimitReached = true }, new(OwnedProcessEndKind.LongestLimit, limits.Cap),
                "Its Claude Code stopped at its 2-hour limit.", "time-limit"),
            (stopped with { ReleasedWhileIdle = true }, new(OwnedProcessEndKind.StoppedForAnother),
                "Its Claude Code was stopped so that another session could start.", "stopped"),
            (stopped, new(OwnedProcessEndKind.Stopped), "Constellate stopped its Claude Code.", "stopped"),
            (Ended(StandardCliOutcome.Completed, 0), new(OwnedProcessEndKind.Exited, ExitCode: 0), "Its Claude Code exited.", "exited"),
            (Ended(StandardCliOutcome.NativeFailure, 3), new(OwnedProcessEndKind.Exited, ExitCode: 3), "Its Claude Code exited with code 3.", "exited"),
            (Ended(StandardCliOutcome.StartUnavailable, null) with { ProcessStarted = false }, null, "Its Claude Code is not running.", null)
        };
        foreach (var (facts, end, words, reason) in cases)
        {
            Assert.Equal(end, LiveWorkspaceSession.ObservedEnd(facts, limits));
            Assert.Equal(words, ChatBoxPresentation.Ended(end));
            // The ledger's closed words (PE1) are unchanged: a release is "stopped", never a time limit.
            Assert.Equal(reason, LiveWorkspaceSession.EndReason(facts));
        }
        Assert.Equal(("1 minute", "90 minutes", "1-hour", "90-minute"), (ChatBoxPresentation.Span(TimeSpan.FromMinutes(1)),
            ChatBoxPresentation.Span(TimeSpan.FromMinutes(90)), ChatBoxPresentation.Span(TimeSpan.FromMinutes(60), adjective: true),
            ChatBoxPresentation.Span(TimeSpan.FromMinutes(90), adjective: true)));

        // The line under the box: why, then what its button does now, in plain words.
        var settings = new ChatLaunchSettings(ClaudeBriefModel.Sonnet, RuleReadOnly: false, KeepChat: false, Known: true);
        Assert.Equal("Its Claude Code stopped after 15 minutes with no new message. Resume and send starts it again on this chat and sends your message.",
            ChatBoxPresentation.Status(new(ChatBoxKind.Resume, true, ChatBoxWhy.ProcessEnded, Ended: new(OwnedProcessEndKind.IdleLimit, limits.Idle)), false));
        Assert.Equal("Its Claude Code is not running. Start session and send starts a new session on this task with your message as its " +
            "instruction (Sonnet · may change files).", ChatBoxPresentation.Status(new(ChatBoxKind.StartInTask, true, ChatBoxWhy.ProcessEnded,
                Settings: settings), false));
        Assert.Equal("This session was ended. Start session and send starts a new session on this task with your message as its " +
            "instruction (Sonnet · may change files).", ChatBoxPresentation.Status(new(ChatBoxKind.StartInTask, true, ChatBoxWhy.SessionEnded,
                Settings: settings, Ended: new(OwnedProcessEndKind.Stopped)), false));
        Assert.Equal("This chat was started so that Claude Code keeps its own context for it on this machine. Its Claude Code is not running now.",
            ChatResumePresentation.Offer);

        static ClaudeBriefResult Ended(StandardCliOutcome outcome, int? exitCode) =>
            new(outcome, StartRecorded: true, EndRecorded: false, exitCode, ReportedModel: null, ResultSucceeded: null, ClientCostUsd: null,
                CleanupConfirmed: true) { ProcessStarted = true, ProcessExitAt = At };
    }

    private static ClaudeBriefResult Refusal(StandardCliOutcome outcome, int? exitCode, bool cleanupConfirmed = true) =>
        new(outcome, StartRecorded: true, EndRecorded: cleanupConfirmed, exitCode, ReportedModel: null, ResultSucceeded: null,
            ClientCostUsd: null, cleanupConfirmed) { ResumeRefused = true, ProcessStarted = true };
}
