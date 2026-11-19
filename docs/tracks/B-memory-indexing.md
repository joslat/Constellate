# G3 / B: Host-owned canonical Interaction indexing

19November2026. A7 is accepted/pushed at2b05add after G1/G2 at5288ada. This is the next sole
package in the active memory phase. Track G's G3 acceptance spans the Host-owned wiring:
B owns Host source/tests; Root owns any explicit cross-track API/wiring/docs. App search remains
G4/D8 after this backend gate. No protected contract/IMindStore operation or tool-catalogue change
is currently proposed.

## Inventory and adopted direction

The clean existing Mind.Host worktree moves to fresh track/interaction-memory-host from2b05add,
preserving old track/worktree-root-host ata39c3b7 and all stashes/evidence. No reset/clean is needed.
The owner has implemented the adopted factory/ownership/status/query and recovery behavior.
Controlled real-Relate verification and the two independent audits are active.

## Adopted implementation plan

The concrete plan is now authorized. HostMemoryOptions supplies a borrowed caller driver, literal
EmbeddingProfile and borrowed embedding generator; MindHostOptions.Memory is null by default.
Host constructs/owns the G index and exposes an optional HostInteractionMemory with Snapshot,
RetryAsync and SearchAsync. The trusted caller must supply the driver backing the bound ledger;
this is not a new OS-path/lease or weights attestation. Driver/generator/ledger remain caller-owned.

One background worker scans ordered canonical pages from zero, retaining the exact failed record
and stopping automatic attempts on failure. A subsequent empty read establishes observed catch-up.
Explicit retry uses the original pending identity after settlement. Initialization failure is shown
without making approval await embeddings. Query shares admission with indexing, checks the tail,
labels its indexed snapshot and returns null matches when unavailable versus an empty completed
result. It validates hits against a bounded typed first-capture map built from canonical records.

Root adds only two pure public members on MemoryTurn: FromCanonical delegates the existing G source
parser; HasSameCanonicalSource delegates its exact comparator. No new serialized field, storage
operation, protected contract, custom node or duplicated parsing rule is introduced. Root owns this
explicit cross-track G change; the Host owner leaves it alone and pins it with the component diff.
All initialization/worker/query/retry/close originals are retained, with publication before callback
cancellation and joined cleanup. Default-disabled Host paths and existing catalogues stay unchanged.

Implementation is active only in Host source/tests/note plus that Root-owned G bridge. Full Host
and G47 verification is required once the changed shared lifetime/default paths are ready; a broad
unchanged App suite and actual provider are reused unless a concrete concern justifies repeating.

Composer and other trusted services write directly to IMindStore, outside MindDispatcher. A small
canonical-port worker therefore covers every committed path without coupling model work to ledger
approval or adding a generic write proxy/framework. Keep default startup disabled and I/O-free for
memory unless trusted application configuration opts in. Production App setup/query UI is later.

## Required boundary

- One Host-owned index uses the same bound store/driver; borrowed and owned generator/driver
  lifetimes must be explicit. Retain factory, worker, query/retry and shutdown original tasks.
- Process committed canonical pages in sequence. Advance cursor only after confirmed Index,
  AlreadyIndexed or NotApplicable; failed/uncertain work cannot skip a turn. Reopen/repair restores
  from retained canonical history without duplicate embedding. Never fabricate source capture.
- Empty reads after processing establish observed caught-up state; an old page's NextAfterSeq=null
  is not a current completeness claim after embedding I/O. Report snapshot/lag/failure/empty honestly.
- Provider/index failure remains separate from committed rule success. No model sits in the rule
  write path, and no blind model retry loop runs after failure. Explicit retry reuses the same cursor/
  source identity after the original has settled; close never abandons uncooperative original work.
- Only canonical permitted Interaction captures qualify. Raw helper remember/native text remains
  excluded. Semantic recall is not an approved-rule Packet/Delivery and cannot clear staleness or
  change existing hook recall semantics. No new model tool/approval route or long transcript capture.
- Trusted in-process status/query/retry supports the later human UI. Bind returned source metadata
  to immutable first canonical captures; self-consistent index metadata alone is insufficient.
  Prefer reuse of the G parser/exact-capture logic through a tiny Root-owned API bridge if needed.
- Partial startup, failed factory, caller cancellation, held/throwing/reentrant callbacks and close
  must settle original operations before caller resources. Fixed errors never expose raw provider/
  credential/query text. Existing no-memory paths and catalogues retain their tested behavior.

Use real Relate and controlled embeddings for default tests: approval succeeds while embeddings
are held/failed; cursor/retry/lost-ack/source/scope/reopen behavior is correct; empty differs from
unavailable; no extra delivery is recorded; default disabled stays unchanged; all shutdown and
partial-start originals join. Actual provider qualification is not repeated without a concrete
integration concern. Current solution checks/authored replay and both final independent audits
precede G3 acceptance. Whole memory-phase and UI/portable/manual/release claims remain later.

## Accepted backend checkpoint

Both final audits accept G3 on owner freeze5F7AE4F3 and Root original45736: fullHost355/0/0,
G47/0/0, solution build0warnings/errors, authored21-event/no-UI replay0 and436 stable source pins.
Focused11 and genuine queued-wake/integrity/observation regressions close the required findings.
Earlier abort/fixture failures remain preserved. See [the review](../reviews/2026-11-19-host-memory-indexing.md)
for commands, hashes, scope and unrun checks. G4/D8 App setup/search is next; this does not close
the whole memory phase or platform/manual/release obligations.
