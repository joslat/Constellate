# Recorded-sentence Inspector continuity

3 December 2026. Fix source `3f0c1a515ed73f3793b8c9e5bcebd8a5279d3592`.
On the preceding Windows App, explicitly opening the exact sentence
from the passing result showed its author and source turn. Hiding the
graph then removed the entire Inspector while the selected turn and
clock remained set. The summary still displayed the approved sentence.
The native reproduction stays in
`.relate/d9-check-focus-20261203/candidate-default-review`.

The exact-sentence button uses the existing explicit-inspection action.
That action keeps the Inspector open and selects the same recorded
turn. Opening and closing the graph without inspecting the sentence
still returns to the compact summary. This fixes a context break inside
the current D9 round.

## Checks

The controlled regression on the prior source failed at the Inspector
tab visibility assertion immediately after hiding the graph. The same
test assembly passed the regression and all 24 affected cases on the
fix. The Release build reported zero warnings and errors. The test
checks the initial compact view, passive graph round trip, explicit
selection, visible exact words, unchanged clock and read-only composer.

- The failing method was
  `WorkspaceStoryTests.ExactSentenceInspectorRemainsVisibleWhenRecordedConnectionsAreHidden`.
- The green run covered `WorkspaceStoryTests`, `KeyboardContinuityTests`
  and `DetailLevelPresentationTests`.
- Test DLL SHA-256
  `B7628C2133FF18439BFD6AA4EF0E396C8EEE8343B498D70764D9559D4BD72FAD`.
  The corrected failure and passing XML receipts are under
  `.relate/d9-retained-sentence-20261203`.

Both independent reviews accepted the source and paired headless
evidence. The first test setup run remains in the same directory.
Its initial child-visibility assertion was replaced with the actual
Inspector tab observation before the defect reproduction.

## Native Windows comparison

At both 1100×760 and 1440×900, scale 1, the exact packaged App kept
the same words, author, source turn and 17:29:14 replay clock visible
after hiding the graph. The minimum-size passive round trip returned to
the initial summary with its Inspector hidden. Replay remained
read-only. Both viewer processes exited 0 with stable App and genuine
j11 input hashes.

The settled minimum frame `candidate-minimum/09-sentence-retained.jpg`
has SHA-256
`EAB35502487350673434AC8A0EDFB8898B64332DE41BE83A9CEA58168A8241A8`.
The default frame `candidate-default/07-sentence-retained-settled.jpg`
has SHA-256
`6A82C387BEC035A6A52B6818A4877F2E0CA827CF6F7604D9C4144D5C4670B8C6`.
Both independent reviewers accepted the native repair and carried
forward their visual and story ratings.
[Ratings and remaining limits](2026-12-03-d9-visual-readability-rating.md)

The clean Windows kit has 669 files. The packaged read-only Relate CLI
returned the same exact one-row proof from the retained recorded
snapshot and left its SHA-256 unchanged. Both relocated keyless replay
routes returned 24 rows and the exact sentence. The five Relate and 18
Copilot notice checks passed. Two bounded headless starts kept the
same workspace identity and launched no CLI or model. The private
`kit-verification.json` and both startup receipts retain the results.

The published App SHA-256 is
`B006BA56C1EBD1E973DFA9DB97C0FE89138F5A30280ABF165E79548DC6FEF083`.
The manifest SHA-256 is
`2808D50C22B16C27B0037C0ACDDE60D248753F6442A23FD2B1F9EA1B88C97443`.
The exact published Windows App subsequently passed all 645 component
tests in one run. The five-task user repeat, fresh human composer
approval, full native Windows confinement and native macOS
qualification still need their own evidence.
[Full Windows App run](2026-12-03-windows-app-source-suite.md#current-retained-sentence-published-binary)
