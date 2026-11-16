# Contract decisions v1 — approved build baseline

16 November 2026. Status: approved by the user, who answered "Approve P1-P9 and proceed" and then
granted [standing autonomous build authority](build-authority.md). The package is being applied.
This package addresses all [27 OPEN entries](build-start-report.md#open) so implementation of the
recorded loop can begin against a consistent specification. Follow [execution-rules.md](execution-rules.md).
The earlier proposal approval gate is satisfied; historical review evidence is retained below.

## Recommended package

The user approved P1-P9 together and then delegated subsequent sensible build decisions. These
decisions are the implementation baseline. Later features with as-yet-undefined payloads require a
documented/reviewed contract supplement under that delegation before the feature starts.

### P1. Event format and durable ingestion — OPEN 1, 2, 3, 9, 18, 23

Keep HarnessId as the existing Copilot/ClaudeCode/Codex enum. Keep PascalCase event fields and string
enum names; reject numeric or unknown enum values. Declare the current format v1 at the ingestion
and replay boundaries without another envelope version field.

Proposed contract changes:

- Add a required string SourceId to SceneEvent. It is a stable source-event/idempotency identity,
  scoped to the bound workspace, and survives a retry. It grants no authority. The approved fixture
  migration would use deterministic source ids derived from its existing sequence numbers.
- Live intake supplies Seq = 0. The store atomically allocates the next positive workspace sequence
  and returns a durable receipt containing receipt id, workspace, SourceId, canonical Seq and state
  committed. Ordinary external intake cannot choose positive canonical sequences.
- A trusted replay mode, selected by the application rather than a request field, imports the fixture's
  existing positive sequences into an empty workspace. Never silently merge such a replay into live data.
- Change RecordAsync to return a recorded-event result: canonical SceneEvent, immutable committed
  receipt and separate current projection/recovery metadata. Append, duplicate detection, receipt
  and all approved domain effects commit together. Authorize the current source/workspace/session
  capabilities before any receipt lookup, including retries. A weaker endpoint cannot retrieve a
  privileged composer/replay receipt by copying its SourceId and body.
- Identical scoped SourceId/content retries return the same committed receipt identity; changed
  content conflicts. Normalize the host-authoritative observation basis before comparison. Compare
  At, session, harness, kind, normalized How and payload; ignore payload object property order but
  retain array order, exact string contents and numeric token spelling. Exclude transport request ids,
  the live Seq = 0 placeholder, receipt fields and mutable late/export status. Source-asserted How
  is non-authoritative metadata, not a privilege or a different canonical basis.
- Preserve late observation times. Seq is append/replay order, At is event time; late events retain
  their timestamp, receive a new append sequence and are marked late rather than animated as fresh.
- Persist canonical event JSON and receipt metadata under a proposed SceneEvent infrastructure label
  in the same Relate store. JSONL is an export/fixture, not another authoritative database.

Propose infrastructure uniqueness for (workspace, SourceId) and (workspace, Seq), plus a schema
metadata sequence counter. Both uniqueness and allocation must be proved against real Relate in A.
Reserve the host: SourceId namespace for internally derived check, approval and helper operations.
Generic external /events requests cannot choose that namespace or preempt a privileged implicit
identity. Authenticate and validate source ownership before duplicate lookup and before append.
Cancellation before commit prevents effects. A lost reply or interruption around commit is resolved
by retrying the same stable identity; it must not create another event or claim a rollback.

### P2. Payload scope, trust and authored timing — OPEN 4, 5, 15, 16, 20

Approve the existing Ledger.md payload mapping only for the trusted authored checkpoint fixture,
using fixed handlers and property allowlists. Its bootstrap SettingsChanged and approval-bearing
InputAnswered cases are never generic external graph mutations.

Fully specify the recorded-loop payloads when applying this package. Preserve raw object payloads
for the other declared kinds, but do not invent domain effects or display unreported values.
The result distinguishes durable raw recording from any unsupported/unapplied projection. Approve
Run/hand-over/budget payload supplements before those later features begin.

Keep projection disposition (applied/raw-only) and export status (not-applicable/pending/succeeded/
conflict) outside the immutable canonical event JSON and retry hash. RecordAsync results and
ReadEventsAsync page items expose the canonical event, committed receipt and current metadata so
the app can report an unapplied projection or pending/conflicting export after restart.

Bind workspace and session through authenticated configuration/registration and connector context.
How, author, payload role names and SourceId never establish trust. The host determines the observation
basis from the authenticated source: agent assertions are Reported; trusted recorder observations may
be Observed. External ingestion cannot approve rules, bootstrap user-stated heads or claim a sent by
you delivery. Composer approval is an internal application operation. A recorder may capture a user's
turn as an observation; that observation alone is not approval authority.

An external agent's ToolReturned assertion stays Reported/raw-only unless independently authorized
as an actual host-generated or trusted-recorder delivery observation. ToolReturned payload text
must not manufacture Packet/RECEIVED provenance. Only the authorized delivery capability projects
those effects, and only an authorized check-runner observation projects a measured Check result.

Retain the current fixture's seed timestamp anchors and How = Inferred. Proposal/file-write times,
proposal wording and duration remain unavailable. Preserve every domain id, exact rule sentence,
seed date and relationship. Do not apply inferred timing conventions to real recordings.

### P3. Store surface and reference/result types — OPEN 6, 7, 8, 22

Keep one store port for this build. Approve four additional explicit read-only operations on
IMindStore: ListDecisionsAsync, ReadEvidenceAsync, FindRecipientsAsync and ReadEventsAsync. The last
reads canonical raw events after a sequence for replay/tailing. This deliberately expands the design's
six-operation interface to ten; it avoids host/app Cypher, driver downcasts or a second query architecture.
All reads are workspace-bound and support cancellation. Use bounded pages/cursors for event reads.

Change TraceAsync to return IReadOnlyList<Provenance>, because the query can yield zero, one or
multiple paths. Assert exactly one expected result for the supplied seed, without selecting an
arbitrary path for general data. The result proves recorded associations and delivery, not model causality.

Propose FindStaleAsync over the full supported acyclic revision history, with an acceptance case
longer than the lab query's five-hop example. Reject a supersession cycle. This is an explicit
behavioral amendment: the bounded lab query proves the seed, not unlimited stale-holder correctness.

Retain the small current loop projections where they suffice. EvidenceRef names only an existing
Check in v1. An evidence result contains one Check and its exact Artifact version, with absent
observations represented as nullable/not reported. Unknown or inaccessible references are unavailable
to the caller; multiple contradictory artifact targets are a data-integrity failure, not an arbitrary choice.
Store implementations are bound to one workspace; validate every referenced session/check/interaction
against that workspace. Keep driver, Cypher and framework types outside these contracts.

When applying approval, write exact C# signatures and result records into the protected draft and
review them against these specified behaviors. Additional behavior or a changed decision needs
a documented/reviewed amendment under standing authority; spelling the agreed projection into C#
does not expand the scope.

### P4. Schema identity and acceptance counts — OPEN 11, 12, 13, 17

Replace the unlabelled version marker with a proposed ConstellateSchema label, carrying id = constellate-ledger and version = 1. Keep operational sequence
metadata there, outside the story nodes. Constrain that id, and fail startup for an unsupported
version rather than overwriting it with 1.

Add uniqueness for Workspace, Task, Harness, Artifact, Check and Interaction ids alongside the
four existing constraints, plus P1's infrastructure identities. Prove their exact Cypher syntax
and behavior against the pinned real binary before reporting conformance.

One working store serves one workspace in v1. Decision.key remains unique within that store.
Do not claim a global namespace across different working stores or invent personal/multi-repository
overlay collision rules; approve that extension before it is needed.

Acceptance is exactly 23 story nodes and 32 relationships between those story nodes, matching all
seed properties and dates. Count schema/event/receipt metadata separately. The unchanged seed is
the domain baseline; raw-event persistence necessarily increases the whole-store node count.

### P5. Proposal and approval semantics — OPEN 10, 14, 25

Use the existing state strings proposed, approved and superseded. A new-key assumption has basis
agent-inferred, state proposed and a HEAD edge. The tool response adds isHead = true to distinguish
that assumption from a waiting proposal; an existing-head proposal has isHead = false and leaves
the head unchanged. A Decision without HEAD counts as an empty key. No new assumed state is needed.

Permit empty check evidence for an initial empty-key assumption and show its absence plainly.
For a proposal to replace an existing head, require at least one valid Check reference, matching
the design's evidence-backed correction loop. This branch was approved in P1-P9.

Persist the head against which a proposal was made. Approval requires a recorded user-authored
interaction from the trusted composer in the bound workspace and compares that expected head in
the write transaction. For an initial assumption that installed itself as HEAD, its own candidate
is the expected current head, rather than the null head that preceded its creation. A different
current head conflicts and refreshes the user-visible proposal; it never silently overwrites newer work.

The durable approval identity is (bound workspace, candidate revision id, trusted composer
Interaction id), using the existing inputs. After current authorization, resolve a prior committed
approval receipt before checking the expected head: an identical retry returns the original resulting
revision even though the first approval changed HEAD. Reusing that identity with changed words
conflicts. Test initial assumption confirmation before/after delivery and retry after head replacement.

Preserve the user's accepted words byte for byte: no trimming, normalization or model rewrite.
A revision that has stood as HEAD or been included in an issued packet is immutable in text and
basis. Confirming/correcting an assumption creates a new revision and supersedes the old one,
even if it had not yet been delivered. A pending proposal that was never HEAD or issued may be
finalized under its candidate id, preserving the checkpoint-r2 story. History and old packets
must continue to show the words actually issued at that time.

B/Host owns caller authorization and the composer boundary; B/Mind owns pure workflow/domain
policy. A owns atomic persistence invariants, uniqueness, expected-head checks and raw-event effects.
Neither the test double nor host gets a second independent policy implementation or direct write path.

### P6. Tool wire, errors and task scope — OPEN 19, 21

Use one dispatcher behind MCP and local HTTP, with explicit schemas and rejection of unknown
fields/blank identifiers. Preserve rule text exactly after validation. Proposed initial bounds:
256-character identifiers, 8,000-character revision text, at most 64 evidence references and 64 KiB
ingress bodies. Event enum names follow P1; AM-compatible adapter field names follow its source contract.

Stable public errors: invalid_input/400, unauthorized/401, forbidden/403, not_found/404,
conflict/409, payload_too_large/413, data_integrity_error/500 and store_unavailable/503. A data-integrity
failure fails closed and exposes no raw provider exception. MCP application failures set isError;
malformed protocol messages remain protocol failures. Cancellation is not reported as success.

For a known task in the bound workspace, list current heads of all workspace decisions in v1.
The schema has no task-to-decision relevance relation. Return key, basis/state and a deterministic
literal first-line excerpt of at most 160 characters, marked when truncated; never a model summary.
Unknown tasks fail rather than silently broadening scope. A narrower task policy requires a future
approved scope relation rather than inferred relevance.

### P7. Check/event receipts and issued packets — OPEN 23, 24

POST /events and POST /checks return HTTP 200 only after the complete ledger transaction commits,
with the durable receipt from P1. Check retries use the scoped Check id plus canonical submitted
content: identical content returns the original receipt; changed content conflicts. Preserve the
exact Artifact id/version, rather than matching only its filename. POST /checks uses a stable implicit
source identity derived from the scoped Check id, so its retries cannot append extra raw events.

Across both /checks and projected CheckRecorded events, enforce the same Check-id/content invariant
before append: changed Check properties or Artifact target conflict. A genuinely new SourceId on
the generic /events route may record a separate raw observation of identical Check content; it
does not duplicate the Check node or CHECKED_AGAINST edge. Retrying that same SourceId returns
its own original receipt. Thus distinct observations can be retained while each ingress operation
and each domain Check remain unambiguous; there is no cross-route exactly-once delivery claim.

Generate live packet ids and issuance timestamps in the host; preserve fixture ids/times only in
trusted replay. Commit Packet, INCLUDES and the delivery record together before replying. The
legacy tool returned basis means host-side issuance prepared for that tool route, not an end-to-end
acknowledgement that the recipient or model consumed the response. Show that limit in the Inspector.
A fresh retried read can issue another packet; do not claim idempotent read replies without a stable
request identity. Evidence must continue to say given/issued, never used or understood.

### P8. Shared-mind export recovery — OPEN 26

The working-store approval is authoritative. Atomically persist export-pending intent with that
approval, using its infrastructure event metadata. Export to the separate .mind/ Relate Markdown
store idempotently afterward. On failure, show approved; shared-mind export pending, then retry
the same revision/export. Do not roll back the user's committed approval or manufacture a new one.

Detect a hand-edited mind and surface a proposal/conflict before overwriting it. There is no claimed
distributed transaction between the working store and .mind/. Export status must remain visible and
recoverable after host restart through the approved store interface/receipt metadata.

### P9. AgentMemory helper adapter — OPEN 27

Implement only the actual three-call helper subset first, behind an adapter rather than changing
the ledger into AgentMemory facts. Source inspection found that the helper expects:

The exact routes are POST /projects/{project}/profile, /recall and /remember, with project bound
to an authorized configured workspace. This compatibility namespace is separate from /events,
/checks and the internal composer operation.

- profile: HTTP 200, with profile containing text or null.
- recall: session, query and optional anchors [{kind: path|symbol, value: string}], bounded to
  256 anchors and 512 characters per value. Validate these as untrusted metadata; v1 may ignore
  anchors for relevance and makes no module-traversal claim. Return HTTP 200 with a context object;
  context.workingMemory can carry literal approved rule
  text and its ids/basis as text. A bare Packet result does not satisfy the renderer.
- remember: session, turnId, userText, optional assistantText, commit and source; HTTP 202 with a
  jobId parseable as a GUID in N format. The receipt identifies the accepted turn-capture operation;
  it does not claim model extraction or completed memory indexing.

remember derives a stable private ingress identity from the bound workspace, session and turnId.
Identical submitted logical payload retries return the same GUID-N jobId; changed content under
that identity returns 409. Resolve that receipt before assigning a new host capture timestamp, and
reuse the original event/time on retry. The helper supplies no SourceId and may retry a pending
capture after a lost response; random new identities per attempt would duplicate the turn.

The inspected helper does not poll write_status; do not add that operation to satisfy a hypothetical
client. Full AM-CODING/1 service compatibility is outside this measured subset. profile sends an
empty body and cannot identify a session by itself: C's independent SessionStarted observation
supplies that fact unless trusted connector context already binds the recipient.

These are read-only source findings, not a passing installed-helper integration test. Run the planned
stub/helper spike before claiming compatibility; record the installed helper version and real behavior.

## Explicit changes requiring approval

P1 adds SourceId and a durable RecordAsync result. P3 adds four reads and a multi-row TraceAsync
result. P4 adds named infrastructure schema/event records and uniqueness constraints, and defines
the domain-only node/edge count. P5 fixes assumption confirmation, expected-head checks and proposal
response/evidence semantics. P2/P6/P7 define payload/trust/wire/retry behavior. P8 defines export
recovery; P9 limits the compatibility claim to the tested helper subset. The fixture needs only
approved metadata/payload updates; its domain story and seed remain unchanged.

## Remaining future-scope decisions

Approve later payload supplements before Run/hand-over/budget projection starts. G's embedding
provider remains the user's choice. The existing stale query's {1,5} supersession bound proves the
seed, not general history; P3 proposes and requires tests for the runtime query covering the supported
acyclic history. None of the later feature/provider choices is silently settled here.

## Review evidence and verification

Independent read-only analyses by contract_event_review and contract_tool_review examined the
protected drafts, design and seed. The tool reviewer also inspected the named AgentMemory coding
contract and helper sources under the read-only reference policy. No reference code was copied,
executed or changed. The coordinator combined their recommendations and explicitly chose a single
expanded store port and the existing proposed state string to keep the first build small.

Independent re-review accepted the event/store corrections and the tool corrections, with the
last two tool identity requirements explicitly added above. See the review record in
[contract-package review](reviews/2026-11-16-contract-package.md). Approval is now requested on
the concrete P1-P9 package; this document itself does not grant that approval.
No protected file, implementation, build result or test outcome is changed by this document.
