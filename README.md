<p align="center">
  <img src="docs/images/logo.png" width="92" alt="Constellate: five marks on an arc, from a passed check back to your words">
</p>

<h1 align="center">Constellate</h1>

<p align="center">
  <b>A shared mind for your coding agents, and a visual language to read it.</b><br>
  Every result traces back to the sentence you typed.
</p>

<p align="center">
  Built on <a href="https://github.com/relatedb/relate">Relate by Neo4j</a> · .NET 10 · Avalonia ·
  an entry for the <a href="https://relate.devpost.com/">Relate by Neo4j hackathon 2026</a>
</p>

<p align="center">
  <img src="docs/images/constellate-loop.gif" width="100%" alt="The loop in eight steps: a rule is assumed, a check fails, an agent proposes a change, you state the rule, a fresh chat reads it, the check passes, and a white line runs from the check back to your sentence">
</p>

<p align="center"><sub>
  <b>Design preview.</b> This is an animated mock-up, drawn from the design. It is not a recording of running code.
  The first live story is available as a separate <a href="demo/recordings/first-live-claude/README.md">recorded replay package</a>; the video replacement remains planned.
</sub></p>

---

## The use case

- A fresh chat does not know the rule you set an hour ago.
- An agent works from an assumption that nobody stated.
- A check fails, and nobody can say which rule the code was written under.

Coding agents have memory. What they lack is a record of **who was told what, and where it came from**.

The relationships that matter: which session received which rule, what it made with it, which check ran against
that file, and which of your sentences the rule came from.

## What Constellate does

| What | How |
|---|---|
| **It records every delivery.** | Each time a session is given a rule, the graph keeps which session, which rule, when and how. |
| **It keeps your words.** | An agent can propose a rule. It becomes a rule when you say it, and your sentence is kept as you typed it. |
| **It finds stale work in one query.** | Change a rule, and you see every session that still holds the old one, with the files it wrote and their checks. |
| **It shows the way back.** | Select a passing check. A white line runs to the file, the session, the rule and your sentence. Five hops in the graph. |

## A visual language for agent work

Constellate is more than a viewer. It is a small language for reading what agents do, with three rules of placement.

- **Time runs left to right.**
- **Above a session is what it was given. Below it is what it made.**
- **Amber needs your eye. White is yours.**

<p align="center"><img src="docs/images/marks.png" width="100%" alt="Fourteen marks: live and ended sessions, a rule said by you, an assumption, a proposal, a replaced rule, a delivery, an old delivery, a file, a check, your words, the path, the gauge and the heart"></p>

The full language is in [`docs/design/agentic-workspace-visual-language.md`](docs/design/agentic-workspace-visual-language.md).

## One loop, on screen

The accepted first live loop uses Claude Code under the user's harness replan. The original design
screens below use GitHub Copilot. Minimal sub-agents, sessions in worktrees and a second harness
have since passed their bounded Windows/headless checkpoints; release acceptance remains open.

### 1. An agent proposes. You decide.

Chat 3 read the rule and the failed check, and it proposes a new rule. Nothing changes until you answer, in your own words.

![Workspace now: three chats on a trail, the assumed rule above them, a failed check below, and a proposal that waits on you](docs/mockups/19-now-a-waiting.png)

### 2. See what a change touches.

You stated the rule. Amber marks what was made under the old one: one chat, one file, one failed check.

![Workspace now after you stated the rule: the new rule solid, the old one struck through, and the affected work in amber](docs/mockups/20-now-b-impact.png)

### 3. Follow any result back to your words.

A fresh chat got the task id and nothing else. It read the rule, fixed the importer, and the check passes.

![Workspace now with a white path from the passed check to the file, the chat, the rule and your sentence](docs/mockups/21-now-c-fresh.png)

### 4. The whole morning, to scale.

One lane for each session. The change of rule is a point in time like any other.

![Timeline: lanes for you, the two rules and four chats, with deliveries, files and checks](docs/mockups/24-timeline-a-sessions.png)

### 5. Budgets, hearts and a hand-over.

Each harness shows how much of its allowance is used and when it comes back. Hearts are the limit resets you hold.
When a harness runs low, the overseer proposes a hand-over, and the rules go with the task.

![The budget sheet for three harnesses, with usage windows, reset times and hearts](docs/mockups/27-budget-1-sheet.png)

![The hand-over sheet: where the task can go, and what goes with it](docs/mockups/28-handover-1.png)

<p align="center"><sub>
  Every screen above is a mock-up of the design, with example numbers. All 28 are in <a href="docs/design/screens.md">docs/design/screens.md</a>.
</sub></p>

## How it uses Relate

Relate is the only database. It holds the ledger of who was told what; deliveries, stale work and provenance
are graph paths. The mind host writes fixed, parameterized Cypher. Models never write or approve ledger facts.

**What the graph models.** Ten labels, written by the app and never by a model:

```text
(Workspace)-[:HAS_TASK]->(Task)
(Workspace)-[:HAS_DECISION]->(Decision {key})
(Decision)-[:HEAD]->(Revision {id, text, basis, state, at})
(Revision)-[:SUPERSEDES]->(Revision)
(Revision)-[:DERIVED_FROM]->(Interaction {id, author, text, at})     your recorded words
(Revision)-[:PROPOSED_BY]->(Session)
(Revision)-[:SUPPORTED_BY]->(Check)                                  the evidence
(Packet {id})-[:INCLUDES]->(Revision)
(Session {id, role})-[:RECEIVED {basis, at}]->(Packet)               the delivery
(Session)-[:RUN_ON]->(Harness)
(Session)-[:WORKS_ON]->(Task)
(Session)-[:PRODUCED]->(Artifact {id, path, digest})
(Check {id, passed, rowCount, missing})-[:CHECKED_AGAINST]->(Artifact)
```

**Who still holds a replaced rule, and what did they make with it?**

```cypher
MATCH (d:Decision {key: $key})-[:HEAD]->(head:Revision)
MATCH (head) (()-[:SUPERSEDES]->()){1,5} (old:Revision)
MATCH (s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(old)
WHERE NOT EXISTS { (s)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(head) }
OPTIONAL MATCH (s)-[:PRODUCED]->(a:Artifact)
OPTIONAL MATCH (c:Check)-[:CHECKED_AGAINST]->(a)
RETURN s.id AS session, s.role AS role, old.id AS holds, p.id AS packet,
       collect(DISTINCT a.id) AS produced, collect(DISTINCT c.passed) AS checks
ORDER BY session
```

**From a passing check back to your words.**

```cypher
MATCH (c:Check {id: $check})-[:CHECKED_AGAINST]->(a:Artifact)<-[:PRODUCED]-(s:Session)
      -[:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision)-[:DERIVED_FROM]->(i:Interaction)
RETURN c.passed, a.id, s.id, p.id, r.id, i.author, i.text
```

Both queries run against Relate 1.0.1 in the replay and integration tests. The illustrative stale query above
shows five revision hops; the runtime follows the full revision history. The approved schema and queries are
in [`src/Constellate.Contracts`](src/Constellate.Contracts).

**Which storage mode, and why.**

| Store | Mode | Why |
|---|---|---|
| Working store | A directory, held open by `relate serve` and reached over Bolt | One writer, every query in one place, and AgentMemory can share it |
| Shared mind | Markdown files, one for each node | A rule travels with `git clone` and is reviewed in a pull request |
| Snapshot (planned) | One `.rl` file | An inspectable release artifact for judges |

A home store in your profile comes later, with the view of all your workspaces.

## Where the data lives

| Path | What | In Git |
|---|---|---|
| `.relate/replay/run-*/store/` | A fresh isolated store for each launcher run; retained after exit | No |
| `.mind/` (live host configuration) | Approved rules, revisions and exact words exported as Markdown | Intended for Git; presentation replay does not create it |
| Selected repository `.relate/store/` | Live ledger and rebuildable AgentMemory projection on the same served Relate store | No |
| `demo/checkpoint-story.events.jsonl` | The authored 21-event checkpoint story | Yes; design data, not a live recording |
| `demo/recordings/first-live-claude/` | Exact22-record public selection of the accepted first live story, manifest and inert source evidence | Yes; original sequence gaps and declared source provenance retained |
| `tools/relate/bin/` | Downloaded, checksum-verified native Relate binary | No |
| `demo/checkpoint-story.rl` (planned) | Inspectable release snapshot | Not created yet |

Presentation replay opens its own isolated store and exports no shared mind. Ordinary live mode
uses the selected repository's working store, or a fresh private workspace when none is selected.
Tests use their own owned fixtures.

## How it works

<p align="center"><img src="docs/images/how-it-works.png" width="100%" alt="Three harnesses reach one desktop process with recorders, a mind host and an observatory. The process talks over Bolt to relate serve, which holds the working store. The shared mind is Markdown in Git, and a snapshot is one file"></p>

- **Recorders** turn what a harness does into one kind of event.
- **The mind host** serves four tools to agents: `read_decision`, `list_decisions`, `read_evidence` and `propose_revision`. Agents have no tool that approves.
- **The observatory** draws every event, and replays a recorded story with no key and no harness.
- **Relate** is the only database. The ledger uses parameterized Cypher; AgentMemory.Neo4j/Core2.3.1 indexes permitted turns on the same driver/store. Ask the mind returns exact source quotes and provenance. Memory failure cannot block rule approval.

## Setup and run

From a checkout, install the .NET 10 SDK and PowerShell 7 (`pwsh`). Then run:

```powershell
pwsh -File ./demo/replay.ps1
```

The launcher downloads the pinned Relate 1.0.1 binary, verifies its SHA-256, creates an isolated store, imports
the authored story and opens the Avalonia Workspace view. No API key or attached harness is needed. Choose
`-Moment Waiting`, `Impact` or `Passing`, or scrub events in the app. The replay composer is read only.

For a terminal check without opening a window:

```powershell
pwsh -File ./demo/replay.ps1 -Verify -Moment Passing
```

This command also passed the current Windows integration on 19 November: exit0, 21 committed/applied events, only chat1 stale, and a
passing-check path to the exact rule sentence. It replays authored check results; it does not run a harness
or a recovery check. It prints the store path and shuts down its owned Relate child before exiting.

To replay the accepted live Claude story without a window:

```powershell
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
```

The current Windows run exits0 with22 selected observations, both actual stale R1 holders and
the24-row passing path to the exact approved sentence. A second isolated run from the copied
output package returns identical domain facts. All owned replay children stop. The manifest
keeps original source receipts separately from replay-store metadata; deterministic receipt IDs
may have the same strings in both stores. The user approved the wording by reference. See the
[package provenance and limitations](demo/recordings/first-live-claude/README.md): this command
executes no source, recovery check, harness or model, and the fresh frozen-build recording remains open.

To run the actual process recovery checks, host/ledger integration and application tests:

```powershell
dotnet test Constellate.slnx -c Release
```

The complete historical baseline at `ed30065` is 1,984 tests across 11 suites. Later increments keep
source-bound evidence: current App508, focused Host replay32, prior full Host355 and Memory47 passes,
clean solution builds and both replay routes. These are separate suite results, not a new whole-
solution total. [The execution record](docs/execution-plan.md) links commands, failures and reviews.
Hosted Actions minutes are exhausted, so current checks run locally. Earlier cross-platform CI
at `3fdb1aa` is historical evidence; current macOS/Linux, portable startup and native/manual desktop
acceptance remain open. Earlier publication/native-readback failures retain their unknown causes
in [the process review](docs/reviews/2026-11-16-platform-scheduling-regressions.md) and
[native incident report](docs/reviews/2026-11-16-relate-native-readback.md). Later passes do not
retroactively explain them. Packaged builds will remove the SDK prerequisite.

A public headless startup check uses the existing Copilot login and prepares four fresh private SDK
contexts without a model task or window. On Windows, after building, run:

```powershell
dotnet run --project src/Constellate.App -c Release --no-build -- --verify-live-startup --dotnet 'C:\Program Files\dotnet\dotnet.exe' --relate-binary './tools/relate/bin/relate-windows-amd64.exe'
```

Use your absolute dotnet executable and the pinned binary for your platform. Earlier Windows
checks verified 46 and 52 persisted observations with owned cleanup. Copilot's later HTTP402/
QuotaExceeded model failures remain recorded. Under the user's replan, the first actual loop runs
on Claude Code: four sessions, 23/24 before the user-approved correction, 24/24 after, unchanged
control and exact passing provenance. [The actual cohort review](docs/reviews/2026-11-18-actual-claude-cohort.md)
records its scope, including approval by reference rather than physical typing. Bounded Codex,
sub-agent/worktree and reviewed hand-over checkpoints are also recorded in the execution tracker.

For ordinary live use with Claude Code and local recorded-turn search, substitute your trusted
absolute executable/repository paths in this Windows example:

```powershell
dotnet run --project src/Constellate.App -c Release --no-build -- --live --dotnet 'C:\Program Files\dotnet\dotnet.exe' --harness claude-code --claude-executable 'C:\path\to\claude.exe' --relate-binary './tools/relate/bin/relate-windows-amd64.exe' --workspace 'C:\path\to\repository' --memory-ollama http://127.0.0.1:11434
```

Memory is off unless opted in. It requires an existing local Ollama service and the configured
`bge-m3:latest` profile: 1024 dimensions and the expected digest in
[MemoryModels.cs](src/Constellate.Memory/MemoryModels.cs). Mismatches/failures stay visible; no
fallback or automatic model download runs. Open Memory, type a question and press Ask. Results
quote recorded turns; Show source is read-only and Show recorded moment moves the clock.
Replay/verification/cohort CLI modes reject the memory flag and remain independent of the provider.
An actual local-provider question through headless App controls returns the exact first source
while preserving ledger/heads and confirming cleanup; [the memory review](docs/reviews/2026-11-19-memory-search.md)
separates that proof from controlled tests and unrun native/manual acceptance. The ordinary native
launch above is documented for users; the build agent did not launch a native window.

Presence is available from the first rail button or Ctrl+1. It shows supported-reader cards and
the workspace loaded in that window. Reported starts, positive ends and unreported ends remain
distinct; account usage is not presented as workspace spend. Presence is read-only for composer,
workflow and count edits, including stale controls. Open workspace restores the retained selection
and clock without starting a session. Only explicit owned-live account Refresh reads an account.
The persistent machine-wide home registry remains a deferred Should. The bounded feature passes
full App 481, the replay and both reviews; [Presence evidence](docs/reviews/2026-11-19-presence.md)
records its scope and unrun native/manual/platform checks.

## How we build it

One loop first, then ordered delivery phases. Tracks name folder owners; each phase must pass
implementation, integration and two independent reviews before dependent work starts. See
[execution rules](docs/execution-rules.md) and [the dependency map](docs/dependencies.md).

<p align="center"><img src="docs/figures/build-tracks.png" width="100%" alt="The build as eight tracks over four weeks, with four fixed dates"></p>

| Date | What must be true |
|---|---|
| Fri 20 November | The loop runs from recorded events, with no harness attached |
| Fri 27 November | The loop runs live on Claude Code under the user's replan, or the fallback entry is chosen |
| Fri 4 December | Feature freeze |
| Thu 10 December | Submitted, a day before the deadline |

The plan is in [`docs/design/build-plan.md`](docs/design/build-plan.md). A coding agent starts from
[`AGENTS.md`](AGENTS.md) and [`docs/agent-kickoff.md`](docs/agent-kickoff.md).

## Status

Open the offline [development progress dashboard](docs/progress.html) for every track, milestone,
review state and next task. It is regenerated after material updates and checked for freshness in CI.

| Part | State |
|---|---|
| Design | Done: twelve documents in [`docs/design`](docs/design), 28 mock-ups, one visual language |
| Recorded and first live loops | Accepted in recorded Windows/headless scope; actual Claude loop goes23/24→24/24 with exact user-approved words/control/provenance |
| Copilot | Earlier startup verified; actual model quota failures retained; broader attachment remains later work |
| App and memory | Bounded Windows/headless memory and Presence accepted; current App508/build/both replay routes pass, with original source/local-provider evidence retained |
| First-live public replay | Curated22 original Applied observations, explicit recorded-input route, safe provenance manifest and inert source evidence; frozen-build recording remains open |
| Ordered additions | Minimal sub-agents/worktrees, bounded second harness, budget/hand-over, memory and loaded-workspace Presence accepted; home registry remains deferred |
| Release/platforms | Current portable/macOS/Linux/manual acceptance, snapshot, frozen recording, packages, video and submission remain open; earlier CI is source-bound historical evidence |

## What is in this repository

| Path | What it holds |
|---|---|
| [`docs/design`](docs/design) | The design: proposal, application, screens, build plan, how Relate is used, the two visual languages, research and sources |
| [`docs/mockups`](docs/mockups), [`docs/figures`](docs/figures) | Every screen and diagram as PNG |
| [`docs/images`](docs/images) | The logo, the animated loop and the figures of this page |
| [`docs/agent-kickoff.md`](docs/agent-kickoff.md) | The prompts that start a coding agent on the build |
| [`docs/reuse.md`](docs/reuse.md) | What the build takes from earlier work |
| [`docs/execution-plan.md`](docs/execution-plan.md) | Current track state, review reports and command evidence |
| [`docs/progress.html`](docs/progress.html) | Offline visual track/task dashboard, review evidence and next work |
| [`AGENTS.md`](AGENTS.md) | The standing rules for every coding agent in this repository |
| [`lab`](lab) | The test code and queries behind every "this ran" in the design |

## Reuse and tools

The rules ask for this to be explicit.

- **Relate capabilities:** Cypher with quantified path patterns, the Bolt server `relate serve`, a directory store,
  the Markdown store format, a single-file snapshot made with `relate clone`, and unique constraints. Vector
  search powers source retrieval on that same store.
- **Earlier work:** AgentMemory.Neo4j/Core2.3.1 supply the product memory library. [AgentMemory.McpHost](https://www.nuget.org/packages/AgentMemory.McpHost) was exercised unchanged as a hook helper; AgentEval1.0.0-rc.2 supplies published behavior assertions. Read-only reference projects informed patterns; no reference file was copied. [`docs/reuse.md`](docs/reuse.md) records the sources and licences.
- **Third-party:** Relate by Neo4j, the Neo4j driver for .NET, Avalonia/Skia, the MCP SDK for C#, Inter and JetBrains Mono. VS Code's Agent Host protocol informs the local recorder; its source is referenced, not bundled.
- **AI tools:** the design documents and mock-ups were made with Claude. Codex wrote an implementation brief that gave the demo its story. The code is written with coding agents, which are also the harnesses under test: GitHub Copilot, Claude Code and Codex.

## The name

*Constellate*, verb: to form into a cluster, as stars form a constellation. Sessions, rules and files do that on the canvas.

---

<p align="center"><sub>Every picture on this page is a drawing of the design until this line is removed.</sub></p>
