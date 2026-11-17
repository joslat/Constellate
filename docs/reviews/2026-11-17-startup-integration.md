# B7 coherent startup integration — active

All local component prerequisites close before this integration starts: corrected Store publisher
117/0/0 with both source reviews, Host adapter209/0/0 with both reviews, and App startup/import/
views312/0/0 with both reviews. This is still B7 in the live phase, not later additions or full B7.

## Exact reviewed source handoff

Root starts from clean coordinating Main2e62f12. The committed platform checkpoint2deaf74
remains separately verified at eachOS1512. The following owned source/test folders are restored
and staged together; no intermediate schema-only change is committed or pushed.

| Area | Accepted source |
|---|---|
| Store source/tests including lifecycle and publisher | e827824ae875388ddf09319cc72b471546d03483; tested code2a10d677, final117 |
| Host source/tests | 6665c7d26de7f1190f30e7843e37e8d43fc89c2b; combined pointer verification209 |
| App source/tests | 0e05baab362b81e21fac76665790fc47092f423e; tested code3ca5e1a, final312 |
| Protected schema | 07dc0df9382ec0acd846f49e85615e773dde9b28; independently reviewed schema2 |

Root verifies `git diff --cached --exit-code <accepted-source> -- <owned-source> <owned-tests>`
for each folder pair: all return0. All33 staged paths stay within the three owned areas and the
explicit schema contract. No Mind-domain or other protected-contract difference is imported.
`git diff --cached --check` passes. Schema SHA matches
E8AF47F9F51C2B3FDC3EC94BA0AFC1083A93DB2926C73DA5155B85C32373A75C.

This exact-snapshot integration preserves newer Main changes outside those ownership folders.
New files are staged and included in the33-path diff; they are not omitted from review by an
unstaged-only stat. The working integration is not yet build/test/replay/platform accepted.

## Required caller integration and verification

Trusted startup/editor composition must reconcile a fresh observation, then explicitly invoke
RecoverExportsAsync. Immutable old lifecycle-request retries remain read-only. A genuine
behavior regression will establish the missing caller behavior before its bounded wiring fix.
This cross-component wiring is Root-owned and reviewed separately from the accepted snapshots.

Then restore/build and run affected/current full-solution tests, the authored headless replay,
independent integration rechecks and reviewed changed-source cross-platform CI. Exact outcomes
will be recorded here; no current integrated success is inferred from component totals.

File-candidate composer approval, stable restart/clone/fresh-session acceptance, actual Copilot
proof, F8 comparison and the remainder of B7/live/release work stay open. No actual Root store,
user-rule approval, SDK/model/native UI or reference-project operation has run in this handoff.

## Restore and real caller regression

`dotnet restore Constellate.slnx --verbosity minimal` exits0; five project assets restore and
17 are already current. Restored production dependencies compile on the combined tree.
Initial new-fixture attempts are explicitly not product REDs:28249 stops at the test's wrong
ObservedGraph property;83407 reaches proposal policy but lacks required bounded Check evidence;
the next compile catches the test's wrong Artifacts capability name. The fixture now uses the
existing Observed/Files contracts and actual owned file bytes plus a labelled controlled failure
fact, without weakening proposal policy or claiming a measured recovery check.

Original19320 then exits1 with one genuine behavior failure,19seconds: expected original export
Succeeded after selected-workspace reopen, actual Conflict. The unrelated note was reverted;
fresh reconciliation alone does not retry the original source-bound export. Durable result:
`.relate/startup-integration/b7-startup-recovery-behavior-red.trx`. No prior failed result is
overwritten by this separate fixture-corrected run.

Root adds explicit RecoverExportsAsync immediately after fresh reconciliation, before host/
coding scopes. This retains read-only immutable lifecycle retries and existing original approval/
receipt identity. The same real regression will verify recovered metadata, exact approved words,
unchanged control text and later native capture. Green/affected/full/replay/reviews/CI remain
unrun until recorded; snapshot App source differs only in this wiring and its regression.

## Frozen integration, source reviews and build

The same regression passes as original5909:1passed/0failed/0skipped,25seconds, durable
b7-startup-recovery-green.trx. It verifies original receipt identity, recovered Succeeded
metadata, exact approved words, unchanged control words and actual native capture.

Root freezes staged tree `c89442fbc1dbc58a5e66e2bef8189970ec86c4f4`, base
2e62f12f11ced1d31452d50972bb48343533609d. Ignored source-manifest.json SHA is
A70280B632708C8AD115B4EB78F77253C3C4928FF424AE6E15E0F1DF5B0C701C and covers33 paths.
Store/Host remain exact accepted snapshots; App differs from accepted0e05baa in exactly:

| Path | SHA256 |
|---|---|
| LiveWorkspaceSession.cs | 12501A1233FAEA958EF33B257ED12084886AD9EB1817677D797A79BCBEF5D53B |
| SelectedWorkspaceTests.cs | B99A1864818425BA637EBDFFCF4B3CF8400ABF5EF9785C4BB80CAD58E41EB0D3 |

Correctness and design independently verify tree/index, all33 manifest hashes, ownership scope,
whitespace and exact accepted snapshot/schema equality. Both close source review with no
required findings. The new wiring retains the source/lease/cleanup/cancellation order and
executes before Host/coding creation; the regression's controlled failure fact is labelled.
No new layer, API or approval authority is introduced. Reviewers run no builds/tests/repros/UI.

`dotnet build Constellate.slnx --configuration Release --no-restore -m:1 --verbosity minimal`
original65090 terminates0:Build succeeded,0warnings,0errors,11.88seconds. Full current solution,
authored replay and changed-source platform acceptance still need their own outcomes. Startup
recovery is wired here; editor/file-candidate flows remain a later B7 increment.

## Original whole-solution verification — terminal failure retained

Original40362 runs the frozen source with:

```powershell
dotnet test Constellate.slnx --configuration Release --no-build --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFilePrefix=b7-integration" --results-directory .relate/startup-integration/full
```

Original40362 subsequently terminates exit1:11 suites,1,567passed/1failed/0skipped.
All11 saved TRX counters independently agree. Fixture61 passes0fail/0skip,1minute52seconds. The App suite reports
CanonicalApprovalThenCompatibleLinkedImportKeepsPerSourceOriginsAndActualHead failing at
selected linked-workspace Store startup (312pass/1fail). Budget72/Checks31/Contracts169/
Memory1scaffold/Host209/Mind6/Recorder585/Hooks4/Store117 all pass. The source was not edited
during this original run and no unchanged replacement was started.

Read-only source inspection shows that this existing test still manually writes a second
Markdown projection after two real approvals, while the integrated publisher now exports those
approvals itself. The exact input/identity failure is not yet attributed; an owned focused
diagnosis follows the terminal run. Do not weaken source validation or label this fixture
interaction a production defect without that evidence.

## Confirmed linked-fixture diagnosis and correction

Owned diagnostic42906 first verifies both real approval exports Succeeded and native capture
contains exactly three revisions/two interactions. After the existing manual projection block,
direct pinned capture fails at SharedMindValidation.Unique, Graph35: duplicate Revision IDs.
It exits1/onefailed,21seconds; b7-linked-input-diagnostic.trx preserves that exact attribution.
The startup wrapper is not evidence of a production regression; the fixture added four duplicate
files after successful automatic publication. No source validation is relaxed.

Root removes only that hand-written projection block, commits actual publisher bytes, and
validates the linked pinned baseline head before startup. All prior pending/head/origin/
provenance/history/source-order/unbridged-prefix assertions remain. Corrected cases71219
pass2/0/0,51seconds, b7-linked-publisher-green.trx: linked import and startup recovery.

Final staged tree786a45853fa9fe8a6e34cc5b98a78ab4cde6c23e differs fromc89442f in exactly
SelectedWorkspaceTests.cs (SHA A0FAF6C898567B77E1FD25A693A4E9FA49FEF6BE4E9D01A08F0784B939AF76CB).
Manifest source-manifest-publisher-fixture.json SHA6533FA4F0963967517131792A8853DDB42F80B799D1F4EFAB820824F5AF84F9B
covers the same33 paths. All other32 hashes, including every production/schema file, are unchanged.
Both independent narrow rechecks verify scope/manifest/tree/whitespace and close with no
required findings; prior integration source closures stand. Neither reviewer executes tests.

Verification now reruns the complete changed App suite. The original ten other suites remain
valid evidence on unchanged source; this is not relabelled as one successful full-solution
command. Final CI will run all11 suites on the exact final commit/platforms. App/replay/CI
outcomes remain pending until recorded.

Current changed-suite run is original35037, live on unchanged reviewed tree786a458:
`dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-build --no-restore --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFileName=b7-integration-app-final.trx" --results-directory .relate/startup-integration --logger "console;verbosity=minimal"`.
Retain that original handle; no source edit or replacement run occurs while it is live.

## Corrected local suite coverage and replay

Original35037 terminates0:complete changed App313passed/0failed/0skipped,6minutes39seconds.
Root independently reads total313/passed313/failed0/Completed. Together with the ten unchanged
passing suites from original40362, current local coverage is1,568passed/0failed/0skipped.
This is combined scoped evidence, not one successful full-solution command; the original
1,567/1 result stays retained. Every production/schema file and the other32 source-manifest
entries remain identical. Final CI will execute all11 suites at one exact final commit.

`./demo/replay.ps1 -Verify -Moment Passing`, original17369, terminates0 on this source:
all21 authored events have committed receipts/Applied projection, onlychat1 is stale, the
passing check has24 rows/no missing rows and the expected chat4→ctx-import-02→checkpoint-r2
provenance/exact user sentence. UiInitialized=false. Owner-context CIM confirms exact Relate
child51440 absent. Root rechecks all33 final-manifest hashes after testing/replay: all match.

Both source/recheck gates, full build, complete local suite coverage and authored replay are
closed. Reviewed commit/push and changed-source Windows/macOS/Linux CI are next before this
integration checkpoint is accepted. This is not actual Copilot, native/manual UI, file-candidate
approval, editor flow, full B7 or whole-track acceptance.

## Reviewed push and original platform run

Root commits the coherent source plus evidence as `a747bfcfad45155fb77fdc275b0083ae4e0ec49c`
and pushes without force to the standing-approved private Constellate main branch. The tree is
clean before push; all33 final source-manifest hashes still match. No intermediate schema-only
commit is published.

Original [CI44029394578](https://github.com/joslat/Constellate/actions/runs/44029394578),attempt1,
is in progress at that exact SHA: Windows133857384316,macOS133857384414,Linux133857384006.
Retain those original jobs; no platform verdict is inferred yet. This full11-suite run will
provide exact-commit/platform evidence separately from the explicitly combined local coverage.

Decoded original Linux133857384006 logs now confirm the exacta747bfc SHA and all11suites:
1,568passed/0failed/0skipped (Fixture61/App313/Budget72/Checks31/Contracts169/Memory1scaffold/
Host209/Mind6/Recorder585/Hooks4/Store117), build0warnings/errors and dashboard freshness.
Decoded original macOS133857384414 logs also confirm exacta747bfc and all11suites/1,568/0/0,
build0warnings/errors and freshness.

The original Windows133857384316 job now terminates **failure**: all11 suites report
1,536passed/32failed/0skipped. Store has28 failures, Host2 and App2. Most ordinary export cases
return Conflict instead of Succeeded; many later publication probes are consequently not
reached. The terminal run verdict is failure, not a timeout or accepted integration checkpoint.
The native debugger reports attach-failed/startup0xD000010A separately; no causal relationship
to these assertions has been established.

Store-owned diagnosis is now the only active repair within B7. Preserve this original run;
do not rerun unchanged source. Current platform acceptance remains failed until a reviewed
correction passes changed-source verification. File approval and later reopening work wait.
See [the Windows repair record](2026-11-17-windows-publication.md).
