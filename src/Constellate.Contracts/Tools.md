# Mind tools, v1

User-approved on 16 November 2026 through P1–P9 of
[contract-decisions-v1.md](../../docs/contract-decisions-v1.md). Follow
[execution-rules.md](../../docs/execution-rules.md), including the user's recorded build authority.
[Ledger.md](Ledger.md) defines payload schemas, graph invariants and trust.
[IMindStore.cs](IMindStore.cs) defines ten workspace-bound operations and the result records.

Revision results may include optional `Origin` from [SharedMindContracts.cs](SharedMindContracts.cs).
It identifies reported imported history (source, baseline, digest, import id and original state),
not a newly observed human approval. `State` is the current live projection and may legitimately
be superseded after import. Missing Origin means supplemental origin is not reported; it does
not prove a local approval. Existing results omit Origin when absent. The separate trusted
ISharedMindLifecycle port is not a model tool or HTTP route; data/provenance fields grant no
capabilities. See the [restoration policy](../../docs/contract-decisions-mind-restore.md).

## Dispatch, identity and validation

One mind host dispatches MCP and local HTTP. Authenticated configuration binds the workspace;
trusted registration/connector context binds session and capabilities. Arguments cannot select
another scope or impersonate approval authority. Authorize every call/retry before object or
receipt lookup. Inaccessible references are unavailable rather than cross-scope disclosures.

Only an internal composer operation approves. There is no agent approval tool or generic approval
HTTP endpoint. Recorded user words, author = you, InputAnswered and source-asserted How are not
authority. Agent assertions are Reported; authenticated observations may be Observed; trusted
authored replay retains Inferred. Payload text never selects a privileged writer capability.

Reserve host: SourceIds for internal check, approval and helper operations. Generic clients
cannot claim/preempt them. Validate source ownership and current capabilities before both append
and duplicate lookup.

Reject unknown request fields, blank identifiers, invalid values and numeric/unknown enums.
Bounds: identifiers 256 characters, rule text 8,000, evidence 64 references, ingress 64 KiB.
Reject whitespace-only text but retain accepted text exactly. Event envelopes are PascalCase
with exact string enum names; tool argument names below are case-sensitive. The helper adapter
retains its required lowerCamelCase spelling.

## Agent tools

SessionRef comes from bound caller context; validate every referenced object within that workspace.

| Tool | Arguments | Result | Side effects |
|---|---|---|---|
| read_decision | key: string | Packet(Id, Includes), containing the Revision the delivery statement gives this session for the key, with Kind and Scope (W5) | atomically issue Packet/INCLUDES/RECEIVED, basis tool returned, host issuance time |
| list_decisions | task: string | public decision list without words: Key, Kind, Scope (W5), State, Basis, Revision (the head revision's id) (LN1) | none; no delivery |
| read_evidence | check: string | Evidence(Check, Artifact), one exact version | none; no delivery |
| propose_revision | key: string, text: string, evidence: EvidenceRef array, each identifying Check; optional kind: rule, preference or practice; optional scope: workspace or task (W5) | Revision with Id, state proposed, IsHead, Kind and Scope | candidate/proposer/evidence/expected-head record; only an initial assumption without a kind or a task scope installs HEAD |

The evidence argument contains reference objects such as {"Check":"r1-17-before"}. Core result
objects retain the PascalCase properties of their C# records; metadata enum values retain the
explicit wire strings specified below. Event payload fields keep the seed-cased grammar from
Ledger.md. The helper namespace uses its separate lowerCamelCase compatibility projection.

A known task sees all current workspace decision heads, the items kept for that task and the personal copies no local
item overrides (W5). Do not infer a relevance relation.
A list row carries no words: no text, no first line, no excerpt (LN1, below). An unknown task fails instead of
silently broadening scope.

The internal ListDecisionsAsync returns DecisionSummary(Key, Head, Summary, Truncated), with Head
containing the full Revision and Summary its literal first line, at most 160 characters, marked Truncated when needed;
never a model summary. With taskId = null it
lists heads of the bound workspace for profile/Memory without inventing a task or session; a
non-null taskId must identify a known task. The external list_decisions tool still requires task
and projects only the public fields in the table: never Summary, Truncated or the head's Text. Do not serialize the
internal full-head record blindly as that tool's result. The sessionless profile adapter can read exact approved
revision text through this same store port without creating a Packet/delivery or using Cypher.

### list_decisions returns no words (LN1)

Amended on 7 December 2026; see [LN1](../../docs/contract-decisions-list-no-words.md). Of the agent tools, only`nread_decision` returns an item's words, and it records the Packet and the delivery. (The helper's `recall` returns
approved words and records a `hook returned` delivery; the sessionless `profile` adapter, above, records none. Both
are unchanged by LN1.) `list_decisions` names what the task's
sessions are given, each row `{Key, Kind, Scope, State, Basis, Revision}`, where `Revision` is the head revision's id; it
returns no text, records nothing and is drawn as no delivery. A session that lists and then reads receives the words
from the read, and that read is its recorded delivery. Recordings made before LN1 are history and are not rewritten; no
recording shipped under `demo/` contains a list result.

Evidence preserves absent observations as null/not reported. Never substitute a zero row count,
false result or guessed commit. Unknown/inaccessible Check is unavailable. Multiple contradictory
Artifact targets are a data-integrity error, not a reason to choose an arbitrary version.
Session roles are optional/nullable observations; StaleHolder.Role is null when no role was reported.

read_decision records issuance before returning. tool returned describes its route, not transport
acknowledgement or proof of use/understanding. Preserve exact issued revision text in history.
A fresh retried read may issue another Packet; this contract does not promise idempotent read
responses without a stable request identity.

## Item kinds (W4)

Added on 6 December 2026; see [W4](../../docs/contract-decisions-memory-kinds.md) and
[Ledger.md](Ledger.md#item-kinds-and-proposals-that-wait-w4). `read_decision` revisions, `list_decisions` rows,
`propose_revision` results and the composer's approval result report `Kind`, the kind of the revision's decision:
`rule`, `preference` or `practice`, and `rule` for a decision written without one. A Revision result that does not
report it omits the property. `propose_revision` takes an optional `kind`. It is kept only when the proposal creates
its key, and such a proposal waits for the composer instead of standing as an assumption. For an existing key the kind
is not recorded. Any other value is invalid_input. The store port's proposal operation gains a kind overload; the
count of operations is unchanged.

A session the owner starts from the app's form, other than "Review shared rules only", is offered all four tools.
What it proposes always waits: the host names `rule` when it named no kind. A rule-review session keeps read_decision
only, and a task role bound to one decision keeps its two reads. No tool or route approves.

## The memory ladder (W5)

Added on 7 December 2026; see [W5](../../docs/contract-decisions-memory-ladder.md) and
[Ledger.md](Ledger.md#the-memory-ladder-task-items-and-personal-copies-w5). What a session is given comes from one
store statement: the workspace's items, the items kept for the session's task and read-only copies of the owner's
personal items, each reported with `Scope`: `workspace`, `task` or `personal`. A personal item whose key a workspace item
or the task's own item uses is overridden and not given. `propose_revision` with `scope: "task"` keeps a new key for the
calling session's own task; it waits for the composer and only that task's sessions are given it. No tool writes a
personal item: copies are the host's own act after the owner opened a live workspace or kept an item as personal.
`list_decisions` with no task (the internal profile and Memory reads) still lists the workspace's own items only.

## Proposals and internal approval

A Decision without HEAD is empty. Its first proposal can have evidence = []; it becomes an
agent-inferred assumption with state proposed and IsHead = true, except as amended in
[Item kinds (W4)](#item-kinds-w4): a proposal that names a kind for a new key, or any proposal for a key that still has
no HEAD, waits for the composer. With an existing head, require
at least one valid Check, return IsHead = false and leave that head unchanged. Show absence of
initial evidence plainly. An assumption never replaces a user-stated rule by itself.

The trusted composer calls ApproveRevisionAsync with a candidate id and recorded human
InteractionRef. The interaction belongs to this workspace and supplies exact words. A trusted
TurnEnded capture records words only; it does not approve. The authored InputAnswered approval
form can atomically record its seed Interaction and head transition.
An approval event's Revision.at equals envelope At by instant. Its Interaction.at preserves the
original capture time, which may be earlier than the approval but cannot be later. A words-only
TurnEnded Interaction.at equals its own envelope At by instant.

Persist expected head. Confirmation of an installed assumption expects that assumption's own head.
Approval conflicts with intervening work. Identity is (workspace, candidate id, trusted
composer Interaction id). Authorize first, then resolve an existing committed approval before
rechecking the old expected head. Identical retries return the original resulting revision;
changed words under the identity conflict.

A revision ever used as HEAD or issued in a Packet has immutable text and basis. Confirmation/
correction of an assumption creates a new revision and supersedes the old, even before delivery.
A pending candidate never used as HEAD or issued may be finalized under its candidate id.
Retain earlier packets, proposer/evidence and DERIVED_FROM history.

The candidate may also be a host-created operational `MindFileCandidate`, not a Revision or
agent proposal. The existing operation checks its source/note generation/content/active status
and expected head, and always creates a fresh user-stated Revision from actual trusted composer
words. Its real approval is sessionless with `HarnessId.None`, explicit Candidate and no invented
proposer/evidence. Candidate/note resolution commits with the canonical approval/head; identical
retries return that immutable result before current-head checks. Unresolved edits still block
whole-vault publication. This adds no model tool, public approval route or caller-selected source.

Approval atomically records pending export intent. The working-store decision stays approved if
.mind/ export fails. Expose pending/conflict, retry the same revision idempotently and detect manual
mind changes before overwrite. A failed projection is not a rolled-back approval.

## POST /events

Every public source binds a reported Copilot/ClaudeCode/Codex harness. `HarnessId.None` cannot
be registered or selected through ingress; it is reserved for trusted sessionless human composer
words and file-candidate approval observations. The recognized shape or enum value grants no
host, composer or approval authority. There is no new tool, approval route or harness selector.

Body: SceneEvent with stable SourceId, Seq, At, Workspace, Session, Harness, Kind, How and object
Payload. [Ledger.md](Ledger.md#fixed-loop-payload-schemas) specifies projected payload allowlists.
All nine envelope properties are required; Session is present as null for workspace observations.
Live ingress requires Seq = 0; store assignment produces a positive workspace sequence.
Only application-selected trusted replay imports preserved positive fixture sequences into an
empty workspace. External fields cannot select replay.

After the atomic transaction, HTTP 200 returns RecordedEvent:

- Event: canonical SceneEvent with positive Seq.
- Receipt: immutable Id, Workspace, SourceId, Seq, State = committed.
- Metadata: current Projection (applied/raw-only), Export (not-applicable/pending/succeeded/conflict)
  and Late, outside canonical event content/hash.

Normalize How from authenticated source context. Identical authorized SourceId/content retries
return the same receipt; changed content conflicts. Compare At as a UTC instant, Session, Harness,
Kind, authoritative How and structural Payload. Object order is irrelevant; preserve array order,
exact strings and numeric token spelling. Exclude transport ids, live Seq = 0, receipts and mutable
metadata. Preserve original event time and expose Late for late observations.

A declared kind without an approved projection is raw-only durable recording, not verification.
The closed Native variants and required HarnessObserved grammar are defined in
[Ledger.md](Ledger.md#native-observations). Native references contain bounded identity/correlation
facts only. A native tool result never creates a packet, a native message never creates human
words, and native idle/abort/shutdown never supplies the owned-delete-ack SessionEnded route.
Malformed or mixed Native markers reject as invalid_input before append/sequence allocation.
Agent ToolReturned assertions cannot create delivery edges. Only an authorized check runner
projects measured Check results. InputAnswered, SettingsChanged or author = you cannot approve,
bootstrap user-stated rules or manufacture sent by you through generic ingress. Invalid known
schemas fail validation instead of fabricating missing values.

For a recognized ToolReturned delivery, read_decision requires exactly basis = tool returned and
its single Revision id reference. Trusted helper issuance uses a separate payload:
{tool:recall, Packet:{id}, Revision:[{id},...], basis:hook returned}, with 1..64 revision references
(ContractLimits.MaxPacketRevisions), a required bound Session and no extra fields. It records the
actual hook route rather than fabricating a read_decision call. Agent-reported payloads remain
raw-only even when they match either shape. SessionStarted accepts absent/null role when unknown.

Check.at, bootstrap Revision.at and any supplied proposal Revision.at must equal envelope At by
instant, as must the approved Revision.at and words-only Interaction.at described above. Only an
agent-inferred initial bootstrap assumption may omit state, defaulting to proposed; a user-stated
bootstrap revision requires state = approved. These structural rules grant no bootstrap authority.

## POST /checks

Body: CheckRecorded payload: Check {id, passed, at, optional observed faultRow, boundary, rowCount,
missing}, Artifact {id}. Authenticated test-runner context supplies workspace, harness/source binding
and required capability. Artifact is an exact existing version, not a filename lookup.
Normalize it to CheckRecorded using a stable private host: identity derived from scoped Check id.

For a file digest measurement, `Check` contains `id`, `passed`, `at`,
`kind: "file-digest"` and `observedDigest`. The observed and target digests
must be full lowercase `sha256:` values. The store validates the comparison
with the target version before recording the result.

HTTP 200 returns RecordedEvent after commit. Identical scoped Check-id/content retries return the
original event/receipt without allocating another sequence; changed Check properties or Artifact
target conflict. Resolve an earlier receipt before assigning another capture timestamp.
Missing Check id, boolean result, observation time or target version is invalid.
faultRow and every missing row identity are positive Int32 values; rowCount is a nonnegative
Int64 value. Check.at equals the normalized event's envelope At by instant.

Both routes enforce the same projected Check-id/content invariant before append. A new generic
SourceId can record another raw observation of identical Check content, with its own receipt;
it creates no duplicate Check or CHECKED_AGAINST. Retrying that SourceId returns its original
receipt. This retains distinct observations without a cross-route exactly-once delivery claim.

## Store read surfaces

The ten operations retain one workspace-bound port with no transport, Cypher or driver types.
ListDecisionsAsync, ReadEvidenceAsync, FindRecipientsAsync and ReadEventsAsync are read-only.
ListDecisionsAsync permits null taskId for trusted internal workspace-head listing and includes
full head revisions; the external task-required list tool projects the narrower shape above, without words (LN1).
ReadEventsAsync returns EventPage(Items, NextAfterSeq); each item is RecordedEvent with current
metadata. PageSize is explicit: default guidance 100, maximum 1,000, minimum 1. Read after the
last canonical Seq, not by observation time.

TraceAsync returns all Provenance rows, including zero or multiple paths. The authored seed has
exactly one expected passing path. FindStaleAsync covers supported acyclic history beyond five
supersession links and rejects cycles. FindRecipientsAsync returns RevisionRecipient associations,
not proof that a model used a rule. All operations support cancellation.

## Errors and commit semantics

| Code | HTTP | Meaning |
|---|---|---|
| invalid_input | 400 | malformed/unknown known field, blank required text, invalid value/reference/sequence mode |
| unauthorized | 401 | missing/invalid authentication |
| forbidden | 403 | disallowed scope, source capability or namespace ownership |
| not_found | 404 | requested task/object/head is unavailable in the authorized workspace |
| conflict | 409 | stable identity with changed content, changed expected head or conflicting immutable version/Check target |
| payload_too_large | 413 | request exceeds declared bound |
| data_integrity_error | 500 | contradictory cardinality or invalid persisted graph; fail closed |
| store_unavailable | 503 | store could not complete the operation |

Expose no raw provider exception, credentials or captured text in diagnostics. MCP application
failures set isError with the stable application code; malformed MCP protocol remains a protocol
failure. Malformed input in the direct contract serialization/validation APIs also uses
MindStoreError.InvalidInput / invalid_input consistently, including duplicate properties,
timestamp inconsistencies and invalid row ranges; request-size failures retain payload_too_large.
Cancellation is not success. Before-commit cancellation prevents effects. A lost reply
or interruption around commit is uncertain until the same identity is retried, not proof of rollback.

## Worktree root Stop

The separately approved [WT2 root-Stop callback](../../docs/contract-decisions-worktree-stop.md)
is an authenticated, opt-in observer route, not a model tool or helper recall. It requests a real
`read_decision` for changed keys, creates no Packet/Delivery itself and cannot approve. The
existing four tools and their issuance semantics remain unchanged. Its trusted physical/root
binding, closed payload, recursion guard and16-key/8192-byte reason limits are specified there.

## AgentMemory helper adapter

This is the inspected three-call helper subset, not full AM-CODING/1 service compatibility.
The exact local routes are:

- POST /projects/{project}/profile
- POST /projects/{project}/recall
- POST /projects/{project}/remember

project is bound to an authorized workspace. This namespace is separate from generic ingress and
internal composer approval. Requests/responses use the helper's lowerCamelCase fields.
A bare Packet DTO does not satisfy its renderer.

| Operation | Arguments | Response and side effect |
|---|---|---|
| profile | {} | HTTP 200: {profile:{text:string}} or {profile:null}; read literal approved rules, no inferred session creation |
| recall | session, query, optional anchors [{kind:path\|symbol,value:string}] | HTTP 200: {context:{workingMemory:string}} with literal approved text and ids/basis; issue the context packet and record hook returned through trusted host context |
| remember | session, turnId, userText, optional assistantText, commit, source | HTTP 202: {jobId:string}; accept correlated turn capture, not approval or a completed extraction/index claim |

Recall issues the trusted ToolReturned recall payload defined above, with basis hook returned,
one Packet id and the 1..64 exact Revision ids included in the returned context. It never claims
that read_decision ran. A matching agent assertion alone cannot produce that delivery.

A supplied session resolves to registered context; body text cannot register or impersonate
another session. profile sends {} and cannot identify a session by itself. Track C records
SessionStarted separately unless a trusted connector already binds the recipient. Profile output
does not prove prompt-specific recall.

Helper identifiers are at most 256 characters. query/userText/nonblank assistantText are at most
8,000. commit is a full 40/64-character hexadecimal Git object id. source is a nonblank reference
of at most 512 characters, without controls or URL syntax. Optional anchors has at most 256 items;
kind is path or symbol and value is at most 512 characters. Validate as untrusted metadata; v1 may
ignore relevance anchors and makes no module-traversal claim. Respect 64 KiB response bounds and
the helper's bounded whole-item context rendering; do not split exact rule sentences into
fabricated partial claims.

For the verified AgentMemory.McpHost 2.3.1 default renderer, additionally cap the complete compact
default-System.Text.Json response at 5,904 UTF-16 characters. Its inner {text:...} block has that
limit after an 86-character untrusted-data prefix, 9-character label and reserved final newline
within 6,000 characters. Bounding the full response is deliberately conservative and protects
recall's default JSON re-escaping of Unicode. Skip an oversized whole rule and try later smaller
rules; record only the exact revisions actually included. Keep the 64-revision/64-KiB bounds.

remember derives a stable private host: identity from bound workspace, session and turnId.
Resolve it before generating a new capture timestamp. Identical logical payload retries return
the same GUID-N jobId and original event/time; changed payload returns 409. The receipt identifies
accepted turn capture only. The helper supplies no SourceId and may retry after a lost response.

Helper issuance/capture uses the private application SourceOwner constellate-helper, independent
of the external transport registration's Owner. Before any receipt lookup, require tool authority,
the bound workspace/project and exact registered Session. Registered tool callers for the same
logical Session share that helper authority and must have one consistent Harness binding; a token/
transport-owner change does not create a different owner of the session's helper turn. SourceOwner
text supplied by a public registration grants no private identity authority: generic /events never
gets HostIdentity and cannot preempt/read host:remember identities. Remember's asserted turn text
is Reported raw capture; it grants no Interaction/composer provenance or completed extraction claim.
Actual host-generated recall issuance remains Observed. This ownership policy adds no store method.

The inspected helper does not poll write_status; do not add it solely for a hypothetical client.
Run the stub/installed-helper spike and record version and real behavior before claiming
compatibility. Source inspection alone is not passing integration evidence.

## Conditional hand-over recipient (HO1)

The [HO1 supplement](../../docs/contract-decisions-handover.md) adds read_handover only to a
trusted configured recipient slot. Ordinary sources keep their original four-tool catalogue.
The recipient catalogue contains read_handover and read_decision only; it has no proposal,
authorization, start or approval tool. Its private registration is bound to one workspace/task/
fresh session/harness and activates only after committed App authorization and observed start.
Configuration or a tool listing alone grants no context access.

`read_handover {"task":"resume-import"}` returns the captured request (source/target, Git,
required trusted task goal, exact note and nullable reported transcript), trusted local working directory, stable context
receipt and required rule keys. It never returns an inherited rule packet. First issuance records
the bounded task-scope key set; repeats use the same capture. `read_decision` is restricted to those
keys and the recipient performs its own reads of current heads. Wrong task/key/source is forbidden
before receipt/context lookup. Model prose alone cannot confirm native receipt.

The tool is a read of an explicitly authorized transfer, not an approval mechanism. HandoffRequested,
context issuance and SessionContinued are distinct canonical facts under HO1. Native correlation
and original process cleanup are verified by the trusted owner, not by agent-supplied flags.
