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
  The first live recording replaces it on 27 November 2026.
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

The first release proves one loop on one harness, GitHub Copilot. Sub-agents, sessions in worktrees and a second
harness follow in that order.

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
| `demo/checkpoint-story.events.jsonl` | The authored 21-event checkpoint story | Yes; design data, not a live recording |
| `tools/relate/bin/` | Downloaded, checksum-verified native Relate binary | No |
| `demo/checkpoint-story.rl` (planned) | Inspectable release snapshot | Not created yet |

The launcher opens no live store and exports no shared mind. Tests use their own temporary stores.

## How it works

<p align="center"><img src="docs/images/how-it-works.png" width="100%" alt="Three harnesses reach one desktop process with recorders, a mind host and an observatory. The process talks over Bolt to relate serve, which holds the working store. The shared mind is Markdown in Git, and a snapshot is one file"></p>

- **Recorders** turn what a harness does into one kind of event.
- **The mind host** serves four tools to agents: `read_decision`, `list_decisions`, `read_evidence` and `propose_revision`. Agents have no tool that approves.
- **The observatory** draws every event, and replays a recorded story with no key and no harness.
- **Relate** is the only database. The ledger is written directly as Cypher. Compatibility with [AgentMemory](https://www.nuget.org/packages/AgentMemory) on Relate is checked; the product's memory layer is still to come.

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

This command ran on Windows on 16 November: exit0, 21 committed/applied events, only chat1 stale, and a
passing-check path to the exact rule sentence. It replays authored check results; it does not run a harness
or a recovery check. It prints the store path and shuts down its owned Relate child before exiting.

To run the actual process recovery checks, host/ledger integration and application tests:

```powershell
dotnet test Constellate.slnx -c Release
```

The latest integrated Windows run passed 1,174 tests with no failures or skips. It includes actual interrupted/
resumed fixture processes (R1:23/24, missing17; R2:24/24), HTTP/MCP, real Relate, exact-artifact behavior
receipts and headless app rendering. Memory still has one scaffold test; it does not establish that feature.
Earlier combined runs have process-fixture access failures; direct diagnostics locate File.Move
publication, with the original holder/cause unknown. [Platform and process evidence](docs/reviews/2026-11-16-platform-scheduling-regressions.md)
records those failures and the reviewed repairs. CI at3fdb1aa passes all11 suites/1,174 tests on
Windows, Linux and macOS, including the separate fixture cleanup/diagnostic repair and bounded
project scheduling policy. A later passing run does not establish either earlier incident's cause.
The preceding e3e517f Windows run fails
one test when native Relate readback exits with an access violation after emitting its rows. The
recurrent crash remains unresolved; a later passing run does not establish a fix.
[The incident report](docs/reviews/2026-11-16-relate-native-readback.md) preserves the evidence.
Native desktop visual acceptance remains unrun. Packaged builds will remove the SDK prerequisite.

A public headless startup check uses the existing Copilot login and starts four fresh private SDK
contexts without a model task or window. On Windows, after building, run:

```powershell
dotnet run --project src/Constellate.App -c Release --no-build -- --verify-live-startup --dotnet 'C:\Program Files\dotnet\dotnet.exe' --relate-binary './tools/relate/bin/relate-windows-amd64.exe'
```

Use your absolute dotnet executable path and the pinned binary for your platform. The actual Windows
command with absolute paths exits0:46 committed observations, confirmed receipts/drain/runtime
cleanup and0 remaining owned processes/descriptors. An earlier52-observation startup also verifies
the pure read model and persisted-ledger reopen. Native UI remains unrun. The reviewed baseline
generation API stops for source inspection; explicit local acknowledgement can then run and record
the exact-source baseline check. The reviewed Proposer API verifies evidence and stops at the human
composer. The reviewed original-Fixer API then requires its actual approval and stops for corrected
source inspection;220 targeted App tests pass. Explicit corrected-source checking, public workflow
actions and the actual model-source/human story remain open.

Actual model attempts have not produced source. Reviewed HTTP actor and exact MCP-name compatibility
changes preserve the scoped guards. Fixed diagnostics in the fifth fresh attempt report HTTP402 and
SDK Quota/QuotaExceeded before MCP/source. All five failed runs retain evidence and confirm owned
cleanup. Further inference awaits changed quota availability; repository workflow work continues.
Source execution and the full human composer loop remain open.

## How we build it

One loop first. Contracts before code. Then eight tracks, most of them side by side, each in its own worktree.

<p align="center"><img src="docs/figures/build-tracks.png" width="100%" alt="The build as eight tracks over four weeks, with four fixed dates"></p>

| Date | What must be true |
|---|---|
| Fri 20 November | The loop runs from recorded events, with no harness attached |
| Fri 27 November | The loop runs live on GitHub Copilot, or the fallback entry is chosen |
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
| Recorded loop | Integrated; all11 solution suites/1,174 Windows tests pass; earlier publication/native incident causes remain unresolved |
| Live Copilot | Public headless startup and52-event cleanup verified; actual SDK QuotaExceeded/HTTP402 prevents source generation |
| App | Baseline inspection/check, Proposer and original-Fixer APIs reviewed; corrected-source check, public workflow actions and actual human story remain open |
| Additions and release | Strict quota source verified; usable gauge, memory layer, other harnesses, packages, snapshot and video remain open |
| Other platforms | CI3fdb1aa passes all11 suites/1,174 tests on Windows/macOS/Linux; prior incident causes remain unknown |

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
  the Markdown store format, a single-file snapshot made with `relate clone`, and unique constraints. Vector and
  full-text search come with the memory layer.
- **Earlier work:** [AgentMemory.McpHost](https://www.nuget.org/packages/AgentMemory.McpHost) is exercised unchanged as a hook helper. AgentEval1.0.0-rc.2 supplies published behavior assertions; the AgentMemory product memory layer follows later. Read-only reference projects informed patterns; no reference file was copied. [`docs/reuse.md`](docs/reuse.md) records the sources and licences.
- **Third-party:** Relate by Neo4j, the Neo4j driver for .NET, Avalonia/Skia, the MCP SDK for C#, Inter and JetBrains Mono. VS Code's Agent Host protocol informs the local recorder; its source is referenced, not bundled.
- **AI tools:** the design documents and mock-ups were made with Claude. Codex wrote an implementation brief that gave the demo its story. The code is written with coding agents, which are also the harnesses under test: GitHub Copilot, Claude Code and Codex.

## The name

*Constellate*, verb: to form into a cluster, as stars form a constellation. Sessions, rules and files do that on the canvas.

---

<p align="center"><sub>Every picture on this page is a drawing of the design until this line is removed.</sub></p>
