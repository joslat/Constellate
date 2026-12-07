# W5: the memory ladder, personal and task memory delivered, the Overseer using them

7 December 2026. Taken under the owner's words of 6 December, night, recorded in
[build-authority.md](build-authority.md#6-december-2026-night-the-vision-walkthrough-first-the-web-version-decisions):
"a delivery that comes from my personal mind, how I like to work - yes!", and the owner's later request that Constellate
hold the design's ladder of four rungs (session, task, workspace, you) and that the Overseer react on them. Contract
amendments are delegated since 16 November. Built on `lane/memory-ladder`; it reaches `main` only after the full app tests
pass and an agent that did not write it has checked it.

The design: [proposal.md, "Workspace mind and personal mind"](design/proposal.md#workspace-mind-and-personal-mind) and
[application.md, "The ladder"](design/application.md#the-ladder). One mechanism, two labels: every item keeps its kind
(rule, preference, practice; W4) and gains a scope.

## What changes

1. **A scope on every item.** `workspace` (every item until now, and the default), `task` (kept for one task) or
   `personal` (a read-only copy of one of the owner's personal items). Session memory stays what it was: the kept chat,
   and what a session received and made. There is no session-only item.
2. **The personal overlay.** When the owner opens a live workspace, and when the owner keeps or removes a personal item,
   the app asks the host to bring the workspace's overlay up to date. For each key the home store holds, the latest kept
   item is copied into the working store: a `PersonalItemOverlaid` event (`action: "copy"`) recorded by the host's
   `PersonalOverlayService`, which no route and no tool reaches. The copy carries the home store's revision id (the id of
   the item's latest promotion, `instance:…`) and its words exactly, basis user-stated, state approved, and the item's
   kind. A key the home store no longer holds is withdrawn (`action: "withdraw"`). A newer copy of the same key replaces
   the earlier one, which is kept behind it with SUPERSEDES. The same pass reports to the home store how many of this
   workspace's sessions were given each personal item (`GIVEN_IN`, with the count and when it was recorded), so the
   Personal scope can say which workspaces' sessions received it.
3. **Personal items never enter `.mind/`.** A copy is a `Revision` with `scope: 'personal'`, held by a `PersonalItem` node
   for its key, not by a Decision. The shared-mind export writes only revisions without a scope. The approval of a task
   item is recorded with export not applicable.
4. **Delivery: one statement decides.** `LedgerStatements.Deliverable` returns, for the workspace and a task, the
   workspace's items, the items kept for that task and the personal copies, each with its kind and scope. Local beats
   general: a personal copy whose key a workspace item or one of the task's own items uses is returned with `overriddenBy`
   set, and is not delivered. A revision retracted for future delivery is not returned. The store runs it for
   `read_decision` (with the session's task), `list_decisions` for a task, the context a hand-over requires, the check of
   a delivery's projection, and the check of an Overseer plan follow-up. `list_decisions` with no task still lists the
   workspace's own items only, as before.
5. **Task items.** `propose_revision` accepts `scope: "task"`. The store keeps the new key for the proposing session's
   own task (the task it `WORKS_ON`): `Decision {scope:'task', task}` held by the Task (`HAS_DECISION`), not by the
   Workspace. It is created with its kind (a rule when none is named) and waits for the composer like every item created
   with a kind. The composer approves it like any item; the screen says "Approve practice for this task". Only that
   task's sessions are given it and may propose on its key; a session with no task keeps nothing for a task (Forbidden);
   a workspace key cannot be taken for a task and a task's key cannot be used by another task (Conflict).
6. **The Overseer.** Its plan follow-up quotes what the session received from every rung, with the scope in the quote:
   "Practice: …" for a workspace item, as before; "Personal preference: …"; "For this task, practice: …". The store
   admits a quoted item only when the delivery statement still gives it to this session from that rung, with that
   revision, kind and words, approved, and the session received it. The stale-holder notice covers every kind and scope:
   "An approved practice replaced a delivered revision", and "Newer words of your personal practice replaced a delivered
   revision" for a personal copy the owner has since replaced. A rule reads as it always has.

7. **What a form session is told.** One sentence joins W4's two in its system text: "When the person says it is for this
   task only, also give scope task." The `propose_revision` tool's description says the same.
8. **The app.** Memory's Workspace list names each item's scope ("Workspace · shared through .mind/", "Task · kept for
   “…” only") and lists the personal copies, each with how many of this workspace's sessions were given it or "Overridden
   by the workspace's <key> · not given here" (the design's notched ring, said in words). The Task scope lists the task's
   own items. The Personal scope says, for each personal item, which of this workspace's sessions were given it and what
   other workspaces recorded. The Inspector of a delivery names each item with "from your personal memory" or "for this
   task"; a personal copy opens read-only, with its state here and whom it was given to.

## Wire shapes

A task proposal (`InputNeeded`): `{"Decision":{"key":"import.rows","kind":"practice","scope":"task","task":"task-1"}, …}`.
Only a proposal may name `scope: "task"`, and it then names its task; nothing else names a task. An approval carries no
task scope.

A personal copy (`PersonalItemOverlaid`, sessionless, harness none, observed, source `host:personal-overlay:…`, owner
`constellate-personal-mind`, capability `PersonalOverlay`):

```json
{"personalOverlayProtocol":"personal-overlay-v1","action":"copy",
 "Personal":{"key":"testing.style","kind":"practice","item":"personal:…"},
 "Revision":{"id":"instance:…","text":"…","basis":"user-stated","state":"approved","at":"…"}}
```

A withdrawal: `{"personalOverlayProtocol":"personal-overlay-v1","action":"withdraw","Personal":{"key":"testing.style"}}`.
The copied revision's `at` is when the owner kept it and is not after the event.

`propose_revision` input gains an optional `scope`, `workspace` or `task`. Results: `Revision` gains an optional `Scope`,
left out when null; `read_decision` and `list_decisions` (for a task) report it on every item they give. `list_decisions`
rows carry `Scope`. An Overseer `received` item gains an optional `scope`, `task` or `personal`; a workspace item names
none, so every follow-up recorded before this change still validates and reads as it was sent.

## Store port and schema

`IMindStore.ProposeRevisionAsync` gains an overload with `string? scope`, a default interface method that runs the W4
operation for a null or workspace scope and refuses a task scope; `RelateMindStore` implements it. Schema v2 gains one
constraint, `PersonalItem.key` unique, and the relationship `Workspace HAS_PERSONAL PersonalItem`, `PersonalItem HEAD
Revision`, `Task HAS_DECISION Decision`. Nothing migrates and no store is rewritten.

## What does not change

- Only the host writes the ledger, with parameterized Cypher; the overlay's words travel as parameters.
- No model is in the write path and no agent approves: personal items come only from the owner's "Keep as a personal
  rule…", a task item is kept only by the composer.
- The Overseer's one-rule check (`OverseerRuleRead`) stays a workspace-rule check.

## Not in this change

- **Widening a task item to the workspace** (an explicit approval of the same words as a new workspace revision pointing at
  the task item). Keys are unique in a store, so the widening needs its own composer route that moves a key between
  rungs; it is left for a later change. Today the owner can approve the same words as a new workspace item under another key.
- A promotion proposed by the Overseer when the same lesson is kept in three workspaces.
- Pinning, retracting or keeping as personal an item kept for one task: those acts stay with workspace items, and the app
  says so ("An item kept for one task stays with that task; it is not kept as personal.").
- Personal copies in Memory's graph layout: the list shows them; the graph draws the workspace's own items as before.
- The home store's own count of sessions given an item is recorded when a workspace brings its overlay up to date (on
  opening it live, keeping or removing an item), not live: the Personal scope says "as recorded there" with the time.
- `list_decisions` with no task and the hooks' `recall` and `profile` read the workspace's own items only, as before,
  so sessions fed only by hooks (Copilot, Codex) are not yet given personal or task items. A session asking with its
  task is given the whole ladder; so is the hand-over preview, which asks with the task (as HandoffService does).
- The Overseer offers no read of a replaced task item: the store's grant is for workspace decisions. The stale notice
  and the plan follow-up still name it.
- Two workspaces may keep the same key as two personal items; if the newer is removed, the copy returns to the older
  words and the screen's account of which words replaced which can be wrong. Rare; not handled.
- Whether a real Claude Code session proposes with scope task when the person says "for this task". The tests use the
  controlled stand-in.

## Amendment, 7 December 2026: a rule kept for the task is quoted

Found in the live walkthrough of 7 December (workspace walk-1, real Claude Code): "For this task: one HTML page and plain
JavaScript modules, with no build step." was approved as a rule for the task. The Overseer's plan follow-up would have left
it out, because it quoted practices and preferences only (in walk-1 it never reached the sessions the Overseer followed,
because each started a new task: the review's finding 6, fixed separately). Now it quotes every item kept for
the session's own task, whatever its kind: "For this task, rule: …". Workspace rules and personal rules are still not
quoted. When a quoted item is a rule, the list is headed "Practices and rules you received:"; otherwise the words are
exactly as before, so every follow-up recorded earlier still validates and reads as it was sent.

- `OverseerPlanFollowUp.Quote` names a rule as a rule (it used to fall through to "practice"); `Compose` picks the heading.
- `SceneEventValidation` admits `kind: "rule"` in a `received` item only with `scope: "task"`; practices and preferences
  from every rung as before. The event's words are still checked against `Compose`.
- The store's admission (`RequireOverseerPlanAsync`) is unchanged: it already required the quoted revision to be what the
  delivery statement gives this session now, from that rung, with that kind and those words, and received by the session.
- The app's draft (`WorkPlan.Draft`) takes every approved item of the session's own task that is current.
