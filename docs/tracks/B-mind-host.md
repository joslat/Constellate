# Track B — Mind host

Build authority: P1-P9 is approved and autonomous build decisions are delegated; see [build-authority.md](../build-authority.md). Coordinate cross-boundary amendments with the integration owner and review them; no repeated user approval is required.

Status: core host, actual first live loop, worktree and hand-over backends are accepted in their
recorded scopes. Full portable B7/startup repeatability remains open. After G1/G2+A7 through2b05add,
[G3 Host memory indexing](B-memory-indexing.md) is accepted after current Host355/G47/build/replay
and both final audits; production App search is next G4/D8.
Current package defaults memory off and keeps model work outside ledger approval. Use the existing
Host worktree on track/interaction-memory-host, preserving its old branch/evidence. Earlier full
and focused test counts remain tied to their recorded source, not a new whole-host claim.
Follow [execution-rules.md](../execution-rules.md), including independent correctness/design review,
and use [track-increments.md](../track-increments.md) to bound the active milestone slice.

## Goal and ownership

Own src/Constellate.Mind/, src/Constellate.Mind.Host/, tests/Constellate.Mind.Tests/ and
tests/Constellate.Mind.Host.Tests/. Keep propose, approve and packet logic without input/output in
Mind; put local MCP and HTTP transport in Mind.Host, with the C# MCP SDK.

Implement read_decision, list_decisions, read_evidence, propose_revision, POST /checks and
POST /events, then the three AgentMemory-shaped calls profile, recall and remember. Start against
an in-memory test double behind IMindStore; it is not another database or a production store.
Replace it with A's store when A is ready. The host remains the only writer.

## Contracts

Read all five: SceneEvent.cs, Ledger.md/schema.cypher plus demo/seed.cypher, IMindStore.cs,
Tools.md, and demo/checkpoint-story.events.jsonl. The ten-operation port includes the needed reads.
Coordinate amendments through the integration owner under standing authority; do not bypass the port.
An existing rule stays unchanged while an agent's proposal waits. On an empty key a proposal stands
as an assumption. Only the composer can approve, and the user's exact recorded sentence becomes
the text. There is no agent approval tool. Record what was delivered, not a claim the model used it.

## Done and tests

Done, exactly as the build plan defines it: a scripted client walks steps 1 to 8 against the host
with no harness and no window. It must exercise the real MCP/HTTP surface, not just call domain
methods: R1 delivered to chat-1; independent summary delivered to chat-2; the failed artifact check;
chat-3's proposal and unchanged head; composer approval and its exact words; stale chat-1; fresh
chat-4 receiving R2; and the passing check with provenance back to the sentence.

Test packets and delivery bases, the empty-key assumption branch, refusal of agent approval,
wrong workspace/session claims, approved error/receipt behavior and retry conflicts. Check the
AgentMemory helper's actual AM-CODING/1 needs before claiming compatibility; list untested fields.

Run from the root:

```powershell
dotnet test tests/Constellate.Mind.Tests/Constellate.Mind.Tests.csproj -c Release
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release
```

Report every command and output, what did not run, plus exact host startup commands and storage
locations for the end-of-day README session. Tests ship with the code they cover.

## Leave alone

Leave Contracts, Store.Relate, every recorder, App, Checks, Budget, Memory and their tests alone.
Also leave fixture/, demo/, docs/design/, README.md, LICENSE and other briefs alone. Coordinate needed contract amendments with the integration owner and review them before use. Read reference projects without writing, building or running.

## Read before you start

Resolve reference roots through references.local.md; report a missing index and proceed.
Read AGENTS.md and the design's build-plan.md, using-relate.md and application.md first.

- AgentMemory: src/AgentMemory.McpServer/ — learn C# MCP tool registration, transport boundaries and scoped reads.
- AgentMemory: tools/AgentMemory.McpHost/Coding/CodingApi.cs and CodingHost.cs — learn one dispatcher behind MCP and HTTP.
- AgentMemory: tools/AgentMemory.McpHost/Coding/CodingToolDefinitions.cs — learn explicit argument schemas and side-effect descriptions; do not import its approval-related tools.
- AgentMemory: tools/AgentMemory.McpHost/Coding/CodingRecallReceipt.cs and CodingEvidence.cs — learn receipt and evidence shapes without claiming their compatibility is already measured.
- AgentMemory: docs/coding-contract.md — learn the AM-CODING/1 wire and receipt requirements the helper really expects.
- AgentMemory: docs/coding-service.md — learn setup and readiness; do not adopt one database per project on Relate.
