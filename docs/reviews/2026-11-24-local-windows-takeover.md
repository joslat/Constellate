# Local Windows development handover

24 November 2026. The user asked the local agent to take over development. Cloud implementation
is paused after this documentation handover; the local agent owns diagnosis, fixes, reviews and
native verification. No Windows fix has been authored in the cloud.

## Objective and authority

Continue the approved Constellate delivery goal, starting with the remaining Windows workspace
initialization/publication failures. The immediate requirement is safe initialization of an existing
workspace: preserve its configuration and access policy, retain recovery evidence and never overwrite
a newer user edit. This is development and automated verification, not final release acceptance.

Read AGENTS.md and its required design documents, docs/execution-rules.md, docs/build-authority.md,
and docs/execution-plan.md. The standing delegation covers routine implementation and fixes;
do not ask the user to approve each diagnostic command. Preserve existing local changes, reference
repositories and ignored private evidence. No native GUI launch or computer use was requested.

Keep the architecture pragmatic: use the existing project boundaries, fix demonstrated behavior,
and apply DRY, SRP, KISS, SOLID and Clean Architecture without introducing speculative layers.
Use separate correctness and design reviewers as required by the execution rules.

## Source and evidence to preserve

- Both Windows runs tested clean `3eb4a7a636353ff17f1f2059ae0e42ad345ce084`.
- Main at the start of this handover was `a7711f6d6e0ca82ca0521a396068b781476bdd04`.
  Changes since the tested revision were documentation only; this handover also changes documentation
  only. Fetch and inspect the current branch/status before updating anything. Preserve the user's
  original checkout; prefer the already prepared short diagnostic checkout.
- The controlled same-source retry is finished. New fixes can use current main; record their exact
  commits rather than requiring further experiments to remain pinned to the old baseline.
- First run: `constellate-windows-qualification-3eb4a7a-b314def7.zip`, SHA256
  `2dc3b62460b59c333c342103ad200f3f11bcaa6871b103dd8541719818d2dad0`.
- Retry: `constellate-windows-qualification-3eb4a7a-3c04cc39.zip`, SHA256
  `ee7276bbca1bfacc7b4fa7983c495da01a245d465e9afc3e511d09749e7d824f`.
  Its local qualification directory was
  `C:\cq\d3535529\s\.relate\native-qualification\3c04cc39c2144f3b8a30dc476e5af3e3`.
  Use the existing retained local evidence or ZIP; do not require another run to regenerate it.

The retry ZIP passed CRC verification. The coordinator independently reconciled eleven unique TRX
targets and linked result/definition/execution identities and counters: **2,864 executed,
2,846 passed, 18 failed, 0 skipped**. The attached environment report records a non-elevated Windows
10.0.19045 x64 shell, PowerShell7.6.9 and SDK10.0.404, short checkout/TEMP/TMP paths, and successful
disposable Git initialization/deletion and symlink creation/deletion. The retry report records
unchanged clean source after the run and unchanged original evidence hashes. These are reported
native observations; the cloud coordinator did not execute Windows itself.

| Suite | Passed | Failed |
|---|---:|---:|
| Contracts |387|0|
| Store |314|2|
| Mind |6|0|
| Host |361|16|
| AHP recorder |585|0|
| Hook recorder |295|0|
| App |513|0|
| Checks |31|0|
| Fixture |61|0|
| Budget |246|0|
| Memory |47|0|

Restore/build succeeded; qualification terminated at `test`, exit1. Qualification checks, helpers,
kit build/relocation/verification, artifact-failure checks and final source-check stages did not run.
The supplemental retry report supplies the after-run clean-source observation; it is distinct from
those unreached runner stages. No Windows packaging/replay pass follows.

The first run was 2,631 passed/233 failed/0 skipped, with separate path-length and missing-symlink
setup observations. App/Hooks now pass. This improvement does not establish every original failure's
cause; retain the original run and its [audit](2026-11-24-windows-qualification-failure.md).

## What the remaining failures establish

They cluster around Windows access-control preservation and atomic file replacement. A root cause
is **not yet confirmed**. Several initialization cases throw `initialization_conflict` in
`WorkspaceInitializationPlan.ReplaceWindowsAsync`, currently WorkspaceInitialization.cs:227.
Do not assume all eighteen cases need independent fixes, or that they all share one cause.

The Host diagnostics report expected/observed descriptor control32772/36868, protected false/true,
and inherited ACE count4/0. They also report differing ordered SIDs and masks, so the evidence is
not merely a harmless inherited-bit change. The Store legacy-publication diagnostic reports
control32772/33796 and ACE count5/9. Understand the native replacement/access behavior before
changing a comparison or restoration rule.

| Failing Host test family | Cases | Observation |
|---|---:|---|
| WindowsAccessDiagnosticsTests.NestedLegacyMindIgnorePreservesExactContentAndAccess |2|repositoryLocal false/true, legacyAccess false; access diagnostic mismatch|
| WindowsAccessDiagnosticsTests.DefaultInheritedInitReportsOnlyFixedComparisonFactsOnFailure |1|default inherited access mismatch|
| WorkspaceInitializationTests.ExamplesAndCommentedImportsDoNotReplaceARealStandaloneClaudeImport |5|initialization_conflict for prose/comment/fenced examples|
| WorkspaceInitializationTests.FinalExistingFileRaceRetainsTheActualDisplacedNewerBytesAndStops |1|expected newer content differs from retained content|
| WorkspaceInitializationTests.InterruptedPrefixRetainsRecoveryEvidenceAndFreshPlanConvergesWithoutLosingNewerEdits |2|cancel false/true; initialization_conflict|
| WorkspaceInitializationTests.WindowsAccessRestorationCannotChangeALaterAtomicUserReplacement |2|failAfterUserSave false/true; controlled user save did not complete|
| WorkspaceInitializationTests.JsonInsertionTargetsOnlyMcpServersEvenWhenAnotherObjectFollowsIt |1|initialization_conflict|
| WorkspaceInitializationTests.ExistingConfigurationInstructionsAndHookBytesArePreserved |1|initialization_conflict|
| RealLedgerFlowTests.CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient |1|initialization_conflict|

Both Store failures are
`WindowsPublicationTests.PublicationFromAnOwnedUnprotectedLegacyCheckoutRetainsApprovalAndAccess`,
with `parentChange: null` and `parentChange: "BeforeRename"`. The null case reports the descriptor
mismatch; the BeforeRename case expects a non-null result and receives null. Consult the original
TRX details before assigning causality.

## Start with a focused native reproduction

Inspect these implementations and their existing tests:

- src/Constellate.Mind.Host/WorkspaceInitialization.cs: ReplaceWindowsAsync, displaced metadata
  capture, access comparison/restoration, retained publisher handle and ProtectDisplaced.
- src/Constellate.Store.Relate/MindPublicationAccess.cs and SharedMindSourceBinding.cs:
  access-policy capture, publication and verification.
- tests/Constellate.Mind.Host.Tests/WindowsAccessDiagnosticsTests.cs,
  WorkspaceInitializationTests.cs and RealLedgerFlowTests.cs.
- tests/Constellate.Store.Relate.Tests/WindowsPublicationTests.cs.

Use native Windows with the already verified non-elevated, symlink-capable shell and short paths.
Do not change global Git/security/antivirus settings to bypass a failed assertion. Check prerequisites
in tools/release/README.md. In the same PowerShell session, from the chosen checkout:

```powershell
# Keep the existing verified short TEMP/TMP directories for this shell.
# Acquire/hash-check Relate and bind CONSTELLATE_RELATE_BINARY for direct tests.
& ./tools/relate/Get-Relate.ps1

# Start with one representative Host case and the two Store theory cases.
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --filter "FullyQualifiedName~DefaultInheritedInitReportsOnlyFixedComparisonFactsOnFailure"
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --filter "FullyQualifiedName~PublicationFromAnOwnedUnprotectedLegacyCheckoutRetainsApprovalAndAccess"
```

Retain exits and fresh TRX/logs under ignored output. Capture only the additional safe typed facts
needed to distinguish expected native behavior, a production defect and an incorrect test assumption.
Inspect the source ACL, staged object, displaced backup and published object's identities and access
at the actual replacement boundaries. The Host and Store implementations may need separate analysis.
Do not weaken access equality, overwrite protection or recovery checks just to make the suite green.

Reproduce the confirmed defect before fixing it where practical. Prefer an existing failing behavioral
case; add a regression only for a missing behavior. Preserve primary errors through cleanup and
handle ownership. Verify protected/unprotected policies, inherited access, later atomic user saves,
parent changes, interruption/retry and recovery evidence. Explain any test correction with native
evidence and the intended requirement.

After the representative cases pass, run the affected families, then the full Host and Store suites:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --filter "FullyQualifiedName~WindowsAccessDiagnosticsTests|FullyQualifiedName~WorkspaceInitializationTests|FullyQualifiedName~CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient"
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --filter "FullyQualifiedName~WindowsPublicationTests"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release
```

Do not use `--no-build` after source changes unless the tested output has just been rebuilt. Keep
test runs sequential; avoid concurrent native qualification or edits during qualification.

## Review, integrate and qualify

1. Have independent correctness and design reviewers inspect the bounded final diff, requirements,
   regressions and native evidence. Fix required findings and rerun affected checks.
2. Update execution-plan.md, progress-data.json and review evidence. Run
   `pwsh -NoProfile -File tools/progress/Update-Progress.ps1 -Stamp`, then `-Check`, and
   `git diff --check`. Do not commit raw .relate evidence, credentials, transcripts or local references.
3. Commit the reviewed fix so full qualification can run against clean source. The established
   reviewed-push authority is main at joslat/Constellate; preserve concurrent work and never force-push.
4. Once focused/component checks are green, run the complete native entrypoint once:

   ```powershell
   pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
   ```

5. Retain its exact commit, original exit, qualification.json, current eleven-suite TRX evidence and
   every reached/unreached stage. A failed run remains a failed run. Investigate any residual failure
   before another full run; do not repeatedly rerun the whole qualification without a new reason.
6. Report the confirmed cause, bounded fix, reviewer dispositions, focused/component/full results and
   remaining gates directly in the local project chat. The user need not relay every diagnostic ZIP
   back to the cloud chat.

The full solution currently contains2,864 cases; record the actual total after any legitimate additions.
The cloud's clean Linux25fde4f baseline passes2,864/0/0 plus helper33/artifact21/evidence13 and both
relocated replay routes. Those results are source/platform-bound; any cross-platform production change
needs appropriate regression verification. The architecture review and resolved reliability findings
remain closed within their [declared scope](2026-11-24-cloud-architecture.md), not a guarantee of native
Windows correctness. Review the new fix, rather than restarting a wholesale architecture rewrite.

H11 acceptance requires the complete Windows tooling/replay evidence. Native macOS/B7, genuine
native/manual usability, independent clean-machine/new-person acceptance, notices, feature freeze,
fresh frozen recording and final release remain separate open obligations. Follow the recorded
dependency order after the current failure is resolved; unavailable platform evidence is a blocker,
not completion.
