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
