# Walk along with me: the tutorial video's script

The voice-over for the tutorial video (plan task WA2), read from [the guide](README.md), section by section. It is
written to be read at about 150 words a minute; each section gives its word count and time. The voice is the
owner's, or an AI voice that the video's description names as one.

Each line is marked with what it plays over:

- `[07]` is the annotated picture `images/07-….png`, held on screen; its callouts appear one at a time as the line
  names them.
- `[rec: build · session 2 at work]` is the recording of the take around that Note of the step log, at its own speed
  unless a speed is given.
- `[terminal]` and `[browser]` are the captures named in [the shot list](shots.md).

Nothing is shown that the take did not record. Where the take differs from a line below (a count, a word in the
Overseer's draft), the line changes to match the take.

## 0. Opening · 43 words · 17 s

- `[01]` When did you last tell your coding agent the same thing twice? Your rules, your practices, "go on, and where
  are the tests?"
- `[01]` This is Constellate. You say it once. Every session receives it. And Relate keeps the record of who received
  what.

## 1. What you get · 87 words · 35 s

- `[01]` Four things.
- `[01]` One: the One Harness. Constellate starts your Claude Code sessions, gives each one what holds for the work, and
  records what each one made.
- `[01]` Two: shared memory at every level, kept in Relate. For the workspace, for one task, or for you, across
  workspaces.
- `[01]` Three: the Overseer, on a leash. When a session stops with work left, it sends the follow-up you would have
  typed. Only with your permission.
- `[01]` And four: Starchart, the way the app draws all of this, so you can see it.

## 2. Install and set up · 151 words · 60 s

- `[terminal: winget]` You need Windows, PowerShell 7, the .NET 10 SDK, Git, and Claude Code. Each one installs with one
  winget line, listed in the guide.
- `[terminal: claude --version]` Check Claude Code with claude dash dash version. Then sign in once: run claude, and
  type slash login.
- `[terminal: claude --version]` Constellate holds no key of its own. It starts Claude Code with your sign-in.
- `[terminal: git clone]` Clone the repository into a plain folder, not one that OneDrive syncs.
- `[02]` Relate is the only database here, so the first command fetches it. Get-Relate downloads the Relate binary this
  repository pins, and checks its SHA-256. If the checksum differs, it stops.
- `[03]` Then the launcher. pwsh demo slash live dot ps1, with dash Workspace and your folder. It checks the tools,
  checks Relate again, builds the app, and starts it.
- `[03]` On a Mac, the app is built and tested on GitHub's Mac after the repository goes public. It has not run on a
  Mac yet.

## 3. A workspace and a session · 120 words · 48 s

- `[04]` A workspace is a Git repository. Ours has one note in it, on how a web page runs Relate.
- `[04]` The app keeps the workspace's ledger in a Relate store inside it. It starts Relate when it opens, and stops it
  when it closes.
- `[04]` On the left, four views: Presence, Workspace, Timeline and Memory. On the right, the Inspector and the
  Conversation. In the header, the mind host, writing to Relate.
- `[05]` Start session opens a form. Where the session goes, the model, and Keep this chat.
- `[05]` Keep this chat lets Claude Code keep its own chat on this computer, so you can resume it after a restart. The
  form says that resuming has not yet been checked with a real session.

## 4. The first implementation, and what to tell Claude · 181 words · 72 s

- `[06]` Here is the brief. What can I cook? One page: tick the ingredients you have, and it lists the recipes you can
  make.
- `[06]` Then four things to keep, each with its kind and its scope.
- `[06]` A rule for this project: it is built with Relate, the recipes live in a Relate graph, queried with Cypher.
- `[06]` A preference of mine: code that follows DRY, KISS and SRP.
- `[06]` A practice of mine: every part gets a unit test, and the whole page an integration test.
- `[06]` And for this task only: one HTML page, plain JavaScript, no build step.
- `[06]` The words matter. Every session is told: when the person states a rule, a preference or a practice, propose
  it, in their own words. So name the kind, and quote your words.
- `[rec: say · session 1 at work, 2x]` The session starts. It gets its own lane. Each tool call appears as it happens,
  and Relate confirms each write in the header.
- `[08]` On the Workspace view, the same session is a hexagon. Three arcs turn while a tool runs.
- `[09]` It stops. The plan is written, and four proposals are waiting for you.

## 5. Approve · 101 words · 40 s

- `[10]` Nothing is kept yet. Inspect the proposal: it is dashed, in amber, because it waits on you.
- `[11]` At the foot of the Inspector, you type your sentence. Then Approve preference. The button names what you
  approve, down to "for this task".
- `[11]` Your sentence, word for word, becomes the memory. Not the agent's words. Yours. No agent and no model can
  approve: they have no tool that does.
- `[12]` Relate confirms the write. A pulse runs into the Relate mark, and a line names the store and what was written.
- `[rec: say · the next three approvals, 4x]` The same for the practice, the rule, and the item for this task.

## 6. The memory views · 111 words · 44 s

- `[13]` Memory. Choose a scope, and a layout.
- `[13]` The workspace, as a list. Each item with its kind, its scope, and your words.
- `[14]` Select the preference, and keep it as a personal rule. Now it is yours, in every workspace.
- `[15]` Personal: your own Relate store, outside the workspace. The preference and the practice, and where they came
  from.
- `[16]` Task: the brief, and the one item kept for this task only.
- `[17]` Session: what this session received, and what it made.
- `[18]` Graph: the same memory, as the graph Relate holds. Sessions, the packets they received, the revisions in
  them, your words.
- `[19]` Mixed: the graph beside its records, so you can read what you select.

## 7. Using it · 111 words · 44 s

- `[20]` A second session. The form continues the open task, so this session gets what was kept for it.
- `[20]` The instruction says: build it step by step, following the plan. Stop after step two.
- `[21]` It reads what is kept, and each read is recorded: four delivery lines. The rule, the preference, the
  practice, the task's item. Nobody repeated them.
- `[21]` A delivery says the session was given those words before it wrote. Not that the model followed them. The app
  says that too.
- `[22]` Now a new, empty workspace. Its first session receives your preference and your practice, from your personal
  Relate store.
- `[23]` Marked as yours, read-only, and never written into the new repository.

## 8. The Overseer takes over · 248 words · 99 s

- `[24]` Session two will stop with steps left. Normally, you would type: go on, and where are the tests?
- `[24]` Instead, in Settings, give the Overseer permission once, for this workspace.
- `[25]` It is in force, capped at five messages per session, and recorded in the workspace's ledger, in Relate.
- `[26]` The header says so, with Take back beside it.
- `[rec: build · session 2 at work, 4x]` Session two builds step one, then step two, ticks them, and stops.
- `[27]` The Overseer reads the plan. Its draft comes from a fixed template, with no model: you stopped with steps
  three, four and five open. Are you done? Is it simple, without repetition, one job per part? Where are the unit and
  integration tests? Then it quotes the practices the session received.
- `[28]` And it sends it, by itself, under your permission. Nobody pressed anything.
- `[29]` In the chat, the Overseer speaks on your side, in violet, and says on whose behalf.
- `[30]` It keeps going until every step is ticked, a turn fails, the cap is reached, or you take it back.
- `[30]` It never approves a rule. It never answers a permission prompt. It never touches a session Constellate did
  not start.
- `[31]` Open serves the page from this computer only, after checking it is the version that was recorded.
- `[browser: 32]` And there it is: tick what you have, and it lists what you can cook.
- `[33]` A third session adds a feature. It is told nothing about tests or style. It receives them anyway.
- `[browser: 34]` The new list: the recipes you are one ingredient short of.

## 9. Clicking the picture, and replay · 80 words · 32 s

- `[35]` Every mark can be clicked. On the Inspector tab, a click shows the item: here, Claude Code's exact words.
- `[36]` On the Conversation tab, the chat scrolls to that moment, and the row glows.
- `[37]` And the whole run is in the ledger, so you can play it back. Go to start: the first recorded moment,
  read-only.
- `[rec: replay · press: Play recording]` Play. Sessions arrive, items are proposed and approved, files are written.
  Space plays and pauses, Home goes to the start, End comes back to live.

## 10. Starchart · 102 words · 41 s

- `[39]` Starchart, in one breath. Time runs left to right. Above a session is what it was given. Below it, what it
  made.
- `[39]` A triangle on the lane is a delivery. A ring is a file. A square is a check, with a tick or a cross. The white
  ring with a dot is your sentence. White is yours.
- `[39]` Dashed means not settled: waiting on you, or not reported. Amber means it needs your eye. The amber diamonds
  are the Overseer's messages.
- `[40]` On the Workspace view, sessions are hexagons on a trail, with what they were given above and what they made
  below.

## 11. Relate under the hood · 106 words · 42 s

- `[41]` Where does it all live? The ledger is a Relate store in the workspace. The items you approve are also
  Markdown files in the repository, with your sentence as the text. Your personal memory is a second Relate
  store, in your profile.
- `[41]` One process writes, the mind host, with fixed Cypher and parameters. Nothing an agent writes becomes a
  statement.
- `[terminal: 41]` And you can ask Relate yourself. One saved query: what did each session receive, and from which
  level? Here it is on this walk's ledger.
- `[browser: the explorer]` No install at all? The explorer runs Relate in your browser, on the recorded run, with
  the Cypher behind every picture.

## 12. Close · 37 words · 15 s

- `[01]` You said it once. Every session received it. The Overseer kept them on it, only with your permission. And
  Relate shows who received what.
- `[01]` The guide, with every command, is in the repository. Walk along with me.

## Timing

| Section | Words | Time |
|---|---|---|
| 0. Opening | 43 | 17 s |
| 1. What you get | 87 | 35 s |
| 2. Install and set up | 151 | 60 s |
| 3. A workspace and a session | 120 | 48 s |
| 4. The first implementation | 181 | 72 s |
| 5. Approve | 101 | 40 s |
| 6. The memory views | 111 | 44 s |
| 7. Using it | 111 | 44 s |
| 8. The Overseer takes over | 248 | 99 s |
| 9. Clicking and replay | 80 | 32 s |
| 10. Starchart | 102 | 41 s |
| 11. Relate under the hood | 106 | 42 s |
| 12. Close | 37 | 15 s |
| **Total** | **1,478** | **about 9 min 50 s** |

Pauses between sections, and footage held without words, add about a minute: the video runs about 11 minutes.
