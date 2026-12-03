# Independent Windows interaction review

Both reviewers rated **Controls and interaction 3/4** on the exact
current source `3f0c1a515ed73f3793b8c9e5bcebd8a5279d3592`.
They applied the existing three D9 checks.

| Check | Evidence considered |
|---|---|
| Clear control states and feedback | The current rail and Inspector retain the result, selected source and clock. The focus ring clears the checkbox label. Native motion, marker selection and controlled composer transitions cover the reviewed interactions. [Current Inspector](2026-12-03-retained-sentence-inspector.md) · [Shared focus and motion](2026-12-02-d9-takeover-evidence.md#shared-focus-and-timeline-motion) |
| Keyboard order and resizing | Current Tab, Enter and Shift+Tab kept the passing check and event 140 across all three views. Earlier native evidence covers cold entry, chart selection and diagonal resizing to 1100×760 with the Inspector retained. The number-row shortcut and additional resize routes remain unverified. [Current keyboard trace](2026-12-03-d9-keyboard-route.md#trace-on-the-current-3-december-candidate) · [Diagonal resize](2026-12-02-d9-takeover-evidence.md#desktop-diagonal-resize-and-focused-keyboard-input) |
| Truthful disabled, pending and unknown states | Controlled loss and restoration of the ledger preserved the draft. A lost check receipt stayed unconfirmed, and ordinary Send was confirmed only after its exact commit receipt became readable. The cases recorded one submission and no repost. The reviewers checked that the relevant recovery paths were preserved in the later source. [Automatic recovery](2026-12-02-d9-takeover-evidence.md#automatic-recovery-in-the-same-windows-window) · [Approval readback](2026-12-02-d9-takeover-evidence.md#rule-approval-readback-after-a-lost-reply) |

The rating covers the inspected controls and confirmed recovery cases.
The prior H15 recording supplies actual composer use within its accepted
scope. The current five-task usability walkthrough, fresh live composer
use and complete D9 assessment remain open.
[Accepted native H15 evidence](2026-11-30-native-joint-acceptance.md)

## Accessibility and resilience evidence

Both reviewers found usable evidence for the sampled focus, contrast
and recovery states. They left the category unrated because the
keyboard route from the initial replay through proposal, current
rule, Control and earlier-rule holders was still incomplete.

A subsequent keyboard-only trace on the same App confirmed a smaller
part of that route. Starting at the fresh viewer, Tab moved to the
Workspace rail. Keyboard traversal reached **History Waiting**, and
Enter opened it at 17:16:04. Shift+Tab reached **Inspect the recorded
proposal**. Enter opened the Inspector, where the pending proposal and
the current assumption appeared together. Two immediate accessibility
readbacks were empty. A later readback and screenshot confirmed the
Inspector, with the focused element unreported. The user stopped
desktop automation before any further keyboard action. The latest
approved rule, Control and earlier-rule holders remain unverified in
this end-to-end route.

The exact viewer was configured for 1100×760 and the captures measured
1102×761 including the window border. Evidence is under
`.relate/d9-retained-sentence-20261203/candidate-minimum-review`.
The focused proposal action frame `06-proposal-visible-focus.jpg` has
SHA-256 `822AB2C8284CCA236956430D311E7EEA5A08885DC77C31F6DE9731C7F69A0AA2`.
The resulting Inspector frame `09-current-view.jpg` has
SHA-256 `C0811677AE9B766C5C1BC6F25FC5DDE13B0ED8FFADFD7AB20C5816027A03C5D4`.
The initial verifier recorded the exact App and j11 input pins and a
disconnected, read-only replay. The user walkthrough remains open.

## Headless check after desktop automation stopped

The isolated probe used the exact published `3f0c1a5` App, the
digest-pinned genuine j11 recording and the headless Avalonia test
driver. The probe entered Waiting by keyboard, opened the recorded
proposal at event 95 and kept the earlier current rule as head.
The Inspector was visible, the composer stayed read-only, and focus
remained on a usable attached control after Enter. The next Tab moved
to a different usable control.

The Release test runner
`Constellate.App.Tests.exe -class Constellate.App.Tests.WaitingKeyboardProbe -xml result.xml`
exited 0 with one pass. The recording digest stayed stable.
The raw receipt, source and test XML are in
`.relate/d9-waiting-focus-headless-20261203`. The result XML SHA-256 is
`E61D5BEAC5E7FABC0F15D6A5413DF0407452DAC8F56A7C6177C898186C273E41`.
Both reviewers independently accepted the headless evidence.
Native focus immediately after opening the proposal remains
unverified. The full accessibility rating stays open.

## Headless approval and impact route

A second scripted headless route opened the proposal at event 95,
then moved by keyboard to Impact at event 107. The Workspace summary
showed the current importer rule as the recorded user-stated revision.
The earlier-rule action opened its Inspector with Importer and Proposer
identified as the two earlier-rule holders. The comparison action
showed Control's separate summary-format delivery and associated file.
The view reported the importer-rule receipt as unreported. The
Inspector and comparison stayed read-only throughout.

The test ran the same published App and original j11 bytes. The Release
runner exited 0 with one pass. App and recording digests matched the
retained pins. The second attempt's source, log and result are in
`.relate/d9-impact-keyboard-headless-20261203/attempt-2`, with result XML
SHA-256 `1EC133CF8E4EA44817F5CDC906D4C6E0B2FE80FDB9222177D264BA68FEB9B781`.
The initial xUnit analyzer failure in the private test harness remains
in the parent directory. The passing route establishes scripted
headless reachability, accepted by both independent reviewers.
Native keyboard review and the actual human walkthrough remain open.

## Native Impact and sentence focus

After the user handed back the Windows desktop, the same minimum-size
`3f0c1a5` viewer continued from the focused recorded proposal at Waiting
95. Tab reached History Impact. Enter kept keyboard focus on that control
at event 107 and the Inspector showed the exact rule attributed to the
user, the earlier-rule recipients Importer and Proposer, and the separate
comparison rule. The comparison still marked the importer-rule receipt
as unreported.

Tab and Enter on History Passing showed 24 rows with none missing at
event 140. Tab through the Inspector, Conversation and Memory tabs
reached **Inspect your exact sentence**. Enter opened the exact words
and observed author in the Inspector at the same 17:29:14 clock. The
focus ring and UI Automation focus moved to **Essential** in the
workspace header. This was a focus handoff defect after the button
was replaced. The replay and composer remained read-only.

The native screenshots are under `.relate/d9-native-impact-followup-20261203`.

| Capture | SHA-256 |
|---|---|
| `01-impact-enter.jpg` | `391FECE3234D4AB281E9B9D40D58E7815B2EDF8B420A0726E3F96AA2EFF460DA` |
| `02-passing-enter.jpg` | `A055A0B6FDFE24899519A892871B029C1ADEC4A9A6246D8BA2679730BB5DB1EA` |
| `03-sentence-focus-fallback.jpg` | `A7D670D3091A55F9A3F45FA43537CA5598EEA7F1616F48FC7E0C273C69117C05` |

The matching `03-sentence-focus-fallback.json` records both the exact
sentence and the focused `EssentialDetail` control. Its SHA-256 is
`1EBA96705CFEC56A1B96B161E67FB57EBA142D9850A6D4726F0281AC48572D8C`.

### Focus repair on main

Navigation now remembers whether a replaced button came from the Inspector.
When there is no usable replacement action or newly focused control, it
focuses the Inspector tab. The existing focus ring makes the destination
visible. Both independent reviewers accepted the source and narrow scope.

`Constellate.App.Tests.exe -class Constellate.App.Tests.KeyboardContinuityTests`
reproduced the focus failure in both the compact and graph presentations.
The paired runs used the same test assembly and the same runtime files
aside from `Constellate.App.dll`. Each baseline failure was at the assertion
for Inspector focus. The fix passed all six keyboard cases and all 38 cases
across KeyboardContinuity, WorkspaceStory, UsabilityRoundTwo and
DetailLevelPresentation. The Release build passed with zero warnings and
errors. The paired receipts also cover subsequent Tab, the Timeline
shortcut, and the read-only composer and retained draft.

| Result | Passed | Failed | XML SHA-256 |
|---|---:|---:|---|
| Published `3f0c1a5` | 4 | 2 | `EC66FA16E339AB66C37D8B0E09EB2D219C28DDA26E3D0B4336568BA4897627A2` |
| Fixed App, same class | 6 | 0 | `73C3D95DA48343FCAF4C2B6AE02E06CAF46C9F09B0C6A8BF8F14ADBDC1654862` |
| Fixed App, affected classes | 38 | 0 | `FA0E5F55C901BB5EACB291D9C59FB9B9AEC4C7A13ED0202B293FE648B5DA6676` |

Executable test receipts are in
`.relate/d9-native-impact-followup-20261203/attempt-1`. The published baseline
App and genuine j11 recording retained their SHA-256 pins. Desktop input was
interrupted after the native baseline. The fixed App has headless evidence;
candidate-native confirmation, the five-task human repeat and overall D9
assessment remain open.
