# C9 increment: prospective owned CLI outbox recovery

25 November 2026. Proposed bounded implementation package after the
[maturity assessment](../reviews/2026-11-25-c9-maturity.md). Scope review is required before
source edits. This increment does not complete C9 or expand the RC support profile.
It recovers one recorder outbox while its original Host/event-writer authority remains
available or is explicitly retained by a trusted external owner. It does not implement
automatic whole-App/Host restart or credential/registration restoration.

## Problem and observable result

CliEventRecorder retains events before sending, but a new recorder rejects its directory.
The original in-memory FlushRecordingAsync cannot be called after an owner restart. Existing
pending files omit ordered/projection/run metadata needed for safe reconstruction. Separate
subagent retry support does not close this gap.

For newly journalled runs only, an explicitly invoked trusted owner can reconcile the same
immutable events after the original process has ended. It resends through the existing
idempotent authenticated Host path, preserving each canonical receipt and original insertion
order. It never starts a model, resumes a coding process, recaptures a file, edits a workspace
or manufactures session closure. Historical unversioned outboxes remain unsupported and intact.

## Ownership and entry point

One isolated Track C worktree based on reviewed main4aa8391. Source/tests are confined to
Constellate.Recorder.Hooks and its test project. Root owns shared docs/integration.
No initializer, root hook/MCP configuration, App, Host, Store, contract or dependency edits.
If required behavior cannot fit these boundaries, stop source expansion and revise this brief.

Expose one explicit Hooks library recovery facade, separate from ClaudeCodingRun execution.
Its inputs are the exact original private run directory, a trusted caller-supplied existing
StandardCliBinding, the caller's authenticated event sink, and an explicitly trusted read-only
canonical recording reader, reusing ClaudeCodingOptions.ReadCanonical's existing boundary.
Reader authority is supplied by the owner, never reconstructed from the journal.
StandardCliBinding identifies
the original MCP/tool context; the event sink has separate trusted observer authority in the
App. Neither a tool grant nor journal metadata grants event-writing permission. The caller
retains responsibility for the existing event-writer credential and Host lifetime. Reopen
verification may retain that same trusted configuration externally; it cannot reconstruct
authority from journal data or create a replacement grant. It does not discover arbitrary
recordings, mint/refresh registrations, accept credentials from journal files, or bypass Host
authorization. Invalid/expired registration remains unavailable; it is not permission to adopt
another owner or issue a replacement grant. No new public CLI/configuration surface is needed.

The new recording manifest binds format version, original run/directory identity, endpoint,
workspace, session and grant; credentials and credential hashes are excluded. These retained
identifiers are comparison data, never authority. Recovery requires equality with trusted
caller inputs and existing Host authorization. Reject foreign/mismatched directory/scope.
The exact API/format is part of implementation review, not an additional database or contract.

## Required behavior

1. Write a versioned manifest and ordered, self-contained immutable intents before transmission.
   Each intent preserves exact event content, expected projection and insertion ordinal.
   Preserve existing source IDs, observation basis, event timestamps and canonical retry rules.
   Sequence is insertion order, never timestamp order. Partial/truncated or inconsistent journals
   fail unavailable without repair, truncation, recapture or deletion. A structurally valid
   durable intent prefix from an incomplete coding run is recoverable without SessionEnded
   or a terminal run seal. Absence of closure is not journal corruption. Orphan raw frames
   are retained but never parsed again to derive missing events during recovery; no absent
   intent, delivery, file event or lifecycle closure is manufactured.
2. Hold an exclusive per-recording owner lock through original operation settlement. Recovery
   fails while an original writer or another recovery owns it. Do not infer death from PID,
   elapsed timeout, absent reply or a Stop event. OS lock release after actual process death
   may permit explicit recovery; no process is adopted, terminated or relaunched.
3. Validate the whole bounded journal, scope, order, identities, expected projections and
   retained receipts before the first resend. Here whole journal means all published
   manifest/intent/receipt records, not proof that the original coding run completed.
   Unpublished raw frames do not require inferred events. Obtain and freeze the trusted
   canonical snapshot before any send. Verify each retained claimed receipt against its actual
   canonical event/receipt/projection; a structurally valid local receipt for an absent or
   different canonical record must fail before any sink call. Refuse incompatible already
   committed order or a non-prefix committed set; recovery cannot rewrite canonical history.
   If the reader is unavailable, report unconfirmed without sending. Enforce private-directory/path/reparse guards,
   bounded file/count limits, duplicate rejection and malformed-input refusal. Do not follow
   links, overwrite newer/user files, expose secrets in errors, or trust a local receipt alone.
4. The prospective producer must enforce an unconfirmed-prefix transmission barrier:
   later literal intents may be retained, but ordinal N+1 is never sent while N is unresolved.
   Original late-response tasks stay owned; no overlapping resend bypasses an outstanding send.
   This applies during normal recording as well as recovery, so restart never needs to reorder
   an already committed later event. Reconcile in original insertion order through the same
   Host authority. Commit-with-lost-reply
   returns the original canonical receipt; failure-before-commit appends once. Confirm exact
   returned event, scope, source, sequence and projection against the immutable intent and any
   retained receipt. Conflicting/tampered receipts remain terminal failures, not new appends.
5. Retain every original pending write/send/receipt task. Cancellation bounds a caller's wait
   without abandoning or overlapping an admitted operation. Dispose stops admission and joins
   admitted originals. A repeated recovery preserves event identity and canonical ledger bytes.
6. Append only prospective recovery evidence/receipts using create-new/durable semantics. Never
   mutate original intent/frame bytes or previous failures. If a crash leaves insufficient
   metadata, retain the files and report unconfirmed; do not invent a successful repair.
7. Recovery confirms transport only. It cannot promote a previously Unconfirmed coding result,
   infer task success, rerun checks, approve a product rule or fabricate FileWritten/SessionEnded.
   It may resend only literal, previously durable observed intents under the original scope.

## Acceptance and verification

Establish a meaningful failing restart regression before implementation. Test a commit whose
reply is lost and a send that fails before commit; discard the original recorder and recover
with no shared in-memory entries. At least one case must cross an actual helper-process
boundary without a model/harness invocation. Verify preserved original receipt/sequence,
exact prefix, no duplicate canonical records and idempotent repeated recovery.

Cover non-monotonic observation timestamps with immutable insertion order; malformed/truncated,
legacy, foreign-binding, reparse, conflicting-receipt, live-owner/concurrent-recovery and
cancellation/disposal cases. Include a structurally valid forged retained receipt for an
absent canonical event and assert zero sends, plus an earlier failed/unresolved ordinal
followed by a later literal end intent and assert no out-of-order transmission. Reject invalid
journals before any sink call. Preserve inherited
permission, newer-edit, file-attribution, private token and original-operation protections.

Run affected tests, then full Hooks tests, plus controlled real Host/Relate persistence/reopen
coverage using the existing authorized transport boundary. Label controlled observations as
such; they do not establish a real harness run, native GUI, general hooks or latency acceptance.
No model/provider request is required. The trusted test owner explicitly retains the same
original Host registrations/endpoint and event-writer configuration outside the journal for
reopen. If that authority cannot remain available, report the actual limit rather than
replacing it or claiming automatic application restart. Include a valid unfinished run with
no SessionEnded and orphan raw frames, plus a separate corrupted published-intent refusal.

Obtain independent final correctness and design reviews of the diff and raw verification.
Fix required findings and rerun affected checks. Coordinator integration verifies unchanged
contracts, exact pins and appropriate integrated/replay checks before increment acceptance.
Do not repeat full clean release qualification for a scope document or unchanged code.

## Remaining C9 and delivery gates

General lifecycle/tool hooks, Git version attribution, measured arrival latency and broader
harness support remain subsequent C9 work. This increment alone cannot mark C9 done or start
C12. Do not retry unchanged Copilot quota failures or use credit fallback. H15 retains priority
when native control resumes and continues on immutable qualified2159c2b, without these changes.
Preserve all failed runs, the current native stop, human-only exact-word approval and D9/freeze/
platform/new-person/release gates. No denominator, threshold or fixed date changes.
