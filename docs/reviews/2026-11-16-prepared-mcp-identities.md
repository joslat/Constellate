# Exact prepared MCP permission identities

Status: both final independent reviews close; a3bacdc is integrated in df7f4eb. Combined939 tests
and authored replay pass. A new owned task attempt is next; no other permission guard changes.

The [third actual run](2026-11-16-source-generation-probe.md) proves ToolMismatch with
RawToolMatches=0 and PreparedModelNameMatches=1, while active MCP/session/server/program/call
checks pass and raw managed marker is null. Unlike the earlier native ToolCalled names, this is
an actual comparison of the distinct permission callback's ToolName.

Accept the existing raw four-name allowlist or exactly one of that original slot's four validated
prepared MCP model-facing names, using ordinal equality. The existing proof requires six distinct,
bounded valid names, exactly one per fixed backend identity; both metadata snapshots agree and
only the four MCP names are privately copied. Construct no prefix/alias, include neither custom
source name, and authorize no unknown, ambiguous, stale or unvalidated identity. The approved
business capability set remains four Mind tools on the fixed server.

Preserve every active original-session, managed-human-required, program, call-id, completion,
capacity, ancestry, actor, transport and lifetime guard. Preserve the actual wire (ServerName,
ToolName) per call ID: changing raw to prepared spelling under the same id remains a conflict,
even when both independently belong to the permitted set. Do not silently normalize that history.
Use one shared union predicate for decisions and denial diagnostics; a permitted prepared-name
request reports None with actual raw0/prepared1 comparisons.

Owner tests every prepared name, raw compatibility, custom/unknown/stale denial, unchanged guards,
wire immutability/completion/capacity and diagnostic privacy before full AHP/freeze. Initial focused
selection runs13 failed/22 passed, reproducing the former prepared-name rejection and incorrect
reason on changed identity; production is then corrected. No native/model/UI action or old-run reuse
is allowed by the worker. Existing458 AHP cases remain required. This changes no protected ledger
contract, public RPC, provider selection, credential path or human approval semantics.

The owner freezes exactly four C paths oncdffe79: CodingHttpInference.cs, ProductionCoding.md,
CodingExecutionTests.cs and CodingHttpInferenceTests.cs. The production change is12 lines, sharing
one ordinal raw1-or-prepared1 predicate with diagnostics. Final143 focused and485 full AHP tests
pass,0 failures/skips, exit0 (14/37seconds),458 baseline plus27 new. Original32673 finishes with
no live test handle, scope/index/untracked/whitespace guards pass. Both independent code reviews
now inspect the frozen candidate. No native action or failed-run mutation occurred.

Both correctness contract_tool_review and design lifecycle_design_review close with no material
findings. Correctness independently passes143 focused cases,0 failures/skips, exit0,14seconds,
polling original79278 to terminal. Design performs source/whitespace inspection only. Metadata
origin/copy/unique-four proof and wire-call immutability remain intact; no callback/owner/managed
or source-role capability change is introduced. Neither reviewer runs native SDK/auth/model/UI.

Author commits exact four files asa3bacdc0f0ef1c1104717381db8a30069cdc73f0 with a clean worktree.
Coordinator mergesdf7f4eb, combined with the reviewed public entry paths. Original77325 solution
test finishes939 passed/0 failed/0 skipped across11 suites (485 AHP/92 App). Authored replay
passes21 events, chat1 stale, one passing provenance row, UI uninitialized and child absent.
Generation probe rebuilds with0 warnings/errors,1.99seconds. Fresh native compatibility remains
unverified until the next entirely new owned run; old failed runs are untouched.
