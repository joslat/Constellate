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

## View, panel and control transitions

The first ready view, view switches, Inspector, pending-input banner and
passing-result shortcut use the frame's 120 ms fade. Timeline marks and
Workspace selection keep the 180 ms easing. Outgoing surfaces stop
receiving mouse and keyboard input as soon as they start fading. If
rebuilding a departing view removes its focused row, focus moves to the
active view rail. A quick return cancels the outgoing transition. **Less
motion** immediately settles any active fade.

An explicit replay step and an on-time canonical advance on the healthy
live feed can animate. A scrub, jump, scope change, late applied batch
or reconnect goes directly to the resulting state. Pending and passing
labels reflect the selected clock during departure. The startup fade
begins with the ready window. The pre-window loading path has no motion.

The Release build exited 0 with zero warnings and errors. Four App test
classes ran 34 cases with zero failures or skips, including the three
focused surface-motion cases. They observed intermediate opacity,
departure input gating, focus transfer from a rebuilt Memory row,
rapid re-entry, reduced motion, and controlled live/replay timing.
Both reviewers accepted the focused source changes. Private receipt
`.relate/d9-surface-motion-20261203/app-timing.xml` has SHA-256
`56F026E4A881FB3244D185C3BD39B992DE817CF7C4C4EFED461D7CF4F070854B`.
The tests were headless. Current native feel, independent usability and
full D9 assessment remain open.

### Packaged Windows motion candidate

Clean `9dca6e8` built a 669-file Windows x64 rehearsal kit. The App
SHA-256 is `1B2A1F83F237EBE744FB4799594FA50EC5FAF9D38291EC3F3FE8C6F4DD79D9DC`.
The manifest SHA-256 is `1A9835B4FA3C4E5D61EB71613C2845ADFC7F11B0A4A841BD7670A12D857E1A89`.
The same 34 selected App tests passed with all ten packaged product
assemblies and pinned Relate. The test stage pins stayed stable.
The exact-stage XML SHA-256 is `53B8C8865237F15F0F69928A796EE9D4F0B63C1EC220AF5EDD1A6B76F0F9F447`.

Both relocated keyless routes passed, applying 21 authored and 22 curated
recorded events. The five Relate and 18 Copilot notice checks passed.
First open and reopen verified the same workspace identity with zero
model calls. The new binary returned the same read-only Relate proof from
the unchanged recorded clone. The read-only companion uses the ten exact
packaged assemblies and verified the genuine j11 export through event 140.
It is ready for the participant walkthrough. Native motion and the actual
human result remain open. Receipts are in `.relate/d9-surface-motion-20261203`.
[Participant launch](../acceptance/ui-ux-legend.md)

## Interactive startup window

The desktop now shows **Opening workspace…** or **Loading recording…**
while the original preparation runs. The static opening window gives
keyboard focus to Cancel and keeps the ready dashboard unavailable until
validation succeeds. Space, Escape and window Close use the same close
path. After a successful handoff the ready view uses its existing fade.
The startup shell initializes Avalonia only on interactive paths. Invalid
arguments and headless verification retain their existing behavior.

Preparation starts once after the opening window opens. The STA shows the
prepared dashboard before retiring the opening window. A close before
readiness cancels the original preparation and prevents a late dashboard.
Desktop exit closes any still-open ready window, joins its connection
shutdown, and waits for the original workspace owner. Exit 130 requires
confirmed cancellation. A known cleanup failure returns 1.

The initial native Windows source build opened a window titled Constellate,
then reached the read-only authored replay. Closing the app through its
own Close control left no matching App or replay process. The window
list and accessibility tree established the handoff. The desktop capture
was occluded, so the native check supplies no visual rating. The keyboard
and abnormal-exit refinements then passed the final controlled run, with
33 App cases, zero failures or skips, and a clean Release build. Both
independent reviews accepted the scoped changes.

```powershell
& ./tests/Constellate.App.Tests/bin/Release/net10.0/Constellate.App.Tests.exe -class 'Constellate.App.Tests.DesktopOpeningTests' -class 'Constellate.App.Tests.LiveLaunchTests' -class 'Constellate.App.Tests.ReplayStartupCleanupTests' -xml .relate/d9-interactive-startup-20261203/desktop-startup-verified.xml
```

The final XML SHA-256 is `DB9DB7BBFA2987ED5517B699D2C3A90D71861ED7BBC8F2C62C71B3837F70935F`.
Private receipts are in `.relate/d9-interactive-startup-20261203`.
The new live dashboard still needs candidate-native verification and
the independent human walkthrough. No model ran.

### Live startup failure details

The first native Copilot launch in the [hand-over preview](#native-windows-copilot-to-claude-preview)
ended with a generic failure. When live startup reports a known failure
stage, the opening window now names that stage once the original cleanup
settles. It adds a warning if cleanup remains unconfirmed. The focused
Close control keeps the failure exit code. The terminal reports the fixed
stage, operation and error category. Both surfaces use fixed labels.

The two headless preparation-failure cases reproduced the generic message
before the fix. They use real Relate and a controlled coding harness that
fails preparation, with both confirmed and unconfirmed cleanup. They
check four recorded close receipts, safe wording, the Close label and
exit 1. After the fix the initial four-class run passed 42 cases with zero
failures or skips. It selected `DesktopOpeningTests`, `DesktopWorkspacesTests`,
`LiveLaunchTests` and `ReplayStartupCleanupTests` with `dotnet test` and
the pinned Relate 1.0.1 Windows executable.

The separate native Windows check used isolated workspaces with an invalid
identity. The retained `ddd4231` App showed only **Workspace unavailable**.
The final source build showed **Workspace unavailable. Workspace storage
preparation did not finish.** and logged
`Store (WorkspaceStorage / InvalidData)`. Both focused **Close**, exited 1
after Enter, and left the original identity unchanged, no store, and the
workspace lease available. The error occurs before Relate and the coding
harness start. This fixture ran no models. The later `e662b83`
comparison reproduced a Copilot preparation failure by omitting
`PATHEXT` and verified headless preparation with it present.
[Copilot startup comparison](2026-11-16-sdk-existing-login.md#4-december-windows-copilot-preparation)

The independent correctness review accepted the direct and managed open
paths, cleanup and exit behavior. The design review requested broader
wording for Store, Host and Ledger because each stage contains multiple
operations. The final wording passed that review and all ten opening tests
with zero failures or skips. Private receipts are
under `.relate/native-opening-failure-20261204`. `red.trx` records the two
original failures, `green.trx` the four-class run, and `green-final.trx`
the final opening tests. The controlled native runs used
`Observe-StorageFailure.ps1 -Profile baseline` and `-Profile final` from
that same directory.

### Packaged Windows startup candidate

Clean `353042d` produced the current 669-file Windows rehearsal kit.
The manifest SHA-256 is `0EF09B2F99076270ADF23A24403CEBDA058F07664DB6255FBB80447578B09227`.
The App SHA-256 is `36590CF1D3D225190E6EED288CE2AA4E481B97B479491B2DB4ACD82AE836B706`.
Both relocated keyless replays, five Relate notice checks, 18 Copilot notice
checks, and the direct read-only checkpoint query passed. Bounded first
open and reopen kept one workspace identity and recorded zero model calls.
The exact packaged product assemblies passed all 67 selected startup,
keyboard, motion and presentation cases with stable pins. That XML has
SHA-256 `A02AA7CDC9ABBBFE19618CCE02534F9180ABC77DAE2BCA7D56BB6897B73A1DEB`.
The companion viewer uses the ten exact packaged product assemblies and
verified the original j11 export at event 140. It is the prepared input for
the human walkthrough. [Participant launch](../acceptance/ui-ux-legend.md)

### Native j11 at both Windows sizes

The `353042d` companion opened the genuine saved history at measured
client sizes 1100×760 and 1440×900 DIP, both at scale 1. Cold Tab reached
the Workspace rail. **Inspect result** placed focus on the Inspector and
opened “The importer must save each row and its checkpoint together.”
Both routes switched among Workspace, Timeline and Memory with that
sentence and event 140 retained. The 1100×760 route also toggled **Less
motion**. Both windows closed with exit 0 and unchanged history.

At 1440×900, the Timeline stepped 95 → 94 → 95. The pending-input banner
departed on rewind and returned on the forward step. On return from
Memory, its outgoing controls were disabled before they disappeared.
The App configures a 120 ms fade. Controlled tests verified intermediate
and settled states. The native route records the visible states and uses
the saved history in read-only mode.

The automation bridge did not deliver the number-row chord. An isolated
diagnostic build received Ctrl+V for the requested Ctrl+3 and received a
normal Tab. Physical number-row verification, the five-task human
walkthrough, and the fresh live composer run remain open. The combined
private receipt is `native-history-both-sizes.json`, SHA-256
`66455FF34983EC69E8B3823F21D1E7ECECE2BEEDA8976D4F9B417EEBC409A438`.
The native receipts and diagnostic are in
`.relate/d9-interactive-startup-20261203`. An independent check rehashed
the viewer, App and input recording and reconciled both exits.

### Minimum-size keyboard route through proposal and Control

A fresh `353042d` viewer opened the genuine j11 recording with the same
1100×760 client preset. Tab reached the Workspace rail and history clock.
At Waiting, reverse traversal reached **Inspect the recorded proposal**.
Enter kept focus on the action, and the Inspector showed the pending
proposal and the earlier assumption separately at event 95. The next
Tab moved to the clock.

At Impact, event 107, the Workspace showed the current human sentence.
Keyboard activation of **Inspect earlier instruction** showed the
superseded assumption, the Importer, `ImportBatch.cs` and the Proposer.
Focus recovered to **Essential** and the next Tab continued. Through
**Show recorded connections** and **Explain exporter**, the keyboard
route reached the Control session, its separate summary rule and
`SummaryExport.cs`. The Inspector marked the importer-rule receipt as
unreported. This is native read-only engineering evidence for the core
review tasks. The independent participant walkthrough is still open.

The same route found a separate hand-over focus defect. The sheet opened
with focus behind it on **Review hand-over**. The next Tab went to
**Explain exporter** before reaching **Close**. Closing returned focus
to the window, and a new Tab was needed to reach the Workspace rail.
The read-only sheet reported no hand-over request at the selected clock.
It exposed no Start action. The viewer closed with exit 0 and stable
history. The keyboard trace has SHA-256
`9A9B80EFDA35CE1CF9A34E855D619553D4824DEF8354B89FC0314141C3DB6036`
under `.relate/d9-interactive-startup-20261203/native-history-minimum-accessibility`.

### Hand-over sheet focus and motion

The sheet in `543c614` takes focus on **Close** when opened from Review.
Tab and Shift+Tab stay within the sheet. Escape and Close restore the
trigger. While focus is inside, the window's history and view shortcuts
leave the underlying review context alone. The sheet uses the shared
120 ms fade. Closing disables input and invalidates the visible action
immediately. **Less motion** settles the sheet. In owned live use, the
separate Start action retains its existing authority and exact-note guards.

The new controlled case failed at initial focus on the old source. Early
retries exposed headless sampling limits. The key driver drained the exit
timer before the test could sample departure. The final test asserts the
configured transition and checks disabled input before the timer settles.
The focused source run passed all ten keyboard and motion cases. A clean
669-file kit then passed all **32** affected Handover, recording, keyboard
and motion cases with 118 stable pins. The source and test reviews passed.
The packaged suite XML SHA-256 is
`0CF7467A08870C458CAF43D0069A18A8D4F567526A27697AC0B490CC38D1245E`.

The packaged native viewer at 1100×760 and scale 1 confirmed **Review →
Close**, both Tab directions, Left retaining event 107, and both Escape
and Close returning to Review. The sheet reported no hand-over request at
that event and gave no Start action. The read-only viewer closed with exit
0 and unchanged history. The trace SHA-256 is
`2BEB6276490481796933C768CFA58912BDB44F2CC3975CD9CA466FDE52BA64DE`.
Packaged and native receipts are under `.relate/d9-handover-focus-20261203`.
The later headless preview verifies actual Copilot source eligibility.
Human Start remains open.

### 4 December hand-over readiness in a live preview

Start previously appeared enabled while the selected source still had a
pending observation receipt. The owner would then reject the request. The
sheet now uses the same source check as the owner and Host. The fixed
header explains why Start is unavailable while the body scrolls.

On Windows x64 the new headless regression reproduced the enabled button
on the previous source (`Assert.False`, actual `True`). The fixed
source passed with a controlled Copilot donor, the production Git and
Relate paths, and the installed Claude Code 2.1.334 executable configured
as the fresh destination. With a pending receipt, Start stayed disabled
and the explanation stayed visible at the end of the scroll. After the
fixture drained the receipt, **Refresh preview** enabled Start and
cleared the explanation. Closing the sheet left the ledger clock unchanged
with no preparation, hand-over request, recipient launch or model call.
The test's separate `claude --version` verification used no model.

```powershell
pwsh -NoProfile -File .relate/d9-handover-source-readiness-20261204/Run-InstalledPreview.ps1
```

The private runner changes only the controlled fixture's configured
executable path. It uses the source-built App SHA-256
`2DBE10CECFA324D59F3AEAC4C109E0292623FD01E7920589D958C5BE946D1C80`.
The failed original and passing installed-executable TRX SHA-256 values
are `E1429E502037E99BD830CEE8A6497E4B6CCC32989E5FF6C51640E8E53AFF417A`
and `E2CE15F5EADF7DBEEF862AB9D7DEB24BCF2CEFC1B67EEFC6F9C276BD9B2B2532`.
Correctness review accepted the shared source gate. Design review moved
the explanation into the fixed header and verified the revision. The
packaged participant viewer still uses `850b624`. S09 still needs an
actual task-bearing hand-over with a human Start. The actual idle source
preview is recorded below.

The first wider source run on the earlier layout revision recorded 62
passes and two failures in `green.log`. One startup case failed before
creating the controlled coding owner and passed when repeated. The
docking case twice sampled after the short entry motion had nearly or
entirely completed. The test now observes the six-pixel assignment as
it happens, then checks the existing exit, disabled input, settled
position and Less Motion behavior. Both reviewers accepted the test
change. The production motion stays at 120 ms.

A full output copy hit the Windows disk limit. After reclaiming space
from generated dependency files, a compile-only retry reused the
existing runtime. The final Windows run passed all nine selected tests,
covering the motion suite, both earlier failure cases and the configured
handover preview. The installed App hash matched. The complete 64-case
set and native desktop pacing were outside this repeat.

```powershell
pwsh -NoProfile -File .relate/d9-handover-source-readiness-20261204/Run-FocusedRepeat.ps1
```

The original console log and the final focused TRX SHA-256 values are
`6BD8CC105EC78BB9FA19D3FBB0A2DFC8BD23D770D079393F7B2BA728CF9C11A1`
and `21A66C1F60EC11A3CF8A465A379826FB4814EAF941674963AB34F363D564186F`.

### Actual owned Copilot hand-over preview

One Windows headless test passed in 39 seconds with the production
workspace coordinator, real Git and Relate, and the signed-in Copilot SDK.
It used a fresh Git fixture and the product assemblies and native Copilot
assets from Windows kit `ddd4231`. All 113 staged files kept their
package hashes. The managed Copilot SDK assembly also matched the kit.
Claude Code was configured through the verified local executable path.

At event 42, four idle Copilot sessions had confirmed start receipts and
were eligible. Review showed the configured Claude destination with Start
enabled. Closing the preview preserved event 42. The test made no
handover request, launched no recipient and made no model call. After
shutdown, a read-only query returned 52 events, including four applied
Copilot starts and four applied ends, with zero hand-over requests. The
closed store hashes stayed unchanged during the query. The test owner,
observed Copilot runtime and observed Relate process had all exited.

```powershell
pwsh -NoProfile -File .relate/s09-real-copilot-preview-20261204/Run-RealPreview.ps1
pwsh -NoProfile -File .relate/s09-real-copilot-preview-20261204/Verify-ClosedLedger.ps1
```

Both commands returned exit 0. Two independent reviews accepted the
observed scope. The private receipt `preview.trx` has SHA-256
`FC3B2B5FDA87CB0DDCF70A10570DE35AC56C23286E778BE6F71204EA5A76D65F`.
The headless capture `configured-preview.png` has SHA-256
`4FDB25259B7BE04510CD9A4644ABC48B5192F993377C02B3D3CD722028F3A6AD`.
Human Start, a task-bearing transfer and native participant acceptance
remain open. D9 remains unscored.

#### Native Windows Copilot-to-Claude preview

The full `ddd4231` Windows apphost first stayed on **Opening workspace…**
from its C: kit path. Closing returned exit 1 with a generic startup or
desktop-lifetime error. A read-only query found 26 retained events,
four applied Copilot starts and ends, and zero hand-over requests. The
Git checkout and all 689 package files stayed unchanged. Separate
headless startup diagnostics using the packaged App files succeeded
from paths both with and without spaces. All four contexts reached
Complete. The original native startup failure remains unexplained.

A fresh run from a byte-identical D: kit opened the native workspace
with normal signed-in Copilot SDK metadata and the pinned local Claude
Code destination. Keyboard input opened **Review hand-over**. The
native accessibility tree showed Start disabled while it loaded and
enabled when the clean Git preview and configured destination were
ready. Close held focus. Escape disabled the outgoing controls, then
the sheet disappeared and focus returned to Review. The clock stayed
at event 42 throughout.

Both App children and the apphost exited. The positive run returned
exit 0 and no stderr. A read-only query confirmed 48 events in its
closed Relate store, with four paired Copilot starts and ends, zero
hand-over requests and zero Claude starts. The closed store kept its
hashes. The first query verification attempt failed and the repeated
query passed. Both independent reviewers accepted the native preview
within its observed scope.

```powershell
pwsh -NoProfile -File .relate/s09-native-copilot-preview-20261204/Open-NativePreview.ps1 -NoSpaces
pwsh -NoProfile -File .relate/s09-native-copilot-preview-20261204/Verify-ClosedNativePreview.ps1 -NoSpaces
```

The private successful `closed-ledger.json` SHA-256 is
`FE11BB1C5EF7009C22E116E7F318A54CF4F64F4D8024411254B64CB76C115C62`.
No model ran. A task-bearing donor, human Start, actual transfer and
the participant review remain open.

### Current Windows hand-over consent preview

The exact `e662b83` Windows App opened from a disposable Git checkout
with four real, idle Copilot roles and the pinned Claude Code 2.1.334
destination configured for context and current rule reads. In **Timeline**
→ **Review hand-over**, the live preview showed the named Git branch,
exact commit and the current `proof.output` rule. The clean checkout
made **Hand over to Claude Code** available.

The probe created one controlled untracked file in its scratch checkout
and chose **Refresh preview**. The sheet showed uncommitted changes and
disabled the hand-over control. Checking **Explicitly allow these
uncommitted changes for this action** enabled it. Clearing the checkbox
disabled it again. Closing the sheet preserved the original clock and
request state. The checked Git bytes and original commit were unchanged
by the App.

The native probe and closed-store query both exited 0. The read-only
query found 48 canonical events, including four matched Copilot starts
and ends, zero hand-over requests, zero Claude recipient starts and
zero model turns. Both the original store and copied snapshot retained
their hashes. The native window, its workspace and Relate all closed.

The separate operator launcher passed its model-free, headless preflight
with all 696 kit files and the same seed commit. It uses a clean checkout
and preserves Windows `PATHEXT` for Copilot preparation.
[Operator preview steps](../acceptance/freeze-rehearsal.md#inspect-the-native-hand-over-preview)

```powershell
$review = 'D:/Constellate/runs/Constellate-D9-Handover-E662B83-20261204'
dotnet build "$review/probe/Probe.csproj" -c Release --nologo -p:NuGetAudit=false
python "$review/Verify-NativeHandoverConsent-Final.py"
pwsh -NoProfile -File "$review/Verify-ClosedHandoverPreview.ps1"
pwsh -NoProfile -File "$review/Open-Handover-Preview.ps1" -VerifyStartup
```

| Private receipt | SHA-256 |
| --- | --- |
| Final native preview and image pins | `9C4516932D7B01F2AA7AAA6ADCBAC2FE8D56DB52F8711481CF2ED6A3922DE161` |
| Closed Relate verification | `E785CA45B3F5FD7F1AF7E340BB1CD9766E7AE863496E294FF27DA657E535A33B` |
| Separate launcher headless preflight | `BACA0625DCFFF8FD53010D5DEEC03F64BDB01E6DDCA49F8F7253ACB7598EE04D` |

The earlier probes remain retained. **Review hand-over** is available
from Timeline in this fixture. The first Timeline probe captured the
three consent states and timed out while checking a detached control.
The final probe checked the current visible tree and observed closure.
Both independent reviewers accepted the scoped preview. Input was
programmatic on an inactive desktop. At the default size the
note editor needs a scroll. The status text refers to **Start**, and
the visible action reads **Hand over to Claude Code**. The actual
task-bearing donor, human Start and native transfer remain open.

### Clean Copilot source task for live hand-over

The prepared consent-preview checkout imports `proof.output`. The App's
checkpoint generation requires zero pre-existing decisions. A separate
Windows launcher now opens a disposable main checkout with a real commit,
one tracked README, no Git remote, and no prior `.mind` or Relate data.
It uses the same 696-file `e662b83` App, the installed Copilot profile
and the pinned Claude Code 2.1.334 recipient. The operator opens this
workspace only for the live run.

The headless preflight made a separate Git copy. It verified startup and
observed completed disposal. A read-only query on a clone of its closed
Relate store found 46 canonical events, comprising 38 harness observations,
four applied starts and four applied ends. All four Copilot sessions had
`WORKS_ON` links to `resume-import`. The evidence contained zero decisions,
model turns or hand-over requests. The original preflight store and the
query snapshot kept their hashes, and the operator workspace stayed empty
of Constellate data. The final audit checked the case-sensitive role names
and allowed only the three observed startup event kinds.

```powershell
$fixture = 'D:/Constellate/runs/Constellate-D9-Handover-Donor-20261204'
pwsh -NoProfile -File "$fixture/Open-Handover-Donor.ps1" -VerifyStartup
pwsh -NoProfile -File "$fixture/Verify-ClosedDonorPreflight.ps1"
```

| Verification input | SHA-256 or Git ID |
| --- | --- |
| Seed commit | `287178bfa414ec16a5736ac155141fe5566dbddb` |
| Launcher SHA-256 | `A96933AF18180A0FD76C3EBDA8058C6AAE24EAF99BBB4E5E1792FBB1D5C4F6BA` |
| Startup report SHA-256 | `C022193A21E6C402CA1678053B3CDC72F61F64E6F7B12512B8CE4B776FB804C1` |
| Read-only audit SHA-256 | `FDD50EBAFA3968D7E1A0AEAB72E60A6D5DFD4B66C1BF9FA13EBED1E76FC9F01E` |

Both independent reviewers accepted the startup evidence for S09. In a
separate run, the participant viewer reverified all 121 bound files
and all 140 genuine events and prepared a blank observation sheet. The
source task still needs a real Copilot response and file receipt in the
original window. Human Start, actual recipient delivery, the five-task
participant review and physical Ctrl+3 remain open.
[Operator steps](../acceptance/freeze-rehearsal.md#prepare-the-source-task-for-a-live-hand-over)

### Presence allowance card focus

On `543c614` at 1440×900 and scale 1, keyboard Enter on the Codex card
opened its allowance details but sent focus to the window. The updated
Presence test reproduced that failure. `6648b4f` restores the matching
Presence button when its replacement is attached and no other usable
control has taken focus. The unchanged-tick fast path stays in use.

On the clean `6648b4f` kit, Enter kept focus on the rebuilt Codex card.
The next Tab reached **Open workspace**. Enter returned to the exact
selected sentence and event 140. The native Presence route showed three
supported readers and one loaded workspace. Claude Code had four observed
starts and four ends. Current activity, attachment and live account
figures were unreported in this history. Positive same-account allowance
verification remains open. The 1440×900, scale-1 viewer closed with exit 0
and unchanged history.

All **30** selected Presence, motion and keyboard cases passed on the
packaged App with 118 stable pins. Both relocated keyless routes, 23
notice checks, bounded startup and reopen, and the direct Relate query
also passed. The 669-file manifest SHA-256 is
`EE519C63F15BCFA412C087C566721D1B050B0DB55A130C453DFCA7FD36AD9518`.
The App SHA-256 is `969C6C27007E0E18904109FE66D9451F74496C5D5BEC53F27C8CEFE56A198BA7`.
The focused suite XML SHA-256 is
`37681B0D21A274FA37730429139D10C9FC860E42E6E92A0B9EAC8CB0501E3B7E`.
The native after trace SHA-256 is
`DEAB5EA731F085D5BA903F5ADC856D2B78BFD755D347F990A18EAF8A23E63DC7`.
Current receipts are under `.relate/d9-presence-focus-20261203`. The
earlier failed native focus trace and failed test are under
`.relate/d9-handover-focus-20261203/native-history-default-presence`.

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory .relate/d9-presence-focus-20261203/kit
pwsh -NoProfile -File .relate/d9-handover-focus-20261203/Run-ExactSheetCases.ps1
pwsh -NoProfile -File .relate/d9-presence-focus-20261203/Run-ExactPresenceCases.ps1
```

The 32-case run used the hand-over commit. The current kit ran the
30-case scope. Full final-suite, actual human and platform verification
retain their own gates. No model ran during these checks.

## Accessibility and resilience evidence

Both reviewers rated **Accessibility and resilience 3/4** on `543c614`
and carried the rating forward after independently checking the native
Presence repair and exact scoped results on `6648b4f`.

| Criterion | Reviewed evidence |
|---|---|
| Keyboard and visible focus | Native keyboard reaches Waiting, the approved rule, both earlier-rule holders, Control and the passing result's exact sentence. Hand-over receives and restores focus. The Presence card retains focus and the Workspace return keeps the exact sentence and clock. Earlier-rule inspection still traverses through Essential. |
| Legibility beyond color | Results and evidence have supporting text and distinct glyphs. Retained Full Detail samples measured an outline contrast of 15.70:1 and text contrasts of 5.88–15.70:1. Focus clears the Less motion label. The focus repairs preserve those sampled styles. |
| Loading, unavailable and failed states | Startup offers Cancel. The controlled outage preserved the draft and prior result and resumed in the same window. The unconfirmed check and the approval readback kept uncertainty visible and avoided a repost. |

The number-row shortcut, broader assistive-technology and display-scale
testing, and live keyboard traversal still have limits. The category
rating covers the inspected evidence. The overall D9 score and actual
five-task user repeat remain open.
[Contrast evidence](2026-12-02-d9-takeover-evidence.md#settled-full-detail-contrast) ·
[Recovery evidence](2026-12-02-d9-takeover-evidence.md#automatic-recovery-in-the-same-windows-window)

### 4 December native canvas accessibility

On the pinned `0449c16` Windows viewer, Windows UI Automation exposed all
four icon-only navigation controls by name. The Collapse control became
Expand and retained focus after the transition. Workspace, Timeline,
Memory Graph and the Workspace return kept the same recorded sentence and
event 140. Graph zoom, Fit graph, and the separate Node and Relationship
legends also appeared in the native accessibility tree.

Neither custom canvas appeared as an accessibility control. Selecting the
recorded words on Timeline left Windows reporting focus on the unnamed
scrolling pane. The two canvases already had accessible names and keyboard
help, and both inherited Avalonia's peer for non-interactive controls.
Each now supplies a standard `ControlAutomationPeer` so those properties
reach assistive clients. This is a targeted repair for the observed native
control exposure failure. Both independent reviewers accepted the scope.
[Avalonia peer API](https://docs.avaloniaui.net/api/avalonia/automation/peers/controlautomationpeer)

Both new headless cases failed on the old source at `IsControlElement`.
After the repair, 39 affected keyboard, recorded-view, Memory Graph and
motion cases passed on Windows. The new cases check the name, help,
control/content roles, focusability and focus.

Clean `850b624` built a Windows replay-only kit with manifest SHA-256
`BBFFC2BE2FAAED603A1D7716615FC8FE102282441DF3D190D815033B325CA932`.
Both keyless replays passed. The participant viewer reuses the verified
read-only host and loads the exact ten Constellate assemblies from that
kit. It verified the original 140-event export with one pending proposal at
event 95. The standard-size native Timeline and Memory Graph each exposed
their name, keyboard help and actual focus. Down moved the focus marker in
Timeline and selected the next rule in Memory with event 140 preserved.
The native candidate opened and closed with exit 0.

The participant launcher now pins this viewer, with binding SHA-256
`8B4EDD6C95D3BBD768C7944112BD4FB13B8B3B320BFC5C7A257D29C7152F4B1B`.
`pwsh -NoProfile -File ./tools/release/Open-SavedHistoryReview.ps1 -VerifyOnly`
passed from the repository and from a copy in a path with spaces. The
altered binding, changed assembly, extra file and changed recording each
exited 1 before launching the viewer. All 121 original viewer files and
the history kept their hashes. The normal launcher started the verified
viewer. The operator stopped computer use while that instance was open.

The four saved native tree captures and focused tests cover Windows
accessibility exposure. Screen-reader audio, the physical number-row
shortcut and the five-task human walkthrough require separate evidence.
Private receipts are under `.relate/d9-accessibility-tree-20261204`.

Native Linux x64 passed the same 39 cases, including both new canvas tests,
with .NET SDK 10.0.403. The source was clean `ac7fa6c`, with no later source,
test or build inputs changed at review. Release build exited 0 with zero
compiler warnings or errors. The test container had networking disabled.

```bash
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj \
  -c Release --no-build --no-restore \
  --filter 'FullyQualifiedName~KeyboardContinuityTests|FullyQualifiedName~MemoryGraphTests|FullyQualifiedName~RecordedViewsTests|FullyQualifiedName~SurfaceMotionTests' \
  --logger 'trx;LogFileName=d9-affected.trx' --results-directory /qualification/receipts
```

The result was 39 passed, 0 failed, 0 skipped. The private TRX in
`.relate/d9-accessibility-linux-20261204` has SHA-256
`CB27F632A4F156102A88C0957DD54207838F1CAB8DEE6A3F78380664D849B6C1`.
The Linux run was headless and used zero models. Native assistive tool
verification comes from the Windows viewer above.

### Native trace of the number-row shortcut attempts

The `ddd4231` Windows App modules opened the original 140-event j11
recording in a private native viewer. It started in Workspace at event
95, with the pending record selected and the Timeline button focused.
The viewer recorded the logical and physical keys delivered to its
Avalonia window in both the tunnel and bubble routes.

| Windows tool request | What reached the native App with Control held | View afterward |
| --- | --- | --- |
| `Control_L+3` | `V` with physical key `V`, following left and right Control | Workspace at 95 |
| `Control_L+KP_3` | `NumPad3` with physical key `NumPad3` | Workspace at 95 |
| `Control_L+4` | `V` with physical key `V`, following left and right Control | Workspace at 95 |

The trace recorded no Control+D3 or Control+D4 event. The separate
accessibility check for Enter on the focused Timeline button showed
Timeline after it settled. The event clock stayed at 95 and the
original selection survived through close. Enter is outside the key
trace filter. This explains the reproduced software input and leaves
the actual physical top-row Ctrl+3 check open.

```powershell
pwsh -NoProfile -File .relate/native-shortcut-trace-20261204/Stage-ShortcutReview.ps1
pwsh -NoProfile -File .relate/native-shortcut-trace-20261204/Stage-ShortcutReview.ps1 -CheckOnly
pwsh -NoProfile -File .relate/native-shortcut-trace-20261204/Verify-ShortcutTrace.ps1
```

The viewer and verifier exited 0. All 511 App files and the original
j11 export matched their pins. The viewer stayed read-only and
disconnected. No model ran. Both independent reviews accepted the
scope. The private native trace has SHA-256
`F6D04A4C1B82E8B27206ADC1F6C29540A0A03381DDA1C81187327231CAB5EE4B`.

### Earlier partial keyboard evidence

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

### Published Windows candidate

Clean `2356ece865f44774ddf70448d614d84f7ae62b41` produced a 669-file Windows
x64 rehearsal kit. `Build-ReplayKit.ps1 -RuntimeIdentifier win-x64` exited
0. The manifest SHA-256 is
`16061E7C16FC70D9C8CFFB31E4D3D197BD8479F77993C3AC6E376EFE9832C0D3`.
The App assembly SHA-256 is
`16C1078B9FD3879F7D77266AF8A8E56D5A136E0AF91861CED9261D86DFF854EA`.

The compact and graph-open keyboard routes both passed on that published
App, with all ten packaged Constellate assemblies staged and the original
140-event j11 recording pinned. Actual headless Tab and Enter reached the
pending proposal at 95, the approved rule and earlier recipients at 107,
and Control's separate summary rule and file. At 140 both routes opened
the exact recorded sentence from the passing 24-row check, focused the
Inspector tab and could advance with another Tab. The graph-open route
also closed the graph and kept the selected sentence and clock. Replay
remained disconnected and read-only. The probe XML SHA-256 is
`6880373F84C8482316C3031BEE3136FB34F2509A94A3320DB273EFD9F53AAD24`.

After relocating the kit outside the checkout, `Test-ReplayKit.ps1` passed
both keyless routes with the 21-event design preview and 22-event curated
recording. Each independently returned 24 rows and the expected exact
words. The Relate and Copilot notice verifiers passed 5 and 18 checks.
Both headless startup passes preserved one Git workspace identity and
reported zero UI initialization, CLI starts and model calls. The packaged
Relate CLI returned the expected single row from the read-only public
rehearsal `.rl` clone. Its snapshot SHA-256 stayed unchanged.

The prepared 121-file viewer uses the same App and verified launcher.
Its `verify` command exited 0 with one pending proposal at 95, four
sessions, two rule heads, two checks and the latest fence at 140. It
projected the genuine private recording read-only, with the original
viewer and recording hashes preserved. The raw evidence and prepared
viewer are under `.relate/d9-inspector-published-20261203`. Independent
reviewers accepted the recorded keyboard and Windows kit claims.
Candidate-native interaction, the user walkthrough, full platform
qualification and the fresh frozen recording retain their own gates.

## 4 December participant observation preparation

From the Windows checkout root,
`pwsh -NoProfile -File tools/release/Open-SavedHistoryReview.ps1 -VerifyOnly`
returned source `850b624`, 121 verified viewer files, 140 recorded events
and `ReadOnly=True`. Running the same command with `-PrepareObservation`
also printed a unique private observation path. Two preparations left
the first sheet and the original j11 recording byte-identical. The sheet
included the verified binding, recording and task-sheet digests, five
blank participant rows and two blank physical Ctrl+3 state rows. A
disposable copy with an altered binding refused preparation before
creating an observation. Supplying both switches was refused.

Correctness review found no required changes. The design review required
the shortcut to start in Workspace with a visible selection and known
clock so the observer can verify Timeline opens and retains both. The
operator guide and regenerated sheet now include that setup. The
participant legend stayed unchanged. No native window, participant,
physical shortcut or model ran in this preflight.
[Operator guide](../acceptance/freeze-rehearsal.md#1-observe-the-five-task-walkthrough)

## 4 December updated UI on the original j11 history

A private copy of the 121-file viewer used all ten Constellate modules
from the exact `078f0ce` Windows package. The retained viewer host verified
the original 140-event export at Waiting event 95 and final event 140.
The readback found four sessions, two rule heads and the passing check.
The viewer remained disconnected and the composer stayed read-only.

The Windows headless check used those same packaged modules and the
unmodified export at 1100 × 760 and 1440 × 900. It activated all three
tabs in Presence, Workspace, Timeline and Memory. In the three views
with the passing result selected, Conversation showed the exact source
sentence and Memory showed its associated rule. Presence showed the
workspace context. Each of the 24 tab activations kept the selection
and clock and left Send disabled. The start and end buttons moved the
clock between events 0 and 140. Both layouts left at least 4 DIP above
the buttons for the thumb and 7 DIP below the buttons.

Both independent reviews accepted this evidence at its headless scope.
The settled Timeline captures use Less motion. They establish layout and
visible Inspector evidence at both sizes. The private receipt is
`D:/Constellate/runs/Constellate-D9-078f0ce-20261204/verified-tab-routes/verification.json`
with SHA-256 `8E182A2089FBEBAF6BAB703EACDF1E396AAA8874B85B11CBE1CB700932A64014`.
The initial private runner produced unmanaged-reference warnings. The
final runner selected managed references and built with zero warnings
or errors. The `850b624` participant shortcut independently reverified
its original 121 files and 140 events. Physical Ctrl+3, native animation
timing and the five-task participant review remain open. No model ran.

```powershell
$run = 'D:/Constellate/runs/Constellate-D9-078f0ce-20261204'
$results = Join-Path $run 'verified-tab-routes'
& (Join-Path $results 'HeadlessSavedHistoryCheck.exe') (Join-Path $run 'j11-canonical-private.json') $results
Get-Content -LiteralPath (Join-Path $run 'participant-original.stdout')
```

The `078f0ce` Windows engineering option also passed the H10 recipe's
read-only preflight with all 689 files. The recipe leaves the freeze
choice blank. [Freeze recipe](../acceptance/freeze-rehearsal.md#2-record-the-fresh-live-run-after-d9-and-freeze)

## 4 December current participant shortcut

The first shortcut refresh opened the `078f0ce` interface so the participant
can review the same tabs, proportional Workspace graph and Timeline
transport as the Windows walkthrough. The new binding verifies 121
viewer files. Ten Constellate modules match the current Windows kit.
The other 111 files match the older viewer, including the read-only
review host. Both bindings use the same original 140-event j11 export.
The old viewer remains available for reproducing its earlier observations.

The native Windows viewer opened and closed with exit 0 and reported
disconnected replay with composer disabled. The accessibility tree
exposed all three tabs and the exact approved sentence in Conversation.
The earlier headless run exercised all 24 tab activations across the
two window sizes. Physical shortcut observation and participant ratings
remain open. No model ran.

```powershell
$run = 'D:/Constellate/runs/Constellate-D9-078f0ce-20261204/native-review-c9fe927008bf40ab8dc5a82c062e9fb5'
Get-Content -LiteralPath (Join-Path $run 'shortcut-verify.json')
Get-Content -LiteralPath (Join-Path $run 'participant-pin-verification.json')
```

The shortcut verified the current 121 files and the exact 140 events.
Preparation created a blank sheet with all five tasks, the recording
and task hashes and the physical Ctrl+3 fields. A relocated copy
passed. The four altered input cases each exited 1. They changed the
binding, a viewer assembly, the file inventory and the recording
respectively. The original verified files retained their hashes.

The current binding SHA-256 is
`53C2D1B88FF153686CF3E114FFC704C999E870DF877FF9A47CA7FE81A77B5546`.
The native accessibility receipt SHA-256 is
`6A929BEA0F809E92279E8BE6DDC2869FF7F9C550123DF1D5A0BAAABFDD8499CB`.
The participant tasks and rating criteria stay the same. The review
sheet records the viewer, recording and task wording used for the
actual session. D9 remains unscored.

## 4 December repaired participant viewer

The shortcut used `31bbd1e` after fixing the two omissions in
Conversation. Its ten Constellate assemblies match the repaired 689-file
Windows kit. The other 111 viewer files match the prior binding. The
loaded j11 export has the same 140 events, including the pending proposal
at event 95 and the passing check at event 140. Both earlier viewers
remain available for reproducing their observations.

That binding SHA-256 is
`6638C7C239F8229DF612366AA9000460674B0C2DFF2F93649C938FDF8FABC960`.
The same read-only headless probe passed 24 tab activations at the two
Windows sizes. The participant and live shortcut preflights use the
new source. A blank observation sheet binds the current viewer to the
unchanged recording and five tasks. Physical input, participant ratings
and live D9 actions remain open.

That launcher passed from a relocated copy. The copy refused
an altered binding, an altered module, an extra file and an altered
recording. The original verified inputs kept their hashes.

```powershell
.\Open-Constellate-Review.cmd -VerifyOnly
.\Open-Constellate-Review.cmd -PrepareObservation
$results = 'D:/Constellate/runs/Constellate-Context-Provenance-Kit-20261204'
pwsh -NoProfile -File (Join-Path $results 'Verify-RepairedParticipantPins.ps1')
Get-Content -LiteralPath (Join-Path $results 'd9-summary.json')
```

## 4 December participant viewer with synchronized Conversation

`Open-Constellate-Review.cmd` now loads ten modules from the qualified
`1b8a500` Windows full kit. The other 111 viewer files match the previous
binding. Verification read all 140 original j11 events, with a pending
proposal at event 95 and the passing result at event 140. The original
recording and earlier viewer retained their hashes. The new viewer
binding SHA-256 is
`C7C570CF0C51020F1F8A6500BD84724EAC98AB53E7BD601FC67D04255D137374`.

The Avalonia headless probe verified 24 tab activations across Workspace,
Timeline, Memory and Presence at 1100×760 and 1440×900. At both sizes the
passing result opened the exact recorded human sentence in Inspector at
the same clock. Conversation showed the selected session's recorded file
and check. Start hid each item before the session began and End returned
both at event 140. The viewer stayed disconnected. The approval control
stayed disabled and the live reply box stayed hidden.

The exact shortcut verified all 121 files when invoked from D:. It also
prepared a blank observation sheet bound to the new viewer, the original
recording and the existing five tasks. A disposable relocated copy passed
verification. Changing the binding, a module, the file inventory or the
recording each produced exit 1. The original inputs kept their hashes.
Two independent reviewers accepted the pin and bounded evidence.

```powershell
.\Open-Constellate-Review.cmd -VerifyOnly
.\Open-Constellate-Review.cmd -PrepareObservation
$results = 'D:/Constellate/runs/Constellate-D9-Conversation-1b8a500-20261204'
Get-Content -LiteralPath (Join-Path $results 'headless.stdout.json')
Get-Content -LiteralPath (Join-Path $results 'participant-pin-verification.json')
```

### Native Windows startup and playback

The exact viewer executable used by the shortcut opened genuine j11 in
two native Windows windows at 96 DPI. Each opened on its own inactive
desktop and closed normally with exit 0. The window's initial and final
receipts report disconnected replay with the composer unavailable. The
viewer, binding and original history retained their hashes. The startup
receipt `native-show-verification.json` has SHA-256
`91DDEBEE12DFAC21C6623C6C3142ED8E69727164372F8D93175BC1C89F641BAA`.

Separate in-process native checks sampled the Timeline transport's
entrance glow, intermediate opacity and exit fade. Pause held event 2.
Start removed Conversation evidence before the session began. End and
full playback restored the recorded file and passing check at event
140. The result opened the exact human sentence in Inspector. Less
motion showed the transport immediately and kept the glow off.

| Native client | Full playback | File-mark opacity from event 36 to 37 |
| --- | ---: | ---: |
| 1440×900 | 4.02 s | 0.1506 → 0.1532 |
| 1100×760 | 4.07 s | 0.1508 → 0.1536 |

The first file-mark probe retained the earlier 0.25 opacity floor and
stopped on the new curve. The repeat used the current 0.15 floor, then
verified continuous arrival across the next event and full opacity
after settling. On rewind the departing glyph remained available to
animate and its hit target disappeared immediately. Less motion cleared
the departure. The mark trace records the retained glyph and hit tests.
The transport trace includes sampled exit opacity. Both repeats closed
normally. The failed probe and the passing traces remain separate.

```powershell
$native = 'D:/Constellate/runs/Constellate-D9-Conversation-1b8a500-20261204/native'
Get-Content -LiteralPath (Join-Path $native 'native-show-verification.json')
Get-Content -LiteralPath (Join-Path $native 'transport/native.stdout')
Get-Content -LiteralPath (Join-Path $native 'marks-current-curve/native.stdout')
```

Two independent reviewers accepted the native startup, playback and mark
evidence. The tests used in-process control events on inactive desktops.
No model call ran. Human participant tasks, physical Ctrl+3 and final
D9 ratings remain open.
