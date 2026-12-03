# B7: shared-mind restoration and reconciliation contract

17 November 2026. Revision3 policy accepted after independent correctness and design reviews under the standing
[build authority](build-authority.md). Configuration acceptance is complete at d5ea0c3,
[CI43990552428](https://github.com/joslat/Constellate/actions/runs/43990552428): each OS1438/0/0.
This document makes the next B7 stage concrete. It is not implementation or full B7 acceptance.
Both policy reviews close at SHA256B590FDD371D586D4736AC669F921FC36CECAAEB40AF4621C94C89A8F8152A8AE;
this status update changes no reviewed policy. Executable contract changes need their own review.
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

`MindSnapshot` carries the validated pinned-baseline graph and the separately observed working
graph (including their canonical content digests); it does not collapse an edited graph into
its baseline. The trusted loader independently materializes and binds each side. The total-byte
bound applies cumulatively to that materialization; graph/file/count limits are explicit in
the executable shapes and may not be bypassed by splitting the two inputs.

- `ReconcileMindAsync(MindSnapshot snapshot, MindSourceContext source, CancellationToken ct)`
  returns an immutable `MindLoadResult` identifying the source/digest, imported facts or pending
  candidates, and a disposition. It accepts data records, never Cypher or a database path.
- `ReadSharedMindStateAsync(CancellationToken ct)` returns a consistent bounded snapshot of
  source checkpoints, imported rule history and file-origin pending candidates for the App.
  It does not synthesize a stream of historical SceneEvents.

The state snapshot includes a monotonic lifecycle version and canonical last-Seq fence, read
consistently under the writer. Increment the lifecycle version for reconciliation, candidate
resolution and publication changes; do not allocate fake historical canonical events. The App
must combine it with the canonical prefix at that fence, buffering later events or refreshing
on a mismatched version/fence. A canonical approval cannot be followed by a stale snapshot that
resurrects its candidate. The imported/file-candidate overlay is current-live state only;
historical Replay uses its recorded observations without overlaying today's imported heads or
pending candidates. Missing historical source state says not reported. Test both a concurrent
approval/read and a historical Replay after a newer import; no snapshot framework is required.

The trusted host startup factory supplies source context after read-only Git/path validation.
Neither Markdown fields nor an MCP/HTTP payload can select a trust mode, workspace, store,
baseline, export destination or import authority. The loader is internal application plumbing;
it is absent from recorder ingress and model tools. Existing RecordAsync authority is unchanged.

## R2. Historical baseline and trust boundary

`MindSourceContext` binds the already selected workspace, validated Git home/worktree, selected
repository-relative `.mind`, immutable baseline commit/tree identity, content digest and the
expected source checkpoint version. Absolute local paths remain private working-store metadata.
The content cannot supply or override those bindings.

For a new store with an empty rule graph, the trusted workspace-opening policy may select the checked-in `.mind` tree
at the explicitly opened repository's HEAD as its initial baseline. Read it from local Git
objects; do not fetch, execute repository code/hooks, reset Git, change trust configuration or
use arbitrary revision text from files. A missing/empty baseline contains no rule facts.

Represent verified absence explicitly: null commit/null tree means positively verified unborn
HEAD; a known commit/null tree means that exact commit has no selected `.mind` subtree; a known
commit/tree binds that subtree. Null commit/non-null tree and empty-string sentinels reject.
Git errors, missing processes and unreadable objects are not proof of absence. Either absence
case requires a canonical empty baseline graph and no imported Origin claims. Observed working
content still uses known-fact/candidate/conflict rules; pin the absence checkpoint so a later
HEAD cannot silently become an authoritative baseline. Actual imported Origin always identifies
a real recorded source commit.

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

Pinned1.0.1 refuses `--read-only` on a fresh Markdown copy without engine metadata, and a writable
open with notes already installed can rewrite them. Initialize the positively owned exclusive
private engine directory while it is EMPTY of source concepts/configuration, using only the
fixed read query `RETURN 1 AS initialized` and explicit Markdown mapping
`Revision=text;Interaction=text`. Retain/join that child before installing protected source
copies. From that point use only fixed `--read-only` fact queries with the same explicit mapping.
Verify the protected file set and every copied concept/configuration byte before and after those
queries; any unsupported new/modified source file fails closed. Preserve exact parsed rule values
too, including Unicode, outer whitespace and CRLF represented by the export codec's frontmatter
when a bare body cannot preserve them. Do not trim, normalize or infer a text fallback.

The exact engine root entries `.cypherlite/`, `.cypherlite.lock` and `.cypherlite.writer` are private
cache/lease metadata. Reserved view basenames `index.md` and `log.md` at any hierarchy level are
derived codec output, excluded as graph input; this is no general Markdown/prefix exemption.
Adapter-owned private ignore/ownership files are infrastructure metadata, never source claims.
Original reserved views and all other Git/working source files remain untouched. The original
source is never opened as an engine. This grants no graph-write input, working-ledger mutation
or approval authority and never permits supplied Cypher. Actual initialization/readback sequence,
byte/value preservation and cleanup require pinned-binary runtime tests before loader acceptance.

The compatible v1 shared graph contains:

| Record | Preserved data |
|---|---|
| Decision | exact key and scope; one approved historical HEAD |
| Revision | exact id, text, basis, state and timestamp |
| Interaction | exact id, author, text and timestamp |
| Edges | HEAD, SUPERSEDES, DERIVED_FROM with their exact endpoint identities |

`name` and portable filenames are projections, not identity or authority. Workspace/task/harness
bootstrap comes from trusted factory configuration, not missing exported metadata. The supported
shared-graph scope in this supplement is exactly `workspace`. Reject task/session/personal or
unknown scope; do not invent missing task bindings or expose such rules through workspace-wide
reads. Broader scope requires a separate reviewed amendment. The authored fixture already uses
workspace scope, so its historical facts remain unchanged.

First compare working content with the validated pinned/known graph and classify the narrowly
allowed current-head body-only differences in R5. Those differences are candidate input, not a
mutation of historical Revision or DERIVED_FROM words. Validate the preserved baseline/known
graph and every non-text field/link strictly. An edited body's mismatch with its unchanged
historical Interaction must not reject that permitted candidate or rewrite that Interaction.
Other user-word/identity/history inconsistencies still reject. Then validate the complete
classified materialized input before domain writes: allowed labels/properties/edges,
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

Immutable imported source claims include the original recorded state. They are distinct from
the live Revision projection: a real authorized approval may supersede an imported approved
head and change its live state to `superseded` under existing ledger policy. Identity/text/basis/
historical times and original source claims stay immutable; the actual head/state transition
is observed new work. Revalidating an established source's pinned baseline compares its original
claim and known authorized transitions, not an obsolete live-state equality. An arbitrary file
state edit is still a conflict. Reads expose current state together with imported origin/original
state; later known publication/reconciliation must not misclassify that legitimate transition
as a historical mutation or reopen a resolved file candidate.

## R4. Atomic reconciliation and durable identity

Use one managed transaction under the existing writer for complete graph validation against
current store state, domain additions, source checkpoint and immutable import result. Fixed
Cypher uses value parameters. A cancelled/failed transaction leaves no partial import. A lost
acknowledgement is resolved by the original durable identity, not by repeating new imports.

Request identity is `(workspace, source identity, expected source-checkpoint version, snapshot digest)`,
with all canonical input/source context bound to it. Resolve an original committed request before
checking current staleness; identical retry returns its original result without mutating current
state. Changed input under the same identity conflicts. A genuinely new observation uses the
current checkpoint version. Thus A-to-editB-to-revertA retires B under a new observation, while
retrying the original A request returns its old receipt and cannot reactivate a candidate.
Compare checkpoint version and expected heads transactionally for a new observation. An identical
current snapshot is a no-op: no candidate duplication or checkpoint-version churn is required.

Initial trusted baseline import preserves original IDs/words/times/edges, installs its historical
heads only in an empty rule graph, and records imported provenance. Workspace/task bootstrap
alone is not a nonempty rule graph. For a nonempty existing mind, including a legacy store with
no source records, baseline registration is allowed only when every incoming fact already
exists identically and each incoming decision's installed head is exactly the same identity.
It adds source metadata only, never new claims or a head move. Any incoming unknown/different
identity or head conflicts; unrelated existing working facts remain untouched. For established
sources, reuse exact known facts and apply only the explicitly permitted candidate behavior.
Never clear
the ledger, reset Seq, alter receipts or replace unrelated live facts. Imported history counts
as history, not as new observed sessions/approvals. Operational import records are separate from
canonical event receipts and do not pretend that old events were observed on this machine.

Add source/checkpoint/import/candidate/resolution operational schema and exclude those labels
from story graph counts. No domain seed or event-format change is needed. This requires ledger
schema version2: old version1 implementations must refuse the migrated store before writes.
New code validates version/binding before schema/domain mutation, creates new stores at2 and
performs one explicit supported1-to2 migration preserving all domain facts, Seq and receipts.
Unknown/future versions fail before writes. No general migration framework is required.

Before migration or ANY startup export recovery, positively validate the source/Git binding.
Do not run the old unsourced RecoverExportsAsync first. A legacy pending export with no provable
original source remains blocked/conflicted and untouched; do not guess that the newly selected
MindDirectory was its source. Fail migration/recovery before publication if that binding is
unknown. Source-aware pending work remains attached to its recorded original source. A migrated
version2 store cannot be opened by a version1 writer that ignores these rules.

## R5. File edits become candidates, never rewritten history

Compare the current working Markdown graph with the pinned baseline and current known facts.
The first supported edit is the exact text body of an existing current-head Revision. Preserve
the imported revision and its DERIVED_FROM words, even if that file reuses their identity.
Create a typed operational file-origin candidate containing exact proposed text, source/note
identity, note-version/content digest and expected current head. It is not a Revision or initial
assumption, and has no invented basis, PROPOSED_BY Session or SUPPORTED_BY Check. Only actual
composer approval creates its fresh user-stated Revision.

Unknown structural changes, identity/history/link edits, deletion, malformed content and a
divergent branch head conflict before domain changes. They are not silently interpreted as
approval. The existing head remains available as the working-store fact with conflict shown.
New-key/structural editing is outside this narrowly defined text-reconciliation operation;
it must fail explicitly rather than be presented as supported editing.

Candidate identity is per note: `(workspace, source, logical note identity, note change generation,
expected head, proposed text digest)`, with exact content checked against hash collisions. The
durable per-note generation advances only when that note actually changes, including a revert;
unrelated notes changing the vault digest leave it unchanged. Returning to body B after B was
retired (B-to-A-to-B or B-to-C-to-B) creates a new candidate identity, never reactivates the old B
candidate and never makes an old approval reference current again. Whole-vault digest
is an observation identity, not candidate identity. Editing note B must reuse note A's unchanged
pending candidate when A's body/identity/expected head are unchanged. A real change to the same
pending note supersedes its candidate without deleting history; a revert to published content
retires it under a new observation. Obsolete approval conflicts. An old request retry changes
none of this. Cross-source candidates remain distinct and compare installed expected heads.

On approval, durably resolve that exact observed note version/content to the actual resulting
head and exact human words. While publication is blocked by another edit, reobserving those
still-unpublished note bytes must not reopen the approved candidate, even if another note's
change advances the whole-vault digest. A later change to an already resolved but unpublished
note conservatively conflicts until publication/reconciliation, rather than guessing against
an obsolete Revision file. Successful publication advances observed/published note checkpoints
together. These are small source/note lifecycle records, not a merge framework.

## R6. Sessionless composer approval and truthful projection

Extend the existing proposal/approval contract explicitly for file-origin candidates. Do not
route them through ProposeRevisionAsync, which correctly requires a real session/evidence.
ApproveRevisionAsync must resolve either the existing session proposal or a host-created
file-origin candidate. Both require actual trusted composer-origin Interaction words, the same
retry identity and transactionally checked expected head and current note-candidate status.
No import action sets composerWords or creates a LedgerApproval. On file-candidate approval,
always create a fresh user-stated Revision and real DERIVED_FROM link, with the exact human
sentence; never fabricate an unattributed proposed Revision to satisfy the old session join.
Imported source claims and historical text/basis remain immutable; the old head's live state may
become superseded through this actual approval as R3 defines. Existing session-proposal policy
stays unchanged.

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
to a source-bound checkpoint. Keep PublishedDigest (last validated clean/imported or successfully
published baseline) separate from ObservedDigest (current protected source bytes). Observing a
dirty vault never advances PublishedDigest or grants publication authority. Reconciliation
establishes source/note observations and their pending/resolved state, not a blanket export base.

Block whole-vault publication while ANY unresolved source edit or structural/source conflict
remains. Approving A out of edited A+B, or approving an unrelated rule, commits the exact human
approval in the working ledger but leaves B's unapproved disk bytes intact and retains a durable
retryable blocked/conflicted export intent. Candidate resolution survives restart. When every
observed difference is resolved and the current vault still matches the protected ObservedDigest,
publication may write the approved graph. Preserve staged publication/recheck/recovery; a late
file change blocks publication. On success advance published/observed source and note checkpoints
atomically with its acknowledgement. Do not require overwriting an unknown or changed source.

Validate durable source/Git binding BEFORE export recovery, including on startup/migration.
A matching path/content hash alone cannot redirect an old pending intent into another branch.
Unknown legacy source remains blocked/conflicted without touching the vault or guessing trust.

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
7. A-to-editB-to-revertA under new observations retires B; lost-ACK retries of old A/B requests
   return immutable results without reactivation. B-to-A-to-B and B-to-C-to-B create new note
   generations/candidate IDs, and obsolete B approval references still conflict. Unrelated-note
   edits retain the unchanged note's generation/ID. Unchanged source observations do not churn.
8. Edit notes A+B, approve A, then change/reconcile B: A stays approved/resolved with identical
   candidate/result/words, B survives on disk, and unrelated approval cannot publish over B.
   Same-note pending changes supersede correctly; resolved-but-unpublished changes conflict.
9. Coherent lifecycle-version/Seq reads during concurrent approval never resurrect a candidate;
   historical Replay never acquires today's imported heads/candidates through the live overlay.
10. Unsupported scope, unknown schema version, legacy source-less pending export and changed
    branch/source recovery all fail before destructive writes. Supported1-to2 migration preserves
    facts/Seq/receipts; a legacy version1 writer refuses the migrated version2 store.
11. Import approved head H, then actually approve R through the composer: original imported
    state claim remains approved, live H becomes superseded and head R has exact human words.
    Reconcile the pinned baseline, publish and reopen without false mutation/candidate/conflict
    or loss of either source provenance or the real state transition.
12. Positively verified unborn HEAD and a known commit without `.mind` both open with empty
    baseline/no invented provenance. Reject null-commit/non-null-tree, Git read errors posing as
    absence and nonempty historical claims without a commit/tree. Later HEAD creation alone
    does not promote unknown working graph contents to imported approved history.

Root owns the executable Contracts changes and shared wiring. A owns Store.Relate implementation
and real-store tests in its worktree. D owns App source/tests in its worktree. Host composer
changes stay with B. Integrate one reviewed dependency increment at a time. Both independent
reviews, appropriate solution/replay checks and current platform results remain required.

Review revision3 closes the initial and recurrence/state findings recorded in
[the review report](reviews/2026-11-17-mind-restoration-contract.md). Both independent policy
rechecks are complete. Executable contract review remains before downstream implementation.

This supplement changes no C7 quota/F8 reference blocker, fixed date, cut order, actual four-chat
requirement or later addition gate. Native/manual UI remains unrun under the user's no-computer-use
instruction. No contract implementation, store mutation, SDK/model/UI or reference-project action
was performed to write this draft.

## S06. Retraction review and delivery

3 December 2026. The workspace owner can propose retraction of an exact
revision in the approved or superseded shared history. The proposal keeps
the human's reason exactly as typed. A separate human approval authorizes
the guarded exporter to add the review note to `.mind`. It never changes
the original rule words, graph head, prior deliveries or retention pin.
Rules remain available while a proposal or review is pending.

The closed portable `Retraction` note records its proposal UUID, reason,
approval timestamp and one `RETRACTS` reference to the exact `Revision`.
It has no live actor or acceptance field. A pinned Git baseline can
report the committed note as a source claim. That claim cannot supply
missing local human authority or prove pull request approval. Working
file creation and arbitrary commits cannot activate retraction. Unbound
structural changes are rejected by existing reconciliation. The guarded
exporter retains approved published notes with their source checkpoint.

Activation binds the exact note to the confirmed GitHub repository ID,
base branch, reviewed pull request head, merge commit and `.mind` tree.
An approval pins the supported origin and base when present. The operator
confirms the GitHub repository ID and PR number in Memory. An earlier
approval without a recorded destination requires the same explicit
confirmation in its original bound checkout. The writer verifies a
pre-merge approval on the exact PR head from a separate account with
repository authority observed at verification. A later adverse decision
from that account disqualifies it. Git verifies the note bytes at the
merge and current base commit. The reviewed merge must be in the base's
history.

After activation, listings, a keyed read, unkeyed recall and new Give
admission exclude the exact retracted revision. A retracted head is
unavailable for new delivery and does not fall back. A separately
approved successor can be issued normally. The writer checks recall and
Give at admission as well as in read-side filters. Preserve application
of earlier receipts, known in-flight deliveries, exact retries, and all
historical views. A missing note cannot restore a rule.

An approval with pending or conflicted export remains the same approval.
The owner can retry publication against its original source and receipt.
Imported claims never enter the owned approval or verification path.
The original activation shape remains readable as raw history.
