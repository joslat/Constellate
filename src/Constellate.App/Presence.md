# D11: observed Presence

19 November 2026. App-only candidate on `track/presence`, based on accepted memory
`6fbca5654abdec2a6a22b3be4720d4ba485a2f48`. All 17 accepted G4/D8 files matched
freeze `E4B1BE35C54E3EB4B810715530008A27025CB98E459D4A2146F90316DB56C9EF` and were
preserved with one targeted include-untracked stash
`9111bf68c825b2e9274827d52a8b0a521e296c7e`. The old memory-search branch and all prior
D7/F9/D15 stashes and ignored evidence remain. An initial sandbox-refused index write
made no mutation; bytes were reverified before authorized preservation. No reset, clean,
commit or push.

## Known scope and observations

Presence is the first rail view and Ctrl+1. It shows three supported allowance-reader
cards and exactly the workspace loaded in this window. The heading and footer say so;
unknown workspaces are not claimed absent. Open workspace returns to the same loaded
canvas, clock, selection kind/id and tab. It never opens another store, starts coding,
returns to Live, scans disk or switches a selected repository.

The persistent home store/workspace registry remains the design's separately deferred
Should (`D11-HOME`). No database, writer, registry file, cross-store query or fabricated
sample workspace was introduced. The row uses the loaded workspace identity/name and
fenced observed task. A task is derived from sessions only when all observed sessions
report one identical task; mixed or unknown assignments stay unreported. Current owned
startup facts expose only the already-bound checkout and supplied configuration, with
selected versus private location explicit. History does not inherit today's startup facts.

`PresenceProjection` is pure. It counts loaded observed Session starts and positively
reported ends; a missing end is labelled "end not reported", never working, resting or
currently running. Pending proposals and current pending file edits are recorded items
to review; zero does not assert that no other request exists. Raw/unrecognized/future
effects are excluded by the existing scene fence. "Last projected event" is the last
projected event's reported time, not a promise of machine-wide activity or freshness.
Account allowance is never labelled workspace usage; "Used here today" stays unreported.

## Existing allowance and reset facts

The cards reuse D15 allowance snapshots and `BudgetPolicy`, with one shared small
`AllowanceDisplay` validity calculation for both surfaces. They show reported windows,
the tightest valid gauge, literal source resets and acquisition, keeping unknown versus
zero, pending/interrupted/unavailable, future acquisition and five-minute expiry distinct.
The gauge remains unsplit and backend freshness/coding-account match remain unverified.
Configuration, a supported reader or a report does not create a coding attachment.

Like existing D15, an independent retained account report can remain visible in the
owned live clock when the ledger feed is unavailable. Its source/time and uncertainty
stay explicit; refreshing and all mutations still require a healthy feed. History,
replay and borrowed windows omit current account reports and refresh controls.

Codex shows its exact authoritative Int64 reset count, then up to four hearts. Missing
count is not zero; detail rows never determine or decrement it. Existing allowance
details preserve missing/null/empty/capped rows, omitted versus non-expiring expiry,
ordinary permission and credits/spend metadata separately from quota. Copilot has no
hearts. Claude uses only F9 Applied settings at/before the displayed sequence, with
entered basis/date/expiry/clear facts. Later edits/clears cannot overlay earlier states.
Saved manual counts do not silently change with time. No reset, payment or usage-page
launch control was added.

Opening Presence, choosing a card, ticking status or opening the workspace performs no
account/model/provider request. A card selects a typed local harness context and reuses
the existing allowance details. Its source picker keeps that context coherent. Only an
explicit owned-live Refresh uses the existing captured-source task/close behavior. The
Memory Ask UI callback is limited to its visible Memory route; trusted G4 backend APIs
and their original lifetime behavior are unchanged.

## Read-only navigation and retained drafts

Presence retains the backed ledger selection but gates composer candidate/target/file
authority and even an immutable lost-ACK file retry. Opening the workspace restores the
same retained retry eligibility without replacing its payload, identity, route or time.
Harness IDs never go through general ledger `Select(id)`, including collisions with a
pending Revision ID. The Inspector presents Presence context instead of an unrelated
pending proposal; the pinned composer explains the read-only view.

Checkpoint, hand-over and reset-editor actions are absent in Presence, and detached
mutation callbacks also check the view. Entry-editor generations are invalidated on
Presence entry so old count/date/kind/expiry controls cannot alter the retained draft.
Hand-over source and dirty-consent callbacks check their generation/view/closed state,
matching the existing exact-note/start guards. An already admitted original operation
still retains its normal settlement/close behavior; changing view does not silently
replace or repeat it.

## Verification and retained evidence

All owner verification is controlled, automated headless App/Host/Relate work. Account
delegates/coding are controlled; no actual vendor account, provider, harness/model,
native desktop UI, CUA, reset or payment action was run. Real-owner fixtures positively
close their original Relate children and four coding drains. No new process/lifetime
framework was introduced. Reference projects were neither read, copied nor executed;
`references.local.md` is absent in this App worktree. Existing App patterns and public
component APIs were reused inside this repository.

Ignored `.relate/d11/` retains every original:

- `build-v1` 89185: Release App build succeeded, 0 warnings/errors, 12.91s.
- `focused-v1`: fixture compilation failed on the Avalonia KeyPress argument shape;
  corrected from the installed package declaration after terminal, no behavior verdict.
- `focused-v2` 45294: 17/0/0 in 7s, before the later review repairs.
- `review-red-v1` 98160: genuine 0/2 in 12s. The picker left a Claude heading over a
  Codex report; detached F9 controls changed the retained count from 7 to 999.
- `handover-red-v1` 5546: genuine 0/1 in 7s. A detached source selector changed the
  retained hand-over source from index 1 to 2.
- `affected-v1` 95766: 169/0/0 in 342s, on exact D54 source/test pins, before the final
  one-line feed consistency alignment. This includes 19 new Presence cases and 150
  existing allowance/F9/G4/hand-over/file-composer/replay/window/launch cases.
- `feed-red-v1` 57958: genuine 0/1 in 6s. D15 retained the account report during a
  controlled feed failure while the Presence card hid it.
- `feed-green-v1` 67875: 1/0/0 in 7s on the final one-line alignment; the same case also
  proves disabled/no-call Refresh, exact retained report, later clear and old-clock balance.
- `final-build-v1`: final App Release build succeeded, 0 warnings/errors, 2.97s.
  Discovery-only reports exactly 481 expanded App cases; this is not a full-suite pass.

The exact affected filter is retained in `.relate/d11/affected-v1/filter.txt`. Commands:

```powershell
$filter = 'FullyQualifiedName~PresenceTests|FullyQualifiedName~FileCandidatePresentationTests|FullyQualifiedName~AllowanceTests|FullyQualifiedName~EnteredResetBalanceTests|FullyQualifiedName~MemorySearchTests|FullyQualifiedName~HandoverTests|FullyQualifiedName~WindowTests|FullyQualifiedName~ReplayTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~DefaultReplayAndExplicitLiveModesKeepTheirOwnOptions|FullyQualifiedName~InvalidSelectionIsRejectedBeforeResourceStartup|FullyQualifiedName~TrustedLaunchSelectsOnlySupportedHarnessAndNativePath|FullyQualifiedName~CohortAdmissionRejectsUntrustedOrImplicitExecutionBeforeOpening|FullyQualifiedName~CohortOptInDoesNotAlterOrdinaryStartupOrReplay'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --filter $filter --logger 'trx;LogFileName=affected.trx' --results-directory .relate/d11/affected-v1 --blame-hang --blame-hang-timeout 5m
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --filter FullyQualifiedName~OwnedPresenceUsesExplicitSourceRefreshAndBlocksStaleWorkflowEditorsWithoutChangingCodingAttachment --logger 'trx;LogFileName=green.trx' --results-directory .relate/d11/feed-green-v1 --blame-hang --blame-hang-timeout 5m
dotnet build src/Constellate.App/Constellate.App.csproj -c Release --no-restore
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --list-tests
```

Three 1440x900 `presence-CONTROLLED-HEADLESS-{current,unknown,history}.png` frames were
inspected against current mockup 26/Night. Card headers/borders now align, the workspace
row/action stay above the fold, and the historical frame retains only its recorded
manual balance. The unknown frame is retained from the 169-case source: the final
feed-line change cannot affect its owner-null path; current/history were recaptured
by the final targeted case. Original pre-alignment and pre-feed images remain archived.
These are controlled headless captures, not native screenshots or actual account data.

The final scope is 10 App production paths, two App test paths and this note. No backend,
contract, shared docs, README, solution or other worktree was changed. Both final source/
evidence audits and Root's current full 481 App/build/authored-replay gate remain pending.
The final tiny feed delta has its own test; the 169-case pre-feed result is not relabelled
as verification of all final bytes. Unchanged memory actual/Host/G acceptance is reused
with its original scope. Manual/native/portable/release acceptance remains separate.
