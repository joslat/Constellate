# F5-A: independently reported allowance fields

18 November 2026. This component increment starts from `779c49df3edb56946cded006f9370b472dffb831`
on `track/budget`. It changes only the existing Budget model/policy, its tests and this note.

`BudgetWindow` keeps its existing constructor and required key. Entitlement/used request counts
are now `long?`; remaining percentage and overage are `double?`; unlimited and the two existing
Copilot permission flags are `bool?`. Null means not reported independently for each field.
Literal zero and false retain their meanings. No optional duration/label, vendor hierarchy,
credit model or parser is introduced.

The existing policy validates every present number, including numbers in a window without a
percentage or with a known unlimited flag. Unknown values do not validate malformed supplied
ones. Existing bounds remain: nonnegative used counts/overage, finite percentage from0 to100,
and nonnegative entitlement except the existing-1 sentinel when unlimited is explicitly true.
There is no clamping, count reconstruction or implicit unlimited entitlement.

A gauge needs a present valid percentage; an unknown unlimited flag does not suppress a reported
percentage or turn it into unlimited entitlement. Known unlimited still has no numeric gauge.
The tightest eligible window, deterministic key tie-break and80%-used threshold are unchanged.
The selected original window is retained with all raw null/zero/false fields.

Counter baseline/delta requires literal used and entitlement counts in both readings and both
unlimited flags explicitly false. The existing matching account/source/key, unique baseline,
chronological acquisition, unchanged entitlement/reset and verified future reset guards remain.
A missing baseline percentage or overage/permission flag does not erase otherwise comparable
literal counts. Percentage-only/partial counts and unknown limited status never become deltas.
Exact Int64 arithmetic and the concurrent-account-use notice are preserved.

Field-presence attestation is still required before a gauge. Strict Copilot parsing, transport,
required original fields/types and typed-SDK default protection are byte-unchanged. Nullable
domain fields do not attest a typed default or relax any Copilot source requirement. Acquisition
age, unverified backend freshness, raw reset dates and separately verified usable resets retain
their prior semantics. Neither a percentage nor a reset date establishes a stopped/recovered
session, reset spending, ordinary usage permission or paid-usage authorization.

## Verification

From the isolated Budget worktree:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore -m:1 --logger 'trx;LogFileName=budget-tests-v1.trx' --results-directory .relate/f5-a --logger 'console;verbosity=minimal'
dotnet build src/Constellate.Budget/Constellate.Budget.csproj -c Release --no-restore -m:1
```

The original test command completed directly, exit0: **101 passed,0 failed,0 skipped**,848ms
(command5.66s). Completed TRX contains101 results/definitions/entries and zero errors, timeouts or
unexecuted cases. The29 new cases cover percentage-only tightest selection, null versus literal
zero, unknown/known unlimited, literal false permissions, invalid present numbers, incomplete
counter facts and conservative exact deltas. All72 existing policy/strict Copilot regressions
pass unchanged, including required missing/null/type rejection, typed default non-attestation,
Int64 precision, reset/freshness semantics and synthetic framing/lifetime behavior.

The component build completed directly, exit0,0warnings/0errors,1.01s (command1.66s).
Code/test hashes are identical before/after tests; logs/TRX/exits/manifests stay ignored under
`.relate/f5-a/`. There is no manufactured behavior RED for the new nullable API.

Not run or changed: live vendor/account/quota calls, model/inference, Host/Relate, CLI execution,
GUI/CUA, authentication/configuration, reset/paid actions, Contracts, App, other project source
or full-solution/platform verification. Existing synthetic loopback protocol tests ran; no
provider process was started. App nullable formatting compatibility is a coordinator follow-up
after this API's two independent reviews, before integration; this branch is not integrated yet.
The worktree reference index is absent; no reference project/code was needed or reused. Both
independent reviews remain pending; no whole-track or hand-over acceptance is claimed.
