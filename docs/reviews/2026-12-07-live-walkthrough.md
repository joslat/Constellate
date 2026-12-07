# The live walkthrough, 7 December 2026 (night)

The owner asked for the MVP walkthrough to be tried live with computer use, recorded, and fixed where it fails. This
is what ran, what worked, what did not, and what is being fixed. Everything below was observed in the desktop app
built from `main` at 6ce0e54, live, with real Claude Code (Sonnet, low effort) through the app's own "Start
session…" form, driven through UI Automation by the operating script `D:\Constellate\video\tools\Walkthrough-Take.ps1`
(the approvals were the owner's words, entered on the owner's standing instruction). Recordings and captures are in
`D:\Constellate\video\sources\live\walkthrough\`: `walk-1.mp4` (28.6 minutes, raw), `walk-2.mp4` (75 s), the step log
`walk-1.md`, and the captures `walk1-*.png`, `walk2-*.png`.

## What worked, live

| Step | Observed |
|---|---|
| Said once, four items | Session 1 (its chat kept) was told a project rule, a preference, a practice and one thing for this task only; it proposed all four, the task item with the task scope ("Approve rule for this task"); each was approved with the owner's exact words; Memory listed each with its kind and scope |
| Personal | The preference and the practice were kept as personal; the Personal scope showed both, correctly marked as overridden in this workspace by the workspace's own items (local beats general) |
| Every agent receives it | Session 2 (Coding 2) received the rule, the preference and the practice (three delivery lines); the Timeline drew it at work with the tool it was calling |
| The Overseer | Session 2 built steps 1 and 2, ticked them and stopped; the Overseer's draft named steps 3 to 5, quoted the practice and the preference, asked about KISS, DRY, SRP and the tests; with Keep going it took the session through every step (about 60 s) |
| The result runs | Open on `index.html`: "Served from this workspace on this computer only (http://127.0.0.1:53680/index.html)… matches its recorded version"; the page, loaded from that server in headless Chrome, answered "Pancakes" for eggs, flour, milk and butter on Relate's WebAssembly build. The Inspector showed "Rule issued before this file was written: passed · practice-unit-and-integration-tests" |
| Click the picture, read the words | Clicking a reply mark showed Claude Code's exact recorded words in the Inspector; Open in Conversation opened that session's chat |
| Replay | Moving the clock back left live following ("History · earlier recorded moment · read-only"); Play replayed the run; Live returned |
| The next feature, told nothing | Session 3 was told nothing about the practices; it received them from the shared memory, the Overseer's follow-up quoted them, and it built "Almost there (missing one ingredient)", which the served page showed ("Pancakes (missing: butter)") |
| Personal in another project | A fresh second workspace's first session received the preference and the practice, marked personal; Claude Code reported "Both come from your personal scope"; Memory showed "From your personal memory · 2 · read-only copies, never written to .mind/" |
| The closing query | `demo/queries/05` on walk-1's store listed, per session (Coding 2, Coding 3), the practice, preference and rule from the workspace rung |
| Claude Code's own honesty | Session 2's last reply: "That isn't the same as verified. I couldn't run anything, because the shell is disabled." |

## What did not work, and the fixes

| # | Found | Fix | State |
|---|---|---|---|
| 1 | Open in Conversation opens the right session's chat at its top, not at the selected turn | Scroll to and mark the selected turn | Building (walk-fixes) |
| 2 | The checkpoint demo's story buttons show in every workspace; the clock slider is squeezed to about 80 pixels | Show them only where the demo applies; a minimum slider width | Building (walk-fixes) |
| 3 | The Overseer quotes practices and preferences but not a rule kept for the task | Quote every task item, whatever its kind | Building (walk-fixes) |
| 4 | Replay of a live workspace runs 138 steps in under 5 s | A followable pace | Building (walk-fixes) |
| 5 | Go to start and Play are disabled while following live; only moving the clock enters replay | Let them work from live | Building (walk-fixes) |
| 6 | Every "Start session…" starts a new task, so an item kept "for this task" reaches only the session that proposed it | Let a session continue the open task | Next |
| 7 | The opt-in real-Claude end-to-end variant (4 model turns): told "This is to be built with Relate." among its preference, practice and task-only item, the model proposed the other three (the task item correctly as a rule for the task) but not the project decision, reading it as context. In the recorded walk, worded "A rule for this project: …", it proposed all four | Say in the sessions' memory guidance that a decision about how the project is built (its language, a library, its database) is a rule to propose | Next, then the variant again |
| - | The task's name is the brief's first words ("Four things to keep as shared memory…") | Start the brief with the task's name | Script |
| - | The page requests a favicon the agents did not make (one 404) | None needed | - |

## Operating mistakes (the script and the operator, not the product)

- The first build phase started from the Memory view, where "Start session…" does not exist, so session 2 did not
  start; the script now goes to the Timeline first and stops if the form does not open.
- The first Open pressed the first of two `index.html` versions; the app correctly refused ("differs from this
  recorded version"); the script now picks the newest.
- Pressing "Close" by name hit the window's own close button and closed the app; the recording was cut at the last
  frame showing the app (nothing after it kept), and the tool now refuses title-bar button names.

## Not covered tonight

Copilot and Codex; the Mac (M2); long sessions near the 20,000-entry limit; a provider error or a crash mid-turn; a
clean install on another computer.

## Later the same night

- Finding 7 fixed on lane/memory-guidance: with the new sentence the real model proposed all four items.
- Finding 8, from the same real-Claude run: asked to read back what was kept, session 1 called list_decisions only, which
  records no delivery, yet the summaries it returned are each item's literal first line up to 160 characters, so short
  items come back whole. The model quoted the approved words exactly; the ledger recorded nothing received. Being fixed:
  an item whose words list_decisions returns whole is recorded as delivered, as read_decision is.
- Finding 8, first attempt parked (branch lane/list-delivery): recording what list_decisions returns whole as delivered
  broke the live checkpoint loop's canonical check (a fixer that lists, then reads a one-line rule) and made the drawn and
  stored paths disagree, so it was not merged. Chosen instead: list_decisions returns no words (key, kind, scope, state),
  so words reach a session only through read_decision, which records the delivery. Until then this is a known gap; in the
  recorded walk the sessions read with read_decision.
- Finding 7 (the memory guidance) merged into lane/continue-task and goes to main with it.
- Finding 8 built on lane/list-no-words ([LN1](../contract-decisions-list-no-words.md)): list_decisions returns key, kind,
  scope, state, basis and the head revision's id, and no words; the tool and the launch policy say to read an item with
  read_decision for its words. The controlled walkthrough now lists first (nothing received, nothing drawn), then reads.
  The real-Claude variant is to be run again.
