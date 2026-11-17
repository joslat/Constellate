# B7: file-edit approval through the human composer

17 November 2026. This is the next checkpoint inside the existing B7 package, after runtime/
publication acceptance at `cfd5678abd8a2d4dc74aa8007dfa3d30db0cbaa4`. Original CI44057246390
attempt1 passes all11 suites/1,624tests on each OS, build/freshness and58 separate Windows
initialization diagnostics. Local Store173/Main2/authored replay and both independent source/
handoff reviews pass. See [current evidence](../reviews/2026-11-17-windows-publication.md).
This starts no later addition and does not close B7, the live gate or any whole track.

Follow [the accepted R5–R8 policy](../contract-decisions-mind-restore.md), existing executable
Contracts and [execution rules](../execution-rules.md). Existing typed shapes and guarded None
events suffice. Root clarifies existing contract documentation only; no new port, enum, route,
tool, authority flag or fabricated proposal is required. Independently review this clarification
and bounded brief before implementation relies on it.

## Scope and ownership

- A owns Store.Relate source/tests/component notes in its clean owned worktree, on a new branch
  based on the accepted Root handoff. Preserve previous branches and original evidence.
- D owns App source/tests/component notes in a separate clean track worktree. Use current
  contracts for live read-model/selection work; real write-path integration consumes accepted
  Store behavior. Do not author Store, Host, Contracts or Root progress files there.
- Root owns Contracts comments/docs, real Host composer integration tests, shared wiring,
  coherent integration and progress/review evidence. No reference project is written, built,
  executed or copied. No model/account/quota experiment or native UI launch is part of this work.

Keep one coherent file-approval checkpoint. Independent source owners can work against existing
reviewed contracts within it. Do not start the following stable-App-reopen/clean-clone acceptance
package before this checkpoint's relevant tests, reviews, integration/replay and platforms pass.
Domain restart tests needed to prove durable candidate resolution belong to this checkpoint.

## Required behavior

1. Resolve either an existing session proposal or a host-created operational file candidate
   through the existing composer-only ApproveRevisionAsync. Preserve ordinary session policy.
   A file candidate is never a proposed Revision and has no invented Session/Check/basis/time.
2. Require actual trusted composer words. Authorize before retry lookup. Resolve an identical
   prior LedgerApproval result before current-head/source/note staleness checks; changed input
   under the same identity conflicts. Keep original events, receipts and exact Unicode/CRLF.
3. For a new file approval, transactionally validate its bound source, note identity/generation/
   observed content, active pending candidate and expected installed head. Reject obsolete,
   retired, superseded, wrong-bound-source and concurrent approvals without partially approving.
   Reuse fresh protected source-byte/Git-binding checks; an unobserved edit must not be approved
   as the captured candidate. Keep source bytes/digests/claims unchanged until guarded publication.
   Ambiguous same-id target kinds must fail closed rather than silently select a Revision.
4. Always create a fresh user-stated Revision with a real DERIVED_FROM link to the exact human
   Interaction. The canonical InputAnswered is session-null/Harness.None with explicit Candidate,
   no invented proposer/check hints. Imported original claims and historical words stay immutable.
5. In that same transaction, resolve the candidate/note to its actual result and Interaction,
   advance source/lifecycle versions consistently and record approval/head/export intent. Reuse
   current fixed parameterized queries, serialized writer, receipt machinery and R7 publisher.
6. Approve A in edited A+B without overwriting B. Resolution survives restart and unrelated-note
   reconciliation; reobserving A's unchanged bytes never reopens it. Later same-note changes
   conflict while unpublished. Once all edits are resolved, guarded export can succeed to the
   original source. Preserve original retries, strict access checks and late-file/branch fences.
7. The App reads file candidates only from the coherent current-live lifecycle snapshot. Expose
   them as operational file edits, separately from Revision history, with source/note/digest and
   missing proposer/evidence/time reported honestly. Selection uses the existing explicit Send
   composer; bind the appropriate harness and retry identity without changing legacy Copilot
   proposal retries. Refresh must not resurrect resolved candidates. Preserve drafts on failure.
8. Historical Replay never gains today's candidate overlay. Read-only presentation can show the
   actual canonical approval/result with missing lifecycle context reported honestly. Canonical-
   only write replay cannot reconstruct an absent imported baseline/operational file candidate
   and must fail closed; do not synthesize InputNeeded/session history to admit it. The authored
   checkpoint replay stays unchanged. No model gets an approval capability.

## App admission and presentation boundaries

Retain the trusted selected binding's SourceId from workspace opening. This slice admits only
that source's file candidates through the owner composer; other-source candidates remain visible
read-only with a reason. Never choose the first source or infer binding/target kind from an ID
prefix. Use a closed presentation target kind plus ID, and retain both together with the actual
composer route in the original Send attempt. A raw string collision must not select another kind.

Reuse a narrowly supplied owner-created ComposerService with HarnessId.None for file candidates.
Preserve the host/default Copilot composer and existing borrowed-connection behavior. Extend
the MainWindow/LiveWorkflowPresentation owner predicate specifically for the selected-source file
target; retain the fixed baseline-proposal evidence gate for ordinary proposal Send. No broad
authorization bypass or coding/recorder lifecycle redesign is required.

Keep operational candidates outside RuleNode/history. Add selectable "Edited shared file" cards
beside Memory history and a distinct Inspector/Conversation branch using the existing Night
controls. Resolve the key through exact ExpectedHead identity; show exact text/source/note/
generation/expected-head/status. Distinguish proposed-text digest from observed/published source
digests and approval from publication. Missing basis/proposer/evidence/time stay "not reported".
Do not invent graph edges, proposal timestamps or Session/Check nodes for presentation.

Disk edits are currently discovered by startup capture→reconcile→recovery. Reopen-based discovery
is sufficient here; do not imply that ordinary ledger refresh watches or rereads disk. An in-place
Reload or filesystem watcher is not part of this increment. The later stable-App-reopen package
still requires its own complete acceptance; domain restart and controlled edited-source flows
here prove only this checkpoint's behavior.

## Evidence and exit gate

Use genuine failing regression tests where practical, real pinned Relate for domain/transaction/
publication behavior, and actual ComposerService(None) through the host's trusted in-process
boundary. Cover exact words/fresh-result/no-fake-nodes; immutable retry after HEAD moves and
lost acknowledgement; current/obsolete/concurrent/cross-source cases; cancellation atomicity;
multi-note dirty-byte preservation/resolution/restart/reconcile/export; and unchanged ordinary
session proposal/replay policy. Negative public/model authority tests remain in force.

App tests cover live-only typed presentation/selection, explicit Send and stable retry binding,
snapshot/Seq-fence refresh, stale/conflict/error draft retention, no automatic approval, and a
controlled real-store composer flow once Store behavior is accepted. Compare changed rendered
controls with the existing Night chart design using automated headless rendering when useful;
label controlled artifacts honestly. Native/manual UI and actual Copilot remain separately unrun.

Freeze each owner's exact diff and evidence; obtain separate read-only correctness and design/
privacy reviews. Owners fix required findings and reviewers recheck. Integrate compatible code
only, run meaningful affected/full component checks and relevant solution/replay checks, then
verify a new reviewed-source cross-platform run. Retain original operations through terminal
with logs/TRX/exit codes. Update progress after material outcomes. Accept this checkpoint only
with that evidence; it does not satisfy all remaining R8 or live-story requirements.
