# F6: pure hand-over recommendation policy

Accepted 18 November 2026 after both final audits, full Budget 246 tests, clean solution build
and authored no-UI replay. The dated component freeze below preserves its candidate and genuine
default-stop RED/GREEN evidence. No account/model/reset/UI action is part of this pure policy.

18 November 2026. Uncommitted Budget-only candidate on `track/handover-policy`, from accepted
C21 `a343a05b9c1641c19ad14b43c73d43d257aeba35`. The prior `track/budget` branch remains at
`bc858d73a8c44ce7ab4ecb5dd0773dadba3a006f`. Before switching, exactly nine accepted dirty F5-B2
paths and their SHA256 hashes were recorded under ignored `.relate/f6/`, then preserved in one
explicit-path `git stash -u`: `8c64511a26c361b62293563e12001c9d9002a210`. Existing stashes,
ignored evidence, Recorder/Store/App worktrees and their freezes remain untouched. No reset,
clean, stash application or source commit was performed.

## API and observation boundaries

`HandoverPolicy.Recommend(source, destinations, resets, now, maxAge)` is a pure function. It
returns a `HandoverRecommendation` with one move, whether a proposal was triggered, reasons,
the evaluated time, the source snapshot/gauge and any selected destination/reset/wait date.
The output grants no Host authority. It neither reads an account nor starts a session, transfers
a task, spends a reset, changes paid settings or writes a ledger. Existing readers, Program,
BudgetReading, BudgetPolicy.Gauge/Valid and their tests are unchanged; no dependency was added.

`HandoverSource` contains the actual session id/harness, nullable unfinished-task observation,
optional allowance, optional dated actual limit stop and explicit nullable paid enabling flag.
An unknown/completed task produces no proposal. Otherwise an actual past/present limit stop or
a fresh valid tightest percentage strictly above 95% used triggers evaluation. The 80% gauge mark
does not trigger it, and even 100% used is never converted into a stop. An old actual stop is
retained as a dated fact rather than erased by allowance acquisition age; it does not establish
current recovery. A default/missing or future-dated stop timestamp is not accepted as an actual
observation.

Inputs are trusted application facts, not model claims. An observed stop can carry the exact
reported limiting window keys; an unknown/empty/duplicate scope cannot support a wait/reset
claim. Percentage pressure uses every reported window above 95%, including equally tight windows.
Source readings with invalid, duplicate or missing quota-window values cannot justify wait/reset
coverage from percentage alone. Count fields are never reconstructed from percentages.

## Ordered proposals

1. **Wait.** Reuse Gauge's available/field-presence/future/acquisition-age validation and Valid's
   numeric checks. Every constraining window must have a source-semantics-verified reset strictly
   in the future and at most one hour away. The proposed time is the latest of these dates, not
   the first tied window's earlier date. An unknown stop scope or missing reset confidence cannot
   manufacture recovery. Other unrestrictive windows do not become blockers simply by existing.
2. **Hand over.** Enumerate the owner's configured destination order without numeric scoring.
   Each destination must be attached, explicitly task-capable for this source-to-destination
   route, in a different known harness and different from the source id. Both flags default
   false. Root/D7 currently supplies support only for the actual Copilot-to-Claude route; Budget
   contains no capability matrix. A Codex reader, credits or reset inventory alone never supplies
   task capability. A fresh, valid positive tightest remaining percentage is sufficient reported
   room, including a low gauge; 80% is not an extra refusal threshold. Invalid/duplicate/missing
   windows or zero remaining cannot become capacity. Explicit ordinary-usage denial excludes the
   destination. Unknown permission remains unknown and the proposal grants no execution authority.
3. **Held reset.** Use a positive exact Int64 inventory count for the current reset-capable source,
   retaining kind, reported versus user-entered basis, date, expiry and explicitly covered window
   keys. The whole constraining scope must be covered by one available reset observation; the
   policy does not propose a sequence of multiple spends. Age/future-date validation uses the
   explicit maxAge. Known elapsed expiry excludes either basis. Reported inventory requires a
   known future expiry or explicit non-expiring observation. A fresh user-entered Claude balance
   may have unreported expiry; its qualified proposal says to verify it in vendor usage. This
   neither converts manual entry into verified inventory nor guarantees acceptance or recovery.
   No count is derived or decremented from detail rows, dates or a recommendation.
4. **Paid continuation.** Only the explicit `PaidUsageEnabled == true` input allows this proposal.
   Null/false, credits, model metadata, reset dates and percentages do not imply enabling.
5. **No evidenced move.** Preserve the failed alternatives and unknown facts in reason data.

Every triggered result states that allowance is an acquisition snapshot: backend freshness,
coding-account match and task capacity are unverified. Percentage room is no price or task-cost
guarantee. A proposed reset/wait never says that a stopped source resumed. Collection snapshots
in returned source/destination/reset evidence are read-only copies; evaluation changes no input.

## Verification

From the isolated Budget worktree:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore -m:1 --logger 'trx;LogFileName=f6-budget-v2.trx' --results-directory .relate/f6 --logger 'console;verbosity=minimal'
dotnet build src/Constellate.Budget/Constellate.Budget.csproj -c Release --no-restore -m:1
```

Current original session **76049** terminated exit 0: **246 passed, 0 failed, 0 skipped**, 23s.
This includes all 182 existing Budget cases and 64 new deterministic policy cases. The new cases
cover actual stop versus percentage, unfinished/unknown tasks, strict 95% boundary, known and
unknown stop scope, multiple/tied restrictive windows, reset confidence/time/age, ordered
fallbacks, positive low-gauge destination room, trusted route/attachment defaults, same/different
harnesses, explicit denial, partial/malformed/unlimited quota observations, current exact reset
counts/basis/date/coverage, manual unknown expiry versus expired known expiry, explicit paid
enabling, stable destination ordering, immutable result snapshots, unchanged input collections
and rejection of a default stop timestamp with no allowance but an eligible destination.

The current component build terminated exit 0 with **0 warnings/errors**, 1.13s. Whole-component
source/test pins match before and after execution; only this note follows. Logs, exits, TRX,
pins, preservation metadata and both review freezes remain ignored under `.relate/f6/`.

The original v1 freeze and session 36198 remain unchanged: 245/0/0, 23s, build 0 warnings/errors,
1.10s. Independent design review then found that `default(DateTimeOffset)` passed the actual-stop
test. One new regression ran against unchanged v1 production:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~DefaultStopTimestampCannotTriggerWithoutAllowanceEvenWithAnEligibleDestination' --logger 'trx;LogFileName=f6-default-stop-red-v1.trx' --results-directory .relate/f6 --logger 'console;verbosity=minimal'
```

It terminated directly exit 1, 0 passed/1 failed: expected Triggered=false, actual true. The
underlying one-line repair requires `ObservedAt != default` before admitting an actual stop.
The current 246-case run passes that regression and the unchanged valid historical-stop case.
The genuine RED, original v1 evidence and current v2 evidence are retained separately.

The existing suite exercises controlled local HTTP/protocol/owned .NET child fixtures. No actual
reader/vendor/profile/account/quota/model/reset/paid request, Host/Relate, GUI/CUA, reference
project run, full solution/replay or macOS/Linux qualification ran here. The worktree reference
index is absent; no external reference code was needed/copied/adapted. Both independent final
audits and Root integration/build/authored replay remain pending. D7's public sheet/actions and
whole budget/hand-over phase completion are not claimed by this pure policy increment.
