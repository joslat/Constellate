# F9: entered Claude reset balances

18 November 2026. App-only implementation on `track/entered-balances-app`, initially based on
accepted RB1 contract `a4008c6c8d4bbd16e703f6cd0250d1ba081fc8f2`. The ten accepted D15 paths were
hash-verified and preserved with a targeted stash (`5a9dc97ff3b5eb0a1f0eeeeacc5723e6a40ab869`);
`track/allowance-views-app` and ignored prior evidence remain. Budget worktree/stashes are untouched.
The reviewed disjoint Host/Store backend was fast-forwarded to `ec58355d9118b7a5458f1ff6899f7946b53b475f`
without stashing or replacing App edits; ordinary project references are retained.

## Behavior

The Inspector has one collapsed “Claude resets · entered by you” section, separate from vendor
allowance. All three kinds show exact saved Int64 counts, at most four Claude-coloured hearts,
one struck hollow heart at zero, entered basis/date, and explicit unknown/dated/non-expiring expiry.
Unknown and clear never become zero. Past expiry stays labelled and never decrements the saved
count. The small existing heart renderer is shared with reported Codex resets; its original names,
count clamp, colour and strike behavior remain.

One pure read projection consumes only canonical RecordedEvent entries with Applied metadata and
the RB1 payload. It uses the current Controller scene fence. Later entries/edits/clears cannot
overlay an earlier clock position; canonical Seq wins independently for each kind even when capture
dates are out of order. Raw-only and unmarked authored events never supply an entered balance.
No current vendor report is overlaid into history or replay. Recorded balances remain readable in
borrowed/history/replay frames, with no entry controls.

The editor exists only in the owned, connected, current-live view. Changing kind/count/expiry/date,
opening the section, navigation, source selection or refresh never saves. Save and Clear are explicit
actions; Clear records null count and unknown expiry for the selected kind. Negative/fractional/
overflow counts and dates lacking an explicit ISO UTC offset are rejected before a save. Dated
values are not interpreted as a promise of recovery. There is no vendor request, reset spending,
model route, login, payment, account mapping or hand-over.

The Host captures and validates an immutable attempt at explicit action admission, including its
reserved source identity, basis and entry date. The App forwards that attempt to the existing
in-process Host service and refreshes through the existing coherent ledger reader. It verifies
the returned Applied receipt/workspace/source/time/input fields before announcing success.
An uncertain failure retains the attempt. Explicit Retry uses that same object and all its fields,
independently of edits in the visible draft. Until that acknowledgement is confirmed, all new
Save/Clear actions and editor fields are disabled; direct owner calls also reject replacement.
Successful acknowledgement clears the attempt and unlocks editing for a fresh action.

The actual Task.Run mutation workflow is retained, published under the owner lock behind one
small admission gate, and joined during
owner shutdown before coding/Host/store disposal. Caller/owner cancellation is checked after Host
await and at success publication. Error publication also checks caller/lifetime/closed under the
same lock; a reader exception after cancellation cannot announce success. Interrupted actions keep
their attempt for an acknowledgement retry. The original task cannot settle before its linked-token
scope is disposed. No queued control update is required for task settlement.
Old editor controls cannot act after a frame rebuild, and history/borrowed connections have no route.

The optional internal save delegate is test infrastructure only. Failure/lifecycle cases delay or
throw; they return no fabricated successful receipt and perform no duplicate ledger business logic.
The commit-then-acknowledgement-loss case wraps the actual Host SaveAsync, then retries the same
immutable object and confirms the same canonical receipt before the editor unlocks.
Positive input/clear checks use the real Host service and owned local Relate instance. Controlled
headless input is labelled as such and does not attest physical human typing.

## Verification

From the isolated App worktree, using the reviewed backend above:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~Allowance|FullyQualifiedName~EnteredResetBalanceTests|FullyQualifiedName~DefaultReplayAndExplicitLiveModesKeepTheirOwnOptions|FullyQualifiedName~InvalidSelectionIsRejectedBeforeResourceStartup|FullyQualifiedName~TrustedLaunchSelectsOnlySupportedHarnessAndNativePath|FullyQualifiedName~CohortAdmissionRejectsUntrustedOrImplicitExecutionBeforeOpening|FullyQualifiedName~CohortOptInDoesNotAlterOrdinaryStartupOrReplay' --logger 'trx;LogFileName=f9-expanded-v2.trx' --results-directory .relate/f9 --logger 'console;verbosity=minimal'
dotnet build src/Constellate.App/Constellate.App.csproj -c Release --no-restore -m:1
```

Original 56972 terminated exit 0: **71 passed, 0 failed, 0 skipped**, approximately three minutes.
The TRX has 71 results/definitions/entries and no errors/timeouts/unexecuted cases: 25 retained
AllowanceTests, 14 D15 cases, the accepted Claude presentation case, 22 existing pure admission
cases and nine F9 cases. All nine source/test/note hashes match before and after the test run;
only this component note changed afterwards. The final App build completed exit 0, with
0 warnings/errors, 2.39s. Logs/TRX/exits/pins remain ignored under `.relate/f9/`.

The nine F9 cases cover all three kinds, exact Int64/zero/clear and unknown/dated/non-expiring
expiry, Applied sequence/raw-only/authored fences, entry/edit/clear and seek-before/after, invalid
inputs/no auto-save, borrowed/history/replay read-only controls, failed original retry, real
commit followed by acknowledgement loss and identical-receipt retry, cancellation after an
exception, dispatcher responsiveness, and joined window/owner closure. Every owned fixture is
disposed asynchronously before its test succeeds. They use controlled coding/entry input with
real owned local Relate/Host; no successful receipt is manufactured by test code.

Earlier attempts are retained separately. The first compile-only attempt stopped at obsolete
Avalonia Watermark; the first expanded compile-only attempt stopped at an xUnit assertion
analyzer. Neither is behavior RED. Focused original 88194 (v2) ended 3 passed/3 failed: two real
draft-preservation failures exposed deferred TextChanged handling; one fixture initialized its
first Dispatcher reference inside a plain Fact's background assertion and timed out before its
entry gate. Synchronous TextProperty observation fixes the draft failures; UI-thread assertions
now live in an actual AvaloniaFact. Focused v3 passed seven cases, preserved as pre-guard evidence.

Root's pre-freeze audit then required preserving the uncertain attempt against new Save/Clear
and retaining the actual executor rather than a completion facade. A direct different-input
guard regression genuinely failed on the old source (original 86732, exit 1, 0 passed/1 failed:
expected refusal did not occur). The minimal guard, locked editor and original-task admission
gate passed the changed eight-case pool (original 90671, exit 0), then the final nine-case F9
portion of the 71-case run. The actual acknowledgement-loss case proves that retry returns the
same stored receipt and only then unlocks the editor. Original failure/source pins remain.

Three final 1440x1600 controlled headless captures were inspected: owned entries with a past
expiry/zero/Int64 maximum, recorded read-only balances after clear, and uncertain retry with
new Save/Clear/fields disabled. Each has a visible controlled-entry/no-vendor-read banner. These
are implementation previews, not native desktop screenshots or evidence of physical typing.
They reuse the existing scrolling Inspector/Expander and Night heart language. The unchanged
canvas stretches at the taller capture size; no canvas positions or layout were changed here.
Pre-guard captures are archived separately under `.relate/f9/pre-guard-renders-v3/`.

No real vendor/profile/account/model or native GUI/CUA operation is authorized in this App package.
Root owns shared wiring, source reviews, integration, progress and README. Final independent
App correctness/design audits and integrated Root checks remain pending. No full App/solution
suite, real account refresh, native GUI/CUA or current macOS/Linux acceptance ran in this package.
Root is separately repairing the Host replay-loader's dedicated settings authority; these App
checks consume canonical records and do not claim acceptance of that file-loading integration.
The worktree reference
index is absent; no reference code was required or reused. Prior native/D15 proofs and protected
recordings stay untouched. F9 acceptance and hand-over are not claimed by this draft.
