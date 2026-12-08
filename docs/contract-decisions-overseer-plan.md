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
   own recorded bytes. A tick is placed in the recorded version from which it has stood without a break: the screen
   names the session that wrote that version and its observed time, not who typed the tick, which is not reported (a
   recorded version can carry an edit the session did not make). Nothing in the ledger changes for this, and no file
   bytes enter it.
2. **The Plan view.** In the Inspector of a session the owner started, a "PLAN · PLAN.md" section lists each step with
   `[x]` or `[ ]`, "ticked in the version written by Session · Coding at 15:02:11" for a tick, or "already ticked when
   first recorded" when the first recorded version of the plan already had it, and the other files recorded before that
   tick and since the last one, counted from the plan's first recorded version. It says a tick is what a session wrote
   and that Constellate does not check the work. It never says a step is done or verified. When the latest version was
   written by a session Constellate did not start in this workspace, it says so.
3. **The Overseer on a stop.** When that session ends its turn (the ledger records the turn's result) while the latest
   plan has open steps, the Overseer drafts, from a fixed template and with no model:
   "You stopped with steps 3 and 4 open. Are you done with the plan? Is the code simple, without repetition, one job
   per part (KISS, DRY, SRP)? Where are the unit and integration tests? Next: step 3: <its words>." then
   "Practices you received:" and each practice or preference the session received, word for word when it is still the current approved words, or "none current".
   Only the current, approved revision of each is quoted: one the owner has since replaced, or retracted for future
   delivery, is not. A "Review shared rules only" session gets no draft: it cannot change files. A plan with more than
   64 open steps, an open step numbered past 1024, or words that do not fit in one follow-up gets no draft, and the
   Inspector says which.
4. **Two buttons.** "Send" sends this draft once. "Keep going until every step is ticked" is a standing permission for
   this session: after each later stop, the next draft is sent, until every step is ticked, five messages were sent, a
   turn failed or was interrupted, or the owner presses "Revoke permission". The window shows how many of the five are
   left, and why it ended. (Amended 8 December: there is no limit on messages, and "five" no longer ends a run; the
   Overseer stops and asks the owner, with Continue or Take over, when three follow-ups in a row bring no new tick and
   after every ten. See the amendment in [contract-decisions-overseer-standing.md](contract-decisions-overseer-standing.md#amended-8-december-no-limit-on-messages-an-alert-instead).)
   Each stop is answered at most once. After a failed or interrupted turn (Claude reported a
   failed turn, which covers its budget and turn caps, or the owner asked to interrupt it) the Overseer does not
   continue on its own: the Inspector says the turn failed and what was recorded about why, and offers only Send. When
   the latest plan was written by a session Constellate did not start, only Send is offered.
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

Validation (`SceneEventValidation.SessionCommands`): the object is closed; `plan` is an identifier; `open` holds 1 to
64 ascending positive step numbers, each at most 1024 (`OverseerPlanFollowUp.MaxStep`); `step` is nonblank text within
the revision limit; `received` holds at most 32 items, each of kind `practice` or `preference`; `permission` is a
canonical UUID; `ordinal` is 1 for a permission given once and 1 to 5 for a standing one; it carries no `revision` and
no `Overseer`; and `text` equals `OverseerPlanFollowUp.Compose(open, step, received)` exactly.

The store (`RequireOverseerPlanAsync`) admits it only when `plan` is the latest recorded `PLAN.md` artifact, each
received item is its decision's current HEAD, approved and not retracted for future delivery, and reached this session
in a packet it received, with that text and its decision's recorded kind; the session's recorded initialization did not
report rule-only tools; and the earlier commands under the permission all belong to this session, with the same
`standing`, and number `ordinal - 1`. The task must have no recorded outcome; the session must be the owned one, not
ending and not ended, with no follow-up still waiting for its result, as for every follow-up. The SessionCommand node
keeps `overseerPlan`, `overseerPermission` and `overseerStanding`.

### A step that starts with its own number (6 December, after the live rehearsal)

Sessions often write numbered steps: `- [ ] 3. Queries module`. The Inspector showed `[ ] 3. 3. Queries module` and the
draft said `Next: step 3: 3. Queries module.` Now, when a step's words start with its own number (its place in the plan)
as `3. `, `3) ` or `Step 3: `, the plan shows `[ ] 3. Queries module` and the draft quotes `Next: step 3: Queries module.`
The app drops that repeat before it drafts, so `step` carries the words without it; the step's number stays in `open`.
Words that start with any other number, or a number with no words after it, are shown and quoted as written. The
template (`OverseerPlanFollowUp.Compose`), the validation and the store are unchanged, so the two sides stay in step and
follow-ups recorded before this change still validate and read as they were sent. Tested in
`WorkPlanTests.TheDraftQuotesAStepThatStartsWithItsOwnNumberWithoutRepeatingIt` and through the real store in
`OverseerPlanTests`, whose plan now numbers three of its four steps.

## What does not change

- Only the host records a command. A session that posts this very request with its own credential gets 403, in the
  host's form and in its own name (tested). Each admission rule above is tested against the real store in
  `RealLedgerFlowTests.TheLedgerAdmitsAnOverseerPlanFollowUpOnlyWithinWhatTheSessionReceivedAndItsPermission`.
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
