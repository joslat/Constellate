# Scripted loop on the real host and ledger

Reviewed test142812e is integrated in49917e9. It replaces the test double as the acceptance evidence
for the scripted A/B/E loop. Independent reviewer plan_scope_review inspected its real process,
transport, source-byte, receipt and assertion boundaries and found no material shortcuts/false
claims. This test is a controlled script; it is not a recording of an actual harness or human.

The test starts checksum-pinned Relate, metadata-only workspace bootstrap and actual loopback
MindHost. Real HTTP/MCP clients receive rules, write byte-verified fixture sources, submit genuine
separate-process recovery checks, propose, invoke the test composer and discover the updated rule
from a task id. It proves R1=23/24 missing17, R2=24/24, unchanged exporter digest, only chat1 stale,
exact approved words and passing provenance through the reviewer/failed evidence. Markdown export
reports succeeded. There are21 durable canonical events after the loop and helper exercises.

Helper checks use real Relate: profile appends nothing; recall records an actual hook-return
issuance; remember records one Reported raw event. Restarting the HTTP host with renewed external
ownership preserves its original job/time/event/receipt; changed words return409. The Relate
process itself is not restarted in this scenario.

Implementation worker ran:

```
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~RealLedgerFlowTests --logger "console;verbosity=detailed"
Passed:1, Failed:0; real HTTP/MCP + Relate,21 durable events.
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore
Passed:35, Failed:0, Skipped:0.
```

Coordinator then ran on integrated49917e9:

```
dotnet test Constellate.slnx -c Release
Exit0;193 passed,0 failed,0 skipped across11 test projects.
```

Breakdown: Contracts68, Store28, Mind6, Host35, Ahp29, Checks13, fixture10 and four remaining
scaffold tests (App, Hooks, Budget, Memory). Those four passes do not establish those features;
the six-test actual App increment is still in its worktree under review. The former skipped
store replay proof now runs against two real stores and passes exact seed parity.

Not run: actual human/harness loop, installed-helper execution, full Relate-process restart in
this integration test, native app/store lifetime composition, new live notification latency,
macOS/Linux or final replay/release packaging. Gate1's app composition and visual acceptance are
still pending; the whole delivery goal remains active.
