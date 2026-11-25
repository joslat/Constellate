# Same-store memory foundation (G1/G2)

This component is a rebuildable conversation/message index over the caller's existing Relate
driver and `neo4j` database. It does not start Relate, own that driver, commit ledger events,
extract facts/preferences or issue approved-rule packets. The embedding generator is also borrowed.
Host/App production integration and whole-track Ask-the-mind acceptance remain later work.

## API and trust

`RelateMemoryIndex.OpenAsync(driver, workspace, profile, embeddings, ct, clock)` creates one
component owned by the sole Host instance. `IndexAsync(RecordedEvent, ct)` indexes a recognized
Applied Interaction. `RepairAsync(orderedCanonicalRecords, ct)` restores missing messages under
the same profile. `SearchAsync(query, limit, ct)` returns exact source turns and similarity values,
not truth/confidence or task-success assertions. Search limit is 1–32.

The caller establishes canonical authority, supplies records in sequence order and keeps one
component instance per workspace; passing an arbitrary public RecordedEvent does not grant trust.
Repair snapshots its supplied page and rejects non-increasing sequence order. Operations serialize,
retain their original asynchronous tasks and recheck caller/owner cancellation before accepting
success. Shutdown publishes one retained close task before cancellation, joins all original work,
then closes component-owned services. A throwing cancellation callback is reported after settlement.
There is no hard wall-clock guarantee for driver/OS settlement; caller resources close afterwards.

Only recognized Applied TurnEnded/InputAnswered Interaction captures qualify. Raw helper remember,
raw native observations and other event kinds do not become turns. Current approval payload grammar
requires full Interaction fields; an existing reference is not a second turn. Invalid source/receipt
shape fails closed. The same Interaction ID/text/author/time in a later canonical reference preserves
the original source context. Changed content/scope or changed context at the same sequence conflicts.
The caller must not supply a later reference before the retained first canonical capture.

## Durable identity

Published AgentMemory.Neo4j/Core 2.3.1 (MIT) provide unchanged repositories/bootstrap. A fresh
INeo4jTransactionRunner borrows the existing driver; no internal factory is invoked by this path.
Explicit transactions prevent implicit callback retries after uncertain writes. Read operations
roll back; writes commit once. An uncertain write is not resent internally: explicit retry first
reads the original ID and confirms the persisted source before returning AlreadyIndexed.

Message.id is exactly Interaction.id; content, role and timestamp retain text, author and time.
The library's session/conversation IDs use a technical SHA-256 workspace partition with the prefix
`constellate-memory-v1-`. This is not a ledger Session. Source metadata preserves actual nullable
Session, workspace, Interaction ID/text/author/time, first source ID/sequence/receipt ID/kind/Harness/
How/event time, embedding profile and indexing time. No missing session becomes a coding session.
Authored Inferred source observations retain that basis.

Both Message.Metadata and Conversation.Metadata contain a versioned JSON string under
`constellate.memory.v1`, supported by the published package's serialization/readback. Conversation
metadata is the workspace/profile manifest. Message readback validates all required provenance,
native message properties and the literal profile. Unknown/corrupt metadata requires explicit repair.
Every durable metadata member is explicitly JSON-required, including Session whose null value is
valid but whose absence is unreported. Approval event time must not precede its Interaction time.
Same-sequence retries require exact timestamp offsets as well as instants and other source fields;
genuinely later recognized references may express that same Interaction instant in another offset,
without replacing the original capture/context.

Before library bootstrap, fixed read-only schema/metadata queries inspect existing vector-index
dimensions and up to 10,000 embedded Message profiles. An unsupported/unknown shape or incompatible
dimension/profile refuses startup, without deleting/replacing indexes or vectors. Library bootstrap
also keeps dimension validation enabled. Missing manifest with surviving scoped messages refuses
automatic repair. A changed provider/model/dimensions/digest requires an explicitly reviewed rebuild;
no destructive/model-changing migration is implemented. Same-profile repair only restores missing
messages from canonical records. No arbitrary graph deletion API is exposed.

## Local provider

`OllamaMemoryEmbeddings` accepts an HTTP loopback origin. The production handler disables proxies,
redirects and decompression. It requests bounded `/api/tags` metadata, checks the reported model name
and expected digest, then posts only `/api/embed` with exact inputs, `truncate:false`, `keep_alive:0`.
There is no generation route, cloud fallback or automatic retry. A digest observation is not proof
of executing weights. Source metadata retains configured profile facts, not an invented attestation.

Selected profile: bge-m3:latest, 1024 dimensions, expected digest
7907646426070047a77226ac3e684fbbe8410524f7b4a74d02837e43f2146bab.
Bounds: 1–8 texts per provider call, 65,536 UTF-8 bytes per text, 2 MiB per response, depth32,
configured request deadline up to two minutes (default60s). Duplicate JSON properties, unavailable/
wrong identity, model/shape mismatch and nonfinite vectors fail visibly. Oversized model inputs are
not truncated; provider refusal leaves the committed ledger unchanged. Replay needs no provider.

Routine tests use controlled HTTP and embeddings only, alongside owned real Relate fixtures. Actual
local bge-m3 semantic source selection is deferred until source/evidence reviews. No account, cloud,
model-generation, native UI or reference-project execution occurs in these tests.

## Verification and limitations

First build attempts v1/v2 failed before compilation because sandbox access to user NuGet.Config was
denied. Build v3 used a private child profile, completed SDK first-use/workload checking and compiled
with zero warnings/errors. Later ordinary runs use the authorized installed NuGet cache. Test v1/v2
were compile/analyzer failures only. Original tests-v3:34 passed/4 failed/38 in25s; three fixtures
expected rejection at Search although malformed enum metadata already refused Open, and the authored
trace fixture used a nonexistent check ID. Those expectations were corrected; they are not production
regressions or evidence of a product fix. Original logs/TRX/exits remain ignored local evidence.

Original final-v1:40/0/0 in24s, build0 warnings/errors. A later concrete regression removed the stored
embedding after an actual successful index: unchanged code incorrectly returned AlreadyIndexed.
The focused missing-vector-red run was0/1 (no exception), then a shared vector shape/finite guard
was added to stored readback and generated/provider output. Missing/corrupt existing vectors now
require explicit repair, without changing ledger facts or automatically replacing embeddings.

Final-v2 original51977:41 passed/0 failed/0 skipped in25s; Release component build0 warnings/errors
in0.92s; exit0. All source/test/note hashes match before/after that original. This paragraph is a
declared note-only substitution after terminal; no code/test bytes changed. Commands:

```
dotnet build src/Constellate.Memory/Constellate.Memory.csproj -c Release --no-restore
dotnet test tests/Constellate.Memory.Tests/Constellate.Memory.Tests.csproj -c Release --no-restore --logger "trx;LogFileName=memory.trx" --results-directory .relate/memory/final-v2 --blame-hang-timeout 5m
```

Owned real Relate fixtures positively close their child after each case. Tests include metadata
readback/reopen, exact first source and nullable Session, scope/raw rejection, corrupt metadata/index/
profile refusal, same-profile repair, actual authored story stale/trace preservation after memory
removal, real commit followed by controlled lost acknowledgement, no-resend retry, and cancellation/
shutdown joins. Provider tests use controlled transports only; actual local qualification is pending.

The same final audits then required explicit member presence, approval chronology and same-sequence
exact offsets. Metadata-review-red-v1 original37233 retained six genuine failures (0 passed/6 failed,
all missing expected refusal) against unchanged v1 production. JsonRequired metadata properties,
the narrow approval time guard and exact-offset source comparison repair these findings. The v1
freeze/source archive and integrated Root41 result remain pre-repair evidence.

Repaired final-v3-metadata original91358:47 passed/0 failed/0 skipped in43s; Release component build
0 warnings/errors in1.36s; exit0. All run source hashes match before/after; this terminal-result
paragraph and the preceding line-wrap typo correction are declared note-only substitutions.
The same test command above used results directory `.relate/memory/final-v3-metadata`.

Exact current scope/pins, terminal TRX/log/exit hashes and prior evidence are recorded in ignored
memory review freezes. No claim of G3/A7/D8 integration, general recall quality or portable
platform acceptance follows from this component gate.

## Reference consultation / reuse disclosure

Read-only AgentMemory reference consultation: README.md, docs/getting-started.md (ordinary package/
provider registration only), docs/schema.md, LICENSING.md and LICENSE; ordinary public models/options/
service and repository interfaces; Neo4j infrastructure ServiceCollectionExtensions, Neo4jOptions,
driver/session factory interfaces and implementations, INeo4jTransactionRunner/Neo4jTransactionRunner,
SchemaBootstrapper/MigrationRunner; Neo4jMessageRepository, Neo4jConversationRepository,
Neo4jRecordMapper, MessageQueries, ConversationQueries and the fixed schema-dimension query.
Ordinary AgentMemory Abstractions/Core/Neo4j are MIT. No reference file/source was copied, built,
executed or modified; no external project reference exists. The fresh adapter uses published APIs.
Excluded spec/extensibility/pack implementations were not used. Root owns shared docs/reuse.md.
Own lab09 was read as Linux storage compatibility evidence, not production embedding/quality proof.

## Bounded schema-startup recovery (25 November 2026)

An acknowledged schema transaction can become outdated when the sole Host commits a canonical
event during index opening. A native regression gates the first actual constraint statement,
commits one real ledger event, and preserves the complete canonical page and exact receipt/words.
Opening performs no embedding/provider call.

Only the pinned AgentMemory2.3.1 bootstrap may be attempted a second time after exact typed
Neo.TransientError.Transaction.Outdated. That configured bootstrap was independently audited:
additive schema, guarded migrations, completed-version skipping and fresh missing/legacy-key
backfills support replay under sole-writer ownership. It is not DDL-only. Reaudit on package or
bootstrap-option changes. Full compatibility inspection runs before each attempt and before
manifest creation, so a newer incompatible profile still requires explicit rebuild. Manifest
upsert/readback, embeddings, indexing and canonical operations remain outside recovery.

Generic explicit transactions retain their no-implicit-retry behavior. Uncertain IO/acknowledgement
loss, other errors, cancellation and a second rejection escape. No automatic destructive rebuild,
provider resend or canonical replay is introduced. The original Ubuntu App exception was collapsed
into Unavailable and remains unconfirmed; the native controlled race does not retrospectively
identify it. Focused evidence and component status are in
[the current qualification review](../../docs/reviews/2026-11-25-linux-native-followup.md).
