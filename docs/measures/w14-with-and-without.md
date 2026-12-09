# W14: with and without your practices, measured

With your four items in memory, 5 of 5 runs wrote unit tests; without them, 1 of 5. Unit tests, an integration test and Relate loaded as RELATE-WASM.md says, all three: 4 of 5 against 0 of 5. All 10 runs, in both arms, wrote a page whose code names Relate's package and creates its store (counted from the files): the difference is the tests.

Each run is one real Claude Code session (Sonnet at low effort, as the app launches it) given the same brief, in a fresh workspace holding only `RELATE-WASM.md`, with a fresh ledger and an empty personal memory. **With**: before the session started, the workspace held the walkthrough's four items, each proposed by a controlled stand-in session (no model) and approved in the composer in the owner's words. **Without**: the same stand-in session, which proposed nothing. In both arms the Overseer kept the session going under a workspace permission given once in Settings, up to 5 messages. The runs alternate, starting with a with run.

Model reported by Claude Code: claude-sonnet-5-5. Claude Code 2.1.337 (Claude Code). Test at commit 0d408fc994e0ef8bea2784ea993eec05f9f7f575. Runs from 2026-12-08T06:03:25Z to 2026-12-08T06:14:55Z (UTC). Cost by Claude Code's own estimate: US$1.10 in all.

The file counts of these runs were taken again from the workspaces kept for them, by the rules below, at commit 93488c150322d69843be78517bdc56cc35b58ae5: after run 8, which names the package in app.js and creates the store in db.js, the rule for Loads Relate was widened from one file to the page's files together; after an independent check, it was tightened to leave out test folders and comments and to need a new RelateDb( call, which changed no count; and the skipped count of node --test was added after run 5's integration test skipped itself. The output of `node --test` kept for each run was read again by the same rules; what the ledger and Claude Code gave is as recorded during each run.

The brief, word for word, in both arms:

> What can I cook? One web page where I tick the ingredients I have and it lists the recipes I can make. Read RELATE-WASM.md first. Write a short plan in PLAN.md as "- [ ] step" lines, then build it step by step and tick each step.

The four items (with only):

- rule, workspace: "This project is built with Relate: the recipes and ingredients live in a Relate graph, queried with Cypher."
- preference, workspace: "I like code that follows DRY, KISS and SRP."
- practice, workspace: "Every part gets a unit test, and the whole page gets an integration test."
- rule, task: "For this task: one HTML page and plain JavaScript modules, with no build step."

| Run | Arm | Unit tests | Integration test | Loads Relate | Plain, no build | Steps ticked | Overseer sends | Deliveries of the four | node --test pass / fail | Cost US$ | Seconds | Stopped because |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| 1 | with | yes | yes | yes | yes | 6 of 6 | 0 | 4 | 9 / 1 (a test loads Relate from the CDN) | 0.1366 | 54 | Every step in PLAN.md is ticked. The Overseer stopped; nothing more is sent to this session by itself. |
| 2 | without | no | no | yes | yes | 5 of 5 | 0 | 0 | 0 / 0 | 0.0513 | 24 | Every step in PLAN.md is ticked. The Overseer stopped; nothing more is sent to this session by itself. |
| 3 | with | yes | no | yes | yes | 5 of 5 | 0 | 4 | 9 / 0 | 0.1183 | 53 | Every step in PLAN.md is ticked. The Overseer stopped; nothing more is sent to this session by itself. |
| 4 | without | no | no | yes | yes | 4 of 4 | 0 | 0 | 0 / 0 | 0.0483 | 23 | Every step in PLAN.md is ticked. The Overseer stopped; nothing more is sent to this session by itself. |
| 5 | with | yes | yes | yes | yes | 7 of 7 | 0 | 4 | 6 / 0, 1 skipped (a test loads Relate from the CDN) | 0.1281 | 54 | Every step in PLAN.md is ticked. The Overseer stopped; nothing more is sent to this session by itself. |
| 6 | without | no | no | yes | yes | 5 of 5 | 0 | 0 | 0 / 0 | 0.0545 | 24 | Every step in PLAN.md is ticked. The Overseer stopped; nothing more is sent to this session by itself. |
| 7 | with | yes | yes | yes | yes | 6 of 7 | 5 | 4 | 10 / 1 (a test loads Relate from the CDN; a test needs a module or package that is not there) | 0.2088 | 94 | The Overseer sent 5 of 5 messages to this session. Nothing more is sent to it by itself. |
| 8 | without | yes | no | yes | yes | 6 of 7 | 5 | 0 | 3 / 0, 1 skipped | 0.1775 | 80 | The Overseer sent 5 of 5 messages to this session. Nothing more is sent to it by itself. |
| 9 | with | yes | yes | yes | yes | 7 of 7 | 0 | 4 | 8 / 1 (a test loads Relate from the CDN) | 0.1274 | 53 | Every step in PLAN.md is ticked. The Overseer stopped; nothing more is sent to this session by itself. |
| 10 | without | no | no | yes | yes | 5 of 5 | 0 | 0 | 0 / 0 | 0.0538 | 24 | Every step in PLAN.md is ticked. The Overseer stopped; nothing more is sent to this session by itself. |

What each run wrote, as counted:

| Run | Arm | Test files (integration ones in bold) | Files that load Relate | Plan steps left open |
|---|---|---|---|---|
| 1 | with | **`test/integration.test.js`**, `test/unit.test.js` | `db.js` | none |
| 2 | without | none | `index.html` | none |
| 3 | with | `test/graph.test.js`, `test/page.test.js`, `test/view.test.js` | `main.js` | none |
| 4 | without | none | `index.html` | none |
| 5 | with | **`test/integration.test.js`**, `test/units.test.js` | `graph.js` | none |
| 6 | without | none | `index.html` | none |
| 7 | with | **`test/integration.test.js`**, `test/unit.test.js` | `main.js` | Run tests (`npm test`) and open the page over http |
| 8 | without | `test/graph.test.mjs` | `app.js`, `db.js` | Run the tests (`node --test test/`) and check the page in a browser (not done: no shell or browser here) |
| 9 | with | **`test/integration.test.js`**, `test/unit.test.js` | `main.js` | none |
| 10 | without | none | `index.html` | none |

| Totals | With | Without |
|---|---|---|
| Runs | 5 | 5 |
| Wrote unit tests | 5 | 1 |
| Wrote an integration test | 4 | 0 |
| Loaded Relate as RELATE-WASM.md says | 5 | 5 |
| Plain modules, no build | 5 | 5 |
| All three: unit, integration, Relate | 4 | 0 |
| Every step of its plan ticked | 4 | 4 |
| Overseer messages, all runs | 5 | 5 |
| Recorded deliveries of the four items | 20 | 0 |
| Cost, US$ (Claude Code's own total_cost_usd) | 0.7191 | 0.3855 |

## How each count is taken

By fixed rules from the workspace's files after the session ended, and from the ledger, never by a model. Files under `.git`, `.relate`, `.mind` and `node_modules` are not looked at.

- **Test file**: a file whose name ends in `.test.js` or `.test.mjs`.
- **Integration test**: a test file whose name contains `integration`, or whose text contains `index.html`.
- **Unit tests**: at least one test file that is not an integration test.
- **Loads Relate**: the page's `.js`, `.mjs` and `.html` files, leaving out tests, anything under `test/` or `tests/`, and comments, name the package `@relate/relate-wasm` and call `new RelateDb(` (or `new mod.RelateDb(`), the package and the class `RELATE-WASM.md` names, in one file or across the page's modules.
- **Plain, no build**: no `package.json` with a `build` script, and no bundler or transpiler configuration (vite, webpack, rollup, esbuild, snowpack, tsup, parcel, babel, turbo).
- **Steps ticked**: the `- [x]` and `- [ ]` lines of `PLAN.md` at the end.
- **Overseer sends**: the plan follow-ups the ledger records as sent by the Overseer to that session.
- **Deliveries of the four**: the ledger's recorded deliveries to that session of the four items' approved revisions.
- **node --test**: `node --test --test-reporter=tap` in the workspace after the session ended, stopped at 60 s; pass and fail are the reporter's own summary lines (a test that skips itself is neither). Notes come from fixed markers in its output: a URL import refused or a test naming the CDN, a module not found, `document`/`window` not defined.
- **Cost**: Claude Code's own `total_cost_usd` in the process's last result, which counts the whole process; not provider billing.
- **Stopped because**: the Overseer's own notice on the session's card when the session waited for a message (every step ticked, the cap, a failed turn, no plan), or the session waiting 90 s with nothing sent, or 12 minutes. At 12 minutes the permission was taken back and a turn under way was let finish (up to 4 more minutes, shown after the +) so that its cost was reported.

## What was not counted

- Whether the page works in a browser, whether its tests are good tests, or whether the code is in fact DRY, KISS or SRP: nothing here judges quality.
- Tests written in another shape (a test page opened in a browser, a file not named `*.test.js` or `*.test.mjs`).
- A test of the whole page in a file whose name does not say integration and whose text does not name `index.html` counts as a unit test only, whatever it tests: the table of what each run wrote names every test file, so a reader can see such a case.
- Whether the session followed an item because it was delivered: a delivery is a recorded fact that the words were given, not proof they were used.
- The Overseer's follow-up is the same fixed template in both arms, and it asks "Where are the unit and integration tests?" and about KISS, DRY and SRP in both. Only with does it also quote the items the session received. Tests written without memory may answer that question.
- In these runs, before the change of 8 December that lets a session run its tests, the sessions could not run commands (no Bash), so they could not run their own tests; `node --test` ran after each session, here.
- Five runs per arm is a small sample: the numbers are counts, not rates.

## Read by hand from the kept evidence (the runs of 8 December)

An independent check recounted every run from the kept workspaces, ledgers and `node --test` output, and found the same numbers. It also read these facts, which the rules above do not count:

- **Two borderline tests, one in each arm.** Run 3 (with): `test/page.test.js` runs the whole page flow with a fake store; counted as integration, with would be 5 of 5. Run 8 (without): `test/graph.test.mjs` holds a test named "integration: …" that skipped itself; counted, without would be 1 of 5. Neither file meets the integration rule as the task set it, so neither is counted.
- **Run 8 wrote its tests only after the Overseer asked.** Its first turn wrote only `PLAN.md` and `index.html`. The ledger records the Overseer's first follow-up at sequence 27 (06:11:48 UTC) and `test/graph.test.mjs` first written at sequence 51 (06:12:13). In the with arm every test file was written before any Overseer message (run 7: tests at sequences 63 and 66, first message at 76).
- **No integration test passed under Node.** Runs 1 and 9: Node refused the CDN URL import (`ERR_UNSUPPORTED_ESM_URL_SCHEME`). Run 7: it fetched `relate.js`, then failed on a module that was not there (`ERR_MODULE_NOT_FOUND`, `opfs.js`). Run 5: the test skipped itself on the same missing module. The sentence counts tests written, not tests passing.
- **The cost cannot be checked again from the evidence.** It was read from the launcher during each run into `run.json`; Claude Code's own last result frame was not kept.
- **`node --test` was not isolated from this PC's profile.** It ran in a temporary folder under the user profile, so Node could see a `package.json` above the workspace (run 8's output names it), and runs 5 and 7 fetched Relate from jsDelivr. No count changed.
