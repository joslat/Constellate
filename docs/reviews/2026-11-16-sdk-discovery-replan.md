# C SDK discovery and state-root replan

Decision under the user's standing build authority after the [fresh measured preflight](2026-11-16-four-context-preflight.md).
This is a source-backed implementation plan, not native success or a change to the four Mind tools.
The recorder author inspected pinned public SDK source and only the directory structure of our
two retained ignored runs; no content, IDs, credentials or transcripts were printed or copied.

## Measured problem and evidence

The fixed private bridge starts, verifies its four-tool catalogue and stops. Session tool metadata
is explicitly initialized but empty. Sessions began with AvailableTools=[]. Empty mode's explicit
opt-in requirement explains a likely discovery/filter cycle; the SDK's thin RPC forwarding does
not prove the runtime's internal filtering order.

All four local attachments dispose, but exact-ID deletion does not acknowledge. Session
ConfigDirectory stores both config and state; client BaseDirectory sets COPILOT_HOME, while public
DeleteSessionAsync transmits only the session ID. In each of our retained runs, passive inspection
finds four session directories under role-specific config roots and none at the shared client base.
This supports a state-root mismatch hypothesis, pending a fresh deletion acknowledgement.
The internal path-taking deletion RPC is not a public workaround and will not be used.

## Bounded change

1. Keep the empty initial allowlist through owned binding, authentication and fixed bridge verification.
   Add one explicit **no-model discovery** stage using SDK ToolSet source classification:
   AddMcp("*") plus AddCustom("read_source") and AddCustom("write_source"). This admits no
   built-in tool. Only the fixed private bridge is configured, its four tools are restricted,
   config discovery stays disabled, inference stays denied, no Send API exists and source
   callbacks stay unprepared. This narrow staging exception replaces the earlier blanket
   wildcard prohibition; it is never the final agent/model allowlist.
2. Require the initial discovery metadata to contain exactly the six approved identities, no
   extras, duplicates, ambiguity or wrong backend. Use validated reported model-facing Name values
   as candidates for source-qualified AddMcp entries and the two exact AddCustom entries. Do not
   construct a namespace or substitute aliases. Invalid SDK canonical-name candidates fail closed.
   After narrowing, require exactly the same six identities and names before readiness. Final
   native metadata, not the documentation alone, must prove this filter-name compatibility.
3. Use the one owned client BaseDirectory for all four SDK ConfigDirectory settings, with four
   fresh distinct session IDs. Keep the role-specific bridge descriptor directories separate.
   Reuse exact acknowledged-ID deletion and ACK-based descriptor cleanup. No previous session/run
   is adopted, restored, retried or deleted through an arbitrary path. Public EmptyLauncher keeps
   its existing no-prompt behavior.

Add failing regressions for staged ordering, closed callbacks during discovery, exact initial/final
identities, rejected updates/cancellation/overflow, invalid names, common SDK state versus distinct
descriptors and truthful deletion failure. Both independent code reviews and integration tests
precede a fresh no-model probe. Native filtering and deletion remain unverified until that probe.
Recorder/outbox, actual Send/abort/drain and model-produced source remain separate increments.

Primary pinned sources: [client creation](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs#L952),
[client deletion](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs#L1939),
[private base](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs#L2575),
[ToolSet source classification](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/ToolSet.cs#L9),
[ToolSet name validation](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/ToolSet.cs#L85),
[metadata contract](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/Rpc.cs#L33253).
