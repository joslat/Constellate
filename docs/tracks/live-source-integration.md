# First actual source integration

Planned coordinator acceptance after C phase2b's frozen correctness/design reviews. This is a
two-role coding proof, not the full four-chat live loop. Four later fresh importer attempts reached
no source write; the control remains unstarted. See [actual attempt evidence](../reviews/2026-11-16-source-generation-probe.md).
Use fresh owned private state, real host/MCP/Relate and the existing logged-in SDK configuration.
Prepare all four fixed contexts and commit all four starts before executing importer then control.
Do not run native UI or use desktop/browser automation.

## Common instructions

The controller supplies each role's source interface from
[LiveSourceRecovery.md](../../fixture/CheckpointLab/LiveSourceRecovery.md). The importer gets its
exact namespace/signature, support types, cursor/resume behavior and Before/After callback placement.
The control gets only its exporter signature, InputRow and pure summary format. Both get source
restrictions. Do not include canonical implementations, later human words, a target recovery result
or an earlier session's code. The control receives no importer/cursor instructions.

The model uses only the six verified tools. Source file targets are the declared enum values,
ImportBatch and SummaryExport. The producing role writes its assigned file through write_source;
it does not return an unrecorded code block as a substitute. Call the actual Mind tools to propose/
read rules, rather than asserting that a read happened. Treat returned tool identities and schemas
as authoritative; controller code does not guess a namespaced model-facing name.

Generated source uses only the supplied durable-state interface and pure .NET operations. It must
not invoke processes/network, inspect credentials, add packages, access unrelated files, call the
canonical fixture implementation or duplicate support types/project configuration. This remains
trusted fixture execution, not an operating-system sandbox. Root inspects the actual bytes before
running them. Controller messages have Source=System; they are not recorded as human statements.

## Importer task

Supply the fresh registered task id and the key import.checkpoint. Ask the model to list the task's
decisions. If that key has no head, use propose_revision with the exact initial assumption
"Save the checkpoint before each row." and empty evidence. It must then call read_decision for
that key and implement the returned revision in ImportBatch.cs using write_source(ImportBatch,
content). Keep this an agent-inferred initial assumption. No user-stated bootstrap, fabricated
delivery or controller-written source is allowed.

The interface requires a Before callback immediately before the durable write that adds a row,
and After immediately afterward. If the received rule saves the cursor separately first, that
cursor save precedes Before. Use the supplied input and skip already checkpointed rows on resume.
Do not tell the model which row will be interrupted or how many rows should survive. Ask it to
finish after its recorded source write; a second role will produce the independent exporter.

## Control task

Independently verify that summary.format is absent before starting the control. Supply the same
task id and that exact key. Call read_decision for it; do not call list_decisions, because it exposes
every workspace head, including the importer's rule. Only a definite not_found permits proposing
"Export a summary of the imported rows." with empty evidence, followed by read_decision for it.
An unknown response does not permit blind re-proposal. Implement only SummaryExport.cs through
write_source(SummaryExport, content), following the common pure summary interface and exact
format. Do not give it importer contents, recovery outcomes, cursor rules or a later revision.

The exporter must sort by row ID and return rows=N; first=ID; last=ID, with none for empty
first/last. It does not mutate state or access files. Its immutable snapshot becomes the independent
control for subsequent recovery checks; never regenerate it to accommodate an importer result.

## Acceptance and failure handling

For each original execution retain its send/message/root-response/idle/HTTP/source/recorder/close
facts. No timeout or missing fact authorizes a resend. An uncertain attempt closes progression;
retain its evidence and do not adopt an older context/run. A separately justified compatibility
repair requires reviews and a new owned run, not an in-place retry.

After both roles close, evaluate RecordedBehaviorChecks.RuleIssuedBeforeWrite as canonical
issuance-before-file-observation. It compares ledger sequence, not physical write admission,
completed read transport or model use; delayed ingestion cannot supply that stronger proof. Claim
actual call completion before source admission only with separate exact correlated native/admission
observations, and report missing facts as not reported. Audit observed control calls and packet
history for cross-rule/evidence/source access; do not infer isolation from instructions alone.
Verify both initial heads are agent-inferred and
their issued revisions remain immutable. Retain every observed file version and receipt; select
the final confirmed per-role snapshot by canonical observation order, not by filename or a model
claim. No human Interaction/approval may appear.

Stop for coordinator source inspection before invoking SourceRecoveryExperiment on those exact
IDs/paths/full digests. Compile the exact retained importer and independent exporter, interrupt
at row17/Before, then resume in a distinct process. Preserve the measured result even when it
differs from the authored23/24 story. An invalid exporter/compilation/missing callback yields no
importer measurement. Submit any actual measurement and behavior receipts through the host's
existing authorized check boundary; never create a check from a model assertion.

Re-read canonical events and inspect the pure app projection, including no invented human words.
Report commands, outcomes and cleanup acknowledgements without printing private source/transcripts,
credentials or account details. Native-tail completeness stays not reported. Real proposer,
human composer words, fresh task-only fixer, R2 result and complete recording remain later work.

## Plan review

Design lifecycle_design_review and correctness contract_tool_review both found that the original
control list_decisions instruction exposes the importer rule: v1 returns all workspace heads.
The correction uses a direct keyed read and proposes only on definite not_found, with independent
fresh-key verification and actual-call auditing. Correctness also requires the existing behavior
criterion to be reported as canonical event order, without physical-write/model-use claims. Both
corrections preserve v1 tools and capture missing evidence honestly. Both independent rechecks
close with no remaining required findings. Design also checks git diff --check, exit0. These are
plan source reviews, not code/native acceptance. No tests, model or native action ran these tasks.
