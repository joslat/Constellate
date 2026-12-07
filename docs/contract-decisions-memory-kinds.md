# W4: memory said in the chat, kept on the person's approval

6 December 2026. Taken under the owner's words of 6 December, night, recorded in
[build-authority.md](build-authority.md#6-december-2026-night-the-vision-walkthrough-first-the-web-version-decisions):
"a rule, preference or practice proposed from the chat for the project or for the person, kept only on the owner's
approval". This record covers the project part. The person's own mind (W5) is not part of it. Built on
`lane/memory-from-chat`; it reaches `main` only after the full app tests pass and an agent that did not write it has
checked it.

## What changes

1. **A session started from "Start session…" may propose.** A session the owner starts from the app's form, and that is
   not "Review shared rules only", is offered `propose_revision` and `read_evidence` besides `list_decisions` and
   `read_decision`. The launcher allows the two tools, and the host's owned-task registration carries `CanPropose`. A
   rule-review session is launched exactly as before and still only reads. A task role bound to one decision still only
   reads. Nothing that approves is added: there is no approval tool and no approval route, and words a session records
   through its own credential are not the composer's.
2. **The session is told, in its system text, two sentences:** "When the person states a rule, a preference or a way of
   working, propose it with propose_revision under a new key, with its kind (rule, preference or practice), the person's
   own words as the text and no evidence. It is kept only when the person approves it in Constellate."
3. **A kind on each item:** `rule`, `preference` or `practice`. `propose_revision` takes an optional `kind`. The kind
   is stored on the Decision only by the proposal that creates its key (`Decision.kind`). For an existing key a named
   kind is not recorded and the key keeps its own. Every Decision without a stored kind is a rule: every item written
   before this change, the committed demo stores and the authored story. No migration runs and no store is rewritten.
4. **A proposal with a kind waits.** Until now the first proposal for an empty key installed itself as the head, as an
   agent-inferred assumption. That stays so for a proposal without a kind; the fixed loop's chat 1 depends on it. A
   proposal that names a kind for a new key creates the Decision with that kind and **no head**: it waits for the
   composer. Any later proposal for a key that still has no head waits too. What a form session proposes always waits:
   the host names `rule` for it when the session named no kind. A waiting proposal keeps no expected head.
5. **Approval of a waiting proposal installs the first head.** The composer's approval is unchanged in every other way:
   the trusted composer words become the text, word for word, basis user-stated, state approved. With no earlier head
   there is no SUPERSEDES. A second waiting proposal for the same key, made before the first was approved, conflicts
   ("head changed after proposal"), as any proposal does whose expected head moved.
6. **The kind is read and shown.** `read_decision`, `list_decisions`, `propose_revision` and the composer's approval
   result report `Kind`; `list_decisions` rows carry `Kind`. The app reads the kind from the recorded proposal and shows
   it where an item is named: the Memory list (a kind line on every item), the Inspector heading and basis line
   ("Practice · approved by you · proposed by Coding"), the composer's title, its button and its line, the attention
   banner and the delivery's link. A rule reads as it always has.

## Wire shapes

`propose_revision` input: `{"key":"testing.style","text":"…","evidence":[],"kind":"practice"}`. `kind` is optional
and one of the three names; anything else is `invalid_input`.

The recorded proposal that creates a key with a kind:

```json
{"Decision":{"key":"testing.style","kind":"practice"},"Revision":{"id":"revision:…","text":"…","basis":"agent-inferred","state":"proposed","at":"…"},"PROPOSED_BY":"session:…","SUPPORTED_BY":[]}
```

Only an InputNeeded proposal may carry `Decision.kind`. A bootstrap or approval Decision with a kind is invalid. A
recorded kind for a key that already exists is a conflict and never projects.

Results: `Revision` gains an optional `Kind`, omitted when null, so a result that does not report it keeps the
original wire shape. The stored approval snapshot is unchanged and has no kind; the approval result adds it on return.

## Store port

`IMindStore.ProposeRevisionAsync` gains an overload with `string? kind`, a default interface method that runs the
original operation when the kind is null and refuses a kind otherwise. The ten operations stay ten; the frozen v1
writer fixture and every test double compile unchanged. `RelateMindStore` implements the overload.

## Not in this change

- The kind is not written to `.mind/`. A practice approved in the app is exported as a rule note; a store restored
  from `.mind/` alone reads it as a rule. Writing the kind there changes the shared-mind note grammar and its import
  validation, which this change leaves alone.
- A form session cannot correct an existing item without check evidence: a proposal for a key that has a head still
  needs one. Stating or correcting an item in your own words from Memory is item 4 of 6 December, still to build.
- The person's own mind (W5), lessons as a fourth kind, and changing an item's kind after its key was created.
- Whether a real Claude Code session proposes when the person states a practice. The tests use the controlled
  stand-in, which proposes only what a test tells it to.


## Amendment, 7 December 2026

The live walkthrough's real-Claude end-to-end check (docs/reviews/2026-12-07-live-walkthrough.md, finding 7) showed a plainly stated project decision, "This is to be built with Relate.", read as context and not proposed. The first sentence now says that a decision about how the project is built (its language, a library, its database) is a rule: "When the person states a rule (a decision about how the project is built, such as its language, a library or its database, is a rule), a preference or a way of working, propose it ...". The rest is unchanged, and only the person approves.
