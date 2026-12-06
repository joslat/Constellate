# Live checkpoint walkthrough and file review

During the guided Part 02 run, the user reached the measured baseline
and pending proposal. Importer and Control needed a plain-language
explanation. The file previews closed after the baseline check, and
`Missing: 17` could read like a count. The selected file’s Inspector
also looked like a duplicate of one of the two previews. Conversation
could show no captured messages for the selected evidence even while a
proposal was waiting elsewhere in the workspace.

The [walkthrough](../walkthrough.html#live) now explains each role and
what the local recovery check runs. It shows where to start, review
files, read the baseline and open the pending proposal. The images are
controlled captures of the App using test-authored files. The guide names
the labels in the existing prepared Windows kit and the development
build where they differ. The user's open workspace was left in place.

The development App now describes the local recovery check by name,
spells out a missing row number, and keeps already reviewed bytes
available through **Show reviewed files** during the active run. This
control shows the existing inspection and grants no repeat execution
or composer authority. The role appears above each preview. Artifact
IDs and hashes are in Full detail, and a plain filename is displayed
once in its selected-file Inspector.

The updated public-action test exercised both file pairs through the
actual local recovery check using controlled coding output and real
Relate. The baseline showed **Missing row: 17**, recovered 23 rows and
retained both source previews for reopening. The fixed check recovered
24 rows and kept the original Control. Reopening the previews left the
check count unchanged and exposed no repeat Run control. A separate
measurement case showed the observed 22 rows and missing rows 17 and 18.

The affected headless tests passed 4 of 4 with zero failures or skips.
The two workflow cases were joined by the Timeline and Inspector
selection case and the imported-rule provenance case. A separate capture
probe clicked the visible Workspace review button and showed both source
previews and the Run button in Inspector. Test output, `walkthrough-final.trx`,
and captures are under `D:/Constellate/runs/Constellate-02-Walkthrough-20261204`.

```powershell
$trial = 'D:/Constellate/runs/Constellate-02-Walkthrough-20261204'
$cases = 'FullyQualifiedName~CompletePublicActionsUseDeliberatelyInspectedTestAuthoredSourcesAndExactHumanWords|FullyQualifiedName~ControlledNonStoryMeasurementIsDisplayedAsObserved|FullyQualifiedName~TimelineAndInspectorShowSeparateFactsAtTheSelectedClock|FullyQualifiedName~HeadlessImportedRuleIsLabelledSourceHistoryAndNeverEnablesComposerApproval'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --artifacts-path "$trial/artifacts" --results-directory $trial --logger 'trx;LogFileName=walkthrough-final.trx' --filter $cases
```

No paid model, native desktop input, or full platform suite was used for
this follow-up. The guided operator feedback is separate from the
five-task D9 participant review.

The live launcher now prints an absolute PowerShell reopen command.
The bounded headless probe ran the printed line from another folder
against the prepared default and the `092a431` freeze option. Both
workspaces retained their identity. Paths with spaces and apostrophes
round-tripped through PowerShell, with no model starts or desktop window.
The private probe receipts are under `D:/Constellate/runs/Constellate-Walkthrough-Reopen-20261204`.
