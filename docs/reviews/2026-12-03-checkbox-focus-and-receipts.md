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
A fresh native render of the repair and the human D9 walkthrough remain open.
The pinned `c434a89` participant package retains its existing evidence.
