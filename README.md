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

Relate is the only database. It holds the ledger of who was told what, and the two questions this product answers
are paths through it. A table could hold the facts. Only a graph answers them in one statement.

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

Both ran on Relate 1.0.1 against the demo story and returned the expected rows. A small read over Bolt from .NET
took about half a millisecond. The seed and the queries are in [`lab/09-agentmemory-on-relate`](lab/09-agentmemory-on-relate).

**Which storage mode, and why.**

| Store | Mode | Why |
|---|---|---|
| Working store | A directory, held open by `relate serve` and reached over Bolt | One writer, every query in one place, and AgentMemory can share it |
| Shared mind | Markdown files, one for each node | A rule travels with `git clone` and is reviewed in a pull request |
| Snapshot | One `.rl` file | The replay that needs no key, and the store a judge can open |

A home store in your profile comes later, with the view of all your workspaces.

## Where the data lives

| Path | What | In Git |
|---|---|---|
| `.relate/` | The working store | No. The folder ignores itself |
| `.mind/` | The shared mind: one Markdown file for each rule, each revision and each of your sentences | Yes |
| `demo/checkpoint-story.rl` | The snapshot of the demo story | Yes |

None of the three is in the repository yet. They arrive with the code.

## How it works

<p align="center"><img src="docs/images/how-it-works.png" width="100%" alt="Three harnesses reach one desktop process with recorders, a mind host and an observatory. The process talks over Bolt to relate serve, which holds the working store. The shared mind is Markdown in Git, and a snapshot is one file"></p>

- **Recorders** turn what a harness does into one kind of event.
- **The mind host** serves four tools to agents: `read_decision`, `list_decisions`, `read_evidence` and `propose_revision`. Agents have no tool that approves.
- **The observatory** draws every event, and replays a recorded story with no key and no harness.
- **Relate** is the only database. The ledger is written directly as Cypher. [AgentMemory](https://www.nuget.org/packages/AgentMemory) runs unchanged on the same store as the memory layer.

## Setup and run

There is no app to run yet. The build starts on 16 November 2026, and this section gets its commands on the day
something becomes runnable. The first is the replay, due on 20 November: one command that plays the recorded
story with no key and no harness.

What runs today is the check behind the design, in [`lab/09-agentmemory-on-relate`](lab/09-agentmemory-on-relate):
the demo story as a seed, the two queries above, the Neo4j driver for .NET against `relate serve`, and AgentMemory
unchanged on Relate. It needs the .NET 10 SDK and the Relate 1.0.1 binary. Its README has each command and what it
printed on Linux. The commands for Windows are there too, and they have not been run.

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

| Part | State |
|---|---|
| Design | Done: twelve documents in [`docs/design`](docs/design), 28 mock-ups, one visual language |
| Checks on Relate | Done on Linux: the Neo4j driver for .NET passed six of six checks in three versions, and AgentMemory 2.3.1 passed 13 of 13 steps, unchanged |
| Checks on Windows | Not run yet. They are the first job on Monday 16 November |
| Code | None yet. The build starts on 16 November 2026 |

## What is in this repository

| Path | What it holds |
|---|---|
| [`docs/design`](docs/design) | The design: proposal, application, screens, build plan, how Relate is used, the two visual languages, research and sources |
| [`docs/mockups`](docs/mockups), [`docs/figures`](docs/figures) | Every screen and diagram as PNG |
| [`docs/images`](docs/images) | The logo, the animated loop and the figures of this page |
| [`docs/agent-kickoff.md`](docs/agent-kickoff.md) | The prompts that start a coding agent on the build |
| [`docs/reuse.md`](docs/reuse.md) | What the build takes from earlier work |
| [`AGENTS.md`](AGENTS.md) | The standing rules for every coding agent in this repository |
| [`lab`](lab) | The test code and queries behind every "this ran" in the design |

## Reuse and tools

The rules ask for this to be explicit.

- **Relate capabilities:** Cypher with quantified path patterns, the Bolt server `relate serve`, a directory store,
  the Markdown store format, a single-file snapshot made with `relate clone`, and unique constraints. Vector and
  full-text search come with the memory layer.
- **Reused, from the author's earlier work:** [AgentMemory](https://www.nuget.org/packages/AgentMemory) for the memory layer and AgentEval for behaviour checks, both as packages. The canvas follows the approach of the author's DemoBrain render engine. [`docs/reuse.md`](docs/reuse.md) lists everything taken, file by file.
- **Third-party:** Relate by Neo4j, the Neo4j driver for .NET, Avalonia, SkiaSharp, the MCP SDK for C#, and the GitHub Copilot SDK.
- **AI tools:** the design documents and mock-ups were made with Claude. Codex wrote an implementation brief that gave the demo its story. The code is written with coding agents, which are also the harnesses under test: GitHub Copilot, Claude Code and Codex.

## The name

*Constellate*, verb: to form into a cluster, as stars form a constellation. Sessions, rules and files do that on the canvas.

---

<p align="center"><sub>Every picture on this page is a drawing of the design until this line is removed.</sub></p>
