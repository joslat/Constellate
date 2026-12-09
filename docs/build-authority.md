# Constellate build authority

16 November 2026. These are the user's actual decisions for this delivery goal. They supersede
earlier build-approval checkpoints where the instructions conflict. They do not grant an agent
an approval tool inside the Constellate product.

## Contract package approval

The user answered the concrete P1-P9 approval question:

> Approve P1–P9 and proceed

This authorizes applying the reviewed package, updating the protected contract drafts and starting
the recorded-loop tracks. The package's implementation requirements and review findings remain
the baseline; useful additional amendments are covered by the following standing delegation.

## Standing autonomous build delegation

The user then instructed:

> i approve it all and you can take decisions autonomously if they make sense and change the tracks and tasks, modify and remove, replan if needed. please add this to the goal so you do not ask me. also you as an agent are to proceed autonomously not requiring the user. (add this all to the goal)

The coordinator and delegated implementation/reviewer agents must therefore proceed with sensible
build decisions, contract amendments, track/task changes, removal and replanning needed to deliver
the product. Record material choices, evidence, changed scope and verification. Avoid repeated
approval requests for this work. Preserve the checkpoint loop and the user's stated product intent.

The rules that only a person approves a product rule, exact user sentences remain exact, the
ledger has one writer, Relate is the database and screens show only supported observations remain
product requirements. Reference repositories remain read only. Review/fix/re-review and real
integration evidence remain required. External actions still follow applicable authorization and
tool boundaries; this build delegation is not a request to send messages to other people.

## 4 December judge-first replan

On 4 December 2026 the user asked the incoming agent to assess the project and challenge it:

> feel free to replan, re-discuss the implementation and the direction and propose what you think is that we should do. feel free to challenge the previous agent, me and the docs.

The user then stated the goal:

> challenging the plan and also what we are trying to build - the main goal is to win the hackathon and make a shocking entry that wows the neo4j jury

The agent proposed the replan recorded in direction.md (`strategy/direction.md`, in the private strategy folder) and
submission-plan.json (`strategy/submission-plan.json`, in the private strategy folder). The user answered:

> do it!
> 1. yes, replan adopted and cuts adopted - do not delete them just "not now" ok? do you agree?
> 3. publishwith full history is ok,.
> 4. yes, is this better than the previous pitch?

This adopts the phase order of the plan, parks the listed tasks as "not now" without deleting
their code or records, authorizes publishing `main` with its full history, and adopts the pitch
"git blame for the instructions you give your coding agents". The agent read "do it!" as also
accepting its recommendation to build the Git-derived graph and the bring-your-own-agent path.
Task G1 asks the user to confirm the build graph's labels before it is shown to judges.

## 5 December publication and overnight delegation

Asked whether to publish `main` with the owner's commit e-mail address in its history or to
rewrite the history first, the user answered:

> accept

and then:

> i am goin to sleep, please work autonomoustly and take decisions when needed.

The agent published the repository with its full history on 5 December 2026. Under this
delegation it also decides the items the plan had marked for the owner where waiting would
stall the work: the build graph's labels and the reading of rule 4 (task G1), and which
findings lead (task Q2). Each such decision is recorded in `strategy/direction.md` or the plan and
stays open to the owner's correction. Recording the live take, approving the video, submitting
on Devpost and re-reading the Devpost rules remain the owner's.

## 5 December: private until submission

After the repository had been public for about six hours, the user wrote:

> why not make the repository public at the end, right before publishing? otherwise this can inspire other contestants... didnt you think of that? its' basic common sense, right?

and then:

> I propose we make this private until we are about to submit

The agent's publication advice had not weighed that risk. The repository was set to private on
5 December 2026. It becomes public again shortly before submission (task S0 in
submission-plan.json (`strategy/submission-plan.json`, in the private strategy folder)). Until then nothing is pushed to `main` and nothing
that shows the idea is made public. Unpublishing the GitHub Pages site was left to the user: the
agent's command for it was declined and then blocked. The same day the user wrote:

> just take meaningful decisions and go and advance... the best decisions are the ones that make most sense... right? so just go with them

and asked for glow, moving particles and hover explanations in the constellation explorer.

## 5 December: the field, and the change of priority

A separate agent read the Devpost gallery and the public entry repositories on 5 December 2026
(200 projects in the gallery, 324 plausible entry repositories, three prizes) and scored the
field on the official criteria. Its reading: the strongest entries open in a browser tab, report
a finding on real public data, and make a variable-length path the thing that changes the
answer; this entry, finished as planned, sits below them. The agent proposed five changes and
asked three questions. The user answered:

> Yes yes and yes

to all three: run the build-graph tool on outside public repositories, with priority over the
desktop app's build-graph view; download the current Relate release to check the stores against
it; and make the cheap changes (the browser explorer first, a "For judges" table and a
`.env.example`, one variable-length query) in the README pass. The user also asked why the
browser had not been the first path from the start, and wrote:

> Well get to it :)

The 30-point criterion's wording about how easily judges can run and explore an entry was in the
rules all along; the 4 December replan added the browser explorer but ranked it third, behind
the desktop app. From 5 December the order is: the zero-install browser path first, a finding on
outside repositories, then the desktop app. Outside repositories are read as data from bare
clones kept outside this repository; no person's name is stored; only repositories with a clear
permissive licence are used, with attribution.

The same day the user ruled on decoration in the explorer:

> So in short, it has to mean something. We cannot put that there because it does not make sense.

A drawn tree, strings of lights and a star were removed. "Green tree" stays as a colour theme
beside the default "Night sky": marks stay where the data puts them.

## Goal and execution records

The delegated authority is part of [execution-rules.md](execution-rules.md) and the delivery goal.
The [execution tracker](execution-plan.md) records current work and material decisions. Historical
blocked audits describe the earlier absence of approval and must not be used to block work now.

## Progress visibility and interaction scope

The user requested a visual HTML view of tracks, tasks, completed work and next actions, kept
current after every update. The coordinator maintains docs/progress-data.json and the generated
docs/progress.html alongside the narrative tracker; execution rule7 and CI enforce freshness.

The user then clarified:

> there was no request for computer use

Computer use is stopped. Do not initiate desktop/browser UI automation or native UI launches
without an explicit later request. This does not cancel the autonomous repository build or its
automated tests. Native/manual acceptance stays honestly unrun; it is not an approval request.


## Reviewed build publication

On16 November, the user explicitly approved the destination
`https://github.com/joslat/Constellate`, branch `main`, and selected:

> Approve this destination and future reviewed build pushes

This authorizes publishing reviewed Constellate build commits to that established private
repository for integration and cross-platform CI without repeated destination questions.
Preserve the existing secret/transcript/local-artifact exclusions and review requirements.
It does not authorize publishing to another destination or sending messages to other people.

## Local validation and standard-model harness order

On 17 November the user confirmed that GitHub Actions are exhausted for the month and asked
about Claude Code, Codex and GLM/BYOK. After confirming GLM is configured in VS Code chat, the
user explicitly directed:

> but we can use Claude Code as is with a normal model not too advanced to test and with codex with a normal model too

Proceed with ordinary-model Claude Code and Codex qualification using existing logins. Use
Sonnet at low effort and GPT-6.1 Sol at low reasoning effort per run; leave global preferences
unchanged. Complete the first actual checkpoint story on Claude Code. Preserve Copilot and its
failed evidence for later attachment; GLM/BYOK setup is optional. Hosted Actions is not a required
service: equivalent local/native verification is valid, with honest source/OS scope and retained
failures. Required platform execution, actual human approval and fixed dates remain in force.
See the [bounded implementation brief](tracks/C-standard-cli-qualification.md) and
[review record](reviews/2026-11-17-standard-cli-replan.md).

## Model validation approval and spending limit (29 November)

The user explicitly approved the pending attempt and useful subsequent attempts:

> attempt approved and al the others - if not too expensive (<5USD) and it makes full sense.

This supplies trusted approval for useful real-harness/model validation without repeated routine
permission prompts. Root initially conservatively applied a shared total ceiling of US$5 to
remaining paid validation. That interpretation is superseded by the explicit resume below:
the user reaffirmed useful runs under US$5 and native app interaction. Reuse the configured
Bitdeer/GLM BYOK route; no account/credit fallback. Keep per-attempt source/evidence reviews,
actual private-manifest inspection, independent model release, truthful outcomes and all security/
human-composer requirements. Prior closed packets stay closed. Each paid action needs a useful
question and a bounded cost allocation; no unchanged retry solely to seek green evidence.

The goal controller is active after the user's explicit resume. Record measured provider cost
when available, distinguish estimates/reservations, and retain a conservative reservation for
unknown usage. Do not represent a CLI client estimate as a provider-enforced billing guarantee.
## Native real-demo resume and lean authority,29 November

The user explicitly instructed:

> Why are we blocked again? I already approved useful runs under $5 and said you can open the app and click wherever you want. Please continue with the real demo and keep it lean.

This later direct instruction authorizes the real native Windows demo, app launch/clicks and
actual screenshots, superseding the older saved NoGUI restriction for this work. Useful runs
must have an estimate below US$5; the prepared complete four-role estimate is US$3. Preserve
historical estimated spend and unknown provider billing, but do not reuse Root's old shared-total
interpretation to demand another routine approval. No provider-enforced hard billing cap is
claimed. Capture actual outcomes, fix observed wiring issues, run affected checks and obtain
bounded independent reviews; do not repeat unchanged qualification/smoke checks per small fix.
Actual human composer approval remains the user's action. No model or agent approves a rule.

## Current Windows takeover · 2 December 2026

The user directed work on `C:/git/Constellate`, with `I:/git/Constellate` available as a
read-only reference. The user approved computer use and useful real runs or evaluations below
US$5 per attempt, asked for autonomous development, and then explicitly asked to continue
UI/UX improvement. The open D9 round covers the observed narrow-window readability,
recorded attribution, ledger-loss draft visibility and the required read-only Claude settings
display. Keep the original captures, human-only
composer approval, actual five-task repeat, acceptance rubric and fixed dates.

On 3 December the user reiterated standing approval for autonomous project
work. The active Windows desktop-control session ended when the user pressed
Escape. Repository changes, local tests and headless qualification continued
under the same approval. The user later handed the desktop back explicitly
for continued Constellate verification.

On 4 December the user confirmed the cost approval threshold. Ask before
starting any run or evaluation that could reach US$5. Account usage shown
by a harness is a separate observation from the user's spending permission.

## Product priority update · 3 December 2026

The user set the product order to **desktop frame, native Memory Navigator,
then the seven-step workspace lifecycle**. The lifecycle covers creating or
opening a workspace, starting a session from a brief, driving it, receiving
Overseer help, reviewing Timeline, finishing the task and archiving it. The
memory navigator follows the application design: workspace, task, session
and personal scopes, with harness as a filter and as a possible subject in
personal memory.

Keep the already verified checkpoint candidate available for the hackathon.
New product work needs its own observed feature evidence before it can join
the submission. The fixed dates, actual human composer approval and existing
acceptance gates still apply.
[Track tasks D16–D24](tracks/D-workbench-and-lifecycle.md) · [Product lifecycle](what-is-constellate.html#lifecycle) ·
[Knowledge scope design](design/application.md#knowledge-scopes)

## 6 December 2026: after the submission plan, the app

The user, on what to do when the tracker's tasks are finished: "and if all is done, advance the constellate app as
much as possible, yes? [...] the original PLAN, after [the tracker] is fully done (except the submit)." Earlier the
same night: "work autonomously and take the most meaningful decisions without me. I approve it all." and, on the
film's opening, "what is more impactful and will give higher score." Decisions taken under that: the film opens on
Relate's own repository; the findings on instruction files that name what the tree does not have were built and
merged after an independent check; block/goose left the film. Not covered by a general go-ahead, as that night
showed: the owner's screen (the owner was still at the PC), model spend, and anything public.
### 6 December 2026, morning: app work started under that instruction

The owner, on returning: "did you improve the constellate core app as it was designed initially? that is what I
asked you to do once the cosntellate submission plan was done, to keep going". Every task of the submission plan
that does not need the owner was done by then. Decisions taken under the instruction above:

- **Chat resume after restart (D25)** is being built on `lane/chat-resume`: opt-in, off by default, private to
  this machine, the same ledger session, no silent fresh chat. A real restart with a real Claude Code session
  stays the owner's check.
- **The personal mind, first version**, is being built on `lane/personal-mind`, following the design's own words
  (`docs/design/proposal.md`, "Workspace mind and personal mind"; `docs/design/application.md`, "The ladder"): a
  home store at `.constellate/home` in the profile folder, promotion of an approved rule only by the owner in the
  app, the Memory view's Personal scope reading that store. Not in this version, and said on screen: overlay into
  a workspace, delivery to sessions, promotion proposed by the Overseer.
- **A gap list** between the original design and the app is being drawn up, read-only, to choose what follows.
- Each lane has an independent check and reaches `main` only after the full app tests pass, run alone.

## 6 December 2026: the live take by computer control, a third workflow, and relationships for the ledger

The owner, away from the PC: "For the live take, you can do it without me. You don't need me. You can do a
computer control. [...] you can do the live run with computer use and record it. No problem at all. You can even
record the side in text what you are doing on the screen". On a third workflow of two agents for the query that
finds a stale path with no phrase given: "So you can do it." On relationships for the ledger's unlinked nodes:
"You can add relationships. Yes, you can. Sure. If it helps and it makes sense, do it." On the screen: "Feel
free to do computer use."

Decisions taken under these words:

- **The live take** was made on 6 December in the desktop app with the signed-in Claude Code, operated through UI
  Automation by a script. The script entered the sentence in the composer and pressed "Approve rule". This is the
  owner's delegation of the owner's own action, for this take; it is not a change to the product: sessions still
  have no tool that approves, and nothing but the app's window was used. The sentence entered is the one the
  owner approved on 18 November. The film, the README and `docs/reviews/2026-12-06-live-take.md` say who operated
  the app. The owner can replace the approval beat with their own hand at any time.
- **The ledger's schema** gains relationships for proposals, the approval and the recorded event log, on
  `lane/ledger-links`, with an independent check; it reaches `main` only after the full app tests pass alone.
- **The outside importer** learns which file paths a rule's words name, on `lane/named-paths`, so that a query
  finds a path the tree no longer has with no phrase given.
- **A simulated jury** (eight judges named "Sim" and a first name, built from the public professional work of
  the people named as judges) is kept with the video tools on D:, outside this repository, and is used to judge
  each round of the film and the README. Its numbers are reported as they come.

## 6 December 2026, evening: items 1 to 4, the spend, one harness

Proposed: (1) the query behind the path in the app, with the "rule issued before the file was written" line;
(2) a rule that changes twice, recorded live and published as a second store; (3) a session's tool calls shown as
it works; (4) stating or correcting a rule in your own words from Memory, which needs a composer-only contract
operation (narrow version: existing rule keys only). Model spend for item 2, a with-and-without measurement and
one case nobody planted, with a cap of US$5 in all. Copilot and Codex left until after submission.

The owner's words: "1, 2, 3 and 4 - ok for me if they make sense to you. the spend is approved, all good here."
On other harnesses: "claude code is ok so far, no need for other at the moment [...] I would suggest to skip
this at this moment."

Decisions taken under these words: items 1 to 3 are built this week in that order; item 4's contract change is
approved in its narrow form and is built after items 1 to 3, or after submission if they take the time. The
spend cap is US$5 in all, measured by Claude Code's own reported cost; each use stops at its own estimate. No
agent starts Copilot or Codex work before submission.

## 6 December 2026, night: the vision walkthrough first; the web version; decisions

The owner: "this above is super cool and should be our priority and also part of the readme and video script -
add this ASAP to it and give it super RELEVANCE IN THE PLAN and claude artifact for submission!!" The README and the
film show the vision, what works today, the timeline, the architecture, and an accelerated walkthrough of key
moments of "the one (meta)harness (IMPORTANT) and its VISUAL LANGUAGE (IMPORTANT) and the shared memory
(important) at Every LEVEL (important) and the Overseer (IMPORTANT) that does the work that usually you do to
manage the AI - so you don't have to (IMPORTANT)!"

On the web version using the judges' own Claude: "this is a great idea, can you asssign an agent to design it and
build it and see if it works? (and add it to the plan)".

Decisions, the owner's words: "a delivery that comes from my personal mind, how I like to work - yes! we could also
add a project mind decision from the chat : this is to be built with Relate! wording ok, the one harness and
overseer (on a leash) yes - approved!" On spend: "model spend is ok until 5USD do not aks me anymore for anything
below that please."

Taken under these words and the 16 November delegation of contract amendments: the contract may change for (1) a
delivery that comes from the personal mind, marked so; (2) a rule, preference or practice proposed from the chat
for the project or for the person, kept only on the owner's approval; (3) the Overseer sending a drafted follow-up
(the plan's next step, the owner's practices, its questions) to a session Constellate started, once per click or
under a standing permission the owner can revoke, with a cap. Agents still never approve. Model spend up to US$5
needs no further question.

## 6 December 2026, afternoon: the order of work to submission, macOS

The owner: "we build it to support all the use cases in windows, then we polish the app and code to work flawless
in mac, and we use the github macos runners- once it all works we make the repository public [...] we go for
this ASAP: 1. make our demo and walkthrough possible and all working so the demo-basic walkthrough is possible and
works for real, record demo and build the video!! 2. make our windows avalonia ui app to be compatible with mac os
(github macos - can we try to install and run it there? otherwise once this is done and runs we can try this in a
rented mac online! and troubleshoot) - and update the readme and super-visual walkthrough 3. try it. also another
"WIN" is the visual language to reperesnt what the agent is doing!!"

Taken under these words: the walkthrough's builds first (memory from the chat, the Overseer on the plan, the
query behind the path), then each session's calls drawn as it works (W11, brought back from after the
submission), then the recording and the film; macOS readiness as its own lane, built and cross-compiled on
Windows and run on GitHub's macOS runners once the repository is public; a rented Mac only if the runner shows a
problem that logs and screenshots cannot explain.

The owner, on the questions put after that (the public timing for the macOS runner, Wednesday by default; and taking the screen for live tests and the recording, with a heads-up each time): "Ok to all!!"

## 6 December 2026, late: the memory ladder, and a third build at once

After reading where the memory rungs stand against the design (personal and task memory not yet delivered, the
Overseer quoting only workspace items), the owner wrote: "ok, we MUST build this then... and verify it works...
would you implement or design this differently?" The proposal kept the design's overlay and "local beats general",
with one item carrying two labels (kind and scope), no separate session-only memory (a session's memory is its kept
chat and what it received and made), task memory as a scope, and verification by tests plus one Cypher query over
the store at the end of the recorded run. Asked whether to start it as a third workflow beyond the two-workflow cap,
the owner chose "Start it now".

## 7 December 2026, evening: GitHub's main kept equal to main

From 5 to 7 December every backup went to the `work` branch and GitHub's `main` stayed at 5 December (03:41), 263
commits behind, following the rule "Commit locally and back up to the `work` branch. Do not push to `main`". When the
owner learnt this on 7 December they wrote: "oh shit... then we have to merge them ASAP as a top priority!!!". The same
evening GitHub's `main` was fast-forwarded to this `main` (3373713); the repository stays private until S0. From now on
every backup goes to GitHub's `main`; `work` is kept until after the submission, then removed.

## 8 December 2026: an idle limit for an owned session, and a message box that stays

During the fresh-install walkthrough the owner said: "The chat loaded late and at the start it was not loading, and after
there was no chat section where I or you could talk to it." The owner closed the app because "it seemed that it was working
strangely" (findings 9 to 11 of [the take's review](reviews/2026-12-08-fresh-install-take.md)). The first-run fixes
(`lane/first-run`) found why the chat had no place left to talk: every Claude Code process the app starts was stopped three
minutes after it started, however active it was (`OwnedProcessTimeLimit` in `LiveWorkspaceSession.Briefs.cs`), so the chat's
process was gone.

Under the delegation of 16 November (autonomous build decisions, recorded), the lead agent decided on 8 December: an owned
process ends 15 minutes after its last turn ended with no new message, with a hard cap of 2 hours from its start. Both are
settings in a "Sessions" group of the Settings panel, with `CONSTELLATE_SESSION_IDLE_MINUTES` (1 to 240) and
`CONSTELLATE_SESSION_LONGEST_MINUTES` (5 to 720) like the others, and apply to the next session that starts. Either limit is
the process's time limit: the run log and the `process-ended` fact (PE1) name the reason `time-limit`, as before; the run
log's `session/ended` line adds which one (`timeLimit`: `idle` or `longest`). A turn under way is never stopped by the idle
limit. The Conversation keeps its message box for the session shown after the process has ended: Resume and send for a kept
chat, Start session and send (a new session on the same task, with the message as its instruction) otherwise; the button
names what it does, and the words stay in the box until a turn takes them. The contract wording this touches is
[PE2](contract-decisions-chat-always.md). Built on `lane/chat-always`, from `integration/8dec`; it reaches `main` only after
the full app tests pass and an agent that did not write it has checked it.

## 8 December 2026: Start session… while another session idles

On 8 December at 05:20 the lead agent ran the whole walkthrough as a fresh install on `main` (caf75c7), live with real Claude
Code, and found (finding 1 of [that rehearsal](reviews/2026-12-08-rehearsal-merged-build.md); plan task U4): "A new session
cannot start while the previous one idles. U3 made an owned Claude Code process end 15 minutes after its last turn instead of
3 minutes. But the app runs one owned process at a time [...] So for up to 15 minutes after a turn ends, Start session… is
greyed out, nothing says why, and there is no control to end the idle process. The walkthrough (a second session for a new
feature) is blocked."

Under the delegation of 16 November (autonomous build decisions, recorded), the lead agent decided on 8 December: **Start
session… is enabled whenever no turn is running.** If an owned process is idle (its turn ended, it waits for a follow-up), the
Start a session form says so in one line before you press ("Starting this ends Coding 1's idle Claude Code; its chat can be
resumed later.", or, for a chat that was not kept, that its session ends and its task can be continued), and pressing Start
Claude Code first ends that idle process the way the idle limit does, then starts the new one once the first one's exit has
been seen and settled. While a turn is running, a message for it is being saved or waits to be confirmed, or a session is
starting, Start session… stays disabled and the line beside it says why ("Coding 1 is working; you can start another session
when its turn ends."). Never two owned processes at once, never a kept chat lost, never a process ended mid-turn.

How it holds: the process is released only under the lock that admits a message to it, and only while it is idle
(`ClaudeBriefSession.TryRelease`); once released it refuses every message before anything is written to its input, so the
Overseer's send, or yours, is either sent before (and the start is refused, nothing stopped or saved) or refused before it is
saved. A message the ledger already held for a released process would be recorded as ended with it (PE1) for the reason
`stopped`, the existing reason for Constellate stopping a process; no contract changes and no decision record is needed. The
run log's `session/ended` line adds `stoppedForAnother`, and `session/release` names the session released and the one starting.
The chat of the released session says "Its Claude Code was stopped so that another session could start." Built on
`lane/rehearsal-fixes`, from `main`; it reaches `main` only after the full app tests pass and an agent that did not write it has
checked it.

The independent check of the lane (8 December) found that the Start a session form opened with the last session's brief, ready
to start it again, because the draft was let go only when that session's process ended. It is now let go once the session's
start is in the ledger; a start that was refused or failed keeps it. Also from that check: a release that comes after the
2-hour cap has stopped the process, while it is still exiting, is not counted as why it ended (the cap is); the line beside
Start session… says what holds it in each state (a turn, a message or an end request waiting to be confirmed, an end under
way, a chat resuming, and under the Overseer's Keep going or workspace permission what frees it); the Overseer's notice says
the session's Claude Code was stopped so that another session could start, when your Start came first; and at Full detail the
replay heading and breadcrumb use the workspace's name, as the title does.

## 8 December 2026: a session may run its tests

The sessions the app started had Read, Write and Edit and no shell, so they wrote tests they could not run: in the W14
measurement runs 7 and 8 left "run the tests" open (run 8's note says there was no shell), and the rehearsal of the merged
build recorded it as finding 2, the owner's decision. On 8 December the owner decided, in their words: "of course a session
should be able to run its tests and report back".

Built on `lane/run-tests`, from `main`. A coding session (the form Start a session, without **Review shared rules only**) is
offered Claude Code's Bash tool for its tests and nothing else (`ClaudeTestCommands` in `Constellate.Recorder.Hooks`, the one
place the rules are kept). Allowed: exactly `npm test`, `node --test`, `dotnet test`, `pytest` or `python -m pytest`, alone or
followed by plain relative file or folder names, one space or tab apart; a name is letters, digits and `_ . / -`, does not start
with `-` or `/`, and holds no `..`. Everything else is refused without a prompt (`--permission-prompts none`,
`denyInsteadOfPrompting`), in three layers Claude Code runs: a PreToolUse hook (`ClaudeTestCommandHook`, run with the helper the
file hooks already use) that applies that rule to every Bash call; one allow rule per test command; and deny rules for the
readers and shells Claude Code would otherwise let through as read-only with no rule (`ls`, `cat`, `grep -r`, `find`,
`git log`, `whoami`, `date` and the like, which read past the Read deny rules on `.relate` and `.mind`), and for any option, `..`,
or path from `/` or `~` after a test command. Before Bash is offered, the launcher runs the staged hook on `npm test && ls`, which it must refuse, and `npm test`,
which it must admit; if it does not, the session starts without Bash and its chat says *Running tests is off for this session:
the test-command guard did not start.* npm needs `ComSpec` and `dotnet test` needs `ProgramFiles(x86)`, which the launch's
cleared environment did not pass: this session alone now gets them, with `ProgramFiles`. Its standing text says what it may run
in one sentence and asks it to report each run's pass and fail counts. A rule review session, the workflow's roles and a
hand-over recipient get no Bash. A Bash call is recorded and drawn as any tool call is (its name and its frames, never its
command or its output), so a test result is not drawn as a check.

What this does not limit: test code, which the session may have written, can do whatever the person who started the app can,
and there is no sandbox on Windows. It can read, change and delete their files inside the project and outside it, `.mind`,
`.relate`, `.git` and `CLAUDE.md` included, which the session's own file tools may not touch; start other programs; use the
network. The session also writes the files that decide what a test command runs (the `test` script in `package.json`, a
`conftest.py` or `pytest.ini`, a project file), so `npm test` can run any command, a test file it leaves behind runs on the next
`npm test`, and a test can stop the hook for the rest of the session. The rules limit the command line: a guard against
mistakes, not a boundary for a session that means to get round them. What tests change is not recorded: only the session's own
Write and Edit calls become file versions. The session's credentials are kept out of the tests' environment, though a test that
goes looking can still find them: the launch puts neither the mind-host token nor the connection that names the private launch
folder in Claude Code's own environment, and gives both to the bridge by name in that folder's `mcp.json`; the session runs with
`CLAUDE_CODE_SUBPROCESS_ENV_SCRUB=1`, so Claude Code removes a route's `ANTHROPIC_AUTH_TOKEN` from every program it starts. The
folder's path is on Claude Code's command line and the token is in its memory, and a test can read both, as it can Claude Code's
own sign-in file. Each refusal by the hook shows the model the launch folder's path, because Claude Code prints the hook's
command line with it. No contract changes. It reaches `main` only after the full app tests pass and an agent that did not write
it has checked it.

The independent check of the lane (8 December, the real Claude Code 2.1.337 with Haiku) found it not safe as first built: the hook
admitted anything starting with a test command and left joins to Claude Code, which ran a join when every other part was a
read-only command (`npm test && ls`, `npm test | grep -r SECRET .` read `.mind` and `.relate`); an option ran inline code and
wrote outside the checkout (`node --test --import "data:..."`, `--test-reporter-destination=../x`); a hook that was missing,
crashed or timed out let read-only commands run; and the token reached the tests' environment. The exact admission rule, the deny
rules, the launch check of the hook and the scrub above are the fix. Re-run with the same probes, every one was refused: by the
hook, and again by Claude Code's deny rules with the hook crashing (all 21 joins and options), missing or too slow (`ls`,
`grep -r`). `npm test` still ran once and its counts were reported, the tests saw neither token, and Claude Code on a stand-in
route (a local fake of the model endpoint) still authenticated with its own.

A second independent check (8 December) found no code that had to change with the hook running, but the documents claimed too
much. With the hook crashed, missing or slow, Claude Code still ran a test command joined to a command it counts as read-only
(`npm test; whoami`, `&& date`, `&& paste README.md`), such commands alone, and test commands given a path outside the project
(`node --test /d/.../x.test.js`, `node --test ~/x.test.js`, `pytest /d/<dir>`); test code read and changed `.mind` and `.relate`,
wrote `CLAUDE.md` and files outside the checkout, planted a Git hook, read the launch's `mcp.json` with the token through the
connection path in its environment, and found the token in the environment of the Claude Code process above it. The fix: deny
rules for 25 more readers (`whoami` to `sleep`) and for a path from `/` or `~` after each test command; the launch no longer puts
the connection or the token in Claude Code's environment for a session that may run tests (its bridge has both from
`mcp.json`); `=` is no longer a name character, because Git Bash rewrites `x=/d/...` into `x=D:/...`; and the documents say what
Claude Code's own rules refuse without the hook and what they do not, what test code can do, and where a test can still find
the credentials. Re-run with the product's own launch and the stand-in endpoint, the hook crashing: every gap above was refused
and `npm test` still ran; still running were joins to other commands Claude Code counts as read-only (`npm test && nproc`,
`&& arch`, `&& seq 3`, `&& df`, `&& locale`), `nproc` and `seq 3` alone, `node --test $HOME/x.test.js`, and `npm test 2>&1`,
which the documents now allow for. With the hook running, the tests' environment held neither the token nor the connection, nor
any value naming the launch folder, and Claude Code's environment held neither; a stand-in for the bridge, started from the
product's `mcp.json` entry, received both and was reported connected. A test could still read the launch folder's path on Claude
Code's command line, the token in the `mcp.json` there, and the token in Claude Code's memory. With the real Claude Code and
Haiku (`RunTestsRealTests`, US$0.0013), the tests saw neither and the bridge reached the mind host.
