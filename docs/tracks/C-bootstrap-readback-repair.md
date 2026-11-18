# B8 repair: explicit initial-assumption read-back

This remains the sole B8 live-phase package. The actual attempt45276 is retained as failed:
the first Importer reads an absent key, proposes the allowed initial assumption, then attempts
Write before a successful rule packet is returned. The recorder correctly fails closed.
No source behavior or human composer input runs. See the [actual-cohort review](../reviews/2026-11-18-actual-claude-cohort.md).

## Scope and ownership

Use the clean Recorder worktree on track/claude-bootstrap-readback from Main440a694.
The prior b7c6fe0 Recorder branch and App733f68a6 are preserved. The explicitly assigned
Track C owner changes only Hooks source/tests for this repair; Root owns shared docs/integration.

Clarify the central non-Fixer ClaudeCodingOptions.Prompt: writing requires a SUCCESSFUL current
rule packet. After the definite-not-found initial proposal returns, read_decision must be called
again for the same key, and its packet must return before Write. Preserve exact schemas, initial
literal assumption, importer discovery, isolated Control, task-only Fixer, no approval tools,
once ownership, bounded deadlines and fail-closed capture. No Host/Contracts/protocol-guard/
model/provider/global-setting or permission changes; no new abstraction or retry mechanism.

## Meaningful verification

Add the observed negative sequence for Importer and Control. Read the ABI successfully first;
acknowledge the exact initial head, then attempt Write with no delivered packet. Assert rejection
and absence of write/capture authority. Use synthetic test data, never copied actual transcripts.
The existing two real-Host/Relate initial-assumption cases remain positive coverage of the exact
head acknowledgement followed by its actual packet read. The failed actual attempt is the
prompt counterexample; new negative tests protect an already-correct guard and are not claimed
to fail on the old protocol implementation. Prompt clarity is source-reviewed; model compliance
still requires a new actual observation.

Freeze the exact diff/hashes/counts. Both independent correctness and design reviews run before
a single focused owner build/test grant. Proposed focused scope: two new negatives plus the two
existing definite-absence cases and two real-Host initial-assumption cases (expected6, subject to
the final freeze). The author retains its original runtime through terminal; no model execution.

After focused acceptance, Root integrates matching bytes and runs a clean full Release build,
the complete Hooks suite, App LiveCohortTests plus ClaudeWorkflowTests (33existing App cases),
zero-model headless startup and authored replay. Anchor all330 source paths to the accepted
1984-test source plus only the reviewed repair; retain exact test identities, original exits,
source copies/hashes and positive owner-close evidence.

This verification is proportionate to a central prompt-only change: it covers the affected
producer, real bridge/Host/bootstrap boundary and complete controlled App workflow. Unchanged
Store/Contracts/other suites retain their fresh full1984 baseline evidence. Do not call a scoped
pass a new whole-solution1986 pass or relax the frozen1984 verifier. Both final evidence reviewers
must accept this scope or identify a concrete additional check before another actual attempt.

## Actual execution gate

Preserve attempt1/its uncertainty and all older failures. Only a reviewed, verified source change
with explicit Root disposition can authorize one fresh actual cohort. It is never a resend of
45276 or a quiet resampling of unchanged behavior. Keep the same source-inspection and genuine
human-composer pauses, one original owner, all actual stale holders and truthful closure facts.
The story/LIVE/full A-H goal remain open until their original requirements are evidenced.