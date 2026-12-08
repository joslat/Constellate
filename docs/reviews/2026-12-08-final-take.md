# The final take, 8 December 2026: what did not work

The take ran from 18:00 to 18:38 local, on the build that ships (`main` at `6297dce`, a fresh clone from GitHub). It
used real Claude Code (Sonnet), on the right-hand screen. An operating script pressed the buttons and typed the
owner's words, on the owner's standing instruction. The video and its chapter map are outside the repository, in
`D:\Constellate\video\sources\live\final-8dec\` (`take.mp4`, `take.md`, `REVIEW.md`).

Evidence:
- the take's step log, `take.md`;
- the app's run log, `constellate-20261208-170121-49968.jsonl` and `…-173714-74972.jsonl` under
  `%LOCALAPPDATA%\Constellate\logs`;
- Claude Code's transcript of the first project's sessions;
- the workspaces, `C:\take\what-can-i-cook` and `C:\take\films-i-love`.

## What worked

- **Install and build:** a fresh clone, Relate checked by its SHA-256, the build in 34 s with no file-lock error,
  and the app opening on a new workspace.
- **Four proposals approved in the owner's words:** the item for this task, a practice, a preference and the
  project rule. Each write is named in the header.
- **Memory at every level:** the list, Mixed and Graph views, and the Personal, Task and Session scopes. Keeping
  the preference and the practice as personal worked.
- **The Overseer, under the workspace permission:** eight follow-ups by itself, each in the run log
  (`overseer/send`), and two stops with their reasons (`cap reached sent=5`, `every step ticked sent=3`).
- **Sessions ran their tests:** for example "Step 1 is built, and its unit tests pass (4 passed, 0 failed)". The
  guard refused a joined command, and the session ran the test command on its own.
- **Replay** from the ledger, then back to live work.
- **The feature session** ticked every step, including the extended integration test.
- **A second project's first session** received the personal preference and practice without being told, and
  its plan asks for small modules with unit and integration tests.
- **The page works:** tick butter, eggs, flour and milk and it shows Pancakes, with the three one-short recipes.
  `node --test` passes 17 of 17.

## Problems

| # | Problem | Evidence | Cause | Fix | Owner |
|---|---|---|---|---|---|
| 1 | The page could not be opened from the app: no `index.html` to select, at 1462 s and at 2165 s | `take.md`: "No button or tab named like 'index.html'" | Not yet found. On 7 December the same step worked. `index.html` was written by Session 1 at 17:06:05 UTC and edited by Session 3 | Find why the file is not listed; a test that a page written by a session can be opened from the app | Task FT1 |
| 2 | The Overseer spent one of its five messages on a step already built, then stopped with step 5 open; the session sat idle for 15 minutes. The owner decided on 8 December: no message limit; an alert to the person when follow-ups make no progress | Run log: five `overseer/send` lines 17:05:54 – 17:06:50 UTC, then `overseer/stop reason=cap reached sent=5`. Transcript: "Step 1 was already built in my last reply, so I didn't redo it. I've now ticked it" | Session 1's brief asked for the plan only, so it did not tick steps as it built them. The Overseer's next step did not ask for the tick | The Overseer's follow-up asks the session to tick each step as it finishes. No message limit; after 3 follow-ups in a row with no new step ticked it stops and says so in the Conversation and the header, and Continue is the person's recorded click | Task FT1 |
| 3 | The script's Session 2 never started | Log: no `session/started` between 17:02:01 and 17:25:41 UTC. The app refused because the Overseer was working in Session 1, and it said why | The script did not wait for the session to be free | Take script: start a session only when the task is free, or in a new task | Take script |
| 4 | The script's waits missed what happened, leaving two idle stretches (7:11 – 24:27 and 27:21 – 36:05) and two wrong "False" lines | `take.md` at 542 s and 1455 s against the run log | The script polled the window after the events had passed | Take script: wait on the run log's `overseer/send`, `overseer/stop` and `session/ended` events | Take script |
| 5 | The install terminal covered the app from about 95 s to 190 s | The recording | The terminal stayed on top | Fixed during the take: the terminal is minimized before the app opens | Done |
| 6 | The Overseer told Session 1 "Practices you received: none current", although the owner had approved the practice and the preference minutes before, in that session | Transcript, 17:05:55 UTC: "… Where are the unit and integration tests? Next: step 1 … Practices you received: none current." | The follow-up quotes only what the session received when it read the rules at its start; the items approved later were never delivered to it | The follow-up quotes the items approved for the workspace, the task and you that the session has not yet received, and records that delivery | Task FT1, after items 1 and 2 |

## For the film and the tutorial

The take holds every film beat except the page opened from the app. The cut uses `page/` (the headless stills)
for "It runs", and `../i1/session.mp4` for the start of the first session.

Not in this take, for the tutorial:
- clicking a Starchart mark to jump to its place in the Conversation;
- the Starchart legend.

A short pickup take after FT1 covers both, together with Open from the app.
