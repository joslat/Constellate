# Observed sub-agent groups

18 November 2026. Adopted under the user's standing build authority. This is the first ordered
addition after the accepted live loop. Executable contract review precedes downstream reliance;
feature acceptance still requires recorder, Host, real Relate and headless App integration and
correctness/design reviews.

## Scope and evidence

The smallest C10 increment is a tray of observed sub-agents beneath the registered root session.
Add D12 for its App presentation; D7 remains the later budget/hand-over sheet. Current Claude
[hook documentation](https://code.claude.com/docs/en/hooks#subagentstart) reports agent identity
and type. Start can recur on resume or messages; stop means a response finished. These hooks
provide neither workflow nor immediate-spawner identity, success, phases, purpose or model.

The first Run is therefore a **derived session group**, not a reported workflow or proof that
its root directly spawned every member. Membership means observed within the trusted root's
hook scope. Count distinct member identities, not starts. Repeated starts/stops are observations
of response activity, allowing resumes; they are not process lifecycle or task outcomes. A stop
without an observed start does not create a member. Zero active members does not close a group.
Nested immediate parentage and child Mind deliveries remain not reported.

## SG1: additive payload grammar and trusted authority

Existing Run* enum values acquire these closed grammars only with the explicit top-level
`runProtocol:"observed-subagents-v1"` discriminator, required alongside the fields below:

| Kind | Payload |
|---|---|
| RunStarted | `Run:{id,origin:"derived-session-group"}` |
| RunMemberStarted | `Run:{id},Member:{id,role?}` |
| RunMemberEnded | `Run:{id},Member:{id}` |
| RunEnded | `Run:{id}` |

Identifiers use existing bounds. Role is the literal reported type, absent when unreported.
At is the actual non-default receipt/observation instant, never invented native time. Envelope
Session is the registered root, with its actual Harness. Mixed Native/Cli/approval/delivery and
unknown fields fail. Historical Run payloads without this discriminator remain raw-only,
including payloads already containing Run objects. Unknown protocol values fail. Canonical
raw-only receipts never acquire effects on retry.

Add Runs authority and optional trusted in-process RunEventBinding(RunId, MemberSession) on
EventContext. It is never deserialized from event/protocol JSON. Projection requires a matching
binding and Observed normalization, even under All. MemberSession is required only for member
kinds, equals Member.id and differs from root and RunId; RunId differs from root. Mismatched
bindings are forbidden before receipt access. Public source registrations do not gain Runs.
The narrow Host hook adapter validates its registered native-root binding and derives canonical
group/child identities. Native identifiers or a model cannot select unrelated children or grant
child tools, deliveries or approval.

Assign a durable local identity per actual hook invocation; retries reuse it, identical later
notifications do not. Payload hashing alone would collapse legitimate repeated observations.
Retain bounded metadata only, excluding transcripts, assistant words and their paths. Hook
capture is opt-in; the checkpoint launcher keeps hooks disabled and parent_tool_use_id rejection.

## SG2: fixed projection and compatibility

Project `(root:Session)-[:STARTED]->(group:Run)-[:HAS_MEMBER]->(child:Session)`. STARTED means
the root's derived observation group began, not immediate spawning of its members. Persist
workspace/root/source ownership on the group. Check these and existing membership before
privileged receipt access. Member start atomically creates a fresh child and membership;
reject unrelated existing children, self-membership, cross-group reuse, reparenting, foreign
owners/workspaces and changed-body retries. A known member may resume/stop again. Stop metadata
belongs to membership, not SessionEnded. Stop-before-start and observations after group end fail
without partial effects. RunEnded requires an actual explicit owner observation, initially
positive owned root closure, never a count heuristic. Missing child stops stay missing.
Positive owner closure must also seal an observer that has not seen a child: record its stable
attachment group and close it with zero members. This retains the close boundary across restart
without inventing child activity. Group-open/end are two operations; a partial acknowledgement
is uncertain, and retries preserve the original close timestamp.

Add a unique Run identity constraint. Keep parameterized fixed Cypher, Host-only writes, existing
schema migration rules and ten store operations. Use ReadEventsAsync for presentation/replay,
only applied records, with the existing sequence fence. Preserve story-only graph counts,
historical receipts, the actual 132-event recording and authored story fixtures. Children gain
no credentials, packets, approvals, files or checks by association.

## Acceptance boundary

Test malformed/bounded grammar, missing/mismatched authority including All, raw-only retries,
owner/workspace/member isolation, recurring observations, atomic rejection and real Relate reopen.
Exercise controlled hooks through Host/Store to the anchored root tray and timeline bracket.
Show observed counts and response states; unknown fields say not reported. Cover multiple members
and folding, without invented planned members. Qualify actual native hook shapes in one bounded
ordinary-model parent/child run after controlled integration and source review. Distinguish actual,
controlled and authored evidence. Native UI is not authorized.

Execution refinement: C10 is the accepted technical capture/ledger increment; C16 records native
fixed-child qualification, and D12 consumes the accepted applied-event grammar. C16/D12 may
proceed independently inside this same phase; both must pass before its exit gate.

Worktree, second-harness, budget and memory additions remain later. This Claude-only slice does
not establish complete C9 production hook-floor support. Root owns shared contracts/wiring;
Store, Host, Recorder and App own their respective isolated source/test worktrees.
