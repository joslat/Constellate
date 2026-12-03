# Corrected freeze candidate `c434a89`

3 December 2026. Both platforms use clean source
`c434a8952ee271c012858f1583b87937e7cb2009`. The change from `d97c32e`
updates three tests and the handover documentation. Production source,
contracts and public demo inputs match the preceding candidate.
[Original failures and affected checks](2026-12-03-current-freeze-preflight.md)

## Windows package and genuine history

The 669-file native Windows x64 kit has manifest SHA-256
`B3E25592BB61DCC0409FB3105768A949E6310C8E62DF74BB2585E244E078DF58`.
Its `Constellate.App.dll` SHA-256 is
`959221E104CC204E1884E281A3C9AF37BD19595653F00FD851D78FD7CEA5ABAC`.
The manifest keeps `ReleaseReady=false`.

| Check | Result |
| --- | --- |
| Relocated keyless replays | 21 authored and 22 recorded events, each with 24 passing rows, expected stale holders and confirmed original Relate child exit |
| Bundled notices and artifact refusals | 18 Copilot notice, five Relate notice and 21 artifact checks passed |
| Bounded startup and reopen | Verified twice with the same workspace identity and zero model starts |
| Direct Relate proof | One expected row from the recorded store clone, zero from the authored preview, and unchanged hashes for both original stores and both `.rl` clones |
| Headless genuine j11 readback | All 140 events loaded, including the pending request at 95. Four sessions, two heads and two checks. Disconnected, read-only and unable to compose. |
| Native genuine j11 readback | Ten checks each at 1440×900 and 1100×760. Both observed entrance and departure motion, Timeline rewind and forward, and the Less motion route. Both closed normally. |
| Genuine j11 keyboard probe | Two headless Tab and Enter routes passed with the compact Workspace and graph open. Both reached the recorded sentence at event 140 with focus on Inspector. |
| Full packaged App suite | **682 of 682 passed** with 118 stable input hashes and zero failures, skips or unexecuted cases. |

The native probe used the same ten product modules as the relocated kit.
It verified that the selected evidence and event 140 survived the view
transition. Departing controls rejected input during the fade. The original
j11 export and 121 viewer files kept their hashes. The probe ran on isolated
Windows desktops at scale 1 and made no model call. These checks support the
candidate's viewer launch and motion evidence. The participant walkthrough,
physical number-row check and human score still need their own observations.
In the 1100×760 Memory capture, the pale checked glyph on **Less motion**
had about 1.14:1 contrast against its fill. The test confirmed the control
state and reduced-motion behavior. The capture records a legibility finding
for the visual review.

The Windows confinement prerequisite was checked with file and directory
links in an isolated fixture. Both .NET link APIs returned `0x80070522`
for a missing privilege. Full native Windows confinement still requires a
runner that can create the links.

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory .relate/freeze-corrected-c434a89-20261203/windows/kit
pwsh -NoProfile -File .relate/freeze-corrected-c434a89-20261203/windows/RecordedRehearsalChecks.ps1
python .relate/freeze-corrected-c434a89-20261203/history/run_private_desktop.py
pwsh -NoProfile -File .relate/freeze-corrected-c434a89-20261203/02-recorded-keyboard-probe/Run-RecordedKeyboardProbe.ps1
pwsh -NoProfile -File .relate/freeze-corrected-c434a89-20261203/windows/Run-ExactFullAppCases.ps1
```

The full App invocation exited 0 in 1,093.536 seconds. The XML SHA-256 is
`34C4893E0AF349C034B43E851D079747E196998092309376928A8D61420BB852`.

The recorded replay `.rl` clone has SHA-256
`7AD4DB26B7F0666AA3CA74DB9D7108D45D53B6D44BC65F3576AE81974CBC6B7F`.
It carries the same earlier 23 rows, missing row 17, recovered 24 rows,
separate Control and exact human sentence as the earlier replay. Its
source is the public recording. The final H4 snapshot needs the fresh
human-approved H10 recording. [Packaged proof query](../../demo/checkpoint-proof.cypher)

### Prepared participant launch

The [participant guide](../acceptance/ui-ux-legend.md) launches this viewer
with the original j11 recording and lists the five tasks and response
format. The prior `48220c1` review identifies its own package. This binding
applies to the human usability review. The fresh live recording follows
the freeze decision.

```powershell
Set-Location C:\git\Constellate
$viewer = (Resolve-Path .relate/freeze-corrected-c434a89-20261203/history/04-saved-history-viewer/Constellate.SavedHistoryReview.exe).Path
$recording = (Resolve-Path .relate/takeover-20261202/j11-canonical-private.json).Path
& $viewer show $recording
```

The Windows startup receipts use the current packaged App and pinned Claude
CLI in verification mode. The [freeze guide](../acceptance/freeze-rehearsal.md)
specifies the fresh workspace and live checkpoints after D9 and freeze.
If `c434a89` is frozen, use `.relate/freeze-corrected-c434a89-20261203/windows/kit`
and replace the conditional `48220c1` pins in that launch with this set.

| Input | SHA-256 |
| --- | --- |
| `kit.manifest.json` | `B3E25592BB61DCC0409FB3105768A949E6310C8E62DF74BB2585E244E078DF58` |
| `app/Constellate.App.exe` | `1700BCE30DC4D974DFAB090CA0AEB6DD60A2B2255B9FB858A157399F8F644E5D` |
| `app/Constellate.App.dll` | `959221E104CC204E1884E281A3C9AF37BD19595653F00FD851D78FD7CEA5ABAC` |
| `relate/relate-windows-amd64.exe` | `08F3E1BA00737C4600B73605AD8FA576B5EEE7706BB03DD33E05D9276836AE4A` |
| Managed `claude.exe` 2.1.334 | `2D475C75332DFEB351A5B3596AFDEF2D9C9A221364B8C975C52BF350A3F62886` |

The participant viewer launcher SHA-256 is
`E0570609A7BFC9CC6301728A948F9726FE9E201E3889E480478B63BEC73D04BB`.
Its companion DLL SHA-256 is
`2472C351F154DC19C5BBE5A3164D6BB491AED0A4BEE0162F48B2E09D198036B0`.
The original j11 export SHA-256 is
`9B89DE1C518851F90C712F21FC65A89A9C066490CBF5FD4E199F73D712099820`.

## Native Linux x64 engineering qualification

The pinned Ubuntu 24.04.5 LTS container ran the exact source as an
unprivileged user on a native ext filesystem. The command exited 0 with
**3,876 of 3,876 tests** across 11 suites, including all 682 App and all 359
Store cases, with zero failures, skipped or unexecuted tests. It passed 13
qualification checks, 115 helper checks and 21 artifact refusals. The
relocated 648-file kit passed both keyless replays.
The original kit passed 18 Copilot and five Relate notice checks. Its
manifest SHA-256 is
`DB7A7A9092DAC19B40EF1F9CEE1C85FDB8D4DEFAA3C639238D63A4FB81A668E4`.

```powershell
pwsh -NoProfile -File tools/release/Invoke-ReplayKitQualification.ps1 -RunSolutionTests
```

The Linux run overlapped the Windows App component check. Full native
Windows platform qualification still awaits the symlink prerequisite.
The human and native macOS gates stay open.

## Public source preflight

All 1,212 archive files matched their Git blobs. The redacted history delta
`fba62d8..c434a89` returned zero alerts. The tree scanner returned the
same three previously reviewed alert locations. The archive SHA-256 is
`7797FBE7E5B29B29AC70130717539BF21E3F5D5017215256519F9F64284D3AC6`.
The archive includes the public replay and excludes local stores, private
recordings and references. Two independent read-only reviewers checked the
package, replay proof, viewer and candidate scope.

The private receipts are under `.relate/freeze-corrected-c434a89-20261203`.
