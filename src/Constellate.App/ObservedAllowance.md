# Observed Copilot allowance

F4 adds one account-allowance chip to the current owned live window. It uses the existing strict
Budget reader and policy, not a coding-session quota adapter. The account is the default logged-in
account used by a separate no-session owned quota runtime; its match to the four original coding
contexts is unverified. Source acquisition is not an upstream reconciliation watermark. No model,
chat, approval, source execution or ledger write follows from an allowance read.

## Interaction and evidence

Selecting the chip opens details in the existing scrollable side panel. Refresh is an explicit
action; open, navigation, ledger refresh and the local clock never acquire quota. The chip selects
the policy's tightest finite reported window. Its single fill is labelled account total, without
used-before/session-added segments. Low uses the policy's80%-used mark;100% is not an observed
stopped session. Dashed unknown states carry no substituted percentage. Details retain every
literal source window, exact Int64 counts, reported reset metadata, source and acquisition time.

The current reading is unavailable while a new read is pending and after a failed/interrupted
read. Five minutes is a local acquisition-age limit only. A local clock reevaluates age, future
acquisition and usable-reset validity without network work, and stops when the window closes.
Unchanged presentation preserves existing controls/keyboard focus; its small key includes
action/feed availability. Any usable reset timestamp comes only from BudgetGauge.UsableResetAt.
The actual source leaves reset semantics unverified and account
scope null, so reset countdown and both session segments remain not reported. Raw reset dates
are labelled source metadata. No bucket name/flag supplies inference entitlement or a billing
regime. History/replay/borrowed connections receive no owned reading or refresh action. The
existing borrowed authenticated composer and D10 workflow remain intact.

## Ownership

The owner creates a fresh nonredirected private child beneath its validated RunDirectory for
each explicit acquisition. No caller path, raw client, transport secret, port or RPC is exposed.
Only a concurrent refresh joins the active original task; a later explicit refresh starts another
fresh acquisition and does not adopt/delete the previous state. Reader results remain ephemeral
current-live observations, never UsageRead/events/packets/provenance or session history.

LiveWorkspaceSession retains the original task, links caller and owner cancellation, and joins
the read before releasing coding/HTTP/host/store dependencies. MainWindow uses its existing
retained ActionCompletion, close guard and ConnectionShutdown, without requiring a live dispatcher
to settle. Program continues to dispose the whole owner off dispatcher. The internal reader
delegate only replaces acquisition in controlled tests; production always uses
StrictCopilotQuotaReader.ReadOwnedAsync. No acquisition framework or C/contract change is added.

The strict reader returns after its original disposal path settles, but folds disposal failure
into unavailable. Joining it is not an independent positive quota runtime-close ACK or OS-process
absence proof. LiveWorkspaceStatus.CloseConfirmed retains its existing coding/recording scope;
Program exit0 must not be interpreted as separate quota-process absence evidence. Unavailable/
cancelled results do not repair this missing evidence.

The entire acquisition starts on the thread pool after the original completion task is
published. This also prevents the strict reader's own awaits from capturing the UI context;
ConfigureAwait on its caller alone cannot do that. Scheduling takes no cancellation token, so
even cancellation between publication and startup settles the retained task. Routine pane copy
keeps acquisition, account-match, reset and session-share information concise. Runtime-close and
inference-entitlement proof limits stay in this component documentation rather than each pane.

## Verification

Initial behavioral RED, after restoring the new App-to-Budget dependency graph:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --filter 'FullyQualifiedName~AllowanceTests' --logger 'console;verbosity=normal'
```

Original35839 terminates exit1:1failed,0passed/0skipped,3.6635s. The actual headless owned window
has no AllowanceChip. Restore/compilation succeeded; no setup failure is counted as RED. After
the initial implementation the same regression passes. An expanded test compilation found
test-only member/analyzer mistakes; corrected before execution and not counted as behavioral RED.
Original79295 executes15passed/1failed: the fixture incorrectly reopened a borrowed connection
after disposing that same ledger. A separate live borrowed connection repairs setup without
changing production. Original78964 then passes17/0/0,exit0,18.8690s.

The tests use controlled acquisition and coding, real scoped host/HTTP/Relate, no actual quota SDK
runtime. They cover no-open/navigation query, all-window literal/non-story data and exact counts,
five-minute expiry without a read, unavailable/future/unverified/unlimited/missing results,
unsplit100% without a session-stop claim, pending/failure replacement, history/replay/borrowed
isolation, canonical-event immutability, concurrent original-task joins/fresh private children,
pre-cancellation/private failure and closed-owner rejection. Held reader/cleanup cases prove both
window cancellation and Program's off-dispatcher owner close retain the original wait while the
actual host stays usable. A late successful completion cannot alter a closed window.

The first91-case affected-suite run terminates exit0,91/0/0,56.3681s (original2364).
The interim timer checked only acquisition expiry. Deterministic local-time regressions then
reproduce two missing transitions: a future acquisition becoming valid, and a usable reset
becoming elapsed. Original99001 terminates exit1:2failed/1passed,5.6584s. The unchanged-clock
keyboard-focus case already passes in this interim draft; it is not a reproduced focus defect.
A small presentation-key guard now preserves unchanged controls while reevaluating the required
validity transitions and action/feed availability. An absolute timestamp is labelled usable reset,
not countdown. Final focused and full App outcomes are recorded at candidate freeze.

Final affected command:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~AllowanceTests|FullyQualifiedName~LiveWorkflowTests|FullyQualifiedName~LiveLedgerTests|FullyQualifiedName~LiveLaunchTests|FullyQualifiedName~WindowTests|FullyQualifiedName~RecordedViewsTests' --logger 'console;verbosity=normal'
```

Initial candidate original59398 terminates exit0:95passed,0failed,0skipped,1.0051minutes. It includes21 allowance
cases and the unchanged authenticated composer/public workflow/ledger/launch/window coverage.
The final code preserves focused Refresh across unchanged clock ticks and updates future-time,
expiry and usable-reset transitions without another acquisition. Feed loss disables the action.

Full App command:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --logger 'console;verbosity=normal'
```

Initial candidate original6244 terminates exit0:296passed,0failed,0skipped,1.4303minutes. Source
and tests were unchanged after its focused run; both reviews then found the repair below.

## Review repair

The correctness review identifies that invoking the adapter initially on the UI thread lets
its own unsuffixed awaits capture the dispatcher. Existing controlled delegates used
ConfigureAwait(false), masking that production behavior. The design review also requires routine
pending/unavailable copy to omit runtime-close jargon, remove an unprompted entitlement clause
and avoid repeating the backend-freshness limitation.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~ContextCapturingReaderMustDrain|FullyQualifiedName~PendingAndFailedRefresh|FullyQualifiedName~UnknownAcquisitionsHaveNoCurrentNumericMeter' --logger 'console;verbosity=normal'
```

Original85356 terminates exit1:5passed,3failed,0skipped,20.6430s. One genuine lifecycle failure
holds the actual headless UI thread at shutdown for the unchanged10-second assertion while a
reader with an ordinary captured await receives its held release from the thread pool. Original
action/window/owner tasks cannot drain. On RED, finally resumes normal async UI pumping and joins
every original before deleting owned paths. The other two failures assert unwanted copy in
pending/unavailable panes. These are runtime assertions after successful compilation/setup.

The App-only repair launches complete acquisition off dispatcher after publishing the original
task, preserving coalescing/cancellation and close joins. Existing controlled scenarios gain
causal entry barriers instead of relying on synchronous delegate invocation. The100% case
continues to assert unchanged canonical events rather than a proof disclaimer. All source values
and account/reset/session unknowns remain available; no close ACK or exit-policy change is added.
Using the same affected command above, original16200 terminates exit0:96passed,0failed,0skipped,
1.0333minutes, including22 allowance cases. The captured-context regression now passes without
dispatcher pumping, and pending/unavailable panes omit engineering proof jargon while preserving
actual values and relevant unknowns. Updated controlled reading/unavailable/account images are
locally re-inspected; unchanged Night frame and compact meter grammar remain as described above.
Using the same full App command above, original47231 terminates exit0:297passed,0failed,0skipped,
1.4736minutes. Production and tests remain unchanged after repaired affected16200; only the final
component result is updated before follow-up freeze. No actual SDK/quota/auth/model/native UI
or source-display comparison accompanies this repair.

Controlled local images are written to the test output Rendered directory:
f4-account-headless-controlled.png, f4-exhausted-headless-controlled.png,
f4-reading-headless-controlled.png and f4-unavailable-headless-controlled.png. They are headless
test-authored data, not native screenshots or actual source-display comparison. Local image
inspection compares the current six-region frame and the budget design's meter/unknown grammar.
The single neutral account fill deliberately replaces the design's three attributed segments
because account/session/period evidence is absent. Details use the existing side panel rather
than implementing the later multi-harness sheet; no hearts, handover or example quota values
are adopted. Exact values and further windows remain scrollable, with Refresh at the top.

Actual supported same-account/window comparison against Copilot's own account display remains
required and unrun. No native UI/CUA/browser automation, actual SDK/quota/auth/model query,
reference execution, integration/full-solution/platform test or whole-track acceptance is claimed
by this component's controlled evidence.
