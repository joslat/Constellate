# Public live checkpoint workflow (D10)

Implementation candidate: `9818a24aa716392e087ec5b4109e82af212ac2e4`, following
`b6b20eb`, based on accepted backend `b344e09`. Integrated as `44d2aae`.
Scope: eleven App source/test paths. This is a controlled headless workflow increment,
not completion of the actual Copilot story, a whole track or native/manual acceptance.

## Behavior and design

The owned live window exposes the existing fixed start, immutable source preview, explicit
local-run acknowledgement/check, retained Proposer, human composer, original Fixer, corrected
preview/check and recorded provenance actions. It retains one original UI action and joins
its cancellation/drain on close. Opening, refreshing and navigating launch no source/task.
Borrowed connected windows preserve their existing authenticated human composer without
generation/check actions; replay remains nonmutating. Human words are never prefilled.

Readiness presentation reuses the actual backend admission predicates; fresh backend checks
remain authoritative. Source previews retain full artifact identities/digests and verified
bytes without exposing private paths. Measurements, receipts, canonical readback, projection
and uncertain recording outcomes are displayed separately. The current/configured heading
uses the actual initialized bootstrap context and disappears outside owned current-live mode.
No contract, writer, approval policy, model selector or workflow framework was added.

## Independent reviews

- Correctness: `contract_tool_review`, final candidate closed with no remaining material
  findings. Initial review found installed assumption heads incorrectly captioned as pending
  replacements because both have state `proposed`. The owner reproduced three installed-head
  failures while the actual pending case passed, then reused `PendingProposals` membership
  for both caption and Conversation. Four canonical regression cases now pass, including the
  independent control after exact composer approval. Contracts/projection semantics unchanged.
- Design: `lifecycle_design_review`, final candidate closed with no required findings.
  Responsibilities, existing boundaries, lifetime ownership, truthful labels and the three-path
  caption repair were checked. Both reviewers verified the immutable eleven-path scope, clean
  candidate, final hashes and whitespace. Reviewers did not edit source.

## Verification and limits

Exact component commands and controlled render comparisons are retained in
[LiveWorkflow.md](../../src/Constellate.App/LiveWorkflow.md).

- Owner final focused run: 74 passed, 0 failed, 0 skipped; exit 0; original 38447, 47.2042 s.
- Owner final full App run: 275 passed, 0 failed, 0 skipped; exit 0; original 52491, 1.6183 min.
- Independent final focused command, with `--no-build --no-restore` and the documented filter:
  74 passed, 0 failed, 0 skipped; exit 0; original 46322, 46.8829 s. No source changed afterward.
- The public-button test uses real Relate/HTTP/MCP/CheckRecorder and explicitly test-authored
  source. It measures R1 23 rows/missing 17, sends exact whitespace/Unicode composer words,
  runs the original controlled Fixer and measures R2 24/24 with the actual recorded path.
- Five controlled headless images were compared with current Screens 19/20/21/24/25.
  These are labelled controlled renders, not native screenshots or model-produced evidence.

Root's integrated full solution run on `44d2aae` terminates exit0 (original83629): all11 suites,
1272 passed,0 failed,0 skipped. Command:
`dotnet test Constellate.slnx -c Release --no-restore -m:1 --logger "console;verbosity=minimal"`.
Counts: Contracts123,Store64,Mind6,Host84,AHP564,Hooks4,App275,Checks31,Fixture61,Budget59,
Memory1scaffold. Current authored replay original52879 exits0:
`./demo/replay.ps1 -Verify -Moment Passing`. It reports21 authored events, onlychat1stale,
the expected passing-check path to the authored sentence and UiInitialized=false. Exact owned
PID60128 is absent afterward. This replay executes neither a recovery check nor a harness.
Reviewed checkpointa9b27ac is published. Current-source
[CI43930514941](https://github.com/joslat/Constellate/actions/runs/43930514941) completes successfully:
Windows133521351404,macOS133521351430,Linux133521350826. All3 build/freshness steps pass;
each decoded log contains11 suites,1272 passed,0 failed,0 skipped. No actual SDK/model generation, native UI,
computer use, browser automation, reference execution or genuine human approval ran here.


## Progress-document review

Both independent reviewers checked the current report, metadata limits, tracker and selected
progress fields read-only. Design found no required findings. Correctness caught a stale current
D-row reporting260 tests and deferred UI; Root corrected it to reviewed D10/App275 with integrated
verification pending. Historical backend260 remains in its original evidence. The current E-row
also now reflects accepted H9 rather than an outstanding backend platform gate. No runtime
behavior changed and no test repeat is required for these evidence-copy corrections.


## Increment accepted

D10 is accepted after current CI43930514941 on publisheda9b27ac completes successfully on
Windows133521351404,macOS133521351430,Linux133521350826. Each decoded log contains11 suites,
1272 passed,0 failed,0 skipped; all3 build/freshness steps pass. The published runtime/test/build/
CI inputs exactly match locally verified44d2aae (`git diff --quiet` exits0). No source changed
after the closed final reviews. Windows reports attached crash capture/no second-chance access
violation observed and startup exit-before-readiness not-reported; this does not fix or explain
the older native incident. No unchanged full-suite/replay repeat is needed for tracking-only edits.

This accepts the controlled public-workflow increment. Whole live-phase, whole-track, actual
four-chat/model/human and native/manual acceptance remain open. F3 quota semantics is the next
active package within this same live phase; later collaboration additions remain planned.


The independent close-out correctness review caught a stale intermediate CI paragraph above
the final acceptance section; Root replaced it with the same terminal all-platform results.
Current tracker/task status and scope were otherwise accepted. This is an evidence-copy repair,
with runtime inputs unchanged.

The independent close-out design review also caught the old word "deferred" for D10 in the
dependency-map refinement table. Root corrected it to accepted controlled public workflow UI;
the separate native/manual acceptance remains open. Both close-out findings are documentation
only and change no accepted code, gate or test evidence.
