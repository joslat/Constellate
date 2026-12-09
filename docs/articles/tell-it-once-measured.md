# Tell it once: we measured it

*8 December 2026. Ten real Claude Code sessions, the same brief, with and without a shared memory.*

Every day I told my coding agents the same things: write the tests, keep it simple, use the database we chose.
Constellate exists so that you say it once, and every agent receives it. Does that change what agents do? I
measured it.

## The question

Does a coding agent that receives your practices from Constellate's memory work differently from one that does
not, on the same task, with everything else the same?

## The setup

| | |
|---|---|
| The task | The brief the walkthrough uses, word for word, in both arms (below) |
| The agent | One real Claude Code session per run (Claude Code 2.1.337, Sonnet at low effort, as the app launches it), in a fresh workspace holding only `RELATE-WASM.md`, with a fresh Relate ledger and an empty personal memory |
| With | Before the session started, the workspace's memory held four items, each proposed in a chat and approved in the composer in my words (below) |
| Without | The same, with nothing in memory |
| In both arms | The Overseer kept each session going on its plan under a permission given once in Settings, at most five messages a session (the app's limit then; it has none since 8 December), with the same follow-up text |
| Ten runs | Alternating with and without, on 8 December 2026 from 06:03 to 06:14 UTC. Cost by Claude Code's own estimate: US$1.10 for all ten |
| Counting | By fixed rules, never by a model, from the files each session left and from the Relate ledger |

> What can I cook? One web page where I tick the ingredients I have and it lists the recipes I can make. Read
> RELATE-WASM.md first. Write a short plan in PLAN.md as "- [ ] step" lines, then build it step by step and tick
> each step.

<a href="../walkthrough/images/interface/memory-list-keep-personal.png"><img align="right" width="400" src="../walkthrough/images/interface/memory-list-keep-personal.png" alt="The Memory view at the Workspace scope, as a list: the preference about DRY, KISS and SRP, the rule that the project is built with Relate, the rule for this task, and the practice about unit and integration tests, each approved by you; a dialog Keep as a personal rule open over the list"></a>

The four items:

- a rule: "This project is built with Relate: the recipes and ingredients live in a Relate graph, queried with
  Cypher."
- a preference: "I like code that follows DRY, KISS and SRP."
- a practice: "Every part gets a unit test, and the whole page gets an integration test."
- a rule for this task only: "For this task: one HTML page and plain JavaScript modules, with no build step."

*Right: the same four items in the Memory view, in another live run on 8 December, not one of the ten.*

<br clear="right">

## What happened

| | With your four items | Without them |
|---|---|---|
| Wrote unit tests | 5 of 5 | 1 of 5 |
| Wrote an integration test | 4 of 5 | 0 of 5 |
| Unit tests, an integration test and Relate, all three | 4 of 5 | 0 of 5 |
| Loaded Relate as `RELATE-WASM.md` says | 5 of 5 | 5 of 5 |
| Plain modules, no build step | 5 of 5 | 5 of 5 |
| Every step of its plan ticked | 4 of 5 | 4 of 5 |
| Deliveries of the four items, recorded in the ledger | 20 | 0 |

**With your four items in memory, 5 of 5 runs wrote unit tests; without them, 1 of 5. Unit tests, an integration test
and Relate loaded as RELATE-WASM.md says, all three: 4 of 5 against 0 of 5. All 10 runs, in both arms, wrote a page whose code names Relate's
package and creates its store (counted from the files): the difference is the tests.**

You can see it in the files. Besides `RELATE-WASM.md`, which every run started with, and the approved rules in
`.mind/` (with runs only), these are the files runs 1 and 2 left:

| Run 1, with | Run 2, without |
|---|---|
| `PLAN.md` | `PLAN.md` |
| `index.html` | `index.html`, the whole page in one file |
| `app.js`, `db.js`, `graph.js`, `recipes.js`, `view.js` | |
| `test/unit.test.js`, `test/integration.test.js`, `test/fakedom.js` | no test |
| `package.json` | |

The ledger shows why the "with" sessions had the words: each received the four approved revisions over MCP, and
each delivery is a recorded fact with its time, the session and the revision. A delivery proves the words were
given, not that they were used; the files are what the sessions did.

## What it does not show

I want this number trusted, so its limits are part of it.

- **Five runs a side is small.** These are counts, not rates.
- **Tests written, not tests passed.** The ten sessions had no shell, so they could not run their tests; `node --test`
  ran after each session. No integration test passed under Node: they load Relate's WebAssembly build from a CDN,
  which Node refused or could not complete. Later that day sessions were allowed to run their own test commands and
  report the counts; the numbers above come from before that.
- **One borderline file in each arm.** Run 3 (with) tests the whole page with a fake store in a file whose name
  does not say integration; counted as integration, with would be 5 of 5. Run 8 (without) has a test named
  "integration" that skipped itself; counted, without would be 1 of 5. Neither meets the rule, so neither counts.
- **Run 8 wrote its only test after the Overseer asked**, at ledger sequence 51; the Overseer's first follow-up
  was at sequence 27. In the with arm every test file was written before any Overseer message.
- **Nothing here judges quality:** not whether the page works in a browser, whether the tests are good, or whether
  the code is really DRY, KISS or SRP.
- **The cost** was read from Claude Code during each run and cannot be checked again from the evidence.

An independent agent recounted every run from the kept files and the ledgers and found the same numbers.

## See it yourself

- The full table, every rule used to count, and the facts read by hand:
  [`docs/measures/w14-with-and-without.md`](../measures/w14-with-and-without.md), and the same in
  [JSON](../measures/w14-with-and-without.json).
- What each session left: [`docs/measures/w14-runs/`](../measures/w14-runs/). For each run: its plan, the page and
  tests it wrote, the approved rules as Markdown (with runs only), `node --test`'s output and `run.json`. The
  Relate stores and the chats are kept outside the repository; your home folder's path is written as `~`.
- Run it again: the measurement is a test that is off by default because it spends model use. From the repository
  root, with Claude Code signed in:

  ```powershell
  $env:CONSTELLATE_REAL_CLAUDE = '1'; $env:CONSTELLATE_LAB = '1'
  $env:CONSTELLATE_LAB_KEEP = 'D:\w14-runs'   # a folder outside the repository, to keep each run
  dotnet test tests/Constellate.App.Tests --filter "FullyQualifiedName~WithAndWithoutLabTests"
  ```

  It stops before a run that could pass US$3 (`CONSTELLATE_LAB_BUDGET_USD` changes that), and writes the table
  and the JSON again.

Tell it once. Every agent receives it, and here is what that changed.
