# C11: parallel sessions in worktrees

The sub-agent phase passed on 18 November at `aa41780`, with acceptance recorded in
`e27271a`. This is the next delivery phase under [execution rule 2](../execution-rules.md).
Other-harness attachment, budgets, memory and presence remain later phases.

**Accepted18 November2026:** C17/A10/D13/B11/C18/C19 and actual C11 pass their scoped checks
and both final reviews. Two native roots receive R1 and R2, stale2→1→0; matching App120 checks
and four labelled headless renders pass. See the
[phase acceptance](../reviews/2026-11-18-worktree-native-qualification.md). The following scope
and acceptance criteria remain the record of what was built. Native GUI/portable/release proof
remain outside this acceptance; the next sole phase is the second harness.

## Outcome and boundaries

Two independently observed root sessions in two linked Git checkouts share the home checkout's
working Relate store. The Workspace view groups them into bands labelled with the observed
folder and branch. A session holding a replaced revision is visibly stale. At its next supported
Claude root stop, a bounded notification requests `read_decision` for each changed key. The real
tool read supplies the replacement's exact words and records its packet. A notification changes
no delivery; a delivery does not prove that a model used or understood the rule.

This phase has two increments. They share one exit gate; accepting the first does not finish C11.

1. **Observed checkout identity and bands.** Add narrowly authorized, recorded checkout/session
   association, fixed parameterized persistence, replay projection and App bands. Reuse the
   existing validated Git/common-directory discovery and shared-home store boundary.
2. **Replacement at the next stop.** Add the minimum Claude root-stop adapter and trusted host
   notification path. Reuse existing `read_decision`, packet and stale-holder semantics. Exercise two
   sessions against the same real store and demonstrate the transition from old to new delivery.

Do not add collision detection, merge/conflict inference, Git operations selected by models,
workflow inference, automatic approvals, arbitrary shell execution, another harness or another
database. A branch name is an observed label, not authority. Unknown checkouts stay unreported;
old recordings retain their original single-trail layout. A child's placement under its root's
band is grouping, not a separately observed child working directory.
One Host/store owner and writer lease serves both checkouts. Observation does not reconcile either
branch's `.mind`, retarget the home store or publisher, or modify either branch's files.

## First increment: proposed contract decision WT1

The independent correctness and design [contract reviews](../reviews/2026-11-18-worktree-contracts.md)
are closed. Downstream code must implement and verify these boundaries before phase acceptance.

- Add a dedicated `WorktreeObserved` event, explicitly selected by `worktreeProtocol: "worktree-v1"`.
  It has a registered root Session and a `Worktree` object containing opaque `id`, `repository`,
  folder label and branch label. No absolute local paths enter the recording.
  This separate observation supports attachment after an existing immutable `SessionStarted`
  without rewriting historical events or changing every lifecycle producer.
- Add an in-process worktree binding/capability. Neither a public source capability nor a model
  payload can select this authority. Structural recognition alone is insufficient, including
  under an unbound `All` context. Check current authorization before a projected duplicate receipt.
- Derive repository identity from the validated common Git directory and physical checkout
  identity from its Git directory. Identities are local opaque hashes; branch is a session-time
  snapshot and does not change physical checkout identity. Keep these distinct from the
  branch-sensitive `.mind` source identity used for restoration.
- Bind one immutable checkout observation per root Session. Worktree identity belongs to one
  repository; persist folder/branch observations on the session association so a later session
  on another branch does not rewrite history. Reject conflicting binding or cross-repository use.
- Reuse `IMindStore.RecordAsync` and `ReadEventsAsync`; no arbitrary query or extra store port.
  A unique Worktree identity constraint protects concurrent creation. The host is the only writer.
- Applied recorded replay may reconstruct this presentation binding. Raw-only history never
  upgrades itself. Replay restores presentation, not operational observer authority.

The second increment uses the existing delivery grammar: Stop asks for a real tool read, never
pre-credits a hook delivery. Its native input/response and retry limits will be recorded after
inspection. Staleness remains until the tool read commits. No generic queue, composer Tell route
or child-stop steering is added. No native support or completion follows from this brief.

## Acceptance

- Real ordinary/linked Git discovery resolves one home and distinct checkouts. Missing/repointed
  metadata, another repository and unsafe paths are refused without writes outside the workspace.
- Real Relate tests establish identity, immutable session snapshots, duplicate/restart behavior,
  ownership, raw-only isolation and replay. Existing ten store operations and core story remain valid.
- Headless App tests and inspected renders show two labelled bands, correct session/file/check
  placement, accessible selection, stale deliveries and truthful unknowns. Preserve sub-agent trays,
  original132 exact words, both stale holders and the passing-check provenance path.
- Stop/read tests establish exact replacement text, scoped recipients, no approval, no invented usage,
  safe recursive stops, failed/lost replies, retries and root closure. Ended sessions retain history.
- A bounded actual Claude qualification proves the supported native Stop path. Controlled data
  stays labelled controlled; native callbacks and process/pipe closure need direct evidence.
- Both independent reviews close required findings; affected integration/replay checks pass on
  the integrated source. No native GUI launch or current macOS/Linux claim is part of this phase.

## C11 native package, after B11 acceptance

C17/A10/D13/B11 are accepted; [B11 evidence](../reviews/2026-11-18-worktree-host.md) is on
product source6f255f1. [C18](../reviews/2026-11-18-worktree-native-adapter.md) is accepted on
source91a7693 after current fullHooks251 and both reviews. C19's bounded private controller and
C11's actual provider run also passed their checks and both final phase reviews; see the
acceptance above. The following records their launch requirements. Preserve
the older hook-disabled checkpoint launcher/protocol.
Normalize actual callbacks to WT2; match native root and configured working directory, retain
no assistant words/transcript paths, send once, and print only validated hook response JSON.
Use exec-form command/args and existing owner-only file/security patterns. No shell interpolation,
agent approval, queued delivery or public enrollment route is added.

Then qualify two actual normal-model Claude roots in a fresh owned Git fixture with two linked
checkouts and one Host/store/lease. The first may genuinely propose the controlled initial rule;
both must read it through MCP. A test-controlled composer change while both native Stop callbacks
are held creates the replacement. Release the callbacks and require native-correlated real MCP
replacement packets for both roots, stale transitions and two App bands. Mark the rule change as
controlled test data; it is no new human approval or replacement for the original actual132 story.
No artifacts/checks/task success are inferred from this read qualification.

Use bounded Sonnet/low runs, at most two roots/six turns each and120s native execution deadline
per root, with original process/pipe ownership and positive cleanup. Cleanup joins are not a hard
total deadline. A consumed/failed attempt remains immutable; do not silently resend. The new
controller/launch surface needs independent source review and zero-model checks before its one
explicit actual-run grant. The coordinator issues that grant autonomously under the user's
existing normal-model test authority; it needs no new user prompt. No provider run is authorized
by this brief's status alone.

## Owners

Root owns contracts, shared wiring, integration, evidence and tracker. Track A owns persistence;
B owns authenticated observer/delivery boundaries; C owns native hooks; D owns bands and selection.
Use the existing track worktrees. Reuse accepted evidence for unchanged components and batch
reviews around meaningful behavior, as [execution rule 5](../execution-rules.md) requires.
