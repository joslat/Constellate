# C9: measured owned Claude frame-to-confirmed-receipt latency

26 November 2026. Proposed next bounded C9 increment after accepted/published `a69d4c8`.
Scope review is required before source edits. Whole C9 remains active; H15 remains paused.

## Confirmed gap and value

The owned Claude route retains complete stdout frames and canonical receipt identities, but
`ClaudeCodingFacts` cannot report measured acknowledgement latency. `Cli.receivedAt` alone
cannot establish it. `OwnedStandardCliRun.CaptureAsync` awaits each consumer, so later buffered
frames may have waited in a pipe before their callback. General hooks are disabled, source
capture is fixed-target and quiescent, and no general Git watcher exists. Do not disguise
these residual obligations as completed by measurement.

Root and separate read-only maturity/design assessments select this observational seam before
adding broader native hook grammar or file-author attribution. It provides a useful production
result for diagnosing the existing live path without changing transport or authority.

## Boundary and ownership

Track C owns only Hooks source and its tests. Root owns this brief, shared documentation and
integration. Begin from published `a69d4c8` in a separate active Track C worktree; leave the
previous frozen worktree and all sealed evidence unchanged. No Contracts, Host, Store, App,
initializer/root configuration, dependency, public CLI or README change is selected.

Measure a complete frame's actual consumer-entry boundary, before frame retention/normalization,
through successful completion of that same callback, after every observation derived from
that frame has its existing receipt validated, locally durably saved and finally journal-checked.
A sample covers the entire callback, including all derived events; measuring only its first
HarnessObserved acknowledgement would understate that work. Use a monotonic local clock for elapsed time. Explicitly document the exact implemented entry/end points; do not silently use event.At,
native reportedAt, UTC subtraction, filesystem times or canonical sequence differences.

This is **local frame-consumer to confirmed-receipt latency**. It is not native occurrence,
pipe arrival/backlog, exact store commit time, application polling/rendering or UI latency.
No universal performance guarantee or whole-track under-one-second claim follows. Do not add
an arbitrary timing threshold to correctness tests or alter operational deadlines to make it pass.

## Required behavior

1. Carry the actual first frame-entry monotonic origin through retention and derivation.
   Every observation derived from a frame belongs to that one sample and shares its origin. Preserve current raw metadata, event
   identities, order, payload bytes and SourceIds. Measurement identity is (owned run, frame
   ordinal), independent of a native UUID. Reentry of that same key cannot reset its first
   origin, reconfirm it or create another latency sample; preserve prior immutable snapshots
   and separately report rejected reentry coverage. A new ordinal carrying a repeated native
   UUID is a distinct entered callback: preserve the current protocol rejection and report it
   as unconfirmed/rejected coverage, never another confirmed duration. Existing frame/journal
   guards remain authoritative.
2. A confirmed frame sample requires successful callback completion and all its exact existing
   receipt validations, successful local durable receipt persistence and final unchanged-journal
   checks. Until the full callback succeeds, its duration stays unconfirmed even if the first
   raw event was acknowledged. A pending, lost, malformed or invalid acknowledgement supplies
   no confirmed frame duration. Keep literal per-observation acknowledgement facts separate. Operational confirmation
   remains governed entirely by the existing code; metrics cannot promote a result or event.
3. Expose immutable, bounded, serializable observations through production `ClaudeCodingFacts`.
   Include the snapshot's actual capture time, precise boundary/units, existing frame ordinal,
   all derived SourceId/confirmed receipt/sequence correlations, plus explicit unconfirmed coverage.
   Persist a safe production-result serialization in controlled acceptance JSON outside the journal.
   Absent measurement is null/not reported, never a zero-duration success. Count only the
   defined frame-derived population, not lifecycle/file events that lack that frame origin.
   Count only actually entered callbacks. Buffered, unparsed or dropped frames before callback
   entry remain unknown; neither stdout byte totals nor silence supplies their count or latency.
   Bounds must fit the current 4,096-frame/8,192-intent limits; do not add unbounded retention.
4. Snapshot state must be internally consistent and safe during admitted operations. Earlier
   returned facts stay unchanged after a late response, explicit flush, disposal or recovery.
   If a fresh read-only snapshot is exposed, label it separately from earlier result facts.
   A flush cannot convert a failed/timed-out callback into a completed callback. A recovered
   journal has no original monotonic clock: never reconstruct original durations.
5. Retain existing original task ownership, bounded caller waits, cancellation/disposal joins,
   unresolved-prefix barrier, permission/path/reparse/newer-edit protections and whole-journal
   validation. Do not add background send/retry, exception swallowing that turns uncertainty
   into success, or additional I/O in the ledger write path for telemetry.
6. No measurement field enters SceneEvents, canonical store records, tool responses or the strict
   outbox directory. Add no files to that journal. Include no credentials or hashes of them,
   prompts, tool arguments, user words, source content or transcripts. Do not infer missing
   native timestamps, turns, lifecycle closure, authorship or human approval.

## Verification and acceptance

Establish a failing missing-capability check against a clearly labelled minimal test scaffold
where a prospective result API is required. Existing production offers no latency API; do not
mislabel that feature scaffold as an old runtime regression. Preserve original commands,
source/module pins and failed evidence before fixes.

Meaningful checks must cover:

- A held original response remains unconfirmed; a released exact receipt becomes measured only
  after all existing persistence/integrity checks. Correlate the observed event and receipt.
- Multiple observations from one frame: hold the second derived receipt after the first succeeds
  and assert the whole-frame sample remains unconfirmed. Cover duplicate/retry handling and
  immutable first origins. Test same-key reentry separately from a new ordinal carrying a
  repeated native UUID; rejection must not disappear from entered-callback coverage. Confirm
  that unentered buffered/dropped input is not counted or assigned a duration.
- Monotonic elapsed values despite reported timestamp offsets or wall-clock movement; deterministic
  clock/gate tests avoid sleep-based performance assumptions.
- Lost replies and explicit flush, malformed/conflicting receipts, journal/newer-file edits,
  original cancellation/disposal ownership and snapshot immutability. Recovery adds no invented
  duration. Preserve all accepted outbox regressions.
- Bounded safe serialization and internally consistent concurrent snapshots; no private content.
- Controlled actual helper process plus real Host/Relate persistence through `ClaudeCodingRun`
  into the same production facts returned to `LiveClaudeCodingRun`. Reconcile unchanged canonical
  identities/content and classify this evidence as controlled, without an actual model/harness.

Run affected checks, then full Hooks component checks. Obtain independent final correctness and
design reviews of source and raw evidence; fix required findings before integration. Root verifies
reviewed bytes, appropriate integrated/replay checks and unchanged public/build contracts.
A further full clean release qualification is selected only when integration risk or final-release
acceptance requires it, after focused checks pass; do not rerun it for this scope document.

## Gates and exclusions

A separately reviewed actual-harness measurement is still needed for any actual Claude latency
claim. This controlled increment does not close whole C9/general lifecycle/tool hooks, Git
file-version attribution, C12, H15/D9, human/platform/freeze or release gates. No provider/model
request or native GUI action is selected. H15 retains priority on explicit native resumption
and stays pinned to immutable qualified `2159c2b`. Do not retry Copilot quota failures, restart
WSL/Docker, change accounts/billing, waive a threshold, or move any fixed gate or milestone count.
