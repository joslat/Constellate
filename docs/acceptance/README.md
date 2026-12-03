# Real joint workflow acceptance

## Current acceptance

**H15 is accepted at 8/8.** The 30 November Windows run `j11` on `a08e284` passed
14/14 actual steps, 13/13 functional criteria and 6/6 minimum visual checks. It used
four real Claude Code roles, a human composer approval, and a same-workspace reopen
with 140 recorded events. Both independent reviews accepted the evidence.
[H15 acceptance record](../reviews/2026-11-30-native-joint-acceptance.md)

**D9 remains open and unscored.** The five-task usability check uses the verified
Windows read-only viewer for the genuine saved history. H10 needs a separate live
run on the frozen candidate with a fresh human composer approval.
[Five-task walkthrough](ui-ux-legend.md) · [D9 gate](ui-ux-gate.md) ·
[Release plan](../tracks/H-release-candidate.md)

## Case and report viewer

The [case viewer](index.html) shows the planned workflow, visual criteria, empty
evidence slots and demo outline. The machine-readable case and empty trace template
are beside it. Regenerate the checked-in page with:

    python tools/acceptance/render_manual.py

For an actual private run, pass `--run <private-run.json> --output <private-index.html>`.
Use an explicit output outside the checkout. The viewer labels actual run status
and approvals as unverified reports and refuses `accepted=true`. The separate
review record certifies the accepted run. Templates reject actual observations,
approvals and pass claims. Run the six viewer checks with
`python tools/acceptance/test_render_manual.py`.

Raw logs, credentials and transcripts stay private. Capture native screenshots
from the owned Constellate window and drive the harness through its real
CLI/controller. The composer approval remains a human action.

## Retained preflight and failures

Earlier Windows control, recorder and CLI results retain their original scope.
The caption repair `5325112` passed its bounded native controls check. Real retry 03
received R1 and stopped before the artifact write. The original control preflight
failed before initialization with `Transport closed`.
[Window controls](../reviews/2026-11-30-native-window-controls.md) ·
[Advisory retry](../reviews/2026-11-30-real-demo-advisory-throughput.md) ·
[Control preflight](control-preflight.json)

The first provider probe returned HTTP 403. The later catalogue, message and
native Mind-read probes succeeded. Independent serving identity and billing
remain unverified. The four individual harness smoke scenarios keep their own
requirements and evidence.
[Provider preflight](provider-preflight.json) · [Provider follow-up](provider-readiness.json) ·
[Actual harness record](harness-readiness.json) · [Smoke scenarios](harness-smoke.cases.json)
