# A kept chat continued with the real Claude Code after the workspace was closed and opened again (8 December 2026)

Plan task P5. Until today the app and the walkthrough guide said that continuing a kept chat had not been verified with
a real Claude Code session. One opt-in test now does it headless, through the product's own store (the pinned Relate
binary), mind host, launcher, bridge, form and window, with the real Claude Code. It passed. The form's note and the
guide now say what was verified, with the date.

## What ran

`tests/Constellate.App.Tests/ChatResumeRealTests.cs`, one test, skipped unless `CONSTELLATE_REAL_CLAUDE=1`. It reuses the
walkthrough's harness (`WalkthroughEndToEndTests.Walk`, `RealClaude.Find`, `LiveWorkspaceTests.Paths`) and reads each
process's facts from the launcher as the W14 lab does.

1. A fresh temporary Git workspace with one commit (`README.md`), a fresh empty home store and a private run root, all
   under the test's temporary folder. Nothing of this PC's `%LOCALAPPDATA%\Constellate` or `~\.constellate` is used.
2. **Start session…**, in the form: *New task*, model **Haiku**, file tools on, **Keep this chat** ticked, the brief
   "Remember this codeword for later: TANGERINE-4217. Do not write it to any file. Reply only: noted." The first turn
   finishes.
3. **The restart, as modelled:** the window is closed and the live workspace session disposed, as closing the window
   does. That stops the running Claude Code process (the app's own stop path at close), settles it, writes its exit to
   the private resume record, and stops the mind host and `relate serve`. The same workspace is then opened again as a
   new live workspace session and a new window on the same private run root. This happens in one test process: the
   .NET process itself did not exit, which is how `ChatResumeTests` models a restart. Claude Code ran as two separate
   processes.
4. In the reopened window: Conversation, **Resume session**, then the message box: "What was the codeword I gave you
   earlier? Answer with the codeword only." Then **End Session**.
5. A control: a new session on a new task, in the same workspace (so the same Claude Code project folder), Haiku, chat
   not kept, asked the same question, then ended.

Fixed rules, no model judging: the reply after the restart contains `TANGERINE-4217`; the ledger has one session, one
`SessionStarted` and no `SessionEnded` for it before **End Session**; its CLI frames come from two runs (two processes),
and every initialization and result frame names the native session the private record kept; the thread marks the
continuation; the question is a command on that session and its result names the same native session; the continued
process called neither `read_decision` nor `read_evidence`; no workspace file (`.git/` and the ignored `.relate/` left
out) and no rule or proposal in the ledger holds the codeword; the control's reply does not contain it. The spend stops
before any process that could take Claude Code's own `total_cost_usd` past US$1.00.

## The command

From a short-path detached checkout (`git worktree add --detach C:\cr1`, then `lane/chat-resume-real` checked out there),
with the pinned Relate binary copied in:

```powershell
$env:CONSTELLATE_RELATE_BINARY = "C:\cr1\tools\relate\bin\relate-windows-amd64.exe"
$env:CONSTELLATE_REAL_CLAUDE = "1"
$env:CONSTELLATE_CHAT_RESUME_KEEP = "D:\Constellate-scratch\p5\run-2"
$env:CONSTELLATE_CHAT_RESUME_BUDGET_USD = "1.00"
dotnet test tests/Constellate.App.Tests -c Debug --no-build --no-restore --filter "FullyQualifiedName~ChatResumeRealTests" --logger "console;verbosity=detailed"
```

Output (run 2, at `3895da3`):

```text
  Passed Constellate.App.Tests.ChatResumeRealTests.AKeptChatAnswersFromItsEarlierTurnAfterTheAppIsClosedAndOpenedAgain [35 s]
  Standard Output Messages:
 Claude Code 2.1.337 (Claude Code); commit 3895da36675445985d5162774b9b36607e59177b
 First reply: noted.
 Answer after the restart: TANGERINE-4217
 Control answer: I don't see a codeword anywhere earlier in this conversation, so I can't give you one. If you tell me the word, I can work with it.
 …
Test Run Successful.
Total tests: 1
     Passed: 1
 Total time: 37.8908 Seconds
```

## What was observed (run 2, 06:58:09 to 06:58:44 UTC)

| | First process | Continued process | Control |
|---|---|---|---|
| Message | the brief with the codeword | the question | the question, as a new task's brief |
| Reply | `noted.` | `TANGERINE-4217` | "I don't see a codeword anywhere earlier in this conversation, so I can't give you one. …" |
| Claude Code session id | `bca4c299-cce4-40ac-8134-08715afe3fb3` | `bca4c299-cce4-40ac-8134-08715afe3fb3` | not recorded by the test; launched with `--no-session-persistence` |
| Model reported | `claude-haiku-5-5` | `claude-haiku-5-5` | `claude-haiku-5-5` |
| `total_cost_usd` | 0.00060743 | 0.00076355 | 0.00062523 |
| Tools called | none | none | none |
| How it ended | stopped at close, exit code 0; cleanup confirmed; no ledger end (chat kept) | stopped by End Session, exit code 0; cleanup confirmed; ledger end recorded | stopped by End Session, exit code 0; cleanup confirmed; ledger end recorded |

- Claude Code 2.1.337. Ledger session `session:4a87913571e44ebca1c8d9394dd1af5f`, one `SessionStarted`; CLI runs
  `standard-cli-411deea4…` and `standard-cli-bc8cb84c…`, both reporting the same native session.
- The first process's last result frame, as the ledger holds it: ordinal 8, `success`, 2669 bytes,
  `sha256:87622a4d09d11b02ac315f4e1b97a0080af3194677c31ad577d37a4726ea5646`. The continued turn's result frame, recorded
  on the question's `TurnSucceeded`: ordinal 16 (numbered after the first process's frames), native session as above,
  `sha256:1b0e715198b7583674b10d98be16d6bbe1805f7be8a96b8e4a56f44f8d1dbc7b`.
- After the reopen, before **Resume session**: the chat was offered (*Available*), and the private record held the
  first process's exit (06:58:25.73, code 0) as settled. The resumed process reported the saved session (*Confirmed*);
  the app's run log says "A kept chat is continuing." with `continued: true`.
- Claude Code's own transcript of the native session (copied from its storage on this machine into the run folder)
  holds both turns under the one session id: the brief and `noted.` at 06:58:23 to 06:58:24, the question and
  `TANGERINE-4217` at 06:58:37 to 06:58:38.

**Cost.** The three `total_cost_usd` values of run 2 sum to US$0.00199621. Claude Code's own `cost-state` lines in the
transcript keep one start time across both processes and grow from 0.00060743 to 0.00076355, so the continued process's
figure appears to include the first's; the sum is then an upper bound. Run 1's three values sum to US$0.00315787. Both
runs together: at most US$0.00515408, against the cap of US$1.00.

## Run 1, and why there was a second

Run 1 (06:55:53 UTC, at `7916827`) gave the same result: `noted.`, then `TANGERINE-4217` after the restart on native
session `a6b90760-70a7-4ec3-b65c-276744c1c568`, and the control did not know it. It then failed in the test's own file
scan, which read `.relate/live-workspace.lease` while the app held it (`IOException: … being used by another process`).
That was a fault of the test, not of the app. The scan now leaves out `.git/` and `.relate/`, as `ChatResumeTests`
counts a repository's files, and the test also keeps the continued turn's result record (`3895da3`). Run 2 is the one
reported above. Before run 1, one build attempt failed on a locked `obj` file (another process held it); no test ran
then and nothing was spent.

## Words changed

- The form's note (`ChatResumePresentation.OptInNote`) ended "Continuing a kept chat has not yet been verified with a
  real Claude Code session." It now ends "Verified on 8 December 2026 with a real Claude Code session (Claude Code
  2.1.337, Haiku): after the workspace was closed and opened again, the kept chat answered with a codeword it had been
  told only in its earlier turn." (An independent check asked for this wording: the task's brief, which the
  Conversation shows, also holds the codeword, so "only its earlier turn held" was loose.)
  `ChatResumeTests` and `ChatResumeWordsTests` pin the new words.
- The walkthrough guide, part 6, says the same with a link here, and that its picture of the form (7 December) shows the
  note's earlier sentence. The track brief (`docs/tracks/D-workbench-and-lifecycle.md`) has a dated update, and the
  comment on the retention flags (`ClaudeChatRetention`) says what a real process showed.
- **Unchanged:** "Context recall: not verified", shown while a continued chat runs. It speaks of the chat in front of
  the owner, and Constellate does not check that chat's recall.

## Kept outside the repository

`D:\Constellate-scratch\p5\run-1` and `run-2`: `result.json` (every fact above), the private resume record after the
restart, Claude Code's transcript of the kept chat, the workspace with its store, the app's run log, and the `dotnet
test` output beside them. They hold the codeword and local paths, and a transcript is never committed.

**Raw result frames were not kept.** The product's launcher does not persist Claude Code's output (`OwnedStandardCliRun`
with `persistRawOutput: false`); the ledger keeps each frame's digest, size, ordinal and native session, not its bytes.
Keeping the raw frames would have needed a change to the product, so the run keeps the ledger's frame records, the
launcher's parsed facts and Claude Code's own transcript instead.

## Also run

From the same short-path checkout, without the opt-in, after the word change (`1f13a26`):

```powershell
dotnet test tests/Constellate.App.Tests -c Debug --no-build --no-restore --filter "FullyQualifiedName~ChatResume|FullyQualifiedName~ChatBox|FullyQualifiedName~WalkthroughEndToEnd"
```

```text
  Skipped Constellate.App.Tests.ChatResumeRealTests.AKeptChatAnswersFromItsEarlierTurnAfterTheAppIsClosedAndOpenedAgain [1 ms]
  Skipped Constellate.App.Tests.WalkthroughEndToEndTests.TheWalkWithTheRealClaudeCode [1 ms]
Passed!  - Failed:     0, Passed:    29, Skipped:     2, Total:    31, Duration: 12 m 3 s - Constellate.App.Tests.dll (net10.0)
```

That is `ChatResumeTests` (24), `ChatResumeWordsTests` (4), `WalkthroughEndToEndTests` (2, the real walk skipped) and this
test (skipped without the opt-in). No class on this commit is named `ChatBox…`; the message box's tests are in
`ChatResumeTests`. The opt-in run of this test is run 2 above; the test has not changed since (`3895da3`), only the words.

## Not run, not shown

- The app's own OS process exiting and starting again (the restart was modelled in one test process, as above); the
  native window on the screen (headless only); a recording for the film.
- The idle-limit stop (15 minutes) before the restart; **Resume and send** in the chat box (this run pressed **Resume
  session**, then Send); Sonnet; the Bitdeer route; a resume that Claude Code refuses; a resume after Claude Code's own
  storage is cleaned or on another machine.
- Whether `--no-session-persistence` keeps Claude Code from writing a transcript (the control was launched with it; its
  storage was not inspected).
- The full app suite, the other test projects, and macOS and Linux.
