# G1/G2: same-store memory foundation

Accepted19November for bounded Windows scope:47 current tests, clean integrated build/authored
replay, both final audits and one actual local source-selection qualifier. See
[the final disposition](../reviews/2026-11-18-memory-foundation.md). The decisions/scope below
record this foundation; production Host/App indexing and the whole memory phase remain open.

18 November2026. The bounded budgets/hand-over phase passed both final audits and is pushed at
95e3c0849fdb35178b911ec42938be2152fa10cb. Memory is now the sole active phase. A fresh
track/memory-index worktree starts from that checkpoint; all prior worktrees/stashes/evidence stay.
Follow [track G](G-memory.md), [the design](../design/using-relate.md) and execution rules.

## First package and sequencing

G1's published-library/same-store foundation and G2's embedding adapter form one cohesive first
package. Remove the old artificial G1→G2 edge: provider availability/configuration and package API
compatibility can be verified independently, and both must pass together before dependent indexing
and UI work. Keep G3, integrated A7 acceptance and D8/G4 inactive until this foundation gate passes.
The early local availability probes are foundation inventory, not implemented retrieval or recall.

The owner changes only Constellate.Memory source/tests/component note in its new worktree.
Root owns contracts, Host/App/Store wiring, shared docs/reuse and provider decisions. Read-only API
inventory precedes source changes. Any necessary contract amendment is recorded/reviewed before
dependent code. Never build/run/change/copy a reference project or add an external project path.

## Provider decision and evidence

Use the existing local Ollama embedding endpoint with **bge-m3:latest,1024 dimensions**. Installed
digest is 7907646426070047a77226ac3e684fbbe8410524f7b4a74d02837e43f2146bab, model size1,157,672,605
bytes. Local /api/show reports embedding capability and8192-token context. Root's actual /api/embed
probe returns two finite1024D vectors in4.086s for the public approved checkpoint sentence and a
recovery question, with truncate:false and keep_alive:0. No cloud, store write, extraction or account
reader runs. Private evidence: .relate/memory/bge-embedding-availability-v1.json.

The installed all-minilm candidate also returns two finite384D vectors, but its reported512-token
context is too short for general permitted Interaction text without a separate policy. Do not
silently truncate text or introduce a hash-based production substitute. Both probes establish
availability/shape only. Bounded semantic source-selection and same-store retrieval evidence are
still required; general recall quality is not claimed.

Make model/source/dimensions explicit. Reject malformed/missing/nonfinite/wrong-size output and
known model-identity mismatch. Keep loopback transport bounded with proxy/redirect disabled;
absence/failure must be visible and cannot alter ledger success. Keep replay independent of a key,
cloud service or model. Do not turn a local alias/digest observation into model-use attestation.
Detailed adapter/cache/retention contracts follow the API inventory; no provider code is accepted yet.

## Adopted component boundary

The read-only API inventory confirms supported Message.Metadata and Conversation.Metadata survive
through unchanged published repositories. Use a versioned namespaced JSON metadata value; no new
protected contract, store operation or custom projection node is required for this foundation.
MessageId is the exact Interaction id; Content is exact text; Role is the actual recorded author;
TimestampUtc derives from the Interaction time. Preserve the original offset/time, actual nullable
Session, workspace, first canonical event source/sequence/receipt/kind/harness/basis/event time and
embedding profile in parsed/validated metadata. A deterministic technical workspace partition
supplies the library's required session/conversation fields without creating a ledger Session.

The first canonical occurrence fixes provenance. A later Applied approval referencing the same
id/text/author/time is already indexed and cannot replace the original capture context. Conflicting
content/scope/configuration is refused. Validate event/receipt workspace/source/sequence agreement;
raw helper remember capture is excluded. Caller is the sole Host-owned instance and supplies
canonical records in order; serialize component operations and retain their original lifetimes.

Conversation metadata holds the workspace/partition/schema/profile manifest. Reopen must validate
durable metadata, not trust process-only attribution. Same-profile repair restores missing messages
idempotently. Model/dimensions/digest mismatch, contradictory manifest or surviving rows without a
manifest needs explicit rebuild/repair; do not delete nodes or replace embeddings automatically.
Pre-existing incompatible package vector-index dimensions must also fail closed, even without a
manifest. Detailed runtime behavior is verified by component tests before acceptance.

Implementation is now authorized within Memory source/tests/note only. Host/App/Store production
wiring waits for the foundation gate. Routine tests use controlled embeddings/HTTP. After both
source/evidence reviews, one separately recorded actual local bge-m3 bounded source-selection case
is required. The earlier availability probe is not that semantic/storage qualification.

## Required foundation behavior

Use the published AgentMemory library on the existing owner Relate driver/database. Prefer the
smallest supported packages needed for conversation/message storage and search, without extraction,
coding-service database-per-project policy or analytics. A borrowed-driver transaction seam must
never dispose the caller's driver or create another store/served process. Host remains the only
production writer. G does not create an alternate ledger route.

Preserve exact Interaction text, identity, workspace/session/basis/time and source provenance.
Define idempotent retry/conflict and rebuild behavior before implementation. The ledger is the
record; memory is a rebuildable projection. Failure cannot rewrite a rule, approve a model draft
or fabricate indexed status. Unknown/missing facts remain explicit. No long transcript capture,
preference/fact extraction, free-form Cypher or generic routing framework enters this package.

Foundation tests must cover package schema/message search on real served Relate alongside existing
ledger queries, caller-driver lifetime, correct source/text identity, scope, repeated writes/conflicts,
unavailable/malformed provider and truthful failure behavior. Controlled embeddings prove plumbing;
one bounded actual local-provider/search check supplies separate semantic evidence. Two independent
reviews and Root integrated verification precede G1/G2 acceptance. Whole-track G needs the later
integrated Ask-the-mind turn-return workflow and rebuild proof.
