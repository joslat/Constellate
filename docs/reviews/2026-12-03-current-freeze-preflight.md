# Freeze preflight for `d97c32e`

3 December 2026. The engineering candidate is clean source
`d97c32eb5da47f5dca6561852bc9a3008c76cc52` on `C:\git\Constellate`.
It includes reviewed retraction and the bounded Overseer rule check.
Both platform runs use this same source. The Windows kit manifest retains
`ReleaseReady=false` while the human and platform gates are open.

## Windows x64

The native self-contained kit contains 669 files. The relocated manifest
SHA-256 is `22045B87B867773B4406C38481DE400CF6D8B6D4F104579365E1E8965CAEA759`.
The packaged `Constellate.App.dll` SHA-256 is
`741A3146EE8B413F2DD7181825CE24AF1F2E3E5AD3087AEBEC21D866979E83D8`.

| Check | Result |
| --- | --- |
| Relocated keyless authored replay | 21 events, 24 passing rows |
| Relocated keyless public recorded replay | 22 events, 24 passing rows, exact approval words and expected stale holders |
| Package inventory and original Relate children | Kit byte hashes matched and both children had exited |
| Bundled Copilot and Relate notices | 18 and five checks passed |
| Artifact refusal fixtures | 21 passed |
| No-model startup and reopen | Both exited successfully with the same Git workspace identity and zero Claude starts |
| Original native j11 history | Headless verification loaded all 140 events read-only and checked the selected Timeline positions, including the pending request at event 95. It reported four sessions, two rule heads and two checks. The viewer inventory and original recording each matched their pins. |

The pinned Relate CLI cloned the closed public-recorded replay and returned
one direct proof row containing 23 rows before, row 17 missing, 24 rows
after, the separate Control, and the exact approval sentence. The authored
preview produced zero rows for the same query. Each replay store had five
files and both stores and snapshots kept their hashes. The recorded `.rl`
SHA-256 is `4229908D84E0999D4ADA91DBAE37DFB4A7A1504B79EEFCBC38195984D12BB98D`.
[Tracked proof query](../../demo/checkpoint-proof.cypher)

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory .relate/freeze-current-d97c32e-20261203/windows/kit
pwsh -NoProfile -File .relate/freeze-current-d97c32e-20261203/windows/RecordedRehearsalChecks.ps1
```

To open the separately verified viewer with the current packaged product
assemblies and the original j11 recording, use the following locally.
The established participant package and the five-task scoring protocol
are linked from the freeze guide. [Participant walkthrough](../acceptance/ui-ux-legend.md)

```powershell
Set-Location C:\git\Constellate
$viewer = (Resolve-Path .relate/freeze-current-d97c32e-20261203/windows/saved-history-viewer/Constellate.SavedHistoryReview.exe).Path
$recording = (Resolve-Path .relate/takeover-20261202/j11-canonical-private.json).Path
& $viewer show $recording
```

File and directory symlink creation both returned
`NewItemSymbolicLinkElevationRequired` on this Windows account. That
keeps the native Windows confinement test open. The engineering proofs
above used the existing account and made no model calls.

## Windows and Linux test findings

The original full Windows App invocation used the exact packaged product
assemblies and pinned Relate. It passed 681 of 682 cases in 974.4 seconds,
with 118 unchanged input hashes. It exited 1 with the harness filter
assertion as its sole failure. The original XML and binding receipt are in
`windows/complete-app-suite` under the private evidence directory.

The original Linux solution run completed 11 test projects. It passed
3,873 of 3,876 cases and exited 1 at the test stage. The App project
accounted for two failures, and the Store project accounted for one.
The command stopped before the Linux kit build and relocation stages.

```powershell
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
```

The original Windows and Linux App suites both found that the harness filter
test still expected an unchanged navigation version. The product now treats
the filter as navigation so a pending Overseer grant becomes stale. The
corrected test keeps its live clock, historical selection and approval
checks and expects one navigation change.

The original Linux App suite also failed when observing a graph node after
release. The spring can advance while the headless mouse helper drains the
dispatcher. A first focused correction sampling immediately after that
helper still failed on both platforms. The final test samples within the
handled canvas release event instead, then verifies the exact return to the
anchor. The separate reduced-motion path still checks immediate return.

All 10 focused Harness Filter, Memory Graph and Overseer Guidance tests
passed on Windows and native Linux with the corrected tests. The original
reports and the intermediate failing focused runs remain in the private
evidence directory. No model ran.

The Store failure reproduced on both platforms. The static seed predates
artifact `observedSequence`, which the replay now derives from the original
file observation. The revised test attaches the expected sequence to the
isolated seeded graph from the authored input, then compares every node,
relationship and property as before. The public seed and product are
unchanged. Both focused Store cases passed on each platform. Two independent
reviews accepted the three test corrections within their stated scope. A
full run with all corrected tests remains open.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --filter 'FullyQualifiedName~CheckpointStoryTests|FullyQualifiedName~FileDigest'
```

## Public source preflight

All 1,211 extracted archive files matched their Git blob bytes. The
redacted scan of the history delta `fba62d8..d97c32e` reported zero
findings. The tree scan exited 1 with the same three previously reviewed
alert locations. The archive excludes local stores, snapshots and
reference paths. Its SHA-256 is
`F5276BE758E6669951406019CDDEE2F7C44F7C134119E68449F6CC93FD2D280E`.
[Earlier source preflight](2026-12-03-public-source-preflight.md)

Two independent reviews checked the archive, Windows kit, direct Relate
proof, original recording and viewer pins. The report distinguishes
headless verification from the prior native walkthrough setup and records
the scan scope and the separate freeze decisions.

The private receipts are under `.relate/freeze-current-d97c32e-20261203`.
Candidate selection, the five-task human walkthrough, physical keyboard
check, fresh H10 recording, full native Windows confinement, native macOS,
and fresh-person release acceptance remain open.
