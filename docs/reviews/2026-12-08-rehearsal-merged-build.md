# The walkthrough as a fresh install on the merged build: a rehearsal (8 December 2026, 05:20)

The lead agent ran the whole walkthrough on `main` at `caf75c7` (U3, the chat you can always talk to, merged), as a fresh
install, live, with real Claude Code. The first take's state and folders were moved aside to
`D:\Constellate-scratch\fresh-backup-20261208-take1` first, so nothing was remembered.

**This is a rehearsal and a test, not the film take.** The 5120×1440 screen was off; Windows saw only the 25-inch
2560×1440 display at 175% scaling, so the app ran in a 1463×775 working area (about what a 14-inch MacBook gives).
The film take waits for the wide screen, so its footage matches the earlier screens. The install part was not
recorded: the terminal was placed on the missing screen. The app part was recorded:
`D:\Constellate\video\sources\live\take-fresh-2\take.mkv`, with its log `take.md` and its stills in `shots\`.

The approvals were entered by the operating script on the owner's instruction, in the owner's words.

## What worked

| Step | Seen |
|---|---|
| Install | `git clone` from GitHub (`caf75c7`), `pwsh tools/relate/Get-Relate.ps1` (SHA-256 checked), a workspace folder with one note, `pwsh demo/live.ps1 -Workspace …`: the app opened on the new workspace in about a minute |
| First run | No sessions, the right panel folded; the chevron unfolds Inspector, Conversation, Memory. Readable at 175% |
| Memory said once | Session 1 wrote `PLAN.md` (five steps) and proposed four items; each was approved in the composer, word for word (project rule, preference, practice, the item for this task) |
| Personal memory | The preference and the practice kept as personal: the home store at `~\.constellate\home` shows both, each "Overridden in this workspace by the workspace's own item" (local beats general) |
| Memory views | List, Mixed and Graph; scopes Workspace, Personal, Task, Session |
| The Overseer | Permission given once in Settings for this workspace. It then sent session 1 five follow-ups **by itself**, "sent on your behalf · under your workspace permission · n of 5", each naming the open steps, your practices (KISS, DRY, SRP; unit and integration tests) and the next step, and stopped with "every step ticked" (run log: `overseer send` 1–5, `overseer stop`) |
| The result | Opened from the app (served on 127.0.0.1, opened in the browser). Checked headless: Relate's WebAssembly build loads, 12 ingredients come from the graph, eggs + flour + milk + butter → Pancakes. The agents' own tests: `node --test`, 16 of 16 pass |
| Replay | Go to start → 0 sessions, read-only; Play → the run plays back to 04:29:47 in about 35 s; Latest → live |
| Click to chat | With the Conversation open, a click on a Claude reply mark rings the mark and scrolls the chat to that reply, outlined; a second click scrolls back to the first reply |
| The chat box (U3) | "Message this session · Send" at the foot; a message to the live session was taken as its next turn and `README.md` written 6 s later |
| The second session, a new feature | After session 1's process ended on its idle limit, Start session… was enabled again. Session 2 continued the open task with a new feature (recipes you are one ingredient short of), added three steps, and the Overseer kept it going by itself until every step was ticked. Checked headless: eggs + flour + milk → "Almost there: Pancakes (missing: butter)". Tests 20 of 20 |
| A second project | Films I love, its own folder and ledger, a brief that says nothing about how you work. Memory shows "From your personal memory · 2 · read-only copies": your practice and preference. Its plan has a test step. The Overseer's draft quotes your personal practices (KISS, DRY, SRP; unit and integration tests). With Keep going (this session only; no workspace permission there) it sent 5 of 5 and stopped at "cap reached"; the session read both personal items (2 recorded deliveries). The page lists five films and their directors from a Relate graph |

## Problems found

| # | Problem | Where it goes |
|---|---|---|
| 1 | **A new session cannot start while the previous one idles.** The app runs one owned Claude Code process at a time (`CanStartBrief` needs the last brief completed); with U3's 15-minute idle limit "Start session…" stays greyed for up to 15 minutes after a turn, nothing says why, and nothing ends the idle process. It blocked the walkthrough's second session | R1 (workflow `rehearsal-fixes`): Start ends an idle process first, says so in the form; a line says why when a turn is running |
| 2 | **The session cannot run its tests.** Claude: "Step 4 is written, but I haven't run any tests, because Bash is still disabled here." The Overseer asks "Where are the unit and integration tests?"; the agent writes them but cannot run them | The owner's decision (which commands a session may run) |
| 3 | **The Overseer pushes a "plan only" session on.** Session 1's brief ended "Only write the plan in this turn"; under the workspace permission the Overseer sent it on to build (as finding 3 of the first take) | The owner's decision, still open |
| 4 | **Raw markdown in the chat:** `**Is the plan done?**` and backticks shown as typed | R1 |
| 5 | **The replay title** reads `live:4c8b… · connected ledger replay` instead of the workspace's name | R1 |
| 6 | A hover tooltip stayed over the Timeline in the recording after the Open step | The take script now parks the mouse at each phase |
| 7 | The take script pressed the replay buttons by name; by id is certain. The live button is now named "Latest" | Fixed in the take script |
| 8 | A fresh user workspace still shows the "Checkpoint demo · Start checkpoint task" card | Later: show it only where it applies |
| 9 | The store test `SharedMindLifecycleTests.InvalidGraphAndPrecancelledImportCannotLeaveSourceOrRuleFragments` failed in both full runs of 8 December and passed 3 of 3 alone both times | Watch; a cleanup race under load |
| 10 | **A list is not a delivery, by design (LN1).** In the second project the planning turn only called `list_decisions` (keys, kinds, scopes, no words), so 0 deliveries were recorded although its plan already had a test step; the words arrived, and were recorded, when the session read them while building | Truthful as it is; the film and guide say "received" only where a delivery is recorded |
| 11 | The finale's Memory graph opened zoomed on the selected file and, at 175%, cramped: "who received what" did not read | The take script: clear the selection and press Fit graph before the finale |
| 12 | Open opens the page in the default browser, here a personal Edge profile with other tabs | For the film take the page is filmed in a clean browser window, never the personal one |
| 13 | Step 5 of the second project ("serve over http and check the page in a browser") stayed open: Claude said it cannot run a server here and gave the commands to run by hand | Same cause as 2 |

## Files

- Recording, first project: `D:\Constellate\video\sources\live\take-fresh-2\take.mp4` (33 min), log `take.md`
- Recording, second project: `take-second.mp4` (14 min), log `take-second.md`
- Stills: `shots\` (named by tenths of a second and phase); page checks `page-session1.png`, `page-session2.png`, `page-films.png`
- The two projects: `C:\src\what-can-i-cook`, `C:\src\films-i-love`; the clone `C:\src\Constellate`
