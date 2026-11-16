# C bounded execution increment

Status: both final independent code reviews are closed after all required repairs. Final author
verification passes431 AHP tests; correctness independently passes64 focused cases. Integration
and actual model/native compatibility remain separate and pending.

## Accepted scope

Keep EmptyLauncher permanently denied. Add one bounded ExecuteOnceAsync operation for an
original owned role handle, with scalar evidence and no public SDK/RPC/model-selection interface.
Each role gets one attempt, including failed/unknown sends. Only one attempt may be active.
Require existing verified binding/authentication/exact-six metadata, four committed starts and
healthy recording before execution.

Use the pinned public SessionConfig.Capi.EnableWebSocketResponses=false option. The SDK documents
this as forcing HTTP Responses transport for CAPI; keep all WebSocket opening denied. An unexpected
transport fails closed. Supporting another transport is outside this increment. This replaces the
earlier proposed WebSocket forwarding branch with a smaller first execution boundary.

One private HTTP inference lease admits only the active original runtime SessionId, a valid
RequestId, no reported parent agent and a bounded consistent root actor. A root AgentId may be
present. AgentInvocationId remains an independent per-request fact. Forward through the base SDK
handler with cancellation linked to the runtime request, lease and disposal. Retain response/body
ownership past headers so revocation cancels/disposes ongoing streaming. Log no URL, header,
request/response content or credential. Do not add private routing facts to the closed Native contract.

ApproveOnce is limited to PermissionRequestMcp with the active PermissionInvocation.SessionId,
fixed bridge identity, one of its four exact internal MCP tool names and a valid ToolCallId.
Reject program-owned requests and all other permission kinds. Arguments, display labels,
recommendations and ReadOnly supply no authority. Model-facing tool names stay separate.
Correctness pre-review additionally requires rejecting ManagedApprovalRequired=true, even for
otherwise valid MCP calls; the pinned SDK says managed policy requires a human response and must
not be automatically approved. Missing/benign projected prompts cannot clear that raw marker.
Source callbacks admit only the active original role and recheck admission after serialization.
Already accepted immutable writes may finish; revoke new admission, drain and report accepted work
without repeating or undoing it. A healthy per-role close must not stop the shared source service
needed by later roles.

Construct controller messages with Source=System and one stable ClientTurnId. Retain the original
SendAsync task; its result is the submitted message id. Match an observed root UserMessage by
MessageId and ClientTurnId, and a root assistant response by OriginatingMessageId. Preserve idle
as a separate observed quiescence fact after correlation. Old/pre-send idle cannot authorize
progress. Never expose request completion from the latest message/turn or session-wide idle.
Public SendAndWaitAsync can fall back to idle waiting; its stronger correlated result is internal.

On cancellation, deadline or failure, revoke inference/source admission, retain one original Abort
task and boundedly drain accepted source/recorder work. Close only the original owned session.
Before another role, require exact send/root correlation, observed quiescence, confirmed accepted
work and the original exact-id deletion acknowledgement. Unknown send, abort, drain or close poisons
progression: no resend, new write or next context. Native-tail completeness stays not reported.

## Integration boundary

First actual coding acceptance targets importer/control. No hello-world or scripted fixture counts.
The [coordinator integration plan](../tracks/live-source-integration.md) records those instructions,
source inspection and independent measurement boundaries; its review is separate from code acceptance.
The [private coordinator probe](2026-11-16-source-generation-probe.md) implements that plan and passes
both source reviews after correcting unknown failure-path counts. It is unbuilt/unrun and is not
the production startup deliverable.
The real model must introduce/read initial assumptions through the existing tools and write source
whose immutable snapshots are independently checked. No canonical source substitution.

The one-send closed proposer cannot later re-read R2 after human approval. FindStale intentionally
includes recipients without artifacts; it must remain truthful and unchanged. The authored test's
explicit proposer refresh stays authored. Do not fabricate a fresh receipt or filter away a stale
proposer. Showing the original importer's failed file remains required; the complete human-approval/
fixer story and any needed later refresh refinement remain open.

## Review and verification pending

Implementation progress: the owner reports31 focused synthetic cases passing, followed by one
new failing disposal regression: a throwing response Dispose skipped release of its retained HTTP
owner. The scoped repair is in progress, then full AHP verification and exact-path freeze follow.
No test process is live at this report; no native SDK/auth/model/UI action ran. These are candidate
checks, not integrated test totals or final code acceptance. Exact final commands/results follow
with the frozen candidate.

The disposal repair now passes in the37-case focused selection,0 failures/skips,3seconds reported.
The owner starts the full AHP command on original session16420 and polls that same handle; Root
does not restart or try to poll a worker's thread-local handle. Full result and final scope remain
pending. Coverage includes healthy importer-to-control progression, late ACK/cancellation and
accepted-versus-queued source writes as well as HTTP/permission/correlation boundaries.

The first full AHP run finishes404 passed/0 failed/0 skipped,36seconds. A final native-error/abort/
shutdown regression then reproduces3 failures: a later idle could hide a known pre-quiescence
failure. The correction revokes immediately on those active-attempt failures; expected native
shutdown after deliberate revocation remains raw. Focused40 now pass with0 failures/skips,
4seconds. The final full rerun is live on the owner's original session42404; its outcome remains
pending. No native SDK/auth/model/UI action ran.

The final original full handle completes407 passed/0 failed/0 skipped,35seconds; focused40 pass
in4seconds. Twelve C paths freeze on6c0ddf9, with no live test process and scope/whitespace guards
passing. Independent correctness contract_tool_review and design lifecycle_design_review then
inspect the source. Their initial passes require these repairs, grouped by ownership boundary:

| Required repair | Evidence and disposition |
|---|---|
| Lease-bound body operations and honest read ownership | Read/copy paths omit lease cancellation/post-read checks, so a late/completed read can return after revocation. Zero-length reads are also mistaken for EOF and release a still-live body. Add held/completed/empty-read regressions; repair in progress. |
| Local HTTP failure propagation | Forward/read/copy/native-cancellation exceptions can settle outstanding ownership without making the attempt unavailable. Later response/idle must not hide a known local fault; deliberate revoked cleanup stays distinct. Both reviewers confirm; repair in progress. |
| Positive child attribution | ParentToolCallId alone is a reported child correlation even when AgentId is absent. It cannot establish a root assistant response or release a root MCP permission owner. Preserve raw facts; add parsed regressions. |
| Uncertain close blocks progression | A bridge/descriptor cleanup failure can coexist with exact deletion ACK. Returning Closed and admitting Control then violates the unknown-close rule. Preserve the ACK fact but propagate owner uncertainty to attempt/progression. |

No further architectural issue was found in the12-path initial pass. Reviewers ran source inspection
and design's git diff --check only, with no tests/native actions in that pass. Author407/40 counts
remain pre-repair evidence. Final source, affected tests, full AHP and both rechecks are pending.

The repaired candidate passes63 focused/430 full AHP tests with0 failures/skips, exit0 (5/34seconds),
same12 paths. Correctness independently reruns63 successfully and design closes all initial groups.
Correctness then confirms one additional lock inversion: cancellation registration in the Ownership
constructor can synchronously call Attempt.Fail while lease.state is held, opposite the status/event
attempt.sync-to-lease.state order. A bounded deterministic regression reproduces1 failure and releases/
awaits its test tasks. Registration now occurs outside the lease lock after atomic owner reservation,
with cancellation rechecked before forwarding. Focused64 pass in5seconds; full rerun62914 remains
pending. Both final rechecks of this narrow correction still follow; no native action ran.

## Final code acceptance

The original final full handle62914 completes431 passed/0 failed/0 skipped, exit0,34seconds;
focused64 pass in5seconds. Same12-path source/test/component-doc scope, whitespace clean, no live
test process. Correctness independently runs the exact focused filter with --no-build --no-restore:
64 passed/0 failed/0 skipped, exit0,7seconds, complete result metadata retained.

Both correctness and design close with no remaining required findings. Callback registration now
follows atomic reservation outside the lease monitor; revocation/End also release that monitor
before failure callbacks or registration disposal. The bounded cancelled-admission test exercises
concurrent status/event progress, zero forwarding and retained owner release, then releases/awaits
its test reader. All earlier body/copy/EOF, fault propagation, child attribution and uncertain-close
findings have evidence-backed fixes. No broader framework, transport, multiturn or contract change
is introduced. Reviewers perform no native SDK/auth/model/UI action. Actual coding proof is next
after source commit, combined integration tests/replay and helper compilation.

Author3f9a6f3 is integrated in e8d887d alongside D's reviewed startup. Coordinator solution test
exits0:861 passed/0 failed/0 skipped across11 suites, including431 AHP and68 App. Authored replay
also exits0 with21 events, only chat1 stale, correct provenance, UI uninitialized and child74244
absent after exit. Both private probes compile with0 warnings/errors. Actual owned App no-model
startup passes separately; actual execution/model/source-tool acceptance remains unrun here.

Correctness contract_tool_review and design lifecycle_design_review finish source-only plan risk
checks. Correctness adds the managed-policy denial above; design finds no architectural blocker
and accepts the existing runtime/session owner and specialized drains. Neither ran tests or any
native/auth/model/UI action. Both require a separate review of the frozen implementation.

The HTTP root AgentId is distinct from native event/ToolInvocation.AgentId, which attributes
subagents and is absent for root events. Do not join these fields. Early native observations can
precede the Send acknowledgement and must be retained within a bound for exact later correlation.

Required implementation coverage includes denied-before-gate behavior, fixed HTTP
configuration, wrong session/actor, streaming cancellation, narrow permissions, exact early/out-of-
order correlations, retained unknown sends, one abort/close, queued source revocation, late ACKs and
permanent uncertainty blocking progression. The owner supplies failing-before/passing-after tests,
full AHP results, exact changed paths and whitespace checks. Root then integrates, runs solution/
replay checks and performs fresh native compatibility work. No UI or computer use is authorized.

Pinned primary sources: [configuration and messages](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs),
[send and wait](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Session.cs),
[HTTP and WebSocket forwarding](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/CopilotRequestHandler.cs),
[permission request](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/SessionEvents.cs),
[ApproveOnce](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/PermissionDecision.cs).
