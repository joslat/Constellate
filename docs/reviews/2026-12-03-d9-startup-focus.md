# Windows first-Tab focus repair

In two launches of the old 1100×760 DIP j11 viewer, Windows delivered
an initial Tab while the App had no focused control. The read-only
window stayed at the same history fence and showed no rail outline.
One subsequent pointer click established rail focus, and keyboard
navigation then worked. The older observer and captures are retained.
[Pointer-anchored route](2026-12-03-d9-keyboard-route.md)

`7b6032f71c9739fe74e936e60bc6b77243ff9580` gives the selected rail
button Tab-method focus when Tab or Shift+Tab arrives without a focused
child. The existing outline appears, and subsequent navigation follows
the ordinary order. The tunnel handler sets focus ahead of the
framework's Tab navigation, preserving the selected view and clock.

The two headless cases failed on the old App and on the first
bubble-handler prototype. The tunnel implementation passed both
cases and the other three keyboard continuity cases. The complete
affected run through the built xUnit executable passed all 46
KeyboardContinuity, DetailLevelPresentation, RecordedViews and Presence
cases. The build reported zero warnings and errors. One earlier VSTest
call treated its source option as a settings path, and the corrected
adapter attempt timed out reaching its test host. The direct runner
provided the before-and-after test results.

| Candidate verification | Observed result |
|---|---|
| Clean `Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory <kit>` | 668 payload files, exit 0. Manifest SHA256 `B924AB7B1746D58D8D0F8A72656CCC7338E17429FC90DF7F13C47F103B95636F`. |
| `Test-ReplayKit.ps1 -KitDirectory <relocated-kit> -ManifestSha256 <hash>` | Both keyless routes ran outside Git and exited 0. Authored 21 and recorded 22 each returned 24 rows and exact approval provenance. The kit stayed unchanged. |
| `Test-ReplayKitRelateNotice.ps1` and `Test-ReplayKitCliNotice.ps1` | Five Relate checks and 18 Copilot checks passed on the relocated kit. |
| Private viewer `verify <j11-export>` and native `show <j11-export>` | 140 events, pending proposal at fence 95, latest fence 140, four sessions, two heads and two checks. The native window closed with exit 0 as disconnected, read-only replay. |
| Relocated App `--verify-live-startup` with the [morning flags](../tracks/H-demo-and-submission.md#3-december-morning-rehearsal) | Bounded first open and reopen on the same workspace exited 0, ready and disposed, with stable workspace identity, zero CLI starts and roles, and no model call. |

The private viewer loaded the exact published App module, SHA256
`17D285D197ED7AD9808B14B7D4C5D85C68D36C68D20CB13B63141A5D4638752F`.
The retained desktop procedure began without clicking the rail. Tab
gave Workspace its visible focus outline, the next Tab focused
Timeline, and Enter opened it at the same 17:29:14 UTC clock. The
capture sequence and operator input are the native evidence. The two
frames measure the visible focus and clock, and the earlier
instrumented rail route separately records exact check selection.

Both independent reviewers accepted the exact source and bounded
artifact evidence. The earlier cold observation and the final captures
are retained under `.relate/d9-keyboard-route-20261203`.

| Evidence file | SHA256 |
|---|---|
| `cold-start/native-events.jsonl` | `24CF1EC9855462C919563168376C31AB021847062D3316ABA5391BD475F5C715` |
| `cold-start-after-tab.jpg` | `A3F836BA08D36090A75C16519671AECD662819BD2A9050A14EB29366904AA4AD` |
| `startup-repair/fixed-first-tab.jpg` | `FD90AFEA8BED1BC0C184CE9B5C41E859D4357A441B98431F0C3F921FBA76BB65` |
| `startup-repair/fixed-timeline-enter.jpg` | `A0E84D28AE95CE188E52BA0004738892CA6A0E95830D47A2EFF28D5DBF7690A5` |
| `startup-repair/affected.xml` | `F9D5AB5E22FB54D194D83AD05DA5EEA608183FCB9626B4DCB35BD29D5ABB4D3B` |

## Native reverse entry and Timeline steps

A fresh launch of the same published viewer opened the same digest-pinned
140-event recording. With only the top-level window focused, the first
Shift+Tab put the white focus outline on the selected Workspace button.
The second Shift+Tab moved it to Presence while Workspace remained
selected. Space opened Presence at 17:29:14 UTC. Tab and Enter returned
to Workspace and then opened Timeline at the same clock.

With Timeline focused, Left settled at 17:28:22 UTC and showed an earlier
read-only moment. Right restored the latest moment at 17:29:14 UTC. Those
timestamps map to events 139 and 140 in the pinned export. The Timeline
outline and the approved-rule conversation remained visible. The captures
before Left and after Right have the same SHA-256. This verifies reverse
entry and settled time navigation. The frames measure the 1442×901
captured window and give no additional motion-duration or DPI evidence.

Both independent reviewers verified the observations, the pinned App and
recording, and the normal window close. The viewer confirmed disconnected
read-only replay and exited 0. The App and recording hashes stayed the
same. Retained evidence is in `.relate/d9-reverse-entry-20261203`.

| Evidence file | SHA-256 |
|---|---|
| `native-observations.jsonl` | `D2CB7628F778EE648A94CF0CAB6F0FA9A1281CDAA3ABD2F0A172FFC6D3914CFE` |
| `02-first-shift-tab.jpg` | `FF0F36D1C4132415DDEDECABAE2B81FCDEC2D9886F6E0264814F2BF5C17AC4A3` |
| `03-second-shift-tab.jpg` | `9C176D38E972557DC8BA7B095E549E4B65BE6EAC69C9ACDE2B3E35457BB6E839` |
| `04-activate-presence.jpg` | `3CAF0F7ED46DE76055A20DA4C23A93738F064235C97EF30809C580E377CFB988` |
| `10-open-timeline.jpg` and `13-step-right.jpg` | `389F016B1D6F62A9DF4CA7B085CA0A7546F6E676793C5913E4E450E4447A4970` |
| `12-rewind-settled.jpg` | `AFF4B3C2351FC573FA06A626725697EE958724369410BA8285F234E136745982` |
| `closed.json` | `65966A0ECEC05F02C1DA91D8D0BFF02DD03BD4A52CEAA2EF0FCF1E75AEFD10B0` |

The requested Ctrl+4 produced no view change. The desktop attempt did
not trace the physical key and modifier delivery, so native number-row
shortcuts remain unverified. The D9 human repeat and actual Live recording
remain open. No model, composer approval or release action ran.
