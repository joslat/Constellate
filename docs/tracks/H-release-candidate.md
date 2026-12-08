# Scope/freeze review and release-candidate qualification

## Current prepared Windows walkthrough kit

The ordinary replay and Bitdeer checkpoint shortcuts
select the verified 696-file `e662b83` Windows engineering kit. The
participant shortcut uses the same product modules with the original
140-event j11 history. [Exact kit and shortcut verification](#windows-walkthrough-kit-with-the-clarified-row-labels) · [Walkthrough](../walkthrough.html)

The signed-in Claude shortcut selects the local `d8d45a0` Windows kit
with the retained source preview. Its 583 payload files passed both
keyless replays. [Claude account qualification](../reviews/2026-12-03-claude-owned-settings.md#previewing-retained-sonnet-source-in-inspector)

### Package-distributed AgentMemory notice

Clean `88e715f` obtained the AgentMemory MIT notice from the publisher's
signed `AgentMemory.McpHost` 2.3.1 NuGet tool package. A fresh direct
NuGet.org download matched the existing test package byte for byte.
`dotnet nuget verify --all` exited 0 and verified the NuGet.org
repository signature. The package's MIT member matches the publisher's
previously reviewed 1,081-byte notice. The builder checks the exact
three AgentMemory assemblies and 19 migration files against that signed
archive before preserving the notice. The three managed dependency rows
link to the same file. Only the MIT notice enters the kit from this tool
archive. [Publisher licence scope](https://github.com/joslat/agent-memory-dotnet/blob/e3af52ecb0d01647474aa562f823787427b895a0/LICENSING.md)

| Item | Verified result |
| --- | --- |
| Signed NuGet archive | `0304BF8014AB99D59C35009F324484601D242C5539B3E1DCE2772C409C2666F6` |
| MIT notice | `982C42442FE872939952D33E90EE44DA72E8E5D09C5A7D1D7B57056AA971A329` |
| Windows compact manifest | `AC10A011621E163BBE3F1C23490F647008D09901581CAD3EDBF920B509B6CC3C` |
| Windows notice inventory | 584 payload files, 52 of 52 dependency rows with preserved notices, 3 AgentMemory assemblies and 19 migrations verified against the archive |
| Windows relocated replay | 22 recorded and 21 authored events, both 24 passing rows, pinned kit unchanged |
| Windows replay ZIP | `D26133C4AAB9BE71157387B0D424945F4DF1519A1EDF487F65569C091113C44A`, 585 files including the manifest, 132,131,996 bytes |
| Linux full manifest | `EE3C5B501686D38A29CBCF48FB7720EC9633F4D3638EBCA296EE9A19DB7CDCCE` |
| Linux notice inventory | 669 payload files, 51 of 51 dependency rows with preserved notices, same 3 assemblies and 19 migrations verified against the archive |
| Windows and Linux read-only Relate proof | `4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`, snapshots unchanged |

`Build-ReplayKit.ps1 -ReplayOnly` and `Test-ReplayKit.ps1` each exited 0
on Windows x64. The independent notice audit read the kit, verified the
manifest and all 22 file bindings, and confirmed the tool archive and
McpHost executable are absent. A fresh ZIP extraction in a path with
spaces verified every file and both shipped Windows PowerShell 5.1
replays with the SDK and external harnesses removed from the process
PATH. The independent correctness review
closed an extra loose DLL case after the staged assembly inventory check
was added. Extra DLL, missing migration, changed DLL bytes and unverified
archive inputs all refused before writing a notice. The design reviewer
verified the official package route and all 150 helpers on Linux x64.
The full Windows helper suite stopped at its existing symlink privilege
check.

`Invoke-ReplayKitQualification.ps1` exited 0 in a clean native Ubuntu
24.04 x64 container with networking disabled and the signed archive
preseeded. The scope covered 18 qualification, 150 helper, 21 artifact
refusal, five Relate notice and 18 Copilot notice checks. Both relocated
replays passed and returned the Windows proof. The outer audit wrapper
then stopped with exit 127 because the image lacked Python. The same
completed kit supplied its manifest, notice, three assemblies and 19
migrations through `docker cp` for the host audit. That audit passed
with the Linux dependency baseline of 51 rows. This packaging run did
not repeat the full solution, native UI or fresh-person tests. No model
ran.

The historical preflight proposed taking a file from the reference
repository. Current builds use the supplementary notice distributed in
the publisher's signed NuGet package. Whole-kit redistribution review,
native confinement and formal freeze remain open. Both kit profiles
continue to report `ReleaseReady=false`. The signed archive, package
audit and Linux receipts are under
`D:/Constellate/runs/Constellate-AgentMemory-NuGet-20261204`. The Windows builder and
relocated replay receipts are under
`.relate/agentmemory-notice-88e715f-20261204`.
[Offline packaging instructions](../../tools/release/README.md)

### Graphics and font evidence on the current packages

The Windows compact and Linux full `88e715f` kits matched the native
graphics and PDF assets to six signed NuGet archives. `dotnet nuget
verify --all` exited 0. An independent audit matched the selected exact
archive members and publisher notices to the packaged files and their
manifest hashes. The reviewers reproduced the result from a separate
NuGet cache. The notice count covers the selected packages. The earlier
Windows MSYS2 notices have separate bindings.

| Verified scope | Windows x64 compact | Linux x64 full |
| --- | --- | --- |
| Packages | ANGLE, HarfBuzzSharp native, SkiaSharp native, QuestPDF | HarfBuzzSharp native, SkiaSharp native, QuestPDF |
| Native binaries / companion symbols | 9 / 2 | 4 / 0 |
| Selected package notices | 19 | 18 |
| QuestPDF Lato payload | 18 fonts and the exact SIL OFL notice | 18 fonts and the exact SIL OFL notice |
| Native loading check | All nine DLLs loaded and were released | All four libraries passed `ldd -r` with `libfontconfig1` |

The bare Ubuntu container reproduced SkiaSharp's missing Fontconfig
failure. The offline Ubuntu 24.04.5 repeat resolved the same library
with `libfontconfig1` installed, matching the requirement in `RUN.md`.
The Windows loader check covered load-time imports. SkiaSharp's
delay-loaded Direct3D paths, graphical behavior and exhaustive embedded
dependency discovery remain open.

The ANGLE notice in the kit is byte-for-byte the signed package file.
The source license at the package's recorded commit matches after line
ending normalization. Both active dependency targets show
`Constellate.Checks → AgentEval → QuestPDF`. None of the eleven reviewed
Windows first-party assemblies has a QuestPDF assembly reference. The
versioned QuestPDF package includes a transitive-use clause. The audit
records the package terms and observed dependency path. Final rights and
whole-kit redistribution remain open. [ANGLE source license](https://raw.githubusercontent.com/AvaloniaUI/angle/1c89805903c1482166356d3b950d474973180e61/LICENSE) · [QuestPDF package](https://www.nuget.org/packages/QuestPDF/2026.2.4)

Private records are in `D:/Constellate/runs/Constellate-Graphics-Notice-88E715F-20261204`.
`Verify-NativeGraphicsNotices.py`, `Verify-PackagedLato.py`,
`Verify-WindowsLoad.py` and the configured Linux loader check exited 0.
The two earlier audit attempts exposed parser-version and ZIP path
conventions. The final audit checked the original files and matched the
existing manifest pins. Binding receipt SHA-256 is
`3CF3766E7792FDA44DF1DCE53715BA93281F52D03D5206DDCC8FEC11D05CB5D1`.
No model or graphical workflow ran. `ReleaseReady=false` remains.

### Windows walkthrough kit with the clarified row labels

Clean `e662b83` built a 696-file Windows x64 engineering kit from the
pinned published NuGet inputs. Its six additional files compared with
`1b8a500` are the reviewed QuestPDF native notices. The native App replay
commands applied 21 authored and 22 recorded events. Both retained the
exact approval, expected stale holders and 24-row passing result, and
closed their Relate children. The default replay shortcut worked from a
folder outside the checkout. The newly cloned `.rl` returned the same
direct proof bytes and stayed unchanged.

| Local verification input | SHA-256 |
| --- | --- |
| Full kit manifest | `D8C692A834BB2EAFDCFF7D5C3B1A422BAD1672F60F99F462EEE74DCA4526CF28` |
| App executable | `C27A9926B4BECBAF18894FAFB560DCD760C3C82AEE13412A72B65EA66BEAB6A0` |
| App assembly | `EFF52CBDB1EC6521B6407E7DABD5BFF5B61F54965F29D6A5A96B92191E1C7C11` |
| Participant viewer binding | `B215DC94E312AE96FFC16D26E3F78B1F87E578367A157EFF60F67A726A000BF7` |
| Recorded replay proof row | `4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE` |

The Bitdeer and Claude account preflights verified the new kit and their
respective model routes. The explicit `1b8a500` option still verified
its original 690 files. The packaged startup test rejected a missing
Bitdeer key before creating an identity. The two subsequent headless
checks verified startup and reopen with the same identity and zero Claude
starts. All five Relate and 18 Copilot notice checks passed.

Ten packaged product modules bound the new 121-file participant viewer.
It verified all 140 original events with approval unavailable and prepared
a blank observation sheet. Its inactive Windows window kept event 140 and
the same 24-row selection through the 100% → 175% → 100% display move.
All five captured frames match the previous corrected-module captures and
show **Missing row: 17**. The packaged native receipt SHA-256 is
`2A2C69EECF05BFA95794DF7266692C061DE6653A814A97BFC4EA9806DC685CA6`.
The earlier viewer and original history retained their hashes.

```powershell
.\Open-Constellate-Replay.cmd -VerifyOnly
.\Start-Constellate-Live.cmd -VerifyOnly
.\Start-Constellate-Claude.cmd -VerifyOnly
.\Open-Constellate-Review.cmd -VerifyOnly
pwsh -NoProfile -File tools/release/Start-Constellate-Live.ps1 -FrozenSource e662b83 -VerifyOnly
```

The private build and qualification receipts are under
`D:/Constellate/runs/Constellate-Windows-E662B83-20261204`. Both independent reviews
accepted the kit, launcher and native viewer bindings. The local kit stays
`ReleaseReady=false`. No model ran. D9 human review, formal freeze
selection, H10 and full release qualification remain open.

### Compact Windows replay archive on e662b83

The clean `e662b83` source also built a compact Windows x64 replay kit
from the retained published NuGet inputs and the pinned Relate 1.0.1
binary. Its ZIP has 584 files including the manifest and is 132,120,421
bytes. The uncompressed payload is 377,524,804 bytes, down from
721,494,600 for the same-source full kit. The compact profile omits 103
downloaded Copilot CLI files and ten associated notice paths. The managed
Copilot SDK stays in the package. Both kits have the same seven public
replay inputs.

| Artifact | SHA-256 |
| --- | --- |
| `constellate-replay-only-win-x64.zip` | `CC929DF34DD23FE1FCAC75B857A1CEDD4EA0582E593BEDA012ECBA32F88E4231` |
| Compact kit manifest | `DFA5E4D22F3991B61526D77C0B9020350C73D239FF16880FB763D6F68751EB0C` |
| Direct recorded proof | `4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE` |

| Command | Observed result |
| --- | --- |
| `pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -ReplayOnly -OutputDirectory $kit` | Exit 0 in the clean source copy. It published 583 payload files. |
| `pwsh -NoProfile -File D:/Constellate/runs/Constellate-Windows-ReplayOnly-E662B83-20261204/Qualify-ReplayArchive.ps1` | Fresh extraction into a directory with spaces verified every hash. Windows PowerShell 5.1 ran both shipped commands with provider credential environment variables cleared and no SDK or external harness on the process PATH. The 22-event recorded and 21-event authored replays each passed 24 rows, kept their declared origins and closed their Relate children. The direct read-only query matched the full kit proof byte for byte. The snapshot, kit and ZIP kept their hashes. |
| `pwsh -NoProfile -File tools/release/Test-ReplayKit.ps1 -KitDirectory $extractedKit -ManifestSha256 $manifest` | Both keyless replays and the packaged input checks passed. |
| `pwsh -NoProfile -File tools/release/Test-ReplayKitRelateNotice.ps1 -KitDirectory $extractedKit -ManifestSha256 $manifest` | Five passed, zero failed. |

The private ZIP and receipts are under
`D:/Constellate/runs/Constellate-Windows-ReplayOnly-E662B83-20261204`. Both independent
reviews accepted the local headless engineering scope. Zero models ran.
The manifest reports `ReleaseReady=false`. The three AgentMemory 2.3.1
notice rows still require distribution review. Formal freeze, platform
qualification, the final snapshot and the fresh-person run remain open.

### Matched Windows and Linux qualification for retained source

Clean `d8d45a0` built a full 668-file engineering kit in an Ubuntu
24.04 x64 container. It used .NET SDK 10.0.403, copied pinned caches and
no network. All 18 qualification, 146 helper, 21 artifact refusal,
five Relate notice and 18 Copilot notice checks passed. The 68 App and
13 Recorder test case names and results match the Windows tests at
the same source. The Windows signed-in account kit has 583 payload
files and uses the compact profile. All seven public replay inputs
match between the kits.

The Linux test staged the actual packaged managed hook and used the
installed `dotnet` to dispatch both fixture Write boundaries. The
retained-source reader then resolved the captured bytes from a
controlled applied receipt after the fixture checkout changed. The
test kept the original packaged runtime configuration and managed
assembly bytes. It used no model or editor.

A separate Ubuntu container with networking disabled and no SDK
extracted the exact 669-file archive, including its manifest. It ran
both commands shipped in `RUN.md`. The recorded replay applied 22
events and the authored preview applied 21. Both reached 24 passing
rows and closed their Relate children. A read-only query on a fresh
recorded store clone returned the exact proof from the current
`d8d45a0` Windows kit. The archive, extracted files and query snapshot
kept their hashes.

| Artifact | SHA-256 |
| --- | --- |
| Linux manifest | `B2AECD229D5693F82A2CF9A7EFEB334183A27564C155B04251007B3AED6F456F` |
| Windows compact manifest | `64122A6E93EF11CDA22C348F6B21717E849CD75067254C374A8C46B97A17EE6E` |
| Linux archive, 269,070,027 bytes | `78EE142363DF6E53094F4EF4E3458792B88C7C4A2E5EC8754A2F80E180B42094` |
| Matching recorded proof | `4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE` |

The private archive and receipts are under
`D:/Constellate/runs/Constellate-Linux-D8D45A0-20261204`. Both independent reviewers
accepted the scoped package and runtime evidence. The builds report
`ReleaseReady=false`. The full solution baseline is `291b79f`.
Native Linux UI, native macOS, Windows confinement, notice closure,
D9, H10 and the fresh-person rehearsal remain open.

```powershell
# Linux container entry point for the package, tests and hook probe
bash /transfer/qualify-cold.sh
# From Windows, after that container exits
$evidence = 'D:/Constellate/runs/Constellate-Linux-D8D45A0-20261204/transfer'
python (Join-Path $evidence 'Verify-MatchedQualification.py')
python (Join-Path $evidence 'Verify-SdkFreeRuntime.py')
```

### Native Linux qualification for the clarified row labels

The clean `e662b83` source transferred as a standalone one-commit tree
to native Ubuntu 24.04 x64. The container used a private tmpfs, the
pinned .NET SDK 10.0.403 and retained package inputs. Networking was
disabled. The qualification produced a 668-file engineering kit.
All 146 helper, 18 qualification, 21 artifact refusal, five Relate
notice and 18 Copilot CLI notice checks passed.

The relocated native package applied 21 authored and 22 recorded events.
Both replays recovered 24 rows, retained the exact sentence and closed
their Relate children. A read-only query on a new recorded `.rl` clone
returned the exact Windows proof and left the clone unchanged.

The 41 affected App tests passed on Linux. Their xUnit case names and
outcomes matched the Windows results for Workspace, Inspector and live
workflow captions. The full solution result remains pinned to the
[earlier qualification](#matched-qualification-for-conversation-synchronization).

```powershell
# In the isolated Linux checkout
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release -m:1 -p:CopilotSkipCliDownload=true -p:CopilotCliBinaryPath= --filter 'FullyQualifiedName~UsabilityRoundTwoTests|FullyQualifiedName~WorkspaceStoryTests|FullyQualifiedName~LiveWorkflowTests'
# From the Windows host, compare the retained receipts
python D:/Constellate/runs/Constellate-Linux-E662B83-20261204/Verify-MatchedQualification.py
```

The container exited 0. Its source transfer, script, manifest, proof and
test receipts are under `D:/Constellate/runs/Constellate-Linux-E662B83-20261204`.
Manifest SHA-256 `0EBA9C5EBCFB942C4E14762EAF0E19D600519301E7309D909636F537EE2A2A41`.
Matched receipt SHA-256 `49A41FCF9A7CEA504CFB5BF461F237C4F89B4E911D55A78F99EF76A2A02F84E9`.
Both independent reviews accepted the source binding, matched cases and
proof. The Linux kit stays `ReleaseReady=false`. The run covered terminal
replay and affected cases. No model or native GUI ran. D9, H10 and final release
acceptance remain open.

Clean `e1eba84` adds playback mark motion, direct verified source in
Inspector, and scoped discovery for the Claude Fixer. The earlier local
01 and 02 launches verified its 689-file kit. Both keyless routes recovered 24
rows and preserved the exact direct Relate proof. Headless startup and
reopen preserved the workspace identity with zero Claude starts. Seven
App cases passed against the eleven packaged modules, and 41 request and
role cases passed from the same source. The isolated copied viewer read
all 140 genuine j11 events. The following `1b8a500` participant viewer
used the same recording.
[Participant viewer preflight](../reviews/2026-12-03-d9-interaction-rating.md#4-december-participant-viewer-with-synchronized-conversation)

The kit remains for local walkthroughs. Full Windows confinement,
redistribution, D9, freeze selection and the fresh H10 recording are
open. [Exact pins, commands and receipts](../reviews/2026-12-04-playback-and-selected-source.md#prepared-windows-walkthroughs)

### Aligned local walkthrough shortcuts

The earlier 01 and 02 launches used the `1b8a500` Conversation build with
the matching participant viewer. Part 01 still builds from source when the local kit
is unavailable. The exact double-click replay command verified all 690
files, replayed 22 public recorded observations through Relate, found
24 passing rows and closed the replay child. It was invoked from D:
outside the checkout.

The 02 preflight verified the same installed kit. It resolved the
inherited and Windows user key locations without printing credentials.
An explicitly selected `e1eba84` still verified its earlier 689-file
kit. The explicit `1b8a500` option uses the frozen-run directory for that
selection. An unregistered source was refused.

The model-free startup variant opened a disposable workspace in the new
build and reopened it with the same identity. It also created a separate
workspace using `e1eba84` and reopened it on `1b8a500` with its identity
unchanged. These fixtures exercise startup compatibility. The user's
existing workspaces were left untouched. No model call ran.

The [updated approval step](../walkthrough.html#live-proposal) follows
**Inspect pending input** to **Inspector**, where the human uses
**Approve rule** in the live workspace. Its new image was captured from
the actual App rendering the public 22-event recording. The captured
recording shows the proposal with the composer read-only. The guide
check verified 66 links and 24 image references. Two independent
reviewers verified the launch pins, startup evidence and instructions.
This change sets the local walkthrough default. The formal freeze and
the fresh human H10 recording remain open.

```powershell
.\Open-Constellate-Replay.cmd -VerifyOnly
.\Start-Constellate-Live.cmd -VerifyOnly
.\Start-Constellate-Live.cmd -FrozenSource e1eba84 -VerifyOnly
$checks = 'D:/Constellate/runs/Constellate-Walkthrough-1b8a500-20261204'
Get-Content -LiteralPath (Join-Path $checks 'part-01-verification.json')
Get-Content -LiteralPath (Join-Path $checks 'part-02-verification.json')
Get-Content -LiteralPath (Join-Path $checks 'workspace-reopen-verification.json')
```

### Same-source Windows keyless archive

Clean `e1eba84` also built a Windows replay-only ZIP from the same
source packet prepared for native Linux. All seven public replay inputs
match the full Windows kit. The archive has 577 entries, including the
manifest. Its 576-file payload omits 103 downloaded Copilot CLI files
and ten related notice files. The managed Copilot SDK remains included.

| Archive pin | SHA-256 |
| --- | --- |
| `constellate-replay-only-win-x64.zip` | `70D9A1CA72F88DDEECCC7DABC420A6887E3CC24BB7AF25C4B912718B8C44DBFC` |
| Extracted `kit.manifest.json` | `D60CFE177608A26655FCA062B800C88835FB110A5549CEEA03C033C6CF13A5ED` |

Both shipped `RUN.md` commands exited 0 in Windows PowerShell 5.1
from a new extraction with spaces in its path. The recorded route
applied 22 observations and the authored preview applied 21. Both
returned 24 passing rows, closed Relate, and left the archive and payload
hashes stable. The recorded snapshot returned the same direct proof row
as the full `e1eba84` kit. All five Relate notice checks passed. Two
independent reviewers verified the archive and its scope.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Windows-ReplayOnly-e1eba84-20261204'
pwsh -NoProfile -File (Join-Path $trial 'Build-ReplayOnlyWindows.ps1')
pwsh -NoProfile -File (Join-Path $trial 'Verify-WindowsReplayArchive.ps1')
```

This archive verifies the standalone terminal route. Three AgentMemory
notice entries, redistribution and the H6 fresh-person walkthrough
remain open.

### Windows replay shortcut rehearsal

The Windows kit builder now includes **Open-Replay.cmd**. The guide leads
with the recorded desktop replay, then gives the two terminal routes and
the optional read-only query on a separately supplied recorded snapshot.
The packaged launcher uses the bundled App and Relate binary and opens
an isolated temporary replay store.

The Windows rehearsal built the replay-only kit from `e140e6a` with the
three recorded tooling edits. The 578-entry ZIP was extracted under a
path with spaces. Running **Open-Replay.cmd** from outside that folder
opened Checkpoint Lab as a read-only store recording. Workspace showed
24 passing rows. Timeline opened the earlier failed check at 23 rows
and Inspector identified missing row 17. **History Waiting** moved to
event 94 and **Play recording** returned to event 132. Closing the app
left neither the App nor its Relate child running. The shortcut exited
0 and all 577 payload hashes stayed intact.

Both original terminal commands passed from the extraction in Windows
PowerShell 5.1 with 22 recorded and 21 authored events, 24 rows each,
and the existing Relate proof. A separate offline Linux run passed 142
release helper checks. The full Windows helper suite stopped at its
existing symlink privilege requirement. Two independent reviewers
accepted the launcher and guide scope. The final guide incorporates
the Inspector arrow, actual JSON field names and recorded snapshot
wording observed in review. The launcher and terminal blocks are the
same as the rehearsed artifact. No new model or fresh-person H6 ran.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Judge-OpenReplay-20261204'
pwsh -NoProfile -File (Join-Path $trial 'Pack-And-Verify-Replay.ps1')
& (Join-Path $trial 'Judge extraction with spaces/Open-Replay.cmd')
```

The dirty-source rehearsal archive is an engineering artifact. Its launcher
was carried unchanged into the clean engineering build below.

### Clean Windows archive with the replay shortcut

Clean `d7815dc` rebuilt the 578-entry Windows replay-only ZIP using the
81 pinned offline NuGet archives. The extracted **Open-Replay.cmd** is
byte-identical to the native rehearsal. The seven public replay inputs
match as well. `RUN.md` includes the tested Inspector route and describes
the recorded snapshot and the two terminal routes separately.

| File | SHA-256 |
| --- | --- |
| `constellate-replay-only-win-x64.zip` | `C6C4A89B13FB52284BC1D22D4CED589B0E1519348A276864BA99161D3ADC41C5` |
| `kit.manifest.json` | `A353E2D05B463050C29A144E1A6DF9F9B9CF37D3D72DDC85A8D2E1A71FD1EB83` |

The two commands copied from the fresh extraction passed in Windows
PowerShell 5.1. The recorded route replayed 22 events and the authored
preview replayed 21. Both reached 24 rows and closed their Relate child.
The direct recorded proof matched the earlier Windows and Linux result
and preserved its snapshot. All 577 payload files kept their hashes.
All five Relate notice checks passed. Native desktop use of the shortcut
was exercised in the rehearsal above. Freeze selection, fresh-person
H6, redistribution and full Windows confinement remain open.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Judge-OpenReplay-Clean-20261204'
pwsh -NoProfile -File (Join-Path $trial 'Verify-Clean-Archive.ps1')
```

### Clean Windows Conversation replay archive

Clean `9d2b7b6` includes the owned Claude Conversation and the separate
Inspector approval route. It built a 578-entry Windows replay-only ZIP
from the 81 pinned offline packages and the same seven public replay
inputs. Both shipped commands ran in Windows PowerShell 5.1 from a fresh
extraction. The recorded route played 22 events and the authored route
played 21. Both returned 24 passing rows. A direct query on the recorded
snapshot matched the established Relate proof. All five Relate notice
checks passed.

| File | SHA-256 |
| --- | --- |
| `constellate-replay-only-win-x64.zip` | `67B69D9F7E919B9201EE49322529B1647D06688F8EA03583A910744A8618F33C` |
| `kit.manifest.json` | `1AD1262F0C5A96820875017F7A4BEE3F5381A197C230D2C0923DCF96D773A35E` |

The operator ran **Open-Replay.cmd** from outside the extracted folder.
The native replay opened the recorded passing check. **History Waiting**
opened the pending proposal in Inspector. Conversation opened its own
session chooser and the Proposer thread was read-only at that time.
The shortcut exited 0, its owned Relate child closed and all 577 payload
files still matched their manifest. No model ran. This is local replay
qualification. The paid live Conversation trial, the human D9 viewer,
and the frozen release remain separate evidence.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Windows-Replay-9d2b7b6-20261204'
pwsh -NoProfile -File (Join-Path $trial 'Verify-Clean-Archive.ps1')
& (Join-Path $trial 'Judge extraction with spaces/Open-Replay.cmd')
```

The corrected `19c6a3b` source passed all **706 Windows App cases** in
14 min 46 s, with zero failures or skips. Its keyless Windows archive
reran both shipped routes at 24 rows. The native Inspector showed the
pending proposal and its current-rule Importer receipt read-only.

The completed offline Linux run used the same clean source and passed
**3,908 tests in 11 suites**. All 706 App test identities matched the
Windows run. The full Linux kit and replay-only Windows kit matched all
447 build inputs and seven public replay inputs. The Linux kit passed
both relocated routes, 18 qualification checks, 142 helper checks,
21 artifact refusals, five Relate notice checks and 18 CLI notice checks.

The exact Linux archive also passed both shipped commands as a non-root
user in a separate SDK-free Ubuntu container with no network. All 669
archive files kept their hashes. Linux and Windows each reached 24
rows, closed both Relate children, and returned the same direct read-only
proof row with SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.

| `19c6a3b` artifact | SHA-256 |
| --- | --- |
| Windows replay-only ZIP | `E1E9B2FDD8ADC9DBE84175D1952E9226116A91084D30003C281A147776FFB5FE` |
| Windows full App TRX | `119369A1D19DEE32F5E40EF0BEC7077DA7CDF724BAC6FEE2EB7FFD7719535FF6` |
| Linux full manifest | `CC1B1592E75FE0FF2D33BDF2D86C512834C3FCC656E44EE5084D2A06F7B36B66` |
| Linux SDK-free rehearsal archive | `5FE1DE26011121FD5BC047E31DCAA1FDB1F4BA16EB9E69A1FD39CFE0A6FEC0C5` |

Both reviewers verified the exact operating system and source claims. The
Windows App TRX is under `D:/Constellate/runs/Constellate-Windows-Full-App-19c6a3b-20261204`.
The Linux receipts and SDK-free driver are under
`D:/Constellate/runs/Constellate-Linux-19c6a3b-Full-20261204`. D9, H6, Windows confinement,
native macOS, H10 and redistribution remain open.

### Windows replay archive with Conversation synchronization

Clean `1b8a500` built a separate optional Windows x64 replay-only kit.
It includes chart-to-Conversation selection and the replay clock changes.
Both actual `RUN.md` commands passed in Windows PowerShell 5.1 from a
fresh extraction path with spaces. The recorded and authored entries
played 22 and 21 events, respectively, and each reached 24 passing rows.
Both Relate children closed. All 577 payload files and the read-only
recorded snapshot kept their hashes. The direct query returned the same
proof row, and five Relate notice checks passed.

The ZIP is `D:/Constellate/runs/Constellate-Windows-Replay-1b8a500-20261204/constellate-replay-only-win-x64.zip`.
Its SHA-256 is
`542EF2098F01A9AD748D9DE9B4609BE2CF7513F29261B5EA1B01BBB3F568DCD8`.
The manifest SHA-256 is
`00ACACA77ADDDCEA8E0B7CFBE205CAD87812A14790500B9B701B52C539BCC978`.
The package omits the native Copilot CLI. Its managed SDK and the existing
three AgentMemory notice gaps remain. Both reviewers accepted this exact
keyless scope. The 55 affected source checks and the native live
Conversation trial have their own receipts. The full App, Linux and
participant evidence above retain their original source pins.
[Conversation interaction evidence](D-workbench-and-lifecycle.md#conversation-and-timeline-synchronization)

### Full Windows preflight for the Conversation build

The matching full `1b8a500` Windows kit built from a clean checkout with
690 verified payload files. Compared with the earlier full Windows kit,
the file list adds `Open-Replay.cmd`. The App assembly and all seven
public replay inputs match the same-source replay-only kit. Both full-kit
replays reached 24 rows and closed their Relate children. Five Relate
and 18 Copilot CLI notice checks passed. A read-only query on a new
clone of the full kit's recorded replay returned the same proof row,
and the snapshot hash stayed unchanged.

The packaged startup verifier rejected a missing key before creating a
workspace identity. It then opened and reopened one disposable Git
workspace headlessly with a local placeholder. The identity stayed the
same and no Claude session started. A separate 121-file private viewer
copy loaded ten product assemblies from the kit and read the original j11
recording. It found 140 events, including the one pending proposal at
event 95 and the final state at 140. This check left the original history
and viewer unchanged and showed disconnected replay with approval
unavailable.

| Local preflight input | SHA-256 |
| --- | --- |
| Full kit manifest | `2163037FAAD9FB3592F4EEC04F963EBBFEDE32E7352DB008CF39CA9394E5232B` |
| App executable | `C1367CE6E3DDCC6FD5E685DA882079DFC22B6B539FD6595AE1A4AABC654E804A` |
| App assembly | `7E0A453FB829B358066FB9259AD41772D4FE7C8952C6B745D71AA7F8FCA16C50` |
| Cloned proof snapshot | `E039A95D25ABA3A3FE49DB3B669798EA957405330FE3AF85D0317920B424B932` |

The startup and replay receipts are under
`D:/Constellate/runs/Constellate-Windows-Full-Kit-1b8a500-20261204`. The builder rejected
the first output location outside its checkout. The retry used the
checkout's ignored `.relate` folder. The optional local launcher verified
all 690 files and the exact manifest with the command below. It used no
key and created no workspace. At that stage the default verified
`e1eba84`. The launcher rejected an unregistered revision before opening
an App.

```powershell
pwsh -NoProfile -File tools/release/Start-Constellate-Live.ps1 -FrozenSource 1b8a500 -VerifyOnly
```

The prepared pins support a later freeze choice. Participant review,
release notices and the fresh human approval and Fixer run retain their
own gates.

### Windows scrubber test correction

The unfiltered Windows App run on `1b8a500` passed 709 of 710 cases.
`RecordedViewsTests.TimelineKeyboardFocusAndSelectionAreSeparate`
still expected a full focus outline on the scrubber. The current UI
uses a local keyboard cue on the thumb. The correction removes the
superseded equality assertion. The test continues to check standard
control focus and independent Timeline selection. A dedicated test
checks the thumb cue, absence of the full outline and arrow-key stepping.

All 42 tests in the two affected classes passed with the correction.
The original unfiltered TRX remains under
`D:/Constellate/runs/Constellate-Windows-Full-App-1b8a500-20261204`, and the focused TRX
is under `D:/Constellate/runs/Constellate-Scrubber-Focus-Test-Correction-20261204`.
The correction changes only a test assertion. The full unfiltered Windows
App repeat at `291b79f4442a34bfb5a67d421ad8ff49c1c5e931` passed **710 of
710 cases** with zero failures or skips in 15 minutes. The test identity
comparison retained all 706 cases from `19c6a3b` and accounted for four
new cases. The TRX under `D:/Constellate/runs/Constellate-Windows-Full-App-291b79f-20261204`
has SHA-256 `3EAFA8A93150D48C8DD44A5EF2485CF3D68213FAE81F92FA4BF4AADF9D49C52E`.
The product and replay inputs match the staged `1b8a500` Windows full
kit. The matching native Linux qualification started after the Windows
result passed its prerequisite check. No model calls ran.

```powershell
dotnet test tests/Constellate.App.Tests -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false -p:CopilotSkipCliDownload=true --filter 'FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~WindowTests'
```

### Matched qualification for Conversation synchronization

The clean `291b79f` source passed **710 Windows App tests** and **3,912
native Linux x64 tests across 11 suites**, with zero failures or skips.
Both runs contain the same 710 App case identities. The four additions
from `19c6a3b` cover selecting Conversation evidence by type, scroll and
Less motion, synchronization with the replay clock, and keyboard focus
on the scrubber thumb. All other solution suite case identities matched
the previous native Linux run.

The Linux run started after the Windows result passed its prerequisite
check. It used .NET SDK 10.0.403, empty build outputs, copied dependency
caches and disabled networking. The Linux manifest has 668 payload files
and SHA-256 `94B7BCE84D4CA0C6CBF69C38AFABCD3254DE5D92833CA1E402156B4C98AB9EF2`.
Its 382 product and replay build inputs and seven public replay inputs
match the prepared Windows full kit built from `1b8a500`. The source
test runs use `291b79f` with the corrected assertion.

The Linux kit passed both relocated replays at 24 rows, 18 qualification
checks, 142 helper checks, 21 artifact refusal checks and 23 notice
checks. The first comparison used the 141-helper count from an older
run. The corrected comparison checks the retained `19c6a3b` baseline,
which also passed 142. The saved Relate proof matched Windows byte for
byte, with SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.

An independent runtime container extracted the exact Linux archive. On
Ubuntu 24.04 without the SDK or network access, both shipped `RUN.md`
commands reached 24 rows and closed their Relate children. The recorded
route applied 22 events. The authored preview applied 21. A read-only
query reproduced the Windows proof. The snapshot and all 669 archive
files, including the manifest, kept their hashes. Archive SHA-256 is
`8BB1B8759320E05E313935FA5DC3CE68C4FDEC02CBB06B920E391E520B8015E6`.

```powershell
# In the sealed native Linux checkout
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
# From the Windows operator shell
$qualification = 'D:/Constellate/runs/Constellate-Linux-291b79f-Full-20261204/transfer'
python (Join-Path $qualification 'Verify-MatchedQualification.py')
python (Join-Path $qualification 'Verify-SdkFreeRuntime.py')
```

Both independent reviewers accepted the paired test and package evidence.
The design reviewer separately verified the SDK-free terminal receipt,
archive hash and direct proof. No model call ran. Human D9, freeze
selection, the fresh H10 recording, portable acceptance, redistribution
and the fresh-person judge replay remain open.

### Same-source native Linux qualification

Clean `e1eba84` passed **3,908 tests across all 11 suites**, including
706 App tests, with zero failures or skips. The run used .NET SDK
10.0.403, a non-root user, native Linux x64 storage and disabled
networking. It copied the retained dependency caches and built from
empty solution output folders. The 3,907 preceding case identities
were all retained. The added case covers Workspace Graph playback
arrivals and Less motion.

The 668-file kit passed both relocated replays at 24 rows and passed
18 qualification checks, 141 helper checks, 21 artifact refusals,
five Relate notice checks and 18 Copilot CLI notice checks. Linux
manifest SHA-256 is
`D4233A34EDFB8DF2B9A041ABB58ADF5032BEB2253FDF468F66A9B75761520350`.
All 445 canonical build inputs and seven public replay inputs matched
the Windows kit. The first outer comparison rejected a file that
mixed LF with one CRLF. The comparison audit reproduced the Windows
manifest digest from the file bytes and matched the normalized Git
bytes. The four differing Windows hashes were all due to line endings.
The direct Relate proof matched Windows byte for byte and kept the
snapshot hash stable.

The Linux archive also passed both shipped `RUN.md` commands as a
non-root user in a separate offline Ubuntu 24.04 container without
the SDK. All 669 archive files verified. The recorded route applied
22 events and the authored route applied 21. Both reached 24 rows
and closed their Relate children. The read-only query reproduced the
same proof and left the extracted snapshot unchanged. The archive
SHA-256 is `8ACC20534D9167794D62D9F9792F2D2F8F5D38B2A7F0ED4F3EA3E34CF1AFADF1`.

```powershell
# In the sealed native Linux checkout:
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
# From the Windows operator shell:
$trial = 'D:/Constellate/runs/Constellate-Linux-e1eba84-Full-20261204/transfer'
python (Join-Path $trial 'Verify-FullQualification.py')
python (Join-Path $trial 'Verify-SdkFreeRuntime.py')
```

Two independent reviewers verified the test set, exact package and
SDK-free replay evidence. Native GUI acceptance, human D9, the fresh
frozen recording, H6, full Windows confinement, native macOS and
redistribution remain open.

## 4 December matching Windows and Linux kits with contextual tabs

Clean `078f0ce` is the source of the earlier matching Windows walkthrough kit
with Timeline arrival motion, proportional Workspace layout and the
three contextual tabs. The Windows source tests and the offline native
Linux x64 source tests passed the same 94 affected App cases. The Linux
run used a fresh checkout with retained offline dependency caches and
the pinned .NET SDK 10.0.403. Both independent reviews checked the
source transfer, case comparison and engineering scope.

The Linux kit passed 18 qualification checks, 140 helper checks and
21 artifact refusal checks. All 668 payload files verified. Both
relocated keyless replays reached 24 passing rows, with 21 authored
events and 22 recorded events. The five Relate and 18 Copilot CLI
notice checks passed. The Linux manifest SHA-256 is
`0A6FAFDB1B9229CD6695FDA81565D4017652120E6937A436F8FAD2A9AA87C30B`.
The corresponding 689-file Windows manifest SHA-256 is
`6ECBF9866B873C455B087227583D33FFD32EE1E0CE1AC9AC5D5C69434EE8CF5E`.

The archive comparison matched 442 canonical build inputs, 47 published
package archives and all seven public replay inputs. Four source files
differed only in Windows line endings. The direct read-only Relate proof
matched byte for byte with SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The Linux archive SHA-256 is
`0109512DE481869F4CFBF0FE1235F1F457F277FA8773D8FF0612F748091D76A2`.

```powershell
$transfer = 'D:/Constellate/runs/Constellate-Linux-078f0ce-20261204/transfer'
pwsh -NoProfile -File (Join-Path $transfer 'Start-MatchingLinux.ps1')
pwsh -NoProfile -File (Join-Path $transfer 'Finish-MatchingLinux.ps1')
```

The native run, platform comparison and SDK-free check exited 0. A
fresh extraction in offline Ubuntu without a .NET SDK ran both
commands shipped in `RUN.md`. Both Relate children exited, the same
proof returned and all 669 archive files kept their hashes.

The full 3,891-test Linux suite receipt remains on `cf194d7`. Native
macOS is parked. Human D9, Windows confinement, the fresh frozen
recording and the final redistribution review remain open.

### Full solution run on the contextual tabs

The offline native Linux run from clean `078f0ce` executed all 3,901
cases in 11 suites. It passed 3,899 and failed two in the App suite.
The official qualification exited 1 at the test stage. Its earlier
94-case result and SDK-free archive check retain their original scope.

| Failing case | Observation |
| --- | --- |
| `TimelineAndInspectorShowSeparateFactsAtTheSelectedClock` | Conversation omitted the selected session's recorded follow-up and its acknowledgement facts. |
| `HeadlessImportedRuleIsLabelledSourceHistoryAndNeverEnablesComposerApproval` | Conversation omitted the provenance caption for an imported rule with no recorded human words. |

Both selections retained the default Conversation tab. The repair
reuses the recorded command rows for the selected ledger session and
shows the same imported source-claim caption as Inspector. Follow-up
and interrupt controls remain in Inspector. Conversation takes its
facts from the selected clock and harness. The two reviews accepted
the typed-selection guard, and a regression checks that an observed
member sharing the session ID cannot pull in those rows.

An initial focused Windows run passed five cases. A broader run with
incremental build outputs passed 16 of 17 and failed the new
typed-selection assertion.
A clean rebuild of `31bbd1e`, with both assemblies bound to that
revision, passed all 17 cases including the assertion. All three
TRX files are under `D:/Constellate/runs/Constellate-Context-Provenance-Windows-20261204`.

The original failure receipt is in
`D:/Constellate/runs/Constellate-Linux-078f0ce-Full-20261204/transfer/app-original-with-failures.trx`
with SHA-256
`DDFFDE7C06AA4A24A6F281AE45F5D9C1CE4375A05A9EE8DBA102AA53C60ADE45`.
The transfer directory contains the exact runner and container exit.

### Repaired Conversation in the Windows kit

Clean `31bbd1e` built a 689-file Windows engineering kit. The package
audit verified all 50 published-package bindings. Both keyless replays
reached 24 passing rows and returned the same read-only Relate proof.
The missing-key guard exited before opening a workspace, and two
model-free starts kept the same workspace identity.

The Windows 01 and 02 shortcuts used this kit for these checks. The 01 shortcut replayed
22 recorded events and recovered all 24 rows. The 02 shortcut reused
the saved Windows user key and reopened without a prompt in the
model-free startup check. The D9 shortcut uses its ten
product assemblies and verifies all 121 saved-history viewer files and
the same original 140 events. The package-bound viewer passed all 24
headless tab activations at 1100 × 760 and 1440 × 900.
Three App cases also passed with the exact packaged assemblies,
including both recovered details and the four-view tab check.
[Repaired participant viewer](../reviews/2026-12-03-d9-interaction-rating.md#4-december-repaired-participant-viewer)

```powershell
$receipts = 'D:/Constellate/runs/Constellate-Context-Provenance-Kit-20261204'
python (Join-Path $receipts 'Verify-CurrentPackage.py')
pwsh -NoProfile -File (Join-Path $receipts 'Verify-CurrentKit.ps1')
.\Start-Constellate-Live.cmd -FrozenSource 31bbd1e -VerifyOnly
& 'D:/Constellate/runs/Constellate-Replay-Transport-20261204/Open-Constellate-Replay.cmd' -VerifyOnly
.\Open-Constellate-Review.cmd -VerifyOnly
```

The kit manifest SHA-256 is
`96E64F5CB80A100023116BC64F4E7C122CE0B5429AECEA6C91E8173ACCFCD7DE`.
This is an engineering launch option. The participant observations,
freeze selection and fresh H10 recording remain open.

### Full native Linux repeat on the repaired source

Clean `31bbd1e` ran the official full solution qualification on
offline native Linux x64. All 3,901 tests in the 11 suites passed,
including all 701 App cases and both cases that failed on `078f0ce`.
The test stage exited 0. The original 3,899-pass receipt remains
available with the two failed cases and their exact source.

The full qualification exited 0. Its relocated 668-file Linux kit
passed both keyless replays with all 24 rows and closed each Relate
child. It passed 18 qualification checks, 140 helper checks, 21
artifact refusal checks, and the Relate and Copilot CLI notice
checks. The Linux manifest SHA-256 is
`D901CA021C3F5ABE7FBB6B8F74D08924BEDC5E77888DF539E4161F39EE9F2112`.

The Linux and Windows kits match all 442 canonical build inputs,
including four Windows line-ending differences, and all seven public
replay inputs. The direct read-only Relate result matches byte for
byte with SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The SDK-free extraction receipt remains tied to the earlier
`078f0ce` archive. Full Windows confinement, native macOS, D9
participant acceptance and fresh H10 remain open.

```powershell
$transfer = 'D:/Constellate/runs/Constellate-Linux-31bbd1e-Full-20261204/transfer'
pwsh -NoProfile -File (Join-Path $transfer 'Finish-SolutionQualification.ps1')
python (Join-Path $transfer 'Compare-RepairedKits.py')
```

### Windows App reliability follow-up

The unfiltered Windows App run on `078f0ce` completed 701 cases in
31 minutes 35 seconds. It passed 697 and failed four. No case was
skipped or unexecuted. The terminal TRX has SHA-256
`85F7BFC350D01D076AC74ADBEF6E6DB93519980D06CE85F4F9FB542885FCFCB7`.

| Outcome on `078f0ce` | Follow-up |
| --- | --- |
| Conversation omitted a recorded follow-up and an imported rule’s provenance in two cases. | Both cases passed on the repaired `31bbd1e` Windows package. |
| `FutureAndNonFileCommandsFailClosedAndAcceptedBytesCannotBeOverwritten` hit a Windows command-file sharing violation. | A native regression reproduced the violation. The source repair and packaged cohort checks verified the fix. |
| The `feed` case of `HeldQueryCannotPublishAcrossExplicitNavigationEvenAfterReturnToLive` stopped at its unconfirmed setup approval. | The same case passed in the isolated `31bbd1e` repeat. Its original failure remains unexplained. |

The original run and isolated repeat are retained under
`D:/Constellate/runs/Constellate-Windows-App-078f0ce-20261204` and
`D:/Constellate/runs/Constellate-Windows-Reliability-31bbd1e-20261204`.
The isolated repeat passed all four Memory Search variants and
the cohort case on the retained assemblies. Its TRX SHA-256 is
`CC92CCFA4EEFEC4FE42C359DB2C48B36EAC095B74204AD9168F5F35F79649E24`.

#### Headless cohort sharing repair

A Windows test exposed the same sharing violation by holding a read
handle across publication of an actual cohort test command. The
original app failed at the command open with Win32 sharing violation
32. The repaired app polls at its existing interval until that
pending command can open for reading. It then validates the exact
bytes and holds that original read handle until close. A blocked
command produces no receipt. The test also checks that the accepted
handle excludes a writer.

All 25 affected Windows App tests passed with the pinned Relate
runtime. The corrected App's authored and recorded replays applied 21
and 22 events respectively, each recovered 24 rows, and neither
initialized the UI. Both independent reviews accepted the retry
scope. The traces under `D:/Constellate/runs/Constellate-Windows-Cohort-Share-20261204`
retain the original failure, corrected run and both replay receipts.
This is a headless operator-path repair. The D9 participant package
continues to verify its previously reviewed UI and original j11
recording. No model or human approval ran in this check.

Clean `4ff6a58` passed the same 25 selected cases in the offline Linux
repeat. The native file-lock scenario runs on Windows. The Linux
authored and recorded replays also passed with 21 and 22 events and
24 rows each. The test command, container exit and comparison are
retained under `D:/Constellate/runs/Constellate-Linux-Cohort-Share-20261204`.

```powershell
$evidence = 'D:/Constellate/runs/Constellate-Windows-Cohort-Share-20261204'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --artifacts-path (Join-Path $evidence 'artifacts') -m:1 -p:CopilotSkipCliDownload=true --blame-hang-timeout 3m --blame-hang-dump-type none --filter 'FullyQualifiedName~LiveCohortTests' --logger 'trx;LogFileName=corrected.trx' --results-directory $evidence
```

#### Packaged Windows cohort repair

Clean `49ed5c3` produced a 689-file Windows full kit. All 25 cohort
cases passed with its ten packaged product assemblies and the pinned
Relate runtime. The kit’s authored and recorded replays reached 24
passing rows and returned the prior read-only Relate proof. The
missing-key guard and two model-free workspace opens also passed.

Compared with `31bbd1e`, the 442 build inputs differ only in the
headless command reader and the two previously reviewed shortcut pins.
The public replay inputs are identical. The package’s ten modules
verified the original 140-event j11 export, including Waiting at
event 95 and Latest at event 140. The verified readback stayed
disconnected with Send unavailable. The existing D9 participant
shortcut records its own source binding.

The package manifest SHA-256 is
`DB8405008CD1B74D82767E3C45B88E82506FF0E9B461FDE602901EC9A1FB7E4A`.
The package and test receipts are under
`D:/Constellate/runs/Constellate-Windows-Cohort-Kit-20261204`. The first package build
refused an output outside the checkout. The retry used the ignored
`.relate` directory. The read-only H10 recipe verified all 689 files
for each of its seven engineering options. Participant acceptance and
the fresh human-approved recording remain open.

#### Unfiltered Windows App result on `49ed5c3`

The exact package finished at **700 passed, two failed and zero skipped**
from 702 cases in 31 minutes 28 seconds. The process exited 1. The test
assembly, ten product modules, manifest and Relate executable kept their
hashes. The comparison matched all 701 earlier test identities and the
new command-file regression. All four failures from `078f0ce` and the
new regression passed in this repeat. The TRX SHA-256 is
`36506FC977FB3F23F8E4F393A30CB8C8F3001772E4FC3D163508C98DA553F0F6`.

| Case | Observed failure |
| --- | --- |
| `ControlledCompleteFlowKeepsInspectionAndSyntheticComposerPausesDistinct` | The synthetic cohort ended after the baseline command and before its proposal pause. The prior 25-case packaged run passed this case. The unfiltered result has no failure-stage receipt beyond the missing pause. |
| `CanonicalApprovalThenCompatibleLinkedImportKeepsPerSourceOriginsAndActualHead` | The wait for `git add .mind` was cancelled. The fixture had already recorded and verified both approvals. This attempt did not reach the linked worktree import. |

The original TRX, output and independent comparison are under
`D:/Constellate/runs/Constellate-Windows-Packaged-App-49ed5c3-20261204`. Run
`python D:/Constellate/runs/Constellate-Windows-Packaged-App-49ed5c3-20261204/Verify-CurrentWindowsApp.py`
to reproduce the comparison from the saved results. Both new failures
remain open for focused diagnosis. The two-case recheck uses the same
Windows package. It ran after Linux and finished with one pass and one
failure. The linked-workspace case passed; the controlled cohort stopped
before the same proposal pause. The package and test assembly kept their
hashes. Its TRX SHA-256 is
`D86153E556D6B7B6BEDBBD383B3A89B858FC6BB9257F7535ACF6D9B751059FA7`.
The receipts are under `D:/Constellate/runs/Constellate-Windows-Reliability-49ed5c3-20261204`.

The instrumented driver used the same ten product modules and again
finished at one pass and one failure. The controlled cohort stopped in
the running baseline check, before obtaining a measurement or receipt.
The closure reported `InvalidDataException` and an unconfirmed outcome.
The linked-workspace case passed. A single-case repeat confirmed that
boundary again. The test output and TRX are under
`D:/Constellate/runs/Constellate-Windows-Failure-Diagnostics-20261204`.

That single cohort case failed with a 75-character temporary root and
passed in 33 seconds with a fresh 14-character root. The test driver,
product modules and Relate runtime were the same. The short-root TRX
SHA-256 is `EF884491A377F610724860DDC6C447355DA92F4908D2E3B6FAC5A446A8CD1319`.
This establishes a difference between the tested roots. The failing
filesystem or worker operation within baseline execution is still open.

#### Same-source Linux qualification on `49ed5c3`

The matching Linux run started at 13:23:32 Zürich time, after the
Windows process exited. It used the exact source tree in an isolated
Linux overlay filesystem with networking disabled. The official
`Invoke-ReplayKitQualification.ps1 -RunSolutionTests` command exited 0.
The eleven suites reported **3,902 passed, zero failed and zero
unexecuted**. Both cases that failed on Windows passed on Linux. The
added command sharing case exercises that behavior only on Windows.

Both relocated keyless replays reached 24 passing rows and closed their
owned Relate children. The 668-file Linux kit passed the 18 qualification,
140 helper and 21 artifact refusal checks, and the Relate and Copilot CLI
notice verifiers. Its manifest SHA-256 is
`7C986B5303A9675EF2365EDD9BE165C358FACDAE444E6734B951535A7ECDED53`.

The Windows and Linux kits matched 442 canonical build inputs and all
seven public replay inputs. Four inputs had line-ending differences.
Comparing against the bytes pinned by the Windows manifest verified those
differences. The recorded Relate proof matches byte for byte, SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
No model calls were made. Full Windows confinement, human D9, freeze
selection and the fresh H10 run remain open.

```powershell
$transfer = 'D:/Constellate/runs/Constellate-Linux-49ed5c3-Full-20261204/transfer'
python (Join-Path $transfer 'Verify-FullQualification.py')
```

#### Diagnostics for the two Windows failures

The controlled cohort fixture now captures the last known stage, failure
type and baseline check state if it ends before the expected pause. Its
diagnostic reads only selected fields from the controlled receipts. The
linked-workspace Git fixture distinguishes the existing ten-second process
exit deadline from test cancellation. Git's raw streams go to the existing
ignored fixture diagnostic directory. No timeout, retry or product behavior
changed.

The test-only Release build passed with zero warnings and errors after
rebinding the project references to the retained current build. Three
Windows cases passed for the missing-pause message, varied failure data and
private-text exclusion. Both independent reviewers accepted the changes.
The build, test and binding receipts are under
`D:/Constellate/runs/Constellate-Windows-Failure-Diagnostics-20261204`. The diagnostic
reproduced the original cohort failure. The Git deadline did not recur
in either focused run.

#### Windows recovery under a long work path

The direct baseline probe on the retained fixture reproduced Win32 error
267. Windows rejected `dotnet` startup in a 283-character project working
directory. Passing the project by absolute path from a shorter directory
started the pinned SDK, then MSBuild failed to launch `csc.exe` from the
long project directory. The same controlled sources measured 23 rows
with row 17 missing from a shorter project path. Both probe commands and
their receipts are under `D:/Constellate/runs/Constellate-Windows-Failure-Diagnostics-20261204`.

The long-path fallback runs the pinned SDK, compiler and workers in an
owner-only temporary directory. Source snapshots, sealed worker output,
bounded logs and the retained state go back to the original owned run.
The runner measures the retained state there. The fallback preserves
compiler rejection diagnostics and omits incidental worker files from
the evidence. Both independent source reviews accepted the change.
[Fixture behavior](../../fixture/CheckpointLab/LiveSourceRecovery.md)

The two new Windows path cases passed in the full fixture run. That run
finished at 70 of 72. Two ordinary experimental variants timed out at the
existing interrupt-worker deadline. Both used 182-character working
directories and stopped at durable cursor 8 without a fault receipt.
The original TRX SHA-256 is
`11CF699C07BB69B7DB30EE11692AC2365F5A9B76783CC71C04B174DD6F612864`.
All three ordinary variants passed in the focused repeat on that same
test assembly. The original full-run timeouts remain in the record.

`pwsh -NoProfile -File 'D:/Constellate/runs/Constellate-Recovery-LongPath-20261204/Run-LongPathCohort.ps1'`
passed the previously failing controlled App cohort in 32 seconds with a
72-character temporary root. It retained the ten `49ed5c3` App module
hashes and Relate binary, with only the rebuilt CheckpointLab fixture in
the engineering test packet. The test covered baseline inspection,
the 23-row result, the synthetic proposal and approval boundary, the
Fixer, the passing check and the return trace. No provider was called.

```powershell
$receipts = 'D:/Constellate/runs/Constellate-Windows-Cohort-Kit-20261204'
python (Join-Path $receipts 'Verify-CurrentPackage.py')
pwsh -NoProfile -File (Join-Path $receipts 'Verify-CurrentKit.ps1')
.\Start-Constellate-Live.cmd -FrozenSource 49ed5c3 -VerifyOnly
Get-Content -LiteralPath (Join-Path $receipts 'd9-and-build-input-comparison.json')
```

#### Windows engineering kit with the long-path repair

The clean `092a431` kit published 689 files. The package audit matched the
published package inputs, 113 retained Copilot files and notices, 334
runtime files and notices, and all seven public replay inputs. Three
AgentMemory notice entries and final redistribution review remain open.
The manifest SHA-256 is
`0D24445469F23C725B06D7F83B1B306E36514C065B18DC88C99DC0335C85AC55`.

Both relocated keyless replays reached 24 rows and closed their Relate
processes. The recorded query returned the prior exact proof row from a
read-only clone. The missing-key guard passed, and two headless opens
kept the same workspace identity with zero Claude starts. The viewer
bound to the eleven packaged modules read the same 140-event j11
recording. Waiting at event 95 and Latest at event 140 remained
available, with the composer disabled on the disconnected viewer.

The clean App test driver used those eleven exact package modules. The
long-path controlled cohort passed in 32 seconds with a 79-character
temporary root. Its TRX SHA-256 is
`4CF75448D782A27CC15DA98762A5C3F3AFF78DDECDEC0648111E8A04EAA1BBEC`.
The unfiltered App run passed all 705 tests with zero failures or skips
in 27 min 42 s. It used the same eleven packaged modules and a
71-character temporary root. All 702 prior case names and three new
diagnostic cases passed, including both earlier failures. The runner
rechecked the driver and module hashes before recording exit 0. Both
independent reviews accepted the App result. The TRX SHA-256 is
`CDF86AA22F261AB162E70957F0929C100FDB36F555163E647BC31C89C1985E12`.
The freeze launcher verified all 689 payload files with
`-FrozenSource 092a431 -VerifyOnly`. Human D9, full Windows confinement,
final freeze selection and the fresh live recording remain open.

The matching offline Linux source packet passed Git integrity checks.
The queue accepted the Windows terminal report before launching the
pinned Linux container. [Matching Linux qualification](#full-native-linux-qualification-on-092a431)

```powershell
$receipts = 'D:/Constellate/runs/Constellate-Windows-Recovery-Kit-092a431-20261204'
python (Join-Path $receipts 'Verify-CurrentPackage.py')
pwsh -NoProfile -File (Join-Path $receipts 'Verify-CurrentKit.ps1')
pwsh -NoProfile -File (Join-Path $receipts 'Verify-KitAndSavedHistory.ps1')
.\Start-Constellate-Live.cmd -FrozenSource 092a431 -VerifyOnly
pwsh -NoProfile -File (Join-Path $receipts 'Run-PackageAppTests.ps1') -Full
```

### Full native Linux qualification on `092a431`

The matching non-root Linux x64 run passed **3,907 tests across 11
suites** with zero failures or skips. It built clean solution outputs
with SDK 10.0.403, copied retained dependency caches, and ran with
networking disabled. All 3,902 previous case names were retained, with
three App diagnostic cases and two Windows-specific fixture cases added.
The Windows-specific fixture bodies are gated on their platform. The
705 App case names matched the separate Windows package run exactly.

The 668-file Linux kit passed both relocated replays at 24 rows, 18
qualification checks, 141 helper checks, 21 artifact refusals and the
Relate and Copilot CLI notice checks. The 689-file Windows kit matched
443 canonical build inputs and seven public replay inputs. Four source
paths differed only in line endings. The read-only proof was identical
on both platforms and kept its snapshot unchanged. The Linux manifest
SHA-256 is `6DB8F7601664E8AC9E36389610A4FEA04CD38B94050F373328407263A198366A`.

The exact Linux archive also passed both shipped `RUN.md` commands in
a separate offline Ubuntu 24.04 container without the SDK. The recorded
route applied 22 events and the authored route applied 21. Both reached
24 rows and closed their Relate children. All 669 archive files and the
snapshot retained their hashes. The recorded proof matched the Windows
row byte for byte at SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.

The native SDK-free process exited 0. The initial outer wrapper exited
1 on its empty-stderr assertion after Relate printed one informational
telemetry banner during the proof step. The two replay commands had
empty stderr. The receipt audit accepted that one exact banner,
rechecked the archive, proof and container settings, and exited 0
without running the replays again. The original logs and exit are
retained. The archive SHA-256 is
`4A401A1A58DDE4EF3E7F402236BA02CB0C12442B13DFF95F2E7F16C9779CD15D`.

```powershell
$transfer = 'D:/Constellate/runs/Constellate-Linux-092a431-Full-20261204/transfer'
python (Join-Path $transfer 'Verify-FullQualification.py')
python (Join-Path $transfer 'Verify-SdkFreeReceipt.py')
```

Both independent reviewers accepted the Linux solution and engineering
archive scope. Human D9, the fresh-person release trial, the fresh frozen
recording, full Windows confinement, native macOS and redistribution
remain open.

### Windows replay-only ZIP on `092a431`

The same clean source built a 576-file Windows replay-only kit from the
verified offline published-package inputs. Compared with the 689-file
full kit, it omitted 113 paths, exactly the reviewed set of native
Copilot CLI payload and related notices. It kept the managed Copilot
SDK and all seven public replay inputs. All five Relate notice checks
passed. The three AgentMemory 2.3.1 notice entries remain open.

| Pin | SHA-256 |
| --- | --- |
| 577-entry Windows replay-only ZIP | `096C616F5F0C7EA44CD7911558B389A31662BC24A5072F7835EB973775FDB5A3` |
| Extracted `kit.manifest.json` | `8207FCDCCFB526E465E7D49A8A89A6B3AD0F5B99AC1C51E37A68A14ABDF6BDC1` |

Both shipped `RUN.md` commands passed in Windows PowerShell 5.1 after
extracting the ZIP into a directory with spaces. The recorded and
authored routes applied 22 and 21 events respectively. Each reached 24
passing rows and closed its Relate child. The recorded snapshot's direct
read-only proof matched the full Windows kit. The archive, extracted
payload and snapshot kept their hashes.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Windows-ReplayOnly-092a431-20261204'
pwsh -NoProfile -File (Join-Path $trial 'Build-ReplayOnlyWindows.ps1')
pwsh -NoProfile -File (Join-Path $trial 'Verify-WindowsReplayArchive.ps1')
```

The build and all four archive checks exited 0. Both independent
reviewers accepted the private engineering archive evidence. The checks
used the existing Windows host and made zero model calls. The
fresh-person trial and redistribution review remain open.

## 4 December Windows kit with replay motion

The clean `c6e32db` checkout on C: produced a full Windows engineering
kit. It includes the fresh Workspace entry and compact replay controls
with motion. All 689 payload files and 50 published-package bindings
verified using the pinned 81-archive source. The 113 Copilot files and
notices, 334 runtime files and notices, and seven public story inputs
match the preceding verified bindings. The three AgentMemory notice
rows and final redistribution review remain open.

Both keyless replays reached 24 passing rows, preserved the exact
sentence and expected stale holders, and closed their Relate children.
The authored route applied 21 events and the recorded route applied 22.
The read-only query reproduced the existing proof with SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The missing-key check stopped before workspace creation. Two headless
opens then kept the same workspace identity and started zero models.
Four Avalonia replay tests passed with the ten packaged product assemblies.

```powershell
$receipts = 'D:/Constellate/runs/Constellate-Engineering-c6e32db-20261204'
$kit = 'C:/git/Constellate/.relate/freeze-engineering-c6e32db-20261204/Windows full kit'
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory $kit
python (Join-Path $receipts 'Verify-CurrentPackage.py')
pwsh -NoProfile -File (Join-Path $receipts 'Verify-CurrentKit.ps1')
dotnet vstest (Join-Path $receipts 'packaged replay fixture/Constellate.App.Tests.dll') /TestCaseFilter:FullyQualifiedName~ReplayTransport
pwsh -NoProfile -File (Join-Path $receipts 'Verify-H10Recipe.ps1')
.\Open-Constellate-Review.cmd -VerifyOnly
```

The manifest SHA-256 is `F94ABCABAC2CB80F22B0B9D19299FE04EF305D2EA209DA021CE6EB98AF6C601B`.
Both independent reviews accepted the scope as a Windows engineering
option. The recipe verified its 689 files and the separate D9 launcher
verified all 121 viewer files and 140 original events. The earlier
`cf194d7` still carries the matching Windows and Linux qualification.
The D9 participant review, freeze selection, fresh human-approved H10
recording, Windows confinement and final release verification remain open.
[Freeze recipe](../acceptance/freeze-rehearsal.md#2-record-the-fresh-live-run-after-d9-and-freeze)

### Matching scoped Linux checks

The exact `c6e32db` source in the pinned Ubuntu x64 runner passed 54
affected App cases. These were the 53 Windows replay and layout cases
and the fresh Workspace entry case. The original TRX counters and
individual cases verified. The offline Linux run used a clean tmpfs
checkout and copied package caches.

The official tooling checks passed, along with both relocated keyless
replays and the Relate and Copilot notices. The Linux 668-file kit
matched Windows on 441 canonical source inputs, 47 shared packages and
the Relate proof. Four Windows input files had only line-ending
differences. A fresh offline Ubuntu container without a .NET SDK ran
both shipped commands from the archive. It reproduced the same proof
with all 669 archive files unchanged.

```powershell
$transfer = 'D:/Constellate/runs/Constellate-Linux-c6e32db-20261204/transfer'
pwsh -NoProfile -File (Join-Path $transfer 'Start-MatchingLinux.ps1')
pwsh -NoProfile -File (Join-Path $transfer 'Finish-MatchingLinux.ps1')
```

The start, container, comparison and SDK-free runtime exited 0. Both
independent reviews accepted this scoped repeat. The full Linux suite
receipt remains on `cf194d7`. Native macOS, full Windows confinement,
the human participant review and the fresh frozen capture remain open.

## 4 December Windows build with the fresh workspace entry

The official full Windows builder packaged clean `80f6b13` in an
isolated verification checkout on D:. The working checkout is on C:.
Compared with `cf194d7`, the 439 build inputs include 432 byte-identical
inputs, four verified line-ending differences and the three App files
for the fresh Workspace entry. All 689 payload files and 50 package
bindings verified. The 113 Copilot files and notices, 334 runtime files
and notices, and seven public story inputs matched the retained checks.

Both keyless replays reached 24 passing rows and closed their Relate
children. The authored route applied 21 events and the recorded route
applied 22. All five Relate and 18 Copilot notice checks passed. The
read-only snapshot query reproduced the direct proof with SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The missing-key guard refused startup. Two headless opens kept the same
workspace identity, closed successfully and made zero model calls.

```powershell
$receipts = 'D:/Constellate/runs/Constellate-Desktop-80f6b13-20261204/Source/.relate/current-desktop-kit-20261204'
pwsh -NoProfile -File (Join-Path $receipts 'Build-CurrentDesktopKit.ps1')
python (Join-Path $receipts 'Verify-CurrentPackage.py')
pwsh -NoProfile -File (Join-Path $receipts 'Verify-CurrentKit.ps1')
```

The commands exited 0. The manifest is pinned by SHA-256
`D44A81920D5300FA31307EA42CEDE354D6DC3FAD5747E6D738FD8FFA454D8154`.
The focused fresh-workspace regression also passed with ten verified
product assemblies from this kit, using a source-built Avalonia test
runner, real Relate and controlled Claude. The test took 35 seconds and
kept the zero-event state through unconfirmed inspection. An initial
run of the broader desktop-workspace class timed out after three
minutes. The focused TRX SHA-256 is
`17779E80EC9EDDD638E9D1292EEDC48961EAE58BD3ACFD455518BC0AE5EB4949`.

```powershell
$root = 'D:/Constellate/runs/Constellate-Desktop-80f6b13-20261204'
$receipts = Join-Path $root 'Source/.relate/current-desktop-kit-20261204'
$env:CONSTELLATE_RELATE_BINARY = Join-Path $receipts 'Windows full kit/relate/relate-windows-amd64.exe'
$fixture = Join-Path $root 'Disposable packaged workspace fixture/Constellate.App.Tests.dll'
dotnet vstest $fixture `
  /TestCaseFilter:FullyQualifiedName~FreshOwnedWorkspaceLeadsWithSessionStartAndKeepsTheCheckpointDemo `
  '/Logger:trx;LogFileName=packaged-fresh-workspace.trx' '/Logger:console;Verbosity=normal' "/ResultsDirectory:$receipts"
```

This is an engineering build. The D9 participant run, final freeze
selection, the fresh H10 recording, full Windows confinement and
redistribution remain open. Native macOS verification is parked.

## 4 December Linux qualification on the full Windows kit source

The Linux x64 qualification ran clean `cf194d7`, the exact source of
the [full Windows recording option](#full-windows-option-with-published-agenteval).
An unprivileged user ran the official command as the first build in an
offline Ubuntu 24.04.5 container on the host's native x64 architecture.
The source checkout started without build outputs. The test used
copies of the retained NuGet and CLI caches.

All **3,891 tests** passed in 11 suites with zero failures or unexecuted
cases. The same run passed 18 qualification checks, 140 helper checks
and 21 artifact refusal checks. The relocated 668-file full kit passed
both keyless replays and all five Relate and 18 Copilot CLI notice
checks. Each replay returned 24 passing rows and closed its Relate child.

The Linux kit manifest SHA-256 is
`FEA5707C5007D622B76192856C5EAABD9A3662CDF3673DFD845C7332E6DC6258`.
The 244,817,761-byte archive SHA-256 is
`E9C738E83C68A6345F2A90FA835DFFA92D2830949331A2615C76F73ACF1DDBA9`.
The Windows and Linux manifests cover the same 439 build inputs. Of
those, 435 match byte for byte. The other four match the committed bytes
after normalizing the verified Windows line endings. All 47 shared
ordinary package archives match the reviewed NuGet content hashes,
including published AgentEval. The Linux audit verified all 332 pinned
runtime and notice files and all seven public replay inputs. Both kits
returned the same direct Relate proof with SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.

A separate SDK-free Ubuntu container extracted the archive and ran
both shell commands shipped in `RUN.md` with networking disabled.
The recorded and authored routes returned 22 and 21 events and
24 passing rows each. Both Relate children exited. The direct query
on the new snapshot matched Windows byte for byte. The snapshot and
all 669 archive files kept their hashes.

```powershell
pwsh -NoProfile -File .relate/linux-matching-full-kit-20261204/Start-MatchingLinux.ps1
pwsh -NoProfile -File .relate/linux-matching-full-kit-20261204/Finish-MatchingLinux.ps1
pwsh -NoProfile -File .relate/linux-matching-full-kit-20261204/Verify-MacTransfer.ps1
```

The qualification, platform comparison and SDK-free runtime checks
exited 0. The recorded scripts and comparison receipts are under
`.relate/linux-matching-full-kit-20261204`. The qualification, TRX files
and archive are in `D:/Constellate/runs/Constellate-Linux-CF194D7-20261204/receipts`.
The manifest retains `ReleaseReady=false`. Full Windows confinement,
D9, H10, fresh-person replay and redistribution remain open.

The updated [Mac handoff](../reviews/2026-12-03-relate-binary-host-requirements.md#native-source-handoff-rehearsal)
also uses this exact commit. Its offline extraction verified all 1,244
tracked files. The actual native Mac run remains open.

## 4 December current cold native Linux qualification

The earlier clean `42c3cbb` ran the official solution qualification as its first
build. The native Linux x64 runner used Ubuntu 24.04.5, .NET SDK
10.0.403, an unprivileged user and tmpfs for the fresh checkout. The
source archive and retained dependency cache were mounted read-only.
The run used copies of the NuGet and CLI caches with networking disabled.

| Check | Observed result |
| --- | --- |
| `Invoke-ReplayKitQualification.ps1 -RunSolutionTests` | All 3,889 tests passed in 11 suites with no failures or unexecuted cases. All 18 qualification checks, 140 helper checks and 21 artifact refusal checks passed. |
| Relocated full kit | All 668 payload files were verified. Both replay paths reached 24 passing rows and closed their Relate children. All five Relate and 18 Copilot CLI notice checks passed. |
| SDK-free archive extraction | Offline Ubuntu with no .NET SDK ran both shell blocks shipped in `RUN.md` from a fresh extraction. The two replays reached 24 passing rows and closed their Relate children. All 669 archive files retained their hashes. A freshly cloned snapshot produced the same direct proof. |
| Current Windows–Linux comparison | The package revisions differ only in six documentation files. Of 439 package inputs, 435 match byte for byte. The other four match the committed bytes after Windows line endings are normalized. All seven public replay inputs match exactly. |
| Direct Relate proof | The recorded snapshot query returned the same JSONL bytes as the current Windows judge archive. The snapshot kept its hash. |

The Linux manifest SHA-256 is
`85FE74342C0F0F46980CCEC008744CED3E3DB45015707753B6519C2B3659D693`.
The 244,811,177-byte engineering archive SHA-256 is
`6EC27CC68057CFF781B3C2102AF9B1BD8DC85FAD11DC50EECD8082F2F2E49E67`.
The cross-platform proof SHA-256 is
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The Mac handoff for this earlier snapshot restored the same source
archive and all 1,244 tracked files.
[Mac runner handoff](../reviews/2026-12-03-relate-binary-host-requirements.md#native-source-handoff-rehearsal)

The first SDK-free invocation also checked a separate restricted
snapshot and stopped before extraction. The successful retry bound only
the archive, its checksum and the Windows proof row. It created its own
snapshot and preserved its bytes during the read-only query. Both
attempts are retained.

The private archive, commands and qualification receipts are under
`.relate/release-cold-build-42c3cbb-20261204`. Both independent
reviews accepted the Linux qualification and archive evidence. The manifest keeps
`ReleaseReady=false`. Full Windows qualification, native macOS, D9,
H10, fresh-person replay and redistribution remain open.

## 4 December Windows package pair

The official replay-kit builder produced two private Windows x64 kits
from clean `ddd4231`. Both recorded the same 439 source inputs. Of those,
435 matched the committed archive byte for byte. The four other files
matched after Windows line endings were normalized.

| Check | Observed result |
| --- | --- |
| Full kit | 689 payload files. Both keyless replays reached 24 passing rows and closed Relate. All five Relate and 18 Copilot CLI notice checks passed. |
| Replay-only kit | 576 payload files. Both keyless replays and all five Relate notice checks passed. The 113 omitted paths matched the earlier reviewed profile and the older full kit's bytes. The two new kits had 574 byte-identical shared files, including the App executable, its managed assembly and the seven public replay inputs. The other two shared paths were `RUN.md` and `dependency-notices.json`. |
| Fresh replay-only ZIP extraction | The 577-entry archive matched the manifest pin and all payload hashes. Windows PowerShell 5.1 ran both commands shipped in `RUN.md` from an extraction path with spaces. The recorded and authored replays returned 24 passing rows and left no Relate child. The separate read-only query on the recorded `.rl` returned the earlier proof row, and the snapshot kept its hash. |
| Full kit startup | The missing-key guard exited 1 before writing workspace identity. With a local placeholder, headless startup and reopen kept the workspace identity unchanged. Zero Claude sessions or model calls started. |

| Input | SHA-256 |
| --- | --- |
| Full `kit.manifest.json` | `961FFB5A4FDADD8102CD30641F26F21BA7E9629603CDA368C54E237545DF7632` |
| Replay-only `kit.manifest.json` | `C0B67CB74B2D21B68EA238D64910A767B832C2BCD2AD6024B7C63D0E33968087` |
| `constellate-replay-only-win-x64.zip` (132,062,090 bytes) | `3F34736FBE6213BDB08E74EC13C13C755752FEF3E7135BE6376451AA60AF25FB` |
| Recorded Relate proof row | `4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE` |

The private kits, archive and receipts are under
`.relate/windows-kits-ddd4231-20261204`. The verified extraction and
scratch replay stores used a separate D: directory. Both independent
reviews accepted the package and startup evidence. The
[H10 launch recipe](../acceptance/freeze-rehearsal.md#2-record-the-fresh-live-run-after-d9-and-freeze)
includes the full kit's pins for selection after D9 and freeze review.
Both manifests retain `ReleaseReady=false`. The three AgentMemory
notice rows, whole-kit redistribution review, full Windows and native
macOS qualification, the frozen live run and fresh-person replay
remain open.

### Package archive provenance and the published AgentEval rebuild

The two `ddd4231` Windows profiles contain a retained local build of
`AgentEval/1.0.0-rc.2`. All 15 selected assemblies and
`THIRD-PARTY-NOTICES.md` match the local archive at repository commit
`652d9b361a6632fcce121c15359b9f31e6a4b60e`. The `42c3cbb` Linux
archive matches the NuGet.org package at commit
`6442da18659a666aa859472594bb917e4258d74b`. The package ID, version and
MIT declaration are the same. The assemblies, third-party notice and
NuGet content hashes differ. The cold-cache Windows source replay and
the engineering kit results each keep their own evidence. Keep the old
Windows packages private for their recorded rehearsals.

The Windows full inventory matched 689 files. The Windows replay ZIP
matched 576 payload files, and the Linux archive matched 668. For each
Windows kit, 82 runtime entries, 11 native entries and 19 loose
AgentMemory migrations matched the selected package members. Linux
matched 82 runtime entries, four native entries and the same 19
migrations. The SDK 10.0.403 NuGet reader calculated the content hashes
of 52 public package archives and the retained local AgentEval archive.
The audit matched each package's NuGet content hash to the published
`Constellate.App.deps.json` and each selected asset to the archive bytes.

The Windows profiles each verified 30 package notice links directly
against archive bytes. Linux verified 29. Each also has 49 references
to component notices present in its manifest. Those references keep
their existing source-specific review. The three AgentMemory notice
rows still need the publisher license decision and all kits retain
`ReleaseReady=false`.

The replacement Windows replay-only kit was built from clean `03475e3`
with an isolated offline restore using retained NuGet.org archives. Its
AgentEval archive SHA-256 input was
`336333649B49658625F0B9088443039154DC5250706D962A0E5419EB8FD15D93`.
The 576-file manifest SHA-256 is
`376C54CC46DAEEF43ACC8F1B43191B0879E87BB9EB295EF47F55A09B4F781CBD`.
The 577-entry ZIP SHA-256 is
`30B093B9DA5CB55FDC753AB47C907B45C87CE0A6CB17A52723B830D886A5DB50`.
The audit matched all 15 replacement assemblies and the notice to
the published archive. All seven public story inputs kept their hashes.
Both commands shipped with the new ZIP passed from a fresh extraction
in Windows PowerShell 5.1. The recorded and authored routes replayed
22 and 21 events, reached 24 passing rows, and closed the Relate
children. The read-only query on the new snapshot returned the same
proof row, with SHA-256
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The query preserved the snapshot bytes. The official replay verifier
also passed both routes, and all five Relate notice checks passed.
No models ran.

```powershell
python .relate/kit-package-audit-20261204/Verify-KitPackages.py
pwsh -NoProfile -File .relate/kit-package-audit-20261204/Verify-PackageContentHashes.ps1
pwsh -NoProfile -File .relate/kit-package-audit-20261204/Build-PublishedPackages.ps1
pwsh -NoProfile -File .relate/kit-package-audit-20261204/Verify-PublishedWindowsJudge.ps1
python .relate/kit-package-audit-20261204/Verify-KitPackages.py --candidate
```

The initial isolated restore reported `NU1101` for the Windows Desktop
runtime pack. The retry used the retained NuGet.org runtime archive in
the isolated source and published successfully. The prior verifier
attempt also exposed the AgentEval hash difference and the doubled slash
in the QuestPDF notice archive paths. Both reviewers confirmed the
historical split and the bounded verification scope. The historical
and replacement inventories have separate private receipts under
`.relate/kit-package-audit-20261204`. The replacement is for public kit
review and retains the redistribution, full Windows, native Mac and
fresh-person gates.

### Full Windows option with published AgentEval

Clean `cf194d7` built the full Windows kit using the same isolated
81-archive source as the published-package judge ZIP. The source
changes between `03475e3` and `cf194d7` are documentation only.
All 689 kit files verified. The 50 ordinary NuGet packages matched the
judge ZIP's bindings, including all 15 published AgentEval assemblies
and its third-party notice. The kit kept the exact 113 Copilot payload
and notice files from the retained full profile, the 334 pinned
.NET and ASP.NET Core runtime and notice files, and the seven public
story files.

The manifest SHA-256 is
`EBA49091896769E537221ADD24901261A00A00CE075C6C779DCC3C90CD224D12`.
The D: relocation with spaces passed both official keyless replays.
The recorded and authored routes applied 22 and 21 events respectively,
reached 24 passing rows, and closed the Relate children. All five Relate
and 18 Copilot CLI notice checks passed. The direct read-only query on
the new snapshot returned the pinned
`4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`
proof row without changing the snapshot.

The same apphost opened the staged historical j11 recording in a fresh
D: replay root. It matched all 22 original receipts, reached 24 passing
rows and closed the Relate child. The read-only query returned the
earlier proof, and the staged recording kept its exact bytes.

The original C: kit also passed the missing-key guard before creating a
workspace identity. The model-free headless first open and reopen used
real Relate with the pinned Claude executable configured. Both opened
and disposed successfully, kept the same workspace identity, and
recorded zero Claude starts and role results.

```powershell
pwsh -NoProfile -File .relate/full-published-kit-20261204/Build-FullPublishedKit.ps1
python .relate/full-published-kit-20261204/Verify-FullPackage.py
pwsh -NoProfile -File .relate/full-published-kit-20261204/Verify-FullKit.ps1
pwsh -NoProfile -File .relate/full-published-kit-20261204/Verify-HistoricalReplay.ps1
pwsh -NoProfile -File .relate/full-published-kit-20261204/Verify-H10Recipe.ps1
```

All five commands exited 0. The build, package, replay, notice, proof,
startup and recipe receipts are in `.relate/full-published-kit-20261204`.

The [H10 recipe](../acceptance/freeze-rehearsal.md#2-record-the-fresh-live-run-after-d9-and-freeze)
includes this full profile for freeze selection after D9. The pinned
participant viewer remains the input for D9. Native macOS, full Windows
qualification, fresh-person replay and redistribution remain open.

### Full H10 package preflight

The H10 launch recipe now verifies the entire inventory against the
pinned manifest before checking a key, creating a workspace or opening
the App. In read-only mode all four listed full Windows kits verified
689 files each and kept the live run roots unchanged. Empty and unknown
source selections were refused in the earlier preflight.

In a disposable D: copy of `ddd4231`, the old five-pin check passed
after one byte was added to `Constellate.Mind.Host.dll`. The full
inventory refused the modified assembly and, in a separate check, an
extra file. The original C: kit verified again and the live run roots
stayed unchanged. The private test and receipt are under
`.relate/h10-launch-inventory-20261204`. The test made zero model calls.

The `ddd4231` and `cf194d7` full apphosts replayed the staged historical
j11 recording and reproduced its direct proof. The human D9
observation and fresh frozen recording remain open.
[Historical replay evidence](../reviews/2026-12-04-recording-curation-rehearsal.md#replay-with-the-current-windows-full-kit)

The [freeze guide](../acceptance/freeze-rehearsal.md#2-record-the-fresh-live-run-after-d9-and-freeze)
now uses the existing Windows launcher. `Start-Constellate-Live.cmd
-FrozenSource 49ed5c3 -VerifyOnly` returned the exact source, manifest hash
and 689 files without opening the app. All seven listed revisions passed
the shared preflight. The launcher refused unknown revisions, a blank
reopen path and a workspace under another revision's run directory.

`pwsh -NoProfile -File 'D:/Verify-Constellate-FrozenLaunch-20261204.ps1'`
exercised startup and reopen through the selected packaged App in its
headless verification mode. Inherited Git settings did not redirect
initialization. Both opens retained the workspace identity and closed
successfully with zero model starts. The targeted helper check also
passed. Disposable receipts are under
`D:/Constellate/runs/Constellate-FrozenLaunch-Probe-360ba05744d34b6fac1a9600fe2c10fc`.
Both independent reviews accepted the launch and staging changes. Native
desktop interaction, freeze selection and the H10 recording remain open.

## 4 December Windows verification from clean source

The Windows checkout stayed clean at `eb32ecb`. Its build and test
receipts stayed on C:. A fresh D: scratch directory held generated
artifacts, disposable fixture roots and the two closed replay stores.
The .NET 10.0.403 restore used the local NuGet cache with an empty source.
The build then downloaded the project-pinned Copilot CLI 1.0.109 and
completed with zero warnings and errors.

| Check | Observed result |
| --- | --- |
| `Run-AffectedWindows.ps1` | The run executed all 64 selected cases. The new preview test and revised docking test passed. The run finished with 63 passes and one `StoreOpen / Cancelled` failure before the hand-over recording test reached its action. Both variants of that case passed when repeated alone against the same build. |
| `Verify-CurrentReplay.ps1` | The current source-built Windows apphost closed both isolated replays. The 22-event recording and 21-event authored preview each reached 24 passing rows. All 22 original receipt identities and metadata matched, as did the recording declaration and both passing provenance chains. |
| Direct Relate query | The recorded replay snapshot returned the same JSON row as the earlier judge rehearsal. The failed check contained 23 rows with row 17 missing. The passing check contained 24 rows. The authored preview returned zero rows for the same query. Both snapshots retained their own hashes across the read-only query. |
| `Invoke-ReplayKitQualification.ps1 -RunSolutionTests` | The official command exited 1 at `windows-symbolic-links` before launching solution tests. Separate invocations of its file and directory probes returned `0x80070522` on both C: and D:. This Windows account still needs the required link capability. |

The two native replay routes used no model. The App SHA-256 is
`D46703314FE88F63EA4653B24D5378B17559CFC53BED3EFF714F1797C7558257`.
The Windows affected TRX and the isolated repeat SHA-256 values are
`A7BA909337FA0CD9DB9687D153A1B8D24A1F3DE8987CB72A985B943F73155123`
and `609C793E06C335CACB2580AD48D6995ECF95F47D16CB0350F886C2D0ACD92688`.
Both independent reviewers accepted the replay and capability evidence.
The private commands and receipts are in
`.relate/windows-affected-eb32ecb-20261204`. This is current source
evidence. B7, native macOS, D9 scoring, H10 and the final kit remain open.

### Native Linux repeat of the affected cases

After both Windows processes exited, `Run-AffectedLinux.ps1` transferred
the same `eb32ecb` Git archive by SHA-256 and checked its embedded commit.
The native Linux x64 run used tmpfs, .NET SDK 10.0.403 and pinned Relate
as an unprivileged user. Networking was disabled. The source archive and
NuGet cache were mounted read-only, and the Copilot CLI download was
disabled. All **64** cases passed, including the exact Windows case that
had stopped during store initialization. The Windows and Linux TRX
files have the same 64 distinct test names.

The archive SHA-256 is
`227ec1acdfe8caa690533c3ca765bf96967f589f111b600486a42afb0ed51de`.
The Linux TRX SHA-256 is
`6DF8EECC71FAA1866119A1876761B230D172665BAFE83C348D5B75A78062FBB7`.
The container exited 0 without running out of memory. This repeat covers
the affected App cases. The earlier full native Linux solution and kit
receipts are below.

## 4 December current Windows engineering candidate

Clean `cbcf591` built a full Windows x64 kit with 689 payload files. It
contains the updated Bitdeer account labels and hides the unsupported
refresh. Both PowerShell verifier routes ran the packaged apphost and
rechecked the complete kit inventory after each replay.

| Check | Observed result |
| --- | --- |
| `Build-ReplayKit.ps1 -RuntimeIdentifier win-x64` | Exit 0 on clean source with manifest SHA-256 `2DEB2C54D21F1C87CF4914F6D11D4EAFE41E0595660742ED855DE400F4AB98B0`. |
| `Test-ReplayKit.ps1` and the two notice verifiers | The 21 authored and 22 recorded events each reached 24 passing rows and closed their Relate children. Five Relate and 18 Copilot CLI notice checks passed. The first CLI notice invocation supplied an unsupported argument. The corrected invocation and original failure are retained. |
| Direct query from the closed recorded replay | The read-only `.rl` query returned the earlier proof byte for byte, with row 17 absent in the 23-row check and present in the 24-row fix. Both the cloned snapshot and kit kept their hashes. |
| `Verify-CurrentSavedHistory.ps1` | A separate 121-file copy with ten pinned product modules reproduced all 140 genuine events, one waiting proposal at event 95 and the passing state at event 140. It reported disconnected replay and unavailable composer. The original `850b624` viewer and original recording kept their hashes. |
| `Verify-WindowsStartup.ps1` | Missing key exited 1 before creating the workspace identity. With a local placeholder the same apphost opened and reopened one workspace headlessly, preserved its identity and closed normally. Zero Claude starts, role results or model calls were recorded. |
| `Verify-PackagedAllowance.ps1` | Ten focused Allowance and Presence cases passed against ten packaged product assemblies and the matching App symbol file. All 14 staged input pins remained stable. |

### Current Windows launch pins

The kit is under `.relate/freeze-engineering-cbcf591-20261204/Windows engineering kit`.
Use this pin set together if the freeze review selects `cbcf591` for the
[H10 launch](../acceptance/freeze-rehearsal.md#2-record-the-fresh-live-run-after-d9-and-freeze).

| Input | SHA-256 |
| --- | --- |
| `kit.manifest.json` | `2DEB2C54D21F1C87CF4914F6D11D4EAFE41E0595660742ED855DE400F4AB98B0` |
| `app/Constellate.App.exe` | `BFCD178271A6C919B369566E07D9FA239572A02DD625C63BE868719E9F8F0B53` |
| `app/Constellate.App.dll` | `A0BD5069D742007B7E05E9EFC7DC42C0F0CAA4734C3FEABB31DB576F578487A5` |
| `relate/relate-windows-amd64.exe` | `08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A` |
| Managed Claude Code 2.1.334 | `2D475C75332DFEB351A5B3596AFDEF2D9C9A221364B8C975C52BF350A3F62886` |

Both independent reviews accepted the scoped evidence. The original
participant launcher uses `850b624`. The earlier 688-case packaged
Windows App suite belongs to `ac7fa6c`. D9 participant scoring, freeze
selection, H10 human approval, full platform qualification and release
remain open.

### Same-source Windows replay-only ZIP

The clean `cbcf591` Windows replay-only build produced 576 payload files.
Its 577-entry ZIP, including the manifest, is 132,060,582 bytes.

| Pin | SHA-256 |
| --- | --- |
| `constellate-replay-only-win-x64.zip` | `310E407438F0D73DCDC97F8C04F4D966A92F70ECBD3A17A3485605FDEE7DF85A` |
| `kit.manifest.json` | `BC01A715213FCA8F95470C915AF9B7D65DE6C777A2EAE1690E405C266E037FC7` |
| Direct recorded proof row | `4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE` |

| Command | Observed result |
| --- | --- |
| `Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -ReplayOnly -OutputDirectory ./.relate/replay-kit` | Exit 0 in a clean `cbcf591` checkout extracted from the Linux handoff archive. All 439 recorded build inputs match the Git blobs. |
| `Compare-Payload.ps1` | The same-commit full kit has 689 payload files. The 113 omitted paths match the earlier reviewed archives by path, size and hash. They are the 103 downloaded Copilot CLI payload files and ten CLI or search-helper notice paths. The replay kit keeps the managed SDK and seven public replay inputs. |
| `Test-ReplayKit.ps1` and `Test-ReplayKitRelateNotice.ps1` with the replay-kit manifest pin | Both replays passed. All five Relate notice checks passed. |
| `Pack-Windows.ps1` and `Verify-Extracted.ps1` | The ZIP extracted into a path with spaces and matched every manifest file. Both shipped `RUN.md` replays ran in Windows PowerShell 5.1. The store recording applied 22 events and the authored preview applied 21. Both returned 24 passing rows and closed their Relate children. The direct query on the recorded `.rl` matched the full kit's proof byte for byte. The snapshot, ZIP and extracted files kept their hashes. |

The kits have 551 byte-identical paths in common and 25 common paths
with differing bytes. The latter include rebuilt assemblies and symbols,
`RUN.md`, the dependency inventory and Constellate's license line endings.
Four full-kit build input hashes differ from the Git blobs only by Windows
line endings, including one CRLF in `ClaudeUsageReader.cs`. The two App
assemblies retain separate payload hashes.

The remaining notice rows without a preserved file are the three
AgentMemory 2.3.1 packages. Its reviewed license input and 19 loose
migrations remain in the [AgentMemory preflight](#agentmemory-notice-preflight).
QuestPDF is present through `Constellate.Checks` → AgentEval 1.0.0-rc.2.
The replay-only profile limits the CLI exposure. It still needs whole-kit
redistribution review for the payload it ships.

Both independent reviewers accepted the engineering scope. The private
archive and receipts are under `.relate/rc-replay-cbcf591-20261204`.
`ReleaseReady` is false. Native macOS, full Windows confinement, frozen
artifacts, fresh-person acceptance and publication remain open.

## 4 December current native Linux engineering candidate

The same clean `cbcf591` passed all **3,882 tests** across 11 suites on
Ubuntu 24.04.5 x64 as an unprivileged user. The native Linux workspace
used tmpfs, .NET SDK 10.0.403, the pinned Relate binary, and copies of
the previously qualified NuGet and CLI caches. Networking stayed disabled.
The offline run used its cached packages without refreshing NuGet advisories.

The first cold parallel build exited 1 during `GenerateDepsFile` while
`Constellate.Contracts.deps.json` was in use. It reached no solution tests.
A fresh workspace at the same commit passed `dotnet build Constellate.slnx
-c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false` after
restore. The unchanged qualification command then passed its build,
test and packaging stages. The original cold-build failure is retained.

| Check | Observed result |
| --- | --- |
| `pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests` | 3,882 passed across 11 TRX suites, with zero failed or unexecuted. All 18 qualification, 140 helper and 21 artifact refusal checks passed. |
| Full Linux x64 kit | 668 payload files. Manifest SHA-256 `50F830B95BF10C62A1A435096D2B2197889916813CA7BBCE4BEDDED9716E6996`. The relocated apphost passed both replays, and five Relate plus 18 Copilot notice checks passed. |
| `verify-runtime-guide.sh` on SDK-free Ubuntu with networking disabled | Both exact shell blocks from the extracted `RUN.md` passed with 22 recorded or 21 authored events and 24 passing rows. The separate read-only `.rl` query reproduced the current Windows row byte for byte. The snapshot and all 669 archive file hashes stayed exact. |

The local Linux archive SHA-256 is
`97DAF7C2F2C70BA904548A37CFC6D142F86A88EF14A3C45CDFE7A3C24B5EA716`.
Both independent reviewers accepted this engineering qualification. The
earlier ext-filesystem qualification used `ac7fa6c`. Native macOS,
Windows confinement, D9 participant review, the frozen live recording and
redistribution review remain open. The source transfer, TRX files,
archive and receipts are under
`.relate/freeze-engineering-cbcf591-20261204/linux-current`.

## 4 December cold qualification from clean source

`e4253bb` limits the full qualification build to one MSBuild node.
A fresh offline Ubuntu 24.04.5 x64 workspace ran the revised
`Invoke-ReplayKitQualification.ps1 -RunSolutionTests` as its first
solution build. It used the pinned SDK and Relate, native Linux tmpfs,
and copies of the retained NuGet and Copilot dependency caches. The
earlier `cbcf591` cold parallel sharing failure is preserved above.

The revised command exited 0 with **3,882 tests passed across 11 suites**,
zero failed or unexecuted. It also passed 18 qualification checks, 140
helper checks and 21 artifact refusal checks. The 668-file Linux kit's
manifest SHA-256 is
`4BECA717E01165AA01DE020CBC646151089F96E33A1709DF169DB4FE4B1FB094`.
Both relocated keyless replays reached 24 rows. Five Relate and 18
Copilot CLI notice checks passed. The closed recorded replay's read-only
snapshot query matched the same Windows proof and preserved the snapshot
bytes.

Both independent reviews accepted the cold Linux engineering result.
The product, test and demo inputs match `cbcf591`.
The earlier SDK-free archive and Windows receipts belong to that source.
The local Windows qualification component check on the revised tool
stopped at the native symbolic-link prerequisite. The Linux receipts,
failed Windows check and portable source transfer are under
`.relate/release-cold-build-20261204`.

On 4 December, the repository runner API reported zero registered
self-hosted runners. The latest hosted CI run was 29 November. The Windows
and macOS job records both contain zero steps and a billing or spending
limit annotation. This check made no configuration changes and queued no
jobs. The qualification scripts still match the source of the local
Windows symbolic-link refusal. The runner receipt is in
`.relate/rc-replay-cbcf591-20261204/runner-availability.json`.

## 3 December Relate loader requirements and clean Linux rehearsal

Static inspection of all five exact Relate binaries corroborates the
source notice inventory and identifies the direct system imports. Native
checks verified the Linux x64 glibc floor and the Windows Visual C++
runtime load. An SDK-free Ubuntu 24.04 image needed `libicu74` to run
the App. Both keyless routes then passed from a fresh copy of the
`c434a89` engineering kit. Freeze, final artifacts, native macOS and the
clean-machine or fresh-person release acceptance remain open.
[Host requirement evidence](../reviews/2026-12-03-relate-binary-host-requirements.md)

## 3 December corrected candidate

Clean `c434a89` passed Linux x64 engineering qualification with all 3,876
tests across 11 suites, both relocated keyless replays, 13 qualification
checks, 115 helper checks and 21 artifact refusals. The matching Windows
kit passed all 682 App tests, both replays, direct Relate proof and the
original j11 readback at both sizes. The participant viewer is pinned to
this package. The Windows confinement prerequisite still lacks a
link-creation privilege.
[Candidate and participant evidence](../reviews/2026-12-03-corrected-freeze-candidate.md)

## 3 December current source preflight

Clean `d97c32e` produced a 669-file Windows x64 kit with bounded keyless
startup and reopen, two relocated replays, 23 notice and 21 artifact checks,
and the direct Relate proof. Its exact product assemblies reopened the
original 140-event j11 history headlessly. Windows symlink permission and
native macOS remain open. The original Linux solution passed 3,873 of 3,876
cases. Two App checks and one Store comparison needed test-only corrections.
All 10 affected App and two Store cases then passed on Windows and Linux.
The full corrected qualification is open.
[Preflight and test receipts](../reviews/2026-12-03-current-freeze-preflight.md)

## 3 December same-source Windows rehearsal

Clean `1b7c4e7` built a 669-file Windows x64 kit. The relocated manifest
SHA-256 is `2C7DAB3672CA051EB78B5D690E72198CD4B93C0322FA4B2E21F0738201263451`.
The packaged App SHA-256 is
`B964734FA08B1F2F5B17D9B703FCB1E9B8FBAE96499942FFD4A38D4E7E6F0B96`.
Both keyless runs passed from the relocated copy with 24 recovered rows,
exact approval words, and the original Relate children gone. All 18 Copilot
notice checks, five Relate notice checks and 21 artifact refusals passed.

The packaged App opened and reopened the same disposable Git workspace
without starting Claude. A direct read-only query on a fresh clone of the
closed recorded replay returned the expected single proof row. The original
five store files and the clone kept their hashes. The row identified the
earlier 23 rows, passing 24, exact human sentence and separate Control.
The snapshot SHA-256 is
`EF4032DBD5F7EAE797955F36815665D7608B94CB4BB4D50D8F1E25F9CE559E97`.

The [packaged workbench checks](../reviews/2026-12-03-workbench-header-and-relationship-labels.md#same-source-windows-workbench-rehearsal)
passed at both sizes. Private receipts are under
`.relate/portable-fixtures-20261203/recorder-followup/windows-kit`.
Both reviewers accepted the package and native evidence within scope. A
separate `1b7c4e7` viewer verified the original 140-event export headlessly.
The 121 viewer files and original recording kept their hashes. Its receipt
SHA-256 is `F98B36FE9035B511AD2F67CADA8FA65CB1EA6549D032CAC64DE2C36B13E4E97C`.
The participant guide points to the established `48220c1` viewer. Fresh human and live
acceptance, full Windows confinement, and macOS qualification remain open.
No model ran.

## 3 December native Linux qualification

The initial exact run passed 3,468 of 3,812 cases. The corrected
owner-only Unix launch files, fixture changes, reaping init and private raw
output resolved the successive Linux failures. Clean `1b7c4e7` passed all
3,813 tests and the complete native qualification. The relocated kit returned
both keyless results and passed 21 artifact refusals. The declared notice
checks passed against the same manifest.
[Native Linux receipts](../reviews/2026-12-03-linux-qualification-prerequisites.md)

## 3 December packaged Windows docking candidate

The clean `c5f97da` Windows x64 kit passed both keyless replays, 23 notice
checks, two bounded headless workspace opens, and the direct Relate proof.
All 29 selected App cases and 118 input hashes matched their expected
scope. The packaged viewer verified the genuine 140-event j11 input.
Controlled native read-only probes sampled the new docking on isolated
desktops at 1440×900 and 1100×760. The human walkthrough, fresh frozen
workflow, full Windows confinement and other native platform requirements
remain open.
[Docking package evidence](../reviews/2026-12-03-view-docking-and-walkthrough.md#relocated-windows-kit-and-saved-history)

## 3 December packaged Windows Memory candidate

Clean `cb9845c` produced a 669-file Windows kit. On that package the
native Memory row and both retention actions had a usable keyboard
focus path. Its 41 affected cases, both keyless replays, 23 notice and 21
artifact checks, two bounded no-model workspace opens and the direct one-row Relate proof
passed. The 659-case full App suite belongs to the preceding `6648b4f`
build. Human, frozen live and platform evidence remain open.
[Current Windows candidate](../reviews/2026-12-03-d9-specification-disposition.md#keyboard-continuity-on-the-current-package)
[Artifact evidence](../reviews/2026-12-03-windows-kit-artifact-refusals.md#refresh-on-the-memory-keyboard-candidate)

## 3 December packaged Windows keyboard candidate

Clean `6648b4f` produced a 669-file Windows kit. Both keyless replays,
23 notice checks, two bounded no-model workspace opens and the direct
one-row Relate proof passed. The same published App passed 30 Presence,
keyboard and motion cases, then all 659 cases in one unfiltered App
invocation with 118 stable input pins. The packaged `543c614` hand-over increment
passed its separate 32-case scope and native sheet focus at 1100×760.
The exact `6648b4f` viewer passed the Presence repair at 1440×900.
The current human repeat, frozen H10 run and platform gates remain open.
[Current Windows candidate](../reviews/2026-12-03-d9-interaction-rating.md#presence-allowance-card-focus)
[Full App suite](../reviews/2026-12-03-windows-app-source-suite.md#full-suite-on-the-packaged-windows-keyboard-candidate)

## 3 December packaged Windows startup candidate

Clean `353042d` produced the current 669-file rehearsal kit. All 67
selected App cases passed against its packaged product assemblies. Both
relocated keyless replays, 23 notice checks, bounded startup and reopen,
and the direct Relate proof passed. Its read-only companion verified the
original 140-event j11 recording. The initial native authored replay
handoff covers the opening path at the scope of that source build.
The exact native read-only viewer kept the sentence and event 140 at
1100×760 and 1440×900. The unfiltered App suite passed 656 of 658.
The 15-case focused run passed after adapting two Workspace tests to the
new fade contract. The product stayed the same across both test DLLs.
Current live native verification and human acceptance remain open.
[Packaged startup evidence](../reviews/2026-12-03-d9-interaction-rating.md#packaged-windows-startup-candidate)
[Both native sizes](../reviews/2026-12-03-d9-interaction-rating.md#native-j11-at-both-windows-sizes) ·
[Exact App suite](../reviews/2026-12-03-windows-app-source-suite.md#published-interactive-startup-and-motion-candidate)

## 3 December packaged Windows motion candidate

Clean `9dca6e8` produced a 669-file Windows kit. All 34 affected App
cases passed with the ten exact packaged product assemblies. Both
relocated keyless routes, 23 notice checks, two bounded startup passes
and the direct Relate proof passed. The prepared companion verified the
genuine j11 history without granting mutation authority. Native and
human acceptance remain open.
[Packaged motion evidence](../reviews/2026-12-03-d9-interaction-rating.md#packaged-windows-motion-candidate)

## 3 December published Windows Inspector candidate

Clean `2356ece` produced a 669-file rehearsal kit. Both relocated keyless
routes, 23 notice checks, startup and reopen, and the direct read-only
Relate proof passed. The exact published App passed two j11 keyboard routes
and its prepared companion viewer verified the genuine recording. The exact
Windows App stage passed 643 of 646 in the unfiltered suite. The three
failed setup cases passed within an eight-case serial retry. This supplies
passing evidence for all 646 distinct App cases across the two invocations.
Candidate-native and human checks remain open.
[Published evidence](../reviews/2026-12-03-d9-interaction-rating.md#published-windows-candidate) ·
[Exact App suite](../reviews/2026-12-03-windows-app-source-suite.md#published-inspector-focus-candidate)

## 3 December Windows backend readiness

CheckpointLab, Contracts and Mind Host passed the changed Windows suites.
Hooks exposed two startup receipt regressions and separate Windows fixture
limitations. Both receipt failures reproduced with the previous module and
passed on `36f673f`, as did all 120 affected cases. The complete fixed run
passed 875 of 894. Its 19 Windows symlink fixture failures keep full Hooks
qualification open on this account. The D9 human and platform gates remain open.
The clean 669-file rehearsal kit from `36f673f` passed both keyless routes,
23 notice checks, headless startup and reopen, and the direct Relate proof.
[Recorder verification](../reviews/2026-12-03-claude-startup-receipt.md)

## 3 December D9 freeze assessment bounds

The scoped lower reviewer ratings for readability, controls, story and
accessibility are 3/4. Together they contribute 37.5 of 100 weighted
points. With those ratings held fixed, 4/4 in both remaining categories
would yield 87.5. A 3/4 in either specification or task usability would
cap the total at 81.25 even if the other received 4/4. Both unassessed
categories and the remaining hard gates need their own evidence. The
aggregate remains unassessed.
[D9 rubric and hard gates](../acceptance/ui-ux-gate.md)

## 3 December Windows artifact-failure and junction checks

All 21 artifact checks passed using the `3f0c1a5` baseline's 669-file kit.
The original kit stayed intact. Native Windows junctions were refused
at the kit root and below an inventory root. The current Windows
account still could not create the required file or directory symbolic
links. Full native confinement remains open.
[Windows artifact verification](../reviews/2026-12-03-windows-kit-artifact-refusals.md)

## 3 December retained-sentence candidate

Clean `3f0c1a5` produced the 669-file Windows baseline kit. Both keyless
routes, both notice verifiers, the one-row Relate proof and bounded
startup and reopen passed on the relocated package. Native playback
retained the Inspector at both Windows sizes. The exact published App
passed all 645 cases in one Windows invocation. The human gates and
native frozen qualification remain open.
[Current candidate evidence](../reviews/2026-12-03-retained-sentence-inspector.md)

## 3 December shared focus and receipt labels

Clean `9078505` produced the current 669-file Windows kit. Both
relocated keyless routes, both notice verifiers, the direct Relate proof,
and the bounded headless startup and reopen passed. All 85 affected App
cases passed. The updated viewer has default- and minimum-size native
evidence. Frozen qualification and the human gates remain open.
[Current candidate evidence](../reviews/2026-12-03-checkbox-focus-and-receipts.md)

## 3 December compact Workspace candidate

Clean `0923b59` published a 669-file Windows kit. Its paired minimum-size
capture confirms clearer graph labels with the same Inspector selection and
clock. The published kit passed both keyless routes, both notice verifiers,
direct Relate proof and two headless opens of the same workspace. All 56
affected App cases passed. Frozen qualification and the human gate remain
open. [Exact candidate evidence](../reviews/2026-12-03-compact-workspace-labels.md)

## 3 December direct Relate proof

Clean `56e50d2` published a 669-file Windows kit with the read-only
checkpoint proof in `relate/checkpoint-proof.cypher`. After relocation,
both keyless replays and all 23 Relate and Copilot notice checks passed.
The recorded replay's `.rl` clone yielded the same complete proof row in
PowerShell and Git Bash on Windows. The authored clone yielded zero
rows. Both independent reviews accepted the rehearsal, with H10, final
H4, frozen packages and platform qualification still open.
[Judge proof evidence](../reviews/2026-12-03-judge-snapshot-proof.md)

## 3 December Relate dependency notices

Clean `f66ddf2` published a 668-file Windows kit with 420 exact
notices from the tagged source dependency graphs for all five Relate
1.0.1 CLI targets. The Windows binary also contained source-path
references for 75 exact crate versions, all in its normal dependency
graph. Both relocated keyless replays, 18 Copilot checks and five
Relate checks passed. The targeted verifier refused all five invalid
cases. Complete binary link maps, redistribution review and native
acceptance for the other targets remain open.
[Relate notice evidence](../reviews/2026-12-03-relate-source-notices.md)

## 3 December Windows Copilot search notices

Clean `cb0d5ce` published a 667-file Windows x64 kit. It preserves nine
exact upstream notice files for tgrep, ripgrep and the PCRE2 version
reported by the bundled ripgrep. Both relocated replays and 18 notice
checks passed. The current verifier rejected copied files with changed
notice or executable bytes. The audit traced the tgrep executable to
the upstream build contents and retained the differing ripgrep builds
as separate evidence. The complete embedded inventory, redistribution
review and H5 remain open. See the
[source and verification record](../reviews/2026-12-03-copilot-search-notices.md).

## 3 December Copilot package audit

All 103 native runtime paths in the verified Windows kit, plus the root
CLI license, matched the published Copilot 1.0.109 archive. The three
adjacent notices matched byte for byte. The audit distinguishes excluded
loose package subtrees from the unresolved embedded-dependency and
redistribution review. See the [Copilot archive evidence](../reviews/2026-12-03-copilot-archive-audit.md).

## 3 December verified QuestPDF dependency notices

The clean `a1e859f` Windows x64 kit passed both keyless routes from its
relocated 658-file payload. All thirteen files in the pinned QuestPDF
dependency-notice folder match the original NuGet archive. The same audit
covered the package guide, all six Windows native members and the Lato
OFL. The Windows symbolic-link privilege and full redistribution and
platform reviews remain open. See the [archive and replay audit](../reviews/2026-12-03-questpdf-package-notices.md).

## 4 December Avalonia package notice verification

The clean `c546aab` builds added the exact upstream Avalonia 12.1.6 MIT
license to both native x64 kits. Each kit contains one identical copy
and links all 12 Avalonia packages to it after validating the restored
NuGet metadata. Inter and the separately versioned ANGLE package keep
their own notices. An altered license failed the builder's hash check
before it created a kit. Both source reviewers accepted this scope.
[Upstream notice and reuse record](../reuse.md#4-december-avalonia-package-notice)

| Kit | Payload files | Manifest SHA-256 |
| --- | ---: | --- |
| Windows x64 | 670 | `62E1D3D2B73C1EBA24B71788DB91250EDCA791AE8AF17BE61F8680EA26289FE1` |
| Linux x64 | 649 | `1C87ABD8371485DD894E00155D3B6FC0C1D974BBE366A50851DE4DF5600DF36E` |

The relocated kits passed both keyless replays, the five Relate notice
checks and 18 Copilot notice checks on each platform. Both kit verifiers
reported stable payload hashes and the closed Relate children. The
Linux verification ran with networking disabled. The native Linux
build used a verified shallow-source archive after a slow Windows
bind-mounted Git transfer. Build, guard and verifier receipts are
under `.relate/avalonia-notice-20261204`.

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -OutputDirectory $kit
pwsh -NoProfile -File tools/release/Test-ReplayKit.ps1 -KitDirectory $relocated -ManifestSha256 $manifest
pwsh -NoProfile -File tools/release/Test-ReplayKitRelateNotice.ps1 -KitDirectory $relocated -ManifestSha256 $manifest
pwsh -NoProfile -File tools/release/Test-ReplayKitCliNotice.ps1 -KitDirectory $relocated
```

This adds the primary Avalonia license to the kit. Broader native and
embedded component notices, final redistribution review and the frozen
packages retain their release requirements.

## 4 December Neo4j driver and MCP notices

Clean `7770cad` preserved the Neo4j driver 6.3.0 `LICENSE` and `NOTICE`,
plus the MCP C# SDK 2.4.0 `LICENSE` and `THIRD-PARTY-NOTICES.txt`.
The four notice files match the tagged source blobs. The three MCP package
rows reference the same two files. The four deployed assemblies matched
the restored .NET 10 packages on both platforms. [Notice origins](../reuse.md#4-december-neo4j-driver-and-mcp-c-sdk-notices)

| Replay-only kit | Payload files | Manifest SHA-256 |
| --- | ---: | --- |
| Windows x64 | 562 | `FDCB30E7FB387A817EA112167F9F578D55AE8F17FF5C1335AF03D24DC9AEB941` |
| Linux x64 | 552 | `0C02DAE6B93908810427741B1E7E9BE29261693E85E476570E6A4E3ACA2DDEC3` |

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier $nativeRid -ReplayOnly -OutputDirectory $kit
pwsh -NoProfile -File tools/release/Test-ReplayKit.ps1 -KitDirectory $relocated -ManifestSha256 $manifest
pwsh -NoProfile -File tools/release/Test-ReplayKitRelateNotice.ps1 -KitDirectory $relocated -ManifestSha256 $manifest
```

All commands exited 0 on both native platforms. The relocated kits ran
both keyless routes and passed all five Relate notice checks. Linux replay
verification ran with networking disabled. Extra checks matched the two
group records, four package rows, exact files and hashes in each new kit.
A changed upstream notice failed before staging. A changed package commit
and a changed DLL were each refused by the package binding. Both
independent source reviewers accepted this scope.

The Windows replay-only inventory has 20 package rows without preserved
notice files, down from 24 in the previous kit. That count is an inventory
observation. This run covers replay-only Windows and Linux x64. The full
profile shares the notice code, and a fresh full build with these files
was outside this check. Native macOS, full Windows confinement, final
redistribution review and frozen release acceptance remain open.
Receipts are under `.relate/apache-notices-20261204`.

## 4 December .NET Extensions package notices

Clean `d62df28` preserves one copy each of the .NET Extensions license and
third-party notice. Six dependency rows point to those files, with the
10.10.0 and 10.11.0 source commits recorded separately. The package check
on each platform matched ten deployed DLLs to the NuGet archives, including
the earlier Neo4j and MCP packages. [Upstream notice provenance](../reuse.md#4-december-net-extensions-notices)

| Kit | Payload files | Manifest SHA-256 |
| --- | ---: | --- |
| Windows x64 full | 677 | `1930CB304F8EF60900F00D2838FA01B132C19B1F35281A6099CB51CB28D621C6` |
| Linux x64 replay-only | 554 | `2B28246E9D7E84137543187BCBB42442DED90B710E7BB584AA8A3815CF00E5A4` |

Both native `Build-ReplayKit.ps1` invocations exited 0. Windows used the
default full profile and Linux used `-ReplayOnly`. The relocated kits
passed `Test-ReplayKit.ps1` for both keyless routes and all five
`Test-ReplayKitRelateNotice.ps1` checks. Windows passed all 18 separate
`Test-ReplayKitCliNotice.ps1` checks. Linux replay ran without networking.
The builder refused an altered upstream notice before staging. A changed
package commit and assembly were refused in the package binding fixture.
Both independent reviews accepted this scope. Receipts are under
`.relate/extensions-notices-20261204`.

The full Windows dependency inventory has 14 rows without a preserved
notice file. Final redistribution review, native macOS, Windows
confinement and frozen release checks remain open.

## 4 December additional managed package notices

Clean `13fa63f` preserves nine original upstream files across six packages.
Both kit manifests record the actual runtime asset selected in `.deps.json`.
The verifier matched all 16 managed assemblies in the reviewed groups to
their NuGet archives, including `Humanizer.dll` for `Humanizer.Core` and
the earlier Neo4j driver, MCP and .NET Extensions bindings. The staged
Humanizer component notices and YamlDotNet libyaml CRLF bytes match their
upstream hashes. [Source and license inventory](../reuse.md#4-december-additional-managed-package-notices)

| Kit | Payload files | Manifest SHA-256 |
| --- | ---: | --- |
| Windows x64 full | 686 | `4D6F46B3ADB15E522955ECA80D6DE360F976E3CA2E29719E6F4CB7515947FCE4` |
| Linux x64 replay-only | 563 | `5257815D0BB7FABE8D84F2E7E7FD613CD7A4F9E8A6865DDD20E6F585B901CDE0` |

Both `Build-ReplayKit.ps1` runs exited 0. Windows used the full profile
and Linux used `-ReplayOnly`. After relocation, `Test-ReplayKit.ps1`
passed both keyless routes and `Test-ReplayKitRelateNotice.ps1` passed
five checks on each platform. Linux replay ran without networking.
Windows passed all 18 `Test-ReplayKitCliNotice.ps1` checks. The builder
refused a fixture with normalized libyaml line endings before staging.
A changed package commit, a changed DLL and an extra runtime asset were
also refused. Both independent source reviews accepted this scope.

The Windows inventory now has eight rows without preserved notice files,
from AgentMemory, Microsoft Agent Framework, PDFsharp and MigraDoc.
Portable qualification and redistribution review remain open.
Receipts are under `.relate/managed-notice-next-20261204`.

## 4 December Agent Framework and PDFsharp package notices

Clean `ac7fa6c` preserves three publisher notice files across five NuGet
packages. The inventory matched 31 archived DLLs in the reviewed groups.
It also checked the embedded product version of all 15 Agent Framework,
PDFsharp and MigraDoc DLLs. The two PDFsharp packages have exact approved
asset lists of nine and three DLLs. [Notice source evidence](../reuse.md#4-december-agent-framework-pdfsharp-and-migradoc-notices)

| Kit | Payload files | Manifest SHA-256 |
| --- | ---: | --- |
| Windows x64 full | 689 | `8074A3838198B2DB1B597A526F5A903B6F4B37E1AD90997D9ECBF0FCEEE7EEBB` |
| Linux x64 replay-only | 566 | `78720FB0676F13D5230677FADCC7497BAC66585370B2B0A53B1DF314B1A89AD1` |

Both `Build-ReplayKit.ps1` runs exited 0. Both relocated keyless routes
and all five Relate notice checks passed per platform. Windows also passed
18 Copilot CLI checks and Linux replay ran with networking disabled. The
focused fixture refused changed metadata, a changed DLL, an extra asset,
a wrong product version and a missing PDFsharp asset. The builder refused
a changed BigGustave notice before staging. Both independent source
reviews accepted the bindings.

The portable PDBs for the twelve PDFsharp/MigraDoc DLLs matched their
NuGet archive entries and their paired DLL CodeView IDs. The checksum
comparison against clean public `v6.2.4` source matched all 916 repository
document entries byte for byte and recorded 49 generated build entries.
The public notice commit and assembly build commit retain separate
provenance. The exact private build and final redistribution are open.

Three managed rows still lack a preserved notice, all from the
AgentMemory 2.3.1 packages. The proposed release input is the public MIT
`LICENSE` at their reported source commit. The reference-project copy
rule requires the user's decision on taking that file verbatim. Native
macOS, full Windows confinement and frozen release checks remain open.
[Proposed AgentMemory notice](https://github.com/joslat/agent-memory-dotnet/blob/e3af52ecb0d01647474aa562f823787427b895a0/LICENSE)
Receipts are under `.relate/publisher-notices-20261204`.

### .NET and ASP.NET Core runtime package provenance

The current Windows full and replay-only kits from `ddd4231` and the
Linux full archive from `42c3cbb` include `.NET` and `ASP.NET Core`
runtime packs at `10.0.14`. Each kit's self-contained configuration and
active RID dependency map identify the two packs. All declared managed
and native framework files matched their original archive member by
path, size and SHA-256. In each case the complete pack `RuntimeList.xml`
matched the scope described by the kit's active `.deps.json`.

| Kit | Whole payload files checked | .NET managed / native | ASP.NET Core managed / native | Framework notices |
| --- | ---: | ---: | ---: | ---: |
| Windows full | 689 | 172 / 15 | 142 / 1 | 4 |
| Windows replay-only | 576 | 172 / 15 | 142 / 1 | 4 |
| Linux full | 668 | 172 / 15 | 141 / 0 | 4 |

Each pack retains its publisher license and third-party notice at its
own kit path. Both Windows profiles contain the same four files. The
Windows and Linux notice bytes differ. The verification confirmed each
notice against its own RID archive and the kit's notice inventory.
All three payload manifests and the Linux archive matched their pins.
The two Linux runtime package files and their cache receipts were copied
from the retained qualification cache through a read-only mount with
networking disabled.

```powershell
pwsh -NoProfile -File .relate/runtime-pack-review-20261204/Verify-NuGetContent.ps1
python .relate/runtime-pack-review-20261204/Verify-RuntimePacks.py
```

Both final commands exited 0. The first Python attempt incorrectly
compared the signed archive's file hash with NuGet's package content
hash. The retry verified those separately with the archive sidecar and
the SDK 10.0.403 `PackageArchiveReader`. Four in-memory controls
rejected a substituted notice, a missing notice, a missing native
library and a notice assigned to the wrong pack. Both reviewers
accepted the bounded provenance evidence. The private `runtime-packs.json`
receipt SHA-256 is
`54B27199F43152433B6A88536609DC21AB833FBB96B082EAECC66A92E8D8102A`.

The audit covers the packages and notices as shipped in these three
kits. Embedded dependency completeness, native macOS, final kit review
and redistribution remain open. No product binaries changed or ran.

### QuestPDF Windows runtime notice qualification

The original `1b8a500` Windows kit's six QuestPDF 2026.2.4 native
files matched their NuGet entries. The PE import table for `qpdf.dll`
names `libgcc_s_seh-1.dll`, `libstdc++-6.dll` and `zlib1.dll`.
Both GCC runtime DLLs import `libwinpthread-1.dll`. The four named DLLs
matched members under `mingw64/bin/` in the official GCC libraries
15.2.0-8, winpthreads 13.0.0.r338.gc1c6b0ff3-1 and zlib 1.3.1-1
archives byte for byte. All three detached signatures verified with the
MSYS2 keyring at `09dd3f6477316d883839ce86288ee7fcd8a0d24b`. The
published signer fingerprint is
`5F944B027F7FE2091985AA2EFA11531AA0AA7F57`.
[MSYS2 keyring](https://www.msys2.org/dev/keyring/) · Exact archive and file pins: `tools/release/notices/questpdf-2026.2.4/win-x64/runtime-notices.json`, removed with QuestPDF on 8 December 2026 (in the history at `3fa1f33`)

Clean source `d85814c` built both Windows profiles with the six exact
archive notices and their own bundle records. The fourteen previously
shipped QuestPDF notice files also matched NuGet. The pin binds the
complete selected Windows native asset list and hashes before staging.

| Windows kit | Files | Manifest SHA-256 |
| --- | ---: | --- |
| Replay-only | 583 | `7ED14CA3AA3816BDBE712953541BECD37D5D356B8D781EE670295340E355C788` |
| Full | 696 | `314606F5F027B3C65447738EB31E5C9C339AB7C79B953E95D3294D9D843FA197` |

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -ReplayOnly -OutputDirectory .relate/qpdfw-20261204/replay
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory .relate/qpdfw-20261204/full
python D:/Constellate/runs/Constellate-QuestPDF-Windows-Origin-20261204/Verify-PackagedNotices.py
```

Both builds and the verifier exited 0. `Test-ReplayKit.ps1` verified
every file, both keyless replays and the exact sentence on both kits.
The recorded route applied 22 events and the authored route applied 21,
each with all 24 rows recovered. The five Relate notice checks passed
per kit. The full kit passed all eighteen CLI notice checks.

`Test-QuestPdfWindowsNoticeBinding.ps1` verified the exact fixture and
refused a missing entry, extra entry, changed DLL, changed notice and
changed profile. The full local helper suite reached its existing
symbolic-link case after the new runtime cases and stopped at the missing
Windows privilege. Both independent reviewers accepted the provenance
and implementation scope. The package binding record, signature receipts
and test logs are under `D:/Constellate/runs/Constellate-QuestPDF-Windows-Origin-20261204`.
`packaged-verification.json` has SHA-256
`EF1FF3CA7C527C3ED7A7F468690196B77581EEE979CE4B1EA10E9289C09DF40F`.

These are engineering kits with `ReleaseReady=false`. Linux and macOS
native notice coverage, the AgentMemory decision, final Windows
confinement and whole-kit redistribution review remain open. No model ran.

#### Windows notice kit launch preflight

The 696-file `d85814c` Windows full kit is available as an explicit
engineering option. The launcher verified the manifest, every payload
file, the App executable and assembly, Relate, and the pinned Claude
executable. From outside the checkout, `-VerifyOnly` returned the expected
source and prospective run directory before reading a key or creating
that directory. It rejected an unregistered source. The ordinary
Windows walkthrough uses the 690-file `1b8a500` kit.

```powershell
pwsh -NoProfile -File 'C:\git\Constellate\tools\release\Start-Constellate-Live.ps1' -FrozenSource d85814c -VerifyOnly
pwsh -NoProfile -File D:/Constellate/runs/Constellate-Windows-NoticeKit-Preflight-20261204/Verify-WindowsStartup.ps1
pwsh -NoProfile -File D:/Constellate/runs/Constellate-Windows-NoticeKit-Preflight-20261204/Verify-CurrentSavedHistory.ps1
```

The model-free startup probe verified the missing-key diagnostic before
workspace writes. With the startup placeholder, the first open and
reopen both exited 0 and retained the same workspace identity, with zero
Claude starts. A separate private 121-file viewer copy took the ten
exact product assemblies from the new kit. It read all 140 original j11
events and found the pending proposal at 95, both checks at 140, and
four sessions. The copy stayed disconnected, with approval unavailable.
The verifier preserved the original recording and participant viewer.

A clone of the closed recorded replay store returned one row from the
kit's read-only Relate query. The clone and source retained their hashes.
The proof matched the Windows and Linux reference bytes,
SHA-256 `4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The package and prior viewer sources have the same 382 tracked product
and replay inputs. The two build manifests match 381 physical hashes.
The retained `ClaudeUsageReader.cs` differs only in line endings.
The seven packaged public replay inputs matched byte for byte.

Receipts are under `D:/Constellate/runs/Constellate-Windows-NoticeKit-Preflight-20261204`.
The launcher receipt SHA-256 is
`353149FD141790F8F6737AAE6B288EA82F9725A15BF52952E0E17760C9B46460`.
Both independent reviewers accepted the source and evidence bindings
for this engineering option.
The D9 participant check uses its own pinned `1b8a500` viewer.
H10 starts after D9 and explicit freeze selection.
No GUI or model ran during these checks.

#### Windows replay archive with the runtime notices

Clean `203ab8b` built the replay-only Windows kit using the checked
81-archive local NuGet feed and retained package cache. The private ZIP
contains 583 payload files plus the manifest. All entries matched their
extracted copies. The six QuestPDF Windows runtime notices match the
signed-archive pins, and the shipped `REUSE.md` contains the updated
disclosure. The seven public replay inputs match the preceding kit.

| Archive input | SHA-256 |
| --- | --- |
| `constellate-replay-only-win-x64.zip` | `4A0C280756DA5F63B98FE6045494DD2FB017F177813846A6A30CC4A29BBB181F` |
| Extracted `kit.manifest.json` | `3D56BBCFE779E1FE6B6D3613C886BE1AE7FA1519BEE8C8C62ADCF6BA205F9A2E` |

```powershell
$trial = 'D:/Constellate/runs/Constellate-Windows-NoticeArchive-20261204'
pwsh -NoProfile -File (Join-Path $trial 'Pack-Windows.ps1')
pwsh -NoProfile -File (Join-Path $trial 'Verify-Extracted.ps1')
python (Join-Path $trial 'Verify-ArchiveNoticeScope.py')
python (Join-Path $trial 'Verify-NativeArchiveShortcut.py')
```

Both shipped `RUN.md` invocations exited 0 in Windows PowerShell 5.1
from the extracted folder with spaces. The process used the Windows
system PATH and cleared inherited credentials. The recorded and authored
routes applied 22 and 21 events respectively. Each recovered 24 rows,
showed the exact sentence and closed its owned Relate child. The direct
read-only query on the recorded copy matched the reference row. All
five Relate notice checks passed on the extracted kit.

In a separate inactive Windows desktop, the extracted `Open-Replay.cmd`
was invoked from the repository directory. The owned App received the
recording and `Passing` arguments and showed a native **Checkpoint Lab ·
store recording replay** window. Closing that window returned exit 0
from the shortcut. Both owned processes exited and the archive and
extracted payload kept their hashes. This test exercised launch and
shutdown. The terminal checks establish the recorded result.

The ZIP, SHA-256 sidecar and evidence are under
`D:/Constellate/runs/Constellate-Windows-NoticeArchive-20261204`. The file and notice
receipt SHA-256 is `303BC46A712E60983F030E1F8C14ABCCF8D7F2766138A45F5DC3035FD2B32594`.
The native shortcut receipt SHA-256 is
`F4E8810B147A4C67798D674681646F134679FC0CB6D7B8CDDF7237C85C97E511`.
The archive is a private engineering rehearsal on the existing Windows
host. Both independent reviewers accepted the archive, replay and
shortcut evidence within that scope. H6 fresh-person or clean-machine
acceptance uses the final release artifacts after H4, H5 and B7. No model ran.

##### Graphical judge walkthrough on the notice archive

The Windows probe ran the packaged App with all ten product assemblies staged
and verified from the extracted `203ab8b` archive. The packaged Relate binary
imported all 22 public recorded events into a fresh private store per window.
Routed UI actions ran in an inactive Windows desktop at 1440 × 900 and 1100 × 760.
The earlier shortcut check covers the packaged executable entry point.

At both sizes, Workspace opened on the 24-row result. In Timeline the red
square with an X in the Importer lane was visible without scrolling. Clicking
it selected the earlier 23-row failure and identified row 17 as missing.
**History Waiting** showed the unapproved proposal at event 94.
**Play recording** advanced through eight subsequent observed clocks to event
132 in about 1.5 seconds. **History Passing** reselected the 24-row result.
**Inspect recorded sentence** opened the exact recorded words at the end of
their six-observation path. Both windows stayed read-only and closed normally.
Their Relate children exited, and all archive and extracted payload hashes held.

The source template for the next Windows `RUN.md` now describes the visible
failure mark, gives the location of Play and shows how to reach the approved
words. The released-copy test still belongs to H6 after H4, H5 and B7.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Windows-NoticeArchive-Visual-20261204'
python (Join-Path $trial 'Verify-JudgeReplay.py') --stage
dotnet build (Join-Path $trial 'probe/JudgeReplayProbe.csproj') -c Release -p:NuGetAudit=false
python (Join-Path $trial 'Verify-JudgeReplay.py') first
pwsh -NoProfile -File (Join-Path $trial 'Verify-RunGuide.ps1')
```

The private receipt and five native frames per size are under that directory.
Receipt SHA-256 `1B79F0666C8A3185A21C6DFDA045FD407FA1E5E9F6AF4B2C18CFF91382366C5B`.
Independent correctness and design reviews checked the retained traces and
frames and confirmed that the revised instructions match the tested controls.
This was an automated graphical rehearsal on the existing Windows host with
zero model calls. Fresh-person and clean-machine evidence remain pending.

##### Windows replay ZIP with the corrected judge guide

Clean `9fea4a6` built a Windows x64 replay-only kit with a fresh package
cache and the 81 pinned published archives. The extracted `RUN.md`
matches the revised source template. It identifies the red X in the
Importer lane, locates the Play triangle and gives the **History Passing**
and **Inspect recorded sentence** actions. The two terminal instructions
match the earlier archive.

| Artifact | SHA-256 |
| --- | --- |
| 132,120,978-byte Windows ZIP | `516D995C66DDE9A37598796CBD3A98EF1F80A5DCD8942E4E5FAA512147CED6E0` |
| Kit manifest | `A64F109663AAE71695D6461E1CB0137ABE2F7E8A6382687735183E52B9E1A815` |
| Shipped `RUN.md` | `71299E49B162166B369A9D390EB2F666F2F0D3B7D3C567CDB4E92F8A35541FAE` |

All 584 entries matched the extraction and retained the six QuestPDF
runtime notices and reuse disclosure. Both commands from `RUN.md` reached
24 rows in Windows PowerShell 5.1 with the Windows system PATH and
credentials cleared. They applied 22 recorded and 21 authored events.
Both Relate children exited. The query of the closed recorded snapshot
reproduced the existing proof row. The five Relate notice checks passed.

The exact `Open-Replay.cmd` opened the native replay from outside the kit
directory. The native UI probe used all ten matching packaged product
assemblies and the packaged Relate binary. At 1440 × 900 and 1100 × 760,
it selected the earlier 23-row failure with row 17 missing, viewed the
unapproved proposal at event 94 and played to event 132. **History Passing**
then selected the 24-row check and the Inspector action opened the exact
recorded words. Both windows and their owned Relate children exited.

```powershell
$trial = 'D:/Constellate/runs/Constellate-Windows-JudgeGuide-20261204'
pwsh -NoProfile -File (Join-Path $trial 'Build-Windows.ps1')
pwsh -NoProfile -File (Join-Path $trial 'Verify-Windows.ps1')
python (Join-Path $trial 'Verify-PackagedTimeline.py')
```

The ZIP, checksum and retained traces are under the trial directory.
The two-size UI receipt SHA-256 is
`216B1CBEAA2FD56E3F604E1F845CB06EB2FE038FADA4617F3ED61270DED039F2`.
Both independent reviewers checked the extracted guide, archive pins and
the scope of the native and terminal evidence.
The UI probe exercised routed controls on inactive desktops. No model ran.
This is a private qualification kit with `ReleaseReady=false`. Final H6
requires the selected release artifacts and a fresh-person or clean-machine
run after H4, H5 and B7.

#### Native Linux package and loader check

A clean checkout of `c828e5c` ran the native package qualification as an
unprivileged user on Ubuntu 24.04 x64 with networking disabled. It used a
single-commit source transfer, .NET SDK 10.0.403 and copies of the
accepted package and CLI caches. The [earlier solution qualification](#matched-qualification-for-conversation-synchronization)
remains the source for the 3,912 solution test results.

```powershell
# In the sealed Linux checkout
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1
# From the Windows host after exporting the exact kit files
python D:/Constellate/runs/Constellate-Linux-WindowsNoticeParity-20261204/Verify-LinuxNoticeScope.py
```

The native qualification exited 0. All 146 helper checks, including the
symbolic-link cases, 18 qualification checks, 21 artifact refusal checks,
five Relate notice checks and eighteen Copilot CLI notice checks passed.
Both relocated replays reached 24 rows with the exact sentence. The query
on a copy of the recorded `.rl` returned the existing Windows proof
SHA-256 `4F56227E2619682986DB197073E946AC54BD261469F10179E0BC88EB5E6CF8DE`.
The 668-file kit manifest SHA-256 is
`60A3AF6A3EC9F74C2307CA5A2F6BD389DBF988B9C80F8067F89DC322C825279A`.

The Linux package carried its original fourteen QuestPDF notices and the
updated `REUSE.md`. The Windows-only paths and component records were
absent. The two Linux native libraries matched QuestPDF's NuGet entries.
`libqpdf.so` declares zlib, libstdc++, libgcc and libc. The Skia library
declares libstdc++, libgcc, libc, libm and the x64 loader. These direct
dependencies resolve to system libraries on the tested Ubuntu image.
On a separate SDK-free image with networking disabled, `ldd -r` resolved
both exact published libraries without missing libraries or symbols.
This covers direct dependencies and relocation.

The wrapper's optional audit ended with exit 127 because the SDK image
lacks Python. The package qualification and notice checks had already
finished. A separate export retained the four exact files from that kit
before the container closed. The host verifier and runtime loader check
then exited 0. The source transfer and receipts are under
`D:/Constellate/runs/Constellate-Linux-WindowsNoticeParity-20261204`. The scope receipt
`verified-linux-notice-scope.json` has SHA-256
`79A653A77B3F65C00A60FF07413E25D445DDF898C5A11830EBED2886DA0411FA`.
The Linux H11 kit remains `ReleaseReady=false`. Full Linux native notice
coverage, macOS and Windows confinement, and final redistribution remain
open. Both independent reviewers accepted the scoped evidence. The
design reviewer also matched all fourteen original notice
paths and hashes to the accepted `291b79f` Linux kit. No model ran.

### AgentMemory notice preflight

The Windows full and Linux replay-only kits above each ship 22 files from
three AgentMemory 2.3.1 archives. All kits' selected file hashes match
the archives from the verified empty-cache NuGet.org restore. The runtime
manifest identifies the three .NET 10 DLLs. The `Constellate.Memory`
restore also identifies 19 `copyToOutput` files from `AgentMemory.Neo4j`.
They ship under `app/Schema/Migrations/`. Each matches both archive content
paths and the original file in the published source commit byte for byte.

| Package | Files verified in each kit |
| --- | ---: |
| `AgentMemory.Abstractions` | 1 assembly |
| `AgentMemory.Core` | 1 assembly |
| `AgentMemory.Neo4j` | 1 assembly and 19 migration files |

The three manifests declare MIT and name commit `e3af52e`. The same
commit appears in each shipped assembly's product version. The publisher's
map assigns all three libraries to the root MIT license. The raw public
`LICENSE` matched the local Git blob in memory, at 1,081 bytes and
SHA-256 `982C42442FE872939952D33E90EE44DA72E8E5D09C5A7D1D7B57056AA971A329`.
The proposed kit path is `notices/AgentMemory/2.3.1/LICENSE`. The reference
rule keeps that verbatim copy pending owner approval. Include the loose
migrations in the notice binding when approved. Whole-kit redistribution
review remains open.
[Publisher license map](https://github.com/joslat/agent-memory-dotnet/blob/e3af52ecb0d01647474aa562f823787427b895a0/LICENSING.md)

Later builds preserve the same notice through the publisher's signed
NuGet distribution. [Current package evidence](#package-distributed-agentmemory-notice)

`Read-KitAssets.ps1 -KitDirectory <kit>` verified the actual manifest
files on each OS. The native Linux container mounted the kit read-only
with networking disabled. `python Verify-AgentMemoryPayload.py` matched
the archive and source evidence and exited 0. Both independent reviewers
accepted the file and license scope. The correctness review also used the
NuGet package reader to match each signed archive's content hash to the
clean restore manifest. Both scripts and receipts are in
`.relate/agentmemory-notice-preflight-20261204`.

## 4 December ac7fa6c engineering qualification

### ac7fa6c Windows startup

`pwsh -NoProfile -File .relate/freeze-engineering-ac7fa6c-20261204/Verify-WindowsStartup.ps1`
exercised the pinned Windows full kit's apphost from a new Git
workspace with a space in its path. The missing-key case exited 1 with
the expected terminal message before creating the workspace identity.
The first open and reopen under `--verify-live-startup` each exited 0,
reported ready and disposed, and used the same identity. Both recorded
zero sessions or role results, zero model calls and no initialized UI.
The five file pins and the empty visible Git status stayed stable.

The [conditional H10 recipe](../acceptance/freeze-rehearsal.md#2-record-the-fresh-live-run-after-d9-and-freeze)
now uses those five exact pins. The original receipts are under
`.relate/freeze-engineering-ac7fa6c-20261204/windows-startup`. D9, frozen
candidate selection and the live approval sequence remain open.

### ac7fa6c native Linux solution and full kit

Clean `ac7fa6c` ran as an unprivileged user on the native ext filesystem of
Ubuntu 24.04.5 x64 with .NET 10.0.403. All 11 result suites completed with
**3,882 passed**, zero failed or unexecuted. The report includes all 688
App cases and 359 Store cases. It also records 18 qualification checks,
124 tooling checks and 21 artifact refusals. The full kit contains 668
payload files plus its manifest and passed both relocated keyless replays.
It passed five Relate and 18 Copilot CLI
notice checks offline. Its manifest SHA-256 is
`3757DE3C7EB2F7690417A93F7A9549E3ECD08D57906F3AE466DA574BA01BAF03`.

```powershell
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
```

The full kit then ran from a read-only mount in an SDK-free Ubuntu
runtime with networking disabled. Its 21 authored and 22 recorded
events each reached the 24-row result, reproduced the exact approval
and closed the Relate child. A new `.rl` from the closed recorded store
returned the Windows rehearsal proof row byte for byte, with 23 rows and
row 17 missing before the fix and 24 rows afterward. The direct read kept
the `.rl` file unchanged. The logs, 11 TRX files and snapshot are retained
under `.relate/freeze-engineering-ac7fa6c-20261204`. The offline container
receipt records the read-only kit subpath and `none` network mode.
Both independent reviewers accepted the engineering evidence scope.

The result qualifies this Linux engineering candidate. Full Windows
confinement, native macOS, human D9, H6 and frozen release remain open.

### ac7fa6c packaged Windows App suite

The native Windows x64 App suite ran against the pinned `ac7fa6c` full
kit, with 114 staged product, symbol and native runtime files verified
against its manifest. The xUnit executable exited 0 with **688 passed**,
including both canvas accessibility cases. It reported zero errors,
failures, skipped or unrun tests. All 118 run input hash checks stayed
stable. The XML SHA-256 is
`3001BFF7655C3F75A8D9DB8568745D6046C7DEC39A48E62CCC5DA009A7F7C87F`.

```powershell
pwsh -NoProfile -File .relate/freeze-engineering-ac7fa6c-20261204/Run-WindowsAppCases.ps1
```

The headless run used the package's pinned Relate and no live credentials.
Private receipts are in the `windows-suite` directory beside the runner.
The full Windows qualification still needs a runner with working file
and directory symbolic links. D9 still needs the observed Windows tasks.

## 4 December release archive rehearsal

The clean `c821211` full Windows kit includes the waited PowerShell
instructions. The already qualified `ac7fa6c` full Linux kit supplied the
native tar archive. Their product source, tests and SDK build inputs
match. Each archive retains its own exact commit and kit manifest.

| Archive | Payload plus manifest | Bytes | SHA-256 |
| --- | ---: | ---: | --- |
| `constellate-engineering-win-x64.zip` | 690 | 273,454,762 | `ed8c68d933c5511a8396d1f4e1cc50d62a19b6f7a1114beda439c051e956b57d` |
| `constellate-engineering-linux-x64.tar.gz` | 669 | 244,818,736 | `cf5e5a61694d6c618eaa9c8953e35ef9c3207bf125f185e16a4e727faf66ca19` |

Windows checked `SHA256SUMS.txt` with `Get-FileHash`, and native Linux
checked both archives with `sha256sum --check SHA256SUMS.txt`. Each archive's
file list matched its manifest plus the manifest file. The Linux extraction
as an unprivileged user preserved mode `755` on the App and Relate.

`Test-ReplayKit.ps1` checked the extracted files before and after replay.
Both native kits unpacked into fresh paths with spaces and replayed the
21 authored and 22 recorded events. The App returned 24 passing rows and
the exact approval. Linux repeated both replays in an SDK-free container
with networking disabled. Windows PowerShell 5.1 ran the recorded block
from the extracted `RUN.md`. Both extracted kits produced the same single
direct Relate proof row from their own cloned `.rl` files. The extracted
Windows full kit also passed five Relate and 18 Copilot CLI notice checks.

The archives, checksum list, pack scripts, extraction and replay receipts
are under `.relate/judge-archive-rehearsal-20261204`. Both independent
reviewers accepted this local archive rehearsal for H5 and H6. The final
source, native platforms, shareable notice inventory, fresh participant
and frozen story remain open.

## 4 December Windows replay-only archive rehearsal

Clean `7eb404d` built a Windows x64 replay-only engineering kit with 576
payload files. Its 577-file ZIP is 132,061,124 bytes and its SHA-256 is
`C7325502B0EA163ADA4ED8596C7B0EF062DE6C340D1BFE2ED40DECFED77F31A9`.
The kit manifest SHA-256 is
`8A8AE127825263AA1EDA674CB8B878124A015CDB1AFF0ECE0417714311C768F3`.
The prior full Windows rehearsal archive is 273,454,762 bytes.

| Command | Observed result |
| --- | --- |
| `pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -ReplayOnly -OutputDirectory $kit` | Exit 0 from clean source. The inventory records the managed Copilot SDK and omission of the downloaded CLI. |
| `pwsh -NoProfile -File tools/release/Test-ReplayKit.ps1 -KitDirectory $kit -ManifestSha256 $manifest` | Both keyless routes passed with their original event provenance, 24 passing rows and closed Relate children. All payload hashes stayed stable. |
| `pwsh -NoProfile -File tools/release/Test-ReplayKitRelateNotice.ps1 -KitDirectory $kit -ManifestSha256 $manifest` | Five passed, zero failed. |
| `pwsh -NoProfile -File .relate/replay-publication-scope-20261204/Verify-Extracted.ps1` | The 577 files verified in a new extraction path with spaces. The shipped `RUN.md` block ran in Windows PowerShell 5.1 for the recorded and authored routes, returning 22 and 21 events respectively and 24 passing rows each. Both Relate children exited. The direct read-only `.rl` query reproduced the earlier full archive's proof row, and the snapshot, ZIP and extracted files kept their hashes. |

### Scope for publication review

| Surface | Verified scope and disposition |
| --- | --- |
| Windows replay-only ZIP | Relative to the retained `c821211` full kit, 113 paths are absent. All 103 omitted CLI payload paths match the verified 1.0.109 archive inventory by path, size and hash. The remaining 10 paths are CLI or search-helper notices. There are 545 byte-identical paths and 31 common paths with new bytes, covering the rebuilt first-party outputs, `RUN.md`, `dependency-notices.json` and the reuse record. [CLI archive audit](../reviews/2026-12-03-copilot-archive-audit.md) |
| Package notice rows | 49 of 52 dependency rows have a preserved notice. The remaining three are AgentMemory 2.3.1. Review the proposed publisher notice against all three assemblies and the 19 loose migration files. The verbatim reference-file decision remains open. [AgentMemory notice binding](#agentmemory-notice-preflight) |
| Native payload and other platforms | The replay-only kit still carries Relate, the managed Copilot SDK and bundled desktop dependencies. Its notice inventory remains open for whole-kit review. The full profile also requires the separate Copilot CLI review. Both native Mac targets and full Windows confinement retain their qualification gates. [Native evidence](../reviews/2026-12-03-relate-binary-host-requirements.md) |
| Final judge delivery | Pin the frozen source after D9. After H10 and H4, verify the selected archive through the existing H5 and B7 gates, then run the H6 fresh-person test. The earlier standalone source replay and this local binary rehearsal cover distinct judge entry points. [Standalone source rehearsal](../reviews/2026-12-03-public-source-preflight.md#4-december-portable-profile-source-rehearsal) |

Both independent reviewers accepted this Windows x64 engineering scope.
The private ZIP, comparison, exact proof and command receipts are under
`.relate/replay-publication-scope-20261204`. This run used no models.
`ReleaseReady` remains false.

## 3 December Windows snapshot rehearsal

The closed 22-event public replay store round-tripped through a `.rl` with
the kit's pinned Relate 1.0.1 binary. The direct bundle and restored store
retained the same event records and replay receipts, checks, stale holders,
corrected revision recipient and exact approval provenance as the source.
The final H4 snapshot depends on freeze and the fresh H10 recording. See
the [snapshot evidence](../reviews/2026-12-03-windows-snapshot-rehearsal.md).

## 3 December relocated Windows kit

The clean `bbdfb8c` Windows x64 kit verified all 645 payload files after
relocation outside the checkout. Both self-contained routes passed with the
correct origins, 24 rows and exact approval provenance. The Relate root
license and embedded-font notices are inventoried, along with the previously
shipped Lato notice. The six Copilot notice checks also passed.
See the [kit and notice evidence](../reviews/2026-12-03-windows-kit-notices.md).
Full platform qualification and H5 redistribution review remain open.

## 3 December Windows App verification

The App source at `7b6032f` has passing evidence for 638 distinct
cases across the full Windows execution and a focused retry. The first
stage omitted the native Copilot runtime, so two allowance checks failed
before UI setup. Both passed after the exact kit runtime was staged with
the same App and test binaries. The original exit 1 is retained. This is
component evidence for that source.
[Windows App suite](../reviews/2026-12-03-windows-app-source-suite.md)

The staged App suite completed in one command with 630 passed, zero failed, zero skipped
and stable App, test and Relate inputs. The suite used the repaired composer before the
final acknowledgement wording. The production difference to `6ef73ff` is the wording
and its immediate versus delayed choice. The final build passed 32 affected cases, a
paired Windows native comparison and both keyless replay routes. In the original component
attempt, 173 tests failed during fixture setup because the temporary workspaces were inside
Git. The corrected run used a dedicated directory under the Windows temporary root.
Both original reports are retained. See the
[verification record](../reviews/2026-12-02-d9-takeover-evidence.md#windows-app-suite-retry).

This is Windows App component evidence. Full Windows qualification still needs the
confinement checks, including file and directory symbolic links. Native macOS, the
D9 human repeat and the fresh frozen recording each retain their own gate.

## 2 December Windows preflight

Both keyless console routes passed on Windows candidate `9754608` with the pinned
local Relate binary and fresh stores under C:. The authored route replayed 21 events and
identified one stale holder. The recorded route replayed 22 observations, retained its 22
original source receipts, and identified two stale holders. Both returned two rule heads,
24 passing rows with no missing rows, and the exact recorded provenance. Both isolated
Relate processes exited. The original witness readback and the candidate comparison are
retained under `.relate/freeze-preflight-20261202`. The current App replay receipts and
11-field comparison with `d1e560d` are under `.relate/d9-harness-scope/keyless`.

```powershell
& $dotnet $app --verify-replay --events $authored --relate-binary $relate --replay-root $authoredRun
& $dotnet $app --verify-replay --recording $manifest --relate-binary $relate --replay-root $recordedRun
```

Both commands exited 0, initialized no UI, and matched all 11 compared witness fields on
the final candidate. The two isolated run roots were new and separate.

This result covers the integrated App replay entry points. The current Windows account
still lacks the symbolic-link capability needed for full qualification. Native macOS is
also open. D9 needs the actual human walkthrough and final assessment. H10 then needs the
new frozen-build recording with an actual composer action. H4, H5, H6, H7 and the final
submission retain their existing dependencies and the 4 December and 10 December dates.
The 3 December host check found the Hyper-V service running, but the current
account could not enumerate its VMs. The Windows Sandbox executable was absent.
The host check changed no Windows settings and supplied no second native runner.
See the [takeover preflight](../reviews/2026-12-02-windows-takeover.md#windows-qualification-preflight).

The 3 December read-only GitHub refresh at 09:22 UTC still found the
29 November matrix on `f06a6ed` as the latest run. Windows, Linux and macOS
each returned failure with zero job steps. The retained 2 December
annotation says execution was prevented by an account payment issue
or a spending limit. The specific cause remains unconfirmed.
Current hosted availability and native macOS qualification remain open.
[Hosted run](https://github.com/joslat/Constellate/actions/runs/46313521736) ·
[macOS job](https://github.com/joslat/Constellate/actions/runs/46313521736/job/141505073223)

## Prior qualification status

Current status: reviewed/pushed App4 candidate80d9d3b completes Windows qualification:
2839/0/0 across eleven suites, separate71-case preflight, both keyless replays and unchanged
470source/1891launch pins. Native Linux App4 also passes2839/0/0 across eleven suites, separate71,
both keyless replays and stable470source/1836launch pins on that exact candidate. The owned
runner is stopped. Both final combined evidence audits accept the declared Windows/Linux
workload without required findings. Native macOS has no established runner and blocks the
remaining portable qualification; this phase stays open. Historical Windows causes, whole B7,
native/manual UI, new-person/H10, freeze and release remain open.

20 November recovery amendment: native macOS remains blocked because the user confirms no Mac
runner is available. The independently reviewed [A9 snapshot capability](A-release-snapshot-capability.md)
may proceed inside this qualification phase. This is an explicit change to A9's former freeze edge,
not phase acceptance or permission to produce final H4/H5/H10 artifacts. See the
[recovery decision](../reviews/2026-11-20-build-resumption.md).

## Retained qualification history

The earlier Windows qualification of reviewed/pushed test stabilization at
`156a3eb844a4c70d52ef620b5108c355394b0efa` fails as Root79818:2803passed/4failed/0skipped in
all2807 cases/eleven suites. Ten suites pass, including App509; four Store native-Git waits fail.
The separate71-case preflight and final467source/1891output pin stability pass. Both replay
stages were not run. Earlier RC1 atf3bc678 reports2803passed/3failed and remains retained.
This remains the sole current package.
The later four-wrapper diagnostic increment now passes scoped13, one exposed contrast13 and
the full current Store295 component, with both audits closed. That reviewed source is pinned/
pushed at4eabdd9; Root77511's native Linux qualification fails2783/24/0 across all2807 linked
cases/eleven suites. App13 private-state fixture failures, Host3 measured UTC creation-time
drifts and Hooks8 matching-boundary candidates are retained. The App fixture repair passes
the33 affected native cases and both audits. CO3.1's contract/shared-code gates close with no
required findings. Exact native stamp producer/consumer components now pass on Linux and
Windows; App's headless fixture correction passes isolated1/affected33 with both final audits.
The15-path repair is accepted at bounded component scope and committed/pushed atd925b94.
Its exact native Linux candidate qualification passes all2838 current cases/eleven suites plus71
separate preflight and both keyless replays, with469 source/1835 launch pins unchanged. Final
native evidence audits close without findings. The current Windows matrix fails2830/8/0 across
all2838 linked cases: App501/8, ten other suites pass including Store295. Both dependent replays
were not run. A controlled native cleanup/context regression now has genuine RED→GREEN, with
App38 and Windows/Linux Store296 passing. Both final audits accept the two-file repair at
component scope; reviewed commit3df831e is pushed. Its exact Windows qualification completes
2838/1/0 across2839 linked cases: one App memory setup failure, ten other suites pass. Dependent
replays were not run. The fixed-facts diagnostic passes isolated1/Memory18 and one bounded56-case
pool without reproducing the setup failure; both audits accept diagnostic/component scope only.
Stop Windows logging-only expansion. Reviewed diagnostic298b7c7 is pushed and its current
exact2839-case native Linux qualification passes with both replays/stable pins; final evidence
audits close. The separately selected [App4 candidate workload](../test-workload-profile.md)
preserves coverage/concurrency requirements. Both configuration/settings audits close. Reviewed
candidate80d9d3b was pushed and its complete declared-profile qualifications subsequently passed;
it is not a historical failure repair. Preserve
the earlier failed originals separately; macOS/whole B7/freeze/release remain open.
These scoped passes leave Windows RC1/RC2
failed, RC2 replays unrun and whole-workload repeatability/macOS/B7/release acceptance open.
No feature-freeze, full B7 or release acceptance is asserted.
Follow [execution-rules.md](../execution-rules.md) and the standing autonomous build authority.

## Definition before execution

Root coordinates the scope and RC source decision. B owns full portable B7; A owns snapshot
capability; H owns release assets; D/C/F keep their existing accepted worktree freezes intact.
The original RC1 product base was clean main atf04c82f. Reviewed test-only stabilization and
both audits are complete at156a3eb; its failed exact-commit RC2 qualification is retained. Preserve
accepted owner branches/stashes and start no dependent feature during qualification.

Read-only inventories establish remaining Must/Should/minimum support claims, planned cuts,
fresh-recording meaning/approval provenance, native-platform runners and packaging dependencies.
Publish a concrete scope and immutable RC source/qualification protocol before running it.
The four fixed dates stay unchanged; an early freeze decision must be explicit and may not
silently turn planned verification into a completed gate.

## Constraints carried forward

- Preserve the loop, stale-work query, checks, path to the user's words and keyless replay.
- Copilot C7 quota402, broader C9/C12 attachment and F8's independent same-account display
  comparison remain unaccepted. Any narrower release support profile must state these exclusions
  and its rationale; it cannot mark them verified. Preserve the accepted Claude-first replan and
  bounded Codex minimum without inventing full attachment.
- F7 is optional and first in the cut order; do not spend the held reset. D11-HOME is a Should.
  The earlier D9 inventory predated the user's authorization for native Windows UI verification.
- Full portable B7/native Windows/Linux/macOS evidence and explicit historical-incident
  dispositions remain required. Neither cross-publish nor older CI is current native acceptance.
- H10's fresh frozen-build recording, A9/H4 inspectable snapshot, H5 packages/notices/checksums,
  H6 fresh-environment/new-person evidence and H7/H8 assets/release duties remain open.
  Existing human approval must not be manufactured into a fresh reply or physical typing claim.
- No UI launch/automation, new account/provider/model/reset operation or external message is
  authorized by this read-only inventory. Prepare concrete steps under existing task authority.

## Candidate qualification outline, pending concrete review

Pin commit, current test discovery, SDK/Git/OS/architecture and checksummed Relate identity.
Exercise the original Windows initializer path/diagnostics, then one complete current solution
workload retaining all expected suites and individual result links. Preserve the configured
Store worker policy. On a recurrence retain the first failure/private inputs and diagnose the
measured boundary before a narrow reviewed repair; no blind retry, timeout increase or repin.

The existing Docker daemon now supplies an observed digest-pinned Linux/amd64 SDK environment
on a native Linux volume; its first complete workload fails as recorded above. Use native Linux binaries/runtime/filesystem for any Linux
claim. No macOS runner is established. Continue work that is possible without waiving those
requirements or promising an unavailable runner.

## Record

The [readiness inventory](../reviews/2026-11-19-release-readiness.md) retains the earlier incident
map. [The H3-A review](../reviews/2026-11-19-recorded-replay.md) closes the preceding package.
The concrete decision, commands, matrix and reviews will be recorded here and in the execution
tracker before qualification begins.

## RC1 concrete definition

RC1 qualifies the product tree accepted at f04c82f, with this reviewed documentation committed
before its exact candidate commit is pinned. It is a qualification candidate, not a declaration
that feature freeze, whole B7 or release acceptance has passed. Do not change source during an
original run. A required repair creates a newly reviewed source version and preserves the first
failed candidate/evidence.

The supported claim set is the accepted Claude full loop/owned capture, bounded observed
sub-agents/worktrees, Codex tools-level cross-harness read, source-labelled allowance/hearts/
explicit hand-over, same-store source-backed memory, loaded-workspace Presence and both keyless
presentation inputs. C7/F8 remain blocked and C9/C12 broader support unaccepted; this is no claim
of full Copilot capture, independent gauge agreement or arbitrary external-session attachment.
F7 reset spending is excluded from RC1 under the first cut; the held reset is untouched.
D9 and D11-HOME remain deferred. Original whole-track obligations are not silently closed by
this narrower candidate support profile. Final release-scope amendments remain explicit decisions.

Interpret H10 conservatively as a new complete live cohort from the frozen executable. This is
an inference from the plan's combined Gate2/freeze/video wording, not a literal demand for four
extra inference calls in the freeze sentence. A newly rendered November18 story is fresh
presentation evidence, not new live acquisition. A new cohort needs its own explicit human
approval; earlier approval cannot become a new reply/timestamp/Interaction. H10 remains open.

### Windows execution protocol

1. Pin the exact reviewed candidate commit, clean product/config paths, all expected test suites,
   source and launch-binary hashes, current SDK/Git/OS/architecture and pinned Relate/schema/input
   identities. The observed host uses SDK10.0.403, as permitted by global.json's10.0.400 feature
   band/latestPatch; Git2.56.0.windows.4; Windows10.0.26200/x64. Do not falsely report SDK10.0.400
   as the executable used.
2. Restore/build the candidate and discover its current tests. Expect eleven test suites including
   CheckpointLab; fixture/helper projects are not extra suites. Retain project-to-discovery counts.
3. Run the current initializer diagnostics plus the original positive clean-clone→fresh-MCP path:

   ```powershell
   dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore -m:1 --filter "FullyQualifiedName~WindowsAccessDiagnosticsTests|FullyQualifiedName~CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient" --logger "trx;LogFileName=preflight.trx" --blame-hang-timeout 5m --blame-hang-dump-type none
   ```

4. After prerequisite success, execute the complete current solution once:

   ```powershell
   dotnet test Constellate.slnx -c Release --no-build --no-restore -m:1 --blame-hang-timeout 5m --blame-hang-dump-type none --logger "trx;LogFilePrefix=rc1"
   ```

   Use a unique private results directory. Save the original exit and all eleven linked individual
   TRX results; compare each suite's identities/count against discovery and reject missing/duplicate/
   failed/skipped/error/timeout/unexecuted results. Keep the preflight executions separate from the
   full-workload count. Preserve Store's copied four-worker configuration; no scheduler override.
5. Verify both public no-UI replay commands and retained exact witnesses/owned-child closure, then
   compare pre/post/current source hashes. Reuse H3-A's actual-source/frames/provider evidence
   where unchanged; no new models/accounts/native UI are part of RC1 automated qualification.

On failure stop the dependent stage, retain private logs/inputs/exit/cleanup facts, and diagnose
the measured boundary. A quiet retry, worker reduction, timeout increase, telemetry change or
Relate repin is not an incident fix. A pass establishes current capability; explicitly disposition
historical initializer refusal, native readback AV/cancellation and native Git timing risks without
claiming their causes repaired.

### Linux and macOS boundaries

The official registry manifest for `mcr.microsoft.com/dotnet/sdk:10.0.403` was read without pulling
or starting anything. Its Linux/amd64 child is pinned at
`sha256:32ac63f80a3dfe48cf91ec1de80b0f394e37e353ee367c7fa87991c2111d22f4`.
Validate actual SDK/runtime/native dependencies after acquisition; registry metadata alone is
not a qualified runner. Copy the exact candidate into a genuinely Linux filesystem with owned
temporary stores/caches; a Windows bind-mounted checkout is insufficient filesystem evidence.
Run the equivalent complete native workload/replays and record image/runtime/resource conditions.
Do not start the Linux workload concurrently with the owned Windows runtime lease.

No macOS runner has been established. Cross-published macOS artifacts cannot close its native
qualification. This limitation does not cancel available Windows/Linux work and does not waive
the required platform before a supported macOS release claim. B7 remains open before H6 until
the required current native evidence and explicit incident dispositions exist.

## Current review state

Scope, H10/provenance and packaging/platform inventories are complete. The protocol passed
independent correctness/design review before execution. The first Windows run built cleanly,
passed its71-case preflight and accounted for all2806 cases/eleven suites:2803 passed/3 failed.
Its replay stages were skipped after failure. The [RC1/RC2 review](../reviews/2026-11-19-release-candidate.md)
retains the original evidence and accepted test-fixture stabilization. Both final audits are
closed at156a3eb; Root79818's complete Windows qualification fails four Store native-Git waits.
The later scoped13/contrast13/current Store295 diagnostics pass and both audits close. Native
Linux qualification is active within this same matrix on reviewed/pushed4eabdd9 as Root77511.
No cause-supported production repair or Windows whole-run acceptance is selected. A diagnostic
pass does not explain an earlier failure. Linux full results remain pending; macOS/native-manual
and release acceptance remain open.

The independent concrete-plan design gate closes with no required finding. It confirms the
qualification profile is distinct from feature-freeze/full-track/release acceptance; all original
support/H10/platform/new-person/incident obligations remain visible. The independent correctness
gate also closes with no required finding after verifying actual SDK resolution, named original
preflight tests, eleven-suite layout, copied Store policy and complete evidence accounting.
Both gates accept only this qualification protocol. Mechanical wrapper and candidate-pin wiring reuse the
existing evidence patterns; no additional framework or product feature is needed.
