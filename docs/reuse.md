# Reuse disclosure

Build-start session, 15 November 2026. No file or source implementation was copied or closely
adapted from a reference project. Constellate's skeleton, test code and contract drafts were written
fresh from its design. The sole copied file is demo/seed.cypher, copied byte for byte from this
repository's lab/09-agentmemory-on-relate/seed.cypher as requested; it is not a reference-project import.

## Read-only reference consultation

| Project / files consulted | Licence or status | What was learned; what changed |
|---|---|---|
| AgentMemory: AGENTS.md, Directory.Build.props, global.json, AgentMemory.slnx, .github/workflows/ci.yml | MIT under its root LICENSE and LICENSING.md map | Shared build settings, SDK pin and restore/build/test ordering; a fresh net10.0-only skeleton and three-OS CI were written, with warnings as errors also in tests. |
| AgentMemory: src/AgentMemory.Neo4j/Infrastructure/{Neo4jDriverFactory,Neo4jSessionFactory,Neo4jTransactionRunner,SchemaBootstrapper,MigrationRunner}.cs and Schema/Migrations/0005_fact_merge_key.cypher | MIT | Driver/session ownership, transaction boundaries and idempotent schema structure; no storage implementation was imported or built. |
| AgentMemory: src/AgentMemory.McpServer/Tools/ConversationTools.cs, tools/AgentMemory.McpHost/Coding/CodingToolDefinitions.cs, docs/coding-contract.md | MIT | Explicit tool schemas and documented receipts/errors; Constellate's draft follows its own six operations and leaves wire choices OPEN. |
| DemoBrain: docs/TRACE-FORMAT.md, src/DemoBrain.Engine/Model/VisualizationEvents.cs, src/DemoBrain.Engine/Scenarios/ScenarioScript.cs, src/DemoBrain.Tracing/TraceReplay.cs, and JSON-line write locations in TraceStore.cs | Private reference; no root licence file | A data-only event stream and replay approach; no source copied, no dependency added, no private file included. Constellate keeps its own SceneEvent shape and must not silently discard bad events. |

The existing lab test used AgentMemory 2.3.1 and Neo4j.Driver 6.3.0 from NuGet unchanged. The new
replay acceptance test references Neo4j.Driver 6.3.0; test infrastructure uses xunit 2.9.3,
xunit.runner.visualstudio 3.1.4 and Microsoft.NET.Test.Sdk 17.14.1. No reference-project path appears
in a project file. AgentEval is only named in the future track E brief; no package or code from it
was added today. Relate 1.0.1's Windows binary was downloaded for the preflight and checksum-verified;
the binary and its test databases are local ignored files.

No reference repository was written to, built, run or had its Git state changed. The design wins
over reference patterns: one served Relate database, Constellate's ledger vocabulary, exact composer
words, no agent approval tool, no models in the ledger write path, and authored data labelled as such.

## Taken

None. No reference file is proposed for import. Any later copied or closely adapted file needs an
entry naming its project, source path, licence and changes in the same change.

## 16 November: read-only contract analysis

The tool-contract reviewer also read AgentMemory's coding-service client sources:
Client/CodingTurnHook.cs, CodingHookHttp.cs, CodingHookContext.cs and CodingSessionStartHook.cs,
plus CodingApi.cs, CodingRememberRequest.cs, the CodingWriteJob definition, coding sample templates
and docs/coding-contract.md. These MIT source files were inspected to identify the helper's actual
profile/recall/remember field and status expectations. Findings are proposals in
docs/contract-decisions-v1.md, not copied source or a verified compatibility implementation.
No reference project was written to, built, run or had Git state changed.

The same reviewer subsequently inspected CodingAnchors.cs and Client/CodingHookAnchors.cs to
verify optional recall anchors and their bounds; this remained read-only source inspection.
