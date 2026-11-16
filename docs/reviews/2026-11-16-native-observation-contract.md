# Native observation contract supplement

Coordinator-owned contract/integration amendment under the user's recorded P1-P9 approval and
standing autonomous build authority. Root authored the implementation from a read-only boundary
proposal by plan_scope_review and recorder design by contract_event_review. Independent reviews
must close before C implementation relies on it; no repeated user approval is needed.

## Purpose and scope

The next recorder must preserve native identity/correlation and idle/error/abort/shutdown facts
without pretending they are deliveries, human words or canonical session ends. Append one raw-only
SceneKind.HarnessObserved and define a closed Native payload grammar. SessionStarted optionally
retains Native alongside legacy role/Task. Real turn/tool variants use Native only and remain
raw-only. Native markers are validated before legacy privileged branches; mixed markers reject.
The canonical recorder end route permits origin=owned-delete-ack and the ACK's observed time.
Native shutdown remains raw, avoiding two competing end effects. Existing empty ends stay valid.

Only bounded identities/correlations are admitted; no text, arguments, results, errors, stacks,
usage or unverified scalar success/readOnly. Missing required native GUID/time is not fabricated.
Domain/native session IDs may differ and receive their authority from the owned observer binding,
never payload strings. The first producer is pinned Copilot SDK; other adapters must not invent
GUIDs or semantics to fit it. No capability, database schema, store operation or fifth-contract
fixture changes. Production A/B writers are untouched. Coordinator integration coverage lives
in the existing real host/store test class; this is explicitly a cross-boundary contract change.

Six source/test/document paths are frozen: Contracts SceneEvent.cs, SceneEventValidation.cs,
Ledger.md, Tools.md; new NativeObservationContractTests.cs; existing Host RealLedgerFlowTests.cs.

## Verification before independent review

With the new enum declared but validator behavior unsupported, the focused new suite reports
**52 failed/3 passed/0 skipped**, exit1. Failures include accepted malformed/content-bearing raw
references and missing accepted lifecycle/end-origin forms. After implementation, all55 new cases
and68 legacy cases pass: **123 passed/0 failed/0 skipped**, exit0.

```powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~NativeObservationContractTests --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore --verbosity quiet
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~NativeReferenceContract --verbosity quiet
```

The focused real HTTP/Relate case passes1/1, exit0. Native start projects with a distinct logical/
native ID; tool/turn/message/shutdown facts round-trip raw with no Packet/Interaction effects.
Identical retry returns its receipt, changed content conflicts, malformed Native rejects as
invalid_input without sequence allocation, native shutdown leaves the session open and the
owned-delete ACK ends it. These are controlled JSON contract clients, not a native harness run.

Not yet run for this supplement: full solution, new CI, recorder/outbox implementation or actual
native recording/model/UI. The prior696-test/no-model proof remains the latest completed build.
Correctness contract_tool_review and design lifecycle_design_review closed with no required
findings across the final six paths. Correctness independently reran all123 contract tests with
--no-build --no-restore, exit0; both inspected shared host/store authority gates and whitespace.
No downstream contract adoption yet. A separate pre-amendment Windows CI696 run exposed an
MCP stdio protocol-metadata comparison failure; that fixture is being repaired independently.
The full solution also builds successfully with0 warnings/errors:
`dotnet build Constellate.slnx -c Release --no-restore --verbosity quiet`, exit0.
The reviewed contract can now be saved for recorder implementation; complete solution tests/CI
remain separate from this bounded contract acceptance and follow the B repair.

Saved as fb96938. After reviewed B repair0ef9e4c was merged in e084a55, coordinator ran
`dotnet test Constellate.slnx -c Release --no-restore --verbosity quiet`: exit0,754 passed/
0 failed/0 skipped across all11 suites, including123 Contracts and69 Host. C recorder/outbox
implementation has started against the accepted contract; no actual native recording/model/UI
has yet verified that new implementation. Fresh platform CI is pending.

Fresh CI43852609553 atbbe884d subsequently passes754 tests in all11 suites on each of
Windows/macOS/Linux with0 failures/skips, including the contract and real HTTP/Relate case.
Recorder/outbox native acceptance remains separate and unrun.
