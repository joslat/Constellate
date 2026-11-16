# Authenticated evidence response observations

`MindHost.EvidenceReads` exposes a fresh read-only snapshot of successful MCP `read_evidence`
response construction in this host instance. It is an application-owned observation surface,
not an agent tool, registration request, network audit endpoint or new store operation.

The existing authentication and tool authorization run before argument validation and the store
read. After `ReadEvidenceAsync` returns and the normal MCP result has been constructed, the host
checks cancellation and validates the requested/returned Check identity and Artifact identifier.
Only then can it append a fact. Missing results, failed reads, response serialization failure,
cancelled requests and invalid/mismatched returned identities supply no successful proof. A bad
returned identity does not change the existing tool response policy; it is simply unavailable as
verification evidence. Caller metadata cannot select the authenticated workspace or session.

Each immutable fact contains a local ordinal, the authenticated workspace/session, requested and
returned Check IDs, returned Artifact ID, nullable verdict, actual host observation time and fixed
`ResponseBuilt = true`. It retains no arguments, evidence body, source, path, digest, commit, words,
exception, bearer or arbitrary metadata. The ordinal orders these host observations only; it is
neither a ledger sequence nor a native tool-call ID. Repeated successful calls are separate facts.

Snapshots copy the retained list into a read-only collection; callers cannot modify the host's
observations, and an old snapshot does not change when later reads arrive. At most128 facts are
retained. The next eligible fact latches `Overflowed = true` and `Available = false`, without
eviction, further collection or any change to tool responses. `Available` describes bounded
observation coverage, not whether a read occurred. There are no callbacks under collection locks.
HTTP `/tools/read_evidence` and other MCP tools are deliberately outside this MCP-only proof.

These facts establish a completed authenticated host read and a constructed MCP success response.
They do not establish HTTP/stdout delivery, bridge receipt, SDK completion, model receipt,
understanding or causal use. They remain inspectable after host disposal but exist only in memory;
process restart loses them. No ledger, outbox, packet, delivery, proposal or approval is created.
A future saved-run audit needs a separately reviewed durable observation contract. The separate
C follow-up must correlate actual native tool results before the App can claim the Proposer read
the exact failed check; this B increment alone does not close that requirement.

## Verification and review boundary

Baseline47829f5; four-path source/test/component-document candidate, uncommitted and awaiting
independent correctness/design reviews. No actual Copilot SDK/runtime/auth/model, model-produced
source, native UI or reference execution ran. Existing Host integration tests do run their owned
Relate/HTTP/MCP children and controlled fixture. Transitive build restore downloaded the pinned
CLI artifact but did not execute it. A missing-assets restore failure and a test-fixture visibility
compile error are setup corrections, excluded from product failing-first evidence.

```powershell
dotnet restore tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj --ignore-failed-sources
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~EvidenceReadObservationTests --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Restore exits0. Before wiring, the focused suite reports6 failed/9 passed/0 skipped: missing success,
retention and overflow observations. After wiring it reports15 passed/0 failed/0 skipped, exit0,
855ms test duration (6.7seconds command). The full Host suite reports84 passed/0 failed/0 skipped,
exit0,4seconds test duration (8.7seconds command), comprising69 existing cases and15 new cases.
Coverage includes actual MCP authentication, caller-field rejection, nullable verdicts, invalid
and failing results, response construction failure, cancellation followed by a successful late
store result, transport scope, overflow, immutable snapshots, disposal retention and privacy.
