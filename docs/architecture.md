# The architecture: what Constellate is meant to be, and what works today

7 December 2026; every row checked again and the picture drawn again on 8 December, after that night's take of the
walkthrough and the runs of 8 December. A developer runs several Claude Code sessions on one repository and changes a
rule; Constellate tells them which sessions still worked from the rule that was replaced, what those sessions made, and
leads from a passing check back to the sentence they approved.

**In short.** Today Constellate drives Claude Code on Windows. Every delivery, file, check, proposal and approval goes
into the workspace's Relate ledger through one writer, and the ledger answers who still holds a replaced rule and leads
from a passing check back to your sentence. No agent approves; your sentence is kept as the rule. Memory is kept at
four levels: the session's own chat, which continues after a restart; the task and the workspace, whose items reach
their later sessions; and you, whose personal practices reach sessions in every workspace. The Overseer keeps a session on your plan with your
permission, given once in Settings for the workspace, or with Keep going for one session, with no limit on messages: it stops and asks
you when three follow-ups in a row bring no new tick. Anyone can
read the recorded run's ledger, the walkthrough's, and the instruction history derived from Git, from committed `.rl`
stores without the app. Next come Codex and Copilot as live harnesses, memory across harnesses, lessons, usage budgets
and hand-over, the finer permissions, a model-backed Overseer, and the app's first run on a Mac. The ambition behind the
design, and its honesty rules, are in [`vision.md`](vision.md).

[![The architecture of Constellate in four bands: You, The One Harness, Shared memory in Relate, and The Overseer on a leash, with a strip of four ways to read the committed stores without the app. Inside the ledger, sessions of the recorded run: the Importer, which still holds a replaced rule and whose file failed with 23 of 24 rows; the Proposer, which received the same replaced rule and made no file; and the Fixer, whose file passed with 24 of 24, with the path from its check back to your sentence. Revision 2 supersedes the replaced one in one hop, was proposed by the Proposer, supported by the failed check and approved by your approval. Solid parts work today; dashed parts are built and tested, with their live run next; dashed and dim parts come next.](images/architecture/architecture.png)](images/architecture/architecture.svg)

For the film and the site the same picture is drawn in Relate's own colours, with Relate's smiling mark on each part
Relate powers: [the three states](images/architecture/architecture-constellate.svg),
[what works today, lit](images/architecture/architecture-constellate-today.svg), and
[the whole design](images/architecture/architecture-constellate-vision.svg) (each with a PNG beside it).

**At a glance**, for the film and the site: [where Constellate is going](images/architecture/architecture-constellate-3d-vision.png) and [what works today](images/architecture/architecture-constellate-3d-today.png), from a 12-second film made with HyperFrames ([`images/brand/intro/arch-v3/`](images/brand/intro/arch-v3/)): each part one glossy layer with its name and one line, Relate as the base that bridges them.

How to read it. The picture is drawn in Starchart, a visual notation for coding agents: the product's own visual
language ([`design/agentic-workspace-visual-language.md`](design/agentic-workspace-visual-language.md) and
[`design/graph-visual-language.md`](design/graph-visual-language.md)). The key at the top right and the labels inside
the ledger name every mark.

- **Solid**: works today: built, tested and seen working. **Dashed**: built and tested, and seeing it where it matters
  comes next, tagged so in words ("live run next", "first run next"). **Dashed and dim**: designed, tagged "next". The
  app draws a rule's revisions the same way: a dashed mark is an assumption or a proposal, still open.
- **Actors**: you, a ring with a dot; a coding-agent session, a hexagon with its harness's monogram (CC Claude Code, CX
  Codex, CP GitHub Copilot); the Overseer, a double hexagon; a Relate store, Relate's own mark (in the Relate
  pictures, Relate's smiling mark on each part Relate powers, and Relate's light blue for the links into and out of a
  Relate store).
- **Links**, in the direction of what flows: white from you, orange for what is observed in a session, grey for rule
  words, reads and writes, violet for the Overseer's follow-ups.
- **Inside the ledger**, each row carries the schema's node label: a check is a square with a tick or a cross, a file
  (an Artifact) a circle, a packet a small square, a revision a diamond, your words a ring with a dot as a speech
  balloon, an approval a white square with your dot.
- **The Overseer is violet**, as the app draws it (`OverseerLineBrush`, `#a28bf5`, in
  `src/Constellate.App/NightChart.axaml`). Starchart's documents draw it as a double-outlined hexagon in paper white,
  dashed; the picture keeps that shape and follows the app's colour.

Every part of the picture is a row of the [status table](#what-is-built-today-and-what-comes-next), with the file, test
or record that proves it. The picture was drawn again on 8 December from those rows: what was seen working in the
walkthrough's take of 7 December on `3f78f18` and on 8 December is lit (the permission given once in Settings for the
workspace, the Overseer stopping with its reason (then at a cap of five, removed on 8 December), the agent's words
while it works, a task's items for its later sessions, and the chat
continued after a restart), and sub-agents and worktrees, which the canvas draws, are added with their live run next.
The picture is [`images/architecture/architecture.svg`](images/architecture/architecture.svg)
(1920 by 1080, readable as a video frame); [How the picture and the films are made](#how-the-picture-and-the-films-are-made)
describes its two films.

## The four bands

**You.** You work in one desktop app: Workspace, Timeline, Memory and Presence views, with an Inspector and a
Conversation beside them. It runs on Windows; its first run on a Mac and on Linux is next. You start sessions and type
to them: the message box at the foot of the Conversation sends your message to a session as its next turn (seen on
8 December). You approve rules in the composer: no agent has a tool that approves, and your sentence becomes the rule,
word for word; a rule, preference or practice said in the chat is kept once it is approved there. You give the
Overseer its leash, once in Settings for the workspace or for one session. Under the permission given once in
Settings, in the walkthrough's take of 7 December, the Overseer kept two sessions going by itself, seven follow-ups in
all; with Keep going, for one session, it took a session through every step of its plan the same day; on 8 December
the cap of five stopped Keep going in a second project. The cap is gone since (8 December): there is no limit on
messages, and the Overseer stops and asks you, with Continue or Take over, when three follow-ups in a row bring no new
tick. Send (once), Take back and the permission for every workspace are built and tested, and seeing them in a live run
is next.

**The One Harness.** Constellate starts and drives coding-agent sessions, each with its role, its model and its task.
Today that means Claude Code. A recorder watches each session through Claude Code's hooks and its output stream and
observes its tool calls, the files it writes, its turns and its words between tool calls (seen in the walkthrough's
take of 7 December). A check runs on the file a session wrote, on this computer, with no model. A session's chat
continues after a restart: the session level of memory. The chat stays in Claude Code's own storage, and Constellate
keeps only a private record of where it is, with no words; on 8 December a real Claude Code session, its workspace
closed and opened again, answered with a codeword it had been told only in its earlier turn. The canvas draws
sub-agents and worktrees as they are observed, built and tested; seeing them in a live run is next. Codex and GitHub
Copilot as live sessions in the same loop are designed and come after the submission.

**Shared memory in Relate.** The mind host runs inside the app's process and is the only writer of the workspace
ledger. Agents reach it through four MCP tools on this computer only: `read_decision`, `list_decisions`,
`read_evidence` and `propose_revision`; none of them approves. The ledger is a Relate directory store in `.relate/`,
held by `relate serve` (Relate 1.0.1), reached over Bolt on 127.0.0.1 and written with fixed Cypher statements and
parameters. It holds sessions, deliveries, revisions, files, checks, proposals, approvals and the Overseer's
permissions. A session lists the items with `list_decisions`, which returns their keys and no words, and reads one
with `read_decision`, which returns its words and records the delivery: in the walkthrough's take each session listed,
then read, and its ledger holds one delivery for each read and none for a list. Memory is kept at levels. An item said
in the chat is kept for the workspace or for one task; the session's level is its own chat, above. A later session
receives the workspace's items, and a task's later sessions receive the task's items: in the walkthrough's take of
7 December, Coding 2 and Coding 3 received the item kept for their task. The fourth level is you: your personal store,
a Relate store outside every repository that the app writes; when a workspace opens, the mind host copies your
personal items into its ledger, and sessions in every workspace receive them, marked personal. Approved rules also
travel with the repository as Markdown in `.mind/`, in Relate's Markdown store format. Memory shared across harnesses
comes next, with a second live harness.

**The Overseer, on a leash.** The Overseer lives in the app, follows fixed rules and uses no model. It says when a
session holds a rule that an approved one has since replaced. When a session stops with plan steps open, it drafts the
next step from a template, quoting your practices and asking its questions, and sends it only with your permission;
each follow-up is recorded in the ledger first, then sent to the session on your behalf. The finer permissions (ask for
the checks, answer "shall I go on?", retry once, start the next session, quiet hours, tell me), usage budgets, hand-over
between subscriptions and harnesses, and an Overseer backed by a model are designed and come next. Usage readers and a
hand-over policy are built with tests; a budget and a hand-over from end to end come next.

**Read it without the app.** Four of Relate's own doors need no app: single-file `.rl` stores committed in Git, made
with `relate clone`; Relate's WebAssembly build in a browser tab; Relate's own MCP server
(`relate serve --mcp stdio --read-only`); and the command line (`relate query --read-only`). The committed stores are
the recorded run's ledger, `demo/constellate-loop.rl`, and instruction history derived from Git
(`demo/constellate-build.rl`, `demo/outside/*.rl`; labelled so, not a workspace ledger). The app never exports a workspace's ledger;
`demo/walkthrough.rl` is the walkthrough's ledger, cloned with `relate clone` after the run and checked for personal
data. The browser tab works from exports: the page fills an in-memory store on Relate's WebAssembly build with data
exported from the `.rl` files, and checks its counts against theirs.

## Why the ledger is a graph, and the two questions it answers

Markdown keeps the words. The graph keeps who got them. `.mind/` holds the words of the rules; the ledger holds who
received which words, what came of them, who proposed a change, on what evidence, and who allowed it. The picture draws
the ledger as sessions of the recorded run (`demo/constellate-loop.rl`), in the schema's own labels and relationships,
and every relationship drawn is in that store. In it, `SUPERSEDES` from revision 2 to the replaced revision is one hop;
the query below follows it to any length (`*1..`), so a session that holds the rule from three revisions ago is found
the same way.

**Left: who still holds a replaced rule.** [`demo/queries/01-stale-work.cypher`](../demo/queries/01-stale-work.cypher)
asks it in one path query:

```cypher
MATCH (:Decision {key: 'import.checkpoint'})-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(replaced:Revision)
MATCH (holder:Session)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(replaced)
WHERE NOT EXISTS { (holder)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(newer:Revision) WHERE (newer)-[:SUPERSEDES*1..]->(replaced) }
OPTIONAL MATCH (holder)-[:PRODUCED]->(artifact:Artifact)
OPTIONAL MATCH (check:Check)-[:CHECKED_AGAINST]->(artifact)
RETURN holder.role AS session,
       replaced.text AS replacedRule,
       artifact.path AS produced,
       check.passed AS checkPassed,
       check.rowCount AS rows,
       check.missing AS missingRows
ORDER BY session
```

Relate 1.0.1's `relate query` takes the statement as an argument or on standard input (it has no file flag). In bash,
from the repository's root (in PowerShell 7: `Get-Content -Raw demo/queries/01-stale-work.cypher | relate query -d
demo/constellate-loop.rl --read-only --markdown`):

```bash
relate query -d demo/constellate-loop.rl --read-only --markdown < demo/queries/01-stale-work.cypher
```

It prints two rows (run on 7 December with the pinned Relate 1.0.1 on Windows, in Git Bash; the Markdown it prints is
shown here rendered):

| session    | replacedRule                                                                                                                                                                                  | produced         | checkPassed | rows   | missingRows |
|------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|------------------|-------------|--------|-------------|
| "Importer" | "Before saving each row, durably advance the checkpoint cursor to that row's ID in a separate commit. Resume by skipping every input row whose ID is less than or equal to the saved cursor." | "ImportBatch.cs" | false       | 23     | [17]        |
| "Proposer" | "Before saving each row, durably advance the checkpoint cursor to that row's ID in a separate commit. Resume by skipping every input row whose ID is less than or equal to the saved cursor." | <null>           | <null>      | <null> | <null>      |

The Importer received the replaced rule, and its file lost row 17. The Proposer received it too, and made no file. The
picture draws both: the Importer's column on the left, and the Proposer's own packet on the diagonal to the replaced
revision.

**Right: from a passing check back to your sentence.** The app's statement is `LedgerStatements.Trace`
(`src/Constellate.Store.Relate/LedgerStatements.cs`), one `MATCH` path of five hops, parameter `$check`:

```cypher
MATCH (c:Check {id:$check})-[:CHECKED_AGAINST]->(a:Artifact)<-[:PRODUCED]-(s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision)-[:DERIVED_FROM]->(i:Interaction)
WHERE p.acknowledgedSequence IS NULL OR a.observedSequence > p.acknowledgedSequence
OPTIONAL MATCH (r)-[:PROPOSED_BY]->(by:Session)
OPTIONAL MATCH (r)-[:SUPPORTED_BY]->(ev:Check)
RETURN c.passed AS passed,a.id AS artifact,s.id AS session,p.id AS packet,r.id AS revision,i.author AS saidBy,
       i.text AS words,by.id AS proposedBy,ev.id AS evidence ORDER BY session,packet,revision,proposedBy,evidence
```

Run read-only on the recorded store with `--param check=observed-17-before:2b2eb63289114730bba4a14fc8c784cb` (the
passing check), it returned one row on 7 December: passed `true`, the Fixer's file, session and packet, revision 2,
said by `you`, the words "The importer must save each row and its checkpoint together.", proposed by the Proposer's
session, on the evidence of the failed check. [`demo/queries/02-path-to-your-words.cypher`](../demo/queries/02-path-to-your-words.cypher)
asks the same path in a form that runs as it is.

**How the app uses these statements.** The app draws and lights both answers from its own projection of the ledger's
events, which it reads from Relate page by page (`LiveLedgerSession.cs`): the path with `ReplayDocument.Trace`, the
holders with `ReplayDocument.StaleHolders`, and the Overseer's notice of a replaced rule the same way
(`OverseerGuidance.cs`). The Cypher runs on Relate in three places: the Inspector's "From Relate" panel shows the
statements and runs them on a click, and says whether the store's rows agree with what is drawn
(`StoreQueryPresentation.CompareTrace` and `CompareStale`; built and tested, its live run next); the app's headless
`--verify-replay` reports both answers from Relate (`ReplayVerification.cs`); and the opt-in live cohort run stops
unless Relate's answers and the drawn ones agree (`LiveCohortRun.cs`, `FixedSourceEvidence.cs`). For the left question the app
runs three statements in place of the one path query above: `RelateMindStore.FindStaleAsync` runs them in one transaction
(`LedgerStatements.StaleHead`, `StaleSupersedes`, `StaleHolders`) and follows the `SUPERSEDES` pairs back from the head
in C# between the second and the third, because the ledger's contract asks it to reject a cycle in a rule's history and
a rule with two heads as data-integrity errors ([`Ledger.md`](../src/Constellate.Contracts/Ledger.md), "Reject revision
supersession cycles" and "test a longer chain and reject a cycle"), which a path match would pass over in silence. No engine
limit is behind it: the store's own write path follows `-[:SUPERSEDES*0..]->` over Bolt (`LedgerProjection.cs`), and
the app's Git history scope runs `*1..` (`BuildStoreReader.cs`). `StaleSupersedes` takes no parameter and reads every
revision-to-revision `SUPERSEDES` pair in the workspace's ledger; scoping it to the rule's own history is a change to
`src/Constellate.Store.Relate/` that this document records for later.

## What is built today, and what comes next

Status is one of three. **Works today**: the code and its tests are on `main`, and the part has been seen working; the
row says where. **Built; live run next**: the code and its tests are on `main`, and seeing it where it matters (a live
session, a person's consent, a Mac) comes next. **Next**: it is in the design documents, and building it, or finishing
it from end to end, comes next. The work of 7 December reached `main` in the merge 06b4ee4, and that of 8 December in
the day's merges (among them 76607cd, the chat you can always talk to, and 6736159, the kept chat continued with a real
session); each row names its own commit where it has one. Where the evidence was in doubt, the weaker status was
chosen. On 8 December every row was checked again against the walkthrough's take of 7 December on `3f78f18` (its step
log, its stills in [`shots.md`](walkthrough/shots.md), and its ledger, `demo/walkthrough.rl`, read with
`relate query --read-only`), the rehearsal and the measured runs of 8 December, and the review records of 7 and
8 December. The parts the picture draws are below; the parts it leaves out follow in a closed list, so that nothing
built or promised goes unlisted.

| Part | Band | Status | Proof |
|---|---|---|---|
| The desktop app on Windows: Workspace, Timeline, Memory and Presence views, Inspector, Conversation | You | Works today | Live in the app on 6, 7 and 8 December ([live take](reviews/2026-12-06-live-take.md), [walkthrough](reviews/2026-12-07-live-walkthrough.md), [rehearsal on a fresh install](reviews/2026-12-08-rehearsal-merged-build.md)); captures in [`images/app/`](images/app/) and [`walkthrough/images/`](walkthrough/images/); `tests/Constellate.App.Tests/` |
| The composer: no agent approves, and your sentence becomes the rule word for word | You | Works today | No agent tool approves: `StdioBridgeTests.ActualStdioChildForwardsOnlyFourToolsWithExactHostResultsAndErrors`; the words: `LiveLedgerTests.TypedSendPreservesExactWordsThroughActualHostAndStoreAndReplayCannotApprove`. In the live take of 6 December the sentence was entered and "Approve rule" pressed by a script on the owner's instruction ([live take](reviews/2026-12-06-live-take.md)), and so were the approvals of 7 and 8 December, in the owner's words; on 30 November the owner typed the sentence in the app (its evidence is not public). Query 06 on `demo/walkthrough.rl` returns the two items approved in the take with `approvedByYou` true ([demo](../demo/README.md#the-walkthroughs-memory)) |
| Rules, preferences and practices said in the chat, kept on your approval | You | Works today | [Walkthrough](reviews/2026-12-07-live-walkthrough.md), "Said once, four items"; on 8 December the four items again, each approved word for word ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)); `ChatMemoryTests.APracticeSaidInTheChatWaitsIsKeptWordForWordOnApprovalAndALaterSessionReceivesItAsAPractice` |
| Your permission for one session: Keep going, the next drafted follow-up after each stop | You, Overseer | Works today | Walkthrough: Keep going took session 2 through every plan step (pressed by the operating script on the owner's standing instruction); on 8 December, in the rehearsal's second project, Keep going for one session sent its follow-ups until the cap ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)); the button "Keep going" in `MainWindow.OverseerPlan.cs`; `OverseerPlanTests`, `RealLedgerFlowTests.OverseerPlan` |
| Send: the drafted follow-up, sent once | You, Overseer | Built; live run next | The button "Send" (`OverseerPlanSend`) in `MainWindow.OverseerPlan.cs`, which takes the same path as Keep going (`SubmitOwnedCommand`); `OverseerPlanTests` and `OverseerStandingTests` press it. Pressing it in a live run is next (the Send of the rehearsal of 8 December is the chat box's, in the closed list below) |
| No limit on messages, the alert when a lot are needed (three follow-ups in a row with no new tick, and every ten; Continue, Take over), and Take back | You, Overseer | Built and tested (8 December, after the final take); live run next | `OverseerAlertTests.ThreeFollowUpsWithNoTickStopTheOverseerWithAnAlertTakeOverAndContinueAreYoursAndTheRunLogSaysSo`, `OverseerStandingTests.TheOverseerSendsMoreThanFiveFollowUpsWhileStepsGetTickedAndStopsWhenEveryStepIsTicked`, `OverseerPlanTests.KeepGoingStopsAndAsksAfterThreeFollowUpsWithNoTickContinueIsANewPermissionAndTheSessionCannotGiveItToItself`, and for a grant recorded with five before this change, which keeps it until you give it again, `OverseerStandingTests.AGrantRecordedWithFiveSaysFiveAndGiveItAgainRecordsTodaysPermissionInItsPlace`; the alert in `MainWindow.OverseerAlert.cs`. Until then Keep going stopped at a cap of five: on 8 December, in the rehearsal's second project, Keep going sent 5 of 5 and stopped at "cap reached" ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md); step log `take-second.md`, 806.9 s); the same day, under a workspace permission with real Claude Code, runs 7 and 8 of the measured runs stopped at "The Overseer sent 5 of 5 messages to this session" ([W14](measures/w14-with-and-without.md)). Pressing "Revoke permission" and **Take back** in a live run is next |
| Items you approve during a session reach it before its next step, and the Overseer's next follow-up quotes them (problem 6 of the [final take](reviews/2026-12-08-final-take.md)) | You, Overseer | Built and tested (8 December); live run next | Each session that may change files is told at launch to look the rules up again before each step: `list_decisions`, then `read_decision` for what applies, a delivery the ledger records (tool returned); no contract change. `ClaudePlanPolicyTests`; with the controlled Claude Code stand-in, `OverseerPlanTests.AnItemApprovedAfterTheSessionStartedIsDeliveredOnItsNextLookupAndQuotedInTheNextFollowUp`. Whether a real session looks again before each step is for a live run |
| Settings: the Overseer's permission per workspace and for every workspace, recorded in the ledger | You | Per workspace: works today. For every workspace: built; live run next | On `main` (82a53e8, merged at 06b4ee4) after an independent check; `AppSettingsTests`, `OverseerStandingTests`, `RealLedgerFlowTests.OverseerStanding`. Per workspace: given once in Settings in the walkthrough's take of 7 December on `3f78f18`, which holds 82a53e8 (pressed by the operating script on the owner's standing instruction; [walkthrough, part 11](walkthrough/README.md#give-it-permission-once-for-the-workspace), pictures 24 to 26); the take's ledger holds it as one `OverseerPermission` (level `workspace`, cap 5, given here, sequence 32), and under it the Overseer sent seven follow-ups by itself, which query 07 returns from `demo/walkthrough.rl` ([demo](../demo/README.md#the-walkthroughs-memory)); again in the rehearsal of 8 December, five follow-ups, "n of 5" ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)). Using the switch for every workspace in a live run is next |
| The app on macOS and Linux | You | Built; first run next | The platform layer and the Mac bundle are on `main` (f5291c0, task M1): the bundle for both Mac chips is cross-compiled on Windows, and `PlatformArchitectureTests` keep system checks in one layer. The window's first run on a Mac is task M2, on GitHub's Mac once the repository is public ([cross-platform](cross-platform/README.md)); on Linux it comes after. What runs there today is the headless replay check (the replay's row in the closed list) |
| Claude Code sessions started and driven by Constellate, with role, model and task | One Harness | Works today | Live take: four sessions started with `--model sonnet`, 23 then 24 of 24 rows; walkthrough; the rehearsal of 8 December; ten sessions in the measured runs of 8 December ([W14](measures/w14-with-and-without.md)); `LiveLaunchTests`, `WalkthroughEndToEndTests` |
| The recorder: Claude Code's hooks and its output stream, observing tool calls, files written and turns | One Harness | Works today | Walkthrough: the Timeline drew session 2 at work with the tool it was calling; the take's ledger holds each tool call as a `ToolCalled` and `ToolReturned` event with its tool's name (`demo/walkthrough.rl`); `src/Constellate.Recorder.Hooks/`; `AgentAtWorkTests`, `ClaudeFileSchemaTests` (in `ClaudeFileProduction07Tests.cs`) |
| The agent's words while it works (`InterimWordsObserved`) | One Harness | Works today | On `main` (ac0b4c6, merged at 06b4ee4); `ClaudeBriefWordsTests`, `InterimWordsStoreTests`, `ChatBubblesTests` ([decision](contract-decisions-interim-words.md)); seen in the walkthrough's take of 7 December on `3f78f18`, which holds ac0b4c6: *Claude Code · while working* in Coding 1's chat ([legend](walkthrough/README.md#2-the-legend-every-mark-first), `chat-working.png`, still 294.5 s, in [shots.md](walkthrough/shots.md#the-legend)) |
| Checks on the file a session wrote, run on this computer with no model | One Harness | Works today | Live take: the recovery check failed with 23 of 24 rows, then passed with 24 of 24; `src/Constellate.Checks/`; `CheckpointStoryTests` |
| The session level of memory: the session's own chat, kept by Claude Code and continued after a restart on the same ledger session (the One Harness's chip; not in the ledger) | One Harness | Works today, with a real session | On `main` (ecc8b22, task P2); `ChatResumeTests`, `RealLedgerFlowTests.ChatResume`; `LiveWorkspaceSession.ChatResume.cs`: Claude Code's saved context stays in Claude Code's own storage, and the only thing kept here is a private record of where it is; `ClaudeChatRetentionTests.TheRecordHoldsNoWordsAndNoCredential`. On 8 December a real Claude Code session (2.1.337, Haiku), its window closed and its workspace opened again, answered with a codeword it had been told only in its earlier turn, on the same native session, while a control session did not know it: `ChatResumeRealTests`, run with the opt-in, the command and output in the [review](reviews/2026-12-08-chat-resume-real.md) (6736159). The restart was modelled in one test process, headless, as `ChatResumeTests` does; the app's own process starting again, on screen, is next |
| Sub-agents and worktrees drawn on the canvas | One Harness | Built; live run next | The Workspace canvas draws observed sub-agents as a tray anchored to their root session (*OBSERVED SUB-AGENTS*, `WorkspaceCanvas.cs`, from `ObservedRunProjection.cs`) and each observed checkout as a band of its own (`WorkspaceCanvas.Worktrees.cs`, `WorktreeProjection.cs`, [`WorktreeBands.md`](../src/Constellate.App/WorktreeBands.md)); `ObservedRunPresentationTests`, `WorktreePresentationTests`; the host's `ClaudeSubagentObservationTests` and `RealLedgerFlowTests.Subagents`, and `ClaudeSubagentHookTests`, with controlled hooks. No session of the walkthrough's take started a sub-agent or a worktree (its ledger, `demo/walkthrough.rl`, holds no such event), so seeing them in a live run is next ([`design/application.md`](design/application.md), "How harnesses are really used") |
| Codex and GitHub Copilot as live sessions in the loop | One Harness | Next | A Copilot recorder exists (`src/Constellate.Recorder.Ahp/`); its replay is authored and labelled so. A Codex process read one rule in qualification ([track C](tracks/C-standard-cli-qualification.md)). Both in the loop, live, come after the submission ([status](status.md), "Other harnesses") |
| Mind host: the ledger's only writer; four MCP tools, none of which approves; MCP and HTTP on this computer only | Shared memory | Works today | `src/Constellate.Mind.Host/MindHost.cs` listens on the loopback address; `AgentTools.cs`; `StdioBridgeTests.ActualStdioChildForwardsOnlyFourToolsWithExactHostResultsAndErrors`; every live run |
| The workspace ledger: a Relate directory store in `.relate/`, held by `relate serve` and reached over Bolt on 127.0.0.1, written with fixed Cypher and parameters | Shared memory | Works today | `src/Constellate.Store.Relate/LedgerStatements.cs`, `RelateProcess.cs` (`relate serve --bolt`, `bolt://127.0.0.1`); Relate 1.0.1 pinned in `tools/relate/releases.json`; `StoreBehaviorTests`, `CheckpointStoryTests` against a real Relate process; the stores of the recorded run and of the walkthrough's take, `demo/constellate-loop.rl` and `demo/walkthrough.rl` |
| The ledger drawn as sessions of the recorded run: who still holds a replaced rule (left: the Importer and the Proposer), and the path from a passing check back to your sentence (right) | Shared memory | Works today | The drawing: the app draws and lights both from its projection of the ledger's events (`ReplayDocument.Trace`, `ReplayDocument.StaleHolders`); the live take, at 122.5 s: "The white path lights from the passing check through the file, the session, the delivery and the rule to the sentence. Five hops." The same answers from Relate: `01-stale-work.cypher` and `LedgerStatements.Trace`, run on `demo/constellate-loop.rl` on 7 December (above); `StoreQueryTests.RecordedRunRowsFromTheStoreCallsEqualDemoQueriesOneAndTwo` (the store calls equal demo queries 1 and 2 on the recorded run); `CheckpointStoryTests` (`TraceAsync`); [`Test-Submission.ps1`](../tools/submission/Test-Submission.ps1) |
| A proposal and its permission in the ledger: revision 2 `PROPOSED_BY` a session and `SUPPORTED_BY` a check, `DERIVED_FROM` your sentence, and a LedgerApproval that `APPROVES` it | Shared memory | Works today | `LedgerProjection.cs` writes them; `LedgerStatements.Trace` returns the proposer and the evidence; `LedgerLinkTests.ProposalAndApprovalJoinTheGraphOnceAndARetryAddsNothing`; all of them in `demo/constellate-loop.rl`, read with `relate query --read-only` on 7 December. The approval records which of your sentences it answered as a property, not a relationship |
| Items kept for the workspace or for one task in one ledger, each listed with its kind and scope in the Memory view; the workspace's items given to a later session | Shared memory | Works today | `propose_revision`'s scope is `workspace` or `task` (`AgentTools.cs`), and the composer's button says "Approve ... for this task" for a task item (`MainWindow.cs`); walkthrough: "Said once, four items" (a task item approved "for this task", each item listed with its kind and scope) and "Every agent receives it" (session 2 received the rule, the preference and the practice); query 06 on `demo/walkthrough.rl` lists the take's items by level; `MemoryLadderTests` |
| A task's items given to its later sessions, continuing the open task | Shared memory | Works today | On `main` (1fe62d8) after the walkthrough's finding 6, which the walkthrough build 6ce0e54 did not have; `RealLedgerFlowTests.ContinueTask`; seen in the walkthrough's take of 7 December on `3f78f18`, which holds 1fe62d8: Coding 2 and Coding 3, each started with "Continue the open task", received the item for this task ([walkthrough, part 10](walkthrough/README.md#the-next-session-on-the-same-task)); query 05 on `demo/walkthrough.rl`, run read-only on 8 December, returns `task-html-plain-js-no-build` at the `task` rung for both, and not for Coding 1, which proposed it |
| Your personal store: your own Relate store outside every repository, written by the app; copied by the mind host into each workspace's ledger and given to sessions there, marked personal | Shared memory | Works today | Walkthrough: a fresh second workspace's first session received the personal preference and practice; again on 8 December in the rehearsal's second project, two recorded deliveries ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)); the app is the home store's only writer (`HomeStore.cs`; `HomeStoreTests.EveryStatementThatWritesTheHomeStoreIsAConstantWithParameters`); the copy: `PersonalOverlayService.cs` (no HTTP route, no MCP tool); `PersonalMindTests`, `MemoryLadderTests` |
| `.mind/`: approved rules in Relate's Markdown store format, in Git | Shared memory | Works today | `MindExport.cs` (`relate query --snapshot-format markdown`); `MindPublisherTests`, `SharedMindLifecycleTests` against a real Relate process; the `.mind/` of live workspaces held the approved revision history ([review](reviews/2026-12-04-playback-and-selected-source.md)) |
| Memory shared across harnesses | Shared memory | Next | [`design/application.md`](design/application.md), "Harness, the cross-cut"; it comes with a second live harness |
| `.rl` stores in Git: the recorded run's ledger, the walkthrough's ledger, and instruction history derived from Git (a separate graph, not a workspace ledger) | Read without the app | Works today | `demo/constellate-loop.rl`, made by `tools/snapshot/New-LoopSnapshot.ps1` (it replays the recording and clones the store); `demo/walkthrough.rl`, the take's ledger cloned with `relate clone` and checked for personal data, read with queries 05 to 07 on 8 December; `demo/constellate-build.rl` and `demo/outside/*.rl`, written by `tools/buildgraph/` from Git facts; [`Test-Submission.ps1`](../tools/submission/Test-Submission.ps1). The app keeps a live workspace's ledger in the workspace and writes no `.rl` export of it |
| A browser tab: Relate's WebAssembly build, filled from the stores' exports | Read without the app | Works today | [`explore/`](explore/), "Run Cypher here": the build cannot open a `.rl` file, so the page fills an in-memory store from the data files in `explore/data/`, with fixed statements whose values are all parameters, and checks its counts against the committed store's; Relate's own repository runs in its Cypher box too, and the goose and browser-use stores, which hold only commits since 1 September 2025, are read in its sky ([status](status.md), "Outside repositories"); `explore/test/check-browser.mjs` (headless Chrome) and `check-other-browsers.mjs` (WebKit, Firefox) |
| Your own agent on Relate's own MCP server, read-only | Read without the app | Works today | [`demo/agent/`](../demo/agent/): `New-McpConfig.ps1` and a real `transcript.md`; run on Windows |
| One line in a terminal: `relate query --read-only` | Read without the app | Works today on Windows and macOS; Linux next | The README's lines were run on Windows on Relate 1.0.1 and 1.5.0, in Git Bash and PowerShell (README, "First result in 30 seconds"); the query and output above, 7 December; queries 05 to 07 on `demo/walkthrough.rl`, 8 December. The three loop queries passed on a cloned store on GitHub's Windows, Linux and macOS runners on 5 December ([`judge-path.yml`](../.github/workflows/judge-path.yml), `relate query -d <cloned store> --json` in PowerShell). The step that runs the README's `--read-only` lines in bash, added on 6 December (2183f62), ran on GitHub on 7 December (run 47893253759): it passed on Windows and macOS, and on Linux the lines printed their rows and the step then stopped on a "Broken pipe (os error 32)"; the Linux line is next |
| The Overseer in the app, rule-based, with no model: it notices a replaced rule | Overseer | Works today | [The public recording](images/app/overseer-guidance.png); `src/Constellate.App/OverseerGuidance.cs`; `OverseerGuidanceTests` |
| Keeps a session on your plan: a follow-up drafted from a template, recorded, then sent | Overseer | Works today | Walkthrough: the draft named steps 3 to 5, quoted the practice and the preference, and asked about the tests ([part 11](walkthrough/README.md#when-the-session-stops)); query 07 on `demo/walkthrough.rl` returns the seven follow-ups of the take, each with its result `turn-succeeded`; on 8 December five more by itself, each "n of 5", until every step was ticked ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)); `MainWindow.OverseerPlan.cs` and `LiveWorkspaceSession.SessionCommands.cs` (saved through the host, then dispatched); `OverseerPlanTests` |
| Finer permissions: ask for the checks, answer "shall I go on?", retry once, start the next session, quiet hours, tell me; a spend cap in money | Overseer | Next | [`design/overseer-permissions.md`](design/overseer-permissions.md), permissions 2 to 7 |
| Usage budgets, and hand-over between subscriptions and harnesses | Overseer | Next | Readers and a policy are built with tests (`src/Constellate.Budget/`; `ClaudeUsageTests`, `CodexUsageTests`, `HandoverPolicyTests`; the host's `HandoffHostTests`); the gauge and a live hand-over, from end to end, come next ([vision](vision.md)) |
| An Overseer backed by a model | Overseer | Next | [`design/application.md`](design/application.md), "The overseer's model"; [status](status.md) |

The links in the picture, each drawn in the direction of what flows:

| Link | Status | Proof |
|---|---|---|
| Your words, from the app to a session | Works today | Walkthrough: briefs and follow-ups typed in the app reached Claude Code; on 8 December a message typed in the box at the foot of the Conversation was taken as the session's next turn, and it wrote `README.md` 6 s later ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)) |
| Your approval, from the composer to the mind host | Works today | Live take (pressed by a script on the owner's instruction); `LiveLedgerTests`; query 06 on `demo/walkthrough.rl` |
| Your permission, to the Overseer | Works today | Walkthrough: for one session (Keep going) and, in the take of 7 December, for the workspace, given once in Settings and recorded in the ledger; Send, Take back and the permission for every workspace are the rows above |
| Rule words, as read, from the mind host to a session | Works today | `read_decision` returns the words and records the delivery; in the take's ledger, ten `read_decision` calls and ten packets (`demo/walkthrough.rl`); [`demo/queries/01-stale-work.cypher`](../demo/queries/01-stale-work.cypher) |
| Tool calls, files, turns and checks, observed, to the mind host | Works today | Live take and walkthrough; the host's `/events` and `/checks` routes in `MindHost.cs` |
| One writer, parameterized Cypher, from the mind host to the ledger: `relate serve` over Bolt on 127.0.0.1, Relate 1.0.1 | Works today | `LedgerStatements.cs`, `RelateProcess.cs`, `tools/relate/releases.json`; `StoreBehaviorTests` |
| Your personal store into the ledger, copied in by the mind host when a workspace opens | Works today | `PersonalOverlayService.cs` in `Constellate.Mind.Host` (no HTTP route, no MCP tool; the app calls it); walkthrough, "Personal in another project" |
| The ledger to `.mind/`, approved rules in Relate's Markdown store format | Works today | `MindExport.cs`; `MindPublisherTests` |
| The Overseer reads the ledger: the app's projection of the ledger's events, which the app reads from Relate; its notice of a replaced rule comes from `scene.StaleHolders` in C#, not from a Cypher query of its own | Works today | `OverseerGuidance.cs`, `LiveLedgerSession.cs` (`ReadEventsAsync`); `OverseerGuidanceTests`, `OverseerPlanTests` |
| The Overseer's follow-ups, recorded, then sent to the session on your behalf | Works today | Walkthrough; query 07 on `demo/walkthrough.rl`; `LiveWorkspaceSession.SessionCommands.cs` |
| Rule words to Codex and Copilot sessions, branching from the line to Claude Code | Next | As the row on other harnesses above |

<details>
<summary>The parts outside the picture (16)</summary>

| Part | Band | Status | Proof |
|---|---|---|---|
| The app's keyless replay of the recorded run (the README's judge path 4) | You | Windows: works today. Linux and macOS: the headless check works today; the window, next | `demo/replay.ps1`, which runs `src/Constellate.App` on `demo/recordings/first-live-claude/manifest.json`; `RecordedReplayTests`; the headless `--verify-replay` in the "Keyless replay" job of [`judge-path.yml`](../.github/workflows/judge-path.yml) passed on GitHub's Linux and macOS runners on 5 December ([status](status.md), "Platforms") and again on Windows, Linux and macOS on 7 December (run 47893253759); the replay's window has opened on Windows |
| The chat you can always talk to: a message box at the foot of the Conversation (Send, Resume and send, Start session and send), and a session's Claude Code kept for 15 idle minutes | You | Send and the idle limit: works today. Resume and send, Start session and send: built; live run next | On `main` (76607cd, task U3, [PE2](contract-decisions-chat-always.md)); `ChatResumeTests` (among them `AfterItsProcessEndedTheBoxStaysAndResumeAndSendContinuesTheKeptChatWithTheMessage`). In the rehearsal of 8 December on `caf75c7`, which holds 76607cd: a message sent from the box was taken as the session's next turn, and after 15 idle minutes the session's process ended and the box offered *Resume and send* ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md); step log `take.md`, 846.4 s and 1786.5 s). Pressing Resume and send in a live run is next (the real continued chat of 8 December pressed Resume session, then Send) |
| Dictation: voice writes, you send | You | Next | [`design/application.md`](design/application.md), "Speaking" |
| The query behind the path, in the app: the Inspector's "From Relate" panel shows the Cypher that Relate runs for a drawn path and for who received only a replaced rule, runs it on a click, shows the rows and the time, and says whether they agree with what is drawn | You, Shared memory | Built; live run next | On `main` (48fe130, merged at 156354a on 6 December after the full test projects ran alone, task W6); `MainWindow.StoreQuery.cs`, `StoreQueryPresentation.cs`; `StoreQueryTests` (among them `InspectorShowsTheStatementsTheStoreRunsAndTheRowsItReturned`). The section is on screen in the take of 7 December (*From Relate*, picture 10 of the walkthrough, still 68.7 s, in [shots.md](walkthrough/shots.md)); pressing **Run on the store** in a live workspace is next |
| Git observation: the commit that holds the exact bytes a session wrote, recorded beside the file (the file's own record unchanged) and listed in the Inspector; off by default, on with a hand-over's file-tool consent | One Harness | Built; live run next | `src/Constellate.App/ArtifactCommitProjection.cs`; `GitHeadObservationTests` (the repository's HEAD, read without running its commands), `RealLedgerFlowTests.GitObservations` (the host's watcher with real Git and a real Relate process), `ArtifactCommitProjectionTests`, `HandoverTests.GitObservationsUseNormalAppConsentAndRealHostLedgerThenRenderSeparateFencedMemberships`; accepted with a controlled recipient ([review](reviews/2026-11-29-c9-git-commit-observation.md)); a live session with it on is next |
| Open the result the agents built, served on this computer only | One Harness | Works today | Walkthrough: the page the sessions built was served from the workspace on `127.0.0.1` and answered "Pancakes"; again on 8 December ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)); `src/Constellate.App/WorkspacePageServer.cs`, `RecordedFileOpening.cs`; `PageServingTests` |
| `list_decisions` returns keys and no words; `read_decision` returns a rule's words and records the delivery | Shared memory | Works today | On `main` (3ba8db4, merged on 7 December after the walkthrough's finding 8; [LN1](contract-decisions-list-no-words.md)); `ListDecisionsNoWordsTests.AListRowNamesTheItemWithoutItsWordsAndRecordsNoDelivery`. In the walkthrough's take of 7 December on `3f78f18`, which holds 3ba8db4, each of the three sessions called `list_decisions` before it read (events 6, 36 and 127 in `demo/walkthrough.rl`), and the ledger holds no packet for a list and one for each of the ten `read_decision` calls; on 8 December, in the rehearsal's second project, a planning turn that only listed recorded no delivery, and the session's later reads recorded two ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md), finding 10) |
| Relate in the header: each write the store confirms, named as it happens | Shared memory | Works today | On `main` (156354a, task W12); `RelateWriteTests` (among them `TheHeaderNamesEachWriteTheFeedReportsAndNothingElse`); seen in the walkthrough's take of 7 December on `3f78f18`, which holds 156354a: *Relate · workspace ledger · session Coding 2 · tool call recorded* ([legend](walkthrough/README.md#the-header), `hdr-write.png`, still 296.4 s in [shots.md](walkthrough/shots.md#the-legend)) |
| Ask the mind: AgentMemory recall on the same store, with local embeddings | Shared memory | Built; live run next | Off by default (`--memory-ollama`); `MemoryCoexistenceTests`, `HostMemoryTests`, `MemorySearchTests` with controlled embeddings ([track](tracks/D-memory-search.md)); showing it in a live run is next |
| Lessons as a kind of memory, each with the check or session it was learned from | Shared memory | Next | [`vision.md`](vision.md), "Shared memory, at every level"; [`design/application.md`](design/application.md) and [`design/proposal.md`](design/proposal.md) (lessons in the personal mind); the kinds built are rule, preference and practice |
| Stating or correcting a rule in your own words from the Memory view | Shared memory | Next | [`vision.md`](vision.md), "Where it stands today" (Next); [`design/graph-visual-language.md`](design/graph-visual-language.md), "Correct"; today a rule's words come through the composer |
| The Memory view's Git history scope: the stores derived from Git, read in the app with fixed, read-only Cypher (its stores are the `.rl` box) | Shared memory | Works today | [Status](status.md), "Git history in the app": opened in the real app on 6 December and checked by two independent agents; `MemoryView.BuildHistory.cs`, `BuildStoreReader.cs`; `BuildHistoryTests` |
| A browser version in which your own Claude plays the sessions | Read without the app | Next | [`vision.md`](vision.md), the timeline, "After submission"; parked before the submission ([`submission.md`](submission.md)) |
| One fixed rule read sent with your consent, once | Overseer | Built; a person's consent next | `OverseerPermissionTests` (nine headless tests; a session cannot give itself the permission, the host answers 403), `RealLedgerFlowTests.Overseer`; run once on 3 December with consent from a test fixture; a person's consent is task P6 |
| An account's usage in the app, read when you press Refresh | Overseer | Built; live run next | `MainWindow.Allowance.cs`, [`AllowanceWindows.md`](../src/Constellate.App/AllowanceWindows.md); `AllowanceTests`; in the take of 7 December the header said *CC · not reported* with a dashed meter (`hdr-usage.png`): reading a live account's usage is next |
| The run log, one file per run on each system, never holding words or keys | All | Windows: works today. macOS and Linux: built; first run next | On `main` (7c6b737, merged at 06b4ee4); `RunLogTests`, among them `ALiveRunsLogHoldsWhatHappenedAndNeverTheWordsTheTokenTheUserOrTheHome`; read on Windows on 7 December ([diagnostics](cross-platform/diagnostics.md)); the take of 7 December logged one line for each of the Overseer's seven messages ([walkthrough, part 14](walkthrough/README.md#14-where-things-are-on-disk-and-the-run-log)) |

</details>

## Where the data lives on disk

| Path | What | In Git |
|---|---|---|
| `.relate/` in the repository you work on (the store in `.relate/store/`) | The workspace ledger, a Relate directory store held by `relate serve`; the folder ignores itself | No |
| `%LOCALAPPDATA%\Constellate\live\run-*\store` (under `~/Library/Application Support/Constellate/live` on macOS, `~/.local/share/Constellate/live` on Linux) | The ledger of a workspace the app creates itself, when you start without choosing a repository; its checkout is `run-*\workspace` beside it (`LiveWorkspaceStorage.cs`) | No |
| `.mind/` in the repository you work on | Approved rules and their sentences, in Relate's Markdown store format | Yes, there |
| `<your profile>/.constellate/home` | Your personal store, a Relate directory store outside every repository, written by the app | No |
| `%LOCALAPPDATA%\Constellate\settings.json` (`~/Library/Application Support/Constellate` on macOS, `~/.local/share/Constellate` on Linux) | The app's settings, among them the Overseer's general permission | No |
| `%LOCALAPPDATA%\Constellate\logs`, `~/Library/Logs/Constellate`, `$XDG_STATE_HOME/constellate/logs` | The run log, one JSON-lines file per run, the newest 20 kept | No |
| `demo/*.rl`, `demo/outside/*.rl` | Single-file Relate stores: the recorded run's ledger, the walkthrough's ledger (`demo/walkthrough.rl`, the take of 7 December), this repository's build history and three outside repositories' instruction history (both derived from Git) | Yes |
| `docs/explore/data/` | The explorer's data files, exported from the stores by fixed queries; the browser tab fills its store from them | Yes |
| `.relate/replay/run-*/store/` | A fresh isolated store for each replay run | No |

## What never happens

- **No model in the write path.** A rule's words are the sentence you approved, kept as written. The mind host writes
  the ledger with fixed Cypher statements and parameters, and the app writes your personal store the same way. No
  statement is built from text that an agent or a model supplied.
- **No agent approves.** Agents have four tools, and none of them approves. A proposal waits until it is answered in the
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

## How the picture and the films are made

<details>
<summary>The two films, and the checks the build script makes</summary>

The picture comes as two films with no sound, made from the same drawing. The standalone film
([`images/brand/intro/arch-v2/`](images/brand/intro/arch-v2/), 33.2 seconds) first shows the whole design dashed and
dim, with the key beside it from the first second. Then the camera pushes in on each band in turn, the rest of the
picture shaded, while what works today lights: its fill, a thicker frame that settles, and its words at full strength.
What is built, with its live run next, stays dashed. Each link lights with the later of the two parts it joins, so nothing solid
runs into a part still drawn as designed, and particles run along the lit links only while their band is in view. Its
captions name each band; for the You band the caption is "No agent can approve. Your sentence becomes the rule.": what
is verified is that no agent has a tool that approves, not that a person pressed the button in every run (see the
composer's row). The camera then pushes into the ledger under the caption "Markdown keeps the words. The graph keeps who
got them."; the sessions that still hold the replaced rule, the Importer and the Proposer, light in amber with their
packets and relationships, as the app lights the holders it draws; then the path lights from the passing check back to
your sentence. The strip of ways to read the stores without the app has its own push-in. The film ends on the whole
picture with its titles, each moved to the middle of its box, plus "the ledger's only writer", "acts only with your
permission" and "one writer, parameterized Cypher", under the caption "Solid: works today. Dashed: next."; the key
beside it carries the three states, and its last 1.5 seconds are still. The spotlight's edge is feathered, and the
shade lightens while the spotlight moves, so no edge sweeps across words. The cut for the main film
([`images/brand/intro/arch-v2-short/`](images/brand/intro/arch-v2-short/), 15.2 seconds) shows the design dim, lights
every band at once, and then pushes into the ledger for the same caption and the same two answers; its captions are
"What Constellate is meant to be", "Lit: what works today." and the ledger's three. The compositions follow the
picture of 8 December; the films rendered from them on 7 December, in the video kit, show the statuses of that day and
the caption "Dashed: not yet.", and are to be rendered again for the film.

`images/architecture/build_architecture.py` holds the layout and the words, placed by hand. It writes the SVG, with
subsets of Inter 4.001 and JetBrains Mono 2.304 (SIL Open Font License 1.1, disclosed in
[`reuse.md`](reuse.md) and [`THIRD-PARTY-NOTICES.md`](../THIRD-PARTY-NOTICES.md), with a notice inside the SVG) and the
Relate mark embedded, and the two HyperFrames compositions. With `--relate` it also writes the Relate pictures for the
film and the site: the same layout with the Shared-memory band and the strip of Relate's own doors in Relate's colours
(light blue `#8FE3E8` and green `#8FCB62` on navy `#002B43`) and Relate's smiling mark
([`images/brand/relate/relate-face.svg`](images/brand/relate/relate-face.svg), embedded whole and unmodified, with its
source in [`SOURCE.md`](images/brand/relate/SOURCE.md)) on each part Relate powers and on no other part: the workspace
ledger (the shared mind), your personal store (your private mind), `.mind/`, the `.rl` stores, Relate's WebAssembly
build, Relate's MCP server and its command line; the key names the mark once, and the links into and out of a Relate
store are Relate's light blue. It writes them in three states: `architecture-constellate.svg` (the three states of this
document), `architecture-constellate-today.svg` (what works today lit, every other part a dashed outline marked "next") and
`architecture-constellate-vision.svg` (the whole design, every part a calm outline, nothing claimed). With `--chrome` it also
writes a PNG beside each picture, rendered by headless Chrome. It fails if a line of text leaves its box, overlaps another line, is smaller than 16 px, or falls below
4.5:1 contrast on its background; if a drawn line runs through a word (except a link under its own knocked-out words,
which the films draw above the particles too); if a dim outline falls below 3:1 against what it is drawn on; and if a
status word runs into its tag; and, in the Relate pictures, if a word or a line comes within 4 px of Relate's mark. The harness monograms are checked too, also as they start, dim, in the film. Each
caption of the films is checked for its width, left of the key, and for its time on screen: at least 0.5 s and 0.3 s a
word. Dim never applies to words: dim text is the grey `#9299ab` at full opacity, and the lowest ratio for words in the
picture is 5.26:1, for that grey on a raised box (4.60:1 on a Relate part in the Relate pictures, whose fill is
Relate's light blue at 5 % over its navy). Dim outlines are drawn at 50 %: 3.35:1 on a band, 3.41:1 on the ground, and
3.09:1 (grey) and 3.63:1 (light blue) on Relate's navy. The films are rendered with `npx hyperframes@0.9.9 render` from copies in the video kit, outside this
repository.

</details>
