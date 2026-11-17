# B7 file-candidate composer approval

17 November 2026. Scope and contract clarification accepted; bounded implementation begins.
Follow [the bounded brief](../tracks/B-file-candidate-approval-increment.md) and accepted R5–R8.

## Passed prerequisite

Runtime/publication integration is accepted at cfd5678abd8a2d4dc74aa8007dfa3d30db0cbaa4.
Original CI44057246390 attempt1 is terminal success: Windows133949651345, Linux133949650905
and macOS133949651356 each prove11suites/1,624passed/0failed/0skipped, build0warnings/errors
and freshness. Windows also proves58 separate initialization diagnostics. Local Store173,
Main2/authored replay and both source/handoff reviews pass. Exact commands and evidence are
in [the publication report](2026-11-17-windows-publication.md). Acceptance metadata is committed
as6164784. Full B7/live/whole-track acceptance remains open, with C7/F8 blockers unchanged.

## Source-backed scope audit

Store owner reads current fc96283 (same runtime as accepted Main). LedgerCommands currently
joins a LedgerProposal/Revision/Session/Harness; LedgerProjection similarly requires a Revision
candidate. There is no operational candidate resolution path. Existing typed candidate/note/
checkpoint records, approval retry snapshots, serialized transaction/host-event machinery and
R7 publication can be reused. No new executable port, enum, route or approval authority is needed.
The final audit also requires ambiguous target-kind rejection, fresh protected source-byte/Git
binding, durable source-version advancement with resolution, and strict distinction between
read-only presentation of actual approval events and unsupported canonical-only reconstruction
of absent operational candidates. These boundaries are explicit in the brief; no fake proposal
or historical Session is introduced to satisfy the old write-replay join.

Independent App/Host design audit confirms that current-live Import omits FileCandidates,
ComposerCandidate is a RuleNode, and the owner Send gate admits only the fixed baseline proposal.
Use a separate typed operational target/card, exact selected-source binding, explicit None
composer route and retained kind/id/route in uncertain Send attempts. Imported/canonical history
and historical Replay stay distinct. Startup is the current disk-observation point; ordinary
ledger refresh does not reread disk. The bounded slice uses reopen-based observation, not a new
watcher. Other-source candidates remain read-only under this selected owner.

Both audits are read-only source inspections. No builds/tests/reproductions/runtime/UI, model,
account/provider changes or reference-project actions occurred. Planning advice is not final
implementation review or acceptance.

## Contract clarification and next gate

Root changes only the IMindStore comment and Ledger/Tools prose to explicitly describe the
already approved operational file candidate and always-fresh actual user-stated result. Existing
method parameters, typed shapes, guarded None event grammar, enum values, public routes/tools,
schema and authored fixture stay unchanged. The new brief bounds ownership, source admission,
atomic resolution/retry/publication behavior, truthful App presentation and required evidence.

Separate independent correctness (`host_caller_correctness`) and design/privacy
(`lifecycle_design_review`) reviews close without required findings at the supplied frozen hashes:
IMindStore6F14786D, Ledger08056B91, ToolsE75B81E5, brief6F373DCF and reportF136431A. Both verify
scope and unchanged executable shapes/schema/fixture; this note subsequently adds only those
review outcomes. Owners may now rely on the bounded brief. New implementation reviews, tests
and integration acceptance remain required. No runtime
test is claimed for documentation/comments; the accepted base already has current platform
proof, and changed implementation will require meaningful new regression/integration evidence.
