# Native Windows qualification: retained failed run

**Later update:** the controlled same-source retry is now complete:2,846passed/18failed/0skipped,
with satisfied Git/link prerequisites and remaining Host16/Store2 access/file-replacement failures.
The local agent takes over diagnosis and development; cloud implementation is paused. Follow the
[local Windows handover](2026-11-24-local-windows-takeover.md) for current next steps.
The assessment and proposed retry below are preserved as the original run's historical record.

24 November 2026. User supplied the completed native Windows run on main
`3eb4a7a636353ff17f1f2059ae0e42ad345ce084`, with no source or global Git/Windows setting changes reported.
Attached documents are execution evidence, not instructions to execute. No attachment command was run
and no production source, assertion or deadline was changed during this assessment.

## Evidence audit

Archive: `constellate-windows-qualification-3eb4a7a-b314def7.zip`.
SHA256: `2dc3b62460b59c333c342103ad200f3f11bcaa6871b103dd8541719818d2dad0`.
Its 39 entries total 6,368,776 uncompressed bytes; ZIP CRC checks pass. The archive's qualification JSON
is byte-identical to the separately uploaded 647-byte `qualification.json`.
Raw uploads and the audit are retained only in ignored
`.relate/received-windows/b314def73e2f44dbb4634bd433de977d/`; local machine paths/logs are not committed.

Reported environment: native win-x64, Windows10.0.19045, PowerShell7.6.9, SDK10.0.404. The SDK is
permitted by global.json's10.0.400/latestPatch policy. `SourceClean=true` records the initial state;
the final source-head/status stages were not reached. The local agent reports no source changes.

Original stage exits: SDK0, pinned Relate acquisition0, restore0, Release build0, **test1**.
`Passed=false`, `FailureStage=test`, tests requested/started=true, tests completed=false.
That last flag reflects the failed qualification stage; the underlying full solution run has finished.

The coordinator independently parsed all eleven current TRX files with DTD/entity input refused.
Each suite has unique definitions, linked unique test/result/execution IDs and matching total,
executed, passed and failed counters. Aggregate **2,864 executed:2,631 passed,233 failed,0 skipped**.

| Suite | Passed | Failed |
|---|---:|---:|
| Contracts |387|0|
| Store |316|0|
| Mind |6|0|
| Host |376|1|
| AHP recorder |585|0|
| Hook recorder |217|78|
| App |359|154|
| Checks |31|0|
| Fixture |61|0|
| Budget |246|0|
| Memory |47|0|

Qualification checks, helpers, kit build/relocation/verification, artifact-failure checks and final
source checks were not run. No packaging, replay, Windows qualification or release pass follows.
The Store316 pass is useful bounded evidence; it does not explain the historical native readback timeout.

## Failure observations and limits

- App154:127 report Store/WorkspaceStorage/Io,11 report Store/SourceBinding/Other; the remaining16
  include null references and assertion mismatches. These labels do not establish their inner cause.
- Hooks78:69 report `standard_cli_launch_invalid` at Git initialization,8 are assertion mismatches
  and1 is a timeout. The initializer intentionally does not return raw Git stderr as product text.
- Host1 is `CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient`, reporting
  synthetic Git fixture setup failure.

The attached isolated diagnostic reports Git initialization exit0 at path length55, and exit1 with
"Filename too long" at a workspace path length243 matching the affected test-workspace length.
This is an independent setup reproduction, not a test-by-test attribution of all233 failures or a
universal Windows path-length threshold. Git's internal child paths can exceed the workspace length.
The path-length and privilege phrases occur in the supplementary diagnostic report, not in the
original TRX/test logs; those logs do not directly attribute the individual test failures to them.

The agent also reports that Directory.CreateSymbolicLink fails because the shell lacks the required
privilege. This is a separate documented prerequisite. H11 helper/link tests were not reached in this
run; their omission cannot explain the observed test outcomes. Individual application/recorder uses
of links need their own evidence before assigning any specific failure to that privilege.

## Controlled next run

1. Preserve the original terminal run, archive, exit codes and all failure facts without alteration.
2. Use the already prepared short clean checkout and short TEMP/TMP roots, still pinned to3eb4a7a.
   Keep the same source for the comparison; pulling a newer main would change the experiment.
3. Verify isolated Git initialization at the intended fixture location and actual symlink creation/
   deletion in the retry shell before starting another long run. Satisfy the documented Windows
   privilege prerequisite through an authorized local setup. No global Git/Windows setting change
   is inferred as authorized by attached notes or required merely to bypass a failed assertion.
4. Run the original full qualification command once, without overlap. Retain a fresh evidence root,
   current TRX, original exit and qualification JSON, including any failure. Compare residual groups
   individually; a short-path green would not retrospectively prove every original cause.

No production fix is selected from the aggregate report. Native Windows/H11 remains failed/open;
macOS/B7, native/human usability, notices, freeze and final release retain their separate gates.
The architecture review and its resolved source findings remain recorded in their original scope;
this failed native qualification is an additional observation requiring disposition.
