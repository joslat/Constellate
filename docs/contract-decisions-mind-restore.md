# B7: shared-mind restoration and reconciliation contract

17 November 2026. Draft for independent correctness and design review under the standing
[build authority](build-authority.md). Configuration acceptance is complete at d5ea0c3,
[CI43990552428](https://github.com/joslat/Constellate/actions/runs/43990552428): each OS1438/0/0.
This document makes the next B7 stage concrete. It is not implementation or full B7 acceptance.
Do not implement downstream behavior until the supplement and executable contract changes
have closed independent reviews. Follow the [startup audit](reviews/2026-11-16-shared-mind-startup-audit.md).

## Product behavior

A repository's checked-in `.mind` travels with a clone. The host can load its shared rule
history into the local working Relate store, with the source visible. This does not recreate
old sessions or prove a fresh human approval. A hand edit to a current rule becomes a pending
file-origin candidate; the installed head and historical words stay immutable. Only a real
composer Send can approve that candidate, using the sentence exactly as typed.

The working store belongs to the home checkout found through Git's common directory. Reopening
the App reopens that store and its durable workspace identity, while all run/session/source
registrations are fresh. No persisted SDK session, bearer or connection descriptor is adopted.

## R1. Separate lifecycle and live-tool ports

Add a focused `ISharedMindLifecycle` contract, implemented by the same RelateMindStore and its
existing serialized writer. The live `IMindStore` operations and four MCP tools remain focused
on live work. No second database, writer, generic graph query or model approval capability is added.

The lifecycle port has two bounded typed operations:

- `ReconcileMindAsync(MindSnapshot snapshot, MindSourceContext source, CancellationToken ct)`
  returns an immutable `MindLoadResult` identifying the source/digest, imported facts or pending
  candidates, and a disposition. It accepts data records, never Cypher or a database path.
- `ReadSharedMindStateAsync(CancellationToken ct)` returns a consistent bounded snapshot of
  source checkpoints, imported rule history and file-origin pending candidates for the App.
  It does not synthesize a stream of historical SceneEvents.

The trusted host startup factory supplies source context after read-only Git/path validation.
Neither Markdown fields nor an MCP/HTTP payload can select a trust mode, workspace, store,
baseline, export destination or import authority. The loader is internal application plumbing;
it is absent from recorder ingress and model tools. Existing RecordAsync authority is unchanged.

## R2. Historical baseline and trust boundary

`MindSourceContext` binds the already selected workspace, validated Git home/worktree, selected
repository-relative `.mind`, immutable baseline commit/tree identity, content digest and the
expected source checkpoint version. Absolute local paths remain private working-store metadata.
The content cannot supply or override those bindings.

For a new store, the trusted workspace-opening policy may select the checked-in `.mind` tree
at the explicitly opened repository's HEAD as its initial baseline. Read it from local Git
objects; do not fetch, execute repository code/hooks, reset Git, change trust configuration or
use arbitrary revision text from files. A missing/empty baseline contains no rule facts.

This policy trusts the selected repository as a source of **reported historical knowledge**.
Git cleanliness, an author string and a state of `approved` do not authenticate a historical
human act. Every restored revision carries imported origin with its source, baseline and digest.
The App and tool result say that its history was imported; they must not label the import as
an observed composer approval. Existing basis/state are preserved as historical source claims.

After first reconciliation, pin the baseline in Relate. A later commit or branch change does
not silently become a new authoritative baseline. Compare it with the pinned source and known
working facts; unrecognized or unverifiable changes remain conflicts or candidates. Missing
pinned Git objects are a reported conflict, not permission to trust current file assertions.
Reconciliation never silently advances an established workspace head from a changed Git tree.

## R3. Snapshot contents and validation

Use the pinned Relate binary to query a bounded private Markdown copy through fixed read-only
queries. Reuse the export/readback mechanism; do not introduce a second YAML/Markdown database
parser. The host verifies the binary and creates/cleans only positively owned private paths.
Never query or modify the user's live Markdown directory as a writable engine store.

The compatible v1 shared graph contains:

| Record | Preserved data |
|---|---|
| Decision | exact key and scope; one approved historical HEAD |
| Revision | exact id, text, basis, state and timestamp |
| Interaction | exact id, author, text and timestamp |
| Edges | HEAD, SUPERSEDES, DERIVED_FROM with their exact endpoint identities |

`name` and portable filenames are projections, not identity or authority. Workspace/task/harness
bootstrap comes from trusted factory configuration, not missing exported metadata. Preserve
scope as recorded; do not invent a task that the export does not identify. Current v1 list
semantics remain unchanged unless a separately reviewed scope amendment is needed.

Validate the entire materialized graph before domain writes: allowed labels/properties/edges,
required fields, duplicate identities, one head per decision, valid enums/timestamps, closed
endpoints, acyclic revision supersession and unambiguous decision ownership. Reject stubs,
unknown notes/relationships, duplicate/conflicting IDs, historical mutations and malformed or
ambiguous heads. Preserve the seed's genuine omissions, including absent DERIVED_FROM history.
Where a claimed user-word link exists, validate its consistency; never manufacture a missing one.

Bounds are part of the executable contract: at most8MiB input,4096 files,10,000 nodes and20,000
edges; existing256-character identifiers and8000-character text bounds apply. Reject oversized
input before domain mutation. Exclude only known engine sidecars/locks; reject reparse points,
path escape, duplicate portable paths and unsupported files. `.gitignore` is configuration,
not a graph node. Preserve exact UTF-8 text/Unicode/CRLF without trimming or normalization.

The shared graph cannot restore sessions, checks, artifacts, packets, deliveries, canonical
events/receipts, proposer/evidence links, composerWords or LedgerApproval retry records because
the current export does not contain them. These remain absent/not reported. Imported words
with author `you` are not accepted as new trusted composer words.

## R4. Atomic reconciliation and durable identity

Use one managed transaction under the existing writer for complete graph validation against
current store state, domain additions, source checkpoint and immutable import result. Fixed
Cypher uses value parameters. A cancelled/failed transaction leaves no partial import. A lost
acknowledgement is resolved by the original durable identity, not by repeating new imports.

Identity is `(workspace, source identity, snapshot digest)`, with canonical snapshot content
bound to it. An identical retry returns its original result even after newer reconciliation;
changed content under that identity conflicts. A retry cannot reactivate an obsolete candidate,
move a head backwards or repoint the active export source. Compare the expected source checkpoint
version and expected decision heads transactionally for a new digest.

Initial trusted baseline import preserves original IDs/words/times/edges, installs its historical
heads only in an empty or compatible working mind, and records imported provenance. Reuse an
existing identical fact; conflict on a different value under an immutable identity. Never clear
the ledger, reset Seq, alter receipts or replace unrelated live facts. Imported history counts
as history, not as new observed sessions/approvals. Operational import records are separate from
canonical event receipts and do not pretend that old events were observed on this machine.

Add source/checkpoint/import-record operational schema under the existing versioned ledger;
exclude these operational labels from the story graph counts. No domain seed change is needed.
Existing stores with no restoration records remain readable; migration must not guess a trusted
baseline or overwrite a nonempty vault.

## R5. File edits become candidates, never rewritten history

Compare the current working Markdown graph with the pinned baseline and current known facts.
The first supported edit is the exact text body of an existing current-head Revision. Preserve
the imported revision and its DERIVED_FROM words, even if that file reuses their identity.
Create a fresh file-origin candidate with exact proposed text, source/digest/note identity,
expected current head and a deterministic identity bound to that change. It is not installed
as an initial assumption and has no invented PROPOSED_BY Session or SUPPORTED_BY Check.

Unknown structural changes, identity/history/link edits, deletion, malformed content and a
divergent branch head conflict before domain changes. They are not silently interpreted as
approval. The existing head remains available as the working-store fact with conflict shown.
New-key/structural editing is outside this narrowly defined text-reconciliation operation;
it must fail explicitly rather than be presented as supported editing.

Repeated unchanged reconciliation creates no duplicate candidate. A newer observed digest
can supersede its source's pending text candidate without deleting history. Approval of an
obsolete file candidate conflicts. Do not reactivate an old candidate on an old receipt retry.
Cross-source competing candidates remain distinct and compare the installed expected head.

## R6. Sessionless composer approval and truthful projection

Extend the existing proposal/approval contract explicitly for file-origin candidates. Do not
route them through ProposeRevisionAsync, which correctly requires a real session/evidence.
ApproveRevisionAsync must resolve either the existing session proposal or a host-created
file-origin candidate. Both require actual trusted composer-origin Interaction words, the same
retry identity and transactionally checked expected head. No import action sets composerWords
or creates a LedgerApproval. On real approval, the user's sentence becomes the rule exactly;
historical imported nodes remain immutable and a fresh result is used whenever required.

Add `HarnessId.None` for trusted workspace composer observations without a harness. It means
"not reported", grants no capability, creates no Harness/Session node and is rejected for
ordinary harness registrations and lifecycle/file/tool ingress. It is structurally valid only
for the session-null host/composer words and approval observations defined here. Existing
recordings keep their original harness values. The file-candidate approval must not invent a
Copilot proposer merely to satisfy the current command's mandatory session join.

Expose imported origin in Revision/DecisionSummary results without rewriting their historical
basis/state. The App combines the lifecycle snapshot with real canonical events, shows file
candidates with source/digest and proposer/evidence "not reported", and selects them through
the same composer. It must not manufacture historical SceneEvents, deliveries, checks or
approval turns to make the imported graph visible. A fresh real registered session reads the
installed head and records a new real packet/delivery through existing tools.

## R7. Source-bound export checkpoints and linked worktrees

Move import/export baseline and pending-export intent from the undifferentiated schema fields
to a source-bound checkpoint. Establish the validated digest during reconciliation so the next
approval can export into a previously nonempty imported vault. Preserve the existing staged
publication, recheck, conflict and recovery behavior; an unapproved hand edit must not be lost.

One active export source is bound by the trusted workspace owner for its lifetime. Opening a
different linked worktree cannot repoint that source or rewrite another branch's `.mind`.
Identical history can reuse working facts and establish that source's own validated checkpoint.
Divergent heads conflict or remain reviewable candidates; they never silently replace global
workspace heads. Pending export recovery remains attached to its original source and private
owned paths, rather than being redirected to the newly selected branch.

All linked worktrees resolve the same home working store and contend for the same exclusive
writer ownership. Their `.mind` remains branch-local. This stage does not start C11 parallel
session/worktree orchestration; it establishes the correct storage and conflict boundary.

## R8. Stable startup and acceptance

D/Root reuses `.relate/store` in the validated home checkout and one durable workspace identity.
The identity is infrastructure configuration, never a second domain database. Keep per-run
coding directories, grants, sessions, descriptors and captured-source maps fresh and private.
The store/host stay alive until original recorder and check drains settle; retain ownership
through actual Relate process closure. Report competing ownership, startup failure and uncertain
cleanup honestly. Reopening never automatically sends a model turn or adopts an old SDK handle.

Required evidence before full B7 acceptance:

1. Real pinned Relate child stop/start and controlled App-owner reopen retain workspace, Seq,
   immutable receipts, heads and exact words; fresh registrations cannot adopt old grants.
2. Export, commit, clean clone without sidecars, import into an empty working store, then a new
   controlled MCP client reads the imported head. Label this separately from actual native Copilot.
3. Exact Unicode/CRLF/IDs/times/history and missing-provenance reporting; imported origin is visible
   in tools and App without synthetic historical events or new composer authority.
4. Unchanged/retry/lost-ACK/restart idempotence; cancellation/invalid graph/version/source/head
   conflicts are atomic and leave the original graph and source untouched.
5. A hand-edited head text creates one pending candidate; restart/repeat does not duplicate it,
   current head stays unchanged, real composer approval saves exact supplied words, obsolete and
   concurrent candidates conflict, and a later approval exports successfully to that same source.
6. Linked-worktree same-home lookup, identical-source reuse, divergent-head conflict, per-source
   export recovery, exclusive writer contention and original owned cleanup on startup failure.

Root owns the executable Contracts changes and shared wiring. A owns Store.Relate implementation
and real-store tests in its worktree. D owns App source/tests in its worktree. Host composer
changes stay with B. Integrate one reviewed dependency increment at a time. Both independent
reviews, appropriate solution/replay checks and current platform results remain required.

This supplement changes no C7 quota/F8 reference blocker, fixed date, cut order, actual four-chat
requirement or later addition gate. Native/manual UI remains unrun under the user's no-computer-use
instruction. No contract implementation, store mutation, SDK/model/UI or reference-project action
was performed to write this draft.
