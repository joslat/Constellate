# Track E — Fixture and checks

Build authority: P1-P9 is approved and autonomous build decisions are delegated; see [build-authority.md](../build-authority.md). Coordinate cross-boundary amendments with the integration owner and review them; no repeated user approval is required.

Status: reviewed/integrated38 fixture and31 Checks tests: actual interrupted/resumed processes,
exact-source runner, independent exporter prerequisites, AgentEval criteria and host receipts.
Controlled sources/canonical fixtures establish those components; actual model-generated source
and its R1/R2 measurements remain unrun. Use the existing track/fixture-and-checks worktree.
Follow [execution-rules.md](../execution-rules.md), including independent correctness/design review,
and use [track-increments.md](../track-increments.md) to bound the active milestone slice.

## Goal and ownership

Own fixture/CheckpointLab/, src/Constellate.Checks/ and tests/Constellate.Checks.Tests/.
Build the 24-row importer with the checkpoint fault, the independent summary exporter, recovery
tests, and the recorder that posts a result against the exact file version. Add behavior checks
with AgentEval as a NuGet package in week 2; no reference-project path goes in a project file.
Fixture tests belong inside fixture/CheckpointLab/ under this track's ownership.

The concrete fault is at row 17 before its write. Revision 1 saves the cursor and then writes the
row, so recovery loses row 17 and delivers 23 of 24. Revision 2 saves each row and its checkpoint
together, so recovery delivers 24 of 24 exactly once. The exporter remains the control.

## Contracts

Read SceneEvent.cs, Ledger.md/schema.cypher plus demo/seed.cypher, IMindStore.cs, Tools.md and
demo/checkpoint-story.events.jsonl. Emit CheckRecorded data through POST /checks with an Artifact
id/version and observed result; do not write Relate directly. Preserve the story's ids and graph
meaning. Missing commit/digest/timing observations are not invented. Coordinate contract amendments through the integration owner under standing authority, including
any justified replacement of illustrative fixture digests.

## Done and tests

Done, exactly as the build plan defines it: the tests fail on revision 1 and pass on revision 2,
and both results reach the store. Record both actual commands, exit codes and full outputs. A
reported pass without its file version and receipt is insufficient.

Prove interruption/restart at row 17 before the row: 23 rows with missing [17] on R1, 24 rows with
missing [] on R2, no duplicates, and unchanged exporter behavior. Tie each result to the artifact
that ran and send both to the host. In week 2, behavior checks prove that the fresh session read
the rule before editing and left the exporter alone; they do not infer this from its final prose.

Run from the root, and include the fixture's exact recovery commands once its projects exist:

```powershell
dotnet test tests/Constellate.Checks.Tests/Constellate.Checks.Tests.csproj -c Release
```

Report what did not run, and exact fixture/host startup commands and store locations to the
end-of-day README session. Tests ship with the code they cover.

## Leave alone

Leave all other src/ and tests/ folders alone, especially Contracts, Store.Relate and Mind.Host.
Leave demo/, docs/design/, README.md, LICENSE and the other briefs alone. Tests may call the host
but may not bypass it to write the ledger. Reference projects and the earlier demo kit are read
only; the kit requires the user's permission before it is run.

## Read before you start

Resolve reference roots through references.local.md; report a missing index and proceed.
Read AGENTS.md and the design's build-plan.md and using-relate.md first.

- The design folder: codex/AgentMind_Workspace_Implementation_Brief.md — learn the checkpoint story and interruption boundaries.
- The design folder: codex/AgentMind_Checkpoint_Demo.zip — inspect the kit's structure and claimed checks; do not run it without asking the user.
- AgentEval: src/AgentEval.Core/Assertions/ToolUsageAssertions.cs — learn assertions on the tools a session actually used.
- AgentEval: src/AgentEval.Core/Assertions/WorkflowAssertions.cs — learn ordering and exporter-isolation assertions for week 2.
- AgentEval: src/AgentEval.Core/Tracing/TraceRecordingAgent.cs — learn how to record the evidence for behavior checks.
- AgentEval: src/AgentEval.Core/Tracing/TraceReplayingAgent.cs — learn deterministic replay of the same behavior evidence.
