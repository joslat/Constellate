<p align="center">
  <img src="docs/images/brand/logo/constellate-mark.svg" width="128" alt="Constellate logo: a white path from a green check through a file, a session and a rule to your words, on an arc that reads as a C">
</p>

<h1 align="center">Constellate</h1>

<p align="center">
  <b>Git blame for the instructions you give your coding agents.</b><br>
  Change a rule, and one Cypher query shows which work was done under the old one. The fix traces back to the sentence you approved.
</p>

<p align="center">
  <img src="docs/images/brand/current/relate-mark.png" width="18" height="18" align="top" alt="Relate mark"> Built on <a href="https://github.com/relatedb/relate">Relate by Neo4j</a> ·
  an entry for the <a href="https://relate.devpost.com/">Relate by Neo4j hackathon 2026</a>
</p>

<p align="center">
  <a href="https://github.com/joslat/Constellate/actions/workflows/judge-path.yml"><img src="https://github.com/joslat/Constellate/actions/workflows/judge-path.yml/badge.svg" alt="Judge path: store queries and keyless replay on Windows, Linux and macOS"></a>
</p>

<p align="center">
  <b><a href="https://joslat.github.io/Constellate/explore/?repo=relate">Open it in your browser</a></b>, on Relate's own repository. Nothing to install, no key.<br>
  Or <a href="#setup-and-run">query a shipped store with one line</a>. The video link is added with the submission.
</p>

<p align="center">
  <img src="docs/images/app/replay.gif" width="100%" alt="Ten seconds of the Constellate desktop app replaying a recorded run. Four sessions appear on a line in time order. The first works from an assumed rule and its check fails with 23 rows. The third proposes a rule. A recorded sentence replaces the rule, and two sessions are marked in amber as having received the replaced one. The fourth session receives the new rule and its check passes with 24 rows. A white line then runs from the passing check through the file, the session and the rule to the recorded sentence.">
</p>

<p align="center"><sub>
  A real screen recording of the desktop app on 5 December 2026, replaying the public recording of a live Claude Code run
  (<a href="demo/recordings/first-live-claude/README.md">recording and provenance</a>). Amber: who received the
  replaced rule. White: the path from the passing check back to the sentence. Stills:
  <a href="docs/images/app/replay-path.png">the path</a>,
  <a href="docs/images/app/replay-first-screen.png">the whole window</a>,
  <a href="docs/images/app/replay-waiting.png">the proposal waiting</a>,
  <a href="docs/images/app/replay-impact.png">the rule changed</a>,
  <a href="docs/images/app/memory-graph.png">the same records as a graph</a> and
  <a href="docs/images/app/timeline.png">in time</a>.
</sub></p>

---

## For judges

| Criterion | Where to look first | Time |
|---|---|---|
| Relate and connected context | [Open the explorer on Relate's own repository](https://joslat.github.io/Constellate/explore/?repo=relate) and click a finding: the Cypher behind it is beside it. Then [How it uses Relate](#how-it-uses-relate) | 2 min |
| Functionality and completeness | The recording above is the real app replaying a real run. [What works and what does not](#what-works-and-what-does-not) says what is verified, and where | 2 min |
| Usefulness | [Use case](#use-case), then [What it found](#what-it-found) in three public repositories and in its own build | 2 min |
| Documentation and reproducibility | [Setup and run](#setup-and-run): the browser, one line, your own agent, the desktop replay. Provider, model and key are there and in [`.env.example`](.env.example) | 1 min |
| Creativity | The product's question asked of other people's repositories, Relate's among them, and of the three weeks in which coding agents built this entry | 1 min |

Every number on this page is read from the shipped stores by
[`tools/submission/Test-Submission.ps1`](tools/submission/Test-Submission.ps1), which fails if the page and the stores
disagree.

## Use case

- A fresh chat does not know the rule you set an hour ago.
- An agent works from an assumption that nobody stated.
- A check fails, and nobody can say which rule the code was written under.

Coding agents have memory. What they lack is a record of **who was told what, and where it came from**.
Constellate keeps that record as a graph in a Relate store:

| What | How |
|---|---|
| **Every delivery is recorded.** | Each time a session is given a rule, the graph keeps which session, which revision of the rule, when and how. |
| **An agent may propose; only you permit.** | A proposal waits with its evidence. It becomes a rule only when you approve it in the composer, and the sentence is kept word for word. Agents have no tool that approves. |
| **Stale work is one query.** | Change a rule, and you see every session that still holds a replaced revision, with the files it wrote and their checks. |
| **Every result has a way back.** | Select a passing check. A path runs to the file, the session, the delivery, the rule and the sentence it came from. |

Agents get four tools: `read_decision`, `list_decisions`, `read_evidence` and `propose_revision`. The mind host is
the only writer of the ledger, with fixed Cypher and parameters; no model sits in its write path.

## What it found

### In other people's repositories

Instructions for coding agents now live in Git: `AGENTS.md`, `CLAUDE.md`, `.cursorrules`, Copilot's instruction
file. They change, and the code written under the old words stays. One script reads any such repository's
history into a Relate store: each heading of an instruction file is a rule, each change of its words is a
revision, and each commit is linked to the words that stood when it was made. Three public repositories, read
from Git alone, with no person stored:

<p align="center">
  <a href="https://joslat.github.io/Constellate/explore/?repo=relate"><img src="docs/images/explore/relate.jpg" width="100%" alt="The explorer on relatedb/relate. Above a horizon, the rules of AGENTS.md and CLAUDE.md as rows of stars, one star for each revision. Below it, files in amber: those last changed while the Toolchain rule still said Rust 1.88. Beside the drawing, the finding in words and the count of files."></a>
</p>

| Repository | Held in the store | What the graph shows |
|---|---|---|
| [relatedb/relate](https://joslat.github.io/Constellate/explore/?repo=relate) | all 1,163 commits; 22 rules with 67 revisions of their words (14,855 entries) | On 24 November 2026 the Toolchain rule of `AGENTS.md` went from "MSRV: Rust 1.88" to "MSRV: Rust 1.99, pinned 1.99.1". 537 of the 2,571 Rust files in the tree were last changed while the old words stood, and not since |
| [block/goose](https://joslat.github.io/Constellate/explore/?repo=goose) | commits since 1 September 2025 (18,912 entries) | On 9 October 2026 the Test rule of `AGENTS.md` gained a line that disables the system keyring. The Copilot code-review instructions still list `gnome-keyring` among what CI installs. 370 commits were made while both texts stood |
| [browser-use/browser-use](https://joslat.github.io/Constellate/explore/?repo=browser-use) | commits since 1 September 2025 (19,706 entries) | On 4 November 2026 `CLAUDE.md` was rewritten for version 1.0. 21 of the 148 files in the tree were last changed under the old description, 3 of them by the rewrite's own commits that day |

What these counts are: a file "last changed while the old words stood" is exactly that. Nothing here says that
anyone read a rule, followed it or broke it, or that any file is wrong. Each finding is one query's output; the
queries, their outputs, the date scope and the limits are in [`demo/outside/README.md`](demo/outside/README.md),
and the licences in [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).

Relate ships its own Git extension, `git-to-graph`: commits, files, people, and what changes together. These
stores are a different cut of the same history. They hold what the instruction files said when each commit was
made, as rules with revisions, and they hold no person.

### In this repository's own build

Coding agents built this repository in three weeks, under rules that changed along the way. A first importer of
the same kind reads that history into [`demo/constellate-build.rl`](demo/constellate-build.rl): 1,102 commits,
1,326 files, 47 rules with 68 revisions of their words, 274 review records and 101 tasks. That is 2,953 nodes and
11,787 relationships ([capture](docs/images/explore/constellation.jpg)).

- **Stale work.** On 17 November the first harness changed from GitHub Copilot to Claude Code. 233 files were changed
  only while the brief still said Copilot and never since; 115 of them are code and test files, and the largest group,
  40, is the Copilot recorder and its tests ([`01`](demo/build-queries/01-work-under-a-replaced-rule.cypher),
  [`01b`](demo/build-queries/01b-work-under-a-replaced-rule-totals.cypher)).
- **Where the effort went.** 584 of the 1,102 commits changed only documentation
  ([`04`](demo/build-queries/04-commits-that-touched-no-code.cypher)). That number changed this entry's plan.
- **A rule in the brief is not a rule followed.** A lean-delivery rule entered the brief on 29 November. Of the 463
  commits made under it, 58% changed only documentation; of the 639 before it, 50%
  ([`05`](demo/build-queries/05-share-under-a-rule.cypher)).

Git records commits, not agent sessions. "Made under" means the rule was in the commit's tree, not that an agent
read it. Who received which rule is what the product's own ledger records, in the recorded loop below. How the
stores are built: [`tools/buildgraph/README.md`](tools/buildgraph/README.md).

## How it uses Relate

Relate is the only database. It holds the ledger of who was told what, so deliveries, stale work and provenance are
graph paths and not application code.

**Mode, and why.**

| Store | Mode | Why this mode |
|---|---|---|
| Working store | A directory, held open by `relate serve` and reached over Bolt with the Neo4j driver | One writer, every query in one place; the memory layer shares it |
| Shared mind | Markdown files, one for each node (`.mind/`) | A rule travels with `git clone` and is reviewed in a pull request |
| Snapshots | Single `.rl` files made with `relate clone` | Stores a judge can open and query without the app: the recorded loop, this build, three outside repositories |
| In the browser | In memory, on Relate's WebAssembly build | The explorer runs Cypher in the page, with no server |

**Which parts of Relate.** The command line (every store on this page is built and queried with it), Bolt
(`relate serve`), WebAssembly (the explorer), Relate's own MCP server (`relate serve --mcp`, for a judge's agent),
the Markdown store format, single-file stores, unique constraints, and vector search for optional local search on
the working store.

**What the graph models.** The core of the ledger, written by the host and never by a model. The full schema is in
[`src/Constellate.Contracts/Ledger.md`](src/Constellate.Contracts/Ledger.md).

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

**Who still holds a replaced rule, and what did they make with it?** The path over `SUPERSEDES` has any length: a
session holding the rule from three revisions ago is found the same way.

```cypher
MATCH (:Decision {key: 'import.checkpoint'})-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(replaced:Revision)
MATCH (holder:Session)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(replaced)
WHERE NOT EXISTS { (holder)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(current) }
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

On the shipped store this returns two rows: the Importer, with `ImportBatch.cs` and its failed 23-row check, and the
Proposer, which received the old rule and wrote nothing.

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

One row: 24 rows, `ImportBatch.cs`, the Fixer, its packet, and the approved sentence, word for word. These are the
exact texts of `demo/queries/01-stale-work.cypher` and `02-path-to-your-words.cypher`; both answer in about 3 ms.
The shipped store has 49 nodes and 33 relationships (counted with `relate`); 22 of the nodes are recorded event-log
entries. The file is 57 KB.

## Setup and run

Five ways in. Each needs more than the one before it, starting with nothing.

**1. In your browser.** Open [the explorer](https://joslat.github.io/Constellate/explore/?repo=relate), served from
[`docs/`](docs) by GitHub Pages. Choose a repository, click a finding, and read the Cypher behind what you see.
The recorded loop is the second view. A box at the foot runs Cypher in the page on Relate's WebAssembly build,
on the recorded loop and on this repository's build. No install, no login, no key.

**2. One line, if Relate is installed** (from [its releases](https://github.com/relatedb/relate/releases)), in
bash, zsh or PowerShell 7, from a clone of this repository:

```bash
relate query -d demo/constellate-loop.rl --read-only --markdown < demo/queries/01-stale-work.cypher
relate query -d demo/outside/relate.rl --read-only --markdown < demo/outside-queries/01-most-rewritten-rules.cypher
```

The first asks the recorded loop who still holds the replaced rule. The second walks Relate's own repository:
which of its agent rules were rewritten most often, a variable-length path over `SUPERSEDES`. Both were run on
Relate 1.0.1 and on 1.5.0. Without Relate installed, PowerShell 7 fetches the pinned 1.0.1 binary and checks its
SHA-256; nothing else is needed:

```powershell
Set-Alias relate (pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1)
Get-Content -Raw demo/queries/01-stale-work.cypher | relate query -d demo/constellate-loop.rl --read-only --markdown
```

```bash
alias relate="$(pwsh tools/relate/Get-Relate.ps1 | tail -1)"    # Linux and macOS
relate query -d demo/constellate-loop.rl --read-only --markdown < demo/queries/01-stale-work.cypher
```

Keep `--read-only`: Relate 1.0.1 rewrites a `.rl` file when it opens it without the flag (1.5.0 did not, when we
tried). Add `--max-rows 0` for more than 100 rows. All queries, with their outputs:
[`demo/README.md`](demo/README.md) (the loop and the build) and [`demo/outside/README.md`](demo/outside/README.md).

**3. With your own agent.** [`demo/agent/`](demo/agent) connects any MCP-capable agent to a store through Relate's
own read-only MCP server, with no code of ours in between. A real transcript is there.

**4. The desktop app, replaying the recorded run. No key.** Needs the .NET SDK `10.0.400` feature band and
PowerShell 7.4 or later. Windows x64 also needs the
[Visual C++ v14 x64 runtime](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist); Linux x64
needs glibc 2.39 or newer, ICU and `libfontconfig1`
([verified host requirements](docs/reviews/2026-12-03-relate-binary-host-requirements.md)).

```powershell
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Moment Passing
```

The first command verifies the recording and prints its report as JSON, followed in a terminal by a short summary;
the second opens the app on the graph. Both download the pinned Relate binary, check its SHA-256 and import the
recorded observations into an isolated store. Measured on Windows on 4 December 2026: the verification exits 0 in
about half a minute and reports 23 rows before the approved rule, 24 rows after, and the exact approved sentence.

**5. Live, with a model.** Windows example; use your own absolute paths. The
[walkthrough](https://joslat.github.io/Constellate/walkthrough.html#live) shows how to start the roles, approve the
rule in the composer and rerun the check.

```powershell
dotnet build Constellate.slnx -c Release
dotnet run --project src/Constellate.App -c Release --no-build -- --live --dotnet 'C:\Program Files\dotnet\dotnet.exe' --harness claude-code --claude-executable 'C:\path\to\claude.exe' --relate-binary './tools/relate/bin/relate-windows-amd64.exe' --workspace 'C:\path\to\repository'
```

Only this path uses a model:

| Route | Provider and model | Where the key goes |
|---|---|---|
| The verified run | Bitdeer, model `zai-org/GLM-5.3`, driven through the Claude Code CLI | Set `BITDEER_API_KEY` in the PowerShell window that starts the app, and add `--claude-bitdeer-model zai-org/GLM-5.3` to the command above |
| Your own Claude Code | Anthropic, the model your Claude Code is set to | Sign in to Claude Code first (`claude`, then `/login`). The app starts that CLI and holds no key of its own |

[`.env.example`](.env.example) names the same variables. The whole loop is verified on the Bitdeer route
([run record](docs/reviews/2026-11-30-native-joint-acceptance.md)); it is not re-verified end to end on the
signed-in route. Optional local search over recorded turns adds `--memory-ollama http://127.0.0.1:11434` and
needs a local Ollama service with the `bge-m3:latest` model.

**Tests.** Point them at the pinned Relate binary first. On Windows, 19 of the 3,918 tests need the symbolic-link
privilege and fail without it ([baseline](docs/reviews/2026-12-05-baseline.md)).

```powershell
$env:CONSTELLATE_RELATE_BINARY = pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1
dotnet test Constellate.slnx -c Release
```

## Where the data lives

| Path | What | In Git |
|---|---|---|
| `demo/constellate-loop.rl` | The single-file Relate store of the recorded loop | Yes |
| `demo/queries/` | The three Cypher files for that store | Yes |
| `demo/constellate-build.rl` | The single-file store of this repository's build, read from Git | Yes |
| `demo/build-queries/` | The Cypher files for the build store | Yes |
| `demo/outside/*.rl` | Three single-file stores: the instruction history of relatedb/relate, block/goose and browser-use | Yes |
| `demo/outside-queries/` | The Cypher files for those stores | Yes |
| `docs/explore/data/` | The explorer's data files, exported from the stores by fixed queries | Yes |
| `demo/recordings/first-live-claude/` | 22 selected records of a live Claude Code run, with manifest and source provenance | Yes |
| `demo/checkpoint-story.events.jsonl` | The authored 21-event story: design data, not a live recording | Yes |
| `.relate/replay/run-*/store/` | A fresh isolated store for each replay run, kept after exit | No |
| `.relate/store/` in a repository | The live ledger and the rebuildable memory index | No |
| `.mind/` in your own repository | Approved rules and your exact words as Markdown. Empty in this checkout | Yes |
| `tools/relate/bin/` | The downloaded, checksum-verified Relate binary | No |

## What works and what does not

- **Works.** The loop has run live on Windows twice, each time with four Claude Code sessions: 23 of 24 rows before the
  approved rule, 24 of 24 after, an unchanged control, and a path from the passing check to the exact sentence.
  - **18 November, Claude Sonnet.** An agent proposed the sentence and the owner approved it as written. This run is
    the public recording, the shipped store and the keyless replay
    ([recording and provenance](demo/recordings/first-live-claude/README.md)).
  - **30 November, GLM-5.3 through Bitdeer.** The owner typed the sentence in the composer. Its transcripts are not
    public ([run record](docs/reviews/2026-11-30-native-joint-acceptance.md)).
- **Platforms.** Windows x64 is the verified desktop platform. The store queries and the keyless replay check pass on
  GitHub's Windows, Linux and macOS runners
  ([Judge path](https://github.com/joslat/Constellate/actions/workflows/judge-path.yml)). The desktop app itself is not
  verified on macOS. The explorer is checked in headless Chrome; Firefox and Safari were not tried.
- **Relate versions.** The app and its tests pin 1.0.1. Every shipped store was also opened and queried on 1.5.0.
- **Outside repositories.** Three, read from Git at one pinned commit each; two of them hold only commits since
  1 September 2025, because the whole history would pass the size limit. Only five well-known instruction paths
  are read, not nested instruction files. The box that runs Cypher in the page does not cover these three stores.
- **Partial.** Copilot and Codex attachment is partial; Claude Code is the harness the live loop was proven on.
- **Present, not the point.** Budgets, hand-over, the overseer and presence exist in the app. The entry does not depend
  on them.
- **Size.** Built for a task or a week of work. It performs well up to about 20,000 entries. The build store has
  14,740 and the importers refuse to go above the limit.

## Reuse and tools

The hackathon rules ask for this to be explicit. File-level detail is in [`docs/reuse.md`](docs/reuse.md), and
third-party notices in [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).

- **Relate capabilities:** the command line, Bolt (`relate serve`), WebAssembly (`@relate/relate-wasm` 1.5.0, loaded
  from a pinned CDN address when a visitor runs Cypher in the explorer), MCP (`relate serve --mcp`), Cypher with
  variable-length and quantified path patterns, a directory store, the Markdown store format, single-file stores
  made with `relate clone`, unique constraints, and vector search on the working store.
- **Earlier work:** AgentMemory.Neo4j and AgentMemory.Core 2.3.1 supply the memory library. AgentMemory.McpHost was
  exercised unchanged as a hook helper. AgentEval 1.0.0-rc.2 supplies published behavior assertions. Read-only
  reference projects informed patterns; no reference file was copied. The one file copied byte for byte is
  `demo/seed.cypher`, from this repository's own `lab/`.
- **Third-party:** Relate by Neo4j (including its product mark, used as the store identifier), the Neo4j driver for
  .NET, .NET 10, Avalonia and Skia, the MCP SDK for C#, Inter and JetBrains Mono. VS Code's Agent Host protocol
  informs the local recorder; its source is referenced, not bundled. The outside stores hold the text of other
  projects' instruction files under their licences.
- **AI tools:** the design documents and mock-ups were made with Claude. Codex wrote an implementation brief that gave
  the demo its story. The code is written with coding agents, which are also the harnesses under test: GitHub
  Copilot, Claude Code and Codex. In the last week Claude Code planned the work, built it with parallel agents
  and had independent agents check each part.

## Licence

Apache License 2.0. See [`LICENSE`](LICENSE).
