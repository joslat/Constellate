# Authenticated evidence response observations

Status: four-path Host increment accepted by both independent reviews, committed0daecc6 and
mergede060e97. Root targeted Host verification passes84/0/0, exit0; original91546 terminates.
This is host response-construction proof only. Native completion correlation and App joining follow.

MindHost.EvidenceReads returns a fresh read-only snapshot of immutable authenticated workspace/
session, requested/returned Check and Artifact IDs, nullable verdict, local ordinal/time and fixed
ResponseBuilt facts. Only authorized MCP read_evidence success after normal response construction
and cancellation/identity checks appends. HTTP tools and failed/cancelled/mismatched reads add no
proof. The128-item cap latches unavailable on overflow without eviction or tool-result/policy changes.
No callbacks under locks, public mutation, network audit endpoint, new store operation or ledger
contract is introduced. Raw arguments/results/words/messages/tokens are not retained.

Owner requirements run6 failures/9 passes before wiring, then15 focused and84 full Host tests pass
with0 failures/skips. Real loopback MCP tests cover authorization, metadata refusal, late store
success after cancellation, invalid/failed reads, scope, snapshot copies, overflow and privacy.
Setup/restore compilation failures are excluded from behavior-red evidence; a transitive build
downloads the pinned CLI but executes no Copilot runtime.

Both final reviewers close with no material findings. Correctness independently runs:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore --filter FullyQualifiedName~EvidenceReadObservationTests --logger "console;verbosity=minimal"
```

15 passed/0 failed/0 skipped, exit0,841milliseconds. Design inspects source/docs/tests and whitespace
only. Root runs the complete Host project after merge:84/0/0, exit0,4seconds test duration.
No reviewer/owner actual SDK authentication/model/model-source/native UI/reference execution runs.

Do not equate response construction with client receipt, model understanding or causal use.
C must separately validate the exact root native call/result and ordering before App accepts the
Proposer phase. These observations are in memory and cannot prove saved/restarted replay history;
durable proof remains an explicit later scope item. Actual SDK structured-content compatibility
remains unverified while quota blocks inference.
