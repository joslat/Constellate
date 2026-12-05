<p align="center">
  <img src="docs/images/logo.png" width="92" alt="Constellate logo: a check, a file, a session, a rule and your words on an arc that reads as a C">
</p>

<h1 align="center">Constellate</h1>

<p align="center">
  <b>Git blame for the instructions you give your coding agents.</b><br>
  Change a rule, and one Cypher query shows which work was done under the old one. The fix traces back to the sentence you typed.
</p>

<p align="center">
  Built on <a href="https://github.com/relatedb/relate">Relate by Neo4j</a> · .NET 10 · Avalonia ·
  an entry for the <a href="https://relate.devpost.com/">Relate by Neo4j hackathon 2026</a>
</p>

<p align="center">
  <a href="https://github.com/joslat/Constellate/actions/workflows/judge-path.yml"><img src="https://github.com/joslat/Constellate/actions/workflows/judge-path.yml/badge.svg" alt="Judge path: store queries and keyless replay on Windows, Linux and macOS"></a>
</p>

<p align="center">
  <img src="docs/images/walkthrough/workspace-recorded.png" width="100%" alt="The Constellate desktop app replaying a recorded run: the failed 23-row check, the passing 24-row check, and the exact approved sentence in the Inspector">
</p>

<p align="center"><sub>
  A real capture of the Windows app replaying the public recording of a live Claude Code run
  (<a href="demo/recordings/first-live-claude/README.md">recording and provenance</a>).
  The mock-ups and the visual language are in <a href="docs/design/screens.md">the design</a>.
</sub></p>

---

## The use case

- A fresh chat does not know the rule you set an hour ago.
- An agent works from an assumption that nobody stated.
- A check fails, and nobody can say which rule the code was written under.

Coding agents have memory. What they lack is a record of **who was told what, and where it came from**.
Constellate keeps that record as a graph in a Relate store: which session received which rule, what it made with
it, which check ran against that file, and which of your sentences the rule came from.

## What it does

| What | How |
|---|---|
| **It records every delivery.** | Each time a session is given a rule, the graph keeps which session, which rule, when and how. |
| **It keeps your words.** | An agent can propose a rule. It becomes a rule only when you approve it in the composer, and your sentence is kept as you typed it. |
| **It finds stale work in one query.** | Change a rule, and you see every session that still holds the old one, with the files it wrote and their checks. |
| **It shows the way back.** | Select a passing check. A line runs to the file, the session, the packet, the rule and your sentence. |

Agents get four tools: `read_decision`, `list_decisions`, `read_evidence` and `propose_revision`. None of them approves.
The mind host is the only writer of the ledger, and no model sits in its write path.

## Four ways to try it

Each one needs less than the one after it, starting with nothing.

1. **Watch.** The real capture is at the top of this page. The video link is added with the submission.
2. **Click.** Open <https://joslat.github.io/Constellate/>, served from [`docs/`](docs) by GitHub Pages. It leads to a
   read-only preview built from the recorded graph and to the
   [Windows walkthrough](https://joslat.github.io/Constellate/walkthrough.html). No install, no login.
3. **Query.** Open the shipped store, [`demo/constellate-loop.rl`](demo/constellate-loop.rl), with the `relate`
   command line. It needs PowerShell 7 to fetch the pinned Relate 1.0.1 binary, and nothing else: no .NET, no app.

   ```powershell
   Set-Alias relate (pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1)
   relate -d demo/constellate-loop.rl --read-only --markdown "MATCH (r:Revision) RETURN r.basis, r.state, r.text"
   Get-Content -Raw demo/queries/01-stale-work.cypher | relate query -d demo/constellate-loop.rl --read-only --markdown
   ```

   ```bash
   alias relate="$(pwsh tools/relate/Get-Relate.ps1 | tail -1)"
   relate query -d demo/constellate-loop.rl --read-only --markdown < demo/queries/01-stale-work.cypher
   ```

   Keep `--read-only`: without it Relate rewrites a `.rl` file when it opens it. The three files in
   [`demo/queries/`](demo/queries) are `01-stale-work.cypher`, `02-path-to-your-words.cypher` and
   `03-full-proof.cypher`. Their outputs are in [`demo/README.md`](demo/README.md).
4. **Run.** Replay the recorded run on your machine, with no API key. The first command prints the proof in the
   terminal; the second opens the desktop app. Live use with Claude Code is under [Setup and run](#setup-and-run).

   ```powershell
   pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
   pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Moment Passing
   ```

Measured on 4 December 2026 on Windows: the keyless recorded replay exits 0 in about half a minute and reports 23 rows
before the approved rule, 24 rows after, and the exact approved sentence. The shipped store has 49 nodes and 33
relationships (counted with `relate`); 22 of the nodes are recorded event-log entries. The file is 57 KB, and the proof
query answers in about 3 ms.

## How it uses Relate

Relate is the only database. It holds the ledger of who was told what, so deliveries, stale work and provenance are
graph paths and not application code. The mind host writes fixed Cypher with parameters; no statement is built from
text that an agent or a model supplied.

**Which storage mode, and why.**

| Store | Mode | Why |
|---|---|---|
| Working store | A directory, held open by `relate serve` and reached over Bolt | One writer, every query in one place; the memory layer shares it |
| Shared mind | Markdown files, one for each node (`.mind/`) | A rule travels with `git clone` and is reviewed in a pull request |
| Snapshot | One `.rl` file made with `relate clone` | A store a judge can open and query without the app |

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

**Who still holds a replaced rule, and what did they make with it?**

```cypher
MATCH (:Decision {key: 'import.checkpoint'})-[:HEAD]->(current:Revision)-[:SUPERSEDES]->(replaced:Revision)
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

**From a passing check back to your words.**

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

One row: 24 rows, `ImportBatch.cs`, the Fixer, its packet, and the sentence as typed. These are the exact texts of
`demo/queries/01-stale-work.cypher` and `02-path-to-your-words.cypher`; both answer in about 3 ms on Relate 1.0.1.
`NOT EXISTS` finds the sessions that never received the current rule. The application walks the whole chain of
replaced revisions; the shipped store has one replacement.

## Where the data lives

| Path | What | In Git |
|---|---|---|
| `demo/constellate-loop.rl` | The single-file Relate store of the recorded loop, for the Query path | Yes |
| `demo/queries/` | The three Cypher files for that store | Yes |
| `demo/recordings/first-live-claude/` | 22 selected records of a live Claude Code run, with manifest and source provenance | Yes |
| `demo/checkpoint-story.events.jsonl` | The authored 21-event story: design data, not a live recording | Yes |
| `.relate/replay/run-*/store/` | A fresh isolated store for each replay run, kept after exit | No |
| `.relate/store/` in a repository | The live ledger and the rebuildable memory index | No |
| `.mind/` in your own repository | Approved rules and your exact words as Markdown. Empty in this checkout | Yes |
| `tools/relate/bin/` | The downloaded, checksum-verified Relate binary | No |

## Setup and run

Install the .NET SDK `10.0.400` feature band with its latest patch and PowerShell 7.4 or later (`pwsh`).

- **Windows x64** needs the host Visual C++ v14 x64 runtime for Relate
  ([download](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist)).
- **Linux x64** needs glibc 2.39 or newer and ICU (`libicu74` on Ubuntu 24.04), plus `libfontconfig1` for the
  desktop. See the [verified host requirements](docs/reviews/2026-12-03-relate-binary-host-requirements.md).

The replay commands under "Four ways to try it" download the pinned Relate 1.0.1 binary, verify its SHA-256 and import
the recorded observations into an isolated store. They print the store path and close the Relate child process.
The authored design story replays with `pwsh -File ./demo/replay.ps1 -Verify -Moment Passing`.

**Live, with Claude Code.** Windows example; use your own absolute paths. The full run needs a signed-in Claude Code
(the run in the walkthrough used a Bitdeer model, with `BITDEER_API_KEY` set in the launching PowerShell process).
The [walkthrough](https://joslat.github.io/Constellate/walkthrough.html#live) shows how to start the roles, approve the rule in the composer and rerun
the check.

```powershell
dotnet build Constellate.slnx -c Release
dotnet run --project src/Constellate.App -c Release --no-build -- --live --dotnet 'C:\Program Files\dotnet\dotnet.exe' --harness claude-code --claude-executable 'C:\path\to\claude.exe' --relate-binary './tools/relate/bin/relate-windows-amd64.exe' --workspace 'C:\path\to\repository'
```

Optional local search over recorded turns adds `--memory-ollama http://127.0.0.1:11434` and needs a local Ollama
service with the `bge-m3:latest` model. It is off unless you opt in.

To run the tests, point them at the pinned Relate binary first:

```powershell
$env:CONSTELLATE_RELATE_BINARY = pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1
dotnet test Constellate.slnx -c Release
```

On Windows, 19 of the 3,918 tests need the symbolic-link privilege and fail without it
([baseline](docs/reviews/2026-12-05-baseline.md)).

## What works and what does not

- **Works.** The loop ran live on Windows with four Claude Code sessions: 23 of 24 rows before the approved rule, 24 of
  24 after, an unchanged control, and a path from the passing check to the exact sentence
  ([run record](docs/reviews/2026-11-30-native-joint-acceptance.md)). The recorded replay runs with no key.
- **Platforms.** Windows x64 is the verified desktop platform. The store queries and the keyless replay pass on
  GitHub's Windows, Linux and macOS runners
  ([Judge path](https://github.com/joslat/Constellate/actions/workflows/judge-path.yml)). The desktop app itself is not
  verified on macOS.
- **Partial.** Copilot and Codex attachment is partial; Claude Code is the harness the live loop was proven on.
- **Present, not the point.** Budgets, hand-over, the overseer and presence exist in the app. The entry does not depend
  on them.
- **Size.** Built for a task or a week of work. It performs well up to about 20,000 entries.

## Reuse and tools

The hackathon rules ask for this to be explicit. File-level detail is in [`docs/reuse.md`](docs/reuse.md).

- **Relate capabilities:** Cypher with quantified path patterns, the Bolt server `relate serve`, a directory store,
  the Markdown store format, a single-file snapshot made with `relate clone`, unique constraints, and vector search for
  source retrieval on the same store.
- **Earlier work:** AgentMemory.Neo4j and AgentMemory.Core 2.3.1 supply the memory library. AgentMemory.McpHost was
  exercised unchanged as a hook helper. AgentEval 1.0.0-rc.2 supplies published behavior assertions. Read-only
  reference projects informed patterns; no reference file was copied. The one file copied byte for byte is
  `demo/seed.cypher`, from this repository's own `lab/`.
- **Third-party:** Relate by Neo4j (including its product mark, used as the store identifier), the Neo4j driver for
  .NET, Avalonia and Skia, the MCP SDK for C#, Inter and JetBrains Mono. VS Code's Agent Host protocol informs the
  local recorder; its source is referenced, not bundled.
- **AI tools:** the design documents and mock-ups were made with Claude. Codex wrote an implementation brief that gave
  the demo its story. The code is written with coding agents, which are also the harnesses under test: GitHub
  Copilot, Claude Code and Codex.

## Licence

Apache License 2.0. See [`LICENSE`](LICENSE).
