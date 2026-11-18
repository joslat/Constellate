# Hand-over decision HO1

18 November2026. Adopted under delegated build authority after accepted F9/c6924ad. Both independent
[contract audits closed](reviews/2026-11-18-handover.md) before downstream implementation. See [the package](tracks/B-user-started-handover.md).

## Minimum and supported destination

Implement one explicit hand-over initiation to a fresh ordinary-Claude recipient from an owned
session in another harness. The source must be quiescent. The current public App's source harness
is Copilot or Claude; a Claude source has no eligible different destination in this first slice.
Codex remains qualified for rule reads and account reports, not a task destination. Do not label
account-only configuration as coding attachment or spend its reported reset. The first slice
uses one fresh Claude recipient slot per App owner, registered at Host startup and kept secret
until authorization. This avoids a dynamic credential/registration service. Reopening creates a
fresh owner/slot; an uncertain native attempt is never replaced automatically.

The recipient starts with only the task id on stdin. Generic launch instructions tell it to obtain
the captured hand-over context and read the scoped rules through the Host. Do not reuse the
checkpoint-specific Fixer policy or pass rule words as startup context. The public recipient can
continue the selected repository task within its configured tools; qualification may request only
context/rule receipt in an explicitly controlled note. Readiness, process exit and task success are
distinct. No full generic chat surface, Codex coding/file capture or task-success inference is added.

## Canonical facts

All variants select `handoverProtocol: "handover-v1"`, require Observed normalization, a nondefault
timestamp and a session in a real harness. Unknown/mixed fields are invalid; an absent discriminator
keeps old SessionContinued payloads raw-only. Projection requires the internal Handovers plus
HostIdentity capabilities, reserved host SourceId and exact owner constellate-handover. Public
registration masks are unchanged. No agent tool or HTTP route authorizes/starts a transfer.

1. New **HandoffRequested** captures the explicit App action. Its envelope names the source
   session/harness; it creates no recipient Session or delivery. Closed payload:

```json
{"handoverProtocol":"handover-v1","Handoff":{"id":"handoff:1","task":"resume-import","goal":"Resume the checkpoint import safely.","from":"source-session","to":"fresh-recipient","targetHarness":"ClaudeCode","Git":{"repository":"repo:opaque","folder":"checkout","branch":"main","commit":"0123456789012345678901234567890123456789","dirty":false,"dirtyOverride":false},"note":"Exact editable note, including whitespace.\n","transcript":null}}
```

The named source must exist in the bound workspace/harness and be assigned to the task. Goal is
required nonblank bounded task-definition text, separate from the editable note and rule words.
Capture it from the trusted owner's bound task definition; the Store must compare it exactly
with the existing Task.goal before request projection. It is immutable context, not an editable
replacement task. An opaque task id and empty note still convey this goal. No new task-read store
operation or model hint is needed. Target id
is fresh and different; its harness is different, never None. Notes preserve empty/trailing/newline
text, up to4096 UTF-16 characters; no model generates or approves a rule. Transcript is null or
`{source,reference}` from a supported connector, with source matching the donor harness. A private
stdout capture is not a vendor transcript. Never fetch/execute a pointer. Initial support reports
no pointer rather than inventing one from a session id.

Git facts come from the trusted selected physical checkout: opaque repository id, safe folder
label, named branch, full40/64 hex commit and observed dirtiness. Unborn/detached/unsupported state
is refused. Dirty needs explicit dirtyOverride for this action. Capture and recheck physical
identity/branch/commit/status before launch; drift refuses launch. This is a point-in-time check,
not an exclusive repository lock or a snapshot of uncommitted file bytes. Never stash/commit/
switch/modify Git implicitly. A note is context, not a route to approval or a filesystem command.

Supported prerequisite: local Git and the selected checkout's Git policy are trusted and quiescent
during capture/revalidation. Concurrent config/include/attributes/index-policy mutation is unsupported.
Discovered filters/gitlinks are refused before status under that prerequisite. This is not an
untrusted-repository execution sandbox or an exclusive policy lock; a later drift check does not
prevent a concurrent policy change from engaging a filter in the intervening status process.

2. Existing **SessionStarted** records positive native process start, from the trusted owner
   callback before stdin. Planned recipient ids alone never draw a session. The recipient's private
   tool registration has no external lifecycle/write/approval capability.
3. **ToolReturned / read_handover** records context issuance, distinct from rule delivery:

```json
{"handoverProtocol":"handover-v1","tool":"read_handover","Handoff":{"id":"handoff:1"},"requiredKeys":["import.checkpoint"],"basis":"tool returned"}
```

Its envelope names the actual recipient. First context read captures the current task-scope key
set (at most64, distinct), not a packet or revision delivery. That key set stays fixed for this
initiation; each read_decision still resolves its current head. Repeated context reads return the
same captured context/receipt/key set. Later additions do not rewrite that observation.
4. **SessionContinued** confirms the actual native context/rule results, after correlation with
   canonical recipient receipts. Closed payload:

```json
{"handoverProtocol":"handover-v1","Handoff":{"id":"handoff:1"},"Context":{"sourceId":"host:handoff-context:1"},"Packets":[{"key":"import.checkpoint","id":"packet:1"}],"basis":"tool returned"}
```

Envelope recipient/harness must match the request. Context must reference that Applied issuance;
distinct packet/key pairs must cover exactly its required key set and belong to this recipient.
An empty key set has no fabricated packet. The trusted Native observer must match actual tool
results to the canonical context and packets; model prose is insufficient. Basis describes the
Host's existing tool-returned delivery semantics, not model use or task completion. Confirming a
read after the recipient exits does not invent an active process. Never end the source merely
because context was handed over.

## Store and read boundary

Keep the ten-operation IMindStore. Use fixed parameterized projection and canonical ReadEvents;
add unique Handoff.id. Request creates a Handoff record linked to the existing source/task, with
planned target as metadata only. Context issuance records its receipt/key set. Continuation links
the existing source and observed recipient with HANDED_TO after checking their workspace/task/
harness and recipient packets. It changes no rule, approval, artifact, .mind export or old story.
Immutable receipts/retries retain ids, timestamps and exact captured fields. Conflicting retries
fail; raw-only requests/issuance/continuation never acquire graph or presentation authority.

Add one conditional read-only MCP/HTTP tool **read_handover {task}** only for the configured
recipient slot. It returns the durable captured request including its required task goal, trusted local working directory, first
context receipt and required keys. Other sources retain the original four-tool catalogue and
cannot call it. This recipient may call read_handover and read_decision only; the task/key must
match its activated binding/context. No transfer/start/approve/propose tool is added for it.
Credentials cannot activate the slot before committed authorization and observed native start.
Context issuance is not a rule packet. Current rules reach the recipient only through its own
read_decision calls. No presentation replay becomes an operational writer.

## Lifetime, UI and verification

The owned current-live sheet captures source/destination/task, observed Git, exact editable note,
reported transcript and explicit dirty override. Borrowed/history/replay cannot start. Prepare,
authorization acknowledgement, actual start, context issued, native results confirmed and cleanup
uncertain stay distinguishable. A lost authorization acknowledgement retries the original action;
once launch starts, retries reuse its original task/result and cannot start another native root.
Retain/join original writes, start, exit and pipes on cancellation/closure; no success after owner
closure. Unknown cleanup stays unknown. Backend freshness/account match and source coding success
are not invented from quotas or context transfer.

Tests must cover authority/raw-only/no agent start, source/task/target constraints, clean/dirty
override/unborn/detached/drift, exact note/pointer semantics, immutable retry, actual recipient
scope/context/packet ownership and no premature link. Exercise real Relate and actual HTTP/MCP,
headless sheet/history and original-task closure. Native qualification follows source gates with
one bounded Sonnet/low recipient, task-id-only input and canonical/native correlation. Controlled
source/user input remains labelled; no physical human input or two-model task-success claim follows.
Reuse unchanged CP readiness/reader evidence; do not retry Codex or consume a reset for this slice.
