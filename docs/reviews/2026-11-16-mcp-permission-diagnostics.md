# MCP permission denial diagnostics

Status: diagnostics-only increment approved for implementation; no permission decision changes.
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
