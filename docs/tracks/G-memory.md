# Track G - Memory layer

Build authority: P1-P9 is approved and autonomous build decisions are delegated; see [build-authority.md](../build-authority.md). Coordinate cross-boundary amendments with the integration owner and review them; no repeated user approval is required.

Status: G1-G4 and A7 coexistence are accepted on bounded Windows/headless scope. G4/D8 adds current
App462/build/replay/442pins and one actual local-provider question through App controls, with exact
source/provenance, read-only/history behavior, unchanged ledger/heads and positive cleanup. Both
final audits accept the cohort; see [the review](../reviews/2026-11-19-memory-search.md). Worktrees
stay preserved. Native/manual/portable/release and general recall quality remain outside acceptance. Follow
[track-increments.md](../track-increments.md) and [execution-rules.md](../execution-rules.md).

## Goal and ownership

Own src/Constellate.Memory/ and tests/Constellate.Memory.Tests/. Use AgentMemory as a NuGet
package on the same Relate store to index turns and answer recall behind ask the mind.
B owns host integration and D owns the search/composer UI. The coordinator wires their calls.
No project file references a reference repository; no second production database is introduced.

The ledger is the record and memory is a rebuildable index. The host records an Interaction,
then passes the same turn text and identity to the memory layer through the approved integration.
An indexing failure must not change the user's rule or turn a ledger result into a fabricated
success. The ledger never depends on a model or memory recall to commit a rule.

## Contracts

Read src/Constellate.Contracts/SceneEvent.cs, Ledger.md, schema.cypher, IMindStore.cs and Tools.md,
plus demo/seed.cypher and demo/checkpoint-story.events.jsonl. Preserve interaction identities,
exact recorded text, workspace/session scope and observation basis. Coordinate contract amendments and review them under the standing build authority. Use B's authorized host path; G does not create an alternate ledger writer.

The embedding-provider choice is delegated to the coordinator. Inspect available providers,
record the chosen source/dimensions and evidence, and prefer a verified local option when practical.
Do not introduce key-dependent replay or claim recall quality from a storage-only check. The lab's hash embeddings prove a storage/search path, not recall
quality or a production embedding choice.

## Per-gate steps and exclusions

1. No memory-layer implementation is required for Gate 1 on 20 November or Gate 2 on 27 November
   2026. Keep the checkpoint loop independent of G.
2. After Gate 2 and earlier ordered additions, confirm the approved embedding source and verify
   AgentMemory's required storage/search path on the existing served Relate database. Preserve
   separate ledger and memory labels and the single host-owned writing process.
3. Index recorded turns with the source Interaction identity, then integrate recall through B/D.
   Repeated indexing and retry behavior must follow approved identity semantics. Make failures
   visible without rewriting ledger history or claiming an index was updated when it was not.
4. Demonstrate the rule-stating turn through ask the mind and verify rebuilding the index from
   retained ledger turns under the approved retention policy. Keep the result's source traceable.

Exclude preferences/facts learned by model extraction, analytics/GDS, AgentMemory's coding
service database-per-project policy, multi-store query bridging and new long-transcript capture.
The memory layer is a Should and is cut at its documented position if needed. Freeze is 4 December;
do not start this addition after freeze or report cut scope as implemented.

## Done and tests

Whole-track done is the build-plan condition: a question typed in the search box returns the turn
where the user stated the rule. Record the query, actual returned Interaction/source identity and
exact words, through the integrated UI/host path with the approved embedding source. A hash-only
lab result or service-resolution smoke test does not establish this acceptance.

Test idempotent indexing and failure visibility, source/text identity, rebuild behavior, scoped
recall, missing-index/unavailable-provider behavior and coexistence with ledger queries on real
Relate. Verify that removing the memory projection leaves the ledger and headline queries intact.
Do not infer recall quality from storage success; use bounded source-backed cases for this story.

The existing project test command, from the root, is:

```powershell
dotnet test tests/Constellate.Memory.Tests/Constellate.Memory.Tests.csproj -c Release
```

It currently has47 accepted behavioral cases. Supply exact App integration/provider configuration and
verification commands after the provider is chosen/verified and the feature exists. Report output,
unrun checks, provider requirements and store locations to the coordinator and README session.

## Leave alone

Leave every other src/ and tests/ folder, fixture/, demo/, tools/relate/, docs/design/, README.md,
LICENSE and other briefs alone. B/D own host/UI changes; A owns store infrastructure. Never change
contracts or seed/story data outside the coordinator's documented amendment/review process. Reference projects remain read only.

## Read before you start

Resolve reference roots through references.local.md; report a missing index/path and proceed.
Read AGENTS.md, build-plan.md and using-relate.md first, then the approved contracts and execution
rules. Read this repository's lab/09-agentmemory-on-relate/README.md for measured compatibility
and the limits of the thirteen-step storage/search check.

- AgentMemory: README.md - learn the library's supported memory features and package boundaries; keep Constellate's ledger separate.
- AgentMemory: docs/getting-started.md - learn registration, embedding-source configuration and the ordinary library calls without running the reference project.
- AgentMemory: docs/schema.md - learn memory labels, indexes and source identities so coexistence with the ledger is explicit.
