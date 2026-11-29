# Track A: bounded idle pooled-connection recovery

29 November 2026. Both independent scope reviews accept this package under the delegated
build authority. It serves current C9 native validation; it does not advance a later phase.
The user explicitly resumed useful estimate-based work under the shared5 USD ceiling.

## Observed counterexample

Actual free Windows probe12022 used pinned Relate and Neo4j.Driver6.3.0 on one real empty
bootstrapped store. Initial default/liveness/lifetime reads passed. After360000ms without
probe-initiated calls, default pooled read failed ServiceUnavailableException while that server
remained alive; liveness0, lifetime4min and fresh-default reads succeeded. Original server14928
wait and both drains joined. Result97FE980701791FFF42A86BC2738967909A6A729A6A9136246EF2360BD5F163B9;
Root counterexample425F96820E0909BC4B37CB4AC90F2007A1CF343897524512C220580CACF4889B.
This is an ordered/empty-data comparison. It demonstrates an idle reuse weakness, not the exact
cause of M16's earlier unclassified request-ledger driver failure.

## Bounded change and ownership

Use isolated D:/cq/ri1/c, codex/relate-idle-liveness, baselinece2b780; preserve all other roots.
Track A owns only src/Constellate.Store.Relate/RelateProcess.cs and relevant Store tests.
Root explicitly owns/delegates the additional shared lab/10-relate-idle folder in this package.
Leave Contracts, fixtures/demo, other source tracks, root README and global settings unchanged.

Candidate: retain the existing production connection timeout and add only
WithConnectionLivenessCheckTimeout(TimeSpan.Zero) when constructing the production driver.
No new application read/write retry, auth change, approval bypass, connection lease, forced
reset within active transactions, normalization, timer extension or public/internal test API.
The SDK checks a pooled connection before reuse. Always-on validation adds a network round
trip; this bounded correctness/performance tradeoff is explicit. No idle-threshold guessing.
Primary API reference:
https://neo4j.com/docs/api/dotnet-driver/current/api/Neo4j.Driver.ConfigBuilder.WithConnectionLivenessCheckTimeout.html

## Shipped real regression and gate

First add only a small standalone lab console/project/README using the ACTUAL production
RelateProcess.StartAsync, RelateMindStore.OpenAsync and ReadEventsAsync. Use a fresh private
workroot, provided pinned binary, safe type/code/stage/timing output, same store/read identity
and data before/after6min. No intervening reopen, retry or query before the decisive late read.
Let the production owner handle credentials/process lifetime. Record only observable public
PID/aliveness and awaited disposal; do not invent private wait/drain facts or add reflection.
No model, mock, proxy/injection framework or configuration-mirror test.

Root runs the identical lab on baseline once. Preserve genuine RED or an honest nonrecurrence;
never retry-until-red. Only after meaningful production RED does the author add the one setting.
Root then runs the same long lab on the candidate, affected/full Store and affected Hooks checks,
with exact source/binary/result evidence and both independent correctness/design reviews.
Keep the long lab outside the ordinary solution/xUnit run, so the existing5m hang observer and
original clean-qualification command remain unchanged. Ship the explicit command with the code.
No new timers or skipped-case claims substitute for this real long regression.

The observed fixture's exact M16 cause, actual model JSON compliance, native schema06,
production07, clean qualification08, UI/human/other-platform/release acceptance remain open.
All builds, real probes, tests, Git/integration and later native admission are Root-owned.
No new paid model call is required to diagnose or verify this change.