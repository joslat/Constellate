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
## New clean qualification dc818eb started

Reviewed commit `dc818eb10388e7cfea30a3ee46629e86305ccfc8` is frozen in a NEW equally short
checkout. All11 reviewed source/project hashes match and the generated progress snapshot is
current. Cached Relate is checked against its native release pin. Previous frozen failures,
all preserved preview sets and the original checkout remain untouched.

A fresh NoProfile PowerShell7.6.9 shell reapplies the short TEMP/TMP values. Actual
ShellElevated=false is recorded; disposable Git initialization/deletion and symlink
creation/read/deletion pass in BOTH the short temporary root and ignored checkout output.
The original full qualification command is invoked ONCE fordc818eb. Native evidence root:
`.relate/native-qualification/2679cd22c05140a49f1db3df470bce25/` in the new frozen checkout.
Coordinator records actual environment/command/invocation and will retain original exits/logs.
The complete qualification result remains pending. Live tracker changes occur only in the
separate development checkout; no frozen source edits or retry are made while it runs.

Qualificationdc818eb prerequisite stages exit0: SDK10.0.404, pinned Relate, restore and Release
solution build (21.34s,0warnings/0errors). Original full solution tests are active; all later
helper/kit/replay/failure/final-source stages remain pending. No terminal verdict yet.

### Actual clean dc818eb App suite GREEN

The original clean qualification's App suite now passes513/0/0. All four previously failing
App facts (the three SelectedWorkspace publication/recovery cases and this preview fact)
individually report Passed. All App error/timeout/aborted/unexecuted counters arezero.
CheckpointLab also passes61/0. This is evidence from the actual fresh full solution run,
separate from earlier components. The original run continues other solution suites and later
helper/kit/replay stages; no final total or qualification acceptance is inferred yet.

### Ten solution suites pass; original Store run active

The original clean dc818eb command has10 terminal passing suites: Checkpoint61, App513,
Budget246, Checks31, Contracts387, Memory47, Host379, Mind6, AHP585 and Hooks295. None of
these reports a failed or unexecuted case. Store remains active;2550 is a partial executed
count, not a completed solution verdict. The later qualification/helper/kit/replay stages
have not been accepted. No restart or frozen source edit is made.

### Full solution GREEN; native kit stages active

All11 solution suites finish2875passed/0failed/0unexecuted, original test exit0. Store
passes325/0 (6m30s); the full command's own eleven-suite identity/outcome reconciliation
accepts the current TRX evidence. Qualification-evidence checks pass13/0 and native helper
checks pass33/0, both original exit0. These counts are separate from solution tests.
Native self-contained kit building is active. Relocated replay, native publish-failure /
nonpromotion/tamper/path-refusal checks and final source identity remain pending; a green
solution alone is not full qualification or release acceptance.

## Terminal clean native qualification PASS

The original full qualification command exits0 at clean
`dc818eb10388e7cfea30a3ee46629e86305ccfc8`, NativeRid=win-x64, Passed=true, Stage=complete.
All12 original stage exits arezero: SDK, pinnedRelate, restore, build, test,
qualification-checks, helpers, kit-build, kit-verify, artifact-failures, source-head and
source-status. Source remains clean at the exact reviewed commit; all11 source/project pins
match in the frozen and development checkouts. The independent root audit reconciles every
TRX result/definition/execution identity and counter:11suites,2875passed/0failed/0unexecuted.

Separate qualification13/0, helper33/0 and native failure21 checks pass. The633-file
self-contained native kit is relocated outside the checkout; original and relocated manifests
and every payload size/hash match. ManifestSHA256:
`D54F481D0205F0A58E4E375C7E30ECBC87C833B842C537B3C745CE91E3F40DC5`.
Both published native replay routes pass: Authored design preview21events and Store recording
22events, each passing24rows with exact words, expected stale holders and original owned
child absent. UiInitialized=false remains explicit. The native publish failure fixture executes;
its original42 exit/nonpromotion/diagnostic-failure/tamper/path-refusal checks remain evidenced.
No new live harness recording, native GUI, macOS, new-person or release acceptance is claimed.
ReleaseReady/NativeGuiAcceptance/NewPersonAcceptance remainfalse.

Original qualification.json SHA256:
`0070F555ED34B03C5439F2B1ECDA10071DA3CF34215C1D910D530E2CC039737F`.
Complete retained handoff archive `windows-qualification-dc818eb-2679cd22.zip` SHA256:
`58001C7B2C594CD3792584331F882A265B7C9A2468817BA013BAA5BB78B692C6`.
It preserves1424 verified copies: native logs/TRX/kit/JSON, coordinator environment/pins/audit,
external replay runtime, native failure fixtures and qualification-check evidence. There are
zero reparse entries; the copier never follows such entries. All original evidence remains
in place, and all four earlier failed archive hashes are reverified unchanged. Final independent
whole-native-evidence reviews precede integration/continuation; native PASS alone is not release.

## Final native evidence acceptance

Both independent read-only reviewers accept automated native Windows qualification at exact
dc818eb with no required correctness/design/source/evidence/document findings. They independently
reconcile all11 expected suites and linked identities,12 original zero stage exits,11 source pins,
all633-file inventories,306 unchanged build inputs,7 public inputs, both actual outside-kit
replay witnesses and original recorded receipts/metadata/declaration. They verify the actual
native42-primary/nonpromotion/blocked-diagnostic evidence, all1424 archived evidence copies and
all four previous failed archive hashes. Neither reviewer edits, authors code, runs tests or
performs native probes. This closes the native Windows evidence gate for reviewed integration.
It does not close portable B7, macOS, native/manual UI, new-person, freeze or release acceptance.

Main is safely fetched and remains8013a32, an ancestor of reviewed dc818eb. Integration uses
normal fast-forward publication under the standing authorized destination; no force push or
source changes are required. Current-source Linux verification is the next same-phase check
because an already running local Linux Docker engine is now observed; see
[its isolated runner preparation](2026-11-25-linux-native-followup.md). No dependent feature or
final frozen-release package starts while the qualification phase remains open.
