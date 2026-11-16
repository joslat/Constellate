# Bounded execution fault diagnostics

Status: accepted by both independent reviews and integrated in246eff9;967 solution tests pass.
An actual fresh attempt reports fixed Quota/QuotaExceeded and HTTP402 facts with confirmed cleanup.
No source is generated. This increment changes diagnostics only.

## Evidence and decision

The [fourth fresh attempt](2026-11-16-source-generation-probe.md) reports a native session error
before any MCP request or source write. HTTP routing accepts two requests. Its original error
payload was not retained, so the cause cannot be recovered from the sanitized recording. Preserve
that failed run; do not assume a transient/provider/authentication cause or change permissions.

Add fixed HTTP response counts, validated nullable status codes, first fault stage/category and
unexpected native-cancellation counts. Preserve planned revocation separately and retain facts
after disposal. Sanitize typed SessionError data immediately into closed type/code classifications,
validated nullable status and nullable submitted-message comparison. Unknown, invalid and missing
values remain distinct. First-error facts and error count travel only through the bounded
in-memory observation path. Keep ledger/outbox payloads unchanged.

Never retain arbitrary error messages, stacks, provider strings, URLs, headers, request/response
bodies, tracing IDs or credentials. Do not change forwarding, failure latching, MCP identity,
session/message/ancestry guards, source authority or cleanup ownership. Later idle cannot repair
a native error. No model catalogue feature is introduced: catalog policy is not inference or
failed-request entitlement evidence.

## Verification in progress

The author reports the targeted diagnostic requirements run with27 failures/1 pass before
observational wiring. Planned revocation is already correctly free of an unexpected-fault claim.
The other cases expose missing response/fault facts, typed sanitation and early-error count.
This is a controlled regression run, not native diagnosis or a completed implementation.

Root initially misreads the pre-existing SessionError OriginatingMessageId correlation as newly
introduced. The owner checks a3bacdc; Root confirms with git show that the baseline already emits
it. This finding and the instruction to remove/move it are withdrawn. Preserve the ledger payload
unchanged, including that existing bounded correlation; exclude only the newly added diagnostic
facts/error strings. No duplicate origin field is required. The erroneous new exclusion expectation
fails as expected; it is not a product regression. The owner's pre-finding full run passes513/0/0,
exit0,37seconds. Final affected verification still follows before code-review acceptance.

The final intended-scope focused selection passes171/0/0, exit0,16seconds. The payload regression
now preserves original error/assistant origins and excludes the new diagnostic fields. The
original transient-correction test task is polled to terminal before restoration; no test process
is abandoned or restarted. Final full AHP verification and both independent reviews remain pending.

The owner freezes/commits cd6639e3a18b949ffcf29e6b922435acab3cbcbc with a clean worktree and exactly
ten C-owned paths. Final full AHP passes513/0/0, exit0,37seconds; focused171/0/0 exits0 in16seconds.
All original test handles terminate. Source/index/whitespace checks pass. Correctness
contract_tool_review and design lifecycle_design_review now review that exact candidate read only.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CodingFailureDiagnosticsTests|FullyQualifiedName~CodingHttpInferenceTests|FullyQualifiedName~CopilotCodingRunTests.Execution|FullyQualifiedName~SourceQualifiedDiscovery"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore
```

No native SDK/auth/model/source/UI action ran in this author task. Integration and actual cause
diagnosis remain unrun; the fifth native attempt is not authorized until final reviews/checks pass.

Design lifecycle_design_review closes cd6639e with no required findings. The SDK-independent
classifier shares status validation, immediately discards native strings and keeps sanitized
facts in the existing bounded path. Late ACK comparison is observational; original origins and
ledger payload stay intact. Lease-state observations introduce no callback/attempt lock inversion;
planned revocation remains excluded. Source/test/doc and installed pinned SDK XML reads plus
`git diff --check a3bacdc cd6639e` pass. No design-review tests or native actions ran; the owner's
171/513 results remain separately attributed. Correctness acceptance is still pending.

Correctness contract_tool_review also closes cd6639e with no material findings. Installed pinned
SDK XML supports the exact seven error-type/eight code examples; unknown/invalid/missing inputs
remain conservative. Independent focused command above with --no-build and console minimal
passes171/0/0, exit0,15seconds. Original99481 terminates; worktree and whitespace checks pass.
Both reviewers confirm no permission, failure-latch, ledger or cleanup-authority change. No
reviewer native/model/source/UI action or full-suite repeat ran. Root integrates the accepted
candidate and starts the full combined solution check; its result is still pending.

Root merge246eff9 passes `dotnet test Constellate.slnx -c Release --no-restore --verbosity quiet`:
967 passed/0 failed/0 skipped across11 suites, including513 AHP/92 App. Original21347 is polled
to terminal exit0. `./demo/replay.ps1 -Verify -Moment Passing` exits0:21 authored events, only
chat1 stale, one passing provenance row and UiInitialized=false. The reviewed helper rebuilds
using `dotnet build .relate/sdk-source-preflight/sdk-source-preflight.csproj -c Release --no-restore
--verbosity quiet`:0 warnings/errors,2.54seconds. All three reviewed source hashes still match.
The next new owned model attempt can now use these diagnostics; no prior failed run is reused.

Actual fresh compatibility now reports fixed causal facts: HTTP402 and one typed SDK
Quota/QuotaExceeded error matching the submitted message. Full detail is in the fifth-attempt
section of [the source probe](2026-11-16-source-generation-probe.md). Accepted diagnostics retain
their facts after confirmed cleanup, without native strings, ledger expansion or policy changes.
No source/human/UI execution occurs. Further inference awaits changed quota availability.

Required acceptance: forward/body faults, cancellation versus deliberate revocation, first-fault
retention, known/unknown/null/malformed typed fields, error before Send acknowledgement, later
idle still failing, secret-bearing input serialization and post-disposal retention. Full AHP,
independent correctness/design reviews, integration/replay and a rebuilt Root helper precede
another new owned task attempt. No worker SDK/auth/model/source/native UI action is authorized.
