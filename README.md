<p align="center">
  <img src="docs/images/brand/logo/constellate-mark.svg" width="128" alt="Constellate logo: a white path from a green check through a file, a session and a rule to your words, on an arc that reads as a C">
</p>

<h1 align="center">Constellate</h1>

<p align="center">
  <b>The One Harness for your coding agents.</b><br>
  Today it runs your Claude Code sessions, gives every one of them the rules and practices you approved, keeps them
  going on your plan when you allow it, and records who received what and what each made.
  Every rule, every delivery and every result is in one Relate graph you can query.
</p>

<p align="center">
  <img src="docs/images/brand/current/relate-mark.png" width="18" height="18" align="top" alt="Relate mark"> Built on <a href="https://github.com/relatedb/relate">Relate by Neo4j</a> ·
  an entry for the <a href="https://relate.devpost.com/">Relate by Neo4j hackathon 2026</a>
</p>

<p align="center">
  <a href="https://github.com/joslat/Constellate/actions/workflows/keyless-checks.yml"><img src="https://github.com/joslat/Constellate/actions/workflows/keyless-checks.yml/badge.svg" alt="Keyless checks: store queries and keyless replay on Windows, Linux and macOS"></a>
</p>

<table align="center">
<tr>
<td align="center" width="25%"><a href="https://youtu.be/N8Gh-6vIb40"><img src="docs/images/readme/film.jpg" width="170" alt="The film's first seconds: Starchart's marks gathered into the Constellate logo"><br><b>Watch the film</b></a><br><sub>Two minutes</sub></td>
<td align="center" width="25%"><a href="https://getconstellate.dev/explore/?repo=relate"><img src="docs/images/readme/explorer.jpg" width="170" alt="The browser explorer on Relate's own repository"><br><b>Try it in your browser</b></a><br><sub>On Relate's own repository, nothing to install. Or <a href="https://getconstellate.dev/explore/#loop">replay the run</a></sub></td>
<td align="center" width="25%"><a href="docs/setup-windows.md"><img src="docs/images/readme/install.jpg" width="170" alt="A terminal on a clean Windows PC: Claude Code signed in, then git clone of Constellate"><br><b>Install and set up</b></a><br><sub>A clean Windows PC to a passing check. Or <a href="docs/setup-with-your-agent.md">leave it to your agent</a></sub></td>
<td align="center" width="25%"><a href="docs/walkthrough/README.md"><img src="docs/images/readme/walk.jpg" width="170" alt="The Timeline of a live run with real Claude Code"><br><b>Walk along with me</b></a><br><sub>From install to the Overseer at work</sub></td>
</tr>
<tr>
<td align="center"><a href="docs/walkthrough/interface.md"><img src="docs/images/readme/app.jpg" width="170" alt="The Constellate window: rail, header, Timeline and side panel"><br><b>The app</b></a><br><sub>Every view, control and state</sub></td>
<td align="center"><a href="docs/walkthrough/starchart.md"><img src="docs/images/readme/starchart.jpg" width="170" alt="Starchart's marks, each with what it means"><br><b>Starchart</b></a><br><sub>What every mark means</sub></td>
<td align="center"><a href="docs/architecture.md"><img src="docs/images/readme/architecture.jpg" width="170" alt="The architecture: you, the One Harness, Starchart, the Overseer, and Relate below"><br><b>Architecture</b></a><br><sub>What works today, what comes next</sub></td>
<td align="center"><a href="#how-it-uses-relate"><img src="docs/images/readme/relate.jpg" width="170" alt="Relate's mark among relationships"><br><b>How it uses Relate</b></a><br><sub>The graph model and the queries</sub></td>
</tr>
</table>

<p align="center"><sub>On YouTube: <a href="https://youtu.be/N8Gh-6vIb40">the film</a> (2 min), <a href="https://youtu.be/VALbFQPISd4">the fast track</a> (11 min) and <a href="https://youtu.be/WHOOaZE6PFk">the full walkthrough</a> (20 min). All of it as a site:
  <a href="https://getconstellate.dev/">getconstellate.dev</a>. The paper: <a href="https://zenodo.org/records/25028883">on Zenodo</a></sub></p>

> **For judges, in 30 seconds.** Three ways in, fastest first:
> 1. **In your browser, nothing to install:** [Relate's own repository in the explorer](https://getconstellate.dev/explore/?repo=relate), or [the recorded run, replayed](https://getconstellate.dev/explore/#loop).
> 2. **One line, with [Relate](https://github.com/relatedb/relate/releases) installed:** `relate query -d demo/constellate-loop.rl --read-only --markdown < demo/queries/01-stale-work.cypher` in a clone prints who still worked from the replaced rule ([what it prints](#first-result-in-30-seconds)).
> 3. **The desktop app on Windows:** [download `Constellate-win-x64.zip`](https://github.com/joslat/Constellate/releases/latest), extract it to a plain folder such as `C:\Constellate`, and double-click `Constellate.exe` (SmartScreen: More info, Run anyway). It opens on the recorded run; no account, key or model. macOS and Linux downloads are on the same page.
>
> Then [where to look for each criterion](#for-judges).

When did you last tell your coding agent to **continue**? To apply **the practices you like**, again? To tell
you **where it is**? To work **the way you asked**? To show you **why** it decided that?

**With Constellate, you tell it once.** Every agent receives it. The Overseer keeps them on it, but only with your
permission. Relate shows who received what. What works today, and what comes next:
[the table below](#what-constellate-is-meant-to-be-and-where-it-stands-today).

**Asked of Relate's own repository:** two rules of its `AGENTS.md` still pointed to `relate-core/src/preview.rs` for
156 commits after that file moved on 2 December 2026 (it is now `preview/mod.rs`). An agent that followed them would
look for a file that no longer existed. We first saw it by reading. Now [query 22](demo/outside-queries/22-paths-the-tree-no-longer-has.cypher)
finds it without being told what to look for: it checks every path the rules name against the tree.
[See it in your browser](https://getconstellate.dev/explore/?repo=relate).

**One moment:** you run three Claude Code sessions on one repository and change a rule. Which sessions still work
from the old rule, and what did they write? One Cypher query tells you, and a passing check leads back to the
sentence you approved. [Try it in 30 seconds](#first-result-in-30-seconds).

There are two ways to see it. While your agents work, the **desktop app** keeps a ledger of which session got which
rule and what it made (the recording below). The **browser explorer** asks the same question of plain Git history:
what did the instruction files say when each commit was made? It can also replay the app's recorded run, step by
step.

<p align="center">
  <img src="docs/images/app/replay.gif" width="100%" alt="Ten seconds of the Constellate desktop app replaying a recorded run. Four sessions appear on a line in time order. The first receives an assumed rule and its check fails with 23 rows. The third proposes a new revision of the rule. An approved sentence replaces the rule, and two sessions are marked in amber as having received the replaced one. The fourth session receives the new rule and its check passes with 24 rows. A white line then runs from the passing check through the file, the session and the rule to the approved sentence.">
</p>

<p align="center"><sub>
  The desktop app on 5 December 2026, replaying a live Claude Code run of 18 November
  (<a href="demo/recordings/first-live-claude/README.md">recording and provenance</a>). Amber: who received the
  replaced rule. White: the path from the passing check back to the sentence. Stills:
  <a href="docs/images/app/replay-path.png">the path</a>,
  <a href="docs/images/app/replay-first-screen.png">the whole window</a>.
</sub></p>

---

## For judges

| Criterion | Where to look first | Time |
|---|---|---|
| Relate and connected context | [First result in 30 seconds](#first-result-in-30-seconds), then [How it uses Relate](#how-it-uses-relate): the storage modes, the graph model and the two path queries. The live walkthrough's memory, as [a store you can query](demo/README.md#the-walkthroughs-memory) | 2 min |
| Functionality and completeness | The recording above is the real app replaying a real run; [the same run replays in your browser](https://getconstellate.dev/explore/#loop). [What works today, and what comes next](#what-works-today-and-what-comes-next) says what is verified, and where | 2 min |
| Usefulness | [Use case](#use-case), then [What it found](#what-it-found) in three public repositories and in its own build | 2 min |
| Documentation and reproducibility | [Setup and run](#setup-and-run): the browser, one line, your own agent, the desktop replay. Or [leave it to your agent](docs/setup-with-your-agent.md): Claude Code, Copilot or Codex sets it up with you. Provider, model and key are there and in [`.env.example`](.env.example). Step by step with pictures: [Walk along with me](docs/walkthrough/README.md) | 1 min |
| Creativity | The product's question, asked of [Relate's own repository](https://getconstellate.dev/explore/?repo=relate) and of [the three weeks in which coding agents built this entry](https://getconstellate.dev/explore/) | 1 min |

Every count on this page that comes from a store is read back from it by
[`tools/submission/Test-Submission.ps1`](tools/submission/Test-Submission.ps1), which fails if the page and the
stores disagree.

## First result in 30 seconds

The recorded run, in three sentences. A session received an assumption nobody had approved, supplied on purpose
for this run, and wrote an importer; a crash-recovery check found 23 of 24 rows. A second session proposed a new
revision; the owner approved one sentence, and that sentence became the rule. A fresh session received it, wrote
the importer again, and the check passed with 24 of 24.

Who received only the rule that was replaced, and what did they make? With
[Relate](https://github.com/relatedb/relate/releases) installed, in bash or zsh:

```bash
git clone https://github.com/joslat/Constellate && cd Constellate
relate query -d demo/constellate-loop.rl --read-only --width 116 < demo/queries/01-stale-work.cypher
```

```text
+------------+---------------------------------------------+------------------+-------------+--------+-------------+
| session    | replacedRule                                | produced         | checkPassed | rows   | missingRows |
+------------+---------------------------------------------+------------------+-------------+--------+-------------+
| "Importer" | "Before saving each row, durably advance    | "ImportBatch.cs" | false       | 23     | [17]        |
|            | the checkpoint cursor to that row's ID in a |                  |             |        |             |
|            | separate commit. Resume by skipping every   |                  |             |        |             |
|            | input row whose ID is less than or equal to |                  |             |        |             |
|            | the saved cursor."                          |                  |             |        |             |
| "Proposer" | "Before saving each row, durably advance    | <null>           | <null>      | <null> | <null>      |
|            | the checkpoint cursor to that row's ID in a |                  |             |        |             |
|            | separate commit. Resume by skipping every   |                  |             |        |             |
|            | input row whose ID is less than or equal to |                  |             |        |             |
|            | the saved cursor."                          |                  |             |        |             |
+------------+---------------------------------------------+------------------+-------------+--------+-------------+
```

The Importer received the replaced rule and its file lost row 17. The Proposer received it and wrote nothing.
`--width` wraps the long cell; `--markdown` prints the same two rows for a pipe. In PowerShell 7, pipe the file in:
`Get-Content -Raw demo/queries/01-stale-work.cypher | relate query -d demo/constellate-loop.rl --read-only --markdown`.
No Relate on this machine: [Setup and run](#setup-and-run) fetches a pinned binary, or use the browser link above.

## What Constellate is meant to be, and where it stands today

Ambitious, and honest about what works today. The full account, with the timeline, is in
[`docs/vision.md`](docs/vision.md).

| Pillar | The aim | Works today | Next |
|---|---|---|---|
| **The One Harness** | One harness that brings the coding-agent harnesses together: it starts your agents, gives each the rules that hold, records what each made and watches over all of them | Drives Claude Code live: sessions with their roles and models, rules over MCP, the files each writes and their checks, drawn as it works. The page a session built opens from the app. Seen live on 7, 8 and 9 December | Copilot and Codex live, after the submission |
| **Shared memory, at every level** | What you teach one agent, every agent receives: rules, preferences, how you like to work, lessons; for the session, the task, the workspace and you | Say a rule, preference or practice in the chat: the session proposes, you approve, your words are kept as typed, and every later session receives it. Personal items live in your own Relate store and reach every workspace. The Memory view shows each level. Seen live on 7 December: [its memory, as a store](demo/README.md#the-walkthroughs-memory) | Lessons. Memory across harnesses |
| **The Overseer, on a leash** | Watches every session and does the managing you would do: notices stale rules, keeps the work moving on your plan, makes good use of your subscriptions. It acts only with your permission | When a session stops with plan steps open, it sends the next step with your practices and asks for the tests. You give permission once, in Settings, and can revoke it; every message is recorded as sent on your behalf. Live on 7, 8 and 9 December, each message sent by itself (a script operated the app and gave the permission, on the owner's instruction). On 9 December its message took a stopped session to the end: 19 tests passed, 0 failed ([the message](docs/images/app/overseer-follow-up-9dec.png)) | Usage and hand-over live; finer permissions |

**Measured, on 8 December, five fresh sessions a side:** with your four items in memory, 5 of 5 wrote unit tests; without them, 1 of 5. Unit tests, an integration test and Relate loaded as `RELATE-WASM.md` says, all three: 4 of 5 against 0 of 5. All 10 loaded Relate: the difference is the tests. This counts tests written, not passed. Run under Node afterwards, their unit tests passed; no integration test passed under Node, because they import Relate's browser build from its web address, which Node will not load. Five runs a side is small; [the article](docs/articles/tell-it-once-measured.md), [the full table and its limits](docs/measures/w14-with-and-without.md), and [what each session left](docs/measures/w14-runs/).

Live mode runs on Windows and on a Mac. On 10 and 11 December the Mac download ran on a rented Mac mini with macOS 27:
the recorded run and its check, and live mode with real Claude Code sessions, from a new workspace through the Overseer
to a rule approved and followed by the next session, and a chat resumed after a restart
([what ran](docs/reviews/2026-12-11-mac-live-findings.md)). The app's window also opened on GitHub's
macOS and Linux runners on 9 December, replaying the recorded run ([macOS](docs/images/app/window-macos-2026-12-09.png),
[Linux](docs/images/app/window-linux-2026-12-09.png)). The store queries and the app's headless replay check pass on
GitHub's macOS and Linux runners.

<p align="center">
  <a href="docs/architecture.md"><img src="docs/images/architecture/architecture-constellate-3d-today.png" width="100%" alt="What works today: you say it once and approve in your words; on top, the One Harness runs your coding agents (Claude Code today, Codex and Copilot next), Starchart shows every agent at work, and the Overseer keeps them going on a leash; below, Relate holds the knowledge and memory: the shared mind, which every agent receives, and your private mind, carried into every project"></a>
</p>

**See it:** the architecture above, [in full](docs/architecture.md), with
[where it is going](docs/images/architecture/architecture-constellate-3d-vision.png). It is drawn in Starchart, a
visual notation for coding agents ([what each mark means](docs/walkthrough/starchart.md)).
[Walk along with me](docs/walkthrough/README.md) is a guide from install to the Overseer at work, with every picture
taken from a live run. Its two reference guides are [the Constellate interface](docs/walkthrough/interface.md) (every
view, control and state) and [Starchart](docs/walkthrough/starchart.md) (every mark and what it means). All of it, as
a site: [getconstellate.dev](https://getconstellate.dev/).

## Use case

For a developer who runs several coding-agent sessions (Claude Code, Copilot, Codex) on one repository.

- A fresh chat does not know the rule you set an hour ago.
- A session is given an assumption that nobody stated.
- A check fails, and nobody can say which instruction is behind the code.

What this entry shows of that, and what it does not: the one case where a replaced rule meets a failing check is
a small task with an assumption supplied on purpose, run live three times. The ledger was not running while this
repository was built, so there is no case from it that we did not set up. What was found in real work comes from Git history
([What it found](#what-it-found)), which records what the instruction files said, not who received them.

Coding agents have memory. What they lack is a record of **who was told what, and where it came from**.
Constellate keeps that record, the ledger, as a graph in a Relate store:

| What | How |
|---|---|
| **Every delivery is recorded.** | Each time a session is given a rule, the graph keeps which session, which revision of the rule, when and how. |
| **An agent may propose; only you permit.** | A proposed revision waits with its evidence and becomes the rule only when you approve it, in the composer; your sentence is kept word for word. Agents have no tool that approves. In the public recording an agent proposed the sentence and the owner approved it from the command line: the store marks approved words "said by you", and who proposed them is in its event log. |
| **Stale work is one query.** | Change a rule, and you see every session that received only a replaced revision, with the files it wrote and their checks. |
| **Every result has a way back.** | Select a passing check. A path runs to the file, the session, the delivery, the rule and the sentence it came from. |

Agents get four tools: `read_decision`, `list_decisions`, `read_evidence` and `propose_revision`. One local
process serves them and is the only writer of the ledger, with fixed Cypher and parameters; no model sits in its
write path.

## How it uses Relate

Relate is the only database. It holds the ledger of who was told what, so deliveries, stale work and provenance are
graph paths and not application code.

**Mode, and why.**

| Store | Mode | Why this mode |
|---|---|---|
| The live ledger of one repository | A directory, held open by `relate serve` and reached over Bolt with the Neo4j driver | One writer, and every query in one place |
| Approved rules, to share | Markdown files, one for each node (`.mind/`) | A rule travels with `git clone` and is reviewed in a pull request |
| Snapshots | Single `.rl` files made with `relate clone` | Stores a judge can open and query without the app: the recorded run, this build, three outside repositories |
| In the browser | In memory, on Relate's WebAssembly build | The explorer runs Cypher in the page, with no server |

**What the graph models.** The core of the ledger. The full schema is in
[`src/Constellate.Contracts/Ledger.md`](src/Constellate.Contracts/Ledger.md).

```text
(Workspace)-[:HAS_TASK]->(Task)
(Workspace)-[:HAS_DECISION]->(Decision {key})
(Decision)-[:HEAD]->(Revision {id, text, basis, state, at})
(Revision)-[:SUPERSEDES]->(Revision)
(Revision)-[:DERIVED_FROM]->(Interaction {id, author, text, at})     the approved sentence
(Revision)-[:PROPOSED_BY]->(Session)
(Revision)-[:SUPPORTED_BY]->(Check)                                  the evidence
(Packet {id})-[:INCLUDES]->(Revision)
(Session {id, role})-[:RECEIVED {basis, at}]->(Packet)               the delivery: this relationship and its Packet
(Session)-[:RUN_ON]->(Harness)
(Session)-[:WORKS_ON]->(Task)
(Session)-[:PRODUCED]->(Artifact {id, path, digest})
(Check {id, passed, rowCount, missing})-[:CHECKED_AGAINST]->(Artifact)
(Decision)-[:HAS_PROPOSAL]->(LedgerProposal)-[:PROPOSES]->(Revision)  the revision a proposal became; its proposed words are in its log entry
(LedgerProposal)-[:MADE_BY]->(Session)
(LedgerApproval)-[:APPROVES]->(Revision)                             what the owner approved
(LedgerApproval)-[:ANSWERS]->(LedgerProposal)
(SceneEvent {seq, at, json})-[:RECORDS]->(the one node that log entry recorded)
```

The same model as a picture. The thick arrows are the five hops of the second query below, from a check back to
the approved sentence:

```mermaid
flowchart LR
  Check -- CHECKED_AGAINST --> Artifact
  Session -- PRODUCED --> Artifact
  Session -- RECEIVED --> Packet
  Packet -- INCLUDES --> Revision
  Revision -- DERIVED_FROM --> Interaction["Interaction<br/>the approved sentence"]
  Decision -- HEAD --> Revision
  Revision -- SUPERSEDES --> Revision
  Revision -- PROPOSED_BY --> Session
  Revision -- SUPPORTED_BY --> Check
  Workspace -- HAS_DECISION --> Decision
  Workspace -- HAS_TASK --> Task
  Session -- WORKS_ON --> Task
  Session -- RUN_ON --> Harness
  Decision -- HAS_PROPOSAL --> LedgerProposal
  LedgerProposal -- PROPOSES --> Revision
  LedgerProposal -- MADE_BY --> Session
  LedgerApproval -- APPROVES --> Revision
  LedgerApproval -- ANSWERS --> LedgerProposal
  linkStyle 0,1,2,3,4 stroke-width:4px
```

Not in the picture: each entry of the event log (`SceneEvent`) points with `RECORDS` at the one node it recorded.

**Who still holds a replaced rule, and what did they make?** A session "holds" a replaced rule when it received
that revision and no newer one; nothing more is claimed. The pattern follows `SUPERSEDES` at any length, and a
session that received two replaced revisions is listed once, for the newer. In the recorded run `import.checkpoint`
has two revisions, so the chain it finds is one hop. On Relate's own history the same `[:SUPERSEDES*1..]` pattern, in
[query 02 for outside repositories](demo/outside-queries/02-still-as-it-was.cypher), follows up to seven hops: the rule
"Merge bar and review-loop bounds" has 8 revisions.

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

On the shipped store this returns two rows, the ones shown above.

**From a passing check back to the sentence.**

```cypher
MATCH (check:Check {passed: true})-[:CHECKED_AGAINST]->(artifact:Artifact)
MATCH (session:Session)-[:PRODUCED]->(artifact)
MATCH (session)-[:RECEIVED]->(packet:Packet)-[:INCLUDES]->(revision:Revision)
MATCH (revision)-[:DERIVED_FROM]->(words:Interaction)
RETURN check.rowCount AS rows,
       artifact.path AS file,
       session.role AS session,
       packet.id AS packet,
       revision.basis AS basis,
       words.author AS saidBy,
       words.text AS words
```

One row: 24 rows, `ImportBatch.cs`, the Fixer, its packet, and the approved sentence, word for word. The path is
five hops: check, file, session, delivery, rule, sentence. These are the
exact texts of `demo/queries/01-stale-work.cypher` and `02-path-to-your-words.cypher`; both answer in about 3 ms.
The shipped store has 49 nodes and 66 relationships (counted with `relate`); 22 of the nodes are recorded event-log
entries. One of the 49 nodes has no relationship: the schema version marker. Each of the 22 entries, kept as JSON,
is linked by `RECORDS` to the node it recorded; the three proposals are linked to their rule, their revision and
their session, and the approval to the revision it approved and the proposal it answered. The two queries above
run over the story's nodes, not the log;
[`04-what-the-event-log-recorded.cypher`](demo/queries/04-what-the-event-log-recorded.cypher) walks from a log
entry to what it recorded and on to the rule. The file is 57 KB. It is small on purpose: one task, four sessions. The larger graphs are under
[What it found](#what-it-found).

## Setup and run

Five ways in. Each needs more than the one before it, starting with nothing. A download with nothing to build is on
the [release page](https://github.com/joslat/Constellate/releases/latest), for Windows, macOS (both chips) and Linux.
It is self-contained, with the pinned Relate binary and the recorded run, and a `START-HERE.txt` for each system
([Download and run](docs/setup-windows.md#download-and-run)). Each download's recorded run was checked on the system
that built it. Live mode is tested on Windows and, since 11 December, on a Mac; not yet on Linux. On a Mac or
Linux, see [what runs there today](docs/setup-windows.md#on-a-mac-or-linux). **Have a Mac or a Linux PC?** Few people have opened
those downloads on their own computer yet: the [testing guide](docs/beta-testing.md) says what to try in twenty minutes and
which log to send.

**Leave it to your agent.** Rather not read the five ways below? The repository carries a setup skill,
[`constellate-setup`](.agents/skills/constellate-setup/SKILL.md), for the agent you already use. It checks what you
have, installs what is missing once you say yes, and runs the way in you choose. It asks before anything opens a window
or uses a model, and never touches a key or a sign-in.

| Your agent | In a clone, type | Or say |
|---|---|---|
| Claude Code | `/constellate-setup` | *set up Constellate* |
| GitHub Copilot, in VS Code or the CLI | `/constellate-setup` | *set up Constellate* |
| Codex | `$constellate-setup` | *set up Constellate* |

No clone yet? Paste this into any of them: *Clone https://github.com/joslat/Constellate.git into a folder I choose,
then follow .agents/skills/constellate-setup/SKILL.md.* What it asks, what it never does, and what it answered when
it was tried: [Leave it to your agent](docs/setup-with-your-agent.md).

**1. In your browser.** Open [the explorer](https://getconstellate.dev/explore/?repo=relate), served from
[`docs/`](docs) by GitHub Pages. Choose a repository, click a finding, and read the Cypher behind what you see.
The second view, [the recorded loop](https://getconstellate.dev/explore/#loop), replays the app's
recorded run. Press Play, or one of the three steps, and each mark appears at the time the store recorded for it,
with the Cypher that asks the store what it held by then. A box at the bottom runs Cypher in the page, on Relate's WebAssembly build, on
an in-memory copy of the store you are looking at. For Relate's repository, that copy matches the committed store
node for node. No install, no login, no key.

**2. One line, with Relate installed** (from [its releases](https://github.com/relatedb/relate/releases)), from the
root of a clone. In bash or zsh:

```bash
relate query -d demo/constellate-loop.rl --read-only --markdown < demo/queries/01-stale-work.cypher
relate query -d demo/outside/relate.rl --read-only --markdown < demo/outside-queries/01-most-rewritten-rules.cypher
```

The second line walks Relate's own repository: which of its agent rules changed most often, a variable-length
path over `SUPERSEDES`. In PowerShell 7, pipe the file in: `Get-Content -Raw <file> | relate query -d <store>
--read-only --markdown`. Both lines were run on Relate 1.0.1 and on 1.5.0, on Windows (Git Bash and PowerShell).

Without Relate installed, this repository fetches the pinned 1.0.1 binary and checks its SHA-256. That needs
PowerShell 7 (`pwsh`), on any system:

```bash
RELATE="$(pwsh tools/relate/Get-Relate.ps1 | tail -1 | tr -d '\r')"; relate() { "$RELATE" "$@"; }   # bash, zsh, Git Bash
```

```powershell
Set-Alias relate (pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1)               # PowerShell
```

In a terminal, leave out `--markdown` for Relate's own table, and add `--width 116` (or your window's width) so that long cells wrap: in a Windows console, Relate 1.5.0 did not fit the table to the window by itself. Keep `--read-only`: Relate 1.0.1 rewrites a `.rl` file when it opens it without the flag (1.5.0 does not). Add
`--max-rows 0` for more than 100 rows. All queries, with their outputs: [`demo/README.md`](demo/README.md) for
the recorded run, [`tools/buildgraph/README.md`](tools/buildgraph/README.md) for this build,
[`demo/outside/README.md`](demo/outside/README.md) for the outside repositories.

**3. With your own agent.** `pwsh demo/agent/New-McpConfig.ps1` writes a configuration that starts Relate's own
read-only MCP server (`relate serve --mcp stdio --read-only`) on the store, with no code of ours in between.
[`demo/agent/`](demo/agent) has the command for Claude Code, questions to ask and a real transcript. The script
was run on Windows only. With Relate installed no script is needed; the server is this one command, for your
agent's MCP configuration (run on 1.5.0, where it offers `read_cypher` and `get_schema`):

```bash
relate serve --database "$PWD/demo/constellate-loop.rl" --mcp stdio --read-only
```

**4. The desktop app, replaying the recorded run. No key.** Needs the .NET SDK 10.0.4xx and PowerShell 7.4 or
later. Windows x64 also needs the
[Visual C++ v14 x64 runtime](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist); Linux x64
needs glibc 2.39 or newer, ICU and `libfontconfig1`
([verified host requirements](docs/reviews/2026-12-03-relate-binary-host-requirements.md)).

```powershell
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Moment Passing
```

The first command verifies the recording and prints its report; the second opens the app. Both fetch the pinned
Relate binary, build the app (the first time takes longer; a build that fails once because another process held a
file is tried once more) and import the recorded observations into an isolated store. On Windows the verification
exits 0 and reports 23 rows before the approved rule, 24 rows after, and the exact approved sentence. The first command
also passed on GitHub's Linux and macOS runners, where the app's window opened too on 9 December
([macOS](docs/images/app/window-macos-2026-12-09.png), [Linux](docs/images/app/window-linux-2026-12-09.png)); **live
mode is verified on Windows and on a rented Mac (11 December), not on Linux.** In the app,
Memory, then the scope *Git history*, opens the build store and the three outside stores read-only, with the Cypher
it ran ([this build](docs/images/app/git-history.png), [Relate's repository](docs/images/app/git-history-relate.png)).

**5. Live, with a model (Windows).** From the root of a clone, in PowerShell 7:

```powershell
pwsh demo/live.ps1                                   # your signed-in Claude Code
pwsh demo/live.ps1 -BitdeerModel zai-org/GLM-5.3     # Bitdeer, with BITDEER_API_KEY set in the same window
```

| Route | Provider and model | Where the key goes |
|---|---|---|
| Your own Claude Code | Anthropic, Claude Sonnet: the app starts each session with `--model sonnet` | Sign in to Claude Code first (`claude`, then `/login`). The app starts that command line and holds no key of its own |
| Bitdeer | Bitdeer, model `zai-org/GLM-5.3`, driven through the Claude Code command line | `$env:BITDEER_API_KEY = Read-Host 'Bitdeer API key' -MaskInput` in the window that starts the app ([`.env.example`](.env.example) names the variable) |

The launcher checks what live mode needs, builds the app, makes a new empty Git workspace and starts the app on
it. [`docs/setup-windows.md`](docs/setup-windows.md) has every step from a clean Windows 11 PC, the spending limits
and the commands it runs. Through it, the whole loop ran live on 6 December with four Claude Code sessions, to a
passing check ([log](docs/reviews/2026-12-06-live-take.md)). On 7 December the walkthrough of
[Walk along with me](docs/walkthrough/README.md) ran through it too ([its memory](demo/README.md#the-walkthroughs-memory)). Both times a
script pressed the buttons and typed the owner's words, on the owner's instruction. Paths 1, 2 and 4 use no model, and
path 3 uses your own agent's. Which route ran when is under
[What works today, and what comes next](#what-works-today-and-what-comes-next).

## What it found

### In other people's repositories

Instructions for coding agents now live in Git: `AGENTS.md`, `CLAUDE.md`, `.cursorrules`, Copilot's instruction
file. The instructions change, but code last changed under the old ones stays in the tree. One script reads a
repository's history into a Relate store. Each heading of an instruction file becomes a rule, each change to its
words a revision, and each commit is linked to the words in place when it was made. Below are three public
repositories, read from Git alone. No names or e-mail addresses are stored. An entry is a node or a
relationship. Each count says when files last changed or how often words changed, and nothing about who read
them.

<p align="center">
  <a href="https://getconstellate.dev/explore/?repo=relate"><img src="docs/images/explore/relate.jpg" width="100%" alt="The explorer on relatedb/relate. Above a horizon, the rules of AGENTS.md and CLAUDE.md as rows of stars, one star for each revision. Below it, files in amber: those last changed while the Toolchain rule still said Rust 1.88. Beside the drawing, the finding in words and the count of files."></a>
</p>

| Repository | Held in the store | What the graph shows |
|---|---|---|
| [relatedb/relate](https://getconstellate.dev/explore/?repo=relate) | all 1,163 commits; 22 rules with 67 revisions of their words (15,057 entries) | **1. A path the rules name and the tree no longer has** ([query 22](demo/outside-queries/22-paths-the-tree-no-longer-has.cypher), given no phrase: it checks every path the rules name): two rules of `AGENTS.md` name `relate-core/src/preview.rs`, a file that left the tree on 2 December 2026, and 156 commits were made after that while the rules still named it. We first saw it by reading; the tree now has `preview/mod.rs`.<br>**2. Found by reading, counted by the graph** (query 20): Its `AGENTS.md` lists `lab fs-to-graph` among the CLI's commands; the CLI's command words have no `lab`, and its own spec says `lab` is not a command word. Those words have stood since the first commit, through 1,162 commits. It also says "8 light crates" where the draft smoke job in `ci.yml` names 9 (693 commits). What the tree has is read with git ([every phrase, with the commands](demo/outside/README.md)).<br>**3. A rule that changed** (query 10): When the Toolchain rule went from "MSRV: Rust 1.88" to "MSRV: Rust 1.99, pinned 1.99.1" on 24 November, 537 of the 2,571 Rust files in the tree had last been changed while the old words stood, among 1,452 files of every kind.<br>**4. Rules that change often** (query 01): "Merge bar and review-loop bounds" has had 8 revisions between 6 and 30 November 2026 |
| [block/goose](https://getconstellate.dev/explore/?repo=goose) | commits since 1 September 2025 (18,988 entries) | On 9 October 2026 the Test rule of `AGENTS.md` gained a line that disables the system keyring. The Copilot code-review instructions still list `gnome-keyring` among what CI installs, and `ci.yml` no longer installs it, while four other workflows still do (those facts read with git, outside the graph). 370 commits were made while both texts stood. The same Copilot instructions list `cargo test --jobs 2` where `ci.yml` runs `cargo test --locked`; those words have stood through 3,401 commits |
| [browser-use/browser-use](https://getconstellate.dev/explore/?repo=browser-use) | commits since 1 September 2025 (19,861 entries) | On 4 November 2026 `CLAUDE.md` was rewritten for version 1.0. 21 of the 148 files in the tree were last changed while the old description stood, 3 of them by the rewrite's own commits that day |

**On your own repository.** The importer reads any local clone with `git` only and runs nothing from it. On
6 December it built a store from block/goose's commits since 1 November 2026 (8,906 entries) in 11 seconds:

```powershell
git clone --bare https://github.com/<owner>/<repository> ../mine.git
pwsh tools/buildgraph/Build-OutsideGraph.ps1 -Repository ../mine.git -Name mine -Url https://github.com/<owner>/<repository> -Licence <SPDX id> -Destination ../mine.rl
Get-Content -Raw demo/outside-queries/01-most-rewritten-rules.cypher | relate query -d ../mine.rl --read-only --width 150
```

It needs PowerShell 7; the importer fetches the pinned Relate binary itself, and the last line uses `relate` as set in
[path 2 of Setup and run](#setup-and-run). On 9 December the last two lines, run in PowerShell 7 on Windows on a bare
clone of this repository with `-Since 2026-12-05` added, built its store in 7 seconds and answered. A
history above about 20,000 entries is refused; add `-Since yyyy-MM-dd` to take the recent part. Queries 01 to 07 and
22 in [`demo/outside-queries/`](demo/outside-queries/) run on any such store (03 takes a file as `--param path=...`).
Queries, outputs, scope and limits: [`demo/outside/README.md`](demo/outside/README.md). Licences:
[`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md). Relate ships its own Git extension, `git-to-graph` (commits,
files, people, what changes together); these stores add what it does not hold, the instruction files' words at
each commit.

### In this repository's own build

Coding agents built this repository in three weeks, and its rules changed along the way. An earlier importer
of the same kind reads that history, as of commit `1795fbc`, into
[`demo/constellate-build.rl`](demo/constellate-build.rl): 1,102 commits, 1,326 files, 47 rules with 68 revisions
of their words, 274 review records and 101 tasks. That is 2,953 nodes and 11,787 relationships
([capture](docs/images/explore/constellation.jpg)).

- **Stale work.** On 17 November the first harness changed from GitHub Copilot to Claude Code. 233 files were changed
  only while the brief still said Copilot and never since; 115 of them are code and test files. The largest area is
  the recorder for the Copilot route (VS Code's agent host), 25 files, with 15 more in its tests ([`01`](demo/build-queries/01-work-under-a-replaced-rule.cypher),
  [`01b`](demo/build-queries/01b-work-under-a-replaced-rule-totals.cypher)).
- **Where the effort went.** 584 of the 1,102 commits changed only documentation
  ([`04`](demo/build-queries/04-commits-that-touched-no-code.cypher)).
- **After a lean-delivery rule.** A rule asking for the smallest adequate implementation and less process entered
  the brief on 29 November. Of the 463 commits made while it stood, 58% changed only documentation; of the 639 before it,
  50% ([`05`](demo/build-queries/05-share-under-a-rule.cypher)).

Git records commits, not agent sessions. Each commit is linked to the instruction files in the tree of its first
parent (the stores call that link `MADE_UNDER`), not to anything an agent received. How the stores are built: [`tools/buildgraph/README.md`](tools/buildgraph/README.md).

## Papers

Six preprints on Zenodo describe Constellate's parts in depth.

- [Constellate: Recording Which Approved Rule Each Coding-Agent Session Was Given](https://zenodo.org/records/25028883): the system,
  and one query from a passing check back to the approved words.
- [Starchart: A Visual Notation for What Coding Agents Were Given, What They Made, and Where Each Rule Came From](https://zenodo.org/records/25055271):
  the visual language, checked against notation theory, with a user study planned.
- [Who Was Told What? A Delivery Ledger for Changing Rules in Coding-Agent Work](https://zenodo.org/records/25055470): words issued,
  arrived, in context, followed: four claims kept apart.
- [Delivered Is Not Used: An Epistemic Contract for Observing Coding Agents](https://zenodo.org/records/25055381): seven rules for tools
  that watch agents, such as "unknown is not zero".
- [How Long Do Instructions for Coding Agents Stay Wrong? A Pre-Analysis Plan for Command, Toolchain and Path Drift over Full History](https://zenodo.org/records/25046072):
  a study plan over 400 to 800 repositories.
- [Agents Building the System That Governs Agents: An Experience Report on 1,102 Commits Under Explicit, Changing Instructions](https://zenodo.org/records/25055331):
  three weeks and 1,102 commits under a brief that kept changing.

## Where the data lives

| Path | What | In Git |
|---|---|---|
| `.relate/store/` in the repository you work on | The live ledger, a Relate directory store | No |
| `.mind/` in the repository you work on | Approved rules and their sentences, as a Relate Markdown store. This checkout holds none | Yes, there |
| `demo/constellate-loop.rl` | The single-file Relate store of the recorded run | Yes |
| `demo/queries/` | Seven Cypher files: 01 to 05 for that store, 05 to 07 for the walkthrough's | Yes |
| `demo/constellate-build.rl` | The single-file store of this repository's build, read from Git | Yes |
| `demo/build-queries/` | The Cypher files for the build store | Yes |
| `demo/outside/*.rl` | Three single-file stores: the instruction history of relatedb/relate, block/goose and browser-use | Yes |
| `demo/outside-queries/` | The Cypher files for those stores | Yes |
| `docs/explore/data/` | The explorer's data files, exported from the stores by fixed queries | Yes |
| `demo/walkthrough.rl` | The single-file store of the live walkthrough of 7 December: its memory, who received what | Yes |
| `demo/recordings/first-live-claude/` | 22 selected records of a live Claude Code run, with manifest and source provenance | Yes |
| `.relate/replay/run-*/store/` | A fresh isolated store for each replay run, kept after exit | No |

## What works today, and what comes next

| Area | Works today, verified | Next, or not yet verified |
|---|---|---|
| The loop, live | Three times on Windows, four Claude Code sessions each: 23 of 24 rows before the approved rule, 24 of 24 after. 18 November, Claude Sonnet, no app window: the public recording. 30 November, GLM-5.3, in the app, the owner typing; its evidence is not public. 6 December, signed-in Claude Code, in the app, 119 seconds; a script operated the app on the owner's instruction ([log](docs/reviews/2026-12-06-live-take.md)) | A person at the keyboard on the signed-in Claude Code route |
| Stores and queries | Every committed store and every query on this page, on Relate 1.0.1 and 1.5.0, on Windows. The three loop queries and the keyless replay check on GitHub's Linux and macOS runners on 5 December, and on all three on 7 December, with this page's bash lines on the Windows and macOS runners ([Keyless checks](https://github.com/joslat/Constellate/actions/workflows/keyless-checks.yml)) | On 9 December every step passed on Windows, Linux and macOS ([run 48379432509](https://github.com/joslat/Constellate/actions/runs/48379432509)) |
| The explorer | Headless Chrome; its first-visit checks in WebKit 27.2 and Firefox 159 on Windows ([the check](docs/explore/test/check-other-browsers.mjs)); fits a 390 px screen; both views in Safari on a real Mac, 11 December | A phone |
| The desktop app | Windows x64: the replay, live mode's startup and window, the Memory view's *Git history* scope. Its 1,049 tests pass (9 December). macOS on Apple silicon, 11 December, on a rented Mac mini: the download's replay, and live mode with real Claude Code sessions, from a new workspace through the Overseer to a rule approved and followed, and a chat resumed after a restart ([what ran](docs/reviews/2026-12-11-mac-live-findings.md)) | Live mode on Linux (the window opened there on 9 December); the Intel Mac download on a real Mac; Copilot and Codex as harnesses |
| The Overseer | Rule-based, no model. Plan follow-ups, with no limit on messages: it asks you after three follow-ups that bring no new tick, and after every ten ([query 07](demo/README.md#the-walkthroughs-memory)). The stale-rule check says when a session holds a revision since replaced ([on the public recording](docs/images/app/overseer-guidance.png)); nine headless tests cover its send | Either permission given by a person on film; the stale-rule send in a live run; the model-backed Overseer of the design |
| Tests | 9 December, the whole solution on Windows, each project run alone: 4,384 passed, 0 failed, 28 skipped, the app's 1,049 among them ([each project's line](docs/reviews/2026-12-09-full-test-run.md)). The whole suite passed on GitHub's Linux runner on 5 December ([run](https://github.com/joslat/Constellate/actions/runs/47468992018)). On the rented Mac, 11 December, every project: 0 failed (the app's 1,058 passed, 14 skipped; [record](docs/reviews/2026-12-11-timeline-mark-and-mac-tests.md#tests)) | On 9 December: Windows passed everything that ran (4,098) before the step's time limit; on GitHub's macOS runner the live-workspace tests failed, for a missing `DOTNET_ROOT`, fixed on 11 December ([status](docs/status.md)) |
| Size | Built for a task or a week of work: the app limits its stores to about 20,000 entries, its own choice and not a limit of Relate. The build store has 14,740 | Larger histories: two outside repositories hold only commits since 1 September 2025 for that reason |

The full account, with dates and what each check covered: [`docs/status.md`](docs/status.md).

## Reuse and tools

File-level detail is in [`docs/reuse.md`](docs/reuse.md), and third-party notices in
[`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).

- **Relate capabilities:** the command line, Bolt (`relate serve`), WebAssembly (`@relate/relate-wasm` 1.5.0, loaded
  from a pinned CDN address when a visitor runs Cypher in the explorer), MCP (`relate serve --mcp`), Cypher with
  variable-length and quantified path patterns, a directory store, the Markdown store format, single-file stores
  made with `relate clone`, unique constraints, and a vector index for optional local memory search on the live ledger
  ([`RelateMemoryIndex.cs`](src/Constellate.Memory/RelateMemoryIndex.cs); used only when a local embedding model is set, and in none of the committed stores).
- **Earlier work:** AgentMemory.Neo4j and AgentMemory.Core 2.3.1 supply the memory library. AgentMemory.McpHost was
  exercised unchanged as a hook helper. AgentEval 1.0.0-rc.2 supplies published behavior assertions. Read-only
  reference projects informed patterns; no reference file was copied. The one file copied byte for byte is
  `demo/seed.cypher`, from this repository's own `lab/`.
- **Third-party:** Relate by Neo4j (its product mark labels the store in the app's header), the Neo4j driver for
  .NET, .NET 10, Avalonia and Skia, the MCP SDK for C#, Inter and JetBrains Mono. VS Code's Agent Host protocol
  informs the local recorder; its source is referenced, not bundled. The outside stores hold the text of other
  projects' instruction files under their licences.
- **AI tools:** the design documents and mock-ups were made with Claude. Codex wrote an implementation brief that gave
  the demo its story. The code is written with coding agents, which are also the harnesses under test: GitHub
  Copilot, Claude Code and Codex. In the last week Claude Code planned the work, built it with parallel agents
  and had independent agents check each part.

## Licence

Apache License 2.0. See [`LICENSE`](LICENSE).
