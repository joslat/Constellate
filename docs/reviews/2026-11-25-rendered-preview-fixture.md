# Controlled preview output-directory fixture repair

25November2026. Follow-up to [native D5/D6 repair](2026-11-25-windows-native-paths.md).

## Preserved clean841dd1d qualification

Original full command settles test exit1 at clean841dd1d:11 unique suites,2875 executed,
2874passed/1failed/0unexecuted, with all definitions/test/execution identities and linkage
reconciled. App512/1 is the only failing suite; Host379/Store325 and all3 former SelectedWorkspace
publication/recovery cases pass. SDK/pinnedRelate/restore/build exit0. Helper/kit/replay/failure /
final-source stages were not reached. Source stayed clean and all10 reviewed pins match.

Original JSON remains in the frozen r checkout's native evidence root
`.relate/native-qualification/45a430b3733948c1a0daf57c318f0a1a/`.
JSON SHA256: `427943621722470E1CA8C95F6FC4CCE27A0E774931C9AE41B57234D77736EC2A`.
Complete handoff archive `windows-qualification-841dd1d-45a430b3.zip` SHA256:
`AEE746328F77F3F3B45AEC4D818F87912D795BFCF3A7003667B8DF08EDF16D88`.
It includes original logs/TRX/JSON, actual non-elevated short-temp environment, reviewed source
pins and independent verified-full-run.json. All previous failed checkouts/archives remain intact.

## Observed cause and bounded repair plan

The sole failure is
`SessionLabelPresentationTests.ThreeLineLiveRoleInBandKeepsItsClockSnapshotCoreTrailAndTrayIndividuallyVisibleAndSelectable`.
It reaches every layout/selection/trace assertion, then Bitmap.Save atline101 throws
DirectoryNotFound for the controlled preview output under Rendered. It never creates that
parent. Both independent read-only reviewers inspect actual clean App execution order:
this fact runs first; LowerSnapshot atline132 and Wrapped theory atline32 create the directory
only afterward. Existing artifact presence or test order therefore masks the missing prerequisite.
No product/native-metadata failure is inferred.

After the original full run is terminal, preserve/move only the checked S-generated Rendered
directory under fresh ignored evidence, never delete its previews. Reproduce the unchanged
fact from absent output. Add a local Directory.CreateDirectory immediately before its existing
Save; keep every assertion, filename, encoder, window cleanup and runtime ordering intact.
Verify isolated GREEN, complete class and App from absent output states, preserving each set
of generated previews. Both final independent reviews precede a new clean full qualification.
No production, ACL, permission, global setup or test-order change is authorized by this fixture fix.

## Isolated proof and bounded candidate

The original unchanged fact fails 0/1 (exit1, DirectoryNotFound at101) from an absent
Rendered directory, which remains absent afterward. Evidence: ignored
`.relate/windows-access/rendered-red-881708b1b1bb42b38a83a1a5dfcaaf39/`.
All 68 previously generated previews were safely moved intact into that evidence root;
both independent reviewers rehashed their original sizes and hashes without mismatch.

The only C# change creates the local Rendered directory immediately before the existing Save.
The isolated fixed case passes 1/0/0 (exit0), also starting absent; it writes the expected
220,672-byte preview. Evidence:
`.relate/windows-access/rendered-green-78ab2f06646b471a9c35f2453c999155/`.
Both reviewers find no required source issue. Complete class and App verification must each
start without Rendered, preserving preceding outputs, before final evidence reviews and a
new clean qualification. Production/native source is unchanged from841dd1d.

## Component verification start (historical)

Sequential evidence root:
`.relate/windows-access/rendered-components-1ccc7806b469491f974f75bbfc8078e9/`.
Actual normal-shell environment records ShellElevated=false and short TEMP/TMP. Eleven source /
project pins include the unchanged native repair and the current fixture file.

Complete SessionLabelPresentationTests class passes 6/0/0, exit0, from an absent Rendered
folder. The runner safely moves and hash-verifies the isolated preview before that run, then
preserves the class previews before complete App verification. Class counters and original
command/start/completion records are retained. Full App is active from another absent-folder
state; a terminal result and both final independent evidence reviews remain required.

## Terminal component evidence

Complete App finishes 513/0/0, original exit0, in16m29s. The unfiltered command is:

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release -m:1 -nr:false -p:UseSharedCompilation=false --blame-hang-timeout 5m --blame-hang-dump-type none --logger 'trx;LogFileName=rendered.trx' --results-directory <fresh-evidence>
```

The class command adds `--filter FullyQualifiedName~SessionLabelPresentationTests`; the
isolated commands filter the one failing fact. Each starts with Rendered absent, while all
preceding previews are preserved. The coordinator independently reconciles 513 unique passed
results, definitions and linked execution IDs, with zero error/timeout/aborted/unexecuted /
other outcome counters. `verified-fixture-evidence.json` records separate scopes, not a summed
pass count. All11 source/project hashes remain unchanged throughout class/App verification.
The full App's68 generated previews are preserved afterward under app-full/generated-rendered,
with exact original hashes and sizes. Earlier preserved sets68/1/6 remain intact.

No production C# differs from841dd1d. Prior Host379/Store325/native6 evidence remains applicable
to its unchanged source. Neither this component result nor the prior failed clean full run
accepts native qualification, helper/kit/replay, macOS, native GUI, human/new-person or release
readiness. Both final independent evidence reviews precede a reviewed commit and the original
full qualification command once in a NEW clean short checkout.

## Independent final review and next gate

Both separate read-only reviewers, windows_correctness_review and windows_design_review,
independently accept the bounded fixture repair with no required findings. Neither authored
code, edited evidence, ran tests or performed native probes. They verify original RED0/1,
fixed GREEN1/0, class6/0 and complete App513/0; absent-folder starts; all11 source hashes;
unique linked TRX identities/counters; and exact preserved preview sets68/1/6/68. Design also
checks the terminal narrative and visual tracker distinguish component success from the
retained failed full qualification. Their approval permits reviewed commit and the original
full command once from a new clean checkout. It does not accept qualification or release.

The coordinator will preserve frozenq/r and the original checkout, commit this two-line
fixture setup change with these records, then use a new equally short checkout with fresh
normal-shell TEMP/TMP, Git initialization/deletion and symlink creation/deletion prerequisites.
Any failed stage retains its original JSON/logs and stops qualification acceptance.