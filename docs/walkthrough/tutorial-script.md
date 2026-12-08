# Walk along with me: the tutorial video's script

The voice-over for the tutorial video (plan task WA2), read from [the guide](README.md), section by section. It is
written to be read at about 150 words a minute; each section gives its word count and time. The voice is the
owner's, or an AI voice that the video's description names as one.

Each line is marked with what it plays over:

- `[07]` is the annotated picture `images/07-….png`, held on screen; its callouts appear one at a time as the line
  names them.
- `[rec: build · session 2 at work]` is the recording of the take, `take.mp4`, around that Note of the step log, at
  its own speed unless a speed is given. The recording runs about 29 s ahead of the step log's times
  ([the shot list](shots.md)).
- `[guide: install]` is the guide's own text on screen: the take recorded the app's window only, so there is no
  terminal footage.
- `[legend: the Timeline]` is that table of the guide's legend (part 2) on screen, its rows appearing one at a time as
  the line names them. `[v-window]` is the picture `images/v-window.png`.

Nothing in the walkthrough is shown that the take did not record; the closing shot of the explorer is the public browser explorer. Every line below says what the pictures show: in the take, the first
session proposed two items, because the preference and the practice were already in the owner's personal memory; the
operating script typed the owner's words and pressed the buttons, on the owner's standing instruction.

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

## 2. Install and set up · 123 words · 49 s

- `[guide: install]` You need Windows, PowerShell 7, the .NET 10 SDK, Git, and Claude Code. Each one installs with one
  winget line, listed in the guide.
- `[guide: install]` Check Claude Code with claude dash dash version. Then sign in once: run claude, and type slash
  login. Constellate holds no key of its own. It starts Claude Code with your sign-in.
- `[guide: install]` Clone the repository into a plain folder, not one that OneDrive syncs.
- `[guide: install]` Relate is the only database here, so the first command fetches it: the Relate binary this
  repository pins, checked against its SHA-256. If the checksum differs, it stops.
- `[guide: install]` Then the launcher, pwsh demo slash live dot ps1, with dash Workspace and your folder. It checks the
  tools and Relate, builds the app, and starts it.

## 3. The legend and the views · 139 words · 56 s

- `[legend: Starchart]` Constellate draws in Starchart, a notation made for it. Shape says what. Colour says who:
  Claude Code orange, you white, the Overseer violet.
- `[legend: the Timeline]` On the Timeline, time runs left to right, one lane for each session. A triangle is a
  delivery: what the session was given. A ring is a file it wrote.
- `[legend: the Timeline]` The white ring with a dot is your sentence. Dashed amber is a proposal that waits on you.
  An amber diamond on a lane is the Overseer's message; the ones under it, what was recorded of it.
- `[legend: the header]` In the header, every write runs from the mind host into Relate, and a line names it.
- `[v-window]` Four views: Presence, Workspace, Timeline and Memory. On the right, the Inspector and the Conversation.
- `[v-settings]` And Settings: the Overseer's permission, the display, the run log. Nothing is drawn that was not
  observed.

## 4. A workspace and a session · 93 words · 37 s

- `[04]` A workspace is a Git repository. Ours has one note in it, on how a web page runs Relate.
- `[04]` The app keeps the workspace's ledger in a Relate store inside it. It starts Relate when it opens, and stops it
  when it closes.
- `[05]` Start session opens a form. Where the session goes, the model, and Keep this chat.
- `[05]` Keep this chat lets Claude Code keep its own chat on this computer, so you can resume it after a restart. The
  form says that resuming has not yet been checked with a real session.

## 5. The first implementation, and what to tell Claude · 204 words · 82 s

- `[06]` Here is the brief, as the session received it. What can I cook? One page: tick the ingredients you have, and
  it lists the recipes you can make.
- `[06]` Then four things to keep, each with its kind and its scope.
- `[06]` A rule for this project: it is built with Relate, the recipes live in a Relate graph, queried with Cypher.
- `[06]` A preference of mine: code that follows DRY, KISS and SRP.
- `[06]` A practice of mine: every part gets a unit test, and the whole page an integration test.
- `[06]` And for this task only: one HTML page, plain JavaScript, no build step.
- `[06]` The words matter. Every session is told: when the person states a rule, a preference or a practice, propose
  it, in their own words. So name the kind, and quote your words.
- `[rec: say · session 1 at work, 2x]` The session starts. It gets its own lane. Each tool call appears as it happens,
  and Relate names each write in the header.
- `[09]` It stops. The plan is written, and two proposals wait for you. Two, not four.
- `[22]` Because the preference and the practice were already in my personal memory, kept in an earlier workspace.
  This new workspace gave them to the session, and it said so: only the other two.

## 6. Approve · 109 words · 44 s

- `[10]` Nothing is kept yet. Here is the item for this task: not approved, dashed, in amber, because it waits on you.
- `[11]` At the foot of the Inspector, you type your sentence. Then Approve rule for this task. The button names what
  you approve.
- `[11]` In this recording a script typed my words and pressed the button for me. Normally, you do it yourself.
- `[11]` Your sentence, word for word, becomes the memory. Not the agent's words. Yours. No agent and no model can
  approve.
- `[12]` Relate confirms the write. A pulse runs into the Relate mark, and a line names the store and what was written.
- `[rec: say · press: Approve rule, 2x]` The same for the project rule.

## 7. The memory views · 130 words · 52 s

- `[13]` Memory. Choose a scope, and a layout.
- `[13]` The workspace, as a list: the project rule and the item for this task, approved here. And from my personal
  memory, the practice and the preference, read-only, never written into the repository.
- `[13]` Keep as a personal rule puts an item you approved into your personal memory, for every workspace. That is
  how these two got there.
- `[15]` Personal: a second Relate store, the home store, outside every workspace.
- `[16]` Task: the task, its session, the packets it was given, the file it wrote.
- `[17]` Session: what this session received, and what it made.
- `[18]` Graph: the same memory, as the graph Relate holds. The session, the packets it received, the revision with
  your words.
- `[19]` Mixed: the graph beside its records, so you can read what you select.

## 8. Using it · 98 words · 39 s

- `[20]` A second session. The form continues the open task, so this session gets what was kept for it.
- `[21]` The instruction says: build it step by step, following the plan. Stop after step two.
- `[21]` It reads what is kept, and each read is recorded: four deliveries in one burst. The rule, the task's item,
  the preference, the practice. Nobody repeated them.
- `[21]` A delivery says the session was given those words before it wrote. Not that the model followed them. The app
  says that too.
- `[22]` And in a new workspace, your personal items arrive by themselves, as they did here.

## 9. The Overseer takes over · 271 words · 108 s

- `[24]` Session two will stop with steps left. Normally, you would type: go on, and where are the tests?
- `[24]` Instead, in Settings, give the Overseer permission once, for this workspace.
- `[25]` It is in force, with no limit on messages, and recorded in the workspace's ledger, in Relate. If follow-ups bring no new tick, the Overseer stops and asks you.
- `[26]` The view says so, with Take back beside it.
- `[rec: build · session 2 at work, 4x]` Session two builds step one, then step two, ticks them, and stops.
- `[27]` The Overseer reads the plan. Its draft comes from a fixed template, with no model.
- `[28]` You stopped with steps three, four and five open. Are you done with the plan? Is the code simple, without
  repetition, one job per part? Where are the unit and integration tests? Then the practices it received, quoted.
- `[28]` And it sends it, by itself, under your permission. Message one of five. Nobody pressed anything.
- `[29]` In the chat, the Overseer speaks on your side, in violet. And Claude answers: not done, the tests don't exist
  yet. Then it goes on.
- `[30]` Three follow-ups later, every step is ticked, and the Overseer stops by itself.
- `[30]` It never approves a rule. It never answers a permission prompt. It never touches a session Constellate did
  not start.
- `[31]` Open serves the page from this computer only, after checking it is the version that was recorded.
- `[32]` And there it is: tick what you have, and it lists what you can cook, from a Relate graph in the page.
- `[33]` A third session adds a feature. It is told nothing about tests or style. It receives them anyway, and the
  Overseer keeps it going: four follow-ups.
- `[34]` The new list: the recipes you are one ingredient short of.

## 10. Clicking the picture, and replay · 73 words · 29 s

- `[36]` Every mark can be clicked. With the Conversation tab open, the chat goes to that moment. Here, the Overseer's
  message.
- `[37]` And the whole run is in the ledger, so you can play it back. Go to start: the first recorded moment,
  read-only.
- `[38]` Play. Sessions arrive, items are approved, files are written, and Relate names each write as it replays.
  Space plays and pauses, Home goes to the start, End comes back to live.

## 11. Relate under the hood · 108 words · 43 s

- `[guide: Relate under the hood]` Where does it all live? The ledger is a Relate store in the workspace. The items you
  approve are also Markdown files in the repository, with your sentence as the text. Your personal memory is a second
  Relate store, in your profile.
- `[guide: Relate under the hood]` One process writes, the mind host, with fixed Cypher and parameters. Nothing an
  agent writes becomes a statement.
- `[guide: query 06 and 07]` And this very run ships with the repository, as a Relate store you can query. Ask it what
  is kept at each level, and how the Overseer kept the sessions going.
- `[explorer: in a browser]` No install at all? The explorer runs Relate in your browser, with the Cypher behind every
  picture.

## 12. Close · 37 words · 15 s

- `[01]` You said it once. Every session received it. The Overseer kept them on it, only with your permission. And
  Relate shows who received what.
- `[01]` The guide, with every command, is in the repository. Walk along with me.

## Timing

| Section | Words | Time |
|---|---|---|
| 0. Opening | 43 | 17 s |
| 1. What you get | 87 | 35 s |
| 2. Install and set up | 123 | 49 s |
| 3. The legend and the views | 139 | 56 s |
| 4. A workspace and a session | 93 | 37 s |
| 5. The first implementation | 204 | 82 s |
| 6. Approve | 109 | 44 s |
| 7. The memory views | 130 | 52 s |
| 8. Using it | 98 | 39 s |
| 9. The Overseer takes over | 271 | 108 s |
| 10. Clicking and replay | 73 | 29 s |
| 11. Relate under the hood | 108 | 43 s |
| 12. Close | 37 | 15 s |
| **Total** | **1,515** | **about 10 min** |

Pauses between sections, and footage held without words, add about a minute: the video runs about 11 minutes.
