# The architecture: what Constellate is meant to be, and what works today

7 December 2026. One picture of the whole design, drawn in Starchart, a visual notation for coding agents: the
product's own visual language ([`design/agentic-workspace-visual-language.md`](design/agentic-workspace-visual-language.md)
and [`design/graph-visual-language.md`](design/graph-visual-language.md)). **Solid** is built and verified. **Dashed**
is built and not yet run where it matters, and says so in words: "built, not yet run". **Dashed and dim** is designed
and comes next, and says "next". The app draws a rule's revisions the same way: a dashed mark is something not yet
settled. The key at the top right of the picture names every mark it uses: the three states; you, a ring with a dot; a
coding-agent session, a hexagon with its harness's monogram (CC Claude Code, CX Codex, CP GitHub Copilot); the
Overseer, a double hexagon in violet; a Relate store, Relate's own mark; and the four colours of link: white for what
comes from you, orange for what is observed in a session, grey for rule words, reads and writes, and violet for the
Overseer's follow-ups. Every part of the picture is a row of the
[status table](#what-is-built-today-and-what-comes-next), with the file, test or record that proves it. The ambition
behind the design, and its honesty rules, are in [`vision.md`](vision.md).

[![The architecture of Constellate in four bands: You, The One Harness, Shared memory in Relate, and The Overseer on a leash, with a strip of ways to read the recorded run's ledger and the history derived from Git without the app. The ledger is drawn as the path from a passing check back to your sentence. Solid parts work today; dashed parts are built and not yet run; dashed and dim parts are designed and next.](images/architecture/architecture.png)](images/architecture/architecture.svg)

The picture is [`images/architecture/architecture.svg`](images/architecture/architecture.svg) (1920 by 1080, readable
as a video frame). The film version ([`images/brand/intro/arch-v2/`](images/brand/intro/arch-v2/)), 24.5 seconds with
no sound, first shows the whole design dashed and dim, with the key beside it from the first second. Then the camera
pushes in on each band in turn, the rest of the picture shaded, while what works today lights: its fill, a thicker
frame that settles, and its words at full strength. What is built and not yet run stays dashed. Each link lights with
the later of the two parts it joins, so nothing solid runs into a part still drawn as designed, and particles run
along the lit links only while their band is in view. Inside the ledger, the path then lights from a passing check
back to your sentence, as the app lights it. The film ends on the whole picture, as above, with the caption "Solid:
works today. Dashed: not yet."; the key beside it carries the three states.

## The four bands

**You.** You work in one desktop app: Workspace, Timeline, Memory and Presence views, with an Inspector and a
Conversation beside them. It runs on Windows. Its window has not yet opened on a Mac or on Linux. What has run on both
is the app's own headless replay check (`--verify-replay`): it passed on GitHub's macOS and Linux runners on
5 December, before the platform layer of 7 December (task M1). The bundle for both Mac chips is cross-compiled on
Windows; its first run on a Mac is task M2. You start sessions and type to them. You approve rules in the composer:
your sentence becomes the rule, word for word, and a rule, preference or practice said in the chat is kept only after
you approve it. You give the Overseer its leash. For one session that means Send, which sends its drafted follow-up
once, or Keep going, which sends the next draft after each stop; on 7 December Keep going took a session through
every step of its plan. Keep going stops at a cap, five messages unless you change it in Settings, and you can take it
back at any time: tests cover both, and neither has been seen in a live run. A standing permission per workspace, or
for every workspace, is built in Settings and recorded in the ledger. No person has given it in a live run yet.

**The One Harness.** Constellate starts and drives coding-agent sessions, each with its role, its model and its task.
Today that means Claude Code. A recorder watches each session through Claude Code's hooks and its output stream
and observes its tool calls, the files it writes and its turns. A check runs on the file a session wrote, on this
computer, with no model. Recording the words an agent writes between tool calls is built. So is continuing a kept chat
after a restart, and Git observation: the commit that holds the exact bytes a session wrote, recorded beside the file.
None of the three has been run with a live session. Codex and GitHub Copilot as live sessions in the same loop are
designed and come after the submission.

**Shared memory in Relate.** The mind host runs inside the app's process. It is the only writer of the workspace
ledger. Agents reach it through four MCP tools on this computer only: `read_decision`, `list_decisions`,
`read_evidence` and `propose_revision`. None of them approves. `list_decisions` returns keys and no words, and
`read_decision` returns a rule's words and records the delivery. The ledger is a Relate directory store in `.relate/`,
held by `relate serve` and written with fixed Cypher statements and parameters. It holds who was given which rule, and
what each session made: sessions, deliveries, revisions, files, checks, proposals, approvals and the Overseer's
permissions.

The picture draws the ledger as the path its own query, `LedgerStatements.Trace`, follows: from a check to the file it
ran against (`CHECKED_AGAINST`), to the session that produced that file (`PRODUCED`), to the packet the session
received (`RECEIVED`), to the revision in that packet (`INCLUDES`), and to the words the revision came from
(`DERIVED_FROM`): your sentence. A revision `SUPERSEDES` the one it replaced. The same query also returns who proposed
the revision (`PROPOSED_BY`) and the check that supported it (`SUPPORTED_BY`); the picture leaves those two out. This
is why the ledger is a graph. `.mind/` keeps the words of the rules; the graph keeps who received which words and what
came of them, so one path query answers who still holds a replaced rule, what they wrote, and which check failed:
[`demo/queries/01-stale-work.cypher`](../demo/queries/01-stale-work.cypher). It follows `SUPERSEDES*1..`, so a session
that holds the rule from three revisions ago is found the same way.

Memory is kept at levels. An item said in the chat is kept for the session, the task or the workspace, and the Memory
view lists each with its kind and scope. A later session receives the workspace's items: seen on 7 December. Giving a
task's items to the task's later sessions, and a session its own kept chat after a restart, are built and not yet run,
so the picture draws "task" and "session" dashed. The fourth level is you: your personal store is your own Relate
store outside every repository. When a workspace opens, the mind host copies your personal items into that
workspace's ledger (`PersonalOverlayService`, which has no HTTP route and no MCP tool, so no session can reach it), and
sessions in every workspace receive them, marked personal. Approved rules also travel with the repository as Markdown
files in `.mind/`. Memory shared across harnesses is designed. It waits for a second live harness.

Two kinds of graph can be read without the app, as single-file `.rl` Relate stores in Git. One is the recorded run's
ledger, `demo/constellate-loop.rl`: `tools/snapshot/New-LoopSnapshot.ps1` replays the recording and clones the store.
The others hold instruction history derived from Git (`demo/constellate-build.rl` and `demo/outside/*.rl`): a separate
graph that a tool writes from Git facts, labelled as derived from Git, and not a workspace ledger. A live workspace's
own ledger is never exported to a `.rl` file. Your own agent reads the stores on Relate's own MCP server, and one
`relate query` line reads them in a terminal. A browser tab runs Relate's WebAssembly build, which cannot open a `.rl`
file: the page fills an in-memory store from the data files exported from the stores, with fixed statements whose
values are all parameters, and checks its counts against the committed store's. The goose and browser-use stores do
not run in its Cypher box, because an exact copy cannot be filled from their data. In the app, the Memory view's Git
history scope reads the stores derived from Git, read-only.

**The Overseer, on a leash.** The Overseer lives in the app. It follows fixed rules and uses no model. It reads the
ledger and says when a session holds a rule that an approved one has since replaced. When a session stops with plan
steps open, it drafts the next step from a template, quoting your practices and asking its questions. It sends the
draft only with your permission. Each follow-up is recorded in the ledger first, then sent to the session on your
behalf. The finer permissions are designed and not built: ask for the checks, answer "shall I go on?", retry once,
start the next session, quiet hours, tell me. So are usage budgets, hand-over between subscriptions and harnesses, and
an Overseer backed by a model. Usage readers and a hand-over policy are built with tests, and the app has a chip that
reads an account's usage when you press Refresh, but no budget or hand-over works from end to end yet.

## What is built today, and what comes next

Status is one of three. **Built and verified**: the code and its tests are on `main`, and the part has been seen
working. **Built, not yet run**: the code and its tests are on `main`, but it has not run where it matters (a live
session, a person's consent, a Mac). **Designed**: it is in the design documents and not built, or not working from end
to end. The work of 7 December reached `main` in the merge 06b4ee4; each row below names its own commit where it has
one. Where the evidence was in doubt, the weaker status was chosen. "In the picture" says whether the part is drawn;
the parts that are not drawn are kept here so that nothing built or promised goes unlisted.

| Part | Band | Status | In the picture | Proof |
|---|---|---|---|---|
| The desktop app on Windows: Workspace, Timeline, Memory and Presence views, Inspector, Conversation | You | Built and verified | Yes | Live in the app on 6 and 7 December ([live take](reviews/2026-12-06-live-take.md), [walkthrough](reviews/2026-12-07-live-walkthrough.md)); captures in [`images/app/`](images/app/); `tests/Constellate.App.Tests/` |
| The composer: only you approve, and your sentence becomes the rule word for word | You | Built and verified | Yes | Live take of 6 December (the sentence entered in the composer, then "Approve rule"; a script did it on the owner's instruction); `LiveLedgerTests.TypedSendPreservesExactWordsThroughActualHostAndStoreAndReplayCannotApprove` |
| Rules, preferences and practices said in the chat, kept on your approval | You | Built and verified | Yes | [Walkthrough](reviews/2026-12-07-live-walkthrough.md), "Said once, four items"; `ChatMemoryTests.APracticeSaidInTheChatWaitsIsKeptWordForWordOnApprovalAndALaterSessionReceivesItAsAPractice` |
| Your permission for one session: Send, or Keep going | You, Overseer | Built and verified | Yes | Walkthrough: Keep going took session 2 through every plan step (pressed by the operating script on the owner's standing instruction); the buttons "Send" and "Keep going" in `MainWindow.OverseerPlan.cs`; `OverseerPlanTests`, `RealLedgerFlowTests.OverseerPlan` |
| Keep going's cap (five messages unless changed in Settings), and taking it back | You, Overseer | Built, not yet run | Yes | `OverseerPlanTests.KeepGoingStopsAtItsCapRevokeStopsItAndTheSessionCannotGiveItToItself`; the cap in `AppSettings.cs` (`OverseerPermissionEvent.DefaultCap`); neither the cap reached nor "Revoke permission" pressed in a live run |
| Settings: the Overseer's permission per workspace and for every workspace, recorded in the ledger | You | Built, not yet run | Yes | On `main` (82a53e8, merged at 06b4ee4) after an independent check; `AppSettingsTests`, `OverseerStandingTests`, `RealLedgerFlowTests.OverseerStanding`; not used in a live run yet |
| The app on macOS and Linux | You | Built, not yet run | Yes | The platform layer and the Mac bundle are on `main` (f5291c0, task M1): the bundle for both Mac chips is cross-compiled on Windows, and `PlatformArchitectureTests` keep system checks in one layer. The window has not opened on a Mac or on Linux; a first run on GitHub's Mac is task M2, once the repository is public ([cross-platform](cross-platform/README.md)). What has run: the app's headless replay check (`demo/replay.ps1 -Verify` runs `src/Constellate.App` with `--verify-replay`) in [`judge-path.yml`](../.github/workflows/judge-path.yml), passed on GitHub's macOS and Linux runners on 5 December, before M1 ([status](status.md), "Platforms") |
| Dictation: voice writes, you send | You | Designed | No | [`design/application.md`](design/application.md), "Speaking"; not built |
| Claude Code sessions started and driven by Constellate, with role, model and task | One Harness | Built and verified | Yes | Live take: four sessions started with `--model sonnet`, 23 then 24 of 24 rows; walkthrough; `LiveLaunchTests`, `WalkthroughEndToEndTests` |
| The recorder: Claude Code's hooks and its output stream, observing tool calls, files written and turns | One Harness | Built and verified | Yes | Walkthrough: the Timeline drew session 2 at work with the tool it was calling; `src/Constellate.Recorder.Hooks/`; `AgentAtWorkTests`, `ClaudeFileSchemaTests` (in `ClaudeFileProduction07Tests.cs`) |
| The agent's words while it works (`InterimWordsObserved`) | One Harness | Built, not yet run | Yes | On `main` (ac0b4c6, merged at 06b4ee4); `ClaudeBriefWordsTests`, `InterimWordsStoreTests`, `ChatBubblesTests` ([decision](contract-decisions-interim-words.md)); no live session since |
| Checks on the file a session wrote, run on this computer with no model | One Harness | Built and verified | Yes | Live take: the recovery check failed with 23 of 24 rows, then passed with 24 of 24; `src/Constellate.Checks/`; `CheckpointStoryTests` |
| Git observation: the commit that holds the exact bytes a session wrote, recorded beside the file (the file's own record unchanged) and listed in the Inspector; off by default, on with a hand-over's file-tool consent | One Harness | Built, not yet run | No | `src/Constellate.App/ArtifactCommitProjection.cs`; `GitHeadObservationTests` (the repository's HEAD, read without running its commands), `RealLedgerFlowTests.GitObservations` (the host's watcher with real Git and a real Relate process), `ArtifactCommitProjectionTests`, `HandoverTests.GitObservationsUseNormalAppConsentAndRealHostLedgerThenRenderSeparateFencedMemberships`; accepted with a controlled recipient ([review](reviews/2026-11-29-c9-git-commit-observation.md)); not run with a live session |
| A chat continued after a restart: the session level of memory | One Harness, Shared memory | Built, not yet run | Yes (the One Harness's chip, and "session" in the ledger) | On `main` (ecc8b22, task P2); `ChatResumeTests`, `RealLedgerFlowTests.ChatResume`; a real restart with a real session is task P5, not done |
| Open the result the agents built, served on this computer only | One Harness | Built and verified | No | Walkthrough: the page the sessions built was served from the workspace on `127.0.0.1` and answered "Pancakes" |
| Codex and GitHub Copilot as live sessions in the loop | One Harness | Designed | Yes | A Copilot recorder exists (`src/Constellate.Recorder.Ahp/`); its replay is authored and labelled so. A Codex process read one rule in qualification ([track C](tracks/C-standard-cli-qualification.md)). Neither runs in the loop ([status](status.md), "Other harnesses") |
| Sub-agents and worktrees drawn on the canvas | One Harness | Designed | No | [`design/application.md`](design/application.md), "How harnesses are really used"; the host has tested observation foundations (`ClaudeSubagentObservationTests`), and nothing is drawn |
| Mind host: the ledger's only writer; four MCP tools; MCP and HTTP on this computer only | Shared memory | Built and verified | Yes | `src/Constellate.Mind.Host/MindHost.cs` listens on the loopback address; `AgentTools.cs`; `StdioBridgeTests.ActualStdioChildForwardsOnlyFourToolsWithExactHostResultsAndErrors`; every live run |
| The workspace ledger: a Relate directory store in `.relate/`, held by `relate serve`, written with fixed Cypher and parameters | Shared memory | Built and verified | Yes | `src/Constellate.Store.Relate/LedgerStatements.cs`, `RelateProcess.cs`; `StoreBehaviorTests`, `CheckpointStoryTests` against a real Relate process; the store of the recorded run, `demo/constellate-loop.rl` |
| The path in the ledger from a check back to your sentence (`LedgerStatements.Trace`), and one query for who still holds a replaced rule | Shared memory | Built and verified | Yes (drawn inside the ledger) | Live take, at 122.5 s: "The white path lights from the passing check through the file, the session, the delivery and the rule to the sentence. Five hops."; `CheckpointStoryTests` (`TraceAsync`); [`demo/queries/01-stale-work.cypher`](../demo/queries/01-stale-work.cypher) against `demo/constellate-loop.rl` in `StoreQueryTests.RecordedRunRowsFromTheStoreCallsEqualDemoQueriesOneAndTwo` and [`Test-Submission.ps1`](../tools/submission/Test-Submission.ps1) |
| Items kept for the session, the task or the workspace in one ledger, each listed with its kind and scope in the Memory view; the workspace's items given to a later session | Shared memory | Built and verified | Yes ("workspace" drawn solid; "session" and "task" dashed, as the rows on resume and on continuing a task) | Walkthrough: "Said once, four items" (a task item approved "for this task", each item listed with its kind and scope) and "Every agent receives it" (session 2 received the rule, the preference and the practice); `MemoryLadderTests` |
| A task's items given to its later sessions (continue the open task) | Shared memory | Built, not yet run | Yes ("task" in the ledger) | On `main` (1fe62d8) after the walkthrough's finding 6, which the walkthrough build 6ce0e54 did not have; `RealLedgerFlowTests.ContinueTask` |
| Your personal store: your own Relate store outside every repository, copied by the mind host into each workspace's ledger and given to sessions there, marked personal | Shared memory | Built and verified | Yes | Walkthrough: a fresh second workspace's first session received the personal preference and practice; `PersonalOverlayService.cs` (no HTTP route, no MCP tool); `PersonalMindTests`, `MemoryLadderTests`, `HomeStoreTests.EveryStatementThatWritesTheHomeStoreIsAConstantWithParameters` |
| `.mind/`: approved rules as Markdown, in Git | Shared memory | Built and verified | Yes | `MindPublisherTests`, `SharedMindLifecycleTests` against a real Relate process; the `.mind/` of live workspaces held the approved revision history ([review](reviews/2026-12-04-playback-and-selected-source.md)) |
| Relate in the header: each write the store confirms, named as it happens | Shared memory | Built and verified | No | On `main` (156354a, task W12); `RelateWriteTests` |
| Ask the mind: AgentMemory recall on the same store, with local embeddings | Shared memory | Built, not yet run | No | Off by default (`--memory-ollama`); `MemoryCoexistenceTests`, `HostMemoryTests`, `MemorySearchTests` with controlled embeddings ([track](tracks/D-memory-search.md)); not shown in a live run |
| Memory shared across harnesses | Shared memory | Designed | Yes | [`design/application.md`](design/application.md), "Harness, the cross-cut"; it needs a second live harness |
| `.rl` stores in Git: the recorded run's ledger, and instruction history derived from Git (a separate graph, not a workspace ledger) | Read without the app | Built and verified | Yes | `demo/constellate-loop.rl`, made by `tools/snapshot/New-LoopSnapshot.ps1` (it replays the recording and clones the store); `demo/constellate-build.rl` and `demo/outside/*.rl`, written by `tools/buildgraph/` from Git facts; [`Test-Submission.ps1`](../tools/submission/Test-Submission.ps1). A live workspace's ledger is never exported to `.rl` |
| The Memory view's Git history scope: the stores derived from Git, read in the app with fixed, read-only Cypher | Shared memory | Built and verified | No; its stores are the `.rl` box | [Status](status.md), "Git history in the app": opened in the real app on 6 December and checked by two independent agents; `MemoryView.BuildHistory.cs`, `BuildStoreReader.cs`; `BuildHistoryTests` |
| A browser tab: Relate's WebAssembly build, filled from the stores' exports | Read without the app | Built and verified | Yes | [`explore/`](explore/), "Run Cypher here": the build cannot open a `.rl` file, so the page fills an in-memory store from the data files in `explore/data/`, with fixed statements whose values are all parameters, and checks its counts against the committed store's; the goose and browser-use stores do not run in its Cypher box ([status](status.md), "Outside repositories"); `explore/test/check-browser.mjs` (headless Chrome) and `check-other-browsers.mjs` (WebKit, Firefox) |
| Your own agent on Relate's own MCP server, read-only | Read without the app | Built and verified | Yes | [`demo/agent/`](../demo/agent/): `New-McpConfig.ps1` and a real `transcript.md`; run on Windows only |
| One line in a terminal: `relate query --read-only` | Read without the app | Built and verified | Yes | README, "First result in 30 seconds"; [`judge-path.yml`](../.github/workflows/judge-path.yml) passed on GitHub's Windows, Linux and macOS runners on 5 December |
| The Overseer in the app, rule-based, with no model: it notices a replaced rule | Overseer | Built and verified | Yes | [The public recording](images/app/overseer-guidance.png); `src/Constellate.App/OverseerGuidance.cs`; `OverseerGuidanceTests` |
| Keeps a session on your plan: a follow-up drafted from a template, recorded, then sent | Overseer | Built and verified | Yes | Walkthrough: the draft named steps 3 to 5, quoted the practice and the preference, and asked about the tests; `MainWindow.OverseerPlan.cs` and `LiveWorkspaceSession.SessionCommands.cs` (saved through the host, then dispatched); `OverseerPlanTests` |
| One fixed rule read sent with your consent, once | Overseer | Built, not yet run | No | `OverseerPermissionTests` (nine headless tests; a session cannot give itself the permission, the host answers 403), `RealLedgerFlowTests.Overseer`; run once on 3 December with consent from a test fixture; a person's consent is task P6 |
| Finer permissions: ask for the checks, answer "shall I go on?", retry once, start the next session, quiet hours, tell me; a spend cap in money | Overseer | Designed | Yes | [`design/overseer-permissions.md`](design/overseer-permissions.md), permissions 2 to 7 |
| Usage budgets, and hand-over between subscriptions and harnesses | Overseer | Designed | Yes | Readers and a policy are built with tests (`src/Constellate.Budget/`; `ClaudeUsageTests`, `CodexUsageTests`, `HandoverPolicyTests`; the host's `HandoffHostTests`); the gauge and a live hand-over are not built from end to end ([vision](vision.md)) |
| An account's usage in the app, read when you press Refresh | Overseer | Built, not yet run | No | `MainWindow.Allowance.cs`, [`AllowanceWindows.md`](../src/Constellate.App/AllowanceWindows.md); `AllowanceTests`; no record of it seen with a live account in this delivery |
| An Overseer backed by a model | Overseer | Designed | Yes | [`design/application.md`](design/application.md), "The overseer's model"; [status](status.md): not built |
| The run log, one file per run on each system, never holding words or keys | All | Windows: built and verified. macOS and Linux: built, not yet run | No | On `main` (7c6b737, merged at 06b4ee4); `RunLogTests`, among them `ALiveRunsLogHoldsWhatHappenedAndNeverTheWordsTheTokenTheUserOrTheHome`; read on Windows on 7 December ([diagnostics](cross-platform/diagnostics.md)) |

The links in the picture, each drawn in the direction of what flows:

| Link | Status | Proof |
|---|---|---|
| Your words, from the app to a session | Built and verified | Walkthrough: briefs and follow-ups typed in the app reached Claude Code |
| Your approval, from the composer to the mind host | Built and verified | Live take; `LiveLedgerTests` |
| Your permission, to the Overseer | Built and verified | Walkthrough (one session, Keep going); the cap, taking it back and the workspace and general levels are the dashed rows above |
| Rule words, as read, from the mind host to a session | Built and verified | `read_decision` returns the words and records the delivery; [`demo/queries/01-stale-work.cypher`](../demo/queries/01-stale-work.cypher) |
| Tool calls, files, turns and checks, observed, to the mind host | Built and verified | Live take and walkthrough; the host's `/events` and `/checks` routes in `MindHost.cs` |
| One writer, parameterized Cypher, from the mind host to the ledger | Built and verified | `LedgerStatements.cs`; `StoreBehaviorTests` |
| Your personal store into the ledger, copied in by the mind host when a workspace opens | Built and verified | `PersonalOverlayService.cs` in `Constellate.Mind.Host` (no HTTP route, no MCP tool; the app calls it); walkthrough, "Personal in another project" |
| The ledger to `.mind/`, approved rules as Markdown | Built and verified | `MindPublisherTests` |
| The Overseer reads the ledger | Built and verified | `OverseerGuidanceTests`, `OverseerPlanTests` |
| The Overseer's follow-ups, recorded, then sent to the session on your behalf | Built and verified | Walkthrough; `LiveWorkspaceSession.SessionCommands.cs` |
| Rule words to Codex and Copilot sessions, branching from the line to Claude Code | Designed | As the row on other harnesses above |

**In short.** Today Constellate drives Claude Code on Windows. Every delivery, file, check, proposal and approval goes
into the workspace's Relate ledger through one writer, and one path leads from a passing check back to your sentence.
Your sentence is kept as the rule. Your personal practices reach sessions in every workspace. The Overseer keeps a
session on your plan with your permission. Anyone can read the recorded run's ledger, and the instruction history
derived from Git, from committed `.rl` stores without the app. Next come Codex and Copilot as live harnesses, memory
across harnesses, usage budgets and hand-over, the finer permissions, a model-backed Overseer, and the app's first run
on a Mac.

## Where the data lives on disk

| Path | What | In Git |
|---|---|---|
| `.relate/` in the repository you work on (the store in `.relate/store/`) | The workspace ledger, a Relate directory store held by `relate serve`; the folder ignores itself | No |
| `%LOCALAPPDATA%\Constellate\live\run-*\store` (under `~/Library/Application Support/Constellate/live` on macOS, `~/.local/share/Constellate/live` on Linux) | The ledger of a workspace the app creates itself, when you start without choosing a repository; its checkout is `run-*\workspace` beside it (`LiveWorkspaceStorage.cs`) | No |
| `.mind/` in the repository you work on | Approved rules and their sentences, as a Relate Markdown store | Yes, there |
| `<your profile>/.constellate/home` | Your personal store, a Relate directory store outside every repository | No |
| `%LOCALAPPDATA%\Constellate\settings.json` (`~/Library/Application Support/Constellate` on macOS, `~/.local/share/Constellate` on Linux) | The app's settings, among them the Overseer's general permission | No |
| `%LOCALAPPDATA%\Constellate\logs`, `~/Library/Logs/Constellate`, `$XDG_STATE_HOME/constellate/logs` | The run log, one JSON-lines file per run, the newest 20 kept | No |
| `demo/*.rl`, `demo/outside/*.rl` | Single-file Relate stores: the recorded run's ledger, this repository's build history and three outside repositories' instruction history (both derived from Git) | Yes |
| `docs/explore/data/` | The explorer's data files, exported from the stores by fixed queries; the browser tab fills its store from them | Yes |
| `.relate/replay/run-*/store/` | A fresh isolated store for each replay run | No |

## What never happens

- **No model in the write path.** A rule's words are the sentence you approved, kept as written. The mind host writes
  the ledger with fixed Cypher statements and parameters. No statement is built from text that an agent or a model
  supplied.
- **Only you approve.** Agents have four tools, and none of them approves. A proposal waits until you answer it in the
  composer.
- **The Overseer acts only with your permission.** It never approves or withdraws a rule, never answers a harness's
  tool-permission prompt, never pushes, publishes or deletes, and never raises its own cap. It never acts on a session
  that Constellate did not start, and a session cannot give it permission.
- **Draw only what was observed.** What cannot be observed is shown as "not reported", and no number is made up.
- **Relate is the only database.** The ledger, the personal store, `.mind/` and the snapshots are all Relate stores.
- **The run log holds no words.** No rule's words, chat, brief, prompt, key or token goes into it.

## Words

Session, harness, decision, revision, packet, delivery, artifact, check and mind host are defined in
[`AGENTS.md`, "Words"](../AGENTS.md#words).

## How the picture and the film are made

`images/architecture/build_architecture.py` holds the layout and the words, placed by hand. It writes the SVG, with
subsets of Inter 4.001 and JetBrains Mono 2.304 (SIL Open Font License 1.1, disclosed in
[`reuse.md`](reuse.md) and [`THIRD-PARTY-NOTICES.md`](../THIRD-PARTY-NOTICES.md), with a notice inside the SVG) and the
Relate mark embedded, and the HyperFrames composition in `images/brand/intro/arch-v2/`. With `--chrome` it also writes
the PNG, rendered by headless Chrome. It fails if a line of text leaves its box, overlaps another line, is smaller than
16 px, or falls below 4.5:1 contrast on its background, and if a status word runs into its tag; the harness monograms
are checked too, also as they start, dim, in the film. Each caption of the film is checked for its width, left of the
key, and for its time on screen: at least 0.5 s and 0.3 s a word. Dim never applies to words: dim text is the grey
`#9299ab` at full opacity. The lowest ratio in the picture is 5.26:1, for the dim grey on a raised box. The film is
rendered with `npx hyperframes@0.9.9 render` from a copy in the video kit, outside this repository.
