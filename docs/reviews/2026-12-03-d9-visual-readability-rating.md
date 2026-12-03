# Independent Windows visual readability review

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
