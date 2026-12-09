# Submission drafts

Drafts for the owner, written on 5 December 2026. Nothing here is submitted. The owner approves
the script (task V1) and pastes the Devpost text (C3). Every number below comes from the
committed stores; the query file is named beside it.

## Video script

**The final script is [docs/film/final-script.md](film/final-script.md) (8 December).** The sections below are the
earlier plans and cuts it was built from, kept for their reasoning.

**Framing, from 6 December:** the film and the README follow [the vision](vision.md): the ambition once (the One Harness, shared memory at every level, the Overseer under your control), then only what works today, each claim labelled as today or next.

Fifth draft, 5 December 2026: the fourth cut. Two independent reviewers watched earlier cuts cold and scored them
from the video alone: 63 of 100 for the first cut, 67 for the third. This cut was made from the second report. It
runs 1:56, with captions burned in and no sound yet. Two minutes is the limit in the rules. The final wording is
fixed in task V1.

**The arc.** The video opens on two questions no tool answers today, shows the product answering each with a
query whose rows are on screen, and closes on the first picture with both answers drawn in.

| Time | Picture | Caption on screen |
| --- | --- | --- |
| 0:00 | Built opening, 15.65 s. One green check with `check passed · 24 of 24 rows`; two amber sessions light, one with a file; the white line draws from the check to the words; the name; "Built with Relate" | **Which instruction is behind this pass?** · **And what was made under the one you replaced?** · **Constellate** · Git blame for the instructions you give your coding agents. |
| 0:16 | The browser explorer, whole page: the recorded run begins to replay | One recorded Claude Code run, **replayed in a browser tab.** |
| 0:19 | The same take, cropped to the drawing: the assumed rule, its delivery, the first file | A session receives **an assumption nobody approved**, and writes ImportBatch.cs. |
| 0:23 | The failed check lands; the replay is paused on it | The crash-recovery check: **23 of 24 rows.** Row 17 is missing. |
| 0:28 | Step "1 Proposal waits": the amber dashed diamond | Another agent proposes a rule. **It can propose. It cannot decide.** |
| 0:33 | Step "2 Rule changed": the sentence is approved; two sessions turn amber | The owner approves one sentence, and it becomes the rule. **Two sessions received only the old one.** |
| 0:39 | The page's Cypher box, enlarged: `01-stale-work.cypher`, whole, read for five seconds | Who received only a replaced revision? **One MATCH over SUPERSEDES.** |
| 0:45 | Run; two rows come back under the query | **Two rows.** The Importer: check failed, row 17 missing. The Proposer: no file. |
| 0:52 | Back to the drawing: a fourth session receives revision 2 | A new session receives the approved rule. |
| 0:55 | Its check passes | **Its check passes: 24 of 24.** |
| 0:58 | The white path lights | The white line: **five hops** from the check to the approved sentence. |
| 1:02 | Desktop app, Memory Navigator, scope Session: the Fixer's graph, with the relationship names on the lines | The desktop app, on the same run: **one session, what it received and produced.** |
| 1:07 | Title, the largest type in the video | **Then we asked Git history the same question.** |
| 1:10 | The constellation of relatedb/relate; the Toolchain finding opens | **Relate's own repository:** 22 agent rules, 67 revisions. A small standing line: From Git alone: which words stood at each commit, not who received them. Then: 24 November: Toolchain rule, Rust 1.88 to 1.99. **Amber: last changed under the old words.** 537 of 2,571 Rust files. |
| 1:22 | The Cypher box, enlarged, on Relate's repository: the query, Run, the rows | **Relate's WebAssembly build** runs the same pattern in this tab: 8 revisions of one rule. Then: Most rewritten: **Merge bar and review-loop bounds.** 8 revisions, 6 to 30 November. |
| 1:32 | The constellation of this repository; the amber fan | Our own build: 17 November, Copilot to Claude Code. **233 files** were changed only before that. The same standing line. |
| 1:39 | Card: four tiles, names only | **One database. Four shapes.** Directory store over Bolt · Markdown store · single `.rl` file · WebAssembly. |
| 1:43 | Built close, 13.5 s. The first picture again; the line draws to "the sentence you approved"; two amber marks | **The sentence you approved.** · **Under the old rule: two sessions, one file.** · **Now you can ask.** · joslat.github.io/Constellate/explore, in a browser tab, nothing to install · the repository address · Built with Relate by Neo4j |

**What carries each score.**

- *Relate and connected context (30).* The headline query is whole, enlarged and still for five seconds at
  0:39, then runs with its two rows under it. Relate's WebAssembly build runs twice on screen, on the real clock
  (0:45 and 1:24). The explorer's address is held for five seconds in the last shot.
- *Functionality (25).* 0:16 to 1:07 is the real page and the real app, on a real recorded run.
- *Usefulness (20).* The two questions of the opening are the use; 0:33 to 1:02 answers both.
- *Creativity (10).* 1:07 to 1:39: the same question asked of Git history, Relate's own first.

**What the two reviews changed.** Both reports are in the video kit (`review/`). In short:

- The stale-work query and its rows were missing from the first cut; they are now the centre of the story, and
  after the second review the query is read before it runs.
- The opening lit six amber marks; the run has two sessions and one file, and the opening and the close now draw
  exactly that. "Made this pass" became "is behind this pass", and "Git cannot say" is gone.
- Captions asked up to 5.5 words a second. The replay is now paused on its beats, as a presenter would, and no
  caption asks more than about 3.
- "Your words" on the page became "Approved sentence"; "what they made with it" became "what they made"; the
  page's own summary of the run now says what was recorded.
- The drawing moved by one line when a step's longer sentence appeared. That was the page; its caption box now
  keeps one height.
- Relate's repository comes before this one, and both Git pictures carry the README's caveat.

**Open, the owner decides.** The second reviewer's first suggestion is to open on Relate's own repository (the
amber fan and "Relate's AGENTS.md changed its Toolchain rule on 24 November") and shorten the logo. It also asks
for a terminal shot of the one-line command, and for the goose finding in place of our own build.

**How it is made.**

- The opening and the close are built from the logo's vector marks (`docs/images/brand/intro/`).
- The desktop app clip is a recording of the app's own window on 5 December 2026, replaying the public recording.
- The explorer clips are the real page, filmed frame by frame in a headless browser. The replay was filmed with
  the page's own Play button pressed to pause and go on. In the two query clips the page ran on the real clock,
  so the times it prints are measured ones.
- Captions and the two cards are typeset. Every number in them is stated in the README, where
  `tools/submission/Test-Submission.ps1` reads it back from the stores.
- No sound yet. The rules ask for permission for music; the owner chooses a licensed track, a voice, or neither.
- The Relate mark appears whole and still, as Neo4j publishes it.
- Everything is in the video kit on the owner's machine: sources, plates without captions, the cut list, the
  caption files and the script that joins them.

**Lines to choose from, for the owner.**

- Opening, alternative: "You changed a rule for your coding agents. What was made under the old one?"
- Opening, alternative: "One rule in Relate's AGENTS.md has had 8 revisions since 6 November. Which code was written
  under which?"
- Close, alternative: "Every result has a way back. Open it in a tab."

**What is not in the cut.** No live take. Neo4j Browser, the `.mind` Markdown files, a terminal running the
one-line command and an agent on Relate's MCP server are not shown, because no recording of them exists; the
Markdown store is named on the card only. The goose finding, where two instruction files disagree, is in the
README and the explorer but not in the video.
## Video script, next cut (planned)

Third draft, 6 December 2026, written as a plan before the live take existed. The take was made later that day
(see "What is built now"). It follows the owner's order: the product, what works now in the app (the chat and the graph, live),
the rules as they are delivered and changed, the memory explored, then the browser with the recorded run and
Relate's own repository. It was rebuilt after three independent readers read three variants cold; what they
found is at the end. Every caption is at or under about three words a second. The same plan, with a runbook for
the live take, is in the video kit (`script-v5-target.md`).
### The dreamer's voice (the owner, 7 December)

The owner's own words for the opening and the close, to carry the story cut: "I am a dreamer. This time I dreamed a bit
big, and almost didn't make it. I built a maker of makers: a harness that drives the coding harnesses and keeps them
going to the end, with Starchart, a visual language for coding agents at work that I hadn't seen before; a layer of shared memory
on top, so it remembers what I like and how I want things, in a session and in that project; and my own Overseer, on a
leash, to supervise what I am building and keep the agents working on it."

Guards, agreed: "that I hadn't seen before", never "nobody has seen before" (no "first ever"); Claude Code is driven live
today, Copilot and Codex are next; "a maker of makers" is shown, not claimed: in the 7 December takes Constellate's
agents built a small Relate app live ("What can I cook?", recipes in a Relate graph queried with Cypher in the browser).
A full second entry built through Constellate is a stretch after the film, the README and the fixes, and only after
re-checking the rules on more than one entry per person.
### The story cut (planned, replaces the vision cut's order; 6 December, evening)

The owner's structure: a short intro and motto, how we work today (the pains, each with a red cross), the same
work with Constellate (each good thing with a green check), then without and with, side by side. Show, don't tell.
One story runs through it: "Tell it how you work once. Every agent receives it, the Overseer keeps them on it, and
Relate shows who received what." The vision, the timeline and the architecture live in the README; the film keeps
one architecture beat at most.

| Time | Part | Picture | Words on screen (draft) |
|---|---|---|---|
| 0:00 | Intro | The logo's line draws; the name | "Tell it once. Every agent knows." |
| 0:04 | Today: questions the viewer answers in their head, one per fast cut, a red cross stacking on each | (1) a terminal that stopped, the clock jumping hours; (2) the same practices typed again into a new chat; (3) a wall of agent text scrolling; (4) a diff with no tests; (5) you searching a long chat for one decision | "When did you last tell your agent to continue?" · "…to apply the practices you like? Again?" · "…to tell you where it is?" · "…to work the way you asked?" · "…to show you why it decided that?" · then, faster, more questions scrolling past ("…to remember yesterday?" "…to stop and ask?") and one line: "Every day." |
| 0:20 | The turn | The crosses fade; the title | "With Constellate, you tell it once." |
| 0:23 | Say it once, three kinds | In session A's chat: a rule for the project ("built with Relate"), a preference (DRY, KISS, SRP) and a practice (a unit test for every part, an integration test for the page). The agent proposes each; you approve each in your own words; the header names each write Relate confirms; your preference also goes to your personal memory | ✓ "Say how you work. Once." · ✓ "You approve. Your words, kept as typed." |
| 0:33 | Every agent receives it | Session B arrives; three delivery lines draw | ✓ "Every agent receives it." |
| 0:38 | You see them work | Working arcs and tool names on the sessions, accelerated | ✓ "You see each agent at work." |
| 0:44 | The Overseer, slowed down | Session B stops with steps open; time slows; the Overseer's draft ("You stopped with steps 3, 4 and 5 open. Are you done? KISS, DRY, SRP? Where are the unit and integration tests? Next: step 3…"); Keep going, on a leash; the plan ticks to the end | ✓ "The Overseer keeps the ball rolling. On a leash." |
| 0:56 | Click the picture, read the chat | A click on a session in the graph opens its conversation | ✓ "Click the picture. Read only what matters." |
| 1:01 | It runs, from Constellate | Open on index.html: the page served from the workspace and opened beside the app; eggs, flour, milk, butter → Pancakes; its tests pass | ✓ "Built your way. It runs." |
| 1:08 | The next feature, nothing repeated | Session C: "also list the recipes I'm one ingredient short of". It receives the rule, the preference and the practice from memory; the Overseer keeps it going; Open shows the new list | ✓ "Next feature. Nothing repeated." |
| 1:18 | One memory, every level | Memory: the workspace (three kinds, who received them) and you (your preference, kept as personal) | ✓ "One memory, at every level." |
| 1:24 | Relate underneath | The query behind the path runs in the app: the Cypher, the rows | ✓ "Every answer is one Cypher query on Relate." |
| 1:30 | Real data | Relate's own repository: the graph finds, with no phrase given, that AGENTS.md names a file deleted 156 commits ago | "It even found a stale rule in Relate's own repository." |
| 1:39 | Without and with | Two columns: the five crosses against five checks, and the measured number | "Without: …  With: …" plus the measured number: "With your four items in memory, 4 of 5 runs wrote unit and integration tests. Without them, 0 of 5." (W14, 8 December; five runs a side) |
| 1:49 | Close | The line draws back to your sentence; the motto; the address | "Tell it once. Constellate. Built on Relate." |

Each question at the start is answered later by a green check that shows the feature working: continue (the Overseer), your practices (said once, received by every agent), where it is (the plan and the agents at work), the way you asked (the result and its tests), why (the path back to your sentence and the Cypher behind it). A question we cannot answer on screen is not asked. Each question stays under about three words a second on screen.

Words to keep honest: no "first ever" (say "Starchart, a visual notation for coding agents at work"); no "ensures" (say
"gives every agent what you taught it, and asks when it drifts"); the pains are common experience and carry no
numbers we did not measure ("hours later", not "4 hours"); learning that improves the agent over time is next,
not shown.
### The vision cut (planned, first priority from 6 December)

The owner's order: the vision, what works today, the timeline, the architecture, then an accelerated walkthrough
of key moments (accelerate, pause, message, continue) that shows the One Harness and Starchart, its visual language, the
shared memory at every level, and the Overseer that does the managing of the agents for you. Throughout, the
header shows each write into Relate as it happens (W12), so Relate stays in view. The demo is the desktop app with
real Claude Code; the browser page with your own Claude is parked (the owner: it dilutes the app). Every beat is
labelled as it happened; nothing planned is shown as working. Two minutes:

| Time | Part | Picture | Caption (draft) | Exists? |
|---|---|---|---|---|
| 0:00 | Hook | The logo's line draws; three words light in turn | "Your coding agents. One harness." | Logo animation yes; words new |
| 0:06 | The aim | Three cards, four seconds each: the One Harness, shared memory at every level, the Overseer on a leash | "The One Harness: it runs your agents." · "One memory, at every level: what you teach one, all receive." · "An Overseer on a leash: it manages the agents, only with your permission." | New (typeset) |
| 0:18 | Today and next | The pillar table, built row by row, "today" solid and "next" dashed | "Here is where we stand today." | New |
| 0:24 | Timeline | The build graph's dates on one line, 16 November to 6 December, each milestone a mark | "Three weeks, from the build graph's own dates." | New, from the build graph |
| 0:30 | Architecture | The finished design; built parts solid and lit, designed parts dashed | "Solid: built and verified. Dashed: designed, next." | New (task W2) |
| 0:38 | Walkthrough 1: one harness | A fresh workspace; sessions start; Starchart named once: hexagon a session, diamond a rule, line a delivery | "One window runs the agents. A hexagon is a session; a diamond, a rule; a line, a delivery." | Live take yes; naming caption new |
| 0:50 | Walkthrough 2: memory from the chat | You say "I like DRY, KISS and SRP, with unit and integration tests" and "This is to be built with Relate"; the agent proposes; you approve; the next session receives them | "Say how you work. It is kept when you approve." | Needs W4 |
| 1:04 | Walkthrough 3: the Overseer | Accelerated work; a session stops; pause on the Overseer's draft ("You stopped with steps 3 and 4 open. Are you done? DRY, KISS, SRP? Where are the tests?"); Send; the session continues | "It does the managing you would do. It asks; it does not approve." | Needs W3 |
| 1:20 | Walkthrough 4: every level | The Memory view moves through session, task, workspace and you | "One memory, at every level." | Scopes yes; personal delivery needs W5 |
| 1:30 | Relate underneath | The query behind the path runs in the app; then query 22 on Relate's repository in the browser | "Every arrow is a relationship in Relate. The question is one Cypher query." | Query 22 shot yes; in-app query needs W6 |
| 1:42 | The result, working | The page the agents built opens beside the app (picture in picture) and answers a question; its test page passes | "Built by the agents, on Relate. It works." | Needs W13 and the walkthrough |
| 1:49 | Close | The line draws back to the sentence; the address | "Constellate. Built on Relate." | Yes |

If W3 or W4 is not merged in time, the walkthrough uses the live take of 6 December for the One Harness and the
existing Overseer guidance, and the planned beats are said as "next" on the today-and-next card, never shown.
### What is built now: the eleventh cut (6 December)

`final/constellate-cut-v11-preview-1080p.mp4` in the video kit, 1:59.5, captions, no sound. Its middle is the
live take of 6 December ([log](reviews/2026-12-06-live-take.md)): one recording of the desktop app's window with
four real Claude Code sessions, cut into eight pieces in order and speeded up (each piece says its speed), then a
second recording of the same workspace in which a fifth session answers a brief. The first live caption says
that a script presses the buttons for the owner; the script also entered the sentence (the one the owner approved
on 18 November) and the brief.

| Part | Seconds | Picture | Caption |
|---|---|---|---|
| Opening | 21.5 | Relate's repository in the explorer; `AGENTS.md` lines 112 to 115 and the spec's lines 1721 to 1723, typeset; a real console where Relate 1.5.0 answers `relate lab fs-to-graph`; the count | "Its AGENTS.md lists a CLI command: lab fs-to-graph." · "The CLI's own spec: that command is retired." · "The released binary, asked: unexpected argument." · "They have stood since the first commit: 1,162 commits." |
| Title | 4.8 | The logo's line, the name, the tagline | |
| Live take | 45.7 | The app on an empty workspace; two sessions arrive and write files; the check fails; a third session proposes; the sentence goes into the composer; the rule changes and two sessions turn amber; a fourth session fixes the importer; the path lights | "One live recording, 6 December, speeded up. A script presses the buttons for the owner." · "Two Claude Code sessions start." · "The Importer's own call: read_decision("import.checkpoint"). It receives revision 1." · "A local check stops the importer at row 17. 23 of 24 rows." · "A third session proposes new words. It can propose. It cannot approve." · "One sentence goes into the composer. No session has a tool for this." · "Those words are now the rule. Amber: two sessions received only the old one." · "A new session calls read_decision, receives the approved rule and rewrites the importer. 24 of 24." · "Check, file, session, delivery, rule, sentence. Five hops in Relate." |
| A session's words | 6.5 | The Timeline and the Conversation tab: the brief and Claude Code's reply, as recorded | "A fifth session, in its own words: "save each row and its checkpoint together."" |
| The query | 6.2 | `01-stale-work.cypher` in the page, on the recorded run | "Who received only a replaced revision? One query. SUPERSEDES to any length; here, one hop." |
| The terminal | 6.4 | A real console: Relate 1.5.0, one line, two rows | "The recorded run, as one .rl file. One line: two rows." |
| Your own agent | 4.6 | Typeset from a real transcript: Claude Code over Relate's MCP server | "Your own agent can ask, over Relate's MCP server." |
| Git history | 8.9 | Cypher in the page on Relate's repository: query 22, given no phrase | "No ledger? Ask Git history." · "Given no phrase, it finds a file two rules still name." · "Gone since 2 December. 156 commits later." |
| Close | 14.9 | The line draws from the check to the sentence; the answers; the address | |

The call in the captions is taken from Claude Code's own output for that session in the take, and the delivery
times under them from the take's ledger. Left out since the eighth cut, as the judges asked: the Overseer shot
and the diagram. The earlier notes below describe the seventh cut and the plan it came from.
### What was built before: the seventh cut's preview (6 December, night)

`final/constellate-cut-v7-preview-1080p.mp4` in the video kit, 1:58.6, captions, no sound. It follows the table
below, with the recorded run of 18 November standing in for the live take, and with these changes after two more
cold watches (the fifth cut: 63 of 100 from the film alone, about 71 with a live take; the sixth: 61, about 70):

- **Opening, 16 s.** Four seconds of the explorer on Relate's repository, then a typeset card with the two source
  lines large: `AGENTS.md` lines 112 to 115 with `lab fs-to-graph` marked, then `docs/api/cli/spec.md` lines 1721
  to 1723 ("The `lab` command these importers rode is retired … `lab` is not a command word in any build"), then
  the count, said as what it is: "They have stood since the first commit: 1,162 commits", and on the card "1,162 of
  the 1,163 commits … every one after the first". The card says the lines were read with git, outside the graph, and
  that the graph counts the commits. The opening picture is cropped to the drawing.
- **Title.** The logo's build is 1.2 s shorter and the tagline stands 3.5 s.
- **The recorded run.** Its first caption says the assumption was "planted for this demo". The approval caption is
  "The owner approves a shorter sentence, proposed by an agent. Those words are the rule.", which is what the
  recording's provenance says of 18 November and what the drawing shows; it changes to "You type one sentence"
  only with a live take in which the owner types. "One of them proposed the change", not "the fix". The white
  line is captioned by the five marks drawn on it: check, file, session, rule, sentence. Captions are at or under about
  2.7 words a second; the drawing is held longer after the approval.
- **The Overseer.** A recording of the app's window (6 December), cropped to the Inspector: the Importer is selected
  and the guidance appears, boxed: "An approved rule replaced a delivered revision."
- **The terminal** is a recording of a real console: Relate 1.5.0 runs
  `relate query -d demo/constellate-loop.rl --read-only --width 116 < demo/queries/01-stale-work.cypher` on the
  committed store. The keystrokes are scripted; the command and its output are real.
- **The query on the recorded run** has its whole SUPERSEDES pattern boxed, and its caption says the pattern has any
  length and that here it is one hop.
- **The diagram** draws four sessions, says "the ledger: one graph" and "4 MCP tools, such as", labels the browser
  tab "a copy, in WebAssembly", and its three readers stand longer.
- **Query 20 on Relate's repository** was filmed again: the `lab fs-to-graph` row is brought to the middle and
  boxed, with 1162 in it.
- **Close.** Played at 0.87 of its speed; the address stands about six seconds.

Not changed, because it needs new footage or is the owner's call: the live take; the tagline; the phrase "holds"
in the page and the query, which the README now defines as "received that revision and no newer one".
### The film, shot by shot (opening 1, recommended)

| # | Time | Length | Picture | Caption on screen, one beat after another | Footage |
|---|---|---|---|---|---|
| 1 | 0:00 | 14.0 s | No title. The explorer on relatedb/relate, enlarged: the constellation draws in, then the finding opens: the rule's two revisions are ringed and the panel quotes the words and what the tree has | **Relate's own repository.** Each star: one rule revision. · Its AGENTS.md lists a CLI command: **lab fs-to-graph.** · The CLI's own spec says that command is retired. · **1,162 commits were made while the words stood.** | Exists (filmed 6 December) |
| 2 | 0:12.0 | 4.5 s | Title card, the largest type in the film: the white line draws through the mark, then the name and the tagline; the "Built with Relate by Neo4j" lockup | **Constellate.** Git blame for the instructions you give your coding agents. | Re-render (headless) |
| 3 | 0:16.5 | 8.5 s | **Live, desktop app:** the chat and the graph. A Claude Code session starts on the task, asks for the rule, receives revision 1, writes `ImportBatch.cs` | Git cannot say who received a rule. **A ledger in Relate can.** · **Live, on a small demo task:** a Claude Code session receives an assumption nobody approved. | **Live take** |
| 4 | 0:25.0 | 5.0 s | Live. The crash-recovery check runs against the file and fails | Its crash-recovery check: **23 of 24 rows.** Row 17 is missing. | **Live take** |
| 5 | 0:30.0 | 5.5 s | Live. Another session receives the rule and the failed check, and proposes a new revision. The proposal waits | Another session proposes a new revision. **It can propose. It cannot approve.** | **Live take** |
| 6 | 0:35.5 | 6.0 s | Live. The owner types one sentence in the app's input box and approves. Nothing else moves. The sentence is enlarged and held two seconds after approval | You type one sentence. **It becomes the rule, word for word.** | **Live take** (the owner types) |
| 7 | 0:41.5 | 5.0 s | Live. Two sessions turn amber | **Amber: two sessions received only the old rule.** One proposed the fix. | **Live take** |
| 8 | 0:46.5 | 6.0 s | Live. A fresh session starts with the task only, receives revision 2, writes the importer again; the check passes | A fresh session receives your rule. **Its check passes: 24 of 24.** | **Live take** |
| 9 | 0:52.5 | 11.5 s | Live. The passing check is selected and the white path lights (5 s). Then the Importer is selected: the Inspector shows the Overseer's guidance, "An approved rule replaced a delivered revision" (6.5 s) | Select the check. **Five hops back to the sentence you typed.** · **The Overseer needs no model.** It reads the ledger: an approved rule replaced a revision this session received. | **Live take** (a capture from the recorded run exists and stands in) |
| 10 | 0:59.5 | 6.5 s | Browser, enlarged and still: `01-stale-work.cypher`, with `-[:SUPERSEDES*1..]->` highlighted | **Who received only a replaced revision?** One MATCH, any number of SUPERSEDES hops. Small line: The recorded run: demo/constellate-loop.rl | Exists (the highlight is new) |
| 11 | 1:06.0 | 5.5 s | Run in the page; two rows come back under the query | In a browser tab: **two rows.** The Importer, check failed. The Proposer, no file. | Exists |
| 12 | 1:11.5 | 6.5 s | A terminal. The command is written out, then its two-row table: `relate query -d demo/constellate-loop.rl --read-only --width 116 < demo/queries/01-stale-work.cypher`, in Relate's own table format | The recorded run is one .rl file. **One line, the same two rows.** | Exists: a recording of a Windows console (Relate 1.5.0 on the committed store; the keystrokes are scripted, the command and its output are real) |
| 13 | 1:18.0 | 5.5 s | How a delivery is recorded, the animated diagram | **One writer:** fixed, parameterized Cypher over Bolt. **No model writes the ledger.** | Exists (retimed; new caption) |
| 14 | 1:23.5 | 2.0 s | Title, large type | **No ledger? Ask Git history.** | New card (headless) |
| 15 | 1:25.5 | 8.0 s | The Cypher box on Relate's repository with query 20: Run, and five rows come back, 1162 in the first | **How long have those words stood?** One query walks SUPERSEDES back. · **Relate's WebAssembly build** answers in this tab: 1,162 commits. | Exists (filmed 6 December) |
| 16 | | | (block/goose left the film after the cold review of the preview: its panel cannot be read in six seconds. Its findings stay in the README and the explorer.) | | |
| 17 | 1:40.0 | 12.5 s | Close, built. A green check; a white line draws through the file, the session, the delivery and the rule to the sentence; two amber marks; then the address, held six seconds | **Which instruction is behind this result?** The sentence you approved. · **Who received only the old one?** Two sessions. · **Now open Relate's own repository.** joslat.github.io/Constellate/explore, in a browser tab, nothing to install. Built with Relate by Neo4j | Re-render (headless): the delivery joins the line |

Total 112.5 s (1:52.5): shot 1 is 14 s, shot 9 is 11.5 s and block/goose is out, so the times after shot 1 in the table are not exact; the cut list has the real ones. Seven seconds are in hand under 2:00 for the live beats. A cold review of the preview (63 of 100 from the video alone, with the recorded run standing in for the live take) asked for this opening, for "one query" in place of "one MATCH", and for goose to go.

### Opening 2: the vision first (the owner's order, word for word)

Shots 1 and 2 change, and Relate's repository moves to the end. Everything else is the same.

| # | Time | Length | Picture | Caption on screen | Footage |
|---|---|---|---|---|---|
| 1 | 0:00 | 8.0 s | No title. The live desktop app, slightly dimmed: sessions appearing in time order, the graph growing | **One shared memory for your coding agents.** You oversee it. · You change a rule. **Which sessions received only the old one?** | **Live take** |
| 2 | 0:08.0 | 4.5 s | Title card, as above | **Constellate.** Git blame for the instructions you give your coding agents. | Re-render (headless) |
| 3 to 13 | 0:12.5 | 67.0 s | As shots 3 to 13 above. Shot 3 drops its first beat and is 6.0 s | | |
| 14 | 1:17.0 | 2.0 s | Title | **No ledger? Ask Git history.** | New card |
| 15 | 1:19.0 | 12.0 s | Relate's repository and the Toolchain finding, as shot 1 above, with its three beats | As shot 1 above | Exists (re-cut) |
| 16 | 1:31.0 | 7.0 s | The Cypher box on Relate's repository | One rule, 8 revisions, 6 to 30 November. **Relate's WebAssembly build** walks them all in this tab. | Exists (trimmed) |
| 17 | 1:38.0 | 6.0 s | block/goose | As shot 16 above | Re-film |
| 18 | 1:44.0 | 12.0 s | Close | As shot 17 above | Re-render |

Total 116.0 s (1:56). Nothing is in hand.

**Which to choose.** Two of the three readers chose opening 1: it is the only opening this jury has not seen
many times that day, and it shows real public data before the title. One chose the vision first: the problem is
in plain words within seven seconds, and the film climbs from the demo task to Relate's repository. On average
the two scored the same. Opening 2 costs the seconds in hand and starts in the gallery's most crowded theme
(55 entries on memory for agents).

**The diagram.** The owner asked for the architecture early. All three readers lost the thread when the diagram
came before anything had happened (0:11 in the first draft), so it stands after the terminal here, where "the
ledger" has been seen. The earliest place the readers' findings allow is after shot 3; it would then split the
story between the delivery and the failed check.

**The overseer and other harnesses.** An audit on 6 December (`overseer-audit.md` in the video kit) found that the
Overseer is rule-based and uses no model: in the Inspector it reads the ledger and says when the selected session
was delivered a revision that an approved one has since replaced. That shows on the public recording and is in
shot 9. Live, it can send one fixed lookup of that revision to a rule-review session with the owner's permission;
the store's side of that is tested, its dialog is not, and the film does not show it unless the rehearsal does.
The model-backed overseer of the design is not built. Copilot and Codex are incomplete: the live loop was proven
on Claude Code only.

### What exists and what is new

| Footage | State | Who, and what it takes |
|---|---|---|
| The live take (shots 3 to 9, about 43 s on screen) | **To record** | The owner at the PC for about an hour: a rehearsal, then the take. The coding agent starts the app, starts the sessions and records the app's window; **the owner types the sentence and approves it** (no agent may). A small model spend, inside the approved US$5 |
| The terminal one-liner (shot 12) | To record | Thirty seconds of the owner's screen, in the same sitting |
| An agent answering over Relate's MCP server (optional, 4 s after shot 12) | To record | The same sitting, if time allows. One reader would give no credit to MCP as a caption only |
| The title card (shot 2), the "No ledger?" card (shot 14) | To render | The coding agent, headless |
| The close with the delivery in the line (shot 17) | To render | The coding agent, headless |
| The goose finding, enlarged (shot 16) | To film | The coding agent, headless |
| The query with the SUPERSEDES pattern highlighted (shot 10) | To overlay | The coding agent, headless |
| Everything else | Exists in this kit | |

### Checks before cutting

1. **Shot 1, amber.** The caption must match what the fan lights. If the fan lights all 1,452 files, the caption
   says "last changed while the old words stood" for amber and gives the Rust count as a share of the Rust files,
   as written above.
2. **Shot 15.** The query on screen is a variable-length match over `SUPERSEDES` (the explorer's example uses
   `-[:SUPERSEDES*0..]->`). If the clip shows another query, film it again.
3. **Shot 9.** The relationship names on the lines are those of `demo/queries/02-path-to-your-words.cypher`:
   CHECKED_AGAINST, PRODUCED, RECEIVED, INCLUDES, DERIVED_FROM.
4. **Shot 17.** The address must open on Relate's repository: show `…/explore/?repo=relate`, or make that
   repository the page's default.
5. **"Live".** The word stays only if the take recorded on the day is the one in the cut. If the take fails and
   the recording of 18 November is cut in, the caption says "Recorded" and the sentence was approved, not typed.
6. **The typed sentence** must be legible at 720p. Enlarge it in the cut if the take does not show it large.

### What the three readers found

Three independent readers, each asked to read as a different kind of judge, read three variants cold and scored
them from the script alone:

| Variant | Opening | Reader 1 | Reader 2 | Reader 3 | Mean |
|---|---|---|---|---|---|
| A, the first draft | Titles, then the diagram | 62 | 68 | 68 | 66 |
| B | Relate's repository | 69 | 68 | 72 | 70 |
| C | The problem in plain words, over the live app | 67 | 71 | 71 | 70 |

- **All three placed the first draft last.** Each lost the thread at the diagram at 0:11 to 0:13.
- **Captions were too fast** in every variant; the worst was B's opening at 4.6 words a second. This draft
  recounts every shot.
- **The middle sagged**: four explaining shots in a row after the path lights. This draft goes straight from
  the path to the query that answers the question, and folds the Memory view into the path shot.
- **Overclaims they caught**, all removed here: "working from" and "made under" (only the delivery is recorded);
  "the store is one file" (the live ledger is a directory store; the recording is the single file); "three
  readers" (four are shown); "the same pattern" on Git history; "a new rule" for a new revision; "Now you can
  ask" above an address that answers only from Git history; a drawn line with four hops beside "five hops".
- **The estimate of 79 to 84 in the first draft was the author's and was too high.** As written, the readers
  gave 62 to 72. With their changes made, the author expects the mid-70s; that is untested.

Two things cap the score, and neither is a matter of editing: the use is shown on a small planted task, and the
app runs on Windows with one harness.

## Devpost text

**Name.** Constellate

**Tagline.** The One Harness for your coding agents: one memory they all share, and an Overseer on a
leash, all kept in Relate.

**Inspiration.** I am a dreamer. This time I dreamed a bit big, and almost didn't make it. Every
day I told my coding agents the same things: continue. Apply the practices I like, again. Tell me
where you are. Work the way I asked. Show me why you decided that. They forget, and they work from
assumptions nobody approved. So I built a maker of makers: a harness that drives the coding
harnesses, remembers what I like and how I want things, and keeps the agents working to the end,
only with my permission. With Constellate, you tell it once.

**What it does.** A desktop app, three pillars, each with what works today and what comes next.
- **The One Harness.** It starts your coding agents and watches them work. Today it drives Claude
  Code: sessions with their roles and models, the rules they receive over MCP, every file they
  write and the checks on it. Each session's tool calls are drawn as it works, in Starchart, a
  visual notation for coding agents at work that I hadn't seen before. Click a mark and the chat
  scrolls to that moment; rewind, and the workspace replays from the ledger. Copilot and Codex
  are next.
- **Shared memory, at every level.** Say a rule, a preference or a practice in the chat. The
  session proposes it, and it becomes memory only when you approve it; your words are kept as
  typed. Every later session receives it: for one task, for the workspace, or for you, in your
  own Relate store, which reaches sessions in every workspace. The Memory view shows what is kept
  at each level and who received it, as a list or as the graph. Measured on 8 December: with your
  four items in memory, 4 of 5 runs wrote unit tests and an integration test; without them, 0 of 5.
  All 10 runs loaded Relate: the difference is the tests. Five runs a side is small, and the
  measurement says so.
- **The Overseer, on a leash.** When a session stops with steps of its plan still open, the
  Overseer sends the next step, quotes your practices and asks where the tests are. You give it
  permission once, in Settings, for a workspace or a session, with no limit on messages, revocable,
  each recorded as sent on your behalf. Live on 7, 8 and 9 December: in the walkthrough of 7 December it
  sent seven follow-ups by itself, and on 9 December it kept a new session going on the build that ships (a script
  operated the app and gave the permission, in the owner's words, while the owner was away). When a lot are needed it asks you: it stops when three follow-ups in a row bring no new
  tick, and after every ten, with Continue or Take over (built and tested on 8 December; live run next).
- **The ledger underneath.** Change a rule, and one Cypher query shows every session that
  received only the old one, with the files it wrote and their checks. Select a passing check,
  and a path runs back to the sentence you approved, in five hops; the app shows that Cypher and
  runs it on Relate on a click.

In the walkthrough, Constellate's agents built a small Relate app live: "What can I cook?", its
recipes in a Relate graph, queried with Cypher in the browser.

**How we used Relate.** Relate is the only database.
- Each workspace's ledger is a directory store held open by `relate serve`, reached over Bolt
  from .NET with the Neo4j driver. The mind host is the only writer and writes fixed Cypher with
  parameters; no model sits in the write path.
- Your personal memory is a second Relate store in your home folder, read into every workspace.
- Approved rules exported as a Markdown store, so a rule travels with `git clone`.
- Six single-file `.rl` stores made with `relate clone` and committed to the repository: the
  recorded loop (49 nodes, 66 relationships), the live walkthrough's memory, the build of the
  repository itself, read from Git (2,953 nodes, 11,787 relationships), and the instruction
  history of three public repositories, Relate's own among them.
- Relate's own MCP server, so a judge's agent can query the store with no code of ours.
- Relate's WebAssembly build, so the explorer runs Cypher in the browser, and so do the pages
  Constellate's agents build.

**Constellate on Constellate.** Coding agents built this entry in three weeks under rules
that changed. We read our own Git history into the same shape and asked the product's
questions of it. On 17 November the first harness changed; 233 files were changed only before
that and never since; 115 are code and tests. 584 of 1,102 commits changed only documentation, which made us change our plan. A
lean-delivery rule entered the brief on 29 November, and the share of documentation-only
commits went up after it, from 50% to 58%: the graph shows what was in the brief, not whether
it was followed.

**In other people's repositories.** Agent instructions now live in Git and change; code last
changed while the old words stood stays in the tree. One script reads any such repository into a Relate
store: each heading of `AGENTS.md` or `CLAUDE.md` is a rule, each change of its words a
revision, each commit linked to the words that stood when it was made. No person is stored.
An agent then compared the words with each repository's own files, a second agent tried to
refute every hit, and each survivor is shipped as a quote, a count from a committed query and
the git command that shows what the tree has. One query finds this with no phrase given: two rules of
Relate's own `AGENTS.md` name `relate-core/src/preview.rs`, a file that left the tree on 2 December 2026, and
156 commits were made after that while the rules still named it. The same file lists `lab fs-to-graph`
among the CLI's commands; the CLI's command words have no `lab`, and its own spec says `lab` is
not a command word. 1,162 commits were made while those words stood. It says 8 light
crates where the CI file names 9. In block/goose, the Copilot instructions list
`cargo test --jobs 2` where CI runs `cargo test --locked`. In browser-use we found nothing.
Also in Relate's repository, the Toolchain rule went from Rust 1.88 to 1.99 on 24 November;
1,452 files were last changed while the old words stood, 537 of them among the 2,571 Rust
files in the tree. In block/goose, two instruction files describe the system keyring
differently; 370 commits were made while both texts stood. The counts say what the instruction
files held when files last changed, nothing more.

**Try it.** Open the explorer in a browser, on Relate's own repository:
https://joslat.github.io/Constellate/explore/?repo=relate . Watch the recorded run replay:
https://joslat.github.io/Constellate/explore/#loop . Query a shipped store with one `relate`
line. Point your own agent at it. Run the recorded replay in the desktop app with no key. On
Windows, `pwsh demo/live.ps1 -Workspace <your Git folder>` starts the app live on your own
project with your own Claude Code. The README gives each step, `docs/setup-windows.md` starts
from a clean PC, and Walk along with me (`docs/walkthrough/README.md`) goes from install to the
Overseer at work, with every picture taken from a live run.

**Challenges.** When the build began, on Relate 1.0.1, Relate had no .NET package, so the app
talks Bolt to a `relate serve` child process with the Neo4j driver; Relate's own .NET client
arrived later in November and the app has not moved to it. Relate 1.0.1 rewrote a `.rl` file when it opened
it without `--read-only`, which we learned when a check caught it; 1.5.0 no longer does. Recording what a coding agent was given, without claiming what it did with it, set
the wording of every label on screen.

**What we are proud of.** Telling it once: a practice said in one chat, approved, and received
by every later session, in this workspace and the next. The Overseer keeping the work going, on a
leash. The path from a passing check to the exact sentence a person approved. A store a judge can
open with one command. An entry that says what it does not know.

**What is next.** Copilot and Codex driven live, beside Claude Code. The app's first run on a Mac,
as soon as there is a Mac to build and test on. Lessons as a kind of memory, and memory across
harnesses. The Overseer making good use of your subscriptions, with finer permissions.
Question-shaped tools for agents on top of Relate's MCP server.

**Built with.** Relate by Neo4j (1.0.1 for the app and the stores, 1.5.0 in the browser), Cypher, the Neo4j driver for .NET, .NET 10, C#,
Avalonia, the MCP SDK for C#, PowerShell, `@relate/relate-wasm`.

**Tools statement.** Relate capabilities: Cypher with path patterns, `relate serve` (Bolt and
MCP), directory, Markdown and single-file stores, `relate clone`, unique constraints, vector
search, the WebAssembly build. Third-party: AgentMemory 2.3.1 and AgentEval 1.0.0-rc.2 (the
author's earlier packages, used as published), Avalonia, Skia. AI tools: Claude, Codex and
GitHub Copilot designed and wrote the entry; Claude Code is also the harness the app drives live.
Details: `docs/reuse.md`.

**Links.** Repository: https://github.com/joslat/Constellate . Explorer:
https://joslat.github.io/Constellate/explore/?repo=relate . The recorded run, replayed:
https://joslat.github.io/Constellate/explore/#loop . Video: added by the owner.

## Open before submitting

- The rules page was re-read on 5 December (task R3): a video of at most two minutes or a link
  to a working demo, a public repository with the topic `relate` until 17 December, and the
  five criteria used above. The owner pastes this text and checks the form's fields.
- The explorer and repository links above work only once the repository is public (task S0).
- The desktop app is verified on Windows only. The store queries and the keyless replay pass
  on Windows, Linux and macOS runners. The explorer passes its first-visit checks in Chrome,
  in WebKit (Safari's engine) and in Firefox, on Windows; a real Mac and a phone were not tried.
- A workflow that opens the app on macOS and Linux runners and keeps a screenshot is written
  and can first run after S0.
- The live walkthrough was recorded on 7 December and rehearsed again as a fresh install on
  8 December. The film's take was made on 8 December on the wide screen (W10); its fixes reached
  `main` on 9 December after a full run alone (4,382 passed, 0 failed). The pickup take on that build,
  recorded at 01:51 on 9 December, adds Settings with no limit on messages, a new session the Overseer kept
  going by itself, Open and the page used, and the click to the chat (`tools/submission/Go-Public.ps1` and
  `Switch-Domain.ps1` run S0 and S0b on the owner's go).
- Downloads: the release workflow (`.github/workflows/release.yml`, started by hand) builds the
  Windows, Linux and both Mac downloads with the pinned Relate and the recorded run. Run it after
  S0, then add the release link to "Try it" and "Links" above. Only downloads built by that
  workflow are published.
- After S0b, replace the `joslat.github.io/Constellate` addresses above with
  `https://getconstellate.dev`, and check the old address still reaches the site.
- The desktop app drives Claude Code live today; Copilot and Codex are next. Keep that wording in
  the form.
