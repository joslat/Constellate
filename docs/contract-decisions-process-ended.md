# PE1: a message whose process ended first is concluded, not left open

8 December 2026. Taken under the delegation of contract amendments (16 November, [build-authority.md](build-authority.md))
to fix finding 2 of [the fresh-install walkthrough](reviews/2026-12-08-fresh-install-take.md), where the owner closed the
app because "it seemed that it was working strangely". Built on `lane/first-run`, from `lane/build-once`; it reaches `main`
only after the full app tests pass and an agent that did not write it has checked it.

## What happened

Coding 1 was a kept chat. Its second Overseer follow-up (ledger sequence 65, request
`77373f98-d4ae-4d8a-9564-6c436bf8e674`) was recorded at 22:48:02.115 UTC. The run log shows why it never had a result:

| UTC | Run log |
|---|---|
| 22:45:01.314 | `session/started` for `session:f1459e84…`, `keepChat: true` |
| 22:48:02.115 | `overseer/send`, n 2 of 5, under the workspace grant |
| 22:48:02.174 | `overseer/stop`, reason "last message not confirmed" |
| 22:48:02.182 | `session/ended`: outcome `Cancelled`, exit code 0, `endRecorded: false`, `leftOpen: true`, after 180,867 ms |

An owned Claude Code process runs at most three minutes (`Timeout = TimeSpan.FromMinutes(3)` in
`LiveWorkspaceSession.Briefs.cs`, the most `StandardCliLaunch` admits). The time limit fired 67 ms after the Overseer's
request was saved: the process was stopped before the message was given to it, and its dispatch was cancelled. Coding 2
ended the same way, at 180,764 ms. Nothing was wrong with the turn; it never started.

The ledger then held a follow-up with no result, no skip, nothing. Two rules met: the store admits no new follow-up while
one has no result, and the app's kept-chat resume refused a chat with such a command ("This chat cannot be continued here").
Both were right not to make an outcome up, and together they locked the chat for good. The run log said nothing above Info.

## What changes

1. **A new command fact, `process-ended`, in a stage of its own (`end`).** `{"Command":{"id","fact":"process-ended"}}`,
   with an optional `"Ended":{"reason"}`, one of `time-limit`, `stopped`, `exited`. No `Native`: it is not a frame of the
   process, it is the owner's observation that the process exited. Its envelope time is the exit the owner observed.
2. **The process owner records it, and only what it saw.** When an owned process has ended and its exit was observed
   (`ClaudeBriefResult.ProcessExitAt`), each command that process was given, or saved for it and never given, and that has
   no concluding fact (a result, a control reply, a skip) is recorded as `process-ended`, with the reason the owner saw:
   `time-limit` when the run's deadline stopped it (`TimeLimitReached`, new), `stopped` when Constellate stopped it
   otherwise (End Session, the app closing), `exited` when it exited by itself, none otherwise. Without an observed exit
   nothing is recorded: the process may still be running.
3. **A message saved as the process ended counts.** The app waits for a request whose save is under way when the process
   ends, and a saved request whose dispatch was refused is handed to the process's conversation (`ClaudeBriefSession.Unsent`),
   so it is one of the commands left without a result.
4. **An older ledger is mended only on the owner's press, with what the private record holds.** A kept chat whose ledger
   holds a command with no concluding fact, all sent before the exit of the chat's last process that the private record
   holds (an exit observed by the owner, in an earlier run of the app), is offered Resume session with that said. Resume
   records `process-ended` for each, at that exit, with no reason, before it starts Claude Code again. A command sent after
   that exit, or with no exit held, still holds the chat, and the chat now says why.
5. **The host admits it without a native session.** `WorkspaceTaskSession` takes `process-ended` from the session's own
   scope even when no process of that scope reported its session (a resumed chat's earlier message; a process that died
   before its first frame). Every native fact still needs the original session. Only in-process code holds a scope.
6. **The store concludes the command.** `processEnded` and `processEndReason` are set on the SessionCommand; the next
   follow-up and an interrupt are admitted as after a result; a later fact for that command, and an end for a command that
   already has its concluding fact, are refused. An Overseer rule read cannot attach to it.
7. **The chat says plainly what happened.** The message's caption reads "No reply recorded · Constellate stopped Claude
   Code at its time limit" (or "… stopped Claude Code", "Claude Code's process exited", "Claude Code's process ended"),
   after "Delivered ·" when its echo is recorded. The Inspector's SAVED CHAT says "The last message sent to this chat has no
   reply: … before a reply was recorded. Resume session starts Claude Code again for this chat, and the message can be sent
   again there." Session Commands and the Timeline show the fact.
8. **The run log warns.** `session/message-unanswered` (warn) for each such command: the session, the command's id, `from`
   you or the Overseer, the reason, whether the exit was observed and whether the outcome was recorded. `session/chat-blocked`
   (warn) once per run of the app when a kept chat cannot be continued, with the session and why. Never the words.

## What does not change

- A turn's outcome is never made up: `process-ended` says only that the process ended before a result was recorded. A late
  result cannot follow it, because no process is left to send one.
- Nothing is sent again by itself. The Overseer stops for that session, as before ("last message not confirmed"); what it
  does next with a plan-only session is finding 3, which waits for the owner's decision.
- The three-minute limit itself is unchanged. It is the cause of both sessions ending; whether an interactive session
  should have a longer limit, or one counted from the last turn, is for the owner to decide.
- Only the host writes the ledger, with parameterized Cypher. No model is in the write path, and no tool approves.
- Stores written before this change are not rewritten. Their locked chats are offered Resume when the private record holds
  an exit after the message (point 4).

## Files

`src/Constellate.Contracts/SessionCommandEvent.cs`, `SceneEventValidation.SessionCommands.cs` and `Ledger.md`;
`src/Constellate.Store.Relate/SessionCommandProjection.cs` and `LedgerOverseer.cs`;
`src/Constellate.Mind.Host/WorkspaceTaskSession.cs`; `src/Constellate.Recorder.Hooks/ClaudeBriefSession.cs` and
`ClaudeBriefRun.cs`; in `src/Constellate.App`: `LiveWorkspaceSession.Briefs.cs`, `.SessionCommands.cs`, `.ChatResume.cs`,
`MainWindow.ChatResume.cs`, `MainWindow.Conversation.cs`, `MainWindow.SessionCommands.cs`, `SessionCommandPresentation.cs`,
`ReplayDocument.cs`, `OverseerGuidance.cs`, `ToolCallProjection.cs`, `TimelineProjection.cs`.

## Tests

- `Constellate.Contracts.Tests`: `SessionCommandContractTests` (the stage, the closed reason, no native frame, no other word).
- `Constellate.Mind.Host.Tests`: `RealLedgerFlowTests.AProcessEndConcludesItsCommandOnceAndTheNextTurnIsAdmitted` (on a real
  Relate store: concluded once, the next turn admitted, no later fact, from a reopened scope, the same graph from the recording).
- `Constellate.Recorder.Hooks.Tests`: `ClaudeBriefInteractionTests.MessagesLeftWithoutAResultWhenTheTimeLimitStopsTheProcessAreRecordedAsEndedWithIt`.
- `Constellate.App.Tests`: `ChatResumeTests` (a process that exits mid-turn, the app closed mid-turn, an older ledger
  mended on Resume, a later message that still holds the chat), `RunLogProcessTests` (the warnings, never the words).
