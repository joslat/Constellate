# C bounded execution increment

Status: source-backed plan accepted by the coordinator and both early reviewers; implementation
and frozen-code reviews are pending. No model execution or native compatibility is established
by this document.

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
