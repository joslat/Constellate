# D9: finite native UI, UX and design acceptance

Policy adopted 25 November 2026. D9 uses scored, specification-led review and bounded improvement
rounds.
D9 follows H15's real joint workflow and precedes feature-freeze acceptance. Planning this
rubric does not start redesign while H15 wiring is active. The fixed dates remain unchanged.

## Three different measurements

- The [progress tracker](../progress.html) counts accepted tasks within their recorded scope.
- H15:8/8 delivery checkpoints accepted. Current source a08e284/j11 passes14/14 actual
  steps,13/13functional criteria and6/6minimum visual checks with actual human composer input,
  four real roles and persisted provenance. See [accepted evidence](../reviews/2026-11-30-native-joint-acceptance.md).
- D9 aggregate: unassessed. Four categories have scoped reviewer ratings. Specification and
  task usability still need ratings. Missing observations remain unassessed.

The four small harness smoke briefs are additional scenarios: Claude read/artifact checks,
then gated Copilot BYOK equivalents. They do not replace the complete story; do not add model smoke probes merely to open this gate.
Historical actual Claude/headless acceptance remains valid at its own older source; it is not
an execution of the new Bitdeer/native-app case.

## Hard acceptance gates

H15 requires its real 14-step case, all 13 functional criteria and six minimum visual checks
with matching source, native harness/host/store/file/check evidence, actual human approval,
owned closure and native screenshots. No mocks, replay or controlled test can substitute for
that acceptance. The current HTML manual is a viewer, not an evidence certifier.

D9 then requires all of the following, regardless of numeric score:

1. H15 accepted, with source-pinned actual native evidence and no invented observations.
2. No open critical/high defect: data or permission harm, false approval/provenance/usage,
   blocked core task, unreadable critical content, keyboard trap or uncertain submission.
3. Actual user usability review completes the five tasks below, without coaching after the
   one-page legend. Record success, friction and elapsed time; do not invent user answers.
   Use the [operator notes](freeze-rehearsal.md#1-observe-the-five-task-walkthrough)
   to capture the participant's account.
4. Applicable specification rows are covered; deviations have an explicit scope/design
   decision and independent review. Required behavior cannot be dropped just to raise a score.
5. Both independent final reviews accept source, before/after captures, findings and evidence
   bindings. Mark D9 done only by coordinator acceptance with links to that record.

A computed score never marks D9 done. Missing evidence, user review, required
screen coverage or an unreported category keeps the gate open even at a reported 100/100.

## Score: 85 required; 92 optional

| Category | Weight |
|---|---:|
| Specification and intended use |25|
| Task usability and navigation |25|
| Visual hierarchy and readability |20|
| Controls and interaction |15|
| Accessibility and resilience |10|
| Story clarity and demo impact |5|

Two independent visual reviewers inspect the same native captures and interaction evidence
against the frozen rubric. Each category has three concrete checks in ui-ux-gate.json and a
0–4 rating: 0 unusable/incorrect, 1 major obstacles, 2 important friction, 3 clear independent
use with minor friction, 4 polished/consistent. Every rating cites evidence and reasoning.
Use the LOWER reviewer rating per category; disagreements of two or more points require
inspection/disposition. Do not average away dissent or infer subjective scores from test counts.

Score = sum(category weight × lower reviewer rating / 4). Required: at least85/100 AND
at least3/4 in EVERY category AND all hard gates passed. Null means unassessed; there is no
aggregate score until every category has both ratings. Weights and denominator stay fixed.
92 is a stretch target within the same budget, never a reason to reopen a passed gate.

### 4 December review planning

The four currently scoped lower ratings contribute 37.5 points across
categories with a combined weight of 50. The two remaining categories
each weigh 25. Holding the existing scoped ratings for this calculation,
the possible totals at or above the category floor are below.

| Lower specification rating | Lower task usability rating | Hypothetical total |
| ---: | ---: | ---: |
| 3 | 3 | 75.00 |
| 3 | 4 | 81.25 |
| 4 | 3 | 81.25 |
| 4 | 4 | 87.50 |

The final reviewers use current evidence for all ratings. The five-task
human review and applicable live specification checks remain open. The
aggregate is unassessed, and all hard gates still apply.

Both independent reviewers confirmed **3/4 for visual hierarchy and
readability** on the current `e662b83` viewer using the genuine j11
recording at 1440×900 and 1100×760. The category contributes 15 of
20 points.
[Current native visual review](../reviews/2026-12-03-d9-visual-readability-rating.md#current-windows-walkthrough-at-both-client-sizes)

## Specification comparison matrix

Current screens ABOVE “Earlier set” in screens.md are authoritative. Reference images are
labelled design previews; actual app captures remain separately labelled. Compare semantics,
visual hierarchy and intended interactions rather than demanding identical example data.
Approved Claude/BYOK harness order and documented deferred home-registry scope remain explicit.

| Row | Specification / design reference | Native check |
|---|---|---|
| S01 | application.md: frame; current mockups16/22 | Scope, content, inspector and composer; workflow tray and worktree bands; default1440×900 and minimum1100×760 logical units, recorded physical size/DPI |
| S02 | screens.md waiting / mockup19 | Assumption, proposal, human gate and exact-word delivery promise |
| S03 | impact / mockup20 | Superseded rule, real stale holders and unaffected control |
| S04 | fresh / mockup21 | Passing check→artifact→session→packet→rule→human words |
| S05 | timeline / mockups24/17 | Left-to-right lanes, deliveries, observed workflow/agent grouping and linked inspector |
| S06 | memory / mockup25 | Basis, current/replaced revisions and retained selection |
| S07 | presence / mockup26 | Honest supported-account/workspace state, age and unknowns |
| S08 | budget / mockup27 | Observed versus user-entered values; unavailable is not zero or permission |
| S09 | hand-over / mockups28/23 | Second-harness identity/path and available/disabled states and actual human authority; no automatic transfer |
| S10 | settings / mockup18 | Observed settings and explicitly unsupported controls |
| S11 | talking / mockup14 | Addressee, focus, pending/send feedback and composer semantics |
| S12 | kit / mockup15 | Night palette, typography, glyphs and consistent custom controls |
| S13 | visual language: shared views; mockups16/17/22 | One selection, clock, filter; shapes/hues, owned runs and worktree bands retain meaning |
| S14 | visual language: honest states | Not reported, last known, failed refresh and unconfirmed action stay truthful |

Every applicable row records pass/fail, source clause, actual artifact IDs/hashes, viewport,
reviewer and any difference. Current workflow/run screens16/17, worktree screen22 and second-harness screen23 must be inspected against genuine
retained observations in their approved scope; where a state cannot be produced, record an
explicit reviewed applicability disposition rather than silently omitting it. No additional
harness/model call is required merely to decorate a capture. Existing deferred/unsupported functionality stays explicitly
excluded under its approved scope, not silently passed. Broad three-person reading research
in the visual-language reference remains additional evidence, not a study claimed here.

The [reviewed workflow and Memory decisions](../reviews/2026-12-03-d9-specification-disposition.md)
record which observations apply to `observed-subagents-v1` and how the live
Memory acts differ. The specification gate still requires the remaining
applicable implementation and native evidence.

The `31bbd1e` viewer adds S12 and S13 observations at both Windows sizes.
It verified four-second playback, Pause, entrance glow and departure of
the controls. It also verified continued file-mark arrival across the
next event, removal of its hit target on rewind, and Less motion. The
in-process checks used the genuine j11 recording. Human review and final
ratings are still pending.
[Native playback](../reviews/2026-12-03-view-docking-and-walkthrough.md#native-playback-and-transport-motion-on-the-participant-viewer) · [Native file mark motion](../reviews/2026-12-03-view-docking-and-walkthrough.md#file-mark-motion-during-adjacent-replay-steps)

The `1b8a500` participant viewer added headless and native evidence
for S04 and S13 at both sizes. The passing result opens the exact human
sentence in Inspector. The recorded file and check follow Start, End and
full playback in Conversation. The five participant tasks and physical
Ctrl+3 remain open.
[Current native verification](../reviews/2026-12-03-d9-interaction-rating.md#native-windows-startup-and-playback)

Two independent reviewers accepted the retained C16, WT2 and C21
observations on the same `1b8a500` build at both Windows sizes. The
captures cover observed child grouping, worktree selection across views
and the hand-over request, context receipt and final native confirmation
at separate recorded clocks. The result supplies recorded-state evidence
for S05, S09, S13 and S14.
[Current variant checks](../reviews/2026-12-03-d9-specification-disposition.md#current-conversation-build-on-the-retained-variants)

The same viewer preserves a controlled unsent draft in Inspector during
a local Relate outage at both Windows sizes. Approval is disabled during
the outage. Reconnection restores editing at the same recorded clock.
This supplies current S02, S11 and S14 fault evidence.
[Inspector reconnect evidence](../reviews/2026-12-02-d9-takeover-evidence.md#current-inspector-draft-through-a-ledger-outage)

The current viewer also exercised the native panel actions in S01 and S13.
Both rails animated in and out. The Inspector grip changed the width, and
the preferred width returned after a minimum-size window round trip. Both
the selected check and replay clock were retained across docked navigation.
[Native panel evidence](../reviews/2026-12-03-d9-specification-disposition.md#docking-and-width-restoration-on-the-participant-viewer)

A separate native check reached the exact 1100 × 760 logical minimum at
100% and 175% display scaling and kept the selected result visible across
the monitor move. The immediate 175% arrival and the explicitly requested
minimum are recorded separately. [Mixed-DPI evidence](../reviews/2026-12-03-d9-specification-disposition.md#mixed-dpi-minimum-and-missing-row-captions)

The prepared `e662b83` viewer reapplied the same five native samples with
the packaged App and clarified missing-row wording. It kept the original
j11 history and verified the same selection and clock. The participant
check remains open. [Current prepared viewer](../tracks/H-release-candidate.md#windows-walkthrough-kit-with-the-clarified-row-labels)

Five actual user tasks: find the current importer rule; distinguish pending from approved;
identify the unaffected control and stale work; follow the passing result to its human sentence;
and move Workspace→Timeline→Memory→Workspace while retaining context. Record where help was
needed. Core approval/provenance semantics must be understood correctly.

## Bounded review and fix rounds

R0: capture and score the baseline; user review and both visual critiques produce one ranked
issue list. Freeze source/spec/rubric hashes. Preserve original evidence.

R1: one fix batch, at most five highest-impact issues, then affected checks and paired native
before/after evidence. Rescore changed categories and reuse unchanged evidence only if still
applicable. Record each finding as fixed, retained with rationale, or outside approved scope.

R2: one final batch on the same rules, then final scoring and review. Two fix rounds maximum;
no third silent polish loop. Cosmetic preferences alone cannot generate another round.

At pass: accept D9, freeze the UI baseline and continue to frozen recording/release work.
New regressions reopen only the affected requirement with recorded evidence. At the cap or
4December freeze if failing: stop the loop and explicitly replan/cut optional scope in the
build-plan order, or record the remaining blocker. Do not lower85, fabricate evidence, move
the date or waive core safety/approval/provenance. Any threshold/scope amendment is separately
recorded and reviewed under standing authority, with the old failed assessment retained.

D9 remains unscored. Complete specification-screen coverage, the actual five-task usability
review and both reviewers' remaining specification and task ratings are still required.
H15 is accepted on a08e284 with
current real native/human evidence. Its retained five visual findings seed R0. The generic
manual does not certify evidence; the source-pinned independent review and coordinator acceptance
are recorded separately. Frozen Windows qualification, native macOS and remaining release
requirements remain open. No threshold, weight, iteration cap or core protection changed.
