# D15: account allowance windows and reported resets

18 November 2026. Uncommitted App-only candidate on `track/allowance-views-app`, from accepted
`75753fd1decfe92792daf6cbaa02afba2454f7b4`. The clean prior `track/worktree-bands-app` at
`0dc1a616eaa29d5254a004ecdfc51d2643f943c3` is preserved. Budget worktree/stashes and all earlier
proofs are untouched. [ObservedAllowance.md](ObservedAllowance.md) retains the historical F4
Copilot evidence; this increment extends its production routing without weakening that source.

## Observable behavior and ownership

The existing live allowance chip opens a source selector and explicit Refresh action. The source
defaults to the owner's actual coding harness. Selecting Copilot, Claude Code or Codex changes
only the account report; it never changes coding Harness, starts a session, or writes a ledger
event. In particular a Codex account report does not create an attached Codex coding session.
Startup, navigation, source switches and clock ticks never read accounts. History/replay and
borrowed connections receive no owned current values or account actions.

The qualified Budget readers remain unchanged. One small AllowanceReport carries BudgetReading
plus optional typed Claude/Codex metadata; each closed HarnessId has its own original task,
immutable snapshot, cancellation state and failure outcome. Existing Copilot delegate injection,
Allowance and RefreshAllowanceAsync(ct) call sites remain. Same-source concurrent calls join the
published original task; later explicit reads get fresh state. Different source tasks remain
separate, including unselected pending reads. Captured source identity cannot follow a later UI
choice; stale source controls cannot refresh another source.

Acquisition starts on Task.Run, with no scheduling cancellation that could strand a published
completion. Reader awaits, source directories and native discovery checks are off dispatcher.
Cancellation and owner closure are checked after the original await and again before publishing.
All published source tasks are joined on owner closure, before coding/HTTP/Host/store release.
The existing window action/close guards retain UI-started original tasks and settle without a
live dispatcher. A late success cannot publish after cancellation/closure. A reader exception
after cancellation also leaves the original task cancelled, with no unavailable report published;
caller and owner-lifetime cancellation are checked under the same publication lock. Reading.Windows,
Codex bucket dictionaries and reset-detail rows are defensively copied; scalar records stay shared.

Native paths are explicit trusted local configuration, using existing absolute native-file
patterns, with no shell wrapper/login/auth copy. Claude coding's configured executable can serve
its account reader; distinct account paths do not imply coding attachment. Missing executables
produce configuration-needed/unreported. Copilot retains StrictCopilotQuotaReader and original
field-presence protection. Codex uses a separate private allowance root (local application data
by default), checked outside Git before creating its fresh child; it does not use the selected
checkout's operational run/store path. Its accepted reader independently verifies physical cwd
and policy. This adds no provider framework, model route, contract, quota parser or persistence.

## Presentation

The selected chip uses the tightest valid reported percentage with the existing80% mark. The
pane lists every reported window, with the source label, percentage and literal reset date;
Codex's literal duration is in secondary bucket details. The unsplit account total explicitly
leaves used-before/session-added values unreported. Pending, interrupted, unavailable, unverified,
future and expired acquisitions have no current numerical meter or reset hearts. The local clock
only changes presentation. Backend freshness and match to the coding account stay unverified;
quota/reset/ordinary permission does not establish a stopped or recovered session.

Codex's reported Int64 reset count appears before up to four vector hearts. Conversion clamps
to4 while still Int64; the displayed count remains exact, including values above2^53. Zero has
one struck hollow heart; missing count has no invented0 or hearts. Nullable/omitted/empty/capped
detail lists remain distinct. Omitted expiry says not reported; explicit null says non-expiring.
No local expiry/status/detail calculation changes the authoritative count. Claude's manual reset
balance stays unreported for F9; Copilot has no reset row/hearts.

Credits, extra usage, spend limits and ordinary usage permission stay separate from quota and
provide no spending action. Source/acquisition/verification metadata and literal request/flag
details are secondary expanders. Headings wrap; missing individual fields remain unreported,
not0/false. There is no editor, payment/reset/transfer control or hand-over launch.

The inspected controls follow current application.md Budget550+, screens.md Budget and mockup27:
Night surfaces, harness hues, an80% gauge mark, coloured/hollow/struck hearts and no red hearts.
The package reuses the existing scrolling Inspector pane with one source selector rather than
adding Presence or a new multi-provider screen. No session-share segments are invented from the
design's example numbers. Controlled headless captures have a visible synthetic/no-vendor-read
banner and labelled filenames; they are implementation previews, not native desktop screenshots.
Captures use1440x1600 for full long-pane inspection and1440x900 for unavailable state. The existing
canvas stretches vertically at the taller size; its layout/positions were not changed by D15.

## Verification

From the isolated App worktree:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~Allowance|FullyQualifiedName~DefaultReplayAndExplicitLiveModesKeepTheirOwnOptions|FullyQualifiedName~InvalidSelectionIsRejectedBeforeResourceStartup|FullyQualifiedName~TrustedLaunchSelectsOnlySupportedHarnessAndNativePath|FullyQualifiedName~CohortAdmissionRejectsUntrustedOrImplicitExecutionBeforeOpening|FullyQualifiedName~CohortOptInDoesNotAlterOrdinaryStartupOrReplay' --logger 'trx;LogFileName=d15-allowance-v4.trx' --results-directory .relate/d15 --logger 'console;verbosity=minimal'
dotnet build src/Constellate.App/Constellate.App.csproj -c Release --no-restore -m:1
```

Repaired candidate: original 39829 terminated exit 0 with **62 passed, 0 failed, 0 skipped**,
2m26s. This comprises 25 retained AllowanceTests, 14 D15 cases, one deliberately updated Claude
presentation case and 22 existing pure admission cases from the five methods named in the filter.
The TRX has 62 results/definitions/entries, with no errors/timeouts/unexecuted cases. All ten
candidate source/test/note pins match before/after the run; only this component note changed
afterwards. App build-v3 completed exit 0, with 0 warnings/errors, 2.18s.

The required correctness repair has a genuine deterministic RED: original 16300, exit 1,
0 passed/1 failed. Its controlled reader enters; the caller is cancelled, then the retained gate
is released and the reader throws IOException. Frozen v1 incorrectly returned unavailable successfully instead
of cancelling. The same test passes on the narrow catch-publication fix (original 72045, exit 0,
1 passed/0 failed), and in the final 62-case run. It asserts Cancelled=true, no Reading/Report,
and an unchanged other-source snapshot. Existing all-source owner-close/join assertions remain.
No production source other than that catch-publication block changed after the v1 freeze.

Previously frozen v1 original35231 terminated exit0: **39 passed,0 failed,0 skipped**,2m29s. This is25 retained
AllowanceTests,13 new D15 cases and one deliberately updated Claude presentation case. Completed
TRX contains39 results/definitions/entries and zero errors/timeouts/unexecuted cases. All source/
test pins match before/after. Build-v2 completed0 with0warnings/errors,2.23s. Logs/TRX/exits and
source manifests remain ignored under `.relate/d15/`.

V1 stopped before tests at test-only cancellation-token analyzer errors, retained/excluded from
behavior RED. Original64352/v2 completed38passed/1failed, exit1: the old Claude-ready test required
all allowance chips hidden before Claude readers existed. D15 intentionally supplies Claude's
own unreported chip. That test now preserves actual Claude identity, no Copilot report, zero
account reads on open and no action until the pane is opened. This is an explicit scope update,
not a production defect or weakened data assertion. All25 original Copilot tests passed unchanged.

The new checks cover deliberate refresh/navigation/source isolation, all-window/tightest display,
unknown versus0/large counts, count-versus-rows/expiry presence, pending/failure/expiry hiding,
off-dispatcher reads, all-source original joins and late success rejection, vendor collection
copying, separate private Codex state, missing-native configuration, history isolation, no new
coding attachment and unchanged canonical events. Fixtures use controlled readers/coding with
real owned local Relate/Host; they make no real vendor/profile/account/model calls. Four final
controlled PNGs (Claude windows, Codex capped resets, Codex0 and unavailable) were inspected;
the initially clipped credit-heading was wrapped before the first passing run. Those four v1
PNG bytes were hash-verified and archived under the ignored `.relate/d15/render-v1-61904f34/`
before the repair rerun. Fresh v2 capture hashes are recorded separately; the cancellation-only
repair changes no presentation, so the accepted v1 visual assessment is retained without a
cosmetic rerun. Old RED/TRX/log/exit/freeze artifacts remain unchanged.

Optional live launch configuration, **not executed as a GUI/native-account qualification here**:

```text
--claude-allowance-executable ABS_NATIVE_CLAUDE
--codex-allowance-executable ABS_NATIVE_CODEX
--allowance-root ABS_PRIVATE_DIRECTORY_OUTSIDE_GIT
```

These extend existing --live/--dotnet configuration. Omission remains unknown/configuration-needed;
coding selection still accepts only its prior Copilot/Claude choices. README/shared setup changes
belong to Root. No actual vendor-through-App refresh, native GUI/CUA, protected recording, external
reference build/copy, full App/solution suite or current macOS/Linux acceptance ran. The worktree
reference index is absent; no reference code was required or reused. The v1 design audit closed
with no findings; correctness identified the cancellation repair above and no second behavior
issue. Both final repair rechecks and Root integration/current-frame review remain pending.
F9, hand-over and whole-phase acceptance
are not claimed by this candidate.
