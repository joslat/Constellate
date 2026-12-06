# Independent Windows readability and story review

3 December 2026, source `0923b59a922b2d9aebeabb9127b91d2e0a0c5572`.
Both reviewers rated **Visual hierarchy and readability 3/4** using the
existing D9 scale. They independently confirmed the same category rating
after the two findings were addressed in `9078505`. The overall score
remains unassessed.

| Frozen criterion | Reviewer A | Reviewer B |
|---|---|---|
| Current roles, words and 23/24 and 24/24 outcomes are legible | The compact Workspace comparison and native caption clicks show readable role and file labels, the two results and the exact sentence. The Inspector keeps the selected outcome and words prominent. | Both measured viewports retain the roles, file names, both outcomes and the exact words without clipping the primary content. Waiting, Memory and Timeline retain their relevant facts and the Inspector. |
| Night typography, spacing and state hierarchy support the reading order | The overview and Inspector put the result and words first. The lower Timeline lanes remain available by scrolling. Earlier sampled Full Detail contrast supports the unchanged Timeline palette. | The named roles, warning and result marks distinguish visible states. Smaller raw identifiers stay subordinate in Full Detail. The focused motion caption and proposal receipt heading add minor friction. |
| Default and minimum-size captures retain critical content | Paired 1440×900 and 1100×760 captures at scale 1 retain the critical words, labels and results. | The same measured Windows captures keep critical labels visible. Memory scroll preserves the selected result and clock. |

The exact published App hash was
`2CFF3B63A904E2A120BA3E401363880F08CD0FBF54F956CF18546D6562E4C74A`.
The private evidence is under `.relate/d9-current-readability-20261203`.
The [compact-label report](2026-12-03-compact-workspace-labels.md)
pins the Workspace comparison. The later `candidate-minimum-review`
capture adds Waiting, Memory and Timeline at 1100×760 and scale 1. It
closed with exit 0 and retained the same App and recording hashes.

Two minor findings apply to the reviewed source. In Timeline the shared
focus outline touches the last letter of **Less motion**. In Waiting the
delivery list below the selected proposal can be read as describing that
proposal. The visible top statement identifies the proposal as unapproved.
The delivery list actually selects receipts for the rule in effect at
the recorded time. The source binds every displayed packet to that head.

The [earlier Timeline contrast measurements](2026-12-02-d9-takeover-evidence.md#settled-full-detail-contrast)
support only the sampled palette and settled states. The human
walkthrough, full specification review and frozen release gates still
need their own evidence. No other category received a final rating in
this review.

## Candidate after the fixes

Both reviewers accepted the native minimum-size findings on
`9078505b3b7677218cc045ea9cbfefef4e0ee912`. The focused label remains
readable with the box checked or unchecked. The Waiting Inspector assigns
the same Importer and Proposer receipts to the rule in effect and keeps
the unapproved proposal explicit. The exact published candidate was also
captured at the default size with the 24-row result, words and graph
visible together. In Full Detail some secondary identifiers remain small
or abbreviated, and the lower lanes require scrolling at minimum size.
Both independent category ratings are 3/4. [Candidate evidence](2026-12-03-checkbox-focus-and-receipts.md)

## Story clarity and demo impact

Both reviewers used the same rubric and rated `9078505` independently.
Reviewer A rated the story **3/4** and Reviewer B rated it **4/4**.
The rubric records the lower **3/4**.

| Frozen criterion | Evidence both reviewers accepted |
|---|---|
| Understand the recovery, correction and fresh-session result | The accepted live j11 recording establishes 23 of 24 rows with row 17 missing, the human correction and a fresh Fixer receiving the revised rule before the 24-row check. The exact candidate's Waiting and Impact replay shows the proposal, the earlier-rule recipients and the separate Control. |
| Trace the passing check to the exact human sentence | The latest App's settled default-size view shows the passing path through the Fixer's file and received revision. The Inspector opens the recorded source turn at the same clock. The separately curated Relate snapshot returns its own complete, matching one-row proof. |
| Short rehearsal with honest source labels | The 1:50 captioned edit labels recorded playback and snapshot output, with placeholders for the live proposal, approval and Fixer receipt. The separate 32-second native clip records the actual read-only replay interaction. |

Reviewer A reserved 4/4 because the rehearsal has three live placeholders
and the native final query shot still needs recording. Reviewer B
considered the source-labelled rehearsal complete for this rubric
criterion. Both distinguish the rehearsal from the fresh frozen H10
recording, final H4 snapshot and the actual five-task user walkthrough.

The exact 9078505 Windows captures are in
`.relate/d9-check-focus-20261203/candidate-default-review`. The Impact
selection at 17:27:06 shows 23 rows and missing row 17. Passing restores
the selected 24-row check at 17:29:14. The exact-source-turn view displays
the sentence and author at the same time. The viewer exited 0 with the
App and genuine history pins unchanged.
[Accepted live workflow](2026-11-30-native-joint-acceptance.md) ·
[Video rehearsal](../tracks/H-demo-and-submission.md#offline-rehearsal-and-submission-draft)

## Final source comparison

Both reviewers carried their ratings forward to `3f0c1a5`. The native
comparison confirms that closing the graph keeps the explicitly opened
source turn and exact words visible in the Inspector. The compact
round trip before opening the sentence stays compact. The remaining
Full Detail readability limits and rehearsal placeholders are the same.
[Exact App and replay evidence](2026-12-03-retained-sentence-inspector.md)

## Polished Windows package

Both independent reviewers rated **visual hierarchy and readability 3/4**
on the packaged App from `48220c1`. They viewed six native j11 frames at
each of 1440×900 and 1100×760 at 96 DPI. Workspace samples show the
23-row failure and the 24-row pass. Waiting shows the proposal. The
passing source view and both Timeline detail levels keep the selected
result and exact recorded sentence visible. The separate exact-package
Navigator probes used the public recording.

| Criterion | Reviewer A | Reviewer B |
|---|---|---|
| Roles, words and results | The key roles, files, missed row and two outcomes are legible. The exact sentence, author and time are visible in the passing Inspector. | All four roles and the selected results stay distinct. Waiting explicitly shows the proposed words and their approval state at the selected clock. |
| Reading order | Night chart hierarchy leads with the selected result and words. Timeline Full Detail gives the workspace ID more prominence than the descriptive heading. | The selected result and proposal take priority. The new Relate diagram remains subordinate in the title bar. |
| Critical content at both sizes | The primary content and clock stay visible. Narrow Mixed graph fit leaves room for few captions with both rails expanded. | Both sizes keep the main controls and critical words. Small secondary captions and the lower Full Detail lanes still need graph zoom or scrolling. |

Both six-frame processes exited 0 with empty standard error. All 669
kit files, 121 viewer files and the original j11 history retained their
hashes. The two traces and twelve images are bound in
`.relate/freeze-polished-20261203/readability/verification.json`, SHA-256
`C022B4653CD7D1C76090A11728597E655EF16E156C5D2E3BC94EA5003D27E06B`.
The review used read-only data with no physical input or model call.
The participant review and overall D9 score remain open.

## Conversation build at both Windows sizes

Both independent reviewers rated visual hierarchy and readability
**3/4** for the current `1b8a500` participant viewer. Each reviewed the
same sixteen native frames, eight at 1440×900 and eight at 1100×760, at
96 DPI. They traced Waiting, Impact, Passing and the exact sentence,
then examined both Timeline detail levels, Conversation and Memory.
The 140-event j11 recording supplied every frame.

| Readability check | Reviewer A | Reviewer B |
| --- | --- | --- |
| Roles, words and outcomes | The four roles, failed 23-row result, missing row 17 and passing 24-row result are legible. The approval wraps fully in Inspector at both sizes. | The 23-row failure and 24-row pass are distinct. Inspector makes the unapproved proposal and receipts for the current rule clear. Conversation gives the recorded file and result their own place. |
| Night chart hierarchy | The selected result leads. Full detail gives long identifiers more prominence. Compact graph annotations and timestamps take more effort to read. | Selected cards, result shapes and Inspector create a clear reading order. Muted relationship and clock labels take more effort at minimum width. |
| Critical content at both sizes | The result, approval, clock and replay controls stay visible. Later Timeline lanes and Memory comparisons require scrolling at minimum size. | Primary facts remain legible. At minimum size the Timeline viewport cuts into the next lane, and part of the Memory comparison is below the fold. |

Both capture processes exited 0 with read-only replay and the composer
unavailable. The exact App, all 121 viewer files and the original j11
recording retained their hashes. The traces and image pins are in
`D:/Constellate/runs/Constellate-D9-Readability-1b8a500-20261204/verification.json`.
Its SHA-256 is
`8E268FDD8B225F345E79BB8721491B8F009C0213CC25085ABE13795CB71723F5`.

```powershell
$review = 'D:/Constellate/runs/Constellate-D9-Readability-1b8a500-20261204'
Get-Content -LiteralPath (Join-Path $review 'verification.json')
```

Neither reviewer found a blocking defect in this category. The 3/4
rating contributes 15 of 20 points. The five-task participant review,
physical Ctrl+3, remaining specification checks and overall D9 score
remain open. No model call ran.

## Current Windows walkthrough at both client sizes

The exact `e662b83` participant viewer rendered the original 140-event
j11 history at 1440×900 and 1100×760, both at 96 DPI. Each size has
native captures of Workspace Passing, Workspace Impact, Waiting, the
exact approval, both Timeline detail levels, Conversation and Memory.
The change since the previous readability review is the shared
missing-row wording. The failed result now shows **Missing row: 17**
in Inspector. The passing result and its approval remain visible at both
sizes.

Both independent reviewers rated the current viewer **3/4** for visual
hierarchy and readability, contributing 15 of 20 points.

| Frozen check | Reviewer A | Reviewer B |
| --- | --- | --- |
| Roles, words and outcomes | Workspace distinguishes the 23-row failure with row 17 missing from the 24-row pass. Waiting and Passing preserve full words and authorship in Inspector. | Both sizes show all four roles and both results. Waiting marks the proposal unapproved. The exact-sentence and Memory views show the approval in full. |
| Night chart reading order | Inspector leads with selected facts. Result glyphs and text distinguish outcomes. Conversation keeps read-only session, file and check information separate from rule evidence. | The selected evidence leads, with colour supported by text and glyphs. Technical IDs draw attention in Full detail. The passing Inspector says **Stopped at row 17** alongside **Missing rows: none**, so the recovery test interruption needs context. |
| Critical content at both sizes | The main facts and controls stay visible. Narrow Timeline lanes and Memory history need scrolling, and small graph annotations take more effort to read. | The selected result, exact words, tabs and replay controls stay legible. Lower Timeline lanes need scrolling at minimum width. Some graph annotations and one secondary Workspace line need Inspector or scrolling. |

The reviewers found no blocking defect in the sampled readability
scope. The remaining secondary detail and interruption wording limited
the rating.

The capture processes exited 0 with empty stderr. The 121 viewer files,
App module and original recording kept their hashes. The trace checks
confirmed a disconnected, read-only viewer with the composer unavailable.
No physical keyboard input or model call ran. The image and trace pins
are in `D:/Constellate/runs/Constellate-D9-Readability-E662B83-20261204/verification.json`
with SHA-256
`CD4A80810009C7A0370404432D796BDA75533415A44B208FF14DB6881BCD55A5`.

```powershell
$review = 'D:/Constellate/runs/Constellate-D9-Readability-E662B83-20261204'
dotnet build "$review/probe/Constellate.NativeReadabilityReview.csproj" -c Release --nologo -p:NuGetAudit=false
python "$review/run_verified_readability.py"
python "$review/Verify-ReadabilityCaptures.py"
```

The build had zero warnings and errors. Both Python commands exited 0.
These commands used a fresh evidence directory for the capture outputs.
The five-task participant review, physical Ctrl+3, remaining applicable
live specification and overall D9 score remain open.
