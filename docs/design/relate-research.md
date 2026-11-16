# Relate research

## What Relate is

Relate is an embedded, in-memory property graph engine written in Rust that speaks Cypher and ships as one binary. Version 1.0.0 came out on 11 November 2026 under Apache-2.0. Its own docs place it nearer to SQLite than to a graph server: one process, one store, nothing to operate.

I read the [source repository](https://github.com/relatedb/relate) at the 12 November commit and ran the 1.0.0 Linux binary, after checking its SHA-256 against the release list.

| Topic | Finding | Basis |
| --- | --- | --- |
| Status | A Neo4j Labs experiment: not a supported Neo4j product and not approved for production | [Labs disclaimer](https://github.com/relatedb/relate/blob/main/LABS_DISCLAIMER.txt) |
| Language surfaces | CLI, Rust, Python, Node.js, browser WebAssembly, Java, Go, Swift and a C library. No .NET surface | [README](https://github.com/relatedb/relate) |
| Server mode | `relate serve` exposes Bolt, HTTP and MCP from one process on one store | README; ran it |
| Stores | `:memory:`, a directory (write-ahead log plus Parquet shards), or one `.rl` file. JSON and Markdown-vault codecs also exist | README; ran directory and `.rl` |
| Query language | Cypher 25 by default, with the openCypher TCK as the floor; quantified path patterns, subqueries, graph types | README; ran it |
| Search | Vector index, full-text index, hybrid chains, and geospatial points with an R-tree index | [Vector guide](https://github.com/relatedb/relate/blob/main/docs/guides/vector-similarity.md); ran vector and full-text |
| Built for agents | A one-command skill install, an MCP server, a 100-row output cap that announces itself, a safe mode, and JSON errors with a retryable flag | README, [limitations](https://github.com/relatedb/relate/blob/main/docs/limitations.md) |
| Interop | `pull` and `push` mirror subgraphs with Neo4j or Aura; `clone` converts between store layouts; `fs-to-graph` and `git-to-graph` extensions ship | README |
| Not included | Several databases per store, users and roles, clustering, GDS, APOC, change-data-capture | Limitations, [changelog](https://github.com/relatedb/relate/blob/main/CHANGELOG.md) |

### Measured on the 1.0.0 binary

| Measure | Result |
| --- | --- |
| Binary size, Linux x64 | 35 MB |
| Create, load and checkpoint a 22-node graph, whole process | 13 ms |
| Sample store on disk | 6 KB as a directory, 36 KB as `.rl` |
| One query through the CLI, engine time | 0.25 to 0.8 ms warm; 8.5 ms on one cold run |
| One query in process from C# | about 26 microseconds |
| One Bolt round trip, Python driver | 0.22 ms |
| Load 20,000 nodes and 100,000 relationships | 3.1 s, 2.5 MB on disk |
| Pull that whole topology as JSON lines, CLI start included | 0.2 s for nodes, 0.5 s for relationships |

The [launch post](https://neo4j.com/blog/news/meet-relate-by-neo4j-an-embedded-database-for-ai-agents/) names five things to build: agent memory, per-user memory, codebase context, agent sandboxes, and notebooks or browser visualization. The [hackathon post](https://neo4j.com/blog/graph-database/announcing-the-relate-by-neo4j-hackathon-2026-build-ai-agents-on-an-embedded-graph-database/) adds agent coordination.

## What you can observe

Relate shows its state through queries, plans and a followable log, but it has no change feed. A viewer must poll, or own the writes itself.

| What you want to see | How Relate exposes it | What I saw |
| --- | --- | --- |
| The graph being created, live | Open the directory with `--read-only=live`; the follower tails the write-ahead log every 50 ms | A second process saw a new node within 40 ms; its queries took about 0.3 ms |
| What changed since the last look | Nothing built in: change-capture slots were removed in 1.0.0 | Poll an indexed sequence property. On 100,000 relationships an unindexed scan took 31 ms and a node scan 5 ms |
| How a query ran | `EXPLAIN` and `PROFILE` | Per operator: rows, time, db hits, nodes, relationships and memory, as a table or a JSON tree |
| Why a query was slow | Notifications | A `MissingIndex` note arrived with the exact `CREATE INDEX` to run |
| Where the time went | Phase timings on every result | Parse, plan and execute in milliseconds, plus plan-cache hit or miss |
| The route a match took | Path values | An ordered list of nodes and relationships with ids, labels and properties |
| The shape of the data | `db.schema.visualization()`, `db.schema.nodeTypeProperties()`, `SHOW INDEXES`, MCP `get_schema` | Labels, relationship types, property types and counts; a `schema.cypher` file also sits inside the store |
| Store facts without opening it | `relate info` | Layout, codec, node and relationship counts, indexes, constraints |
| What an agent did over MCP | Each `read_cypher` and `write_cypher` reply carries a plan document, timings and notifications | Confirmed over stdio |
| A flame graph of a query | `--mode speedscope` | Not run |

The profile of the five-hop trace query, trimmed to its main columns:

`PROFILE` runs the statement it measures. `PROFILE CREATE` left a node behind in my test and `EXPLAIN CREATE` did not, so profile reads and plan writes.

```
Operator              Rows  Time ms  Db Hits  Nodes  Rels
ProduceResults        1     0.017    0
  Optional(Expand)    1     0.025    2        1
    Expand            1     0.155    9        1      2

Notification: MissingIndex on (:Test {status})
Remedy: CREATE INDEX relate_Test__status FOR (n:Test) ON (n.status)
```

### What you cannot observe

- **Which nodes a traversal visited.** One fused `Expand` operator covered the whole five-hop pattern, so a plan gives totals, not a trail. Playback has to replay the returned paths, or run the hops as separate queries.
- **Who wrote what.** Relate has no users; one token guards a served store. Authorship has to be data: every write names its agent and session.
- **A push notification.** Followers poll the log. Nothing calls you back.

## Search and traversal

Relate finds related things four ways, and they compose in one Cypher statement: pattern traversal, vector similarity, full-text match and geospatial distance. It ships no graph algorithms, so ranking by importance or grouping into communities is your code's job.

| Way to find things | Form | Ran on 1.0.0 | Note |
| --- | --- | --- | --- |
| Pattern traversal | `(a)-[:CALLS*0..2]->(b)`, quantified paths such as `(()-[:DEPENDS_ON]->(x)){1,3}` | Yes | Explicit bounds go to 500 hops by default; an unbounded walk stops at 32 |
| Shortest path | `shortestPath((a)-[*..8]-(b))` | Yes | Found a five-hop route from a test to an agent |
| Vector similarity | `CREATE VECTOR INDEX`, then `SEARCH m IN (VECTOR INDEX … FOR $v LIMIT 3) SCORE AS s` | Yes | `LIMIT` is required; cosine scores run 0 to 1 |
| Full-text | `CREATE FULLTEXT INDEX … ON EACH [m.text]`, then `SEARCH … (FULLTEXT INDEX … FOR 'retry' LIMIT 5)` | Yes |  |
| Hybrid | Chain two `MATCH … SEARCH` clauses through `WITH`, or fuse the two rankings by reciprocal rank as the [cookbook](https://relatedb.ai/cookbook/hybrid-recall/) does | No | The chain intersects the two result sets |
| Search, then traverse | One statement, shown below | Yes |  |
| Geospatial | Points, distance, bounding box, R-tree index | No |  |
| Neo4j search procedures | `db.index.vector.queryNodes`, `db.index.fulltext.queryNodes` | Yes, over Bolt | Deprecated in Relate but working; AgentMemory calls both |

The statement that searches by meaning and then walks five relationships to the agent who last touched the code:

```cypher
MATCH (m:Memory)
SEARCH m IN (VECTOR INDEX mem_embed FOR $question LIMIT 3) SCORE AS s
MATCH (m)-[:ABOUT]->(sym:Symbol)-[:DEFINED_IN]->(f:File)
      <-[:TOUCHES]-(c:Change)-[:MADE_IN]->(:Session)-[:RUN_BY]->(a:Agent)
RETURN m.id, s, sym.name, f.path, a.name
```

I ran it with a literal four-dimension vector in place of `$question`.

### What is missing

- **Graph algorithms.** `gds.pageRank` and its siblings are unknown functions. The docs say to use Cypher aggregation or your own code over query results.
- **APOC.** Unknown as well. `db.schema.*` procedures cover the schema calls.
- **Ranked fusion as an operator.** A `COMBINE` form sits behind a preview gate; I did not test it.
- **An approximate vector index.** The vector guide describes HNSW, but the accepted design is an exact flat scan that keeps only the best k ([decision record 0256](https://github.com/relatedb/relate/blob/main/docs/adr/0256-vector-search-flat-scan-rewrite.md)). The record's own benchmark reports 1 million vectors of 768 dimensions in 61 ms on one thread. For a workspace mind this is a gain: results are exact, and a filter costs nothing extra. The second proposal found this; my first pass missed it.

### Exploration moves a viewer can offer

Each is one query, so each can be a gesture:

- Expand a node's neighbourhood by one hop.
- Find the shortest path between two picked nodes.
- Find nodes similar to this one, from its embedding.
- Find what co-occurs with this node two hops away.
- Find what changed near this node since a given time.

## Databases and ontologies

One store holds one graph and at most one ontology, and an application can open as many stores as it likes. Nothing about the schema is fixed. Relate is schema-optional, and you tighten it as far as you choose.

| Question | Answer | Basis |
| --- | --- | --- |
| Several databases in one store? | No. A store has three fixed namespaces: `neo4j` for your graph, `system`, and `system_ontologies`. `CREATE DATABASE` and `USE` with any other name fail | [Limitations](https://github.com/relatedb/relate/blob/main/docs/limitations.md); `SHOW DATABASES` returned exactly those three |
| Several graphs in one application? | Yes, one store per graph. A process can hold several stores open at once. No query spans two stores | My C# test opened a directory store and a `:memory:` store together |
| Several processes on one store? | One writer. Readers can open a directory beside it, frozen or live | A second writer failed with `storage locked`, exit code 5 |
| Is there a built-in ontology? | No. Labels, relationship types and properties are free-form, as in Neo4j. The agent-memory and codebase examples are conventions | README, cookbook |
| How strict can a schema get? | Three steps: constraints and indexes, then a graph type, then an ontology document | Below |

### Graph types

A graph type declares node and relationship shapes with property types and required properties. I set one with `ALTER CURRENT GRAPH TYPE SET { … }` and tested three writes:

- A node missing a required property failed with `ConstraintValidationFailed`.
- A relationship property of the wrong type failed the same way.
- A node with a label the type never mentioned was accepted, so the type constrains what it names and leaves the rest open.

### Ontology documents

The ontology feature is a preview that follows a Neo4j specification still in motion.

- A store keeps one ontology document, written to Neo4j's Ontology Graph Spec 1.1.0 in JSON or YAML and stored verbatim.
- Four procedures manage it: `db.ontology.set`, `get`, `drop` and `apply`. `apply` converts the document into the store's graph type.
- All four need `RELATE_PREVIEW=ontology`. WebAssembly builds cannot turn it on.
- The move from spec 1.0.0 to 1.1.0 was a hard cutover with no migration, per the project's [decision record](https://github.com/relatedb/relate/blob/main/docs/adr/0487-ontology-graph-spec-1-1-0-bump.md).
- `system_ontologies` is listed but not queryable. The document is reachable only through the procedures.

Source: [ontology procedures reference](https://github.com/relatedb/relate/blob/main/docs/reference/ontology-procedures.md).

### What this means for the design

- One store per workspace, the same shape the launch post uses for per-user memory.
- The workspace model declared as a graph type, which is stable in 1.0.0.
- Per-session scratch graphs in `:memory:`.
- An ontology document only as a stretch, because it is preview-gated.

## Sharing a store through Git

A Relate store can be a folder of Markdown files, and that folder merges in Git like source code. I tested it with two branches and a merge, and the result reopened as one graph.

### How the format works

- With the Markdown snapshot codec, each node is one `.md` file. The top-level folder is its label, the file name is its key, the frontmatter holds its properties, and the body is a text property.
- Relationships are lists of wikilinks in the source node's frontmatter, one key per relationship type. A relationship with properties uses a map form.
- A hidden sidecar folder holds the log and the manifest. It is re-derivable, so Git ignores it, along with the generated index and log pages.
- The [relate-ideas](https://github.com/jexp/relate-ideas#this-repo-is-a-graph-database) repository is such a store: 180 ideas that you query in Cypher and edit as files.

A decision written by an agent through Cypher landed on disk as this file:

```
---
type: Decision
by: claude-code
decided:
  __type: date
  value: 2026-11-12
name: retry-chargeasync
status: accepted
ABOUT:
  - "[[Symbol/PaymentClient.ChargeAsync]]"
FOR:
  - reason: flaky provider
    target: "[[Task/T1]]"
---

Retry ChargeAsync three times with exponential backoff.
```

### What I tested

| Test | Result |
| --- | --- |
| An agent writes a decision through Cypher on one branch | One new file appeared under `Decision/` |
| A person hand-writes a fact file and edits a task's status on another branch | Plain text edits |
| Merge both branches | Clean. Relate reopened the folder with all seven nodes and every relationship |
| Both branches add a different relationship from the same node | Clean. The merged frontmatter held both |
| Both branches change the same property | An ordinary Git conflict in that one file |
| A link points to a node nobody wrote | Relate created a stub node and file for the target |
| Follow the folder live from a second process | Worked |
| Convert a directory store to Markdown with `relate clone --to-snapshot-format markdown` | Worked, one folder per label |
| Convert the Markdown folder to a single `.rl` file | Failed with a body-property configuration error; I did not pursue it |
| Open a fresh clone that holds only the Markdown files | With the Markdown flag: every node and relationship. The full-text index was gone until I replayed its CREATE statement. Without the flag the open failed |
| Edit a file while the folder is closed | Picked up at the next open, for a changed property and for a new file |
| Edit a file while a server holds the folder open | The final checkpoint failed and named the cause. With unsaved writes pending, the next open failed too. After I reverted the edit it opened, and the pending write landed as a file |
| Two branches each add an active decision for one question | Git merged both without a conflict. Five Cypher checks on a copy found the contradiction, a shared id, a stub and a missing author in 29 ms |
| Open a hand-written folder | Relate reordered the properties in four files and wrote a stub file. A read-only open refused a folder that had never been opened |
| A Markdown store that also holds a .gitattributes file, a JSON file and a text file in a subfolder | All three are ignored, and the same nodes come back. A README.md at the root of the store becomes a node with the label Vault |
| A directory store created under .relate/store, inside a repository that also has a Markdown mind | Works. The engine's own files sit in .cypherlite/ inside each store, and Relate's repository uses no .relate name at commit b650fc63 |
| Finding the home checkout from a linked Git worktree | git rev-parse --git-common-dir returns the home repository's .git folder, so every worktree can share one working store. Git 2.43 |

### Limits

- Embeddings serialise as YAML lists, one line per dimension. Keep them out of the shared folder.
- File names are keys, so two people can create the same name. Use a slug plus a short unique suffix.
- Labels compare without regard to case. The ideas repo records that a case-only rename corrupted files.
- Relate's [vault guide](https://github.com/relatedb/relate/blob/main/docs/guides/obsidian-vault.md) still describes the feature as in development, though it runs in the 1.0.0 binary.
- A `.rl` file is binary. It suits snapshots and replay, not merging.
- The engine and Git must take turns. Relate detects an outside edit to an open Markdown folder and refuses it; it does not merge two writers ([decision record 0406](https://github.com/relatedb/relate/blob/main/docs/adr/0406-markdown-vault-snapshot-codec.md)).
- Indexes and the graph type live in the engine's sidecar folder, which stays out of Git. A fresh clone needs them replayed from a schema file.
- A text merge is not a graph merge. Git cannot see two active decisions that contradict each other.

## Reaching Relate from .NET

Four routes work today. The in-process C library is the one to build on, and Bolt is the shortcut for running AgentMemory unchanged.

| Route | How | Checked | Limits |
| --- | --- | --- | --- |
| In-process C library | P/Invoke over `relate.h`, ABI version 2, about 75 functions. The release ships `relate_ffi.dll` for Windows x64, a `.dylib` for macOS on both chips, and a `.so` for Linux on both | Ran on Linux x64 with .NET 10: open, query, typed values, plan JSON, close. About 26 microseconds per query | Synchronous calls. Opens are read-write or frozen read-only, with no live-follow open. Use one connection per thread |
| Bolt, with Neo4j.Driver | `relate serve --bolt PORT`. The server reports `Relate/1.0.0` on Bolt 5.4 | The official Python driver ran paths, transactions and both search procedures at 0.22 ms per round trip. The .NET driver could not open a socket in my sandbox, which has no IPv6 | One server process per store. Plaintext only. One generated token |
| HTTP Query API | `relate serve --http PORT`, then `POST /db/neo4j/query/v2` | Ran with curl, on a writer and on a live follower | JSON only |
| MCP | `relate serve --mcp PORT` or `--mcp stdio`; tools `get_schema`, `read_cypher`, `write_cypher` | Ran over stdio | Meant for agents, not for app code |

### What Relate.NET needs

The smoke test covered the core in 60 lines, so the binding is small. A usable first version needs:

- Safe handles for the database, connection, result and parameter objects.
- Typed values: node, relationship, path, vector, temporal and point.
- The plan document, notifications and phase timings on every result.
- An async wrapper that gives each connection its own thread.
- One NuGet package carrying the native library for each platform.

### What AgentMemory needs

- Its Neo4j provider uses Neo4j.Driver 6.3.0, and its Cypher calls no APOC.
- Its only GDS calls sit in the Analytics package behind an availability probe. `RETURN gds.version()` fails on Relate with an unknown-function error, which is the answer that probe treats as "not installed".
- Coding mode expects one database per project. On Relate that becomes one store per project: one served store each, or a new provider over the C library.

Sources: [C library reference](https://github.com/relatedb/relate/blob/main/docs/reference/c-ffi.md), [Bolt server reference](https://github.com/relatedb/relate/blob/main/docs/reference/bolt-server.md), [agent-memory-dotnet](https://github.com/joslat/agent-memory-dotnet).

## Limits that shape the design

Relate's limits are deliberate scope choices, and each one moves a design decision. All come from the project's [limitations page](https://github.com/relatedb/relate/blob/main/docs/limitations.md) unless noted.

| Limit | Detail | Design consequence |
| --- | --- | --- |
| Whole graph in memory | The working set must fit in RAM; an optional cap refuses growing writes | Fine for a workspace mind of tens of thousands of nodes; archive old sessions to snapshot files |
| One writer process | Threads inside it read together; overlapping writers get a retryable write-write conflict | The mind host owns all writes and retries on conflict |
| No change feed | Change-capture slots were removed in 1.0.0 | Emit events from the writer; poll only for stores you do not own |
| Follow mode | Directory stores only, polled every 50 ms; after a checkpoint gap the follower reloads and briefly holds two copies of the graph | Keep followers optional; prefer in-process events |
| Single-level transactions | No nesting and no savepoints | Keep each agent write one small statement |
| Traversal bounds | Explicit hop bounds default to 500 at most; unbounded walks stop at 32 | No effect at workspace scale |
| Agent row cap | Under a detected agent harness a statement prints at most 100 rows and says so | Recall queries return small ranked sets |
| No access control | No users or roles; `serve` is plaintext behind one token and binds loopback by default | Keep it on the local machine; never expose the ports |
| CLI telemetry | The standalone CLI sends anonymous usage metrics unless `relate telemetry off` or `DO_NOT_TRACK=1` is set; the embedded libraries send none ([README](https://github.com/relatedb/relate)) | State it in the entry's README |
| Contributions | The project accepts issues only, no pull requests ([README](https://github.com/relatedb/relate)) | Publish Relate.NET as a community package; report bugs as issues |
| Maturity | 1.0.0 followed four 0.1 releases within three days ([changelog](https://github.com/relatedb/relate/blob/main/CHANGELOG.md)) | Pin the 1.0.0 binaries and bundle them with the entry |

## Relate 1.0.1, checked on 15 November

Relate moved from 1.0.0 to 1.0.1 on 12 November. I ran the 1.0.1 Linux binary on 15 November. Everything below is from a run or from the binary's own help text.

| Checked | Result |
| --- | --- |
| The official Neo4j driver for .NET over Bolt | Six of six checks pass with versions 5.28.4, 6.3.0 and 6.5.1. The server answers with Bolt 5.4 and names itself `Relate/1.0.1` |
| AgentMemory 2.3.1, unchanged | 13 of 13 steps pass. Its bootstrap created 14 constraints and 56 indexes, 6 of them vector indexes |
| A password for `relate serve` | `--auth USER:PASSWORD`, or the `RELATE_AUTH` variable. With neither, a token is generated and kept beside the store. A wrong password is refused |
| Where it listens | 127.0.0.1 unless `--host` says otherwise. There is no TLS |
| One writer | A second writing process is refused with "storage locked" |
| A reader beside the writer | `--read-only=live` opens the store read-only and follows the writer's commits |
| Databases | One, named `neo4j`. A session on any other name fails with `DatabaseNotFound`, and `CREATE DATABASE` is refused |
| The Markdown format | `--snapshot-format markdown` on an empty folder. One file for each node, named after the label's key. A `name` property makes that key predictable. `--markdown-body-properties` chooses what becomes the body. A hand edit is read back |
| Copying a store | `relate clone` copies a store, and can change its format on the way |
| To and from Neo4j | `relate push` copies a labelled part of a store into Neo4j or Aura, and `relate pull` copies the other way. Read in the help text, not run |
| On Linux | The binary needs glibc 2.39. Ubuntu 22.04 has 2.35 |
| Release files | A Windows binary, `relate-windows-amd64.exe`, and the C library for Windows, `relate-ffi-x86_64-pc-windows-msvc.tar.gz`. Neither was run |

The Using Relate tab turns these into a decision.
