# Windows keyboard navigation in saved history

## Trace on the current 3 December candidate

The current private keyboard observer loaded the exact published App
from `3f0c1a5` and the unchanged 140-event j11 recording. It opened at
1100×760 with scale 1. The desktop capture session expired before the
first input. After reconnecting to the same window, the measured
client was 1933×1334 with scale 1. The following native input sequence
belongs to that resumed window. Earlier evidence covers the true
1100×760 route.

The first Tab from window-only focus reached Workspace. Tab and Enter
opened Timeline, then Memory. Two Shift+Tab presses and Enter
returned to Workspace. The controller trace confirms event 140 and
the same passing-check selection for all three view changes. The
accessibility capture showed the selected 24-row result in all three
views and the unchanged 17:29:14 replay clock. The observer closed
with exit 0 and recorded disconnected, read-only replay.

The requested Ctrl+3 produced no view change. The App received
`LeftCtrl`, `RightCtrl` and `V` with Control held. The physical key in
the trace was `V`, establishing that this automation attempt sent a
paste chord. The App never received the number-row key in that
attempt. The controlled shortcut regression passed in the full App
suite. Physical number-row behavior remains unverified.
[Exact Windows App suite](2026-12-03-windows-app-source-suite.md#current-retained-sentence-published-binary)

Evidence is in `.relate/d9-morning-keyboard-20261203`.

| Evidence | SHA-256 |
|---|---|
| Exact published App DLL | `B006BA56C1EBD1E973DFA9DB97C0FE89138F5A30280ABF165E79548DC6FEF083` |
| Private j11 input | `9B89DE1C518851F90C712F21FC65A89A9C066490CBF5FD4E199F73D712099820` |
| Native keyboard and state trace | `F36847EECB4ED001CEBD714480B2D62772F883A10C47325FBC2D1743503E9224` |
| Workspace return accessibility snapshot | `7B9020419EC8DFA8EE498B4A23EBA2F911373E6D447E2AF6BF7C7BB86AD7860D` |

Both independent reviewers accepted this bounded engineering evidence
for S05, S12 and S13. It records viewport, native input and state.
The human walkthrough and fresh live operator evidence remain open.

## Earlier minimum-size route

The private `Constellate.KeyboardProbe.exe` opened the genuine
140-event j11 recording read-only at 1100×760 DIP and 96 DPI. It used
the App from `6ef73ff`. Compared with that commit, the assessment source
at `138ffb5` differed only in startup argument and headless startup
report files.
The observer began on Workspace with the passing result selected.
This is desktop engineering evidence for S05, S12 and S13.

| Input | Observed result |
|---|---|
| Pointer focus on the selected Workspace button | The native window gave keyboard focus to the view rail. This is the entry condition for the measured sequence. |
| Tab, Enter, Tab, Enter | The visible rail outline moved to Timeline and then Memory. Each Enter opened the focused view. The Inspector kept the 24-row passing check and exact human sentence, and the clock stayed at event 140. |
| Shift+Tab twice, then Enter | Focus moved back through Timeline to Workspace. Opening Workspace preserved the passing check, Inspector and clock. |
| Timeline, then Tab through Essential and Full detail | Enter selected Full detail with focus still on that button. Tab continued through Less motion, Review hand-over, Only replaced deliveries and All deliveries before entering the chart. |
| Down, then Enter with chart focus | The white outline moved from the human-word mark to the earlier rule. Enter opened that rule in the Inspector at event 140 and displayed its agent-inferred basis. This deliberately changed the selection from the passing check to the earlier rule. |

The native event log confirms actual Tab and Shift+Tab, the three view
changes, preserved selected check at fence 140 through all three, and
the later chart selection. The observer records focused keys from a
fixed subset, so Enter and Down are evidenced by the desktop actions
and their observed outcomes in the window. One early capture returned
`IGraphicsCaptureItemInterop.CreateForMonitor` with `0x80070057`.
Refreshing the same window's state restored capture. The startup-only
focus sequence was inconclusive before the pointer focus anchor.

The observer recorded a normally closed window, exit 0, disconnected
replay and disabled composition. No live workspace, model or human
acceptance task ran. Initial keyboard entry and desktop number-row
shortcuts remain unverified. The earlier mismatched Ctrl+3 event and
the pending human review retain their original dispositions.
[Prior keyboard evidence](2026-12-02-d9-takeover-evidence.md#desktop-diagonal-resize-and-focused-keyboard-input)
The later [startup focus repair](2026-12-03-d9-startup-focus.md) addresses
keyboard entry when the window first has no focused control.

Both independent reviewers reproduced the source binding and checked
the six captures against the native log. They accepted the bounded
evidence for S05, S12 and S13. The rail sequence covers retaining an
existing selection. Focus traversal across the motion, hand-over and
delivery controls supplies reachability evidence for those controls.

| Evidence in ignored `.relate/d9-keyboard-route-20261203` | SHA256 |
|---|---|
| `native-events.jsonl` | `A497D516B918B970022AD0522859992BEE1A612E6823697B56B3F8CB21471C71` |
| `timeline-rail-focus.jpg` | `C443D5CD9A6CCB21EE9D7E9A6471235B112A0432F1860D14A500CCF0DAA20A53` |
| `memory-rail-focus.jpg` | `0F6B002C2916BA7FC7C1C9761EC11671C4A8749EE05AEB86CC976E20799C40DD` |
| `workspace-rail-focus.jpg` | `9C9876720AA50D151FB0ACF9477730B380885B1AB2B0DCECEEC8434F77BC251E` |
| `timeline-marker-entry.jpg` | `D6FEFE6150E58C7B12F121A65CC78E2C025EEBA89EE1EDA86313AD3A2326B2EF` |
| `timeline-marker-next.jpg` | `58AD3A3DAB18D2D973704DE2F952153423528A0AFDC5A40D2CCED9E4C623DF28` |
| `timeline-earlier-rule-inspector.jpg` | `FA71D7A4A911EB7C932C6CC9FDBFB86B9266BC8216776535253C75F8D3A866F8` |

App SHA256
`5302C9C1BFBD1E2937FC64497E0C9CCCAC31C3B8D0CE7C3E2B07AD5DC3B2A045`.
j11 export SHA256
`9B89DE1C518851F90C712F21FC65A89A9C066490CBF5FD4E199F73D712099820`.

```powershell
$env:CONSTELLATE_UI_DIAGNOSTICS = 'minimum'
$probe = (Resolve-Path .relate/d9-approval-ack/keyboard/bin/Release/net10.0/Constellate.KeyboardProbe.exe).Path
$history = (Resolve-Path .relate/takeover-20261202/j11-canonical-private.json).Path
& $probe $history <fresh-absolute-evidence-path>
```
