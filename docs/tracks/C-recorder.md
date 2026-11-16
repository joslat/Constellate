# Track C - Recorder

Build authority: P1-P9 is approved and autonomous build decisions are delegated; see [build-authority.md](../build-authority.md). Coordinate cross-boundary amendments with the integration owner and review them; no repeated user approval is required.

Status: read-only AHP feasibility, hook-helper compatibility, owned SDK identity and private four-tool
catalogue are verified. The [reviewed coding foundation](../reviews/2026-11-16-coding-foundation.md)
and reviewed execution/recorder pass513 AHP tests and Hooks4; full integration passes1046. A fresh
[actual four-context preflight](../reviews/2026-11-16-four-context-preflight.md) verifies binding
and authentication for all four contexts, initial/final exact-six tool sets, every bridge/session/
runtime cleanup acknowledgement and0remaining processes/descriptors in5.19seconds. No model ran.
The [reviewed recorder/outbox](../reviews/2026-11-16-coding-recorder.md) also passes an actual fresh
6.22second no-model SDK/HTTP/Relate run:52 committed observations, four starts, four acknowledged
ends,44 raw-only events, clean receipts/drain/cleanup and correct pure app state. Owned App startup
also verifies this through the production owner in7.36seconds, including a persisted-ledger reopen.
Those readiness probes use no source callbacks, model prompt or native UI; native-tail completeness stays not reported.
Bounded execution/abort/drain and scoped native permission/inference gates are reviewed/integrated.
Five later fresh model attempts produce no source; fixed diagnostics in the latest report HTTP402
and SDK Quota/QuotaExceeded before MCP. Exact prepared MCP-name compatibility is reviewed but was
not exercised by that attempt. Further inference awaits changed availability; no old run is reused.
Actual source-tool execution, latency and the complete live story remain open.
Next follow [the production coding increment](C-live-coding-increment.md). Use a separate track/recorder worktree. Follow [track-increments.md](../track-increments.md)
and the two independent review rounds in [execution-rules.md](../execution-rules.md).

## Goal and ownership

Own src/Constellate.Recorder.Ahp/, src/Constellate.Recorder.Hooks/,
tests/Constellate.Recorder.Ahp.Tests/ and tests/Constellate.Recorder.Hooks.Tests/.
Observe real harness activity and normalize it into SceneEvents. The Agent Host client covers
sessions inside VS Code if the spike succeeds; hooks and mind tools remain the floor for every
harness. Include the Git watcher needed to identify actual file versions.

C supplies harness adapter and configuration requirements to B's constellate init implementation.
The coordinator owns checked-in root hook/MCP configuration. B owns ingestion and authorization;
A owns persistence. C never writes Relate directly or grants a rule approval.

## Contracts

Read src/Constellate.Contracts/SceneEvent.cs, Ledger.md, schema.cypher, IMindStore.cs and Tools.md,
plus demo/seed.cypher and demo/checkpoint-story.events.jsonl. Use the approved event identity,
payload, sequence, retry and observation-basis rules. Coordinate needed contract amendments under the standing build-authority grant.
Record observed facts, retain the distinction between observed/reported/inferred, and do not
reconstruct missing prompt text or model usage from guesses. Long transcripts remain in the
harness's own files; a pointer does not authorize committing their contents.

## Per-gate steps and exclusions

1. Before Gate 1, time-box the Agent Host spike to half a day. From the documented local endpoint,
   try to list sessions and receive one real chat's turns from C#. Save the exact client version,
   commands and observed output. Give the user evidence for the yes/no decision by 19 November
   2026. If the endpoint cannot supply the required observations, propose the planned hook route;
   do not spend the week building an undocumented transport workaround.
2. Establish the hook/tool floor with B. Try AgentMemory's helper against the AM-CODING-shaped
   stub and report measured compatibility. If it refuses, use the documented harness hook formats
   as the build plan allows. Preserve unrelated user configuration through B's init boundary.
3. For Gate 2 on 27 November, capture one real Copilot chat: session lifecycle, turns, tool calls,
   stops and observed file versions. Send events through the host, persist the resulting recording,
   and measure arrival latency against actual observations. Help H save the first complete live loop.
4. After Gate 2, add sub-agents/runs, worktree observations and the second harness only in the
   build plan's order and approved remaining scope. A missing capability stays not reported.

Gate 1 requires the bounded spike and route decision, not a finished live recorder. Before Gate 2,
exclude later-harness depth, terminals read from screen pixels, inferred task success, telemetry
detail beyond the approved capture surface, and later topology not yet approved in the contracts.
Freeze is 4 December; scope cuts follow the build plan and do not move a gate.

## Done and tests

Whole-track done is the build-plan condition: a real Copilot chat appears as events within a
second, and its tool calls and stops are in the file. Measure the real end-to-end path and report
the environment and result; a synthetic adapter test alone does not establish this acceptance.

Add adapter fixtures for supported input versions, lifecycle pairing, missing optional fields,
duplicate/retried input and late arrivals under the approved semantics. Cover host unavailability,
interruption, reconnect and file-version attribution without fabricating completion. Verify that
a recorder cannot turn an external InputAnswered into composer approval. Integration must preserve
replay order and avoid duplicating host-owned tool deliveries.

Existing project test commands, from the root, are:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release
```

They now cover the measured AHP/hook and owned-SDK components; see current root execution/review
records for scoped results. The public command-line recorder startup is still the read-only AHP
spike; the reviewed coding facade now supports recording and bounded model execution, and public
App headless startup is verified. Actual generated source and production workflow remain open. Supply exact live-capture commands
when implemented. Report commands and full
output, what did not run, and the active route to the coordinator and end-of-day README session.

## Leave alone

Leave every other src/ and tests/ folder, fixture/, demo/, tools/relate/, docs/design/, README.md,
LICENSE and other briefs alone. Contracts belong to the user. Root hook/MCP configuration is
coordinator-owned wiring; propose its required changes with evidence. Read reference repositories
without writing, building, running, copying files or changing Git state.

## Read before you start

Resolve reference roots through references.local.md; report a missing index or path and proceed
with available evidence. Read AGENTS.md, the design's build-plan.md, using-relate.md and
application.md, plus the approved contracts and execution rules first.

- AgentMemory: samples/CodingMemory/ - learn the existing Copilot, VS Code, Claude Code and Codex hook/MCP templates; configuration generation stays behind B's init boundary.
- AgentMemory: docs/coding-clients.md - learn which lifecycle shapes were actually observed on named client versions and which capabilities remain unverified.
- AgentMemory: docs/coding-contract.md - learn the helper's AM-CODING/1 arguments, receipts and pairing expectations before claiming compatibility.
- VS Code source: src/vs/platform/agentHost/common, node and browser - learn the published local endpoint and session-event shapes for the bounded C# spike; do not build or run the reference checkout.
