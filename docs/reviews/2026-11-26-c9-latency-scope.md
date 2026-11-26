# C9 next bounded increment: truthful local callback latency

26 November 2026. Proposal under the existing C9 scheduling authority. No source edits or
implementation worktree exists for this increment yet.

The prior owner-bound outbox recovery increment is accepted and published as `a69d4c8`.
Clean `33915cd` passed 3,029 tests, all 12 stages and both independent final reviews. Original
main is cleanly synchronized; all failed runs and sealed engineering/qualification evidence remain.

Root and separate read-only maturity/design agents inspected the current implementation.
`StandardCliLaunch` still disables all hooks, the fixed coding protocol rejects hook_* frames,
file capture proves only permitted completed writes with quiescent bytes, and there is no Git
watcher or measured arrival path. Reusing root Stop as SessionEnded or watcher proximity as
file authorship would weaken existing protections. Broader adapters remain open.

Select a narrowly labelled **complete-frame callback entry to confirmed callback completion**
measurement in the existing owned Claude producer. A confirmed frame includes every derived
observation's validated, durably saved, journal-checked receipt. It excludes native occurrence,
pipe backlog, exact store commit and UI arrival. Return an immutable timestamped bounded snapshot
through actual production ClaudeCodingFacts and controlled acceptance JSON. Missing timing stays
not reported; operational results, credentials, canonical bytes and journal format stay unchanged.

[Concrete acceptance brief](../tracks/C-cli-receipt-latency.md).
The maturity assessment recommends this exact existing production seam; independent design
assessment prefers it to a broad attribution/authority expansion, provided the full callback is
measured rather than only the first raw receipt. Concrete independent correctness and design
scope reviews are pending. No implementation, tests, builds, model/provider request, native UI,
reference execution or C12 work has begun. Overall stays 76/91; H15/D9 and platform/human/release
gates remain open. H15 retains its immutable qualified2159 candidate and priority on resumption.

## Concrete scope review

Independent design scope review accepts the concrete brief with no required findings.
Reviewed SHA256: `C63171409F9C24AD9FC8B5395066B5E3303FA13B9613A2D9ECBE7C361F12CC40`.
Whole-callback measurement, real facts propagation, bounded immutable snapshots and explicit
missing timing are accepted. Implementation must keep timing neutral in both directions:
unavailable timing may neither promote nor demote operational outcomes, suppress errors,
extend deadlines or change ownership. Correctness scope review remains pending. No source
worktree or edits are authorized for this increment until both concrete reviews accept.

Correctness scope review identified required P2 clarification Scope-L1: distinguish same
(run, ordinal) reentry from a different ordinal that repeats a native UUID, and define actual
callback coverage. Root amended the brief: preserve first-key timing without a second sample,
report rejected reentry separately, retain distinct entered-callback rejection coverage, and
leave pre-callback buffered/unparsed/dropped input unknown. Original protocol rejection stays
unchanged. Updated brief SHA256: `C887B4EDECC7FA57989B8373C7A415DB9517B8F62A4BDE1ED5306F80F746AF1F`.
Both reviewers must recheck this concrete clarification; no source edits have begun.

## Final scope acceptance

Independent correctness and design reviewers both accept the amended concrete brief with no
required findings. Both verify SHA256
`C887B4EDECC7FA57989B8373C7A415DB9517B8F62A4BDE1ED5306F80F746AF1F`.
Scope-L1/P2 is closed. The selected package may now proceed to an isolated Hooks worktree,
honest missing-capability RED checks, implementation and affected/component verification.
Source and final artifact reviews remain required. This accepts the plan only: no new metric,
actual harness latency, whole-C9 or native/human/release acceptance is claimed.

## Isolated implementation assignment

Root committed/published the accepted scope as `a7506baa7f1dc49c8015d92841d46b92c3935dcd`.
Original main is cleanly fast-forwarded; qualified build/public inputs remain unchanged.
New clean active worktree `D:/cq/c13/l`, branch `codex/c9-frame-receipt-latency`, starts at that
commit with the exact reviewed brief. The previous frozen `c9` worktree is untouched.
A separate owned evidence root is `D:/cq/c13/evidence/c9-frame-receipt-latency`.
The implementation owner is assigned Hooks source/tests, labelled feature RED first, then
bounded implementation, affected/full component checks and controlled real Host/Relate result
serialization. Root owns progress and final review/integration. No source acceptance, GREEN,
actual harness timing or new full qualification is claimed by this assignment.
