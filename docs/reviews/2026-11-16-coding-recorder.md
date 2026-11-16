# C no-send recorder/outbox increment

Author contract_event_review froze eleven C-owned paths based on fb96938, the reviewed
[native observation supplement](2026-11-16-native-observation-contract.md). Correctness and
design reviews are closed after the required snapshot backpressure correction. Final source
integration passes782 tests, and the actual no-model recording proof below passes. Historical
candidate/review statements below retain the boundary applicable when each check ran.

Source files: new CodingEventReceipt.cs, CodingNativeCapture.cs, CodingRecorder.cs and
CodingRecordingModels.cs; changed CodingSourceWorkspace.cs, CopilotCodingRun.cs,
CopilotSdkEmptySessionLauncher.cs, SdkCodingRunRuntime.cs and ProductionCoding.md. Tests:
new CodingRecordingTests.cs and changed CopilotCodingRunTests.cs. No A/B/contract/source
changes outside that scope. Source index is empty and tracked/new-file whitespace guards pass.

## Implemented boundary

Create four original owned handles, bind their fixed application registrations once, then
start the sole recorder consumer. Four Applied SessionStarted receipts precede source capability
and same-scope preparation. No Send API or inference capability is added. The shared sanitizer
captures bounded native identity/correlation and fixed kinds; it omits content, arguments,
results, errors, stacks, usage and unverified scalar defaults. Native observations remain raw
where specified; they cannot duplicate host packet/proposal effects or create human words.

Each immutable event is exclusively written/flushed to the owned outbox before its host sink.
Same native identity/facts deduplicates, changed facts conflict, and saved bytes are checked
before posting. Retained tasks and explicit same-event transport retries cannot repeat writes;
invalid successful receipts or corrupted intents remain terminal. Shared receipt validation
checks canonical identity/scope/content and the required Applied or RawOnly disposition.

Close disables capability, reconciles a still-owned GetEvents snapshot and continues original
native cleanup despite recording failure. A nonblocking notification at the original exact-ID
deletion acknowledgement captures its time once and supplies the sole canonical end route.
Native shutdown is raw. Accepted queue drain and receipt confirmation are distinct from complete
native-tail coverage, which remains not reported. There is no restore/import API or general
recovery framework.

## Verification before review

Initial requirements:13 failed/0 passed. A separate saved-intent tampering case ran1 failed
before byte verification was added. Final focused27 and full AHP365 pass with0 failures/skips,
exit0; reported durations7seconds and30seconds. Full count preserves339 baseline plus26 new.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CopilotCodingRunTests.Recording|FullyQualifiedName~SourceQualifiedDiscoveryOverflow" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
git diff --check
```

Tests use owned temporary Git/source/outbox fixtures and synthetic SDK boundaries/pinned DTOs.
No actual Copilot SDK/auth/model, host/Relate, UI, packaged helper, full solution or new CI ran
for this candidate. The integrated754-test/all-platform checkpoint remains separate. After both
reviews close, integrate/test and run a fresh no-model recording probe through actual HTTP/Relate;
also verify the resulting records with the app's pure read model, without opening a native UI.

## Review finding in progress

Design reviewer lifecycle_design_review requires bounded backpressure for application-owned
snapshot reconciliation. The initial implementation synchronously feeds up to4096 snapshot rows
(including already-recorded duplicates) through the live callback queue, default capacity256.
A slow sink can therefore cause reconciliation itself to overflow healthy recording before the
consumer deduplicates it. Native callbacks must remain nonblocking; the awaited snapshot path
can wait within its existing deadline. The owner is adding a controlled over-capacity/blocked-
receipt regression before correcting that path. No additional required design finding was reported.

Correctness independently reran the existing27-case selection:27 passed/0 failed/0 skipped,
exit0,6seconds; final review remains open. Native GetEvents materializes its response before the
4096-row acceptance check, and there is no aggregate memory/disk quota in this increment. These
limits are not claims of bounded total history or complete native-tail coverage.

The owner reproduced the review issue with1 failed/0 passed: healthy duplicate history and a
held receipt latched ObservationOverflowed. The scoped correction awaits snapshot channel writes
within the shutdown deadline and flushes that accepted prefix before closing the native owner;
live callbacks retain nonblocking TryWrite. Three focused cases now pass: healthy backpressure,
deadline expiry with all owned cleanup still attempted, and genuine live-callback overflow.
Final full tests and both reviewer rechecks remain pending; no native acceptance is inferred.

The owner's original fullAHP test handle17783 was polled to terminal completion without restart:
367 passed/0 failed/0 skipped, exit0,30seconds. Final recorder/overflow filter passes29/29,
exit0,7seconds. Exact same eleven paths are re-frozen, index empty, whitespace guards pass and
both reviewers are rechecking the corrected path. These remain synthetic-boundary checks;
actual HTTP/Relate/native recording acceptance is still separate.

## Final independent dispositions

Correctness contract_tool_review and design lifecycle_design_review both close with no remaining
required findings in the corrected eleven paths. Correctness independently reran the final29-case
selection with --no-build --no-restore:29 passed/0 failed/0 skipped, exit0,7seconds. Both checked
whitespace and the asynchronous accounting/cancellation/cleanup path. Design confirmed the
controlled over-capacity, deadline and real-callback overflow cases preserve the required boundary.
Neither reviewer executed native SDK/auth/model/HTTP/Relate/UI/CI. Full367 remains author evidence.
The bounded source increment is accepted; integration and actual native recording still follow.

Author6c0ddf9 is integrated in d361112. Coordinator ran
`dotnet test Constellate.slnx -c Release --no-restore --verbosity quiet`: exit0,782 passed/
0 failed/0 skipped across all11 suites, including367 AHP and38 fixture cases. Actual native
recording, app read-model compatibility and fresh platform CI are still separate/unrun.

## Actual no-model SDK/HTTP/Relate recording proof

Coordinator built and ran one ignored sdk-recording-preflight on entirely fresh private state:

```powershell
dotnet build .relate/sdk-recording-preflight/sdk-recording-preflight.csproj -c Release --verbosity quiet
dotnet run --project .relate/sdk-recording-preflight/sdk-recording-preflight.csproj -c Release --no-build
```

Build exits0 with0 warnings/errors. Probe exits0 in6.22seconds:52 canonical committed observations,
four Applied starts, four Applied owned-delete-ack ends and44 raw-only native observations. No
pending receipts, unavailability, overflow or uncertainty; accepted observations drain and their
receipts confirm. Every SDK context deletes successfully, every bridge stop acknowledges and
shared runtime shutdown returns. Source callbacks0; inference stays false for every context.
NativeTailCompleteness correctly remains not reported.

The actual resulting records round-trip through ReplayDocument/TimelineProjection without native
UI: four closed sessions, no fabricated words, packets/deliveries, artifacts, checks or timeline
marks. A separate read-only path check confirms0 remaining owned processes and0 descriptors in
the fresh run. Root started the scoped host before creating contexts and registered fixed logical
session aliases; the actual native session IDs remain distinct, demonstrating the binding boundary.

No model prompt/inference, source tool execution, generated code, human composer interaction or
native UI ran. This proves the no-send recording configuration on this Windows setup, not model
turn/tool latency, native-tail completeness, the full four-chat story or other-platform SDK execution.
Next: reviewed bounded execution/permission/inference lease and explicit abort/drain.

Coordinator also repeats `./demo/replay.ps1 -Verify -Moment Passing` on d361112: exit0,
21 authored events, only chat1 stale, passing-check provenance to the exact authored sentence,
UiInitialized=false. Owned child32032 is absent after exit. This is authored replay evidence,
separate from the actual no-model SDK observations above; it executes no model or recovery check.

Fresh CI43857217241 at f505828 finishes successfully on every platform. Decoded logs each contain
all11 suites,782 passed/0 failed/0 skipped and dashboard freshness success: Windows133264463177,
macOS133264463234, Linux133264462628. These are platform test results; actual SDK recording remains
the separate Windows proof above, and no model/source-tool/UI acceptance is inferred.
