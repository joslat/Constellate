# F9 entered reset balance review

18 November2026. D15 accepted/pushed14e8985. The sole active implementation package is now
F9 contract design in the same budgets/hand-over phase. Hand-over, memory and presence wait.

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

The contract gate passes; Store/Host/App implementation is next. Real Relate persistence/reopen, App input/lifetime checks, integrated
solution build, current otherOS and native UI remain unrun for F9. D15 evidence is unchanged.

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
The same source auditors are closing final evidence. App implementation proceeds independently
within F9 and has not passed its acceptance gate.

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
