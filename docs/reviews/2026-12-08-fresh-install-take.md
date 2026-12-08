# The fresh-install walkthrough take, 7 to 8 December 2026 (night)

The owner asked for a walkthrough that starts from a fresh install, so the film and the guide show what a new user meets.
This is what ran, what worked, and what went wrong, with the evidence for each.

## How it ran

- **Fresh state:** the personal home store (`~\.constellate`) and the app's folder (`%LOCALAPPDATA%\Constellate`) were
  moved to `D:\Constellate-scratch\fresh-backup-20261207-2340` (nothing deleted; a README there says how to restore).
- **Install, recorded in a terminal:** `git clone` from GitHub into an empty `C:\src`, `pwsh tools/relate/Get-Relate.ps1`,
  a project folder with `RELATE-WASM.md`, then `pwsh demo/live.ps1 -Workspace C:\src\what-can-i-cook`, which built the app
  from the clone and opened it. Recording: `D:\Constellate\video\sources\live\take-fresh\install.mp4`.
- **The walk, in the app, live with real Claude Code:** `take.mp4` in the same folder (24.5 minutes, 2546x1384, gdigrab,
  true colour), its step log `take.md`, the app's stills in `shots\`. The approvals were entered by the operating script on
  the owner's instruction, in the owner's words.
- **The run log:** `%LOCALAPPDATA%\Constellate\logs\constellate-20261207-224256-45924.jsonl`. **The ledger:** the workspace's
  store, cloned read-only to `D:\Constellate-scratch\w22\take-fresh.rl`.

## What worked

| Step | Observed |
|---|---|
| First run | The app opened on the new workspace: no sessions yet, the right panel folded |
| Said once | Session 1 proposed all four items (a project rule, a preference, a practice, one for this task); each was approved |
| Kept as personal | The preference and the practice were kept as personal; the Personal scope showed both, "promoted by you", one workspace seen |
| The Overseer | Under the permission given once in Settings, it sent 3 follow-ups to Coding 2 and 2 to Coding 3 by itself; every one of those turns succeeded (ledger, run log) |
| The result | Served from the app, the page lists 8 ingredients from its Relate graph; eggs, flour, milk and butter give Pancakes |
| Click to chat | Clicking the Overseer's mark scrolled the open chat, eased, to its message, outlined |
| Replay | Go to start, Play, Live |

## What went wrong

| # | Found | Evidence | Fix |
|---|---|---|---|
| 1 | **A fresh clone's first build fails once** with CS2012 on `Constellate.Contracts.dll` ("being used by another process"); the launcher's retry then succeeds | The owner's paste of the terminal; the same error on a clean checkout earlier the same evening. The app's reference to Budget passes `CopilotSkipCliDownload=true`, which flowed on to Contracts, so one build compiled Contracts twice at once into the same `obj` folder (on `main`, "Constellate.Contracts ->" twice; with the fix, once) | `lane/build-once` (e866d23): Budget removes the property on its reference to Contracts. Solution builds; Budget tests 248 of 248. Waiting for the full test run and an independent check |
| 2 | **A chat locked: "This chat cannot be continued here"** | Ledger: Coding 1's second Overseer follow-up (sequence 65) has no recorded result; the app then refuses further turns for that chat, by design of the ledger's rule | To build: when a follow-up has no result (the process ended or was stopped), record that outcome, say so in the chat, and offer to continue the chat in a new turn |
| 3 | **The Overseer kept a plan-only session going** | Session 1's brief said "Only write the plan in this turn"; under the workspace permission the Overseer sent it two follow-ups and it built step 1 | To decide with the owner: the workspace permission covers "each session Constellate starts here"; a session whose brief limits the turn should probably be left alone, or the Overseer should ask |
| 4 | **The run log said nothing about #2** | No warning or error lines in the run log | To build: log a warning when a sent message gets no recorded result |
| 5 | In a fresh install the Memory list opens on **Records**, not Rules | The operating script did not find the rule cards until Rules was pressed | To decide: open on Rules by default (where "Keep as a personal rule…" is) |
| 6 | The Overseer's bubble said "sent on the **operator's** behalf" in the fresh install; earlier takes said "your" | Stills of both takes | To check in the code why the wording changed |
| 7 | The "Start a session" form was logged at 3824x984 when it opened on the 5120-wide screen | Run log, 23:05:02 | To check: the form's first size on a very wide screen |
| 8 | The right panel's default width: 440 instead of 360 moved three layout-sensitive tests (labels at 1440x900, mark positions, the replay transport at the minimum width) | Full App suite on `lane/wider-panel`: 984 passed, 3 failed | Not merged. Better: a wider default only on wide windows, and save a width only once the person drags it (the independent check's finding). In the take the panel was dragged wider by hand |
| 9 | The app was closed at 23:06:47 UTC, before the second project and the closing shot | Run log: "The system or the app asked to quit", ended normally. The owner closed it: "it seemed that it was working strangely" (the locked chat of finding 2, and slow loading) | The take is complete up to the second feature; the second project is to be recorded |
| 10 | **No place to talk to an agent once its process ended** | The owner: "after there was no chat section where I or you could talk to it". The message box exists only while the session's Claude Code process runs; after the turn ends or another session starts, the chat shows its history and no box (or "This chat cannot be continued here") | To build: a message box always at the foot of the Conversation. While the process runs it sends there; when it has ended, it says so and sends your message as a new turn that continues the chat (resume, for a kept chat) or starts a session in the same task with your message, never silently. Built on `lane/chat-always`: the box stays, its button names what it does (Send, Resume and send, Start session and send), the words stay until a turn takes them; the cause, the three-minute limit, is now 15 minutes idle with a 2-hour cap, both settings ([build-authority.md](../build-authority.md), 8 December; [PE2](../contract-decisions-chat-always.md)) |
| 11 | **The chat loaded late, and at first showed nothing** | The owner: "the chat loaded late and at the start it was not loading" | To check and fix: what the Conversation shows before a session's first event (an empty panel or "Choose a session"); it should say what it is waiting for, and show the brief at once. Built on `lane/chat-always`: before its start is recorded the Conversation shows the brief, whether it is saved, and "Starting Claude Code… 12 s"; with none chosen it shows the newest live session |

## Privacy

At about 1,320 seconds into `take.mp4`, the Windows notification panel was open over the recorded area and shows the
owner's notifications. That stretch must be cut from anything made from this take, and the file is never published as is.

## Not covered

The second project (personal items arriving in a new workspace), the closing shot, Copilot and Codex, the Mac.
