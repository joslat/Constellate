# The architecture: what Constellate is meant to be, and what works today

A developer runs several Claude Code sessions on one repository and changes a rule. Constellate tells them which
sessions still worked from the replaced rule and what those sessions made, and leads from a passing check back to the
sentence they approved. The ambition behind it is in [`vision.md`](vision.md).

[![The architecture of Constellate in four bands: You, The One Harness, Shared memory in Relate, and The Overseer on a leash, with a strip of four ways to read the committed stores without the app. Inside the ledger, sessions of the recorded run: the Importer, which still holds a replaced rule and whose file failed with 23 of 24 rows; the Proposer, which received the same replaced rule and made no file; and the Fixer, whose file passed with 24 of 24, with the path from its check back to your sentence. Revision 2 supersedes the replaced one in one hop, was proposed by the Proposer, supported by the failed check and approved by your approval. Solid parts work today; dashed parts are built and tested, with their live run next; dashed and dim parts come next.](images/architecture/architecture.png)](images/architecture/architecture.svg)

| Drawn | Means |
|---|---|
| Solid | Works today: built, tested and seen working |
| Dashed | Built and tested; seeing it where it matters (a live session, a person's consent, a Mac) is next, and the tag says so |
| Dashed and dim | Designed; it comes next |

The picture is drawn in Starchart, the product's own visual notation for coding agents
([visual language](design/agentic-workspace-visual-language.md), [graph](design/graph-visual-language.md)), and the
key at the top right names every mark. Links run the way things flow: white from you, orange for what a session is
observed doing, grey for rule words, reads and writes, violet for the Overseer's follow-ups. Inside the ledger each row
carries the schema's node label. Every part is a row of the [status table](#what-is-built-today-and-what-comes-next),
with what proves it.

<table>
<tr>
<td width="50%"><a href="images/architecture/architecture-constellate-3d-today.png"><img src="images/architecture/architecture-constellate-3d-today.png" alt="What works today: You, The One Harness with Claude Code and 'Codex, Copilot next', Starchart, The Overseer with 'Budgets and hand-over next', on Relate's shared mind and private mind"></a></td>
<td width="50%"><a href="images/architecture/architecture-constellate-3d-vision.png"><img src="images/architecture/architecture-constellate-3d-vision.png" alt="Where Constellate is going: the same parts with Codex and Copilot, budgets and hand-over, and memory across harnesses"></a></td>
</tr>
<tr>
<td align="center"><em>What works today</em></td>
<td align="center"><em>Where it is going</em></td>
</tr>
</table>

Both are stills from a 12-second film made with HyperFrames ([`images/brand/intro/arch-v3/`](images/brand/intro/arch-v3/)).
The flat picture in Relate's colours, with Relate's mark on each part Relate powers:
[three states](images/architecture/architecture-constellate.svg) ·
[what works today, lit](images/architecture/architecture-constellate-today.svg) ·
[the whole design](images/architecture/architecture-constellate-vision.svg), each with a PNG beside it.

## The four bands

### You

You work in one desktop app: the Workspace, Timeline, Memory and Presence views, with an Inspector and a Conversation
beside them. Live mode runs on Windows and, since 11 December, on a Mac; the app's window has also opened on GitHub's macOS and
Linux runners, replaying the recorded run. You start sessions and type to them,
approve rules in the composer, where your sentence becomes the rule word for word and no agent has a tool that
approves, and give the Overseer its leash: once in Settings for the workspace, or for one session.

### The One Harness

Constellate starts and drives coding-agent sessions, each with its role, model and task; today that means Claude Code.
A recorder watches each session through Claude Code's hooks and output stream: its tool calls, the files it writes, its
turns, and its words between tool calls. A check runs on the file a session wrote, on this computer, with no model. A
session's chat continues after a restart; the chat stays in Claude Code's own storage, and Constellate keeps only a
private record of where it is. The canvas draws sub-agents and worktrees, with their live run next. Codex and GitHub
Copilot as live sessions come after the submission.

### Shared memory in Relate

The mind host runs inside the app and is the only writer of the workspace ledger: a Relate directory store in
`.relate/`, held by `relate serve` (Relate 1.0.1), reached over Bolt on 127.0.0.1 and written with fixed Cypher
statements and parameters. Agents reach it through four MCP tools on this computer only, `read_decision`,
`list_decisions`, `read_evidence` and `propose_revision`, and none of them approves. `list_decisions` returns keys and
no words; `read_decision` returns the words and records the delivery.

A rule, preference or practice said in the chat is kept once you approve it, for the workspace or for one task, and
later sessions receive it. Memory is kept at four levels: the session's own chat, the task, the workspace, and you.
Your personal store is a Relate store outside every repository; when a workspace opens, the mind host copies your
items into its ledger, and sessions there receive them marked personal. Approved rules also travel with the repository
as Markdown in `.mind/`, in Relate's Markdown store format. Memory across harnesses comes with a second live harness.

### The Overseer, on a leash

The Overseer lives in the app, follows fixed rules and uses no model. It says when a session holds a rule that an
approved one has since replaced. When a session stops with plan steps open, it drafts the next step from a template,
quoting your practices and asking its questions, and sends it only with your permission. There is no limit on
messages: it stops and asks you when three follow-ups in a row bring no new tick, and after every ten. Each follow-up
is recorded in the ledger first, then sent to the session on your behalf.

Finer permissions, usage budgets, hand-over between subscriptions and harnesses, and an Overseer backed by a model are
designed and come next. Usage readers and a hand-over policy are already built with tests.

### Read it without the app

Four of Relate's own doors need no app: single-file `.rl` stores committed in Git, made with `relate clone`; Relate's
WebAssembly build in a browser tab; Relate's own MCP server (`relate serve --mcp stdio --read-only`); and the command
line (`relate query --read-only`). The committed stores are the recorded run's ledger (`demo/constellate-loop.rl`),
the walkthrough's ledger (`demo/walkthrough.rl`, cloned with `relate clone` after the run and checked for personal
data), and instruction history derived from Git (`demo/constellate-build.rl`, `demo/outside/*.rl`), labelled so and
not a workspace ledger. The app never exports a workspace's ledger. The browser tab fills an in-memory store from data
exported from the `.rl` files and checks its counts against theirs.

## Why the ledger is a graph, and the two questions it answers

Markdown keeps the words. The graph keeps who got them. `.mind/` holds the words of the rules; the ledger holds who
received which words, what came of them, who proposed a change, on what evidence, and who allowed it. Here is the
recorded run (`demo/constellate-loop.rl`) in the schema's own labels; every relationship drawn is in that store.

```mermaid
flowchart LR
  D["Decision<br/>import.checkpoint"]
  R1["Revision 1<br/>replaced"]
  R2["Revision 2"]
  I["Interaction<br/>your sentence"]
  SI["Session<br/>Importer"]
  SP["Session<br/>Proposer"]
  SF["Session<br/>Fixer"]
  P1["Packet"]
  P3["Packet"]
  P4["Packet"]
  A1["Artifact<br/>ImportBatch.cs"]
  A2["Artifact<br/>ImportBatch.cs"]
  C1["Check<br/>23 of 24"]
  C2["Check<br/>24 of 24"]
  D -- HEAD --> R2
  R2 -- SUPERSEDES --> R1
  R2 -- DERIVED_FROM --> I
  R2 -- PROPOSED_BY --> SP
  R2 -- SUPPORTED_BY --> C1
  SI -- RECEIVED --> P1
  SP -- RECEIVED --> P3
  SF -- RECEIVED --> P4
  P1 -- INCLUDES --> R1
  P3 -- INCLUDES --> R1
  P4 -- INCLUDES --> R2
  SI -- PRODUCED --> A1
  SF -- PRODUCED --> A2
  C1 -- CHECKED_AGAINST --> A1
  C2 -- CHECKED_AGAINST --> A2
  classDef stale fill:#3b2a06,stroke:#f5a623,color:#ffffff
  classDef pass fill:#0d2b1a,stroke:#2ecc71,color:#ffffff
  class SI,SP,P1,P3,R1,A1,C1 stale
  class SF,P4,A2,C2,I pass
```

Amber is the first question, who still holds the replaced rule. Green is the second, the path from the passing check
back to your sentence.

### Who still holds a replaced rule

[`demo/queries/01-stale-work.cypher`](../demo/queries/01-stale-work.cypher) asks it in one path query. `SUPERSEDES`
from revision 2 to the replaced revision is one hop here; the query follows it to any length (`*1..`), so a session
that holds the rule from three revisions ago is found the same way.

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

Relate 1.0.1's `relate query` takes the statement as an argument or on standard input; it has no file flag. In bash,
from the repository's root:

```bash
relate query -d demo/constellate-loop.rl --read-only --markdown < demo/queries/01-stale-work.cypher
```

In PowerShell 7: `Get-Content -Raw demo/queries/01-stale-work.cypher | relate query -d demo/constellate-loop.rl
--read-only --markdown`. Run on 7 December with the pinned Relate 1.0.1 on Windows, in Git Bash, it prints two rows:
the Importer, whose `ImportBatch.cs` failed with 23 rows and lost row 17, and the Proposer, which received the same
replaced rule and made no file. The output is in [`demo/README.md`](../demo/README.md#01-stale-work).

### From a passing check back to your sentence

The app's statement is `LedgerStatements.Trace` (`src/Constellate.Store.Relate/LedgerStatements.cs`), one `MATCH`
path of five hops, with the parameter `$check`:

```cypher
MATCH (c:Check {id:$check})-[:CHECKED_AGAINST]->(a:Artifact)<-[:PRODUCED]-(s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision)-[:DERIVED_FROM]->(i:Interaction)
WHERE p.acknowledgedSequence IS NULL OR a.observedSequence > p.acknowledgedSequence
OPTIONAL MATCH (r)-[:PROPOSED_BY]->(by:Session)
OPTIONAL MATCH (r)-[:SUPPORTED_BY]->(ev:Check)
RETURN c.passed AS passed,a.id AS artifact,s.id AS session,p.id AS packet,r.id AS revision,i.author AS saidBy,
       i.text AS words,by.id AS proposedBy,ev.id AS evidence ORDER BY session,packet,revision,proposedBy,evidence
```

Run read-only on the recorded store with `--param check=observed-17-before:2b2eb63289114730bba4a14fc8c784cb`, the
passing check, it returned one row on 7 December: passed `true`, the Fixer's file, session and packet, revision 2,
said by `you`, the words "The importer must save each row and its checkpoint together.", proposed by the Proposer's
session, on the evidence of the failed check. [`demo/queries/02-path-to-your-words.cypher`](../demo/queries/02-path-to-your-words.cypher)
asks the same path in a form that runs as it is.

<details>
<summary>How the app uses these statements</summary>

The app draws and lights both answers from its own projection of the ledger's events, which it reads from Relate page
by page (`LiveLedgerSession.cs`): the path with `ReplayDocument.Trace`, the holders with `ReplayDocument.StaleHolders`,
and the Overseer's notice of a replaced rule the same way (`OverseerGuidance.cs`).

The Cypher runs on Relate in three places. The Inspector's "From Relate" panel shows the statements, runs them on a
click, and says whether the store's rows agree with what is drawn (`StoreQueryPresentation.CompareTrace` and
`CompareStale`; built and tested, its live run next). The app's headless `--verify-replay` reports both answers from
Relate (`ReplayVerification.cs`). The opt-in live cohort run stops unless Relate's answers and the drawn ones agree
(`LiveCohortRun.cs`, `FixedSourceEvidence.cs`).

For the first question the app runs three statements in place of the one path query above.
`RelateMindStore.FindStaleAsync` runs them in one transaction (`LedgerStatements.StaleHead`, `StaleSupersedes`,
`StaleHolders`) and follows the `SUPERSEDES` pairs back from the head in C# between the second and the third, because
the ledger's contract asks it to reject a cycle in a rule's history and a rule with two heads as data-integrity errors
([`Ledger.md`](../src/Constellate.Contracts/Ledger.md), "Reject revision supersession cycles" and "test a longer chain
and reject a cycle"), which a path match would pass over in silence. No engine limit is behind it: the store's own
write path follows `-[:SUPERSEDES*0..]->` over Bolt (`LedgerProjection.cs`), and the app's Git history scope runs
`*1..` (`BuildStoreReader.cs`). `StaleSupersedes` takes no parameter and reads every revision-to-revision
`SUPERSEDES` pair in the workspace's ledger; scoping it to the rule's own history is a change to
`src/Constellate.Store.Relate/` recorded here for later.

</details>

## What is built today, and what comes next

Each part has one of three statuses. **Works today**: the code and its tests are on `main`, and the part has been seen
working; the row says where. **Built; live run next**: the code and its tests are on `main`, and seeing it where it
matters (a live session, a person's consent, a Mac) comes next. **Next**: it is in the design documents, and building
it, or finishing it from end to end, comes next. Where the evidence was in doubt, the weaker status was chosen.

The walkthrough's take of 7 December ran on `3f78f18`; its stills are listed in [`shots.md`](walkthrough/shots.md) and
its ledger is `demo/walkthrough.rl`. In the live runs of 6, 7 and 8 December a script pressed the app's buttons on the
owner's instruction, approvals and permissions included, typing the owner's words; on 30 November the owner typed the
sentence in the app. The parts the picture draws come first; the parts it leaves out follow in a closed list, so that
nothing built or promised goes unlisted.

| Part | Band | Status | Proof |
|---|---|---|---|
| The desktop app on Windows: Workspace, Timeline, Memory and Presence views, Inspector, Conversation | You | Works today | Live on 6, 7 and 8 December ([live take](reviews/2026-12-06-live-take.md), [walkthrough](reviews/2026-12-07-live-walkthrough.md), [fresh install](reviews/2026-12-08-rehearsal-merged-build.md)); [`images/app/`](images/app/), [`walkthrough/images/`](walkthrough/images/); `tests/Constellate.App.Tests/` |
| The composer: no agent approves, and your sentence becomes the rule word for word | You | Works today | `StdioBridgeTests.ActualStdioChildForwardsOnlyFourToolsWithExactHostResultsAndErrors`, `LiveLedgerTests.TypedSendPreservesExactWordsThroughActualHostAndStoreAndReplayCannotApprove`; the evidence of 30 November is not public. Query 06 returns `approvedByYou` true ([demo](../demo/README.md#the-walkthroughs-memory)) |
| Rules, preferences and practices said in the chat, kept on your approval | You | Works today | [Walkthrough](reviews/2026-12-07-live-walkthrough.md), "Said once, four items"; again on 8 December ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)); `ChatMemoryTests` |
| Your permission for one session: Keep going, the next drafted follow-up after each stop | You, Overseer | Works today | Walkthrough: Keep going took session 2 through every plan step; again on 8 December ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)); `MainWindow.OverseerPlan.cs`; `OverseerPlanTests`, `RealLedgerFlowTests.OverseerPlan` |
| Send: the drafted follow-up, sent once | You, Overseer | Built; live run next | The button "Send" in `MainWindow.OverseerPlan.cs` takes the same path as Keep going; `OverseerPlanTests`, `OverseerStandingTests` |
| No limit on messages, the alert when a lot are needed (three follow-ups in a row with no new tick, and every ten; Continue, Take over), and Take back | You, Overseer | Built and tested (8 December); live run next | `OverseerAlertTests`, `OverseerStandingTests`, `OverseerPlanTests`; the alert in `MainWindow.OverseerAlert.cs`. Until then a cap of five stopped Keep going ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md), [W14](measures/w14-with-and-without.md)) |
| Items you approve during a session reach it before its next step, and the Overseer's next follow-up quotes them (problem 6 of the [final take](reviews/2026-12-08-final-take.md)) | You, Overseer | Built and tested (8 December); live run next | Each session that may change files is told at launch to look the rules up again before each step, a delivery the ledger records; no contract change. `ClaudePlanPolicyTests`, `OverseerPlanTests.AnItemApprovedAfterTheSessionStartedIsDeliveredOnItsNextLookupAndQuotedInTheNextFollowUp` |
| Settings: the Overseer's permission per workspace and for every workspace, recorded in the ledger | You | Per workspace: works today. For every workspace: built; live run next | 82a53e8, merged at 06b4ee4; `AppSettingsTests`, `OverseerStandingTests`, `RealLedgerFlowTests.OverseerStanding`. Given once in the walkthrough's take ([part 11](walkthrough/README.md#give-it-permission-once-for-the-workspace)); its ledger holds one `OverseerPermission` (level `workspace`, cap 5 as it then was, sequence 32), under which the Overseer sent seven follow-ups (query 07, [demo](../demo/README.md#the-walkthroughs-memory)) |
| The app on macOS and Linux | You | Opens on GitHub's runners, replaying; live next | f5291c0, task M1: the bundle for both Mac chips; `PlatformArchitectureTests`. 9 December: the bundle opened for both chips on GitHub's Mac (`OK 1100x760`), the window from source on macOS and Linux ([macOS](images/app/window-macos-2026-12-09.png), [Linux](images/app/window-linux-2026-12-09.png)); the downloads are published ([cross-platform](cross-platform/README.md)) |
| Claude Code sessions started and driven by Constellate, with role, model and task | One Harness | Works today | Live take (four sessions, `--model sonnet`, 23 then 24 of 24 rows), walkthrough, rehearsal, and ten sessions in the [measured runs](measures/w14-with-and-without.md); `LiveLaunchTests`, `WalkthroughEndToEndTests` |
| The recorder: Claude Code's hooks and its output stream, observing tool calls, files written and turns | One Harness | Works today | The walkthrough's Timeline drew session 2 at work with the tool it was calling; each call is a `ToolCalled` and `ToolReturned` event in `demo/walkthrough.rl`; `src/Constellate.Recorder.Hooks/`; `AgentAtWorkTests`, `ClaudeFileSchemaTests` |
| The agent's words while it works (`InterimWordsObserved`) | One Harness | Works today | ac0b4c6; `ClaudeBriefWordsTests`, `InterimWordsStoreTests`, `ChatBubblesTests` ([decision](contract-decisions-interim-words.md)); in the walkthrough's take ([legend](walkthrough/README.md#2-the-legend-every-mark-first), [shots.md](walkthrough/shots.md#the-legend)) |
| Checks on the file a session wrote, run on this computer with no model | One Harness | Works today | Live take: 23 of 24 rows, then 24 of 24; `src/Constellate.Checks/`; `CheckpointStoryTests` |
| The session level of memory: the session's own chat, kept by Claude Code and continued after a restart on the same ledger session (not in the ledger) | One Harness | Works today, with a real session | ecc8b22, task P2; `ChatResumeTests`, `ClaudeChatRetentionTests.TheRecordHoldsNoWordsAndNoCredential`. On 8 December a real Claude Code session (2.1.337, Haiku), its workspace closed and opened again, answered with a codeword it had been told only in its earlier turn, while a control session did not know it: `ChatResumeRealTests` ([review](reviews/2026-12-08-chat-resume-real.md), 6736159). The restart was modelled in one headless test process; the app's own process starting again, on screen, is next |
| Sub-agents and worktrees drawn on the canvas | One Harness | Built; live run next | `WorkspaceCanvas.cs`, `WorkspaceCanvas.Worktrees.cs` ([`WorktreeBands.md`](../src/Constellate.App/WorktreeBands.md)); `ObservedRunPresentationTests`, `WorktreePresentationTests`, `ClaudeSubagentObservationTests`, with controlled hooks. No session of the walkthrough started one |
| Codex and GitHub Copilot as live sessions in the loop | One Harness | Next | A Copilot recorder exists (`src/Constellate.Recorder.Ahp/`), its replay authored and labelled so; a Codex process read one rule in qualification ([track C](tracks/C-standard-cli-qualification.md)); [status](status.md), "Other harnesses" |
| Mind host: the ledger's only writer; four MCP tools, none of which approves; MCP and HTTP on this computer only | Shared memory | Works today | `src/Constellate.Mind.Host/MindHost.cs` on the loopback address; `AgentTools.cs`; `StdioBridgeTests`; every live run |
| The workspace ledger: a Relate directory store in `.relate/`, held by `relate serve` and reached over Bolt on 127.0.0.1, written with fixed Cypher and parameters | Shared memory | Works today | `LedgerStatements.cs`, `RelateProcess.cs`; Relate 1.0.1 pinned in `tools/relate/releases.json`; `StoreBehaviorTests`, `CheckpointStoryTests` against a real Relate process |
| The ledger drawn as sessions of the recorded run: who still holds a replaced rule, and the path from a passing check back to your sentence | Shared memory | Works today | `ReplayDocument.Trace`, `ReplayDocument.StaleHolders`; the live take at 122.5 s: "Five hops."; Relate returns the same: `StoreQueryTests.RecordedRunRowsFromTheStoreCallsEqualDemoQueriesOneAndTwo`, [`Test-Submission.ps1`](../tools/submission/Test-Submission.ps1) |
| A proposal and its permission in the ledger: revision 2 `PROPOSED_BY` a session and `SUPPORTED_BY` a check, `DERIVED_FROM` your sentence, and a LedgerApproval that `APPROVES` it | Shared memory | Works today | `LedgerProjection.cs`; `LedgerLinkTests.ProposalAndApprovalJoinTheGraphOnceAndARetryAddsNothing`; all in `demo/constellate-loop.rl`. The approval records which of your sentences it answered as a property, not a relationship |
| Items kept for the workspace or for one task in one ledger, each listed with its kind and scope in the Memory view; the workspace's items given to a later session | Shared memory | Works today | `propose_revision`'s scope is `workspace` or `task` (`AgentTools.cs`); walkthrough, "Said once, four items" and "Every agent receives it"; query 06 on `demo/walkthrough.rl`; `MemoryLadderTests` |
| A task's items given to its later sessions, continuing the open task | Shared memory | Works today | 1fe62d8; `RealLedgerFlowTests.ContinueTask`; Coding 2 and Coding 3 received the item for their task ([part 10](walkthrough/README.md#the-next-session-on-the-same-task)); query 05 returns it at the `task` rung for both, not for Coding 1, which proposed it |
| Your personal store: your own Relate store outside every repository, written by the app; copied by the mind host into each workspace's ledger and given to sessions there, marked personal | Shared memory | Works today | A fresh second workspace's first session received the personal preference and practice, in the walkthrough and again on 8 December ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)); `HomeStoreTests.EveryStatementThatWritesTheHomeStoreIsAConstantWithParameters`; `PersonalOverlayService.cs` (no HTTP route, no MCP tool); `PersonalMindTests` |
| `.mind/`: approved rules in Relate's Markdown store format, in Git | Shared memory | Works today | `MindExport.cs` (`relate query --snapshot-format markdown`); `MindPublisherTests`, `SharedMindLifecycleTests` ([review](reviews/2026-12-04-playback-and-selected-source.md)) |
| Memory shared across harnesses | Shared memory | Next | [`design/application.md`](design/application.md), "Harness, the cross-cut"; it comes with a second live harness |
| `.rl` stores in Git: the recorded run's ledger, the walkthrough's ledger, and instruction history derived from Git (a separate graph, not a workspace ledger) | Read without the app | Works today | `demo/constellate-loop.rl` by `tools/snapshot/New-LoopSnapshot.ps1`; `demo/walkthrough.rl` by `relate clone`, checked for personal data; `demo/constellate-build.rl` and `demo/outside/*.rl` by `tools/buildgraph/`, from Git facts; [`Test-Submission.ps1`](../tools/submission/Test-Submission.ps1) |
| A browser tab: Relate's WebAssembly build, filled from the stores' exports | Read without the app | Works today | [`explore/`](explore/): fixed statements, all values parameters, counts checked against the committed stores; the goose and browser-use stores hold commits since 1 September 2025 ([status](status.md), "Outside repositories"); `explore/test/check-browser.mjs`, `check-other-browsers.mjs` |
| Your own agent on Relate's own MCP server, read-only | Read without the app | Works today | [`demo/agent/`](../demo/agent/): `New-McpConfig.ps1` and a real `transcript.md`; run on Windows |
| One line in a terminal: `relate query --read-only` | Read without the app | Works today on Windows and macOS; Linux next | The README's lines on Windows, Relate 1.0.1 and 1.5.0, Git Bash and PowerShell. The three loop queries on GitHub's Windows, Linux and macOS runners, 5 December ([`keyless-checks.yml`](../.github/workflows/keyless-checks.yml), `--json` in PowerShell). The README's `--read-only` lines in bash (step added in 2183f62), [run 47893253759](https://github.com/joslat/Constellate/actions/runs/47893253759), 7 December: passed on Windows and macOS; on Linux they printed their rows, then stopped on "Broken pipe (os error 32)" |
| The Overseer in the app, rule-based, with no model: it notices a replaced rule | Overseer | Works today | [The public recording](images/app/overseer-guidance.png); `src/Constellate.App/OverseerGuidance.cs`; `OverseerGuidanceTests` |
| Keeps a session on your plan: a follow-up drafted from a template, recorded, then sent | Overseer | Works today | The walkthrough's draft named steps 3 to 5, quoted the practice and the preference, and asked about the tests ([part 11](walkthrough/README.md#when-the-session-stops)); query 07 returns its seven follow-ups, each `turn-succeeded`; five more on 8 December, until every step was ticked ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)); `OverseerPlanTests` |
| Finer permissions: ask for the checks, answer "shall I go on?", retry once, start the next session, quiet hours, tell me; a spend cap in money | Overseer | Next | [`design/overseer-permissions.md`](design/overseer-permissions.md), permissions 2 to 7 |
| Usage budgets, and hand-over between subscriptions and harnesses | Overseer | Next | Readers and a policy built with tests (`src/Constellate.Budget/`; `ClaudeUsageTests`, `CodexUsageTests`, `HandoverPolicyTests`, `HandoffHostTests`); the gauge and a live hand-over come next |
| An Overseer backed by a model | Overseer | Next | [`design/application.md`](design/application.md), "The overseer's model" |

The links in the picture, each drawn the way things flow:

| Link | Status | Proof |
|---|---|---|
| Your words, from the app to a session | Works today | Briefs and follow-ups typed in the app reached Claude Code; on 8 December a message typed in the Conversation's box was the session's next turn, and it wrote `README.md` 6 s later ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)) |
| Your approval, from the composer to the mind host | Works today | Live take; `LiveLedgerTests`; query 06 on `demo/walkthrough.rl` |
| Your permission, to the Overseer | Works today | For one session (Keep going) and for the workspace, given once in Settings and recorded in the ledger |
| Rule words, as read, from the mind host to a session | Works today | `read_decision` returns the words and records the delivery: in the take's ledger, ten `read_decision` calls and ten packets (`demo/walkthrough.rl`) |
| Tool calls, files, turns and checks, observed, to the mind host | Works today | Live take and walkthrough; the host's `/events` and `/checks` routes in `MindHost.cs` |
| One writer, parameterized Cypher, from the mind host to the ledger: `relate serve` over Bolt on 127.0.0.1, Relate 1.0.1 | Works today | `LedgerStatements.cs`, `RelateProcess.cs`, `tools/relate/releases.json`; `StoreBehaviorTests` |
| Your personal store into the ledger, copied in by the mind host when a workspace opens | Works today | `PersonalOverlayService.cs` in `Constellate.Mind.Host`; walkthrough, "Personal in another project" |
| The ledger to `.mind/`, approved rules in Relate's Markdown store format | Works today | `MindExport.cs`; `MindPublisherTests` |
| The Overseer reads the ledger, through the app's projection of its events; its notice of a replaced rule comes from `scene.StaleHolders` in C#, not from a Cypher query of its own | Works today | `OverseerGuidance.cs`, `LiveLedgerSession.cs`; `OverseerGuidanceTests`, `OverseerPlanTests` |
| The Overseer's follow-ups, recorded, then sent to the session on your behalf | Works today | Walkthrough; query 07 on `demo/walkthrough.rl`; on 9 December on the build that ships ([the message](images/app/overseer-follow-up-9dec.png)); `LiveWorkspaceSession.SessionCommands.cs` |
| Rule words to Codex and Copilot sessions | Next | As the row on other harnesses above |

<details>
<summary>The parts outside the picture (16)</summary>

| Part | Band | Status | Proof |
|---|---|---|---|
| The app's keyless replay of the recorded run (the README's way in 4) | You | Windows: works today. Linux and macOS: the headless check works today, and the window opened on GitHub's runners on 9 December | `demo/replay.ps1`; `RecordedReplayTests`; `--verify-replay` in the "Keyless replay" job of [`keyless-checks.yml`](../.github/workflows/keyless-checks.yml) passed on GitHub's Linux and macOS runners on 5 December, and on all three on 7 December ([run 47893253759](https://github.com/joslat/Constellate/actions/runs/47893253759)) ([status](status.md), "Platforms") |
| The chat you can always talk to: a message box at the foot of the Conversation (Send, Resume and send, Start session and send), and a session's Claude Code kept for 15 idle minutes | You | Send and the idle limit: works today. Resume and send, Start session and send: built; live run next | 76607cd, task U3 ([PE2](contract-decisions-chat-always.md)); `ChatResumeTests`. In the rehearsal of 8 December a message from the box was the session's next turn, and after 15 idle minutes the box offered *Resume and send* ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)) |
| Dictation: voice writes, you send | You | Next | [`design/application.md`](design/application.md), "Speaking" |
| The query behind the path, in the app: the Inspector's "From Relate" panel shows the Cypher for a drawn path and for who received only a replaced rule, runs it on a click, and says whether the rows agree with what is drawn | You, Shared memory | Built; live run next | 48fe130, merged at 156354a, task W6; `StoreQueryTests`. On screen in the take of 7 December (*From Relate*, [shots.md](walkthrough/shots.md)); pressing **Run on the store** in a live workspace is next |
| Git observation: the commit that holds the exact bytes a session wrote, recorded beside the file and listed in the Inspector; off by default | One Harness | Built; live run next | `ArtifactCommitProjection.cs`; `GitHeadObservationTests`, `RealLedgerFlowTests.GitObservations`, `ArtifactCommitProjectionTests` ([review](reviews/2026-11-29-c9-git-commit-observation.md)) |
| Open the result the agents built, served on this computer only | One Harness | Works today | The page the sessions built was served on `127.0.0.1` and answered "Pancakes"; again on 8 December ([rehearsal](reviews/2026-12-08-rehearsal-merged-build.md)); `WorkspacePageServer.cs`; `PageServingTests` |
| `list_decisions` returns keys and no words; `read_decision` returns a rule's words and records the delivery | Shared memory | Works today | 3ba8db4 ([LN1](contract-decisions-list-no-words.md)); `ListDecisionsNoWordsTests`. In the take of 7 December each session listed before it read (events 6, 36 and 127 in `demo/walkthrough.rl`), and the ledger holds no packet for a list and one for each of the ten reads |
| Relate in the header: each write the store confirms, named as it happens | Shared memory | Works today | 156354a, task W12; `RelateWriteTests`; seen in the take of 7 December: *Relate · workspace ledger · session Coding 2 · tool call recorded* ([legend](walkthrough/README.md#the-header)) |
| Ask the mind: AgentMemory recall on the same store, with local embeddings | Shared memory | Built; live run next | Off by default (`--memory-ollama`); `MemoryCoexistenceTests`, `HostMemoryTests`, `MemorySearchTests` ([track](tracks/D-memory-search.md)) |
| Lessons as a kind of memory, each with the check or session it was learned from | Shared memory | Next | [`vision.md`](vision.md), "Shared memory, at every level"; the kinds built are rule, preference and practice |
| Stating or correcting a rule in your own words from the Memory view | Shared memory | Next | [`vision.md`](vision.md), "Where it stands today" (Next); [`design/graph-visual-language.md`](design/graph-visual-language.md), "Correct" |
| The Memory view's Git history scope: the stores derived from Git, read in the app with fixed, read-only Cypher | Shared memory | Works today | [Status](status.md), "Git history in the app"; `MemoryView.BuildHistory.cs`, `BuildStoreReader.cs`; `BuildHistoryTests` |
| A browser version in which your own Claude plays the sessions | Read without the app | Next | [`vision.md`](vision.md), the timeline, "After submission"; parked before the submission ([`submission.md`](submission.md)) |
| One fixed rule read sent with your consent, once | Overseer | Built; a person's consent next | `OverseerPermissionTests` (nine headless tests; a session cannot give itself the permission, the host answers 403), `RealLedgerFlowTests.Overseer`; run once on 3 December with consent from a test fixture; task P6 |
| An account's usage in the app, read when you press Refresh | Overseer | Built; live run next | `MainWindow.Allowance.cs`, [`AllowanceWindows.md`](../src/Constellate.App/AllowanceWindows.md); `AllowanceTests`; in the take of 7 December the header said *CC · not reported* |
| The run log, one file per run on each system, never holding words or keys | All | Windows: works today. macOS and Linux: built; first run next | 7c6b737; `RunLogTests`; read on Windows on 7 December ([diagnostics](cross-platform/diagnostics.md)); one line for each of the Overseer's seven messages ([walkthrough, part 14](walkthrough/README.md#14-where-things-are-on-disk-and-the-run-log)) |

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

| Never | What it means |
|---|---|
| A model in the write path | A rule's words are the sentence you approved, kept as written. The mind host writes the ledger, and the app your personal store, with fixed Cypher statements and parameters; no statement is built from text that an agent or a model supplied |
| An agent that approves | Agents have four tools, and none of them approves. A proposal waits until it is answered in the composer |
| The Overseer acting without your permission | It never approves or withdraws a rule, never answers a harness's tool-permission prompt, never pushes, publishes or deletes, and never acts on a session that Constellate did not start. A session cannot give it permission, and when a lot of follow-ups are needed it stops and asks you |
| A drawing of what was not observed | What cannot be observed is shown as "not reported", and no number is made up |
| A second database | The ledger, the personal store, `.mind/` and the snapshots are all Relate stores |
| Words in the run log | No rule's words, chat, brief, prompt, key or token goes into it |

## Words

Session, harness, decision, revision, packet, delivery, artifact, check and mind host are defined in
[`AGENTS.md`, "Words"](../AGENTS.md#words).

## How the picture and the films are made

<details>
<summary>The two films, and the script that draws them</summary>

The picture comes as two silent films made from the same drawing: the standalone film
([`images/brand/intro/arch-v2/`](images/brand/intro/arch-v2/), 33.2 seconds) and its cut for the main film
([`images/brand/intro/arch-v2-short/`](images/brand/intro/arch-v2-short/), 15.2 seconds). Each shows the whole design
dashed and dim, lights what works today, then pushes into the ledger for its two answers under the caption "Markdown
keeps the words. The graph keeps who got them." The You band's caption, "No agent can approve. Your sentence becomes
the rule.", rests on what is verified: no agent has a tool that approves, not that a person pressed the button in
every run. The compositions follow the picture of 8 December; the films rendered from them on 7 December, in the video
kit, show that day's statuses and are to be rendered again.

`images/architecture/build_architecture.py` holds the layout and the words, placed by hand. It writes the SVG, the
two HyperFrames compositions and, with `--relate`, the pictures in Relate's colours, with Relate's mark
([`relate-face.svg`](images/brand/relate/relate-face.svg), embedded whole and unmodified; [source](images/brand/relate/SOURCE.md))
on each part Relate powers; with `--chrome`, a PNG beside each. It fails if a line of text leaves its box, overlaps
another, is smaller than 16 px or falls below 4.5:1 contrast, or if a drawn line runs through a word. The fonts are
subsets of Inter 4.001 and JetBrains Mono 2.304 (SIL Open Font License 1.1, disclosed in [`reuse.md`](reuse.md) and
[`THIRD-PARTY-NOTICES.md`](../THIRD-PARTY-NOTICES.md)). The films are rendered with `npx hyperframes@0.9.9 render`
from copies in the video kit, outside this repository.

</details>
