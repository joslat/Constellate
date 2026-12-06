<p align="center">
  <img src="docs/images/brand/logo/constellate-mark.svg" width="128" alt="Constellate logo: a white path from a green check through a file, a session and a rule to your words, on an arc that reads as a C">
</p>

<h1 align="center">Constellate</h1>

<p align="center">
  <b>Git blame for the instructions you give your coding agents.</b><br>
  Change a rule, and one Cypher query shows which sessions received only the old one, and what they made. A passing check traces back to the sentence you approved.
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
  <a href="https://joslat.github.io/Constellate/explore/#loop">Watch the recorded run replay in your browser</a>,
  or get a <a href="#first-result-in-30-seconds">first result with one line</a>. The video link is added with the submission.
</p>

Two views of one idea. The **desktop app** keeps a ledger while agents work: which session was given which rule,
and what it made (the recording below). The **browser explorer** asks the same question of plain Git
history, where no ledger exists: what did the instruction files say when each commit was made? It also replays
the app's recorded run, step by step, from the times the ledger holds.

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
| Relate and connected context | [First result in 30 seconds](#first-result-in-30-seconds), then [How it uses Relate](#how-it-uses-relate): the storage modes, the graph model and the two path queries | 2 min |
| Functionality and completeness | The recording above is the real app replaying a real run; [the same run replays in your browser](https://joslat.github.io/Constellate/explore/#loop). [What works and what does not](#what-works-and-what-does-not) says what is verified, and where | 2 min |
| Usefulness | [Use case](#use-case), then [What it found](#what-it-found) in three public repositories and in its own build | 2 min |
| Documentation and reproducibility | [Setup and run](#setup-and-run): the browser, one line, your own agent, the desktop replay. Provider, model and key are there and in [`.env.example`](.env.example) | 1 min |
| Creativity | The product's question, asked of [Relate's own repository](https://joslat.github.io/Constellate/explore/?repo=relate) and of [the three weeks in which coding agents built this entry](https://joslat.github.io/Constellate/explore/) | 1 min |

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
relate query -d demo/constellate-loop.rl --read-only --width 100 < demo/queries/01-stale-work.cypher
```

```text
+------------+-----------------------------+------------------+-------------+--------+-------------+
| session    | replacedRule                | produced         | checkPassed | rows   | missingRows |
+------------+-----------------------------+------------------+-------------+--------+-------------+
| "Importer" | "Before saving each row,    | "ImportBatch.cs" | false       | 23     | [17]        |
|            | durably advance the         |                  |             |        |             |
|            | checkpoint cursor to that   |                  |             |        |             |
|            | row's ID in a separate      |                  |             |        |             |
|            | commit. Resume by skipping  |                  |             |        |             |
|            | every input row whose ID is |                  |             |        |             |
|            | less than or equal to the   |                  |             |        |             |
|            | saved cursor."              |                  |             |        |             |
| "Proposer" | "Before saving each row,    | <null>           | <null>      | <null> | <null>      |
|            | durably advance the         |                  |             |        |             |
|            | checkpoint cursor to that   |                  |             |        |             |
|            | row's ID in a separate      |                  |             |        |             |
|            | commit. Resume by skipping  |                  |             |        |             |
|            | every input row whose ID is |                  |             |        |             |
|            | less than or equal to the   |                  |             |        |             |
|            | saved cursor."              |                  |             |        |             |
+------------+-----------------------------+------------------+-------------+--------+-------------+
```

The Importer received the replaced rule and its file lost row 17. The Proposer received it and wrote nothing.
`--width` wraps the long cell; `--markdown` prints the same two rows for a pipe. In PowerShell 7, pipe the file in:
`Get-Content -Raw demo/queries/01-stale-work.cypher | relate query -d demo/constellate-loop.rl --read-only --markdown`.
No Relate on this machine: [Setup and run](#setup-and-run) fetches a pinned binary, or use the browser link above.
## Use case

For a developer who runs several coding-agent sessions (Claude Code, Copilot, Codex) on one repository.

- A fresh chat does not know the rule you set an hour ago.
- An agent works from an assumption that nobody stated.
- A check fails, and nobody can say which instruction is behind the code.

Coding agents have memory. What they lack is a record of **who was told what, and where it came from**.
Constellate keeps that record, the ledger, as a graph in a Relate store:

| What | How |
|---|---|
| **Every delivery is recorded.** | Each time a session is given a rule, the graph keeps which session, which revision of the rule, when and how. |
| **An agent may propose; only you permit.** | A proposed revision waits with its evidence. It becomes the rule's approved words only when you approve it in the app's input box, and the sentence is kept word for word. Agents have no tool that approves. |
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
(Session {id, role})-[:RECEIVED {basis, at}]->(Packet)               the delivery
(Session)-[:RUN_ON]->(Harness)
(Session)-[:WORKS_ON]->(Task)
(Session)-[:PRODUCED]->(Artifact {id, path, digest})
(Check {id, passed, rowCount, missing})-[:CHECKED_AGAINST]->(Artifact)
```

**Who still holds a replaced rule, and what did they make?** A session "holds" a replaced rule when it received
that revision and no newer one; nothing more is claimed. The path over `SUPERSEDES` has any length: a session
that received the rule three revisions ago is found the same way.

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
The shipped store has 49 nodes and 33 relationships (counted with `relate`); 22 of the nodes are recorded event-log
entries. The file is 57 KB. It is small on purpose: one task, four sessions. The larger graphs are under
[What it found](#what-it-found).

## Setup and run

Five ways in. Each needs more than the one before it, starting with nothing.

**1. In your browser.** Open [the explorer](https://joslat.github.io/Constellate/explore/?repo=relate), served from
[`docs/`](docs) by GitHub Pages. Choose a repository, click a finding, and read the Cypher behind what you see.
The second view, [the recorded loop](https://joslat.github.io/Constellate/explore/#loop), replays the app's
recorded run: press Play, or one of the three steps, and each mark appears at the time the store recorded for it,
with the Cypher that asks the store what it held by then. A box at the foot runs Cypher in the page on Relate's WebAssembly build, on
an in-memory copy of the store you are looking at; for Relate's repository that copy equals the committed store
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
alias relate="$(pwsh tools/relate/Get-Relate.ps1 | tail -1)"                              # bash, zsh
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
Relate binary and import the recorded observations into an isolated store. On Windows the verification exits 0
and reports 23 rows before the approved rule, 24 rows after, and the exact approved sentence. The first command
also passed on GitHub's Linux and macOS runners; **the app's window is verified on Windows only.** In the app,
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
it. [`docs/setup-windows.md`](docs/setup-windows.md) has every step from a clean Windows 11 PC to a passing check,
the spending limits and the commands the launcher runs. On 6 December 2026 the launcher's checks, its dry run and
its startup check (`-VerifyStartup`: the store and the mind host start, no model runs) passed, and the app's window
opened in live mode through it. No session was started through it. Paths 1, 2 and 4 use no model, and path 3 uses
your own agent's. Which route ran when is under [What works and what does not](#what-works-and-what-does-not).
## What it found

### In other people's repositories

Instructions for coding agents now live in Git: `AGENTS.md`, `CLAUDE.md`, `.cursorrules`, Copilot's instruction
file. They change, and code last changed while the old words stood stays in the tree. One script reads any such repository's
history into a Relate store: each heading of an instruction file is a rule, each change of its words is a
revision, and each commit is linked to the words that stood when it was made. Below are three public
repositories, read from Git alone, with no author names or e-mail addresses stored. An entry is a node or a
relationship. Each count says when files last changed or how often words changed, and nothing about who read
them.

<p align="center">
  <a href="https://joslat.github.io/Constellate/explore/?repo=relate"><img src="docs/images/explore/relate.jpg" width="100%" alt="The explorer on relatedb/relate. Above a horizon, the rules of AGENTS.md and CLAUDE.md as rows of stars, one star for each revision. Below it, files in amber: those last changed while the Toolchain rule still said Rust 1.88. Beside the drawing, the finding in words and the count of files."></a>
</p>

| Repository | Held in the store | What the graph shows |
|---|---|---|
| [relatedb/relate](https://joslat.github.io/Constellate/explore/?repo=relate) | all 1,163 commits; 22 rules with 67 revisions of their words (14,855 entries) | Its `AGENTS.md` lists `lab fs-to-graph` among the CLI's commands; the CLI's command words have no `lab`, and its own spec says `lab` is not a command word. Those words have stood since the first commit, through 1,162 commits. It also says "8 light crates" where the draft smoke job in `ci.yml` names 9 (693 commits). A query counts how long each phrase stood; what the tree has is read with git ([every phrase, with the commands](demo/outside/README.md)). Its agent rules also change often: "Merge bar and review-loop bounds" has had 8 revisions between 6 and 30 November 2026. When the Toolchain rule went from "MSRV: Rust 1.88" to "MSRV: Rust 1.99, pinned 1.99.1" on 24 November, 537 of the 2,571 Rust files in the tree had last been changed while the old words stood, among 1,452 files of every kind |
| [block/goose](https://joslat.github.io/Constellate/explore/?repo=goose) | commits since 1 September 2025 (18,912 entries) | On 9 October 2026 the Test rule of `AGENTS.md` gained a line that disables the system keyring. The Copilot code-review instructions still list `gnome-keyring` among what CI installs, and `ci.yml` no longer installs it, while four other workflows still do (those facts read with git, outside the graph). 370 commits were made while both texts stood. The same Copilot instructions list `cargo test --jobs 2` where `ci.yml` runs `cargo test --locked`; those words have stood through 3,401 commits |
| [browser-use/browser-use](https://joslat.github.io/Constellate/explore/?repo=browser-use) | commits since 1 September 2025 (19,706 entries) | On 4 November 2026 `CLAUDE.md` was rewritten for version 1.0. 21 of the 148 files in the tree were last changed while the old description stood, 3 of them by the rewrite's own commits that day |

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
  only while the brief still said Copilot and never since; 115 of them are code and test files, and the largest group,
  40, is the Copilot recorder and its tests ([`01`](demo/build-queries/01-work-under-a-replaced-rule.cypher),
  [`01b`](demo/build-queries/01b-work-under-a-replaced-rule-totals.cypher)).
- **Where the effort went.** 584 of the 1,102 commits changed only documentation
  ([`04`](demo/build-queries/04-commits-that-touched-no-code.cypher)).
- **After a lean-delivery rule.** A rule asking for the smallest adequate implementation and less process entered
  the brief on 29 November. Of the 463 commits made while it stood, 58% changed only documentation; of the 639 before it,
  50% ([`05`](demo/build-queries/05-share-under-a-rule.cypher)).

Git records commits, not agent sessions. Each commit is linked to the instruction files in the tree of its first
parent (the stores call that link `MADE_UNDER`), not to anything an agent received. How the stores are built: [`tools/buildgraph/README.md`](tools/buildgraph/README.md).

## Where the data lives

| Path | What | In Git |
|---|---|---|
| `.relate/store/` in the repository you work on | The live ledger, a Relate directory store | No |
| `.mind/` in the repository you work on | Approved rules and their sentences, as a Relate Markdown store. This checkout holds none | Yes, there |
| `demo/constellate-loop.rl` | The single-file Relate store of the recorded run | Yes |
| `demo/queries/` | The three Cypher files for that store | Yes |
| `demo/constellate-build.rl` | The single-file store of this repository's build, read from Git | Yes |
| `demo/build-queries/` | The Cypher files for the build store | Yes |
| `demo/outside/*.rl` | Three single-file stores: the instruction history of relatedb/relate, block/goose and browser-use | Yes |
| `demo/outside-queries/` | The Cypher files for those stores | Yes |
| `docs/explore/data/` | The explorer's data files, exported from the stores by fixed queries | Yes |
| `demo/recordings/first-live-claude/` | 22 selected records of a live Claude Code run, with manifest and source provenance | Yes |
| `.relate/replay/run-*/store/` | A fresh isolated store for each replay run, kept after exit | No |

## What works and what does not

- **Works.** The loop has run live on Windows twice, each time with four Claude Code sessions: 23 of 24 rows before the
  approved rule, 24 of 24 after, an unchanged control, and a path from the passing check to the exact sentence.
  - **18 November, Claude Sonnet, without the app's window.** An agent proposed the sentence and the owner approved
    it as written. This run is the public recording, the shipped store and the keyless replay
    ([recording and provenance](demo/recordings/first-live-claude/README.md)).
  - **30 November, GLM-5.3 through Bitdeer, in the app.** The owner typed the sentence in the app. Its evidence is
    not public.
  - The app has not been rerun end to end with a signed-in Claude Code.
- **The Overseer, as far as it goes.** It uses no model. In the Inspector it reads the ledger and says when the
  selected session was delivered a revision that an approved one has since replaced
  ([seen on the public recording](docs/images/app/overseer-guidance.png) on 6 December; two headless tests cover it).
  Live, it can send one fixed lookup of that exact revision to a rule-review session, once, with your permission;
  four tests against a real Relate process cover what the store admits, and it ran once on 3 December with consent
  given by a test fixture, not by a person. Nine headless tests cover its dialog, the one-time send, Revoke and what
  is shown afterwards, with a controlled stand-in for Claude Code and no model; one shows that a session cannot give
  itself the permission (the host answers 403). No person has yet given it in a live run. The model-backed overseer
  of the design is not built.
- **Git history in the app.** The Memory view's *Git history* scope reads the four Git-derived stores with fixed,
  read-only Cypher and never writes them. Two independent agents checked it; it was opened in the real app on
  6 December. Dense stores are small in the graph area: 64 of 78 file counts for Relate's Toolchain rule do not fit
  at once, and the screen says so.
- **Platforms.** Windows x64 is the verified desktop platform; the app's window is not verified on macOS or Linux.
  The store queries and the keyless replay check passed on GitHub's Windows, Linux and macOS runners on
  5 December 2026, before the outside stores and the browser replay were added
  ([Judge path](https://github.com/joslat/Constellate/actions/workflows/judge-path.yml)). The
  explorer is checked in headless Chrome. On 6 December its first-visit checks also passed in WebKit 27.2, the engine
  of Safari, and in Firefox 159, both on Windows ([the check](docs/explore/test/check-other-browsers.mjs)). At 390 px wide in headless Chrome the pages fit without sideways scrolling. A real
  Mac and a phone were not tried.
- **Relate versions.** The app and its tests pin 1.0.1. Every shipped store was also opened and queried on 1.5.0.
- **Outside repositories.** Three, read from Git at one pinned commit each; two of them hold only commits since
  1 September 2025, because the whole history would pass this app's size limit. Those two do not run in the
  page's Cypher box, because an exact copy cannot be filled from their data; Relate's repository does. Only five
  well-known instruction paths are read, not nested instruction files.
- **Other harnesses.** The live loop was proven on Claude Code only. Support for Copilot and Codex is incomplete
  and was used for no result on this page.
- **Tests.** 3,918 tests on 5 December; a full run takes about 50 minutes on Windows. That day's full run, made
  without the pinned binary set, had 135 failures; with it set, the hooks project went to 19, all in the group that
  exercises symbolic links, and the full solution was not run again
  ([baseline](docs/reviews/2026-12-05-baseline.md)). The desktop app's own tests, 781 on 6 December, all passed in the last full run; one earlier run that night had
  one failure, a temporary-folder cleanup race that passed when rerun. Point them at the pinned binary
  first: `$env:CONSTELLATE_RELATE_BINARY = pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1`, then
  `dotnet test Constellate.slnx -c Release`. The full-suite workflow (`CI`) runs on GitHub's Linux machine for
  every push and passes there. On GitHub's Windows and macOS machines part of the suite fails, for reasons not
  yet found, so those two run only when the workflow is started by hand. `Judge path` is the workflow that checks
  what this page promises, on all three systems.
- **Size.** Built for a task or a week of work. The app limits its own stores to about 20,000 entries; that is this
  app's choice, not a limit of Relate. The build store has 14,740 and the importers refuse to go above the limit.

## Reuse and tools

File-level detail is in [`docs/reuse.md`](docs/reuse.md), and third-party notices in
[`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).

- **Relate capabilities:** the command line, Bolt (`relate serve`), WebAssembly (`@relate/relate-wasm` 1.5.0, loaded
  from a pinned CDN address when a visitor runs Cypher in the explorer), MCP (`relate serve --mcp`), Cypher with
  variable-length and quantified path patterns, a directory store, the Markdown store format, single-file stores
  made with `relate clone`, unique constraints, and vector search for optional local search on the live ledger.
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
