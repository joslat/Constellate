# LN1: `list_decisions` returns no words

7 December 2026. Taken under the delegation of contract amendments (16 November, [build-authority.md](build-authority.md))
to fix finding 8 of [the live walkthrough of 7 December](reviews/2026-12-07-live-walkthrough.md). Built on
`lane/list-no-words`, from `main`; it reaches `main` only after the tests below pass and an agent that did not write it
has checked it.

## Why

In the opt-in real-Claude run of the walkthrough, session 1 was asked to read back what was kept. It called
`list_decisions` only. That tool records no delivery, yet each row carried `Summary`, the item's literal first line up to
160 characters, with `Truncated` false when that line was the whole item. The four items were each one short line, so
the list gave the model every approved word: it quoted them exactly, and the ledger recorded nothing received.
Constellate's promise is that the ledger shows who received which words. Here a session had the words and the ledger,
the Timeline and `demo/queries/05` said it had not.

## The attempt that was parked

The first fix (branch `lane/list-delivery`, commit 0841cb5, recorded there as `docs/contract-decisions-list-delivery.md`)
recorded a list row given whole as a delivery: a host `ToolReturned` with a
`list_decisions` variant, projected as a Packet the session `RECEIVED`. It was not merged, and is not reused:

- It broke the live checkpoint loop's canonical check. The fixer lists, then reads a one-line rule, so it held two
  packets for the same revision, and the loop's counts and evidence checks changed.
- The drawn path and the stored path disagreed. The screen had to choose between the list's packet and the read's
  (`DeliveryNode.Naming`), while `TraceAsync` returned a row for each.
- It added an event variant, a store overload and a projection to keep a side channel of words that need not exist.

## What changes

1. **A list row carries no words.** `list_decisions` returns, for each item the task's sessions are given,
   `{Key, Kind, Scope, State, Basis, Revision}`: the key, the kind (rule, preference, practice), the scope (workspace,
   task, personal), the head's state and basis, and `Revision`, the head revision's id. No `Summary`, no `Truncated`, no
   text, no excerpt. The id lets a session tell whether the head changed since it read it; it is an identifier, never
   words.
2. **Words come only from `read_decision`.** Of the agent tools, it is the one that returns an item's words to a session,
   and it records the Packet and the delivery (`tool returned`) before it returns. The helper's `recall` (recorded as a
   `hook returned` delivery) and the sessionless `profile` adapter (not recorded) are other routes, both unchanged here;
   the unrecorded `profile` route is worth a later look under the same promise. A session that only lists has received
   nothing, and the screen draws nothing for it.
3. **The tool says so.** Its description now reads that it returns no words and that a session calls `read_decision`
   for each item whose words it needs. The launch policy of an owned Claude Code session adds: "The list names each item
   without its words: to know, follow or quote an item's words, read it with read_decision."
4. **The internal read is unchanged.** `IMindStore.ListDecisionsAsync` still returns `DecisionSummary(Key, Head,
   Summary, Truncated)` for the host's own uses (profile, Memory, recall, the hand-over's required keys, the worktree
   Stop), which never reach a session as a list row. The count of store operations and every stored shape are unchanged.

`Basis` is kept although the review named key, kind, scope and state: it is a label (user-stated, agent-inferred,
observed), not words, and it tells a session whether the head is the person's own rule or an assumption before it
reads it.

## What does not change

- The live checkpoint loop: the importer lists, proposes its assumption and reads; the fixer lists, then reads. Each
  gets the words from its read, and that read is the recorded delivery. The loop's canonical counts and its drawn and
  stored paths are as they were. `ClaudeCodingProtocol` reads only `Key` from a list.
- `read_decision`, `read_evidence`, `propose_revision`, the helper's `profile` and `recall`, and the hand-over tools.
- Only the host writes the ledger, with parameterized Cypher. No model is in the write path, and no tool approves.
- Recordings made before LN1 (`demo/recordings/...`) are history and are not rewritten. None shipped under `demo/`
  contains a list result, and no replay reads a list result's fields beyond `Key`.

## Files

`src/Constellate.Mind.Host/MindDispatcher.cs` (`PublicDecision`), `src/Constellate.Mind.Host/AgentTools.cs` (the
description), `src/Constellate.Recorder.Hooks/ClaudeBriefRun.cs` (the launch policy), `src/Constellate.Contracts/Tools.md`
and `Ledger.md`, `docs/design/build-plan.md` (the tools table).

## Tests

- `Constellate.Mind.Host.Tests`: `ListDecisionsNoWordsTests` (the row's properties exactly, no word of a multi-line
  item over HTTP and MCP, nothing delivered by a list, the words and one delivery from the read); `StdioBridgeTests`,
  `HostFlowTests` and the real-ledger flows with the new row.
- `Constellate.App.Tests`: `WalkthroughEndToEndTests` (asked to read back, session 1 lists first: it is listed the four
  keys with their kinds and scopes and no words, it has received nothing and the Timeline and Inspector draw no delivery;
  then it reads, and each read is drawn), with the checkpoint loop's classes (`ClaudeWorkflowTests`,
  `FixedSourceRecoveryTests`, `FixedSourceGenerationTests`, `LiveWorkflowTests`).

## Not in this change

The real-Claude variant of the walkthrough (`TheWalkWithTheRealClaudeCode`) spends model use; it is run later by the
coordinator, to see that the model now calls `read_decision` when asked to read back.
