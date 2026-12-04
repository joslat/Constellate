# Windows checkbox focus and current-rule receipts

3 December 2026. Source `9078505b3b7677218cc045ea9cbfefef4e0ee912` on
`C:\git\Constellate`. The two changes address findings in the
[independent readability review](2026-12-03-d9-visual-readability-rating.md)
within the final D9 fix round.

The shared checkbox uses the existing focus ring with six pixels of
trailing padding. The Fluent template uses checkbox padding as the
caption margin. The Waiting Inspector says **Receipts for the rule in
effect** while displaying the receipt section beside a selected revision
other than the head at that clock. Receipt selection remains tied to the
head. [Fluent 12.1.6 checkbox template](https://github.com/AvaloniaUI/Avalonia/blob/12.1.6/src/Avalonia.Themes.Fluent/Controls/CheckBox.xaml)

## Results

- The same four focused tests failed on the preceding App and passed
  on the candidate. They cover three checkbox locations and the proposal
  Inspector's separate heading and receipt scope. The Windows Release
  run of `DetailLevelPresentationTests`, `RecordedViewsTests`,
  `KeyboardContinuityTests`, `HandoverTests`, `PresenceTests`,
  `HarnessFilterTests` and `WindowTests` passed all 85 cases, with zero
  failures or skips. Its XML SHA-256 is
  `C393DFD69C500E097D9FFEA339ADA465953C18942CB8936E6019B7DE7B7C9E75`.
- Native j11 replay at 1100×760 and scale 1 retained the unapproved
  proposal, exact clock and original Importer and Proposer receipts.
  The right stroke moved from the edge of the focused **Less motion**
  label to five clear pixel columns beyond it using the recorded capture
  threshold. Tab then reached **Review hand-over**, and the longer
  **Only replaced deliveries** label also fit inside the ring. The
  selected passing check and 17:29:14 replay clock stayed visible. The
  default-size Windows sample shows the graph and 24-row result together.
  Both viewer processes closed with exit 0 and stable App and input hashes.
- `tools/release/Build-ReplayKit.ps1` produced the clean 669-file Windows
  kit. After relocation both keyless replay routes and the Relate and
  Copilot notice verifiers passed. Two bounded headless opens used the
  pinned Claude Code executable and kept the same workspace identity,
  with zero model calls. The packaged `relate query --read-only` returned
  the same one-row proof on the retained recorded database. Its digest
  remained unchanged.

Published App SHA-256
`D3A8FE7BCC79629C423D7180FF1B8F7D31EA264493236BD4DAB00D1FC1F5E94F`.
Manifest SHA-256
`C35AA1AA24458F9E300B466D846AE44B1327456642F53283D42BC89FB3189265`.
Private evidence is under `.relate/d9-check-focus-20261203`. The
paired test receipts, both measured native windows, relocated package
receipt and read-only proof are retained there.

Both independent reviewers accepted the two changes and rated visual
hierarchy and readability **3/4**. The shared style also covers the
optional hand-over checkbox. The native hand-over action, five-task
human repeat, fresh human composer approval, full suite on the updated
binary and frozen portability qualification were outside this check.

## 4 December checked-state contrast

The `c434a89` native capture revealed a pale checkmark on the pale fill
of **Less motion**. The Windows headless test reproduced 1.15:1 contrast
using the real control template. The shared Night chart palette now uses
the dark ground color for enabled checkmarks at rest, on hover and on
press. The palette gives 15.70:1 against the normal fill and 10.08:1
against the pressed fill. The existing focus outline and control behavior
are preserved. [Native baseline](2026-12-03-corrected-freeze-candidate.md#windows-package-and-genuine-history) · [Fluent 12.1.6 resources](https://github.com/AvaloniaUI/Avalonia/blob/12.1.6/src/Avalonia.Themes.Fluent/Accents/FluentControlResources.xaml)

On Windows the Release build passed. The focused test passed on the new
App and checked rest, keyboard focus, hover, press and normal toggle release.
All 41 affected App cases passed with zero failures or skips. Both
independent reviews accepted the scoped change. Both keyless routes
passed on the new App with 21 authored and 22 recorded events, 24 passing
rows, the exact approved words and the original Relate children gone.
The loaded App module had SHA-256
`33FE0A626FF0E330D792A5175632BD989B6EC78EA28A6850BA51B3D554C2A384`.

```powershell
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 -p:CopilotSkipCliDownload=true --nologo
& tests/Constellate.App.Tests/bin/Release/net10.0/Constellate.App.Tests.exe -method '*LessMotionCheckMarkContrastsWithItsFillWhileEnabled'
& tests/Constellate.App.Tests/bin/Release/net10.0/Constellate.App.Tests.exe -class Constellate.App.Tests.SurfaceMotionTests -class Constellate.App.Tests.DetailLevelPresentationTests -class Constellate.App.Tests.MemoryGraphTests -class Constellate.App.Tests.HandoverTests
```

The private receipts are under `.relate/d9-checkmark-20261204`. The
41-case XML SHA-256 is
`133F18D827228FAC22D3D360C413C5FCBE957290545A12D5004F74632D634BF9`.

### Windows participant viewer with the contrast repair

Clean `0449c1606902e8d233751c4ed24366583199f3f5` produced a native Windows
x64 kit with 669 files. Both relocated replays exited 0 for the authored
21-event preview and the recorded 22-event replay. The read-only query on
the cloned recorded `.rl` reproduced the accepted proof row. Both startup
checks preserved one workspace identity with zero Claude starts. The Relate
and Copilot notice checks passed five and 18 cases respectively.

The companion viewer used all ten packaged product assemblies. It read
the original 140 j11 events with one pending request at event 95. The
viewer was disconnected and read-only. Both headless keyboard routes
passed. The native render probe on isolated Windows desktops also passed
ten checks at each size, including view switching, rewind, one-step forward
and Less motion. Both viewer inventories and the original history kept
their hashes.

| Windows client | Checkboxes checked | Peak raster contrast before and after |
| --- | --- | --- |
| 1440×900 at scale 1 | Less motion, Show replaced | 1.14:1 → 13.78:1 in each |
| 1100×760 at scale 1 | Less motion, Show replaced | 1.14:1 → 13.78:1 in each |

Each after image had 22 mark pixels at or above 3:1 within the inner
checkbox sample. Each before image had zero. The full 1100×760 image
also shows the selected pass and approval text in the Inspector. The
private capture is `settled-minimum/native-memory.png` within the receipt
directory below.

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory .relate/native-checkmark-0449c16-20261204/kit
pwsh -NoProfile -File .relate/native-checkmark-0449c16-20261204/package/RecordedRehearsalChecks.ps1
python .relate/native-checkmark-0449c16-20261204/run_private_desktop.py
python .relate/native-checkmark-0449c16-20261204/verify_native_checks.py
pwsh -NoProfile -File .relate/native-checkmark-0449c16-20261204/02-recorded-keyboard-probe/Run-RecordedKeyboardProbe.ps1
```

The kit manifest SHA-256 is
`5FAB3C20DCC3224C8D3E7F7A9E85A0E8DC80335CD61F7BCD8F590A372B4EBF5D`.
The packaged App module SHA-256 is
`8F9426958444EE94529EE03D9192A8DAD3F93FD4E8352C401259944835B1DB37`.
The original j11 export SHA-256 is
`9B89DE1C518851F90C712F21FC65A89A9C066490CBF5FD4E199F73D712099820`.
Private receipts are under `.relate/native-checkmark-0449c16-20261204`.
The participant command verified the exact recording. The conditional
operator command verified all five pins and stopped at its missing-key
guard before creating workspace state. Calling the App parser directly
with the key removed returned `claude_bitdeer_route_invalid`. The guide
keeps the explicit guard so the operator receives the actionable message.
The participant guide uses this checked viewer. Human task observations,
physical keyboard input, final specification review, freeze selection and
frozen live execution remain open. The full Windows App suite and full
Linux qualification stay bound to their earlier `c434a89` inputs.
[Participant command](../acceptance/ui-ux-legend.md)

### Participant launch verification

The participant command runs `tools/release/Open-SavedHistoryReview.ps1`.
It verifies the pinned source binding, all 121 viewer files and the
original j11 export. It then runs the viewer's terminal verification
and checks that the 140 events came from the saved recording, with the
pending request at event 95 and composition unavailable. The normal
launch opens the disconnected viewer after those checks and leaves the
task answers out of its launch output.

`pwsh -NoProfile -File tools/release/Open-SavedHistoryReview.ps1 -VerifyOnly`
exited 0 on the actual Windows bundle. The exact script also verified a
copy in a path with spaces when invoked from outside that copy. Five
separate fixtures returned exit 1 before running the viewer. They
covered an extra file, an altered viewer runtime configuration, a
changed recording, a changed binding and a redirected directory.
Both independent reviews accepted the launch preflight.

The private test and receipts are under `.relate/participant-launch-20261204`.
The verification summary SHA-256 is
`97BA7F71E2233EBF607A82E71133A6DCD7932E21C3CCDA24B73A27752EAEE95D`.

The initial native launch revealed that the viewer's startup JSON could
give the participant a hint about the saved Waiting state. The launcher
now discards the normal viewer's stdout and retains stderr and the
original native exit status. A separate process fixture confirmed that
stderr and native exit 7 still reach the caller.

The corrected command opened the 1440×900, 96 DPI viewer on an inactive
Windows desktop and closed its owned window. The launcher and viewer
both exited 0 with empty stdout and stderr. The 121 viewer files, launcher
and private recording kept their hashes. Both reviewers accepted this
launch and close check. The receipt SHA-256 is
`4AFEBA1DAD89B32DF9117F4A9301DF79D4714FA3A717E8E7C780C498D367C690`.
The five participant tasks and physical Ctrl+3 remain open.

### Matching Linux x64 package on `0449c16`

The same clean source published a 648-file Linux x64 kit in the pinned
Ubuntu 24.04 native runner. The relocated kit passed both keyless replay
routes, five Relate notice checks and 18 Copilot notice checks. The helper
suite passed 124 checks. The native Linux Relate CLI read the same proof
row from the Windows-created `.rl` copy on a read-only mount. Its bytes
remained stable.

The 41 affected App cases passed using the ten exact published product
modules. The native Linux package manifest SHA-256 is
`9DE0FD5789FADB2B55990A72BF6F5B9E41069F3185BF0F265F0060FE443C0831`.
The App suite XML SHA-256 is
`C4D14F390C0D6A7857D3692F0AFCFA142AD001ABC4467FDB15B10F3CCEAD029D`.
The Windows-created replay snapshot SHA-256 is
`91E7E663F6845D30F80E19A1BB0C5E09D439EBEE6498B95CC4321EBD00990124`.

The native runner transcript and exact staged commands are under
`.relate/native-linux-0449c16-20261204`. This was affected App coverage
and package verification. Full current platform and participant acceptance
retain their own gates. The verified kits record `ReleaseReady: false`.
