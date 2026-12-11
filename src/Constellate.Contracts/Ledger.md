# Ledger, schema v1

User-approved on 16 November 2026 through P1–P9 of
[contract-decisions-v1.md](../../docs/contract-decisions-v1.md). Follow
[execution-rules.md](../../docs/execution-rules.md), including the user's recorded build authority.
[SceneEvent.cs](SceneEvent.cs), [IMindStore.cs](IMindStore.cs) and [schema.cypher](schema.cypher)
define the executable shapes. The unchanged [seed](../../demo/seed.cypher) defines the authored
story's domain ids, exact words, dates, properties and topology.

## Ownership and invariants

The [WT1 worktree observation supplement](../../docs/contract-decisions-worktrees.md) adds
trusted `WorktreeObserved` checkout associations and immutable session label snapshots. It
does not change workspace/store identity, delivery semantics or the ten-operation store port.

The mind host is the only writer. Track A uses fixed Cypher and value parameters; agent text or
payload names never select executable statements. B/Host authenticates sources and the composer
boundary; B/Mind owns pure workflow policy. A enforces transactional invariants and authorized
projection. There is no second policy implementation in a test double.

One working Relate store serves one workspace in v1. Validate every referenced session, check,
artifact and interaction against it. Paths, roles, author, How and SourceId do not grant authority.
The shared Markdown mind is also Relate. No model approves or rewrites the user's rule.

Live startup may initialize/verify Workspace, Task, Harness and HAS_TASK from trusted factory
configuration. This is not a network or RecordAsync bootstrap capability and cannot create a
Decision, Revision, Interaction or HEAD. Reject conflicting metadata or another workspace before
changing anything. Preserve that configuration with a recording so an empty replay can initialize
the same environment. The authored fixture instead carries its metadata in replay bootstrap events.

The approved [shared-mind restoration supplement](../../docs/contract-decisions-mind-restore.md)
adds a separate trusted lifecycle boundary, [ISharedMindLifecycle](SharedMindContracts.cs), not
an extension of recorder/model bootstrap authority. Its first executable increment defines data
and result provenance only. Restoration requires the supplement's coordinated schema2 migration,
source validation, reconciliation and composer implementation before use; current schema1 startup
must not infer approval/import authority from these data shapes. Existing IMindStore tools and
ordinary live bootstrap remain unchanged.

## Nodes, properties and keys

| Label | Unique identity | Other properties |
|---|---|---|
| Workspace | id | name |
| Task | id | goal |
| Harness | id | name |
| Decision | key | scope (workspace, or task with its task id: W5); optional kind (W4) |
| PersonalItem | key | kind, item (the home store's item), copiedAt, withdrawnAt: the read-only personal copy of one key (W5) |
| Revision | id | text, basis, state, at |
| Session | id | role, started, ended |
| Packet | id | none |
| Artifact | id | path, digest; optional observed commit for live versions |
| Check | id | passed, faultRow, boundary, rowCount, missing, at, kind, observedDigest |
| Interaction | id | author, text, at; `interim: true` on words an agent wrote while it worked (InterimWordsObserved, 7 December 2026) |
| TaskContinuation | none (one per session, by its `session`) | session, instruction, requested, sequence: a session requested on a task that already existed, with the person's own instruction for it |
| OverseerPermission | source (its event's source id) | level (workspace or session), granted, origin (here or general), cap (1 to 10), session (a stop's session), previous, sequence, at: one recorded act of the owner on the Overseer's standing permission (7 December) |

Schema v1 constrains these identities. Decision.key is unique in its served store, not globally
across stores. The personal overlay is that reviewed extension (W5): a personal copy is held by a PersonalItem, not a Decision.
Dates are Cypher datetime values exposed as DateTimeOffset. Missing observations remain absent/
nullable, never zero, false or a guessed end time/commit. An Artifact identifies a version, not a
filename. The fixture's short digests are illustrative seed values, not measured full hashes.
Session.role is optional/nullable when the recorder cannot report it; StaleHolder.Role preserves
that absence rather than assigning a role.

Preserve the seed's omissions: no WORKS_ON for chat-2, no Interaction for summary.format and no
ended time for chat-4. Operational metadata must not add invented properties to the story graph.

## Relationships

| From | Relationship | To | Properties / invariant |
|---|---|---|---|
| Workspace | HAS_TASK | Task | workspace membership |
| Workspace | HAS_DECISION | Decision | workspace membership |
| Task | HAS_DECISION | Decision | an item kept for this task only (W5) |
| Workspace | HAS_PERSONAL | PersonalItem | a personal copy in this workspace's working store (W5) |
| PersonalItem | HEAD | Revision | the current copy of the key; none after a withdrawal (W5) |
| Decision | HEAD | Revision | one current head when a rule exists |
| Revision | SUPERSEDES | Revision | newer to older; acyclic |
| Revision | DERIVED_FROM | Interaction | exact recorded human words |
| Revision | PROPOSED_BY | Session | proposer |
| Revision | SUPPORTED_BY | Check | evidence |
| Packet | INCLUDES | Revision | exact issued revision |
| Session | RECEIVED | Packet | basis, at |
| Session | RUN_ON | Harness | registered harness |
| Session | WORKS_ON | Task | explicit task |
| Task | HAS_CONTINUATION | TaskContinuation | a session requested on this task after its first, with its own instruction |
| Session | SAID | Interaction | words the session's agent wrote during a turn, before the turn's result (`interim: true`) |
| Workspace | HAS_OVERSEER_PERMISSION | OverseerPermission | the owner's grants, revocations and session stops, in sequence; the latest workspace-level one says whether a permission is in force |
| Session | PRODUCED | Artifact | exact file version |
| Check | CHECKED_AGAINST | Artifact | one exact target |
| Artifact | SUPERSEDES | Artifact | newer version to older |

Cardinality and one-HEAD rules are transaction invariants; uniqueness alone does not enforce
them. Reject revision supersession cycles. Preserve old revisions, packets and evidence.

Revision basis is user-stated, agent-inferred or tool-observed; state is proposed, approved or
superseded. Delivery basis is tool returned, hook returned or sent by you. It records issuance
through the stated route. An owned session command may separately confirm the native input
echo. The Inspector shows available acknowledgement evidence and leaves model use unreported.

## Links from proposals, approvals and the event log

Added on 6 December 2026 with the user's approval ("You can add relationships"). These relationships
join the operational nodes to the story graph. They add no story node and no story relationship: the
authored story stays at 23 nodes and 32 relationships between them, and every existing query returns
what it returned before.

| From | Relationship | To | Written when, and by which fixed statement |
|---|---|---|---|
| Decision | HAS_PROPOSAL | LedgerProposal | an applied InputNeeded proposal; the statement that creates the LedgerProposal |
| LedgerProposal | PROPOSES | Revision | the same statement; the candidate named by `LedgerProposal.revision` |
| LedgerProposal | MADE_BY | Session | the same statement; the session that proposed, which is the envelope Session |
| LedgerApproval | APPROVES | Revision | an applied InputAnswered approval; the statement that creates the LedgerApproval; the revision named by `LedgerApproval.result` |
| LedgerApproval | ANSWERS | LedgerProposal | the same statement, when the approval answered a session's proposal; the proposal whose `revision` is `LedgerApproval.candidate` |
| SceneEvent | RECORDS | the one node the applied event wrote | one fixed statement for each target label, in the transaction that creates the SceneEvent |

The properties these nodes already carried (`key`, `revision`, `expectedHead`, `candidate`, `result`,
`replaces`, `interaction`) stay, and the store still reads by them. The relationships are what a reader
of the graph follows.

A rule's history is a path. `(Decision)-[:HEAD]->(Revision)-[:SUPERSEDES*0..]->(Revision)` reaches every
revision that was ever the head. It does not reach a candidate that a session proposed against an
existing head and that was never approved, or that was approved under a fresh revision id. That
candidate is reached by `(Decision)-[:HAS_PROPOSAL]->(LedgerProposal)-[:PROPOSES]->(Revision)`. With
both, every Revision of a Decision is reachable from it by relationship.

An approval of a host-created `MindFileCandidate` has no LedgerProposal. It gets APPROVES and no ANSWERS.

RECORDS is written only for an event whose projection is applied, and only when that event names exactly
one node of the kinds below. A raw-only event verifies nothing and is never linked, even when it names a
node that exists. The event's kind selects the statement; the id is a parameter.

| Applied event | RECORDS target |
|---|---|
| SessionStarted, SessionEnded | the envelope Session |
| ToolReturned delivery, InputAnswered composer delivery | the Packet |
| FileWritten with one version | the Artifact |
| CheckRecorded | the Check |
| InputNeeded proposal | the LedgerProposal |
| InputAnswered approval | the LedgerApproval |
| TurnEnded words-only | the Interaction |
| InterimWordsObserved | the Interaction |
| FileCaptureStopped | the envelope Session |
| RuleRetentionChanged | the Revision |

Every other applied kind stays unlinked: a bootstrap SettingsChanged and a FileWritten of several
versions name more than one node, and the task, command, run, worktree, hand-over, retraction and
artifact-commit events have no reviewed target yet. No target is invented. An unlinked event is still
in the log, in order, with its JSON.

ConstellateSchema stays alone. It is the version marker and the sequence counter of the store, and it
describes no node of the story.

These relationships are additive and keep schema v2. A store written before them opens as it did:
nothing is read through them, and no upgrade runs. Its older proposals, approvals and events simply
lack the links; what is written after the store is opened has them. A new approval of an older,
unlinked proposal is linked to it, because the statement finds the proposal by its `revision` property.

## Proposals and approval

A Decision without HEAD is an empty key. Its first proposal may have no Check evidence and
stands as an agent-inferred HEAD, state proposed, IsHead = true, except as amended in
[W4](#item-kinds-and-proposals-that-wait-w4): a first proposal that names a kind, and a later one for a key that still
has no HEAD, waits for the composer instead. An existing-head proposal
requires at least one valid Check, has IsHead = false and does not change HEAD.

Persist the head against which a proposal was made. After installing an initial assumption, its
candidate is the expected current head for confirmation. Other proposals retain the head observed
at proposal time. Approval compares that head transactionally and conflicts with intervening work.

Only the trusted composer approves. A recorded user turn is evidence of words, not approval
authority. The accepted Interaction text becomes the rule with no trimming, Unicode normalization,
newline replacement or model rewrite.

Approval identity is (bound workspace, candidate id, trusted composer Interaction id).
Authorize first, then resolve a prior committed approval before testing the old expected head.
An identical retry returns its original resulting revision even after HEAD moves. Changed words
under that identity conflict.

A revision ever used as HEAD or included in an issued Packet has immutable text and basis.
Confirming/correcting an assumption creates a new revision and supersedes the old, even before
first delivery. A pending candidate never used as HEAD or issued may be finalized under its
existing id, as checkpoint-r2 is. Preserve proposer/evidence and DERIVED_FROM history.
An approval event may carry Candidate {id} to identify the original proposal when Revision.id
is a fresh result identity. Omission means Candidate.id = Revision.id, preserving the authored
fixture. Resolve candidate/expected head first, then create a fresh result only when the original
candidate was ever HEAD or issued; otherwise finalize that candidate. Copy its proposer/evidence
to the result and leave historical words/basis untouched. Candidate never grants authority.

Those finalization rules describe session-proposal Revisions. A host-created `MindFileCandidate`
is instead an operational observation of an edited note, with no proposed Revision, Session,
Harness or Check. The same composer-only operation can name its candidate id. It verifies the
bound source, current note generation/content, active candidate and expected head transactionally,
then always creates a fresh user-stated Revision from the trusted Interaction's exact words.
The real session-null `HarnessId.None` approval names Candidate and includes no invented proposer
or evidence. Candidate/note resolution and the canonical head/approval commit atomically; the
immutable original approval result is resolved before checking current staleness on retry.
Other unresolved edits keep publication blocked and retain their disk bytes. See
[the accepted restoration policy](../../docs/contract-decisions-mind-restore.md#r6-sessionless-composer-approval-and-truthful-projection).

## Item kinds and proposals that wait (W4)

Added on 6 December 2026 under the owner's approval of a rule, preference or practice proposed from the chat and kept
only on the owner's approval. See [W4](../../docs/contract-decisions-memory-kinds.md).

A Decision may hold a `kind`: `rule`, `preference` or `practice`. Only the InputNeeded proposal that creates the key
records it, as `Decision.kind` in its payload; the projection stores it on the new Decision. A bootstrap or approval
Decision carries no kind. A recorded kind for a key that already exists conflicts and never projects; a proposal for an
existing key keeps that key's kind. A Decision without a stored kind is a rule. That covers every store written before
this change, the committed demo stores and the authored story. Nothing migrates and no store is rewritten.

The store port's `ProposeRevisionAsync` gains an overload with an optional `kind` and a default body that runs the
original operation when the kind is null ([IMindStore.cs](IMindStore.cs)), and a `Revision` result gains the optional
`Kind`, left out of the JSON when null ([StoreModels.cs](StoreModels.cs)).

A first proposal without a kind still installs the agent-inferred assumption described above. A proposal with a kind
for a new key creates the Decision with no HEAD and waits for the composer; so does any later proposal for a key that
still has no HEAD. A waiting LedgerProposal has no `expectedHead`. Its approval installs the first HEAD: the composer
words, user-stated and approved, DERIVED_FROM the Interaction, with no SUPERSEDES. It is finalized under its candidate
id, since it was never HEAD or issued. A waiting proposal whose key gained a head after it was made conflicts on
approval. A key without HEAD issues no Packet and is not listed. The app's scene applies the same rules to the recorded
events, so a replay shows the same items, kinds and waiting proposals.

What a session started from the app's form proposes always waits: the host names `rule` for it when the session named
no kind. Such a session holds no approval capability; its credential cannot record composer words or an approval.

## The memory ladder: task items and personal copies (W5)

Added on 7 December 2026 under the owner's approval of a delivery that comes from the personal mind, marked so, and the
four rungs of the design. See [W5](../../docs/contract-decisions-memory-ladder.md).

Every item has a scope: `workspace` (the default, every item written before), `task` or `personal`. A proposal may keep a
new key for its session's own task: `Decision {key, kind, scope:"task", task}`. The projection creates the Decision with
`scope='task'` and `task`, held by `Task HAS_DECISION`, not by the Workspace; its revisions carry `scope='task'`. It has
no HEAD until the composer approves, as any item created with a kind. Only sessions that `WORKS_ON` that task propose on
its key; another task's session conflicts and a session with no task is forbidden. The approval of a task item records
export not-applicable.

A personal copy is the host's `PersonalItemOverlaid` event, `personalOverlayProtocol: "personal-overlay-v1"`, with
`action: "copy"` (`Personal {key, kind, item}`, `Revision {id, text, basis: user-stated, state: approved, at}`) or
`action: "withdraw"` (`Personal {key}`). It is sessionless, harness none, observed, with a `host:personal-overlay:` source,
and projects only for the owner `constellate-personal-mind` with the `PersonalOverlay` capability. A copy creates the
Revision with the home store's id and words exactly, `scope='personal'`, `personalKey` and `personalItem`, and makes it the
HEAD of the workspace's `PersonalItem` for that key. A newer copy moves the HEAD, marks the earlier copy superseded and,
when the copy is new, adds `SUPERSEDES` from it to the earlier one. A withdrawal removes the HEAD; withdrawing a key with
no copy conflicts. Copying the current copy again conflicts.

What a session may be given is decided by one statement, `LedgerStatements.Deliverable` ([LedgerStatements.cs](../Constellate.Store.Relate/LedgerStatements.cs)):
the workspace's items, the items kept for the session's task and the personal copies, each with kind and scope; a
personal copy whose key a workspace item or one of the task's items uses is returned with `overriddenBy` and is not
delivered; a revision retracted for future delivery is not returned. `read_decision`, `list_decisions` for a task, a
delivery's projection, a hand-over's required context and an Overseer plan follow-up's received items all use it.
Revisions with a scope are never exported to `.mind/`.

## Event format and persistence

`HarnessId.None` is an explicit unreported harness, appended after the existing enum values.
It is valid for recognized sessionless human composer words, file-candidate approval,
rule retention, workspace task creation and continuation, completion, archive and restore, explicit
session end requests, and owned session command requests. File-candidate approvals
require Candidate and forbid PROPOSED_BY/SUPPORTED_BY assertions;
the actual operational candidate/head/fresh-result checks remain the store's responsibility.
None never describes bootstrap, sessions, tools, files, checks, Native or unrecognized raw events.
It creates no Harness or Session node and grants no capability. Trusted HostIdentity is required
in addition to the capability for the specific action. Public source registration
rejects None. Presentation replay can retain its applied/raw-only history without ComposerWords;
this does not reconstruct missing lifecycle/source context or original composer authority.

Format v1 uses PascalCase envelope fields and exact string enum names. SourceId is a stable
source-event identity. Reject unknown/numeric enums, malformed or unknown envelope fields,
duplicate JSON object properties and non-object Payload. SceneEvent.cs is the enum allowlist.
All nine properties are required, including Session explicitly set to null for workspace events.

Live ingress supplies Seq = 0; the store atomically assigns a positive workspace sequence.
Trusted replay is an application-selected mode importing preserved positive sequences into an
empty workspace. A public field cannot enable it or merge a fixture into live data.
Seq is append/replay order and At is observation time. Preserve late At, allocate a new Seq and
mark Late rather than animating the observation as fresh.

Persist canonical JSON and immutable receipt metadata under the SceneEvent infrastructure label
in the same Relate store. Constrain (workspace, sourceId) and (workspace, seq). ConstellateSchema
has id constellate-ledger and version 1, with operational sequence metadata outside the story.
Fail startup for an unsupported version rather than overwriting it.

RecordAsync takes an explicit in-process EventContext alongside the event. B creates it from
authenticated registration and policy, never from HTTP/MCP JSON. It binds Workspace, exact Session
(null means workspace-only), Harness, SourceOwner, NormalizedHow and effect-specific capabilities.
A validates scope and reserved host identity capability before receipt lookup, then compares the
persisted source owner. Recognition by SceneEventValidation and EventContext.CanProject are both
required for projection. Unsupported/unauthorized effects remain raw-only; an identical retry
never upgrades the original disposition. Bootstrap is honored only in factory-selected replay.
Live approval is the internal composer path; external registration never grants that capability.
ComposerWords requires Words capture authority. Its provenance is distinct from recorder Words and is persisted only as infrastructure
metadata; live ApproveRevisionAsync accepts only a composer-origin Interaction. Neither author=you
nor a client-supplied SourceOwner/How/prefix establishes trust. Context cannot enable replay.

Check current source/workspace/session capabilities and identity ownership before receipt lookup
and append, including retries. Reserve host: SourceIds for internally derived check, approval and
helper operations. Generic /events clients cannot choose/preempt them. A weaker endpoint cannot
obtain a privileged receipt by copying its identity/body.

Append, identity comparison, receipt and approved graph effects commit together. Identical
authorized SourceId/content retries return the same receipt; changed canonical content conflicts.
Compare At as a UTC instant, Session, Harness, Kind, host-normalized How and Payload. Preserve the
canonical event's original timestamp representation. Ignore object property order; retain array
order, exact strings and numeric token spelling. Exclude transport ids, live Seq = 0, receipts and
mutable late/export/projection status. Source-asserted How is non-authoritative metadata.

Cancellation before commit prevents effects. A lost reply/interruption around commit is uncertain
until retrying the same identity resolves it; it is not evidence of rollback.

## Recorded result and recovery metadata

RecordAsync returns RecordedEvent(Event, Receipt, Metadata). EventReceipt exposes immutable Id,
Workspace, SourceId, Seq and State = committed. EventMetadata exposes separate current metadata:

| Field | Wire values |
|---|---|
| Projection | applied, raw-only |
| Export | not-applicable, pending, succeeded, conflict |
| Late | boolean recording whether the observation arrived late |

Raw-only means durable recording without unsupported or unauthorized graph effects. It does not
verify the asserted action. Known invalid payloads fail validation rather than inventing values.
ReadEventsAsync pages return the same event/receipt/current-metadata shape; pending/conflicting
exports and unapplied projections remain visible after restart.

## Fixed loop payload schemas

Fields below are case-sensitive, seed-cased and closed allowlists for projected objects. Reject
additional fields. Omit unavailable graph properties. Id references resolve inside the bound
workspace. Envelope Session supplies the affected session; registered context resolves Harness.

| Value shape | Allowed fields |
|---|---|
| Id reference | id: nonblank string |
| Decision reference | key: nonblank string; on an InputNeeded proposal only, optional kind: rule, preference or practice (W4) |
| Workspace bootstrap | id, name: nonblank strings |
| Task bootstrap | id, goal: nonblank strings |
| Harness bootstrap | id, name: nonblank strings |
| Decision bootstrap | key, scope; loop scope is workspace |
| Revision bootstrap/approval | id, text, basis, state, at; only an agent-inferred initial assumption may omit state, defaulting to proposed; user-stated bootstrap requires state approved |
| Artifact version | required id, path, digest; optional observed commit |
| Measured Check | required id, passed boolean, at; optional observed faultRow positive Int32, boundary before/after, rowCount nonnegative Int64, missing array of positive Int32 row identities |
| Interaction | required id, author, text, at |

Identifiers are at most 256 characters and rule text at most 8,000 characters. The ingress body
is at most 64 KiB. Validate nonblank text without modifying accepted words. Required timestamps
are DateTimeOffset values. Check.at, bootstrap Revision.at, a supplied proposal Revision.at,
approved Revision.at and words-only TurnEnded Interaction.at must equal envelope At by instant;
different UTC offsets for the same instant are valid. An approval's InputAnswered Interaction.at
may precede envelope At when its exact human words were captured earlier, but cannot be later.
Preserve that source Interaction time instead of rewriting it to the approval time. Read-domain
Check and Artifact properties remain nullable where observations are absent.

| Kind / variant | Required payload | Optional payload | Effects and source |
|---|---|---|---|
| SettingsChanged bootstrap | at least one recognized bootstrap object; Decision and Revision must appear together | Workspace, Task, Harness bootstrap objects; paired Decision and Revision | trusted replay only: hydrate workspace/task/harness/decision and initial HEAD |
| TaskCreated | Task {id,goal} with the exact submitted brief | none | owned mind host and explicit applied recorded replay: Task and HAS_TASK |
| TaskContinued | Task id reference, Session id reference, instruction with the exact submitted words | none | owned mind host and explicit applied recorded replay: TaskContinuation for the named session, held by the unfinished, unarchived owned Task (HAS_CONTINUATION); the task's goal is unchanged |
| TaskFinished | Task id reference, outcome, Evidence [{kind,id}] | none | owned mind host or explicit applied recorded replay: task outcome and links to its recorded evidence |
| SessionEndRequested | Task id reference, Session id reference, reason = user-request | none | owned mind host or explicit applied recorded replay: end request time on the owned session |
| TaskArchiveChanged | Task id reference, archived boolean, previous archive action source or null | none | owned mind host or explicit applied recorded replay: retain the task and apply its new archive state |
| SessionCommandRequested | Task and Session id references, Command with id, action and text or target. A follow-up can reference its exact rule revision | none | owned mind host or explicit applied recorded replay: record the user's follow-up, rule delivery or interrupt request |
| SessionCommandObserved | Command with id and fact, Native with session, ordinal and digest for native facts only | none | owned Claude process observer or explicit applied recorded replay: retain a skipped dispatch, correlated input, control reply, turn result, or the end of its process before any of them |
| SessionStarted | empty object | role: nonblank string or null; Task id reference; closed Native reference | trusted recorder/replay: Session at envelope At, RUN_ON, explicit WORKS_ON; absent/null role remains not reported |
| SessionEnded | empty object | origin = owned-delete-ack | trusted recorder/replay: ended = envelope At; supplied origin identifies the observed deletion acknowledgement |
| ToolReturned decision delivery | tool = read_decision, key, Packet id reference, Revision id reference, basis = tool returned | none | authorized delivery source/replay: Packet, INCLUDES, RECEIVED |
| ToolReturned helper recall delivery | tool = recall, Packet id reference, Revision array of 1..64 id references, basis = hook returned | none | trusted host/replay with required envelope Session: Packet, INCLUDES each revision, RECEIVED |
| FileWritten | Artifact version or an array of versions | SUPERSEDES old Artifact id only with one new version | trusted file observer/replay: PRODUCED and optional artifact SUPERSEDES |
| CheckRecorded | Check result, Artifact id reference | none | authorized check runner/replay: Check and CHECKED_AGAINST |
| PersonalItemOverlaid (W5) | personalOverlayProtocol = personal-overlay-v1, action = copy with Personal {key, kind, item} and a user-stated approved Revision {id, text, at}, or action = withdraw with Personal {key} | none | owned mind host (owner constellate-personal-mind, PersonalOverlay capability) or explicit applied recorded replay: PersonalItem for the key and its HEAD copy, or its withdrawal; never exported |
| InputNeeded proposal | Decision reference (key; optional kind (W4); optional scope task with its task id (W5)), Revision {id,state:proposed}, PROPOSED_BY Session id | Revision text/basis/at when reported; SUPPORTED_BY Check id or bounded Check-id array | trusted host/replay: candidate/key/expected head, proposer/evidence, waiting gate |
| InputAnswered approval | Decision key reference, full user-stated approved Revision, Interaction | Candidate id reference; SUPERSEDES old Revision id, PROPOSED_BY Session id, SUPPORTED_BY Check id or bounded Check-id array | internal composer/replay: exact words and approved HEAD transition atomically |
| InputAnswered composer delivery | Packet id reference, Revision id reference, basis = sent by you | none | internal composer/replay: separate packet delivery, no second approval |
| TurnEnded words-only | Interaction | none | trusted composer/recorder: record words, never HEAD/approval/delivery |
| InterimWordsObserved | Interaction whose id is the event's SourceId and whose author is not `you`; Interaction.at equals envelope At; envelope Session and a harness required | none | a recorder with Words for the session (today the owned Claude Code process observer), or explicit applied recorded replay: Interaction `{interim:true}` that the envelope Session SAID; never a rule's words, HEAD, approval, delivery or memory source |
| FileCaptureStopped | Capture {stage, timedOut}; envelope Session, harness ClaudeCode, observed, source `claude-capture-stop:<sha256 of the run folder name>` | Capture exception (a type name), phase (pre or post), tool (Write or Edit), ordinal (1 to 1,000,000) | a recorder with Files for the session (the owned Claude Code process observer, or the owner reopening the workspace) or explicit applied recorded replay: the session must exist; nothing but the event and its RECORDS link to the session |

An owned workspace can explicitly record a file digest check against one
recorded `Artifact` version. Its closed `Check` object contains `id`, `passed`,
`at`, `kind: "file-digest"` and `observedDigest`. The authorized check runner
measures a real file, and the transaction verifies that `passed` agrees with
comparing the measured lowercase `sha256:` digest to the artifact digest.
An unavailable read has no measured result. A digest match establishes byte
identity at the check time. Recovery counts and behavioral checks have their
own evidence. Existing checks keep their original shape.

### Native observations

Added under the user's standing build authority for the owned recorder. A recognized `Native`
marker is validated before delivery/Interaction grammar. It cannot be mixed with legacy markers
or arbitrary fields. Existing authored fixture and legacy payloads remain valid.
The first producer is the owned pinned Copilot SDK stream. Other adapters must not fabricate GUIDs
or translate unknown semantics to fit this grammar; extend it from actual evidence when needed.

| Scene kind | Payload | Native.kind | Effect |
|---|---|---|---|
| SessionStarted | existing optional role/Task plus optional Native | session.start | existing lifecycle authority only |
| TurnStarted | Native only | assistant.turn_start | raw-only |
| TurnEnded | Native only | assistant.turn_end | raw-only; no words |
| ToolCalled | Native only | tool.execution_start | raw-only |
| ToolReturned | Native only | tool.execution_complete | raw-only; no packet/delivery |
| HarnessObserved | Native only, required | user.message, assistant.message, session.idle, session.error, abort, session.shutdown or unsupported | always raw-only, even with all capabilities |

Each native variant requires envelope Session and a non-default At preserving the native timestamp.
Native is a closed object: required eventId (nonempty GUID string), nativeSessionId (identifier)
and kind (the fixed value above). Optional fields accept absent/null observations:
previousEventId (nonempty GUID string), agentId, messageId, originatingMessageId, clientTurnId,
nativeTurnId, toolCallId, parentToolCallId, toolName, mcpServerName and mcpToolName. Other correlation
values use the existing nonblank/256-character identifier bound. No Native timestamp is duplicated.
previousEventId identifies event chronology, not an agent-parent relationship. Client and native
turn IDs are distinct. Tool completion does not establish success, delivery or rule use.

Text, arguments, results, errors, stacks, usage, success and readOnly are outside this grammar.
Native messages never capture Interaction words. Unknown native types normalize to unsupported,
without copying arbitrary type/error text. Domain Session and nativeSessionId may differ; the
owned observer verifies that binding. Payload strings grant no authority. Missing required native
identity/time prevents the recorder from emitting a fabricated observation.

Native shutdown stays raw. The recorder's canonical SessionEnded route is the exact owned deletion
acknowledgement, with origin=owned-delete-ack and its non-default actual observation At captured
once. Local disposal, idle, turn end, abort or runtime shutdown cannot manufacture that route.
Legacy empty SessionEnded remains valid. SessionEnded does not accept Native.

### Received CLI observations and owned CLI exit

The reviewed [CO1/CO2 amendment](../../docs/contract-decisions-cli-observations.md) adds a
separate closed `{Cli:{...}}` payload for ClaudeCode raw TurnStarted, TurnEnded, ToolCalled,
ToolReturned and HarnessObserved scenes. It never projects, including under All capabilities,
and cannot mix with Native, lifecycle, artifacts, deliveries, checks or approval words.
Envelope At is the actual receivedAt, not a synthesized native occurrence time. Optional native
identifiers/reportedAt remain literal and absent/null when unreported. The immutable private
frame reference has trusted run, positive ordinal, exact lowercase SHA-256 and byte length;
the hash excludes LF only and preserves CR/EOF bytes without re-encoding. Raw bytes/transcripts
stay outside the ledger payload. Store identity remains SourceId/content; the trusted recorder
enforces one immutable (run,ordinal) before deriving any kind/block events.

Canonical SessionEnded may also use `{origin:"owned-cli-exit",exitCode:<Int32>}` with actual
non-default observation At and existing Lifecycle authority. It requires positive original
process/stream/bridge settlement, not stdout success or a stop request. Nonzero exit remains
nonzero and grants no source-generation success. Existing empty/owned-delete-ack forms, the
Native GUID/native-time grammar and all delivery/file/check/composer authority remain unchanged.

The InputAnswered forms are disjoint. Approval Revision.text must equal Interaction.text exactly;
basis is user-stated and state is approved. Validate supplied relationship hints against the stored
proposal and expected head rather than trusting them to redirect approval. An initial assumption
can omit evidence or use an empty array; replacement of an existing head requires a valid Check.
The structural payload validator cannot determine that branch: the store workflow enforces it.
The authored proposal/approval SUPPORTED_BY is the existing failed Check id. General tool evidence
is the approved bounded EvidenceRef array. Unknown proposal wording/time is absent from the
fixture's minimal pending Revision; approval supplies its final seed data. Store expected-head
context in operational metadata, not invented final seed properties. A supplied bootstrap
Workspace.id must equal envelope Workspace.

Generic payloads cannot select privileged effects. Agent ToolReturned assertions remain
Reported/raw-only unless independently authorized as a real host/recorder delivery observation.
Only authorized check runners project measured results. External InputAnswered/SettingsChanged
and author = you do not approve, bootstrap user-stated rules or manufacture sent by you delivery.
Words-only capture is not an approval capability.

AM-shaped helper operations use private application ownership, as specified in Tools.md. Authorize
the bound logical session and helper operation before resolving its receipt; external transport
owners for that same session share the helper authority. Agent-supplied remember text remains
Reported/raw-only, while host-generated recall issuance is Observed. Neither can approve a rule.

The read_decision variant accepts only basis = tool returned. Helper recall uses its own recall
variant with basis = hook returned; never fabricate a read_decision call to describe a hook return.
The declared packet bound is ContractLimits.MaxPacketRevisions = 64. Agent-reported tool results
remain raw-only, including payloads shaped like either recognized delivery variant.

An unrelated tool result (tool is neither read_decision nor recall), gate or turn payload without
the fixed projection markers remains raw-only. Once a payload selects a recognized fixed schema,
reject invalid fields instead of weakening validation or guessing its meaning. Malformed direct
contract input consistently reports invalid_input; request-size violations retain payload_too_large.

Other declared variants without a defined grammar accept bounded raw object payloads with raw-only disposition.
Do not invent their domain effects or display unknown observations. Add a reviewed contract
supplement before projecting continuation/hand-over, budget or other later feature payloads.
Run observations now have the additive [SG1/SG2 supplement](../../docs/contract-decisions-subagents.md):
only explicit runProtocol=observed-subagents-v1 payloads with trusted root/group/member binding project.
Historical unrecognized Run payloads and raw-only receipts stay raw-only. The derived group is
not a reported workflow or immediate-spawner relation; response stops do not establish success.
Unknown kinds are invalid.

## User-created workspace tasks

`TaskCreated` records an explicit user request in the selected workspace.
The closed payload is `Task: { id, goal }`. `goal` preserves the submitted
brief, with a limit of 8,000 UTF-16 code units. The envelope is observed and
sessionless with `Harness.None` and a `host:task-created:` source. Only the
`constellate-workspace-tasks` owner with both `TaskCreation` and `HostIdentity`
may project it. The effect creates one `Task` and the workspace's `HAS_TASK`
edge. Retrying the same receipt preserves the original effect. `SessionStarted`
links the session with `WORKS_ON` after the process has actually started.
A task creation receipt confirms the request. Session start, model evidence,
rule approval and task outcome each require their own observations.

`TaskContinued` (7 December 2026; see [the decision record](../../docs/contract-decisions-continue-task.md))
records the person's request for another session on an owned task that already
exists. The closed payload is `Task: { id }`, `Session: { id }` and
`instruction`, the exact words typed for that session, within the same 8,000
UTF-16 limit; the task's `goal` is not replaced. The envelope, owner and
capability are those of `TaskCreated`, with the reserved source
`host:task-continued:` and a hash of the workspace and the session, so a retry
returns the original receipt. The store requires a task created by the owner,
with no recorded outcome and not archived; the session must be `session:` and a
canonical UUID of its own, different from the task's identity, not yet started
and not requested before. The effect is one `TaskContinuation {session,
instruction, requested, sequence}` held by the Task (`HAS_CONTINUATION`). The
host then starts that session; its `SessionStarted` names the same task and
links `WORKS_ON` as for any session. A task's first session keeps the identity
it always had, `session:` and the task's identity. An owned process may start
only that first session or a session a continuation requested, and a session a
continuation requested may start only on that task. The owned process's owner
name is made from its session's identity (`workspace-task:` and that identity),
which for a first session is what it always was; session commands are admitted
for either kind of owned session. A session on the task is given the task's items
by the one delivery statement. Like the brief, the instruction stays in the
private working ledger and is not exported to `.mind/`. Replay restores it from
an explicitly applied receipt and starts no process.
The working ledger keeps the brief as private workspace data. The event does
not export it to `.mind/` or publish it in the demo recording. An isolated
recorded replay can recreate the task only from an explicitly applied receipt
and an existing workspace. Authored fixtures and raw-only receipts carry no
task-creation authority. Replaying any of these events starts no process.

`TaskFinished` records the user's exact outcome, within the same 8,000 UTF-16
limit, plus up to 64 distinct references of kind `session`, `file-version`,
or `check`. Only evidence belonging to the same task can be attached. Relate
sets the completion time and outcome and creates `COMPLETION_EVIDENCE` links
in the receipt transaction. An outcome without attachments is shown as a
human outcome. The outcome text stays in the private working ledger.

`SessionEndRequested` records the user's explicit request for the active
owned session. The store requires that session to belong to the created task
and still have no recorded exit. The desktop waits for the original request
receipt before sending the stop signal. The request sets the request time.
The recorder's independent `SessionEnded` event remains the exit evidence.

Both events are observed, sessionless `Harness.None` human actions. The
reserved sources are `host:task-finished:` and `host:session-end-requested:`.
Only the workspace task host owner with `TaskLifecycle` and `HostIdentity`
can apply them, including replay of explicitly applied recorded receipts.
Retrying the same captured action returns the original receipt. Replay
reproduces the recorded lifecycle and sends no stop signal.

`TaskArchiveChanged` records an explicit archive or restore action. The
closed payload includes the created `Task: { id }`, an `archived` boolean
and `previous`, the last archive action source ID or null for a task with no
archive history. The reserved source prefix is `host:task-archive:`. Relate
requires a recorded outcome and rejects a stale previous source or a
repeated state. Archiving requires recorded exits for all linked sessions.
Each action retains the original task, outcome, evidence and session history.
The Workspace browser uses the archive state at the selected ledger clock.
The existing task lifecycle authority also applies to this action.

### Owned session commands

`SessionCommandRequested` is an observed sessionless `Harness.None` action
with `Task: { id }`, `Session: { id }` and a closed `Command` object. The
command id is a canonical lowercase nonempty UUID, retained from the user
action through receipt confirmation and dispatch. A `follow-up` command
preserves the exact submitted `text`, bounded to 8,000 UTF-16 code units.
The human **Give to session** confirmation uses the same follow-up route
with an additional `revision` identifier. The store verifies the revision
belongs to the workspace rule history and the submitted text exactly
equals its stored words. The request creates no delivery. An applied
`input-echo` from the original owned process creates
`session-command-packet:<id>` with the `sent by you` basis and the bound
revision in the same transaction as the echo. It records delivery and
leaves model use, task completion, and rule approval to their own evidence.
Associations with file evidence require an artifact observation after this
echo in canonical ledger order.

An opt-in Overseer follow-up carries `Overseer: { key, revision,
earlierPacket, initialization }` instead of the direct `revision` field.
Its `text` is the canonical one-rule lookup prompt for the selected key.
The request records permission for one ready, owned Claude Code session.
The `initialization` refers to the original observed CLI startup with
`Cli.settings.ruleReadOnly: true`. That fact requires the private rule-only
tool catalogue and connection. It describes the offered tool surface.
Admission requires an earlier packet that session received, the current
deliverable revision, and the original composer-authorized interaction.
An isolated recorded replay restores the same receipts without issuing any
command.

After the original input echo, the host permits one keyed read that still
matches the approved revision. The applied `ToolReturned` event records
`OverseerCommand` with its request UUID. A manual read, unmatched key,
new revision or unconfirmed echo cannot create that association. The turn
result remains a separate native observation. Permission waiting in the live
Inspector can be revoked before admission. If the live selection changes
or the feed becomes unavailable before the saved request is sent, the
owner records `dispatch-skipped`. It keeps the request and permits a later
manual turn. Unknown dispatch or result keeps the original request visible.

An Overseer plan follow-up (W3, 6 December 2026; see
[the decision record](../../docs/contract-decisions-overseer-plan.md)) carries
`OverseerPlan: { plan, open, step, received, permission, standing, ordinal }`
instead of `revision` or `Overseer`. `plan` is the artifact id of the PLAN.md
version the draft was read from; `open` is the ascending list of open step
numbers, 1 to 64 of them, each at most 1024 (`OverseerPlanFollowUp.MaxStep`);
`step` is the first open step's own words, without a leading repeat of its own number (`3. `, `3) `, `3: `,
or `Step 3` with any of those, in any case: the number stays in `open`); `received` lists
`{ key, revision, kind, text }` for each practice or preference the session
received, with an optional `scope` (`task` or `personal`, W5) for an item kept for the session's task or copied from
the owner's personal memory, quoted "For this task, practice: …" or "Personal preference: …"; such an item is admitted
when the delivery statement still gives it to this session from that rung. Its `text` must equal `OverseerPlanFollowUp.Compose(open, step,
received)` ([SessionCommandEvent.cs](SessionCommandEvent.cs)), the fixed
template: no other words are admitted. `permission` is a canonical UUID for
one owner permission: given once (`standing: false`, `ordinal: 1`) or as a
standing "keep going" permission (`standing: true`, `ordinal` 1 to its cap: five,
or the optional `cap` of 1 to 10 the owner chose, 7 December). A message sent with
no click under the owner's workspace permission also carries `grant`, the source
of the recorded `OverseerPermissionChanged` grant, and that grant's `cap` (see
[The Overseer's standing permission](#the-overseers-standing-permission-7-december)). The
store admits it only when `plan` is the latest recorded `PLAN.md` artifact;
the session's recorded initialization did not report rule-only tools (a
"Review shared rules only" session gets no plan follow-up: Forbidden); each
received item is its decision's current HEAD, approved and not retracted for
future delivery, and was delivered to this session in a packet with that text
and its decision's recorded kind (a replaced or retracted revision is not
quoted); and the permission's earlier commands all belong to this session
with the same `standing`, the same cap and the same grant, numbering `ordinal - 1`
(a message recorded before 7 December carries no cap and had the cap of five).
The task must have no recorded outcome. The request is stored on the
SessionCommand as `overseerPlan`, `overseerPermission`, `overseerStanding` and,
from 7 December, `overseerCap` (a standing message's cap) and `overseerGrant`.
The step's words come from the plan file; the ledger keeps no file bytes and
does not check them. Revoking a permission given in the window for one session is
the owner's act in the window and is not recorded, as a waiting rule-check
permission is not: the window sends nothing more under it. A workspace permission
and its revocation are recorded (next section). The store admits at most the
cap's number of messages under one permission, never more than ten. Only the
host's command identity records the request: a session's own credential is
refused, as for every command.

An `interrupt` command carries `target`, the UUID of the active follow-up
or null while the initial brief is still active. Idle processes cannot accept
a new interrupt request. A late native reply can still be recorded for an
action already dispatched during activity. The source is `host:session-command:<id>`.
The session must be an owned Claude Code session of the task: its first, or
one a recorded continuation requested (`TaskContinued`).
The host can retry reading or committing the same request receipt. The
app waits for confirmation before writing to the original process and
admits one write attempt per command. It cannot dispatch from history or
reattach to an earlier process using a receipt.

Claude's native interrupt carries the request UUID without its target.
The process owner checks that the same turn is active when it starts writing
the interrupt. If the turn has settled by then, the owner records that the
write was skipped. While an interrupt write or reply is unsettled, the
owner and store cannot admit another command. A missing reply keeps new
turns unavailable on that process. The explicit End Session path stays
available. The owner checks live initial-turn and idle state before the
request may be saved. The store also rejects an initial target once a
follow-up has been admitted.

`SessionCommandObserved` is a separately observed Claude Code event scoped
to that exact Constellate session. Its closed `Command: { id, fact }` refers
to the original request. The closed `Native: { session, ordinal, digest }`
retains the native session bound by the original initialization, its positive
frame ordinal and the full lowercase SHA-256 frame digest. The ordinal must
follow the original initialization in the source stream. Applied replay
requires retention of that initialization. A confirmed local skip has only
the `Command` object. The source is
`host:session-command-observed:<id>:<stage>`.

| Stage | Facts | Required evidence |
| --- | --- | --- |
| `dispatch` | `dispatch-skipped` | The original owner confirmed no write. The interrupt target had ended, or the live Overseer selection or feed was unavailable before pipe admission. |
| `echo` | `input-echo` | The owned CLI reports a replayed user input with the follow-up's UUID and exact text. |
| `control` | `control-accepted`, `control-rejected` | A control response with the original interrupt request UUID. |
| `result` | `turn-succeeded`, `turn-failed` | The one result for the follow-up's bound turn. It must match the input echo's native session and follow its original frame ordinal. |
| `end` | `process-ended` | The original owner observed the exit of the process the command was sent to, or saved for, and no concluding fact had been recorded for it (8 December). No `Native`; an optional closed `Ended: { reason }`: `time-limit`, `stopped` or `exited`. |

The store associates observations with the same workspace, task, session
and original request. Echo and result belong to follow-ups. Control belongs
to interrupts. A skipped dispatch belongs to an interrupt that has no
control response. No native fact can subsequently be attached to that
interrupt. The store admits one fact per stage and one command fact per
native frame ordinal in the original process, and applies receipts
idempotently. A rejected control response concludes the interrupt request.
An accepted response confirms receipt of the control command.

The targeted follow-up owns its result, including when the result arrives
before the interrupt response. The interrupt can link to that result in
history without recording a second result. The initial brief retains its
existing native result metadata as a separate observation. An interrupt
targeting the initial brief can show that recorded result when available.
The target result describes how the turn finished and supplies no evidence
that the interrupt caused it. Missing acknowledgements or results stay
unconfirmed. A request receipt supplies no evidence that stdin was written.
Apart from `process-ended`, none of these facts records process exit; none
records rule approval or a new rule delivery.

`process-ended` (8 December; see [the decision record](../../docs/contract-decisions-process-ended.md)) is the owner's
observation that the process a command was sent to, or saved for, has ended, and that no result, control reply or skip was
recorded for the command. It says nothing of how the turn went. Its envelope time is the exit the owner observed. It may
say why, in one closed word, only what the owner itself saw: `time-limit` (Constellate stopped the process at one of the run's
time limits: its idle limit, counted from the end of its last turn, or its hard cap from its start; see
[PE2](../../docs/contract-decisions-chat-always.md)), `stopped` (Constellate stopped it otherwise: End Session, or the app
closing) or `exited` (the process exited by itself). It concludes the command as a result does: the store sets
`processEnded` (and `processEndReason`) on the SessionCommand, admits the next follow-up or interrupt, and refuses any later fact for that command and any end for a
command that already has its concluding fact. It carries no native frame, so the owner may record it from a scope whose
process never reported its session, or after that process is gone, when a kept chat is resumed (the exit the private record
holds, which came after the command was sent). Without an observed exit nothing is recorded, and the command stays open.

Only the in-process `constellate-session-commands` owner with
`TaskLifecycle` and `HostIdentity` can apply these payloads. The host binds
observations through its original process scope. User text stays in the
private working ledger. Raw output, replies and credentials are excluded
from these payloads. Explicitly applied recorded replay can restore the
same history without interacting with a process. Authored and raw-only
fixtures have no command authority.

### Words written while working

Added on 7 December 2026 under the owner's delegated authority (see
[the decision record](../../docs/contract-decisions-interim-words.md)). Until then only a turn's final
`result` text was recorded, as the reply (`TurnEnded` with `claude-reply:<turn>`). The words Claude Code
writes between its tool calls during a turn were not, so the Conversation showed a turn as tool calls and
one final message.

`InterimWordsObserved` records one text block of one top-level assistant message of the active turn,
exactly as written, with the reply's bounds (nonblank, at most 8,000 UTF-16 code units, no NUL). Its
source and Interaction id are `claude-words:<turn>:<frame ordinal>:<block index>`, the turn as the
32 lowercase hex digits of its input's UUID (the same UUID that names the turn's reply), made only by
`InterimWordsEvent.Identity`. The author is `claude-code`; envelope At and Interaction.at are the time
the frame arrived. The owned process records them only when it captures replies, only for the brief's
turn or a follow-up whose input echo was recorded, and only after its native initialization. A block
that is word for word the turn's `result` is the reply and is not recorded again. Words held until the
next frame are filed with their own frame's time, so when another writer records in that window they are
marked "filed late" in the Relate line and no live motion is played for them; the record stays true, and
the Timeline does not draw these words. A failed or error result records no reply, so its last text block
is recorded as words written while working, and it may hold an error message the CLI wrote. A sub-agent's
words, blank blocks and words outside an active turn are not recorded. Recordings made before this change
have none, and nothing is inferred for them.

The store keeps each as `(:Session)-[:SAID]->(:Interaction {interim:true})` with the event's RECORDS
link. It is never a rule's words: no revision derives from it, the shared mind does not export it, the
memory index does not read it and the Timeline's words lane does not draw it. The Conversation shows the
words in recorded order between the tool-call rows, captioned "Claude Code · while working".
### File recording stops

Added on 11 December 2026 at the owner's word, for issue 2 ("I would add it ... but make it so it can work with a previous
timeline"); see [the decision record](../../docs/contract-decisions-capture-stop.md). A Claude Code process's file hook fails
closed: once it refuses a call, the process records no more file versions. Until then the window said so only while the
process ran, and the ledger kept nothing of it, so a reopened workspace or a replay could not show where recording stopped.

`FileCaptureStopped` records that one process run's file recording stopped, once per run, said by its session, observed, by
Claude Code. Its source is `claude-capture-stop:` and the 64 lowercase hex digits of the SHA-256 of the run's private folder
name (`standard-cli-<32 hex>`), made only by `FileCaptureStopEvent.Identity`, so the live record and a later reopen name the
same stop and a retry returns the first receipt. Envelope At is when the stop was observed: the time in the hook's record when
it wrote one, else the time the hook wrote its `capture.failed` marker (with the stage `hook` and nothing else of why), read
the same way by both writers; for a recorder stop, which leaves no marker, the time the process saw it. The payload is one closed object, `Capture`, in fixed
words only: `stage` (a stage of the hook: config, read-input, validate, lock, read-boundaries, limit-boundaries,
limit-versions, limit-paths, snapshot, limit-bytes, boundary-write; `hook` when the hook did not say where; `recorder` when
the recorder could take no more), `timedOut`, and optionally `exception` (a .NET type name, never its message), `phase`,
`tool` and `ordinal`. No path, file content, input or message can be held. It projects with the `Files` capability, as a
file version does.

Two writers. The owned process records it as soon as it sees the stop. When a workspace is reopened, the owner reads each
earlier run folder of the workspace that is still on this machine, and records the stop of a run whose hook left
`capture.failed` and whose stop the ledger does not hold yet: a run from before this change, one whose own record did not
arrive, or one whose hook failed while its process was being stopped, which the process itself does not count. A recorder
stop leaves no marker, so only the process records it. A run folder that is gone leaves nothing, and nothing is inferred for
it. A stop recorded on reopen is filed late, at its own time: the Timeline places it there, the Conversation places it after
the session's last event at or before that time, and the clock does not go back for it. A continued or ended chat waits until
the reading is done, since both open the same session. The store keeps only the event, in order,
with RECORDS to the session; it is not a file, a check or a rule. The Timeline marks it in the session's lane (⊘, in the
warning colour), the Inspector and the Conversation say when and why, of the process that was running then. Ledgers made
before this change hold none and read as before.

## The Overseer's standing permission (7 December)

Added on 7 December 2026 under the owner's delegated authority; see
[the decision record](../../docs/contract-decisions-overseer-standing.md). The owner
asked for "a standing permission per workspace and in general (configuration
panel!)". `OverseerPermissionChanged` is a sessionless, observed `Harness.None`
event from the owned workspace host, with the reserved `host:overseer-permission:`
source, the `constellate-overseer-permission` owner and the `OverseerPermission`
plus `HostIdentity` capabilities. The host records it only after an act of the
owner in the window: no HTTP route, MCP tool or agent reaches it, and the
Overseer cannot record one for itself. Its closed payload is one of:

| Act | Payload |
| --- | --- |
| Grant | `overseerPermissionProtocol: "overseer-permission-v1"`, `level: "workspace"`, `granted: true`, `origin` (`here` or `general`), `cap` (1 to 10), `previous` |
| Revocation ("Take back") | `overseerPermissionProtocol`, `level: "workspace"`, `granted: false`, `previous` |
| Session stop ("Stop for this session") | `overseerPermissionProtocol`, `level: "session"`, `granted: false`, `Session: { id }`, `previous` |

`previous` is the source of the workspace's latest workspace-level permission fact,
or null when it has none; the store refuses any other value (Conflict). So a grant
with `origin: "general"`, which the app records when a workspace opens with the
owner's general setting on and no permission fact of its own, is the workspace's
first fact and is recorded at most once, and never after a grant or a revocation
of its own (validation refuses `general` with a `previous`). A revocation and a
session stop need the grant in force: the latest workspace-level fact is a grant.
A session stop names a session of a task in this workspace (NotFound otherwise)
and is recorded once per session and grant. The store keeps each act as
`(:Workspace)-[:HAS_OVERSEER_PERMISSION]->(:OverseerPermission)`, linked from its
event with RECORDS; every value is a parameter.

The permission in force is the latest workspace-level fact when it is a grant. A
plan follow-up that names it in `grant` is admitted only while that grant is in
force, with its `cap`, while no stop for that session is recorded under it, and
when every earlier message to that session under the grant used the same
`permission` (one permission per session, so the cap counts per session). The
narrowest word wins: a session stopped by the owner stays stopped under the
workspace grant; a workspace revocation beats the general default. Such a message
is sent with no click, and the window shows it as "Overseer · sent on your behalf ·
under your workspace permission · n of N". Everything else about a plan follow-up
is unchanged: its fixed words, what it may quote, the owned session it goes to,
and that nothing here approves a rule, ticks a step or grades code.

## Working-store rule retention

`RuleRetentionChanged` is a sessionless, observed `Harness.None` event from the owned
workspace host. It has the closed payload `ruleRetentionProtocol: "rule-retention-v1"`,
`Revision: { id }` and `pinned: boolean`. The reserved `host:rule-retention:` source,
`constellate-rule-retention` owner and `RuleRetention` plus `HostIdentity` capabilities
are required. The workspace decision head or its supersession lineage must contain
the exact revision. A non-head proposal is ineligible. The host sets only the local
`Revision.pinned` property and commits the action with its receipt. Retrying the same
source identity in that store returns the original receipt. No rule, head, delivery, `.mind` publication or approval
changes. An applied recorded event may restore this effect in an isolated replay whose
input includes the target revision. Authored and raw-only inputs grant no retention
authority. A full workspace clone preserves imported rule history and its local pins.

## Shared rule retraction

`RuleRetractionChanged` is a structurally recognized sessionless
`Harness.None` event from the in-process `constellate-rule-retractions`
owner with `RuleRetraction` and `HostIdentity`. The closed payload always
includes `Retraction: { id }` and `action`. The lowercase UUID and action
identify the reservation `host:rule-retraction:<id>:<action>`.

| Action | Additional payload | Intended effect |
| --- | --- | --- |
| `propose` | `Revision: { id }` and exact human `reason` | Keep a reviewable request for the exact shared revision |
| `approve` | None | Human approves this immutable proposal for guarded publication |
| `activate` | `Review: { commit, tree, noteDigest, PullRequest: { repository, repositoryId, branch, number, head, reviewId } }` | Admit the verified review of those exact bytes before changing future issuance |

The receipt records full lowercase Git object identities, the SHA-256 of
the committed note, and the GitHub repository and review identities. The
owned writer admits activation through its verification path. Imported
notes preserve source claims. Authored and raw-only events retain their
history without applying retraction authority. The original activation
envelope without `PullRequest` remains readable as raw history. Isolated
applied replay requires the complete receipt and the earlier proposal and
approval for the original revision. The operator can retry publication of
the existing approval and retrieve the accepted activation receipt again.
[Shared-mind contract](../../docs/contract-decisions-mind-restore.md#s06-retraction-review-and-delivery)

## Entered Claude reset balances (RB1)

`SettingsChanged` may select the closed `resetBalanceProtocol: "claude-user-reset-v1"`
payload defined in [RB1](../../docs/contract-decisions-reset-balances.md). It contains exactly
`ResetBalance: { kind, count, expiry, expiresAt, basis, enteredAt }`. Kind is five-hour, weekly
or fable; count is a nonnegative Int64 or explicit null to clear that kind. Zero is a known
entered balance. Expiry is not-reported, at or non-expiring, with a timestamp only for at.
Basis is user-entered; enteredAt exactly matches the captured envelope timestamp including offset.
The envelope is sessionless ClaudeCode / Observed / nondefault timestamp.

Recognition is not authority. Applied disposition requires the internal EnteredResetBalances and
HostIdentity capabilities, observed normalization, reserved host SourceId and trusted owner
constellate-reset-balances. Public registration masks are unchanged. Bootstrap/Words/Approval
alone cannot grant this authority. Applied entries update only canonical setting state: no rule,
packet, approval, delivery, session, story node or .mind export is created. Preserve history; the
last applied canonical sequence wins per workspace/kind, including a clear. Raw-only events never
supply balances. Clock expiry changes presentation, never the saved count. This workspace entry
does not establish vendor account identity or current inventory.

## Hand-over (HO1)

The additive [HO1 hand-over supplement](../../docs/contract-decisions-handover.md) defines
HandoffRequested, read_handover context issuance and SessionContinued with the closed
handoverProtocol=handover-v1 discriminator. Recognition grants no authority; internal Handovers+
HostIdentity, reserved host identity, exact constellate-handover owner and Observed normalization
are required. Unmarked historical variants remain raw-only.

Handoff.id is unique. A request captures the trusted task goal, exact note/reported transcript and Git facts,
linked to its existing source/task; its planned target does not create a Session. Context issuance
records its own receipt and distinct bounded rule keys, not a rule delivery. A continuation requires
the matching observed recipient and actual recipient packet/key coverage, then creates HANDED_TO.
Only the trusted native observer confirms actual context/packet results. These added feature nodes
and relations are separate from the fixed checkpoint story's23/32 count. No approval or .mind export
is created. App-only authorization cannot be requested through an agent tool or public event body.

## Authored story and acceptance

Fixture How is Inferred. Preserve all seed dates, domain ids, exact sentences and relationships.
Actual proposal/file-write times, proposal wording and duration are not reported. File versions
are staged at the next known end/check; the proposal is staged just before the known 10:47 approval.
Those are authored replay conventions, not live timing measurements. Deterministic SourceIds add
ingestion identity without changing domain facts.

Acceptance is exactly 23 story nodes and 32 relationships between them, with all seed properties
and dates. Count schema/raw-event/receipt/operational metadata separately; raw persistence
increases whole-store counts.

FindStaleAsync covers supported acyclic revision history beyond the lab's five-hop example;
test a longer chain and reject a cycle. Seed result: only chat-1 / Implementer / checkpoint-r1 /
ctx-import-01 / [ImportBatch.cs@1] / [false]. Exclude chat-3, which also has the new revision,
and chat-2, the control.

TraceAsync returns every Provenance row, including an empty result; never choose an arbitrary
path. Seed passing provenance has exactly one row: r2-17-before → ImportBatch.cs@2 → chat-4 →
ctx-import-02 → checkpoint-r2 → turn-10-47, proposed by chat-3 on r1-17-before evidence.
FindRecipientsAsync returns recorded recipient associations, not proof of model causality.

ListDecisionsAsync exposes DecisionSummary(Key, Head, Summary, Truncated), with Head containing
the full current Revision and Summary containing its deterministic excerpt.
A null taskId means an internal read of the bound workspace's heads; a non-null taskId must
identify a known task and follows the v1 workspace-wide scope policy. The external list_decisions
tool still requires its task and exposes no words: key, kind, scope, state, basis and the head revision's id
([LN1](../../docs/contract-decisions-list-no-words.md)). This allows profile/Memory
to read literal rules without inventing a session, issuing a Packet or bypassing the store port.

## Shared-mind export

Approval atomically records pending export intent. The working-store approval remains authoritative.
Export the same revision idempotently to the separate .mind/ Relate Markdown store afterward.
An export failure stays pending and is retried; do not roll back or create another approval.
Detect hand edits and expose conflict before overwrite. RecordedEvent/ReadEventsAsync metadata
keeps export status visible and recoverable after restart. There is no distributed transaction
between the two stores.

Markdown filenames are projection names, not logical identities. Windows sanitization and
case-insensitive filenames can otherwise alias distinct ids. Export exact Revision.id,
Interaction.id and Decision.key as properties; give each note a portable name formed from an
ASCII-readable prefix plus the full SHA-256 of its logical identity. Relationships use the exact
id/key properties. This reviewed Windows correction supersedes the design's illustrative bare-key
filenames while retaining readable text and links. Preserve exact approved Unicode/whitespace.

## Raw root-hook provenance

The optional `Hook` payload, protocol `claude-code-root-hook-v1`, records literal owned Claude
`UserPromptSubmit`/`Stop` callback provenance as `HarnessObserved`. Its closed executable grammar is
[RootHookObservationValidation.cs](RootHookObservationValidation.cs). It contains intake time and
private-frame digest/count, observer run/ordinal, native session and optional native prompt UUID;
Stop also carries its literal active flag. Prompt/reply bodies remain only in explicitly selected
owner-private evidence. No new labels, store operation or database schema version is introduced.

These records always remain RawOnly, including under all event capabilities. They never project
words, approval, delivery, files, lifecycle or turn completion. A submitted prompt can be blocked,
and a Stop callback can lead to further work; neither records process exit or task success.
Missing native prompt IDs, pairs and emission time remain unreported. See the coordinator's
[bounded recording brief](../../docs/tracks/C-root-hook-observations.md).
## Artifact commit membership

`ArtifactCommitObserved` is an additive, append-only observation, with the closed payload:

```json
{
  "artifactCommitProtocol": "artifact-commit-v1",
  "Artifact": { "id": "existing-version-id", "path": "literal/path", "digest": "sha256:<64 lowercase hex>" },
  "Git": { "repository": "repo:<64 lowercase hex>", "commit": "<full lowercase oid>", "blob": "<full lowercase oid>", "byteLength": 37 }
}
```

The commit and blob IDs have the same length: 40 for SHA1 objects or 64 for SHA256 objects.
The raw blob is at most 1,048,576 bytes, including zero. The path is literal, forward-slash,
repository-relative UTF8 of at most 8192 bytes: no controls, colon, backslash, empty, dot,
dot-dot or case-insensitive `.git` segment. Do not trim or normalize its spelling or bytes.
No author, commit date, working filename, task success, approval or inferred provenance is allowed.
Envelope `At` is the local Git proof observation time, not the author/committer date or file-write time.
Envelope Session/Harness identify the original file producer, whose process may already have ended.

Structural recognition grants no authority. Projection requires trusted normalized Observed,
owner `constellate-git`, a reserved `host:` SourceId, both ArtifactCommits and HostIdentity
capabilities, and the exact in-process `ArtifactCommitEventBinding`: artifact/path/digest,
repository/commit/blob/byteLength, workspace/session/harness and exact observation time/offset.
This binding is not serialized in an EventContext and never comes from an event/protocol body.
All capabilities without the matching binding are insufficient. It grants no words, rule,
approval, delivery, file authorship or lifecycle effects.

The durable projection is:

- `GitCommit {id, repository, oid}`, unique by id, where
  `id = "gitcommit:" + Git.repository + ":" + Git.commit`. Canonical component formats make
  this repository/commit identity unambiguous. `oid` is the observed commit ID.
- `(Artifact)-[:OBSERVED_IN {path, digest, blob, byteLength, at, sourceId}]->(GitCommit)`.
  These are exact membership facts; `at`/`sourceId` retain the first applied observation.

Before any graph effect, require the existing Artifact with the same id/path/digest and its
original Session PRODUCED relationship in the registered workspace/harness. Missing artifacts,
contradictory identities/bytes, or cross-session/workspace/harness associations are rejected.
An ended producer session does not bar this later read-only Git proof. The event does not claim
that the session committed the file or caused the commit.

Several commits may contain the same artifact version. Re-observing the identical membership
does not duplicate graph effects or overwrite its first `at`/`sourceId`; conflicting membership
facts are rejected. The event ledger still applies ordinary immutable SourceId rules: exact
retry returns the original receipt, while changed request content under that SourceId conflicts.

Never edit/replay an old FileWritten event, its optional Artifact.commit, PRODUCED, SUPERSEDES,
or an existing receipt to attach this evidence. Artifact.commit remains its original optional
write-time observation. Membership creates no new artifact version or producer relationship,
and changes no rule, packet, words, approval or .mind export. This additive constraint retains
schema v2; the authored story's domain graph remains unchanged. Store projection implementation
and durable retry/reopen acceptance are separate from this contract package.
