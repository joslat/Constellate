# Transcript: one fresh agent session, question 1

Recorded 2026-12-05 on Windows with Claude Code 2.1.337, model `claude-sonnet-5-5` (alias `sonnet`), one run, no retries
of this run. Client-reported cost: US$0.1327 (3 turns, 13.3 s).
Command (from the repository root, prompt = `briefing.md` + the question):

```powershell
claude -p "<briefing + question>" --mcp-config .relate/agent/constellate-loop.mcp.json --strict-mcp-config `
  --allowedTools mcp__constellate-loop__get_schema mcp__constellate-loop__read_cypher `
  --model sonnet --output-format stream-json --verbose
```

Question: "Which sessions worked from a rule that was later replaced, and what did they make?"

What is shown below is the stream of that run: the tool calls as the agent sent them (the `read_cypher` inputs are the
JSON the agent actually sent, with `statement` as one string), the full tool results, and the agent's final answer.
Nothing was removed except empty thinking blocks and harness events (hook and rate-limit events, token counts and
the final summary event). The `ToolSearch` call is Claude Code loading the schemas of the two allowed tools; it is
not a data tool. SHA-256 of `demo/constellate-loop.rl` was `97d7192b2f5490c9b7fc929cc0aaf5102bfc26c704fd1c1c39b799fdccbc50fc`
before and after the run.

This run used the briefing with one added line that tells the agent to read and quote the properties of what it
returns (for example `Check.missing` and the packet ids). An earlier run of question 1 with the `haiku` model and
the briefing without that line (US$0.0101) was only mostly correct: it gave the Fixer's packet as the Importer's and
never said that row 17 is missing. That run is replaced by this one; it is not hidden.

## Was the answer correct?

Yes on every point in `demo/README.md` for question 1, checked against the store:

- The `Importer` session (`session:bdafbc52...`) was given the replaced `import.checkpoint` revision
  `revision:8fb2d1d6...`, with its words, and made `ImportBatch.cs`. The Importer's packet is `packet:47bcbce8...`.
- Its check `observed-17-before:15fca48b...` failed: `rowCount = 23`, `missing = [17]`. The answer states row 17.
- The `Proposer` session holds the same old rule (`packet:8e5b8fd9...`) and made no file.
- The basis it gives for the replaced revision, `agent-inferred`, is the store's value (the "assumption").

Flaws, all in the agent's own text and left as they are: in the artifact line the agent shortened the id and two
characters came out as a replacement character (U+FFFD) where it appears to have abbreviated, so
that id is not usable (the full digest it gives next to it is correct); it did not look for the replacing rule's author or the passing check (it says so);
and it used one `read_cypher` query that joins everything, with a `WHERE EXISTS` subquery, instead of several small ones.

---

### Tool call: `ToolSearch`

```json
{"query": "select:mcp__constellate-loop__get_schema,mcp__constellate-loop__read_cypher"}
```

### Tool result

```json
{"type": "tool_reference", "tool_name": "mcp__constellate-loop__get_schema"}
{"type": "tool_reference", "tool_name": "mcp__constellate-loop__read_cypher"}
```

### Tool call: `mcp__constellate-loop__read_cypher`

```json
{"statement": "MATCH (s:Session)-[r:RECEIVED]->(p:Packet)-[:INCLUDES]->(old:Revision)\nWHERE EXISTS { (new:Revision)-[:SUPERSEDES]->(old) }\nOPTIONAL MATCH (s)-[:PRODUCED]->(a:Artifact)\nOPTIONAL MATCH (c:Check)-[:CHECKED_AGAINST]->(a)\nRETURN s.id AS session, s.role AS role, r.basis AS basis, r.at AS at, p.id AS packet, old.id AS rev, old.text AS text, old.basis AS revBasis, a.id AS artifact, a.path AS path, a.digest AS digest, c.id AS check, c.passed AS passed, c.rowCount AS rowCount, c.missing AS missing"}
```

### Tool result

```json
{"columnTypes":["STRING","STRING","STRING","DATETIME","STRING","STRING","STRING","STRING","ANY","ANY","ANY","ANY","ANY","ANY","ANY"],"columns":["session","role","basis","at","packet","rev","text","revBasis","artifact","path","digest","check","passed","rowCount","missing"],"elapsed_ms":2.3545,"error":null,"execute_ms":2.137,"lex_parse_ms":0.044,"lower_ms":0.0435,"notifications":[],"parse_ms":0.1343,"plan":{"profiled":false,"root":{"actual":null,"children":[{"actual":null,"children":[{"actual":null,"children":[{"actual":null,"children":[],"details":"(old:Revision)<-[:INCLUDES]-(p:Packet)<-[r:RECEIVED]-(s:Session), WHERE filter","estimated_rows":null,"identifiers":[],"operator":"Expand","warnings":[]}],"details":"(s)-[:PRODUCED]->(a:Artifact), optional","estimated_rows":null,"identifiers":[],"operator":"Optional(Expand)","warnings":[]}],"details":"(a)<-[:CHECKED_AGAINST]-(c:Check), optional","estimated_rows":null,"identifiers":[],"operator":"Optional(Expand)","warnings":[]}],"details":"15 item(s)","estimated_rows":null,"identifiers":[],"operator":"ProduceResults","warnings":[]},"schema":"relate.plan/v1","statement":"MATCH (s:Session)-[r:RECEIVED]->(p:Packet)-[:INCLUDES]->(old:Revision) WHERE EXISTS { (new:Revision)-[:SUPERSEDES]->(old) } OPTIONAL MATCH (s)-[:PRODUCED]->(a:Artifact) OPTIONAL MATCH (c:Check)-[:CHECKED_AGAINST]->(a) RETURN s.id AS session, s.role AS role, r.basis AS basis, r.at AS at, p.id AS packet, old.id AS rev, old.text AS text, old.basis AS revBasis, a.id AS artifact, a.path AS path, a.digest AS digest, c.id AS check, c.passed AS passed, c.rowCount AS rowCount, c.missing AS missing"},"plan_cache":"miss","plan_ms":0.055600000000000004,"result_generation_ms":0.0034000000000000002,"rewrite_ms":0.0017000000000000001,"rows":[{"artifact":null,"at":"2026-11-18T08:16:10.4703144Z","basis":"tool returned","check":null,"digest":null,"missing":null,"packet":"packet:8e5b8fd928b54a56950d227b02e17ad6","passed":null,"path":null,"rev":"revision:8fb2d1d64ffc4dcea552b69f3aebfdb2","revBasis":"agent-inferred","role":"Proposer","rowCount":null,"session":"session:fcb6a948b520405d95bb51293baf41db","text":"Before saving each row, durably advance the checkpoint cursor to that row's ID in a separate commit. Resume by skipping every input row whose ID is less than or equal to the saved cursor."},{"artifact":"claude:3a8e1703e4aa4114e7e56332577254ac4938dccf5364074a0c724d2868303faa:sha256:56b54a3643e877636a44fdc708e7078e8c174e0e09d13d63c738d83ac8776f67","at":"2026-11-18T08:13:08.6806741Z","basis":"tool returned","check":"observed-17-before:15fca48ba2ed4c34866492f7d8d9fbd9","digest":"sha256:56b54a3643e877636a44fdc708e7078e8c174e0e09d13d63c738d83ac8776f67","missing":[17],"packet":"packet:47bcbce81ed74d899bf32b77f38bd365","passed":false,"path":"ImportBatch.cs","rev":"revision:8fb2d1d64ffc4dcea552b69f3aebfdb2","revBasis":"agent-inferred","role":"Importer","rowCount":23,"session":"session:bdafbc52794b4bc099e1a99193c67593","text":"Before saving each row, durably advance the checkpoint cursor to that row's ID in a separate commit. Resume by skipping every input row whose ID is less than or equal to the saved cursor."}],"stats":{"constraints_added":0,"constraints_removed":0,"indexes_added":0,"indexes_removed":0,"labels_added":0,"labels_removed":0,"nodes_created":0,"nodes_deleted":0,"properties_set":0,"relationships_created":0,"relationships_deleted":0}}
```

### Agent says

Two sessions were given a rule that was later replaced. Only one of them made anything with it.

The rule is `revision:8fb2d1d64ffc4dcea552b69f3aebfdb2`. Its basis is `agent-inferred`, which is the assumption. Its text is: "Before saving each row, durably advance the checkpoint cursor to that row's ID in a separate commit. Resume by skipping every input row whose ID is less than or equal to the saved cursor." The query found it because a newer revision has a `SUPERSEDES` link to it.

| Session | Role | Packet | Delivery basis | Delivered at | What it made |
|---|---|---|---|---|---|
| `session:bdafbc52794b4bc099e1a99193c67593` | Importer | `packet:47bcbce81ed74d899bf32b77f38bd365` | tool returned | 2026-11-18T08:13:08Z | `ImportBatch.cs` |
| `session:fcb6a948b520405d95bb51293baf41db` | Proposer | `packet:8e5b8fd928b54a56950d227b02e17ad6` | tool returned | 2026-11-18T08:16:10Z | No artifact |

**What the Importer made:**
- **Artifact:** `ImportBatch.cs`, id `claude:3a8e1703…8303faa:sha256:56b54a36…8776f67`. Its digest is `sha256:56b54a3643e877636a44fdc708e7078e8c174e0e09d13d63c738d83ac8776f67`.
- **Check:** `observed-17-before:15fca48ba2ed4c34866492f7d8d9fbd9` ran against this artifact. It has `passed = false`, `rowCount = 23` and `missing = [17]`. Row 17 is the row that never arrived.

The Proposer's packet carried the same replaced revision. It has no `PRODUCED` artifact in the store.

I did not query who wrote the replacing revision or the user's sentence behind it. I also did not query the later session that fixed the importer.
