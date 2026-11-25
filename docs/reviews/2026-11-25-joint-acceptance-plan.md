# Real joint acceptance criteria and evidence viewer review

25 November 2026. User explicitly requested real harness + Relate/Mind host + native app
validation, no mocks, screenshot artifacts and visual criticism, followed by a human usability
review. Criteria are planned after the H14 qualification gate, not a passed runtime test.

[Case](../acceptance/joint-workflow.case.json):14steps,13functional and6visual criteria, four
real sessions, actual human composer approval,23/24to24/24, stale holders, exact words,
control exporter, receipts/source/check correlation, persisted reopen and owned closure.
[HTML manual](../acceptance/index.html) separates expected and actual outcomes, philosophy,
evidence slots and a115second proposed demo. No app screenshot is generated or substituted.

Both independent correctness/design reviewers accept the planning/viewer scope after:
- P1 unsafe closing-script embedding: literal JSON Unicode escapes plus hostile text
  roundtrip/two-script-element control.
- P2 false acceptance: viewer refuses accepted=true until a separate evidence gate exists;
  actual statuses/approval/step outcomes are explicitly unverified reports. Strict template
  fields reject actual or unknown observations.
- P2 stale actual-state messages: readiness/empty issues depend on template vs supplied trace.
- P2 private default output: all custom case/run inputs require explicit outside-checkout
  output, regardless of is_template. Only both canonical planning inputs allow public default.
  External-template and tracked-page byte sentinels cover the additional impersonation finding.

python tools/acceptance/test_render_manual.py:6tests passed, exit0.
python tools/acceptance/render_manual.py --check: current; identity/hash verified.
Offline Chrome DOM check:14steps,14actual slots,0appcaptures,awaitinghuman,noJSexceptions.
Two manual-page screenshots were visually unusable (tiled/black); retained privately as
tooling failures, not visual QA. Native control setup fails before inventory with kernel
assets OS3 after reset; alternative transport is closed. No app/harness/model launched.

User selected Bitdeer with GLM. BITDEER_API_KEY environment NAME is present; no value recorded.
[Official Bitdeer Claude Code setup](https://developers.bitdeer.ai/docs/guides/integrations/claude-code-cli)
documents its Anthropic-compatible endpoint and GLM mapping. Exact available model, explicit
scoped product route and current native control must be verified before actual inference.
No global setup or credit fallback. Actual-run template identity/model fields stay null.

Private evidence: D:\cq\c13\evidence\acceptance-manual-qa-9cc86638dc6f4a5391fcbff364c594a0,
including safety-final logs/exit, verified-2.json and unusable manual-only capture files.
Fingerprint coverage includes docs/acceptance and tools/acceptance; no cycle was found.
Final evidence certification, native workflow/visual execution, human approval/usability,
full platform acceptance and freeze/release requirements remain open.
