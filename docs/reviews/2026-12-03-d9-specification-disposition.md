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
| **Give to session** | Shows the selected revision's exact words and one eligible present recipient in the composer. The human confirms. A matching observed delivery uses the existing `sent by you` basis, and retains the exact revision and recipient. |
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

Native Pin evidence and the implementations of Give to session and Retract
remain required. The prior G4/D8 bounded live search acceptance
covers its separately approved owned connection. The recorded walkthrough
uses read-only Memory and its unavailable search state. Search hits and
review actions in replay remain evidence navigation.
[Memory screen](../design/screens.md#memory-one-rule-and-its-revisions) ·
[Graph actions](../design/graph-visual-language.md#acting-on-the-graph) ·
[Delivery design](../design/application.md#deliveries) ·
[G4/D8 review](2026-11-19-memory-search.md#final-disposition-and-commands)

### Remaining live delivery and retraction

Two independent source reviews checked the open actions. The owned Claude
runner sends one launch instruction and then closes stdin. The four-role
App route exposes the next role launch. An observed `read_decision` tool
return can prove a read after launch. A composer **Give to session** needs
an owned transport that can deliver the exact selected revision to an
eligible existing recipient after the human confirms. The ledger's
existing composer delivery shape records the evidence once delivery is
observed. [Owned Claude runner](../../src/Constellate.Recorder.Hooks/OwnedStandardCliRun.cs) ·
[Delivery projection](../../src/Constellate.Store.Relate/LedgerProjection.cs)

**Retract** needs the human's exact reason, the applicable shared-mind
review, and a retraction state that governs future issuance while keeping
the original revision and receipts available in history. A successful
local export establishes that the Markdown was written. The current shared
validation uses approved and superseded revisions. Any implementation
must enforce the new delivery rule at issuance, including explicit
revision requests and unkeyed recall. Both actions remain open.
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
and worktree captures keep their earlier source pins. Owned Memory actions
and the D9 score remain open.
[Native j11 evidence](2026-12-03-d9-interaction-rating.md#native-j11-at-both-windows-sizes)
