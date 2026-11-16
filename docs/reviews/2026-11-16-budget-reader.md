# First budget diagnostic slice

F implementation e9ec0a4 is integrated. Independent correctness reviewer contract_tool_review
and design reviewer contract_event_review closed the revised slice. Root authored the code.
SDK adapter, pure presentation policy and explicit owned-runtime CLI stay separate; no session,
prompt, approval or ledger path is introduced. SDK1.0.31/runtime1.0.109 are pinned.

The quota-only CLI exited0 and returned three SDK windows; afterward no runtime process with
the owned budget binary path remained. Account values are not committed. Two source-backed
edge cases led to a failing regression and fix: explicit unlimited=true with entitlement0, and
an already-expired reset timestamp that must not drive a current gauge.

Correctness review identified a material comparability issue: equal reset/entitlement does not
prove two reads belong to one account. Deltas now require verified fields, exact source and a
nonempty equal trusted account scope, plus same known period and monotonic counts. Current SDK
reads leave account scope null. A synthetic missing-field regression also disproved an assumed
SDK rejection: `{}` silently becomes0/false. FieldPresenceVerified therefore defaults false and
the SDK mapper never enables it; the gauge refuses every such numeric reading. The CLI labels
its typed values presence-unverified diagnostics. No private SDK API/reflection hack is used.
Int64 counts remain exact above2^53. Both reviewers accepted fixes; correctness reviewer also
independently reran the synthetic suite.

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore
```

12 passed,0 failed/skipped (author and independent reviewer). The original source-sentinel test
and missing-SDK-field assumption each failed before the corresponding policy/boundary correction.
Full commands, source links and limitations are in [QuotaReader.md](../../src/Constellate.Budget/QuotaReader.md).

Not established: strict live field presence, same-account attestation, comparison with Copilot's
own displayed output, usable numeric gauge/UI, ledger usage events, failure/cancellation runtime
tests, other harnesses, hearts or hand-over. SDK failure/cancellation is source-inspected only.
The full delivery goal and whole F remain open. Cross-platform integration after this merge is due.

## Strict original-field source

Implementation42eec0e is reviewed and integrated. StrictCopilotQuotaReader owns the pinned SDK
runtime and uses a bounded raw public protocol connection for connect/account.getQuota. It validates
the original required fields before setting FieldPresenceVerified; fixed framing, correlation,
size/depth bounds and refusal of reverse requests fail closed. It exposes no general RPC surface.

Independent correctness reviewer contract_tool_review and design reviewer lifecycle_design_review
accepted the final slice. The design review found runtime construction outside the sanitized
failure boundary; the owner reproduced it before fixing validation/cancellation and failure handling.
The complete Budget suite reports59 passed,0 failed,0 skipped. The later solution run reports413
passed,0 failed,0 skipped. One actual strict quota-only probe exited0 with Available=true,
FieldPresenceVerified=true, three windows and AccountScopeReported=false. A read-only process
check found no remaining child at the owned runtime path. Account values were not committed.

Exact invocation and source limits are in
[StrictQuotaSource.md](../../src/Constellate.Budget/StrictQuotaSource.md). This establishes strict
field presence, not account continuity, reset meaning or agreement with Copilot's display. No
session/model action, numeric app gauge, ledger usage event, other-harness reader or hand-over
was exercised. Latest cross-platform execution and whole F acceptance remain outstanding.

## Read-only availability check after the model quota failure

After the reviewed1174-test checkpoint, Root runs the existing strict reader once with a fresh
private state directory, using the same source/SDK/runtime and --no-build. This revalidates the
external prerequisite without sending a model task or advancing later F feature scope:

```powershell
dotnet run --project src/Constellate.Budget -c Release --no-build -- --read-copilot-quota-strict --state-directory ABSOLUTE_FRESH_PRIVATE_STATE
```

The command exits0 in4.2seconds: Available=true, FieldPresenceVerified=true, three windows. Two
report unlimited entitlement; the remaining finite window reports no positive remaining allowance
and denies usage when exhausted. Only aggregate flags/counts are emitted; account amounts remain
in memory. AccountScopeReported=false and ModelReadiness=not-reported. A subsequent run-scoped
process inspection reports0 remaining quota runtimes. No credentials, account settings, billing,
routing, session or model request changes. Private state is ignored and retained.

These raw facts provide no evidence that the previous QuotaExceeded/HTTP402 restriction lifted.
Do not retry inference on this reading. Account binding, reset semantics, credit interpretation
and a usable gauge remain unverified; no original numerical values or reset time are invented.
