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
are under `D:/Constellate-Windows-Guided-Checkpoint-82c9c33-20261204`.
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
$trial = 'D:/Constellate-Playback-Source-20261204'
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
