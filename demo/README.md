# The stores you can query

This page is about the two Constellate ledgers in this folder, kept as single-file Relate stores, and the saved queries
in [`queries/`](queries/) that read them. With only the `relate` binary you can open either one, read-only, and get
the rows shown below.

| Store | What it is | Size |
|---|---|---|
| [`constellate-loop.rl`](constellate-loop.rl) | The recorded loop of 18 November: four Claude Code sessions, a rule replaced, 23 rows before the approved sentence and 24 after | 57,344 bytes; 49 nodes, 66 relationships |
| [`walkthrough.rl`](walkthrough.rl) | The live walkthrough of 7 December: three sessions build "What can I cook?" | 220 KB; 352 nodes, 187 relationships |

The other stores here are derived from Git and are not ledgers: `constellate-build.rl`, this repository's build
history ([`tools/buildgraph/README.md`](../tools/buildgraph/README.md)), and three outside repositories' instruction
history ([`outside/README.md`](outside/README.md)). The folder also holds the launchers `live.ps1` and `replay.ps1`,
the recordings, and the kit for your own agent in [`agent/`](agent/).

## Before you start

Relate 1.0.1 is pinned in `tools/relate/releases.json`, with the download address and SHA-256 for each system.
From the repository root, `pwsh tools/relate/Get-Relate.ps1` downloads the right one into `tools/relate/bin/`,
checks the SHA-256 and prints its path. The upstream project is the one named in `releases.json`:
<https://github.com/relatedb/relate/releases/tag/v1.0.1>.

Below, `relate` means that binary. The file is named for its system (for example `relate-windows-amd64.exe`), so give
the shell a name for it first:

```powershell
Set-Alias relate (pwsh tools/relate/Get-Relate.ps1 | Select-Object -Last 1)
```

```bash
RELATE="$(pwsh tools/relate/Get-Relate.ps1 | tail -1 | tr -d '\r')"; relate() { "$RELATE" "$@"; }   # bash, zsh, Git Bash
```

Always pass `--read-only`. Without it, Relate writes to a `.rl` file when it opens it: plain queries changed the
file's SHA-256 every time we ran them. With `--read-only` the SHA-256 stayed the same after every query we ran.

Pass `--markdown` (or `--json`) too. When the output is piped, `relate` otherwise prints a compact format for
agents, not a table.

On Windows, Relate 1.0.1 sometimes did not return to the prompt after printing a correct result. The output is
complete; press Ctrl+C.

## The recorded loop

`demo/constellate-loop.rl` is the ledger of the recorded loop. `tools/snapshot/New-LoopSnapshot.ps1` makes it from the
public recording, `demo/recordings/first-live-claude/manifest.json`: it replays the recording, clones the replay store
to a `.rl` file, runs `demo/checkpoint-proof.cypher` on the clone, and refuses to write the file unless the proof row
is exactly right (23 rows before with row 17 missing, 24 after, approved by `you`, your exact sentence).

### What is in it

49 nodes and 66 relationships (counted with `relate`). 22 of the nodes are `SceneEvent`, the recorded event log. Each
label below carries its node count, and each relationship its count:

```mermaid
flowchart LR
  Workspace["Workspace · 1"] -->|"HAS_DECISION · 2"| Decision["Decision · 2"]
  Workspace -->|"HAS_TASK · 1"| Task["Task · 1"]
  Session["Session · 4"] -->|"WORKS_ON · 4"| Task
  Session -->|"RUN_ON · 4"| Harness["Harness · 1"]
  Decision -->|"HEAD · 2"| Revision["Revision · 3"]
  Revision -->|"SUPERSEDES · 1"| Revision
  Session -->|"RECEIVED · 4"| Packet["Packet · 4"]
  Packet -->|"INCLUDES · 4"| Revision
  Session -->|"PRODUCED · 3"| Artifact["Artifact · 3"]
  Artifact -->|"SUPERSEDES · 1"| Artifact
  Check["Check · 2"] -->|"CHECKED_AGAINST · 2"| Artifact
  Revision -->|"DERIVED_FROM · 1"| Interaction["Interaction · 1"]
  Revision -->|"PROPOSED_BY · 3"| Session
  Revision -->|"SUPPORTED_BY · 1"| Check
  Decision -->|"HAS_PROPOSAL · 3"| LedgerProposal["LedgerProposal · 3"]
  LedgerProposal -->|"PROPOSES · 3"| Revision
  LedgerProposal -->|"MADE_BY · 3"| Session
  LedgerApproval["LedgerApproval · 1"] -->|"APPROVES · 1"| Revision
  LedgerApproval -->|"ANSWERS · 1"| LedgerProposal
  SceneEvent["SceneEvent · 22<br/>the event log"] -.->|"RECORDS · 22"| Recorded(["the node each entry recorded"])
  Schema["ConstellateSchema · 1<br/>no relationship"]
```

One node has no relationship: `ConstellateSchema`, the version marker of the store. Each of the 22 log entries is
linked by `RECORDS` to the one node it recorded: a session (8), a packet (4), a file version (3), a proposal (3),
a check (2), the approval (1), the owner's sentence (1). Each `LedgerProposal` is linked to its rule
(`HAS_PROPOSAL`), to the revision it proposed (`PROPOSES`) and to the session that made it (`MADE_BY`). The
`LedgerApproval` is linked to the revision it approved (`APPROVES`) and to the proposal it answered (`ANSWERS`).
These links were added on 6 December 2026; the schema is in
[`src/Constellate.Contracts/Ledger.md`](../src/Constellate.Contracts/Ledger.md).

The file is 57,344 bytes. It is small on purpose: Constellate performs well up to about 20,000 entries and is
meant for short and medium tasks. The store holds no file path of this machine, no e-mail address and no
machine name.

### Five queries

Run these from the repository root. Each file starts with a comment that says what it answers.

| File | Question | Rows |
| --- | --- | --- |
| `demo/queries/01-stale-work.cypher` | Who still holds a replaced rule for `import.checkpoint`, what did they make, how did its checks go? | 2 |
| `demo/queries/02-path-to-your-words.cypher` | From the passing check to the artifact, the session, the packet, the revision and your words | 1 |
| `demo/queries/03-full-proof.cypher` | The whole proof in one row (same query as `demo/checkpoint-proof.cypher`) | 1 |
| `demo/queries/04-what-the-event-log-recorded.cypher` | From a log entry to the node it recorded, the revision that node names, and the rule | 8 |
| `demo/queries/05-what-each-session-received-by-rung.cypher` | What each session received, and from which rung: workspace, its task, or your personal memory. On this store every row is a workspace rule; on a live workspace's working store all three rungs show | 4 |

PowerShell 7.4 or later (stdin form, then argument form):

```powershell
Get-Content -Raw demo/queries/01-stale-work.cypher | relate query -d demo/constellate-loop.rl --read-only --markdown
relate -d demo/constellate-loop.rl --read-only --markdown (Get-Content -Raw demo/queries/02-path-to-your-words.cypher)
```

bash (stdin form, then argument form):

```bash
relate query -d demo/constellate-loop.rl --read-only --markdown < demo/queries/01-stale-work.cypher
relate -d demo/constellate-loop.rl --read-only --markdown "$(cat demo/queries/02-path-to-your-words.cypher)"
```

Replace the file name to run the other queries. What ran:

- The PowerShell forms, on Windows: they returned the rows below with exit code 0.
- The bash stdin form of query 01, in Git Bash on Windows, on 9 December.
- The three loop queries with `--json` in PowerShell, on GitHub's Windows, Linux and macOS runners, on 5 December
  (the Keyless checks workflow).
- The root README's bash lines, the same stdin form, on GitHub on 7 December: they passed on Windows and macOS;
  on Linux they printed their rows, then stopped on "Broken pipe (os error 32)".

No run of the bash argument form on Linux or macOS is recorded.

#### 01-stale-work

The Importer received revision 1, which was replaced, and wrote a file. That file failed the check. The Proposer holds the same
old rule and made no file.

```text
| session    | replacedRule                                                                                                                                                                                  | produced         | checkPassed | rows   | missingRows |
|------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|------------------|-------------|--------|-------------|
| "Importer" | "Before saving each row, durably advance the checkpoint cursor to that row's ID in a separate commit. Resume by skipping every input row whose ID is less than or equal to the saved cursor." | "ImportBatch.cs" | false       | 23     | [17]        |
| "Proposer" | "Before saving each row, durably advance the checkpoint cursor to that row's ID in a separate commit. Resume by skipping every input row whose ID is less than or equal to the saved cursor." | <null>           | <null>      | <null> | <null>      |
```

#### 02-path-to-your-words

<a href="../docs/images/app/replay-path.png"><img align="right" width="440" src="../docs/images/app/replay-path.png" alt="The app on the recorded run: the path lit in white from the Fixer's passing check, 24 rows, through its ImportBatch.cs, the Fixer and its delivery to revision 2 and the recorded sentence"></a>

One row: the passing check, the Fixer's file and session, the packet it received, and the words they lead back to.
The app draws the same five hops when you trace the passing result in the replay (right).

<br clear="right">

```text
| rows | file             | session | packet                                    | basis         | saidBy | words                                                          |
|------|------------------|---------|-------------------------------------------|---------------|--------|----------------------------------------------------------------|
| 24   | "ImportBatch.cs" | "Fixer" | "packet:67652e8768ce481586a6f266af51e385" | "user-stated" | "you"  | "The importer must save each row and its checkpoint together." |
```

#### 03-full-proof

```text
| rowsBefore | missingBefore | rowsAfter | missingAfter | earlierRuleRecipients    | correctedRecipient | correctedFile    | deliveryBasis   | controlRule      | controlFile        | approvedBy | approvedInstruction                                            |
|------------|---------------|-----------|--------------|--------------------------|--------------------|------------------|-----------------|------------------|--------------------|------------|----------------------------------------------------------------|
| 23         | [17]          | 24        | []           | ["Importer", "Proposer"] | "Fixer"            | "ImportBatch.cs" | "tool returned" | "summary.format" | "SummaryExport.cs" | "you"      | "The importer must save each row and its checkpoint together." |
```

#### 04-what-the-event-log-recorded

Three proposals, four deliveries and the one approval. The other 14 entries recorded a session, a file version, a
check or the owner's sentence, and name no revision. `revisionNow` is the revision's state today. Entry 94 proposed
other words than the approved sentence: the proposal's own words are in that entry's JSON, and the approved words
are on the revision.

```text
| entry | recorded         | who                                    | rule                | revisionNow  |
|-------|------------------|----------------------------------------|---------------------|--------------|
| 18    | "LedgerProposal" | "proposed by the Importer"             | "import.checkpoint" | "superseded" |
| 22    | "Packet"         | "received by the Importer"             | "import.checkpoint" | "superseded" |
| 50    | "LedgerProposal" | "proposed by the Control"              | "summary.format"    | "proposed"   |
| 55    | "Packet"         | "received by the Control"              | "summary.format"    | "proposed"   |
| 83    | "Packet"         | "received by the Proposer"             | "import.checkpoint" | "superseded" |
| 94    | "LedgerProposal" | "proposed by the Proposer"             | "import.checkpoint" | "approved"   |
| 103   | "LedgerApproval" | "answers the proposal of the Proposer" | "import.checkpoint" | "approved"   |
| 119   | "Packet"         | "received by the Fixer"                | "import.checkpoint" | "approved"   |
```

With `--json`, `relate` also prints its own timing. On the committed file, on 6 December, `elapsed_ms` was 2.8 for
query 01, 2.6 for query 02, 4.9 for query 03 and 2.7 for query 04: the middle value of three runs each, while
other work ran on the machine.

### Open it in Neo4j Browser

Relate speaks Bolt, so the hosted Neo4j Browser can draw either store. The server below loads the file into memory,
listens on this machine only and never writes to the file.

```powershell
relate serve --database :memory: --load demo/constellate-loop.rl --bolt 7687 --auth none --ws-allow-origin https://browser.neo4j.io
```

1. Open <https://browser.neo4j.io/?connectURL=bolt://localhost:7687> in Chrome or Edge.
2. Choose **Connect to instance**, type `bolt://localhost:7687` as the connection URL, leave user and password empty
   and press **Connect**.
3. The browser asks whether the page may reach devices on your local network. Allow it: the Relate server is on your
   own machine.

Three queries that draw well:

```cypher
// The whole recorded loop: 66 relationships between 48 of the 49 nodes. The schema marker has none.
MATCH (a)-[r]->(b) RETURN a, r, b
```

```cypher
// From the passing check back to your words, in five hops.
MATCH p=(:Check {passed: true})-[:CHECKED_AGAINST]->(:Artifact)<-[:PRODUCED]-(:Session)-[:RECEIVED]->(:Packet)-[:INCLUDES]->(:Revision)-[:DERIVED_FROM]->(:Interaction)
RETURN p
```

```cypher
// On the build store (serve demo/constellate-build.rl the same way): code changed only while the replaced rule stood.
MATCH (:Decision {key: 'agents.loop.first-harness'})-[:HEAD]->(current:Revision)-[:SUPERSEDES]->(old:Revision)
MATCH p=(old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(:Commit)-[:TOUCHED]->(f:File {inTree: true})
WHERE f.path STARTS WITH 'src/'
  AND NOT EXISTS { (f)<-[:TOUCHED]-(:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(current) }
RETURN p
```

This was checked on 5 December 2026 on Windows with Relate 1.0.1, up to the point where Chrome asks for its
local-network permission, which only a person can grant: the server starts and listens on `127.0.0.1:7687`, the
hosted Browser accepts the address, and the three queries return rows with the command line (33 relationships, one
path of five hops, 162 paths to 77 files). The drawing itself is not verified. On 6 December the store gained the
links of the event log, and the first query now returns 66 relationships with the command line; the server was not
started again for it.

### Rebuild the file

```powershell
pwsh tools/snapshot/New-LoopSnapshot.ps1
```

This needs PowerShell 7 and the .NET SDK, and takes about 30 seconds. It fails if the proof row is not exactly the
expected one. The file is committed, so rebuild it only when the recording changes.

## The walkthrough's memory

`demo/walkthrough.rl` (220 KB, 352 nodes, 187 relationships) is the ledger of the live walkthrough recorded on 7 December
2026: real Claude Code, 3 sessions started from the desktop app in a fresh workspace, building "What can I cook?", a page that
keeps its recipes in a Relate graph and queries them with Cypher on Relate's WebAssembly build. It is the workspace's own
Relate store, cloned with `relate clone` after the run and checked for personal data (no names, no home folders, no keys).
Two saved queries read it; their output below is what they return on this file.

<a href="../docs/walkthrough/images/13-memory-workspace-list.png"><img src="../docs/walkthrough/images/13-memory-workspace-list.png" alt="Memory at the Workspace scope, as a list, in the walkthrough of 7 December: the project rule and the item for this task, approved here and proposed by Coding 1, and the practice and the preference from personal memory, each given to one session here"></a>

*The same memory in the app ([Walk along with me](../docs/walkthrough/README.md), part 9).*

What is kept in shared memory, at each level, and who proposed it. The rule and the task item were approved in the app;
the preference and the practice arrived from personal memory kept in an earlier workspace, so session 1 did not propose
them again:

```powershell
Get-Content -Raw demo/queries/06-shared-memory-by-level.cypher | relate query -d demo/walkthrough.rl --read-only --markdown
```

```text
| level       | kind         | item                                  | words                                                                                                         | proposedBy | approvedByYou |
|-------------|--------------|---------------------------------------|---------------------------------------------------------------------------------------------------------------|------------|---------------|
| "task"      | "rule"       | "task-html-plain-js-no-build"         | "For this task: one HTML page and plain JavaScript modules, with no build step."                              | "Coding"   | true          |
| "workspace" | "rule"       | "rule-built-with-relate"              | "This project is built with Relate: the recipes and ingredients live in a Relate graph, queried with Cypher." | "Coding"   | true          |
| "personal"  | "preference" | "pref-dry-kiss-srp"                   | "I like code that follows DRY, KISS and SRP."                                                                 | <null>     | <null>        |
| "personal"  | "practice"   | "practice-unit-and-integration-tests" | "Every part gets a unit test, and the whole page gets an integration test."                                   | <null>     | <null>        |
```

The Overseer's follow-ups, each sent by itself under the permission given once in Settings for this workspace:

```powershell
Get-Content -Raw demo/queries/07-the-overseers-follow-ups.cypher | relate query -d demo/walkthrough.rl --read-only --markdown
```

```text
| session    | followUp | sent                                         | result           |
|------------|----------|----------------------------------------------|------------------|
| "Coding 2" | 71       | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 2" | 92       | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 2" | 112      | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 3" | 163      | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 3" | 188      | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 3" | 213      | "by itself, under your workspace permission" | "turn-succeeded" |
| "Coding 3" | 229      | "by itself, under your workspace permission" | "turn-succeeded" |
```

`demo/queries/05-what-each-session-received-by-rung.cypher` also runs on it: every session's deliveries, with the rung
each came from.
