# Full B7 startup: remaining A/D integration audit

Read-only source/design audit within the current B7 package. No code, contract, store, model,
CLI, UI or reference-project execution is changed. It supplements the active filesystem slice;
that slice cannot establish full initialization or clean-clone restoration by itself.

## Current source evidence

- Contracts/Ledger.md21-25 permits live bootstrap of Workspace/Task/Harness only and explicitly
  forbids Decision/Revision/Interaction/HEAD creation. IMindStore exposes no mind-import operation.
  Ordinary revision proposal requires a real session and, for an existing head, check evidence.
  An importer cannot reuse that ingress by inventing a session or a check.
- Store.Relate/MindExport.cs84-98 exports approved/superseded revisions, decision heads/scopes,
  user-word interactions and SUPERSEDES/DERIVED_FROM. It does not export historical sessions,
  packets, checks, receipts, proposer or evidence. Missing history must remain unreported.
- The exporter already uses verified pinned Relate1.0.1 with fixed parameterized query text and
  Markdown body properties. Prefer a bounded private copy read through Relate; do not create a
  second YAML/database implementation. A clone command alone is not restoration/approval policy.
- RelateProcess.StartAsync can open an existing directory; RelateMindStore.OpenAsync validates
  schema/workspace and recovers pending exports. Existing RestartRecoversPendingExport reopens
  on the same Driver, so it does not prove actual child-process or App stop/restart.
- App/LiveWorkspaceSession.cs92-104 creates a fresh run-GUID store, workspace-GUID identity and
  run-local .mind. Merely changing its directory would conflict with durable identity. Existing
  ledger paging, composer and owned cleanup are reusable; retain HTTP/host/store through C drain.

## Smallest next integration scope

Root must record and independently review a trusted-local import/reconciliation supplement before
A implements it. It needs stable source identity/digest/idempotence and observable imported origin.
A supplied approved state/author is not new composer approval. Define the clean checked-in baseline
policy explicitly; unknown/changed material without a trustworthy comparison stays proposed or
conflicted. Preserve exact historical IDs/words/DERIVED_FROM as imported facts; never synthesize
composerWords, LedgerApproval, sessions, checks, packets or receipts. Old approved words/HEAD stay
immutable when a hand edit becomes a pending candidate. Ordinary MCP/RecordAsync authority stays
unchanged. No protected contract amendment has been made by this audit.

Then A owns the startup import/reconciliation operation and real store tests. D/Root separates
stable home .relate/store + durable workspace identity from fresh per-run coding/descriptors/source
state. New sessions/grants are fresh; never resume/adopt persisted SDK handles or auto-run actions.
Retain the stable-store owner/lease through process close. All linked worktrees share the home
working store, while each branch keeps its own .mind. Identical data may be reused; divergent
heads require explicit conflict/proposal handling rather than silently replacing a global head.

## Required evidence before full acceptance

1. Stop/restart the actual pinned Relate child and App on the same store/workspace; preserve Seq,
   canonical receipt identity, heads and exact words, with exclusive ownership and failure cleanup.
2. Export, clean Git clone without sidecars, empty working-store import, then a new registered session
   reads the imported head through the real MCP/HTTP surface (label controlled clients separately
   from actual native-harness attachment). Preserve CRLF/Unicode/IDs/history and label absent history unreported.
3. Repeated unchanged load is a no-op. Partial/cancelled import is atomic or recoverable; malformed,
   stub, cycle, multiple-head, duplicate, identity/workspace conflicts fail before domain writes.
4. Hand edit creates one durable reviewable candidate, never moves HEAD or approves; repeat/restart
   is idempotent and acceptance happens through the real exact-word composer boundary.
5. Linked-worktree lookup/source-origin conflicts, competing writer exclusion and original owned
   cleanup on startup failure. No per-worktree working database is substituted for the design.

These remain open B7 requirements. Stage the contract/A store work and D/Root integration after the
configuration slice's acceptance, within the same live phase. C7 quota availability is independent;
actual four-chat source/human story and later feature gates remain open.
