# MCP permission denial diagnostics

Status: both final code reviews close,cdffe79 is integrated in6d22b7f and combined888 tests pass.
No permission decision changes. A new actual task attempt is next to observe the failing guard.
The [second actual run](2026-11-16-source-generation-probe.md) clears HTTP/correlation, then
denies one MCP permission before source generation. Its native tool names do not prove permission
callback fields. Preserve that failed run; no retry/adoption or guessed-name permission is allowed.

Pinned SDK ToolName is described as an internal MCP name without establishing equality to prepared
metadata Name versus McpToolName. Direct/broadcast dispatch forwards the permission request and
separate invocation facts; no documented prefix normalization was found. Raw
ManagedApprovalRequired=true still requires human response and cannot be auto-approved from
ReadOnly, recommendations or derived prompts.

Implement fixed request/allow counts, a closed denial-reason enum and scalar checks for request
kind, admission/session/program ownership, nullable raw managed marker, exact server match and
call-id validity. Retain no permission object, arguments, titles, prompts, names, IDs or error text
in diagnostics. Retain only the four actually validated prepared MCP model-facing names privately,
derived from verified metadata, and compare exact matches against those and the existing raw
allowlist. Model-name matches supply evidence only; they cannot authorize a call. No constructed
prefix, alias or widened capability is introduced.

Keep the original lock/cancellation/owner/immutable-call rules. Publish diagnostics under the
existing lock without invoking callbacks there and preserve them after close. Unscoped inactive
denials cannot be attributed to a previous role. Test every material guard, unchanged decisions,
managed-marker priority, raw/model-only comparisons, identity/capacity/inactive behavior and
malicious-value serialization; preserve all449 baseline AHP cases. Freeze exact C paths, run
full affected checks and obtain both independent code reviews before a new ordinary task attempt.
Any later identity-policy amendment needs actual evidence and a separate reviewed change.

Primary pinned sources: [permission request](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/SessionEvents.cs#L13571),
[dispatch](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Session.cs#L1181),
[invocation and provenance](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs#L1067).

Implementation progress: owner reports17 required cases reproduced failing, then passing in
1second. Approval predicate text is preserved. Metadata-only model names and custom source names
still deny through controlled Execute and remain diagnostic only after disposal. Four actual
prepared MCP model names are privately copied; request/allow/reason/scalar checks and unscoped
denial counts are fixed. Privacy/copy checks, full AHP and exact-path freeze remain pending.
No native SDK/auth/model/UI action or new attempt has run for this candidate.

Final candidate freezes seven C-owned paths on1c8805f, uncommitted: CodingExecution.cs,
CodingExecutionModels.cs, CodingHttpInference.cs, CopilotCodingRun.cs, ProductionCoding.md,
CodingExecutionTests.cs and CodingHttpInferenceTests.cs. Focused91 pass,0 failures/skips, exit0,
6seconds; full AHP458 pass,0 failures/skips, exit0,36seconds (449 baseline plus9 new). Original
88825 handle finishes; no test process remains. Scope/index/whitespace guards pass. Both
independent code reviews now run; this is not native denial-cause evidence or a policy amendment.

Both correctness contract_tool_review and design lifecycle_design_review close with no material
findings. Correctness independently passes91 focused cases,0 failures/skips, exit0,6seconds, with
complete terminal metadata retained. Design performs source/whitespace inspection only. Counts
describe permission evaluations, including repeated pending requests; the closed reason follows
the unchanged guard order. Four MCP names are copied after both exact-six snapshots agree and
again into the attempt, without retaining mutable associations or custom source identities.
No callbacks run under the lease lock. Neither reviewer runs SDK/auth/model/UI actions.

Author commitscdffe7912948034c3cf1e59f4f89f0377343df93, exact seven paths, clean worktree. Root
merges6d22b7f; solution command exits0 with888 passed/0 failed/0 skipped across11 suites, including
458 AHP and68 App. Original74238 handle is polled to completion. Authored replay remains correct:
21 events, chat1 stale, one passing provenance row, UI uninitialized and its owned process absent.
Generation probe rebuilds with0 warnings/errors,2.85seconds. Actual diagnosis remains pending;
Windows CI's separate recurring native Relate crash is investigated by A, without retry masking.

The subsequent fresh actual diagnostic run exits1 in12.97seconds and reports ToolMismatch:
active MCP, exact session/server, allowed program scope, nullable managed marker=null, valid call
id, RawToolMatches=0 and PreparedModelNameMatches=1. HTTP/message/response/idle facts confirm;
no source/control/model-code execution or UI follows. All102 accepted receipts and owned cleanup
confirm,0 remaining processes/descriptors. This closes the denial-diagnosis question; authority
is still unchanged in this increment. A separately reviewed exact-prepared-name amendment is next.
