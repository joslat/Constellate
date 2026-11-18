# F9 entered reset balance review

18 November2026. **F9 is accepted for bounded current-Windows/headless use.** Both final
correctness and design audits close without remaining required findings. Explicit Save/Clear,
durable history/reopen, exact count/expiry/basis/date, immutable retry, selected-sequence fences
and original-task closure are verified. D15 predecessor is14e8985; backend predecessor ec58355.
The budgets/hand-over phase stays active; B9/F6/D7 follows, with memory/presence still gated.

Root's [RB1](../contract-decisions-reset-balances.md) amendment uses the existing SettingsChanged
event, immutable canonical receipt/history and unchanged ten-operation store. Recognition has
a closed grammar and grants no authority. The dedicated internal capability, trusted Host owner,
reserved identity and observed normalization are all required for Applied setting state. Public
registration masks remain unchanged. No new database, graph entity, rule approval, MCP tool or
HTTP route is proposed. Explicit count0, count:null clear, unknown/dated/non-expiring expiry,
user-entry basis/date and canonical sequence ordering are retained.

Seven source/test/decision/brief files are pinned privately in
.relate/reset-balances/contracts-v2/freeze.json. The full Contracts suite passes **341/0/0**,
including26 new cases,98ms. The earlier340/0/0 run is retained; v2 adds explicit-offset rejection
and tests for zoneless entry/expiry timestamps. Neither run uses an account, model or database.

```powershell
dotnet test tests/Constellate.Contracts.Tests/Constellate.Contracts.Tests.csproj -c Release --no-restore -m:1 --logger 'trx;LogFileName=rb1-contracts.trx' --results-directory .relate/reset-balances/contracts-v2 --logger 'console;verbosity=minimal'
```

Independent correctness and design contract audits both closed without remaining required findings.
One Low design ambiguity was clarified: current-live uses its coherent loaded canonical fence;
history/replay shows only Applied entries at/before selected Seq. Later edits/clears cannot overlay
earlier views. The brief now explicitly requires entry/edit/clear/seek-before-and-after coverage.
Only decision/brief documentation changed; code/tests and341-case evidence remain unchanged.
Both auditors verified all seven pins in freeze-v3-docs.json (SHA475C8806 prefix); TRX SHA
8FB1011C99C2E34C0BDBE4E2DA507B11800A46AC7EB136F670385475CF66CD09.

At the contract gate, Store/Host/App implementation and its integration remained pending. The
later sections record their completed verification. Current otherOS and native UI remain unrun
for F9. D15 evidence is unchanged.

## Backend increment

Root implements the explicit cross-track Host/Store integration named in the brief. The new
EnteredResetBalanceService captures a validated immutable action with a generated reserved id,
Host timestamp and fixed user-entered basis; Capture writes nothing. Save reuses that original
event and only the internal entry authority. The service is exposed on the app-owned MindHost,
with no added network route/tool/registration permission. Store's narrow SettingsChanged branch
requires the workspace before its ordinary atomic canonical append; it creates no story entity,
approval or .mind export. The two independent backend source audits report no required findings.

Current affected Host tests pass **36/0/0**,995ms, including3new and existing composer/sessionless/
HTTP/MCP flows. Current real-Relate Store tests pass **35/0/0**,1m12s, including3new, owned process restart,
paged exact readback, independent kinds/zero/clear/Int64, canonical order versus entry date,
raw-only/duplicate-authority/conflict and missing workspace rollback. Both TRX files have complete
unique identities (36/35), with0errors/timeouts/unexecuted. All five before/after/current pins are
identical. Host TRX A14F2EA13D1B59FB97D558B1BE0C9D59558B4D68189B48A43472524063DD89D6;
Store TRX F3031235B6F2BEDD7443247E96C54E8D3D6FFBD557CE90FC87941006E1A9CC1F.
Both independent final backend audits closed with no required findings. The backend is committed
and pushed at ec58355. App implementation proceeds independently within F9 and has not passed
its acceptance gate. This closes the backend increment only.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~EnteredResetBalanceServiceTests|FullyQualifiedName~HostFlowTests|FullyQualifiedName~SessionlessComposerTests|FullyQualifiedName~ComposerHarnessTests' --logger 'trx;LogFileName=host.trx' --results-directory .relate/reset-balances/backend-v3 --logger 'console;verbosity=minimal'
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~EnteredResetBalanceTests|FullyQualifiedName~CheckpointStoryTests|FullyQualifiedName~StoreBehaviorTests|FullyQualifiedName~ReviewRegressionTests' --logger 'trx;LogFileName=store.trx' --results-directory .relate/reset-balances/backend-v3 --logger 'console;verbosity=minimal'
```

The initial test-only obsolete async Assert.Throws overload compilation failure is retained in
the execution record. Backend-v2 then has35pass/1fail: a capNone public source is normalized
Reported and the closed Observed-only grammar rejects400, while the test expected raw retention.
V3 uses the existing public Words capability to exercise normalized Observed input without any
manual-entry authority. Production is unchanged. This is a corrected test setup, not a production
RED/GREEN claim. The new public source still receives raw-only, not an authoritative balance.

## App implementation and first checks

The App worktree preserves its ten accepted D15 paths in targeted stash
5a9dc97ff3b5eb0a1f0eeeeacc5723e6a40ab869. Its new track/entered-balances-app branch starts at
a4008c6 and fast-forwards safely to reviewed backend ec58355 without discarding its own edits.
The earlier branch and ignored evidence remain intact. No track folder outside App is edited.

First compilation found an obsolete Avalonia TextBox.Watermark use; the owner corrected it to
PlaceholderText. This is compile-only evidence. The first six-case App run then ends **3pass/3fail**.
Two real UI failures show deferred TextChanged draft capture: immediate Save can use the preceding
count, and expiry selection can rebuild before retaining the new count. A narrow synchronous
TextProperty observer repair is active. The third is a fixture setup failure: a plain Fact first
accessed Dispatcher.UIThread from Task.Run, so its access assertion failed before signalling the
test gate. That assertion moves to an actual AvaloniaFact; cancellation assertions remain.
The original artifacts are retained, and only the two UI cases are production regression evidence.
The owner is adding a held-save dispatcher-responsiveness/joined-close case before the next run.
No F9 App source acceptance or integrated success is claimed yet.

The repaired seven-case run passes7/0/0 in25s; the input timing regressions are fixed. Root's
pre-freeze inspection then finds two required guards: new different-input Save/Clear can replace
an unconfirmed captured attempt, and the mutation task list retains a completion facade while
discarding the original Task.Run executor. The owner is adding a direct guard regression before
repair, locking new edits/actions while acknowledgement is uncertain, and retaining the actual
workflow task through a small admission gate. Explicit retry keeps its original fields/id/time.
The7-case pass is preserved as pre-repair evidence, not final acceptance.

The direct uncertain-attempt guard genuinely fails0/1 before repair. Both source guards are now
fixed; the focused pool passes8/0/0 in29s. The original Task.Run is retained behind one admission
gate and settles after linked-token disposal. New Save/Clear and fields are locked while an
attempt is unconfirmed, including direct API admission; only Retry stays enabled. The owner is
adding real commit/confirmation-lost/same-receipt retry coverage before one expanded affected run.

The final expanded App run passes **71/0/0** (old62 plus9 F9), with a clean App build,2.39s.
The real commit/confirmation-lost/same-receipt retry passes before editor unlock. Nine App paths
are frozen at2D8AE196833EB244FBEFC71A08D97A4E0507D0224546AAC2112E4B08375D496B;
TRX09D29A33EFDA828829FC8F02148DD249D4DCFA8A00197546C899892E39396F45.
Both final source/evidence audits are active. Three final controlled-input/headless/no-vendor
captures are archived separately; original failures and pre-repair frames are unchanged.

## Recorded replay integration repair

Root finds a required integration gap: RecordingReplay.LoadRecordedAsync uses its general replay
owner, so an Applied entered balance loses its required role and fails with a projection-disposition
integrity error. A focused regression genuinely fails0/1 on the unchanged loader. The repair
restores the internal entry role only for explicitly Applied recorded balances with reserved ids.
Authored and raw-only input retain the general replay owner; replay authority still includes
Bootstrap (refused by live stores) and excludes ComposerWords. No public entry or approval path
is added and the event grammar is unchanged. An impossible Applied non-host identity is rejected
before any append. The existing role constant is shared inside Host.

The focused repair suite passes **35/0/0**, including the original replay cases, Host entry cases
and real-Relate live-versus-factory-replay case. All35 identities are unique, with no errors,
timeouts or unexecuted cases. Both independent replay source/evidence audits close without
required findings at five-path freeze660750F2ADEDAABFE31C3AB096EEEEA6CDAEC9C93B6A81765A15ACC9D1DCD60A.
GREEN TRX SHA5E964D07D7ADA9D477924F0E5B530198903481EF348CA9ACD8AA1E8163475C40.
The genuine0/1 RED remains intact.

Both final App source/component audits also close without required findings. Root inspected all
three labelled captures: entered count/expiry, recorded clear/read-only history, and an unconfirmed
original with disabled new actions and enabled Retry. This is headless controlled-input evidence,
not a native UI or physical human-origin claim. Root has copied exactly the nine App paths and
completed current solution build/71 affected cases/authored no-UI replay against all14 frozen
App/repair paths. Both combined final audits close without required findings.

## Integrated acceptance

Root11160 is terminal0. Solution build exits0 with0 warnings/errors,21.86s. Current App suite
passes **71/0/0**,2m56s, with71 unique results/definitions/entries and0 errors/timeouts/unexecuted.
Authored presentation replay exits0:21events,24-row fixture evidence, UiInitialized=false; it
executes no recovery check or harness. All14 before/after/current source pins match. Result SHA
7B8CA19C16AE5571FE4BC87C554E2DD537CF5262D9A1367363B8272BA46B7FB8;
TRX2B4BC19075E5A0A98FD9242527AB3B66002CADF5E820980BA0681392E8F84E62.

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:1 --nologo
$filter = 'FullyQualifiedName~Allowance|FullyQualifiedName~EnteredResetBalance|FullyQualifiedName~DefaultReplayAndExplicitLiveModesKeepTheirOwnOptions|FullyQualifiedName~InvalidSelectionIsRejectedBeforeResourceStartup|FullyQualifiedName~TrustedLaunchSelectsOnlySupportedHarnessAndNativePath|FullyQualifiedName~CohortAdmissionRejectsUntrustedOrImplicitExecutionBeforeOpening|FullyQualifiedName~CohortOptInDoesNotAlterOrdinaryStartupOrReplay'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --no-restore -m:1 --nologo --filter $filter --logger 'trx;LogFileName=app.trx' --results-directory .relate/reset-balances/app-integrated-v1
dotnet src/Constellate.App/bin/Release/net10.0/Constellate.App.dll --events demo/checkpoint-story.events.jsonl --relate-binary lab/09-agentmemory-on-relate/relate.exe --replay-root .relate/reset-balances/app-integrated-v1/replay --moment Passing --verify-replay
```

Replay repair command: Host test project with filter
`FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~EnteredResetBalanceServiceTests|FullyQualifiedName~RecordedResetBalancesRestoreOnlyInFactoryReplayAndPreserveRawDisposition`,
Release/no-restore/-m:1, TRXgreen.trx in .relate/reset-balances/replay-green:35passed/0failed/0skipped.
Its genuine RED uses only AppliedRecordedResetBalanceRestoresWithoutUpgradingRawOrAuthoredInput:
0passed/1failed before the loader change.

Accepted evidence is separately scoped; overlapping component counts are not added into a new
whole-solution total. Not run: current full App/solution suites, macOS/Linux, native/manual UI/CUA,
real vendor/model calls or reset spending. Controlled input does not attest physical human typing.
F9 acceptance completes manual balance storage/display, not the whole hand-over phase or release.
