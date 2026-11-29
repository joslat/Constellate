# App handover recording integration — 29 November 2026

## Selected behavior and confirmed gap

The normal App handover exposes optional Read/Write/Edit tools but initializes Host observation
capabilities to false and passes no file/tool/root recorder callbacks to ClaudeHandoffRun.
Accepted native M24/M25/M26 verified those components through qualification wiring, not through
the normal App caller. Root and an independent read-only source audit confirm this concrete gap.

Connect the existing trusted owner sinks and helper assembly in LiveWorkspaceSession.Handover.cs.
Enable file observation only with existing explicit HandoverFileTools selection; tools/root recording
accompanies the configured handover. Keep private raw retention explicit and disclose it before Start.
Show actual retained observations without claiming task success, turn completion or Git coverage.
No new launcher, store, contract, framework or transport capability is needed. Preserve original
Start authorization/admission, exact notes, least-authority recipient, cancellation and retry semantics.

Implementation is isolated at D:/cq/aw1/d, branch codex/d-handover-recording, from ce9ea59.
Original checkout and accepted source/evidence remain untouched. Existing verification runner is reused.
Focused test setup uses real App/Host/Git/Relate with explicitly controlled recipient observations.
It is component wiring evidence, not an installed-native App workflow or visual acceptance.

## Verification status

Focused RED completed once with provider credentials removed:

```powershell
pwsh -NoProfile -File D:\cq\aw1\e\Invoke-AppChecks.ps1 -Label red-01 -Filter 'FullyQualifiedName~HandoverTests.HandoverStartPreparesPrivateRecorders|FullyQualifiedName~HandoverTests.HandoverRecordingPersists'
```

All4 cases failed as expected,0 passed/skipped; build0warnings/errors.527source inputs and476
compiled outputs stayed stable; both originals and both drains closed. TRX SHA256:
3D3DF22FA378A035C39FC1B90133933A334A3498118D18BC074397529B1E5751.

The bounded two-file App fix now enables matching Host capabilities and trusted callbacks,
uses the existing Hooks assembly and recipient, explicitly retains private raw output, discloses
that retention and shows only reported counts. File capture still follows HandoverFileTools.
No recipient transport capability or authorize/admit/cancel/retry semantics changed.

The affected HandoverTests suite completed once on the final source:

```powershell
pwsh -NoProfile -File D:\cq\aw1\e\Invoke-AppChecks.ps1 -Label green-01 -Filter 'FullyQualifiedName~Constellate.App.Tests.HandoverTests'
```

Both final independent reviews accepted with no required findings: correctness native_window_correctness_review; design native_ui_design_review. No paid run, GUI launch, full qualification or new platform
acceptance has run for this package. Existing owned-file06/07/08 and native tool/root acceptance
remain closed. Whole C9 and overall76/91 remain open. Existing actual native source-path evidence
will be reused where bytes are unchanged; installed-native normal-App acceptance remains separate.
## Accepted bounded result

GREEN01 passed21/21,0failed/skipped; build0warnings/errors (30.32s), test duration3m56s.
All527 source inputs and476 compiled outputs stayed stable. Original build44160 and test54740,
including their retained waits and both drains, are terminal. Final TRX SHA256:
8C911B2C581E56B2906D408FF194C9039BD8577D199AE54C8B29F92A02FDE67C.
The21 include all4 new recording cases and existing consent, exact-note/Git-drift, admission,
acknowledgement retry, cancellation/close and headless handover behavior.

Reviewed source5d2ad47b425d9c100d8690e513f0c4af4732fa19 is integratedb573882d7af77ba8d12f499eb1a091b63ccd680f.
All4 changed physical source files exactly match the tested input manifest at integration. No
Contracts, Host or Recorder core source changed. The existing native M24/M25/M26 lower-level
acceptance is reused; it is not a new installed-native App run.

Both reviews explicitly accept this bounded wiring/component result and preserve the missing
installed-native App and final joint/visual gates. No required findings. The headless test generated
6 frames; Root inspected the preview/action render: disclosure wraps, note and consent are visible,
and fixed Start/Close actions remain available. This is controlled headless rendering, not a
native screenshot, title-bar/mouse/DPI validation or a human usability score.

Runtime476 files plus6 headless frames are preserved in owner-private accepted-app-runtime.zip:
482 original files/483 entries, every original and entry hash verified. SHA256:
F8E573F9758CC8504966C241BB36946184670ABC3A8795A376A1F1D46813DEB6.
Frames also remain directly viewable under D:/cq/aw1/e/headless-frames. After archival and both
acceptances, only24 inactive generated bin/obj directories in the owned App checkout were removed,
recovering3.35GiB; D free6.84GiB. Source, original checkout/local changes, earlier failed runs,
private evidence and all reference projects remain preserved.

No new provider request, full solution/release qualification or other-platform acceptance ran.
Planning spend stays4.69/5USD,0.31 available; actual billing unknown. Mainb08d77f remains last fully
qualified main. Whole C9, actual App/harness joint acceptance, UI/human/current-platform and release
remain open; overall76/91 is unchanged. This closes the App wiring package4/4 only.

[Machine-readable expected/observed record](../acceptance/evidence/2026-11-29-app-handover-recording.json).
