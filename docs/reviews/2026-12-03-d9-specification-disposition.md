# D9 workflow and Memory specification decisions

3 December 2026. The standing build delegation governs these decisions.
[Build authority](../build-authority.md#standing-autonomous-build-delegation)

## Observed workflow grouping in S05 and S13

For a recording whose run protocol is `observed-subagents-v1`, assess the
root-scoped group, distinct observed members, latest response activity,
Timeline bracket and linked Inspector. The protocol reports root-scoped
observations from fixed hooks. A response stop supports the status
**response stop latest**. Positive owner closure supplies the group close.
[Approved run protocol](../contract-decisions-subagents.md#scope-and-evidence)

The positive named-workflow fields in mockups 16 and 17 are inapplicable
to this protocol. The fields are the name, purpose, plan and script,
phases, planned members, immediate spawner, and child task outcome. The UI
reports those facts as unreported and limits child delivery to its own
recorded receipts. The positive named-workflow capability remains open for
a source that actually reports those fields. S13 still requires the shared
selection, clock, filtering, and worktree evidence that applies to each
variant. Both reviewers accepted the observation boundary.
[Workflow design](../design/application.md#orchestration-and-workflows) ·
[Native retained evidence](2026-12-02-d9-takeover-evidence.md#grouped-run-and-worktree-recordings-on-the-current-app)

## Memory actions in S06

The Memory mockup's live retention and retraction requirements remain in
scope. The review resolved the two meanings previously assigned to Pin.

| Action | Intended effect and authority |
|---|---|
| **Pin rule** | Records a retention flag for the selected revision in the workspace working store. Head selection, `.mind` publication and session delivery use their separate authority. |
| **Give to session** | Shows the selected revision's exact words and one eligible present recipient in a dedicated confirmation dialog. The human confirms. A matching observed delivery uses the existing `sent by you` basis and retains the exact revision and recipient. |
| **Retract** | Proposes a shared change with the human's exact reason. After human approval and the applicable shared-mind review, future delivery excludes the retracted item. The original revision, prior receipts and historical views stay intact. |

The design review accepted these as separate acts within existing human,
publication and ledger authority. The owned Memory view now offers **Pin rule**
and **Remove pin** for the exact visible revision. The local Relate transaction
records the flag and an applied receipt. An earlier clock shows recorded pin
state read-only. Imported rules retain their pins on same-workspace reopen.
The full Relate clone carries the imported graph and local pins together.
An isolated event replay requires the target revision in its inputs and
refuses an applied pin when the target is absent.

The Windows Release build passed with zero warnings and errors. The
focused App runner passed three cases covering the keyboard action,
hidden superseded revision, same-workspace reopen and isolated replay.
The Relate test passed the workspace lineage and exact retry checks after
a newer removal. Contracts passed 425 cases and Mind Host passed 468.
Both keyless CLI routes
exited 0, applying 21 authored and 22 recorded events. The final reviews
checked authority, receipt recovery and the visible target guard. Private
receipts are in `.relate/d9-rule-retention-20261203`.

The pin increment left live delivery and retraction open. The
[live delivery update](#live-delivery-to-an-owned-claude-session) below
records the later implementation.
The prior G4/D8 bounded live search acceptance
covers its separately approved owned connection. The recorded walkthrough
uses read-only Memory and its unavailable search state. Search hits and
review actions in replay remain evidence navigation.
[Memory screen](../design/screens.md#memory-one-rule-and-its-revisions) ·
[Graph actions](../design/graph-visual-language.md#acting-on-the-graph) ·
[Delivery design](../design/application.md#deliveries) ·
[G4/D8 review](2026-11-19-memory-search.md#final-disposition-and-commands)

### Native working-store retention

The exact packaged `6648b4f` Windows App opened a new isolated Git
workspace with an imported `tool-observed` fixture revision `r1`. Both
native windows measured 1440×900 at scale 1. In Memory, Enter on the
focused **Pin rule** control showed **Remove pin** and a saved status.
At event 0 the earlier view read as history and offered no retention
action. Returning to latest restored the pinned rule at event 1.

The same workspace reopened with `r1` pinned. The native **Remove pin**
pointer action saved at event 2. Both App owners exited 0 with their
direct children gone. Read-only queries against clones of both closed
Relate stores returned one applied pin receipt, then that same receipt
and one distinct applied removal receipt. Both receipts target `r1` and
have export status `not-applicable`. The approved head, exact imported
words, workspace identity, Git commit, and tracked `.mind` files stayed
the same. The source stores, snapshots, and the original j11 export
stayed unchanged during their readback checks. The two retention events
were the entire ledger. No model or composer operation ran.

Both independent reviewers accepted the bounded retention evidence.
Focus dropped to the window when selecting the Memory row and after
saving retention. After selecting the row, Tab resumed at the Memory rail.
This earlier trace uses a pointer for Remove pin. The focus issues were
reproduced and repaired in the following increment.

```powershell
pwsh -NoProfile -File .relate/d9-native-pin-20261203/Invoke-NativePinFixture.ps1 -Phase pin
pwsh -NoProfile -File .relate/d9-native-pin-20261203/Verify-ClosedRetentionStore.ps1 -Phase pin
pwsh -NoProfile -File .relate/d9-native-pin-20261203/Invoke-NativePinFixture.ps1 -Phase unpin
pwsh -NoProfile -File .relate/d9-native-pin-20261203/Verify-ClosedRetentionStore.ps1 -Phase unpin
```

The retained pin and removal traces have SHA-256
`63E34A33A39EF6BDB21735F7ABFBF1D73D3BEBBC7B17B9409B69ED1520F82E67`
and `CAE7B7174D51D6F5143628EB231E87D5C97CC14E58FAD312B787F342B762AE24`.
The separate read-only clone digests are
`2873954F3B246844201D31CE175319D95A70902D3679E10CE4DF1DC2B44C0BE7`
and `0E90D11C3CE551E14C9CD9AB5A967CCA79726AB4280349ECEDFD7BDE3BFC7CE1`.
Raw receipts and the controlled workspace stay under
`.relate/d9-native-pin-20261203`.

#### Keyboard continuity on the current package

Memory now restores focus to the same decision key when it rebuilds a
focused row. Before a focused retention action disables or disappears,
focus moves to **Show replaced**. This leaves the next Tab in the Memory
controls and lets the user keep any focus they move to while the save
completes. Retention still targets the exact selected owned revision and
remains unavailable in history.

The exact `cb9845c` Windows package verified this route in a new isolated
workspace at 1440×900 and scale 1. Enter kept focus on the selected rule.
Enter on **Pin rule** saved at event 1 and moved focus to Show replaced.
Tab reached **Remove pin**, and Enter saved at event 2 with the same
focus handoff. The next Tab reached Pin again. Rewind through the keyboard
showed event 1 read-only, hid the mutation action, and kept a usable focus
stop. The owned window exited 0. The read-only Relate clone showed exactly
two distinct applied local receipts on unchanged revision `r1`. The
approved head, original text, tracked files and original j11 export
stayed unchanged.

The extended existing test reproduced the row-focus loss before the
repair and passed after it. The packaged stage ran **39** keyboard,
recorded-view, replay and motion cases and **2** exact retention cases
with 118 stable pins. The first combined class and method filter selected
zero cases. The two separate invocations are the verified result.
The current 669-file kit also passed both keyless routes, 23 notice checks,
bounded reopen and the direct Relate proof. Its read-only participant
viewer verified the original 140-event j11 recording.
Both independent reviewers accepted the scope and carried the 3/4
accessibility and resilience rating forward.

```powershell
pwsh -NoProfile -File .relate/d9-memory-focus-20261203/Run-ExactMemoryCases.ps1
pwsh -NoProfile -File .relate/d9-memory-focus-20261203/Invoke-NativePinFixture.ps1 -Phase both
pwsh -NoProfile -File .relate/d9-memory-focus-20261203/Verify-ClosedRetentionStore.ps1 -Phase both
```

The trace SHA-256 is `471E582153E2D8115CD61105C8CDD40D799B07C90351E426BE6E1BD321FBB59C`.
The read-only clone SHA-256 is
`1572488D6F48F1DA033C8E808589942203F78C65BEDAFF52B1946588CDBFB640`.
The App SHA-256 is `5F4B822A97D74D93B981C4758D305035EAED2FD65D11420B1D64D16FA44C36BD`.
Receipts stay under `.relate/d9-memory-focus-20261203`. Give to session,
Retract, the human walkthrough and the full final gate remain open.

## Current evidence added after the takeover matrix

These additions update the corresponding rows in the
[takeover matrix](2026-12-02-d9-takeover-evidence.md#independent-specification-dispositions).
They retain the original observations and approved applicability decisions.
The new evidence uses `c5f97da` unless the row names an earlier package.

| Row | Added evidence and source | Remaining in this slice |
| --- | --- | --- |
| S02 and S11 | The recorded request and answer animated through the real connected reader at both native sizes. The probe never had composer authority. [Connected pending banner](2026-12-03-view-docking-and-walkthrough.md#pending-banner-on-a-connected-relate-feed) | Fresh observed human approval and evidence of the actual user completing the five-task repeat. |
| S05 and S13 | Two new real Claude sessions, their recorded deliveries and file versions remained visible in native Timeline after close and reopen. [Real lifecycle run](2026-12-03-live-workspace-lifecycle.md) | Positive named-workflow observations beyond the accepted root-scoped sub-agent protocol. |
| S06 | Native keyboard Pin and Remove pin passed on `cb9845c`. Give to session has exact acknowledgement. Retract verifies the exact reviewed note, and real Relate enforces future delivery with controlled GitHub responses. The `e662b83` fixture opened and cancelled a draft retraction and reopened with no ledger changes. [Retention and focus](#keyboard-continuity-on-the-current-package) · [Live delivery](#live-delivery-to-an-owned-claude-session) · [Retraction fixture](2026-12-03-shared-retraction-activation.md#prepared-native-retraction-workspace) | Human confirmation on the live delivery and retraction routes and activation from an actual approved and merged shared pull request. |
| S08 | The current `ddd4231` native Bitdeer fixture exposed the provider's unreported figures separately from a saved workspace count of two. Its provider panel omitted refresh and acquisition time. The `12f3216` native ordinary Claude workspace displayed two real percentage windows and their literal reset times after one control-only refresh. The local age check hid numbers after five minutes. [Native Bitdeer labels](2026-11-18-allowance-windows.md#current-native-windows-bitdeer-labels) · [Ordinary Claude account display](2026-11-18-allowance-windows.md#4-december-ordinary-claude-account-display) | Native participant review, coding-account identity, vendor freshness, usable reset timing and Bitdeer account figures remain open. |
| S10 | Native replay showed `claude-haiku-5-5` at startup and after exit, and the earlier unknown state on rewind. The current Windows `e662b83` App verified native **Haiku** selection, one real signed-in rule-review-only reply in Conversation, and exit 0. [Native settings readback](2026-12-03-claude-owned-settings.md#native-windows-readback-of-the-haiku-model) · [Current native Haiku reply](2026-12-03-claude-owned-settings.md#first-party-haiku-reply-on-the-current-windows-app) | Remaining model choices, settings and harnesses as their sources provide them. |

The fresh lifecycle run did not proceed beyond source review. Across these
checks no new human usability rating or aggregate D9 score is available.

### Switching two saved Claude workspaces

On 4 December, the exact `cbcf591` packaged App and nine related product
modules opened disposable copies of two earlier real Claude workspaces.
Each went through the production workspace coordinator and started its
own pinned Relate process. The test used Avalonia headless controls on
Windows and the workspace switcher in both directions.

| Source workspace | Verified before and after using the switcher |
| --- | --- |
| Eight receipts from the owned [task evidence run](2026-12-03-owned-task-evidence.md#native-close-and-reopen) | Task and Session Memory showed the exact revision delivered to Claude. The Session graph linked the task, delivered rule, file and matching digest check. Personal Memory explained its unavailable state. Switching away at event 1 and back kept Mixed Memory, Task scope, the selected task and its clock. The event 1 graph showed only the task. Returning to latest restored its delivery at event 8. |
| Fourteen receipts from the owned [archive run](2026-12-03-live-session-through-archive.md) | Switching back kept Workspace Archive, the selected task and event 14. The Archive card showed the supported outcome preview. Inspector showed the exact saved outcome, and its completion retained the original session link. |

Both workspace identities and Relate owners were distinct. Each switch
restored the minimized destination in the headless window system. Neither
workspace showed the other's task. The ordered receipt digests matched
both original acceptance records. Both owners exited 0 and both original
Relate children closed. All 37 files in the two original inputs retained
their hashes. The test recorded zero new Claude starts and no human input.

The first test expected the full outcome in the compact Archive card
and failed there. The second checked the card's intentional preview and
the complete outcome in Inspector. The probe built with zero warnings
and errors, and the second run passed one case with no failures or skips.

```powershell
dotnet build .relate/d9-two-saved-workspaces-20261204/SavedWorkspacesProbe.csproj -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false -p:CopilotSkipCliDownload=true --nologo
pwsh -NoProfile -File .relate/d9-two-saved-workspaces-20261204/Run-Probe.ps1 -Attempt attempt-2
```

The second XML receipt SHA-256 is
`00EF1AF94DD0514263FAFC3C61C2C9B39091DDDC1A8918EA7430028D51C1F9E9`.
Both independent reviews accepted the bounded S06 and S13 evidence.
The native participant walkthrough, physical Ctrl+3, human composer
actions and D9 scoring remain open.

#### Native Windows switcher on the packaged App

The full `ddd4231` Windows apphost opened a copy of the genuine Evidence
workspace through normal live startup. The native workspace chooser and
Windows folder picker opened a separate copy of the genuine Archive
workspace. The process owned two distinct Relate children. The Bitdeer
route used a placeholder credential. No Claude session or account
refresh ran.

| Workspace | Native state before and after switching |
| --- | --- |
| Evidence | Memory in List layout at event 1. The history stayed read-only at that earlier clock. Focus returned to its replay slider. |
| Archive | Timeline at event 14, the latest event for that workspace. Focus returned to its Timeline navigation control. |

The switcher listed both paths and focused the other workspace each time.
Enter switched in both directions and returned to the original native
window handles. The primary evidence is six Windows accessibility
receipts. A foreground updater partially covered the picker. The test
moved it aside temporarily and used the visible folder field. The
injected Ctrl+3 attempt in Archive did not switch views. The focused
Timeline navigation control worked with Enter. The physical shortcut
and participant checks remain open.
[Follow-up native key trace](2026-12-03-d9-interaction-rating.md#native-trace-of-the-number-row-shortcut-attempts)

```powershell
pwsh -NoProfile -File .relate/native-workspace-switch-20261204/Open-TwoSavedWorkspaces.ps1
pwsh -NoProfile -File .relate/native-workspace-switch-20261204/Verify-SavedLedgers.ps1
```

Both commands exited 0. Both native windows closed, and the App and two
Relate children exited. The 689 package files and all 37 files in the
original workspaces retained their pins. Read-only queries matched the
earlier ordered receipt digests for the eight and fourteen events and
left the copied stores unchanged. The first query wrapper encoded the
event kind as a number for the digest. The retry preserved its contract
string and matched. The failure and retry remain alongside
`closed-ledgers.json`, SHA-256
`A0DF380055F7EBEB20E4DB715A13B30AE9272A914FAB58ADF7426F4D2CA739BA`.

This native S13 check adds window and clock continuity. The earlier
headless evidence covers Mixed layout, Task scope and Archive task
selection. The native test used different view selections. Both
independent reviewers accepted the evidence within that scope.

### Workbench header and Navigator refresh

The recorded Windows refresh advances S01 frame layout, S04 passing-result
provenance, S06 read-only graph and records navigation, S12 header and legend
readability, S13 selection and clock continuity through Navigator layouts, and
S14 unreported receipt and Personal states. Both native Windows sizes fit the
two legends. The polished viewer separately verified original j11 history and
the pending-input motion through event 95. The recorded evidence still has no
live Give to session, Retract or human repeat result.
[Workbench and polished rehearsal](2026-12-03-workbench-header-and-relationship-labels.md)

### Live delivery to an owned Claude session

The interactive owned Claude route can now send a selected workspace
rule revision as a new turn after explicit confirmation. The dialog
identifies the exact recipient, keeps its controls visible and shows
the rule text verbatim. The mind host confirms the request against the
workspace's stored revision. A matching native echo records the packet
and its `sent by you` basis atomically. The Inspector and Memory show the
acknowledgement separately from the turn result. Earlier files do not gain
a provenance path through the new delivery.

The dedicated dialog keeps delivery separate from rule approval and
retains the normal follow-up draft. The authored preview and raw-only
echoes cannot project a delivery. Observed human confirmation remains
an outstanding S06 acceptance step.
[Owned session command contract](../../src/Constellate.Contracts/Ledger.md#owned-session-commands) ·
[Delivery verification](2026-12-03-give-rule-to-session.md)

#### Prepared human delivery workspace

On 4 December the `d85814c` Windows package opened a separate local
Git workspace with the same controlled `proof.output` rule used in the
native preview. The commit has three pinned `.mind` files and no Git
remote. The working ledger read `proof-rule-1`, its exact wording and
`tool-observed` basis at both opens. Each had zero sessions, commands
and deliveries, and both kept the same workspace identity.

```powershell
$trial = 'D:/Constellate/runs/Constellate-D9-Memory-Delivery-20261204'
pwsh -NoProfile -File (Join-Path $trial 'Verify-ImportedRule.ps1')
pwsh -NoProfile -File (Join-Path $trial 'Open-Memory-Delivery.ps1')
python (Join-Path $trial 'Verify-NativeMemoryShortcut-Final.py')
```

The launcher verified all 696 files without opening the App or prompting
for credentials in check mode. A sentinel test verified that both local
Git checks exclude the inherited Bitdeer key and that the launcher
restores the parent setting. The separate shortcut test used a startup
placeholder on an inactive Windows desktop. It opened the owned native
**connected ledger live** window, observed its Relate child and closed
the window. The launcher exited 0 and both owned processes exited.
The package files and workspace identity kept their hashes. A
post-launch reopen returned the same exact rule and empty delivery
history. No physical input or model call ran.

The fixture directory holds the scripts and raw receipts. The preflight
receipt SHA-256 is
`67725EBD58AA297D5238CD95BAA437FE706D384F770DEA03F85C9CC1279983AF`.
The repeat native shortcut receipt SHA-256 is
`FC506EB21270AEE51316B4CA70A11C875C30790FF3898AF5BAE32A8FCFB0F48D`.
The correctness reviewer verified the credential scoping correction
and repeat closure. The design reviewer accepted the operator steps
within the delivery scope.
The `.mind` import supplies the test revision. S06 still needs the
actual human **Give these words** action and native acknowledgement.
[Operator steps](../acceptance/freeze-rehearsal.md#verify-live-rule-delivery-in-memory)

#### Retraction and shared review

**Retract** needs the human's exact reason, the applicable shared-mind
review, and a retraction state that governs future issuance while keeping
the original revision and receipts available in history. A successful
local export establishes that the Markdown was written. The current shared
codec preserves a typed retraction claim against the exact approved or
superseded revision. Memory can propose it and separately approve writing
the note. The App reports conflicts and can retry the original receipt.
The rule remains available while review is pending. The merged-review
verification and subsequent delivery rules have controlled GitHub and
real Relate evidence. A live human confirmation with an actual reviewed
pull request remains open.
[Retraction verification](2026-12-03-shared-retraction-activation.md)
[Shared validation](../../src/Constellate.Store.Relate/SharedMindValidation.cs) ·
[Recall path](../../src/Constellate.Mind.Host/HelperAdapter.cs)

## Source-bound Windows checks

The retained `3cbc228` native frames show one observed group and member and
two physical worktrees at 1440×900 and scale 1. Independent verification
matched all five image digests, both original recordings and their package
manifests. The retained worktree recording labels its rule words and composer
as controlled fixture content. The original captures keep their source and
input pins.
[Native capture index](2026-12-02-d9-takeover-evidence.md#grouped-run-and-worktree-recordings-on-the-current-app)

The focused headless rerun used the exact published `2356ece` App. Its
SHA-256 is `16C1078B9FD3879F7D77266AF8A8E56D5A136E0AF91861CED9261D86DFF854EA`.
The restored group and worktree packages passed through normal admission
and pinned Relate 1.0.1 in isolated scratch stores. The test verified
each manifest and event digest before and after replay, compared canonical
records before and after browsing, and confirmed both owned Relate children
exited. The Memory case used the original read-only j11 export.

| Case | Current published App evidence |
|---|---|
| C16, six applied events | Tab reached the Timeline, and arrows and Enter opened the observed group. Its linked Inspector reached the single member. The group showed name, phase and outcome as unreported. The member kept the observed response stop separate from task outcome and showed its Mind delivery as unreported. |
| WT2, thirteen applied events | The Workspace rendered two separate bands with the titles and positions from the observed checkouts. The Timeline opened the checkout snapshot. The test expanded the source disclosure and verified the exact controlled-fixture limitation. Returning to Workspace retained the selected root and event clock. |
| j11, fence 140 | The keyboard route moved Workspace → Timeline → Memory → Workspace. It kept the selected passing check and clock. Memory showed both rule revisions. The **Show replaced** key action hid the replaced revision, and **Ask** stayed disabled with the replay explanation. |

`RecordedScopeProbe` ran three cases with no failures or skips. The result
XML for the tightened disclosure assertion has SHA-256
`B97D3AC097A4D6058A4FD78415412FAEB3F452B22498F192BD32840263D5D252`.
Source, command and both receipts are in
`.relate/d9-specification-disposition-20261203/01-recorded-scope-probe`.
No native desktop, generated model run, live Memory act or human walkthrough
was exercised on `2356ece` in this check. The later `353042d` native j11
route covers read-only navigation at both window sizes. The observed group
and worktree captures keep their earlier source pins. Give to session,
Retract and the D9 score remain open.
[Native j11 evidence](2026-12-03-d9-interaction-rating.md#native-j11-at-both-windows-sizes)

### Historical native views on the packaged Windows candidate

The accepted native render probes ran again with all ten packaged
product assemblies from `6648b4f`. In the private probe source, the
only change was the expected App digest. The original recordings and
proof receipts remained byte-for-byte unchanged. The native windows
were inactive and measured 1440×900 at scale 1. Navigation was
programmatic and all windows closed normally with exit 0.

| Scope | Observed in the current App |
|---|---|
| C16 group and member, event 6 | The Timeline shows one observed member in its derived root group. Name, phase and purpose remain unreported. The member reports neither a child task outcome nor a recorded Mind delivery. |
| WT2 at event 13 | The Workspace shows two physical checkout bands. The linked Timeline retains the chosen checkout observation. Scrolling reaches the second band and keeps its immutable checkout evidence selected. The source disclosure identifies the controlled rule and composer evidence. |
| C21 at events 4, 6 and 10 | The exact historical note stays read-only. At request the recipient and context are unreported. At event 6 context is observed and zero rule packets are shown. At event 10 two historical rule packets, native confirmation and recipient end appear. Task success still reads as unreported. |

All three C16/WT2 launches verified normal recording admission in a
fresh local Relate store and confirmed the owned Relate process exited.
C21 reuses the controlled Copilot donor and actual historical Claude
recipient data. Its three read-only states expose no enabled
Start and have no composer authority. The native traces do not cover
a live eligible destination or a human Start. Named workflow facts
and other unresolved specification rows keep their prior scope.

The separate S09 live preview observed four eligible idle Copilot sources
and a configured Claude Code destination on the packaged Windows
modules in a headless test. The successful native run from the full
identical Windows kit also verified Start disabled while reviewing and
enabled when ready. Escape restored focus without a request or clock
change. The earlier native startup failure remains unexplained. Human
Start, a task-bearing transfer and the native participant review remain
open.
[Actual owned preview evidence](2026-12-03-d9-interaction-rating.md#actual-owned-copilot-hand-over-preview) · [Native Windows preview](2026-12-03-d9-interaction-rating.md#native-windows-copilot-to-claude-preview)

The current `e662b83` native Timeline preview also verifies the
explicit dirty-checkout acknowledgement. A clean checkout enabled
hand-over. An uncommitted file disabled it until acknowledged, and
clearing the acknowledgement disabled it again. Closing preserved the
clock with zero requests or recipient starts.
[Current native consent evidence](2026-12-03-d9-interaction-rating.md#current-windows-hand-over-consent-preview)

| Private render receipt | SHA-256 |
|---|---|
| `native-c21-6648b4f/render.jsonl` | `43C3268BC1C48C114940142E11AB1F90A67AF10C2501A9E631013297C8120144` |
| `native-variants-6648b4f/subagent/render.jsonl` | `5FB4153131509AF5AA34DCA701AD80F5AE980DE1DCEB1CAA6DAB2A71DBC27843` |
| `native-variants-6648b4f/worktrees/render.jsonl` | `D43D9AEC1DBE255CB831F260827E5B2D37D77873DE8F6FC6F1B7E9C1F6BD912E` |
| `native-variants-6648b4f/worktrees-fold/render.jsonl` | `4B4FC448C1A5A362BF8893DB82C76E8CC58939C8D518F2A3C3F9D316C4E8C3B1` |

Both independent reviewers matched all eight capture digests, the
published product assemblies and the original inputs. Some member and
first-checkout details sit below the Inspector fold and were verified
in the native control tree. Captures and receipts are under
`.relate/takeover-20261202`. No model was called in this refresh.

### Polished candidate native refresh

The same accepted probes ran on four separate inactive Windows desktops
at 1440×900 using the packaged App from `48220c1`. Every run exited 0
with empty standard error. The eight native captures, ten packaged product
assemblies and six original input files are bound in
`.relate/freeze-polished-20261203/variants/verification.json`, SHA-256
`AF0699DF79EFDA002775F69969AD4DA527ACE472F21D3BED0033B0367FC9F94A`.
All 121 saved viewer files and 127 staged files retained their hashes.

| Scope | Evidence on the polished package |
|---|---|
| C16, event 6 | The observed root and member are visible. Missing group facts and the member's Mind delivery stay unreported. |
| WT2, event 13 | Both checkout bands appeared. Scrolling reached the second band while the chosen Timeline evidence stayed selected. |
| C21, events 4, 6 and 10 | The exact historical note stays read-only. The recipient shows zero, zero and two packets at those clocks. Native confirmation first appears at event 10. Start stays disabled and the composer remains unavailable. |

The three C16 and WT2 scratch Relate children exited. The probes used
recorded inputs and programmatic navigation on the inactive desktops.
No physical input or model call ran. The applicable live actions and
actual participant observation remain separate.

### Current Conversation build on the retained variants

On 4 December, the exact `1b8a500` participant assemblies rendered the
retained C16, WT2 and C21 variants at 1440×900 and 1100×760 at 96 DPI.
The probes used Avalonia on inactive Windows desktops. They opened
observations through the App's controls and rendered the resulting
windows. This was programmatic navigation of saved evidence.

| Scope | Observed at both sizes |
| --- | --- |
| S05 and S13, C16 at event 6 | Timeline links the observed group of one to the member's Inspector. The source disclosure identifies the historical native child and the presentation-only task context. Workflow name, phase, purpose, child outcome and child Mind delivery remain unreported. |
| S01 and S13, WT2 at event 13 | Workspace shows the two physical checkout bands. Timeline kept the selected immutable checkout observation. Scrolling Workspace reached the second checkout with its session still selected in Inspector. The source disclosure labels the controlled rule and composer evidence. |
| S09 and S14, C21 at events 4, 6 and 10 | Hand-over shows the exact read-only note and distinguishes the request, context receipt and native confirmation. The recipient has zero, zero and two distinct host-issued rule packets at those clocks. Start and composer authority stay unavailable. The final view reports the recipient's observed end and leaves task success unreported. The probe adds the banner that identifies the controlled Copilot donor, task and note and the historical native Claude receipts. |

```powershell
python D:/Constellate/runs/Constellate-D9-Variants-1b8a500-20261204/Run-CurrentVariants.py
```

The command exited 0 after all eight App processes and six scratch Relate
processes exited normally. All 16 captures, ten product assemblies,
121 viewer files, 127 staged files, and eight input pins were verified.
The source viewer and historical inputs kept their hashes. The capture
and process receipt is
`D:/Constellate/runs/Constellate-D9-Variants-1b8a500-20261204/verification.json`,
SHA-256 `605EBA3900CECAB9EC6EE7475EDD5345CBB41B39B1BFCBBF6503CF8C74075936`.
The driver creates a fresh runtime copy and fresh output folders alongside
the script. No desktop switch, physical input, approval, or model call ran.

The correctness reviewer rehashed the inputs, modules, traces and images
and accepted the recorded scope. The visual reviewer inspected all 16
captures and accepted the observed states at both sizes. The narrow
Workspace uses small checkout captions. Inspector shows the selected
branch and checkout at readable size. The expanded source disclosure
puts some member details below the fold. Narrow Timeline suppresses
some crowded packet captions, and the hand-over sheet spells the
destination `ClaudeCode`. The applicable facts remained readable.

The filter was visible. This run exercised selection, clock and scroll.
Live eligible hand-over with actual human Start, named workflow fields,
broader failure states, the participant tasks and final D9 acceptance
remain open.

### Docking and width restoration on the participant viewer

On 4 December the pinned `1b8a500` App opened the same genuine 140-event
j11 history in an inactive Windows desktop at 100% display scale. This
check covers the side panel and navigation behaviors in S01 and the
retained selection in S13. It used routed pointer and button events
inside the native window.

At 1440 × 900, a leftward drag on the Inspector grip widened the panel
from 360 to 478 DIPs. The grip captured and released the pointer. Both
top chevrons collapsed their rails to 52 DIPs. The left rail hid its
labels and kept the icons actionable with their names and tooltips.
Timeline and Memory stayed reachable in that state. All four collapse
and expand transitions used a 120 ms cubic ease-in-out and had measured
intermediate widths.

Expansion restored the 115-DIP navigation width and the 478-DIP Inspector
width. Reducing the same native client to 1100 × 760 clamped Inspector to
401 DIPs and kept the Memory tab clear of the top chevron. Restoring the
client to 1440 × 900 restored the 478-DIP width. All six captures retained
the selected check and event 140. The Conversation tab stayed selected
after the panel reopened.

```powershell
$trial = 'D:/Constellate/runs/Constellate-D9-Panel-Roundtrip-20261204'
dotnet build (Join-Path $trial 'probe/PanelProbe.csproj') -c Release -p:NuGetAudit=false
python (Join-Path $trial 'Verify-Panels.py') second
```

The first run stopped at the initial expanded-layout assertion. The
verified run opened Inspector through its top chevron before measurement.
It exited 0 and preserved all 121 viewer files and the saved history hash.
Six native PNGs and `verification.json` are in `second`.
Receipt SHA-256 `BC4AD0135DCD3A17A0B6943DE9F2BD53096247D70140D71946504035B5B3ABAE`.
Both independent reviewers accepted the measured panel and selection behavior.
The fourth capture shows the rail restored during the Workspace transition.
The minimum and restored window captures show the settled layout.
The window remained read-only. No physical input or model ran. Participant
usability and final D9 scoring remain pending.

### Mixed-DPI minimum and missing-row captions

The exact `1b8a500` participant viewer moved its own inactive native
window from 100% to 175% display scaling and back. At both scales an
explicit size request reached the 1100 × 760 logical minimum. Native
tracking minima were 1116 × 768 and 1949 × 1342 physical pixels. The
175% client measured 1925 × 1330 pixels at the requested minimum.
The selected 24-row result and its exact recorded sentence stayed within
the visible 360-DIP Inspector at event 140. The captures at identical
geometry before and after the round trip to 100% matched byte for byte.

The ordinary arrival on the 175% display gave a 1929 × 1332 client,
about 1102.29 × 761.14 DIPs. The first run stopped on that difference.
A second run captured it before explicitly requesting the exact minimum.
This records the sizing difference on monitor movement separately from
the minimum reached when sizing the window. The test moved its own window
programmatically and closed normally.

The production capture showed the earlier 23-row result with the
ambiguous label **Missing rows: 17**. The source change shares the live
caption logic across Workspace and both Inspector detail levels. A single
missing row now reads **Missing row: 17**. Zero, multiple and unreported
rows keep their recorded meaning. The first regression run failed at the
Workspace assertion on the old code. The rebuilt App passed all 41
affected usability, Workspace and live workflow cases. The recorded and
authored checkout replays applied 22 and 21 events respectively. Each
reported 24 recovered rows, no missing rows and a closed Relate child.

The native repeat used a separate viewer copy with only
the rebuilt App DLL overlaid. All five frames showed the corrected
singular label and repeated the display measurements and selection
retention. The original history and all 121 files of the prepared viewer
kept their hashes. At this diagnostic the prepared kit still used the
earlier App DLL. [Later packaged caption verification](../tracks/H-release-candidate.md#windows-walkthrough-kit-with-the-clarified-row-labels)

```powershell
$trial = 'D:/Constellate/runs/Constellate-D9-Mixed-DPI-20261204'
dotnet build (Join-Path $trial 'probe/PanelProbe.csproj') -c Release -p:NuGetAudit=false
python (Join-Path $trial 'Verify-MixedDpi.py') fixed-1
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore `
  --artifacts-path (Join-Path $trial 'copy-test/artifacts') -m:1 -p:NuGetAudit=false `
  -p:CopilotSkipCliDownload=true -p:CopilotCliBinaryPath= `
  --filter 'FullyQualifiedName~UsabilityRoundTwoTests|FullyQualifiedName~WorkspaceStoryTests|FullyQualifiedName~LiveWorkflowTests' `
  --logger 'trx;LogFileName=green.trx' --results-directory (Join-Path $trial 'copy-test')
```

The private receipt hashes are
`D5E23228CFBF34281F3BA97488DDB8254BE8B9C65BB285B4E45D4FE2FB094F88`
for `measured-1` and
`54A5DC4B32F3EE30E6D23FA7CD517891EB156070E88A5EA07B394B7468C72D2F`
for `fixed-1`. Both independent reviews accepted the measured DPI
scope and the caption source change. No model or physical input ran.
D9 participant review, the physical Ctrl+3 check and final scoring remain open.
