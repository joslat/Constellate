# Playback marks and selected source in the Inspector

The guided checkpoint exposed two separate problems. Workspace playback
redrew the graph with full-opacity marks even though Timeline had an
arrival effect. Selecting a file opened its receipt while the verified
source lived in a different review panel.

Play now opens Connections from read-only Workspace Activity. The
Workspace rules, sessions, deliveries, files, checks and run groups fade
in at their observed times. Timeline uses the same 420 ms fade and
short glow for new marks. Previously visible marks keep their state
across ticks. Less motion settles the animation immediately. Tasks and
Archive keep their own history views and the time slider.

Selecting a file in Timeline or the Workspace graph opens Inspector
at its exact recorded source when the active checkpoint or replay
package has verified bytes. The same file keeps its text selection and
scroll position during refresh. A receipt with no retained bytes reports
that the source is unavailable. The local checkpoint check still needs
its original explicit paired inspection. Back to checkpoint task returns
to the latest observed clock and the current Workspace Activity step.

## Preserved Windows package evidence

Clean `82c9c33` built a 689-file Windows engineering kit with the
earlier Part 02 improvements. It passed both keyless replays, the
published-package audit, five Relate and 18 Copilot CLI notice checks,
and two headless startup checks on the same workspace identity with
zero model starts. The recorded proof SHA-256 matched `092a431` at
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The genuine j11 export verified all 140 events read-only against the
eleven packaged product modules. The 18-test packaged follow-up passed
17 and exposed a stale test expectation for the new missing-row copy.
The original result is retained.

The exact native qualification probe still refused file and directory
symbolic links with Windows error 1314 on this account. Full Windows
confinement remains open. Private source, package and capability receipts
are under `D:/Constellate/runs/Constellate-Windows-Guided-Checkpoint-82c9c33-20261204`.
The guided feedback and engineering checks leave uncoached D9, freeze
selection and the fresh H10 recording open.

## Guided Fixer stop and scoped discovery

In the open Part 02 run, the Fixer's discovery result offered both
`import.checkpoint` and `summary.format`. The retained frames show the
importer read followed by a `read_decision` call for `summary.format`.
The pinned recorder rejects a second or different decision before it
can qualify the role. The retained stream has no successful result or
write observation, and the Fixer's working copy matches the baseline.
The user had reached a stopped attempt, so there was no corrected file
for the walkthrough's second check. The original run was left in place.

In the updated app the trusted Claude Fixer registration gives its task
discovery only `import.checkpoint`. The host refuses other rule keys
before issuing a delivery. The separate observer keeps its original
authority. The Fixer still gets only the task ID on stdin. The existing
system policy asks it to read the single discovered decision once. This
change introduces no automatic repeat or composer action.

The guide now names **Review corrected files** and shows where to find
the local check and the passing result in the Essential workflow graph.
The screenshots use a controlled checkpoint and the already published
keyless recording. They contain no captures from the user's open run.

## Windows regression verification

The source run passed 149 affected App tests with zero failures or skips.
A five-case follow-up exercised the corrected review from the visible
What next card, captured its Inspector, selected the passing mark in the
Essential graph and opened the real recorded exporter directly from
Timeline. After the Fixer scope and Archive playback corrections, seven
focused cases passed with zero failures or skips. The controlled Claude
case exercised the real MCP discovery path, rejected an unrelated
decision, a different task and a proposal through the real host, and
kept the exact approved words through the verified 23-to-24 recovery.
Both independent reviewers accepted the applicable source behavior.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Playback-Source-20261204'
$app = 'tests/Constellate.App.Tests/Constellate.App.Tests.csproj'
$broad = 'FullyQualifiedName~LiveWorkflowTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~RecordedReplayTests|FullyQualifiedName~SelectionMotionIsFiniteAndReducedMotionReplayAndNewSnapshotsStayStill|FullyQualifiedName~BaselineGenerationTests|FullyQualifiedName~BaselineRecoveryTests|FullyQualifiedName~FixedSourceRecoveryTests'
$focused = 'FullyQualifiedName~ControlledClaudeCohortRunsInspectedR1AndR2AndTracesExactComposerWords|FullyQualifiedName~ClaudeModelAndObserverCredentialsHaveDifferentAuthority|FullyQualifiedName~WorkspaceGraphFadesInNewMarksDuringPlayAndHonorsLessMotion|FullyQualifiedName~OwnedTaskKeepsItsClockAndEvidenceAcrossTimelineAndMemory|FullyQualifiedName~ActualRecordedDataRendersFencedReadOnlyStoryWithoutInventedTypingOrControlCheck|FullyQualifiedName~CompletePublicActionsUseDeliberatelyInspectedTestAuthoredSourcesAndExactHumanWords|FullyQualifiedName~UnconfirmedRecordedCheckRetainsActualMeasurementWithoutARepostOrAdoptedReceipt'
dotnet test $app -c Release -m:1 --no-restore --artifacts-path "$trial/checked-artifacts" --results-directory $trial --logger 'trx;LogFileName=verified-affected.trx' --filter $broad
dotnet test $app -c Release -m:1 --no-restore --artifacts-path "$trial/exact-artifacts" --results-directory $trial --logger 'trx;LogFileName=fixer-and-playback.trx' --filter $focused
```

The two runners used the verified Windows Relate binary from the
`82c9c33` kit and separate test workspaces. Earlier compile and settle-time
failures remain beside the terminal receipts. No paid model started
during these tests. A successful live Fixer run on the corrected branch
remains unverified.

### Source inspection in the current Windows archive

The `9fea4a6` replay-only ZIP's exact packaged UI and Relate binary opened
the bundled 22-event recording at 1440 × 900 and 1100 × 760. The probe used
routed clicks on the file circles after bringing each into the Timeline
viewport. The source opened at the top of Inspector without a second
review action. Essential showed the code and its producer. Full detail
added the exporter’s artifact ID and digest while retaining its code box
and exact content.

All three versions matched their bundled SHA-256 values. The verified
outputs were the Control’s `SummaryExport.cs`, the Importer’s original
`ImportBatch.cs`, and the Fixer’s corrected `ImportBatch.cs`. Rewinding
from event 132 with **History Impact** reached the human approval at event
103. The future Fixer file and its source disappeared. Selecting the
Control at that clock opened the same exporter bytes. The first probe
stopped at a combined rewind assertion. The corrected probe verifies
the clock at event 103 and the absence of the future file separately.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Windows-RecordedSource-20261204'
python (Join-Path $trial 'Verify-RecordedSource.py') --stage
dotnet build (Join-Path $trial 'probe/RecordedSourceProbe.csproj') -c Release -p:NuGetAudit=false
python (Join-Path $trial 'Verify-RecordedSource.py') verified
```

The private `verified-verification.json` receipt SHA-256 is
`490B54E20434353DE77EFBA49312EB3853A51E48524B5304E3326BB091CCF8C5`.
The walkthrough shows the narrow native exporter capture. Long lines can
be scrolled within the code box. Both inactive desktop runs stayed read-only,
closed their Relate children and preserved the archive and payload hashes.
Independent correctness and specification reviews checked the archive and
source hashes, both viewport results, and the route shown in the guide.
Both scoped reviews passed. The tracked PNG matches the narrow Essential
capture byte for byte. Windows OCR found zero configured private markers.
This checks the public recorded file views. The human D9 review and fresh
live H10 recording remain pending. No model ran.

## Prepared Windows walkthroughs

`e1eba84` produced a clean 689-file Windows kit, with manifest SHA-256
`B72E079F36D092965E45D8C19DF57F092BE7BD6AC5B8DB5FC2F9C09E7FA044CC`.
Both packaged keyless routes reached 24 rows, closed their Relate
children and kept the exact direct proof from `092a431`. The missing-key
guard refused startup before writing a workspace. Two headless opens
preserved one workspace identity with zero Claude starts. A copied
viewer bound to the eleven package modules read the original 140-event
j11 history with the composer unavailable.

Seven tests ran against the eleven matching package modules with zero
failures or skips. The TRX SHA-256 is
`DB6703F53F021CEC205575120B5496C3AD8BC57FF7D553DB5D75D0B303D7EEFE`.
Forty-one Claude request and role tests passed on the same source. Their
first attempt placed the artifact directory outside the repository and
failed fixture checkout lookup. Running with artifacts under the
checkout supplied that existing dependency. Both attempts are retained.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Windows-Playback-Fixer-e1eba84-20261204'
pwsh -NoProfile -File (Join-Path $trial 'Verify-CurrentKit.ps1')
pwsh -NoProfile -File (Join-Path $trial 'Verify-KitAndSavedHistory.ps1')
pwsh -NoProfile -File (Join-Path $trial 'Run-PackageAppTests.ps1')
& 'C:/git/Constellate/Open-Constellate-Replay.cmd' -VerifyOnly
& 'C:/git/Constellate/Start-Constellate-Live.cmd' -VerifyOnly
& 'C:/git/Constellate/Start-Constellate-Live.cmd' -FrozenSource e1eba84 -VerifyOnly
& 'C:/git/Constellate/Open-Constellate-Review.cmd' -VerifyOnly
```

The four shortcut preflights exited 0 from D:. The replay and live
shortcuts selected `e1eba84` for new launches at that point. The participant
shortcut verified the 121-file `31bbd1e` viewer and original 140 events.
The launch preflights ran headlessly and preserved the original
workspace data and viewer. They used zero model calls. The formal freeze selection,
fresh H10 recording, full confinement and redistribution remain open.

Steps 5 and 6 now point to the exact passing-result button and its
corresponding lower-right graph mark. The guide also shows the PowerShell
reopen command and can fill it from a pasted Windows workspace folder.
The command helper passed a PowerShell parser check with plain paths,
spaces, straight and curly apostrophes. Clipboard and manual-copy fallback
behavior were verified. The original guided workspace still has both its
identity and Relate store.

## Reopen and read-only review for populated workspace copies

Three earlier populated Windows walkthrough workspaces were copied to
separate disposable repositories. Before copying, the originals had no
running walkthrough App or Relate child. The original workspace files
kept their hashes. Live startup was exercised on the copies through the
headless verification command with the earlier `e1eba84` kit and the
current `1b8a500` kit. A local fixture key was used with no model run.

| Copied history | Earlier and current live startup | Preserved evidence |
| --- | --- | --- |
| 129 events, four sessions | Both exited 1 during startup. The current diagnostic located the refusal in `.mind` reconciliation. | All events and receipts, two files, the failed check, the recorded approval and both rule heads |
| 79 events, three sessions | Both opened successfully. The current owner read all 79 events. | All events and receipts, two files and both rule heads |
| 109 events, three sessions | Both exited 1 during startup. The current diagnostic located the refusal in `.mind` reconciliation. | All events and receipts, two files, the failed check, the recorded approval and both rule heads |

All three copies were recognized as distinct physical Git sources. The
two refused copies each had two revisions in the working `.mind` graph
beyond an empty committed baseline. The successful copy had an empty
working graph and established a new source checkpoint. The original
source checkpoints remained available. Reopening a relocated copy is
separate from reopening the workspace at its original path.

For the two refused copies, a private read-only viewer loads the pinned
canonical exports and opens at the failed check in Inspector. The
exports retain the recorded approval and its linked history. Both
viewers opened at 1440×900 on inactive Windows desktops and closed
normally with composer authority unavailable. The exports kept their
hashes. The private viewers use the existing App projection and stay
disconnected. The j11 participant launcher uses its separate 140-event
recording.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Populated-Walkthrough-Reopen-20261204'
Get-Content -LiteralPath (Join-Path $trial 'comparative-startup.json')
Get-Content -LiteralPath (Join-Path $trial 'relocation-verification.json')
Get-Content -LiteralPath (Join-Path $trial 'private-viewer-native-verification.json')
```

The private launchers in that directory are `Open checkpoint history (129 events).cmd`
and `Open checkpoint history (109 events).cmd`. Two independent reviewers
accepted the copy, reconciliation and native read-only evidence. The
test covers relocation and review of these copies. Live resume, formal
D9 and full portable B7 remain open.

### Restore a committed baseline on a private copy

On 4 December the exact `d85814c` Windows kit verified headless live
workspace startup and shutdown on new private copies of the 129- and
109-event workspaces.
On the same copies, startup first refused while Git had no committed HEAD
and the working `.mind` contained the already approved revision history.
The retained source check identified two working revisions and one human
interaction in each case.

For each copy, a local Git commit pinned the existing `.mind/.gitignore`
and the four exact note files for the decision, two revisions and human
interaction. The commit used a disposable local identity and disabled
hooks and signing. Each committed blob matched the bytes in the original
working copy. The two copies had no remote. The normal startup and
shutdown check then passed twice per copy with zero Claude turns.

Read-only queries of before, refused and recovered Relate snapshots
verified the entire canonical prefixes, all event receipts, both heads,
one original approval and its exact backward lineage in each case. The
workspace identities stayed the same, and the original source checkpoints
were preserved. Each recovery added one checkpoint pinned to its new
local commit. The second startup kept the same recorded facts and
checkpoint. All original workspace files, retained copies and 696 kit
payload files were unchanged. One retained research copy already had a
different WAL hash from the older inventory, so the new trials used the
verified original bytes as their copy source.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Migrated-Workspace-Baseline-20261204'
python (Join-Path $trial 'Verify-LocalBaselineRecovery.py')
python (Join-Path $trial 'Verify-RecoveredLineage.py')
```

| Private receipt | SHA-256 |
| --- | --- |
| `verification.json` | `5878F9A86C04CBE902746540A038E7AE6ECED1AF34A7A44A258E1104E528F8C8` |
| `lineage-verification.json` | `270973A36D6CEE780E98F2891BB9AC4850A1ABA53A1249CC32E98204DE4FA496` |

This establishes a bounded Windows recovery for the tested relocated
copies with no pending exports and exact already approved notes. A
recovery with divergent notes needs separate review. The product's
startup guard and human-only approval path were unchanged. The check
exercised headless startup. Resuming a prior Claude chat, the D9 review
and full portable B7 remain open.
Both independent reviewers checked the pinned source, original approval
and copy boundaries.
