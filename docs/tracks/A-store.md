# Track A — Store

Build authority: P1-P9 is approved and autonomous build decisions are delegated; see [build-authority.md](../build-authority.md). Coordinate cross-boundary amendments with the integration owner and review them; no repeated user approval is required.

Status: core ledger, actual live persistence/recovery, worktree and hand-over persistence are
accepted within their recorded scopes. Last complete Store250 is historical; later scoped checks
have separate evidence. After G1/G2 at5288ada, [A7 same-store verification](A-memory-coexistence.md)
passes2 current cases/build/replay and both final audits. Release snapshot/portable/repeatability work remains. Earlier native startup/readback
refusals remain unexplained; later passes do not establish their causes. Preserve prior worktree
state and use the new track/memory-coexistence branch in the existing Store worktree.
Follow [execution-rules.md](../execution-rules.md), including independent correctness/design review,
and use [track-increments.md](../track-increments.md) to bound the active milestone slice.

## Goal and ownership

Own src/Constellate.Store.Relate/ and tests/Constellate.Store.Relate.Tests/. Start and stop a pinned
Relate child process, apply the approved schema, implement the ten IMindStore operations and the
three fixed queries, load recorded SceneEvents, and write the approved mind to .mind/.
Runtime .relate/ and .mind/ are outputs, not permission to change another track's source.

Use Bolt with Neo4j.Driver 6.3.0. The Windows preflight passed all six driver checks and all thirteen
AgentMemory steps; see docs/build-start-report.md for commands and full output. Bind locally, use a
free port and a fresh password passed in RELATE_AUTH, wait for Bolt readiness, and stop the child on
exit. Do not delete a locked store or its engine files. Name its owner instead.

## Contracts

Read src/Constellate.Contracts/SceneEvent.cs, Ledger.md, schema.cypher, IMindStore.cs and Tools.md,
plus demo/seed.cypher and demo/checkpoint-story.events.jsonl. Coordinate amendments through the integration owner under the standing build-authority grant.
The P1-P9 schema-metadata count and query-port decisions are now part of the contract; do not
bypass them through concrete-driver access. Values travel as parameters; no model is in the ledger write path.

## Done and tests

Done, exactly as the build plan defines it: its tests pass against a real Relate binary, and
stale.cypher returns chat 1 through the interface. The result must include checkpoint-r1,
ctx-import-01, ImportBatch.cs@1 and the failed check; chat-2 and chat-3 must be excluded.

Wire the real fixture into CheckpointStoryTests before removing its Skip. Replay into an empty
isolated store and compare the story's complete graph with the seed: 23 domain nodes, 32 edges,
all properties and delivery dates. Prove the passing check's path to the user's words and the
received-revision query. Cover schema idempotence/version refusal, parameterized writes, cancelled
operations, duplicate events and child-process cleanup using the approved semantics.

Run from the root:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release
```

Report the command and output, what did not run, and the exact future startup commands and store
locations for the end-of-day README session. Tests ship with the code they cover.

## Leave alone

Leave every other src/ and tests/ folder alone, including Contracts; also fixture/, demo/,
docs/design/, README.md, LICENSE and the other track briefs. Contract changes go through the coordinator and review under the standing build authority.
Reference repositories are read only: no build, run, copied file or Git-state change there.

## Read before you start

Resolve reference roots through references.local.md; if it is missing, report that and proceed.
Read AGENTS.md and the design's build-plan.md and using-relate.md first.

- AgentMemory: src/AgentMemory.Neo4j/Infrastructure/Neo4jDriverFactory.cs and Neo4jSessionFactory.cs — learn one driver owner and short-lived sessions; keep one Relate database instead of its multi-database routing.
- AgentMemory: src/AgentMemory.Neo4j/Infrastructure/Neo4jTransactionRunner.cs — learn transaction boundaries, parameter passing and cancellation limits.
- AgentMemory: src/AgentMemory.Neo4j/Infrastructure/SchemaBootstrapper.cs and MigrationRunner.cs — learn bootstrap ordering and version checks; follow Constellate's approved schema.
- AgentMemory: src/AgentMemory.Neo4j/Schema/Migrations/ — learn numbered, idempotent schema changes without importing its labels.
- AgentMemory: src/AgentMemory.Neo4j/Queries/ — learn fixed queries kept apart from callers.
- AgentMemory: tests/AgentMemory.Tests.Integration/ — learn assertions against a real engine; Constellate's engine is Relate.
