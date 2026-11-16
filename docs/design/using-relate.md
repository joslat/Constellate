# Using Relate: directly, or through AgentMemory

15 November 2026 · Jose Luis Latorre

Tested against Relate 1.0.1, AgentMemory 2.3.1 and the Neo4j driver for .NET 5.28.4, 6.3.0 and 6.5.1. The same text is in the folder as a Markdown file.

## The decision

Use both, and split them by what is stored.

1. **The ledger goes to Relate directly.** Decisions, revisions, packets, deliveries, sessions, files and checks are written by Constellate's own code, as Cypher over Bolt, with the official Neo4j driver for .NET. This is the part the demo proves. It is about a dozen statements, and no model sits in the write path.
2. **AgentMemory runs on the same store, unchanged, as the memory layer.** It keeps a searchable copy of every turn, answers recall, and later holds what it learns about you. It is switched on after the loop works, as a Should.
3. **AgentMemory's coding service stays out for now.** It needs one database for each project, and Relate has one database. Its hook helper is still worth one try against Constellate's own host.

"Easier wins" settled each line. The ledger is less code written directly than bent into facts and entities. Recall is less code taken from AgentMemory than written a second time.

Before today I would have said "direct only". Two tests changed that: the Neo4j driver for .NET talks to Relate without changes, and so does AgentMemory.

## What goes where

| Data | Written by | Stored as | Priority |
| --- | --- | --- | --- |
| Decisions and their revisions | Constellate, directly | `Decision`, `Revision`, `HEAD`, `SUPERSEDES` | Must |
| Who received which revision, and when | Constellate, directly | `Packet`, `RECEIVED`, `INCLUDES` | Must |
| Your words, as recorded | Constellate, directly | `Interaction`, `DERIVED_FROM` | Must |
| Files changed and checks run | Constellate, directly | `Artifact`, `Check`, `PRODUCED`, `CHECKED_AGAINST` | Must |
| Sessions, sub-agents, worktrees, hand-overs | Constellate, directly | `Session`, `Run`, `Worktree`, `CONTINUES` | Must, then Should |
| A searchable copy of each turn | AgentMemory | `Conversation`, `Message` with embeddings | Should |
| Recall for "ask the mind" | AgentMemory | Its vector and full-text indexes | Should |
| Preferences and facts learned from turns | AgentMemory, with a model | `Preference`, `Fact`, `Entity` | Later |

## Three ways to go "through AgentMemory"

The question has three different answers, because AgentMemory can be used in three ways.

|  | Directly | AgentMemory as a library | AgentMemory's coding service |
| --- | --- | --- | --- |
| Runs on Relate 1.0.1 today | Yes, tested | Yes, tested: 13 of 13 steps | No, tested: the database is not found |
| What you write | About ten labels, a dozen statements, one interface | Service registration and an embedding source. No storage code | Configuration, plus a change inside AgentMemory |
| What must run beside the app | `relate serve` | `relate serve` and an embedding model | A multi-database Neo4j, an inference model and an embedding model |
| A model in the write path | No | No for turns. Yes for extraction | Yes |
| Holds decisions, deliveries and checks | Yes | No | No |
| Holds turn search, recall, learned preferences | No | Yes | Yes |
| Verdict | The ledger | The memory layer | Not now |

## What I ran

| # | Test | Result | Where it ran |
| --- | --- | --- | --- |
| 1 | The Neo4j driver for .NET against `relate serve` over Bolt, with a password. Six checks: the headline query with a parameter, a write in a managed transaction, typed dates read back, a rollback, a unique constraint, two writes at once | All six pass with driver 5.28.4, 6.3.0 and 6.5.1. Bolt 5.4. About 0.5 ms for a small read | 5.28.4 in my cloud workspace. 6.3.0 and 6.5.1 in the Linux machine that the Claude app runs on your PC |
| 2 | AgentMemory 2.3.1 from NuGet, unchanged, against `relate serve`. Embeddings were a local hash, so no model was called | 13 of 13 steps pass: schema bootstrap, messages, message search, an entity, two facts, supersede, facts by subject, fact search, a preference, entity search, and the full recall path | Linux machine on your PC |
| 3 | Both in one store: AgentMemory's graph, then the ledger seed beside it | The headline query returns the right row. No label is used by both | Linux machine on your PC |
| 4 | The coding service's rule of one database for each project | A session on `coding-checkpoint-lab` fails with `DatabaseNotFound`. `CREATE DATABASE` is refused as unsupported | My cloud workspace |
| 5 | 458 Cypher statements taken from AgentMemory's Neo4j code, planned on Relate | 359 plan. The rest were pieces of longer statements that my extraction cut or left with empty placeholders, apart from two real gaps: `CREATE DATABASE` and `gds.*` | My cloud workspace |
| 6 | The checkpoint story in the ledger's own schema: 23 nodes, 32 relationships, three queries | All three return the expected rows, in about a millisecond or less | My cloud workspace |
| 7 | `.mind/` as a Markdown-format Relate store: written with Cypher, edited by hand, read again | One file for each node, links as wikilinks, the hand edit comes back from the next query | My cloud workspace |
| 8 | One owner for a store: a password from `RELATE_AUTH`, a second writer, and a read-only follower | The wrong password is refused. The second writer is refused with "storage locked". The follower, opened with `--read-only=live`, reads while the owner serves | My cloud workspace |

What the bootstrap in test 2 created on Relate: 14 constraints and 56 indexes (44 range, 6 vector, 3 full-text, 2 lookup, 1 point), and 12 migration records.

### Not run

- **Windows itself.** Every test ran on Linux. The driver is managed code and Relate ships `relate-windows-amd64.exe`, so I expect the same result, but it is not measured. This is the first check on Monday, and the commands are at the end.
- **AgentMemory's extraction with a real model**, its packs, and its analytics. The analytics call `gds.*`, which Relate does not have. Recall did not need it in the 13 steps.
- **AgentMemory's hook helper** against a host that is not AgentMemory's own.
- **Size and time.** Nothing here ran with more than a few dozen nodes, for longer than a minute, or through a crash.

## Why the ledger is written directly

- **AgentMemory has no object for it.** There is no packet, no delivery and no check in its model. Its read audit records that something was read, without a link to the session that read it. These would be added beside AgentMemory in any case.
- **A decision is a sentence that you approved.** AgentMemory stores knowledge as facts, entities and preferences that a model extracts from a conversation. The demo ends on "these are your exact words". That claim cannot rest on a model's rewrite.
- **The demo must replay without a network.** Deterministic writes replay from recorded events. Extraction does not.
- **It is small.** The whole ledger is this list:

```
create a session                      record a turn (your words)
propose a revision, with its evidence approve a revision (it becomes the head)
build a packet for a task             record that a session received a packet
record a file version                 record a check against a file version
who still holds an old revision?      what led to this check result?
who received this revision?           continue a session in another one
```

## Why AgentMemory still belongs

- **It runs today with no storage code from us.** Search over turns, recall, supersession, history and non-destructive forgetting are already written and tested.
- **It answers a different question.** The ledger answers "who knew what, and when". AgentMemory answers "what do we know that is like this".
- **It is a result on its own.** "An existing Neo4j memory library runs on Relate unchanged" is worth a line in the submission, and it is your library.
- **Its cost is known.** It needs an embedding source. AgentMemory's own tests use bge-m3 on a local Ollama, which keeps everything on the machine.

## How the two layers meet

- **One store, one `relate serve`, one database.** Both layers use the same Bolt address.
- **The ledger is the record. AgentMemory is the index.** A turn is written once by the ledger as an `Interaction`. Then the same text goes to AgentMemory with the same id, through `AddMessageAsync`. If AgentMemory's part of the graph is removed, it is rebuilt from the ledger. The ledger never depends on AgentMemory.
- **The labels do not meet.** The ledger uses `Workspace`, `Task`, `Harness`, `Decision`, `Revision`, `Session`, `Packet`, `Artifact`, `Check` and `Interaction`. AgentMemory used `Conversation`, `Message`, `Entity`, `Fact`, `Preference`, `MemoryReadAudit` and `Migration`, and holds constraints for `ConsolidationRun`, `Extractor`, `ReasoningStep`, `ReasoningTrace`, `Tool`, `ToolCall` and `User`.
- **One thing to watch.** AgentMemory adds an entity's type as a label in capitals. I saw `OBJECT`. The ledger's labels are in Pascal case, and labels are case-sensitive, so `TASK` and `Task` stay apart. If that ever feels too close, every ledger node also gets the label `Ledger`.

## How Constellate reaches Relate from .NET

```
Constellate  (one process: the Avalonia app and the mind host)
  |
  |-- starts -->  relate serve --database <home checkout>/.relate/store --bolt <port>
  |               a child process, bound to this machine only, with a password
  |
  |-- ledger -->  Neo4j.Driver  -- Bolt 5.4 -->  relate serve
  |-- memory -->  AgentMemory   -- Bolt 5.4 -->  the same relate serve      (Should)
  |
  |-- agents <--  MCP and HTTP on this machine: read_decision, propose_revision, read_evidence
  |
  '-- .mind/ <--  written at approval by one short `relate query` run, then closed
```

- **`relate serve` owns the working store.** The engine allows one writing process for each directory store, and test 8 shows a second one refused. Constellate starts `relate serve` as a child and stops it on exit. A second process can still open the store read-only and follow the writer, with `--read-only=live`.
- **It is not open to the network.** `relate serve` binds to 127.0.0.1 unless told otherwise, and it has no TLS. Constellate makes a new password at each start and passes it in the `RELATE_AUTH` environment variable, so the password never appears on a command line.
- **One driver version.** AgentMemory 2.3.1 brings Neo4j.Driver 6.3.0. Constellate uses the same package, so there is one copy.
- **One interface.** The rest of the app never sees Cypher:

```csharp
public interface IMindStore
{
    // Returns the head revision in a packet, and records that this session received it.
    Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct);

    // An agent proposes. A rule that exists does not change. On a key with no rule yet, the proposal stands as an assumption.
    Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct);

    // You approve, in your own recorded words. The proposal becomes the head and the old head is superseded.
    Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct);

    // Sessions, turns, file versions and checks, as they are observed.
    Task RecordAsync(SceneEvent observed, CancellationToken ct);

    Task<IReadOnlyList<StaleHolder>> FindStaleAsync(string key, CancellationToken ct);
    Task<Provenance> TraceAsync(string checkId, CancellationToken ct);
}
```

- **The fallback.** If the Windows binary or the driver misbehaves on Monday, the route is the C library in process, through P/Invoke. The 1.0.1 release carries `relate-ffi-x86_64-pc-windows-msvc.tar.gz`, and I ran that route on Linux with 1.0.0 on 12 November. It costs the memory layer, because AgentMemory needs Bolt.

## All three stores are Relate stores

The shared memory is Relate from end to end. Nothing is kept in a second database.

| Store | Where | Format | Opened by |
| --- | --- | --- | --- |
| Working store | `.relate/store` in the workspace's home checkout | Relate directory store | `relate serve`, for as long as Constellate runs |
| Shared mind | `.mind/` in each repository, in Git | Relate store in Markdown format: one file for each node | One short `relate query` run at approval. Never held open |
| Home store | `.constellate/home` in your profile | Relate directory store | A second `relate serve`. It arrives with the Presence view |

What test 7 showed about `.mind/`:

- **Give every node a `name`.** Relate names the file after the label's key property. With a `name` property the files are `Decision/import.checkpoint.md` and `Revision/checkpoint-r2.md`. Without one, Relate picked `basis`, and the file was `Revision/user-stated.md`.
- **The text is the body.** With `--markdown-body-properties "Revision=text;Interaction=text"` the sentence is the body of the note, and the rest is front matter.
- **A hand edit is read back.** That is the point of a mind that people review in pull requests. It also means a changed file is a proposal like any other: Constellate compares the file with the head revision when it loads the mind, and asks you before the change becomes a revision.
- **Engine files stay out of Git.** Relate keeps a `.cypherlite/` folder and two lock files inside the store. `.mind/.gitignore` lists them.
- **Relate's guide still calls this format "in development".** It worked in the 1.0.1 binary.

```markdown
---
type: Revision
at:
  __type: datetime
  value: 2026-11-16T10:47:00+00:00
basis: user-stated
name: checkpoint-r2
state: approved
DERIVED_FROM:
  - "[[Interaction/turn-10-47]]"
SUPERSEDES:
  - "[[Revision/checkpoint-r1]]"
---

The importer must save each row and its checkpoint together.
```

## The ledger, schema v1

This is the part that ran. The full seed is `seed.cypher` in the lab folder.

```
(Workspace)-[:HAS_TASK]->(Task)
(Workspace)-[:HAS_DECISION]->(Decision {key})
(Decision)-[:HEAD]->(Revision {id, text, basis, state, at})
(Revision)-[:SUPERSEDES]->(Revision)
(Revision)-[:DERIVED_FROM]->(Interaction {id, author, text, at})     your recorded words
(Revision)-[:PROPOSED_BY]->(Session)
(Revision)-[:SUPPORTED_BY]->(Check)                                  the evidence
(Packet {id})-[:INCLUDES]->(Revision)
(Session {id, role})-[:RECEIVED {basis, at}]->(Packet)               the delivery: tool returned, hook returned, sent by you
(Session)-[:RUN_ON]->(Harness)
(Session)-[:WORKS_ON]->(Task)
(Session)-[:PRODUCED]->(Artifact {id, path, digest})
(Check {id, passed, rowCount, missing})-[:CHECKED_AGAINST]->(Artifact)
```

`basis` on a revision is one of `user-stated`, `agent-inferred` and `tool-observed`. A revision that an agent inferred is shown as an assumption. It can be the head only until you have said something on that key, and it can never supersede a revision that you stated.

Added as each part of the build arrives, and not run yet: `(Session)-[:CONTINUES]->(Session)` for a hand-over, `(Session)-[:STARTED]->(Run)-[:HAS_MEMBER]->(Session)` for sub-agents and workflow runs, and `(Session)-[:IN]->(Worktree)`.

### Who still holds an old revision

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

| session | role | holds | packet | produced | checks |
| --- | --- | --- | --- | --- | --- |
| chat-1 | Implementer | checkpoint-r1 | ctx-import-01 | ImportBatch.cs@1 | false |

Chat 1 worked from revision 1, wrote `ImportBatch.cs`, and that file fails its check. Chat 3, the Reviewer, also received revision 1. It is not in the result, because your approval was sent to it at 10:47 and it holds revision 2 as well. Chat 2, the Exporter, never received either revision.

### From a passing check back to your words

```cypher
MATCH (c:Check {id: $check})-[:CHECKED_AGAINST]->(a:Artifact)<-[:PRODUCED]-(s:Session)
      -[:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision)-[:DERIVED_FROM]->(i:Interaction)
OPTIONAL MATCH (r)-[:PROPOSED_BY]->(by:Session)
OPTIONAL MATCH (r)-[:SUPPORTED_BY]->(ev:Check)
RETURN c.passed AS passed, a.id AS artifact, s.id AS session, p.id AS packet, r.id AS revision,
       i.author AS saidBy, i.text AS words, by.id AS proposedBy, ev.id AS evidence
```

For `r2-17-before` it returns: passed, `ImportBatch.cs@2`, `chat-4`, `ctx-import-02`, `checkpoint-r2`, said by you, "The importer must save each row and its checkpoint together.", proposed by `chat-3`, on the evidence of `r1-17-before`.

### Who received a revision

```cypher
MATCH (a:Artifact)<-[:PRODUCED]-(s:Session)-[:RECEIVED]->(p:Packet)-[:INCLUDES]->(r:Revision {id: $revision})
RETURN s.id AS session, p.id AS packet, r.id AS revision, a.id AS artifact ORDER BY session
```

## Hooks: try AgentMemory's helper first

AgentMemory already ships a hook helper and templates for Claude Code, Codex, Copilot and VS Code. Its documentation records checks against real clients on 13 October 2026: Claude Code 2.1.296, Codex CLI 0.160.1, Copilot CLI 1.0.96 and VS Code 1.142.0-insider. The helper speaks a small contract, AM-CODING/1, to whatever host it is pointed at. If Constellate's mind host answers that contract, three hook adapters do not have to be written.

| The helper calls | When | Constellate answers with | And records |
| --- | --- | --- | --- |
| `profile` | A session starts | The workspace's approved decisions, in brief | The session |
| `recall` | A prompt is sent | The packet pinned to the task | A delivery, with the basis "hook returned" |
| `remember` | A turn ends with a reply | A receipt | The turn: your text and the agent's reply |

This is not run. The helper may expect things that only AgentMemory's own service does, such as a job receipt that it polls. A stub that answers the three calls is an afternoon. If the helper refuses, the three hook files are written by hand from the formats already listed in the Application tab.

## Later

- **AgentMemory's coding service on Relate.** It keeps projects apart by giving each one a database (`coding-<project>`). On Relate that needs either a way to keep projects apart inside one database, or one address for each project. Both are changes inside AgentMemory.
- **A bridge to Neo4j.** `relate push` copies a labelled part of a store into Neo4j or Aura, and `relate pull` copies the other way. A team that already runs AgentMemory on Neo4j could receive the approved decisions like that. Not run.

## Monday's check on Windows

In PowerShell, from `C:\cowork\Relate\lab\09-agentmemory-on-relate`. I have not run these on Windows.

```powershell
# 1. The Relate binary for Windows
curl.exe -L -o relate.exe https://github.com/relatedb/relate/releases/download/v1.0.1/relate-windows-amd64.exe
.\relate.exe --version

# 2. A store with the checkpoint story, served over Bolt
cmd /c ".\relate.exe query -d .\db < seed.cypher"
Start-Process .\relate.exe -ArgumentList 'serve','--database','.\db','--bolt','17688','--auth','constellate:lab-only'

# 3. The Neo4j driver for .NET: six checks, each prints one line
dotnet run -c Release --project BoltFromDotNet -p:DriverVersion=6.3.0 -- bolt://127.0.0.1:17688 constellate lab-only stale.cypher

# 4. AgentMemory unchanged, on a second, empty store: 13 steps
Start-Process .\relate.exe -ArgumentList 'serve','--database','.\db-am','--bolt','17689','--auth','constellate:lab-only'
dotnet run -c Release --project AgentMemoryOnRelate -- bolt://127.0.0.1:17689 constellate lab-only
```

Pass means step 3 prints six numbered lines ending in a latency, and step 4 ends with "13 step(s) passed, 0 failed". If step 3 fails on Windows, the fallback above applies and the plan loses a day.

## Files

| File in `lab\09-agentmemory-on-relate` | What it is |
| --- | --- |
| `seed.cypher`, `stale.cypher`, `words.cypher`, `received.cypher` | The checkpoint story in schema v1, and the three queries |
| `BoltFromDotNet\` | Test 1 |
| `AgentMemoryOnRelate\` | Tests 2 and 3 |
| `agentmemory_statements.py`, `agentmemory_features.py` | Test 5, and the feature checks behind it |
| `README.md` | How to run each one, and the output I got |

## Sources

- [Relate 1.0.1](https://github.com/relatedb/relate/releases/tag/v1.0.1), commit ef436ce: the `relate` command's own help, and `docs/guides/obsidian-vault.md` for the Markdown format
- [AgentMemory for .NET](https://github.com/joslat/agent-memory-dotnet), commit e3af52e: `docs/coding-contract.md`, `docs/coding-service.md`, `docs/coding-clients.md`
- [AgentMemory 2.3.1 on NuGet](https://www.nuget.org/packages/AgentMemory/2.3.1)
- [Neo4j.Driver on NuGet](https://www.nuget.org/packages/Neo4j.Driver), versions 5.28.4, 6.3.0 and 6.5.1
