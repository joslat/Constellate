# W3: the Overseer keeps the work moving on your plan

6 December 2026. Taken under the owner's words of 6 December, night, recorded in
[build-authority.md](build-authority.md#6-december-2026-night-the-vision-walkthrough-first-the-web-version-decisions):
"the Overseer sending a drafted follow-up (the plan's next step, the owner's practices, its questions) to a session
Constellate started, once per click or under a standing permission the owner can revoke, with a cap". Built on
`lane/overseer-plan`, on top of W4 (`lane/memory-from-chat`); it reaches `main` only after the full app tests pass and an
agent that did not write it has checked it.

## What changes

1. **The plan is a file the sessions keep.** A session asked to plan writes `PLAN.md` at the root of the workspace with
   lines `- [ ] step` and `- [x] step`, and ticks a step when it says it finished it. Constellate already records every
   version of a file an owned session writes. The plan is read from the latest recorded version, each version from its
   own recorded bytes. A tick is attributed to the session that wrote the version from which it has stood without a
   break, at that version's observed time. Nothing in the ledger changes for this, and no file bytes enter it.
2. **The Plan view.** In the Inspector of a session the owner started, a "PLAN · PLAN.md" section lists each step with
   `[x]` or `[ ]`, "ticked by Session · Coding · 15:02:11" for a tick, and the other files recorded before that tick
   and since the last one. It says a tick is what a session wrote and that Constellate does not check the work. It never
   says a step is done or verified.
3. **The Overseer on a stop.** When that session ends its turn (the ledger records the turn's result) while the latest
   plan has open steps, the Overseer drafts, from a fixed template and with no model:
   "You stopped with steps 3 and 4 open. Are you done with the plan? Is the code simple, without repetition, one job
   per part (KISS, DRY, SRP)? Where are the unit and integration tests? Next: step 3: <its words>." then
   "Practices you received:" and each practice or preference the session received, word for word, or "none recorded".
   A "Review shared rules only" session gets no draft: it cannot change files.
4. **Two buttons.** "Send" sends this draft once. "Keep going until the plan is done" is a standing permission for this
   session: after each later stop, the next draft is sent, until every step is ticked, five messages were sent, or the
   owner presses "Revoke permission". The window shows how many of the five are left, and why it ended. Each stop is
   answered at most once.
5. **The store admits the drafted follow-up.** It travels on the existing follow-up route for an owned session and is
   recorded as a `SessionCommandRequested` follow-up that carries `OverseerPlan`, and shown as "Overseer · sent on your
   behalf". The Overseer asks; it grades no code, approves no rule and ticks no step.

## Wire shape

```json
{"Task":{"id":"task:…"},"Session":{"id":"session:…"},"Command":{"id":"…","action":"follow-up","text":"You stopped with …",
 "OverseerPlan":{"plan":"claude:…:sha256:…","open":[3,4],"step":"Add the unit tests",
  "received":[{"key":"testing.style","revision":"revision:…","kind":"practice","text":"…"}],
  "permission":"…","standing":true,"ordinal":2}}}
```

Validation (`SceneEventValidation.SessionCommands`): the object is closed; `plan` is an identifier; `open` holds 1 to 64
ascending positive step numbers; `step` is nonblank text within the revision limit; `received` holds at most 32 items,
each of kind `practice` or `preference`; `permission` is a canonical UUID; `ordinal` is 1 for a permission given once
and 1 to 5 for a standing one; it carries no `revision` and no `Overseer`; and `text` equals
`OverseerPlanFollowUp.Compose(open, step, received)` exactly.

The store (`RequireOverseerPlanAsync`) admits it only when `plan` is the latest recorded `PLAN.md` artifact, each
received item reaches that revision through a packet this session received, with that text and its decision's recorded
kind, and the earlier commands under the permission all belong to this session, with the same `standing`, and number
`ordinal - 1`. The task must have no recorded outcome; the session must be the owned one, not ending and not ended, with
no follow-up still waiting for its result, as for every follow-up. The SessionCommand node keeps `overseerPlan`,
`overseerPermission` and `overseerStanding`.

## What does not change

- Only the host records a command. A session that posts this very request with its own credential gets 403, in the
  host's form and in its own name (tested).
- The permission is held in the window, as the one-rule-check permission is. It is recorded in each request it
  admits, not as an event of its own. Revoking it is not recorded.
- The one-rule check, its fixed lookup and its rule-only session are unchanged.
- No approval tool or route. A tick is never treated as approval or as a check.

## Not in this change

- The store does not check the step's words against the plan file: the ledger keeps no file bytes. It checks that the
  draft names the latest recorded plan version.
- A plan anywhere but `PLAN.md` at the root, numbered lists, or nested steps.
- The draft is not offered in the Conversation view; it is shown in the Inspector beside the session.
- Whether a real Claude Code session writes or ticks a plan, or answers the questions. The tests use the controlled
  stand-in, which writes `PLAN.md` through the product's own file hooks only as a test tells it to.
