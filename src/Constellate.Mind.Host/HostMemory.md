# G3: opt-in Host Interaction indexing

The default MindHostOptions.Memory is null. That path creates no memory index, poller or provider
I/O. Normal and hand-over MCP catalogues, HTTP/helper routes, composer approvals and hook recall
semantics are unchanged. No production App option or setup is added in this backend increment.

## Ownership and trusted API

HostMemoryOptions carries the caller's IDriver, EmbeddingProfile and embedding generator. The trusted
caller must supply the same driver as its bound IMindStore; configuration is not a store lease/path
or model-use attestation. The Host creates/owns one RelateMemoryIndex. Ledger, driver and generator
remain borrowed and close after the Host. No provider implementation or account reader is created.

MindHost.Memory exposes Snapshot(), RetryAsync(ct), and SearchAsync(query, limit, ct) only in process.
No model/protocol request can configure it. Status retains confirmed IndexedThrough, last observed
sequence/time, pending canonical sequence/Interaction identity and a sanitized failure. Query matches
are null when unavailable/behind, and an empty list only for a completed empty search. Successful
matches quote exact original recorded turns; they are not approved rule Packets or Deliveries.

The background worker starts after successful HTTP bind. Initialization failure is visible without
preventing rule approval. Every startup scans canonical events from zero; already-indexed captures
are confirmed without a second embedding and missing same-profile messages can be restored. The
cursor is in process, not a second durable ledger/checkpoint. All canonical writers are covered,
including ComposerService's direct IMindStore calls. Raw helper remember never becomes Interaction
provenance, and approved-rule helper recall remains unchanged.

## Ordering, failure and source binding

One worker polls the existing canonical port and serializes with queries. Its cursor advances only
after Indexed/AlreadyIndexed/NotApplicable confirmation. Even a terminal nonempty page is followed by
a new read after embedding work: CaughtUp means an observed empty read, not a stale terminal-page
hint or a promise against later commits. Query checks the tail before and after search and reports
only that observed indexed snapshot; newly observed backlog withholds matches.

Host retains a typed first-capture map, at most 10,000 Interaction identities, built in canonical
order. Root's tiny G bridge exposes the existing pure canonical parser and exact source comparator;
this Host does not duplicate that grammar. Every returned match must equal its FIRST canonical
source, including timestamp offsets. A self-consistent Message/content/metadata alteration cannot
become an authoritative quote. Overflow/conflict/corruption is visible; nothing is dropped/deleted
or automatically migrated to another embedding profile.

Failure stops automatic acquisition and retains the immutable pending RecordedEvent. Retry invoked
while a cycle runs observes that original cycle. After settlement, an explicit Retry authorizes a
new transient-unavailability attempt for the current failure epoch; queued poll/tail wakes or earlier authorization cannot
repeat a failed acquisition or clear a newer query failure. Lost acknowledgement after actual commit
is resolved by G's original-ID readback on explicit retry, without another embedding/write.
Invalid source, conflict and rebuild-required integrity failures remain latched, including errors
classified by G during search. Retry without repair cannot report recovery. A repaired new Host can
rescan canonical history; this service does not expose destructive rebuild or administrative repair.
ObservedThrough and ObservedAt are updated as one actual-read pair. Retrying a retained pending
record does not invent a new canonical observation timestamp.

## Lifetimes

Worker, query, retry-wait and close workflows retain original tasks, published before callbacks.
Caller cancellation of a retry waiter does not replace the shared worker attempt. Query/cursor
success admission rechecks owner/caller cancellation. Host close publishes one retained task before
cancellation, preserves Handoff/HTTP cleanup, joins original memory work and disposes the owned index
before caller resources. Throwing/reentrant cancellation callbacks do not skip joins. Uncooperative
provider/driver settlement can outlast cancellation; no hard OS wall-time guarantee is made.

## Verification / preserved failures

All provider operations in this increment are controlled test doubles; real Relate and loopback HTTP
are exercised. No actual embedding provider, harness/model generation, account or native UI runs.
First Host compile original 27370 passed with zero warnings/errors. Queued-wake-red-v1 original62799
was a fixture compile assertion API error. Unchanged-production queued-wake-red-v2 original95759
then failed genuinely (0/1): an unrequested second provider call occurred after index failure. The
failure-epoch latch repairs that reviewed race; original worker/test bytes are archived with its TRX.

Focused-v1 original45232 was aborted by its unchanged five-minute inactivity guard, with zero completed
tests and the held-index case active. No product cause is inferred from the abort. Changed fixture
diagnostic43193 returned normally (0/1) at raw-helper expected202/actual404: its BaseAddress added a
second slash. Fixture URI correction and unconditional owned-signal release preserve failures instead
of hiding them during teardown. Success setup also waits for captured receipt fences, never blindly
retries a failed cycle. Focused-v2 original6320 passed all ten new cases in17s, with source pins stable.

The final full Host and unchanged G47 evidence, exact source/bridge hashes and earlier run artifacts
are retained under ignored .relate/g3 and the final review freeze. The Root-owned MemoryModels bridge
is separately pinned; it is not part of this author's Host path ownership. No external reference
project was consulted, copied, built or executed for G3. Root owns shared progress/reuse/review docs.

Pre-repair full original32791 passed Host354 (2m12s), G47 (40s) and Host build0 warnings/errors (3.60s),
with all seven source pins stable. The same final review then required sticky integrity failure and
coherent sequence/time observations. Integrity-red-v1 original12622 failed genuinely (0/2) for false
recovery after self-consistent corruption and a G-classified corrupt-provenance error remaining
CaughtUp. Observation-red-v1 failed genuinely (0/1) when a newly observed held record retained its
older empty-read timestamp. These pre-repair results/source archive remain preserved. Current
focused count is11 and expected expanded full Host count355; Root supplies the repaired full
integration gate rather than repeating the unchanged broad pool in this worktree.

Repaired author original 48605: Host Release build 0 warnings/errors (44.14 s), focused 11 passed /
0 failed / 0 skipped (19 s), exit 0. All seven source/bridge pins match before/after. This terminal
paragraph is a declared note-only substitution; code/test/bridge bytes are unchanged. Commands:

```
dotnet build src/Constellate.Mind.Host/Constellate.Mind.Host.csproj -c Release --no-restore
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~HostMemoryTests" --logger "trx;LogFileName=host.trx" --results-directory .relate/g3/final-v2-integrity --blame-hang-timeout 5m
```

Exact owner Scope and separately Root-owned bridge/evidence pins are in ignored
`.relate/g3/g3-review-freeze-v2-integrity.json`. Source remains uncommitted for the same two audits.
