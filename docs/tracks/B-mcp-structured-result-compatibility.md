# B8 Host MCP structured-result interoperability

18 November 2026. A bounded repair inside the active B8/LIVE package.

## Observed cause

Actual3 owner73801 ends terminal1 at its first correctly keyed list_decisions call.
Claude CLI2.1.327 rejects an array in structuredContent: "expected record, received array".
There are no returned rule packets, captured source or measured checkpoint outcomes.
The negotiated protocol version is not reported. Retain this failure and both earlier attempts.

Older MCP versions specify object-valued structured content; the2026-07-28 specification permits
any JSON value. Use their common compatible optional representation rather than changing the
domain result. Sources: [2025 tools](https://modelcontextprotocol.io/specification/2025-11-25/server/tools#structured-content)
and [2026 tools](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#structured-content).

## Scope and required behavior

The Host source owner uses a fresh preserved branch in the Host worktree. Change only
MindHost.McpResult and necessary Host tests. Preserve the exact serialized TextContent JSON.
Keep object-valued StructuredContent. Omit the optional field for nonobjects; explicit JSON null
is insufficient. Current tools advertise no OutputSchema. Do not wrap arrays or alter the
dispatcher, four-tool catalogue, error semantics, authority, bridge pass-through or observer.

Root owns docs and integration. No scenario words, ABI, fault, scoring, prompts, generated code,
tool-read guards, human composer semantics or task-only Fixer changes. This is an observed
transport repair, not permission for unchanged resampling.

## Verification and acceptance

Two independent read-only source reviews precede execution. Regression tests must inspect raw
HTTP and real owned stdio JSON: empty/nonempty list arrays retain their exact JSON text and omit
structuredContent; object reads/errors retain structured objects, exact text and error flags;
catalogues still have four tools and no outputSchema. Preserve positive child exit/drains/Host
ownership. Reuse existing bounded helpers and xUnit2 conventions.

Freeze source/diff, exact case identities/counts and commands before focused execution. Establish
the regression against the old encoder where practical, preserving the first result. Then run
the full Host suite, full Hooks suite, relevant App workflow/cohort cases, whole Release build,
zero-model startup and authored replay, with source manifests and original runtime ownership.
Do not inflate the retained complete1984-test baseline with scoped counts. Final correctness
and design/evidence audits close before technical acceptance.

No actual model is authorized by this brief. After accepted technical evidence, Root may assess
one fresh source-versioned actual cohort, preserving all earlier outcomes and unchanged scenario.
Continue only with source inspection before execution and genuine human words before Fixer.
No native UI/computer use. Whole LIVE, portable release and later phases remain open.