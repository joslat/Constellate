# Walk along with me: the shot list

One entry for each picture in [the guide](README.md), in the guide's order: where the picture comes from, what is
drawn on it, and its file in `images/`. Every picture but three is a real still or frame of the live take (the two pictures of the page in a browser were taken outside the app's window, and one picture is from the earlier take that evening, each labelled); nothing is drawn that
the take did not record. A step the take has no picture of keeps its place in the guide with the note *No picture of
this step in the 7 December take*, listed at the end.

## The take

Recorded live on 7 December 2026, 21:11 to 21:32 local time, with real Claude Code, on the app built from commit
`3f78f18` (version 1.0.0), in a fresh workspace called `take-8dec-b`. Its files, kept outside the repository in the
video kit, `D:\Constellate\video\sources\live\take-8dec-b\`:

- `take.md`, the step log: every Note of `Walkthrough-Take.ps1`, with its time in seconds from the recording's start,
  and what the screen should show. Read its corrections at the end. Two of its "what the screen shows" lines are the
  script's fixed words, not the take's: session 1 proposed two items, not four, and session 3's instruction was the
  feature alone (the "page showed nothing" line belongs to the earlier take).
- `shots\`, a still of the app's window at every Note, named `<tenths of a second>-<phase>-<slug>.png`. A Note is
  written just before the press it names, so a still named after a press shows the screen before that press. The
  session form is a window of its own and is not in these stills.
- `take.mp4`, the whole recording, 2546 x 1384. It runs about 29 s ahead of the step log: the still `000441` (44.1 s)
  matches `take.mp4` at about 73 s. The session form shows in it for a fraction of a second as it opens, and not
  after: no frame holds it filled in.
- `page-session2-*.png` and `page-session3-*.png`, the served page in a browser, taken outside the app's window.

The earlier take the same evening, `...\take-8dec\`, gives one picture, labelled as from that run.

The ledger of the take is committed as `demo/walkthrough.rl`; queries 05, 06 and 07 in `demo/queries/` read it.

## How the pictures were made

A script outside the repository (`D:\Constellate-scratch\walk-guide\build.py`) crops each still or frame, scales the
full-window ones to 1600 pixels wide, and writes one spec per picture for
[`tools/docs/annotate.mjs`](../../tools/docs/annotate.mjs), which draws the numbered callouts and the band under the
picture: the caption, the key to the numbers, and the source with its time. Frames come from
`ffmpeg -ss <seconds> -i take.mp4 -frames:v 1 <frame>.png`. A picture over 390 KB is saved with 256 colours. Every
result was looked at before it went into `images/`.

## The pictures

Times are the step log's for a still, and the recording's for a frame.

| File | Source | What the callouts name |
|---|---|---|
| `01-overview.png` | still 1191.9 s, finale (`011919`), the Timeline at the end; cropped, 1600 wide | Coding 3's lane; an item you approved; your sentences; files written; the Overseer's follow-ups; deliveries; Relate in the header |
| `04-empty-workspace.png` | still 16.5 s, say (`000165`), before Start session…; top half | the views; the side panel's tabs; Mind host → Relate; Start session… |
| `05-start-a-session.png` | frame 46.3 s, the form as it opened for session 1 | where the session goes; model; review shared rules only; keep this chat; task brief |
| `06-the-brief.png` | still 44.1 s, say · session 1 at work (`000441`), the Inspector | the four things to keep in the brief, and the plan |
| `07-session-at-work.png` | still 44.1 s (`000441`) | Coding 1; its lane; a tool call; your task request; Relate's line in the header |
| `09-proposals-waiting.png` | still 58.4 s, say · session 1 stopped (`000584`) | the banner; Inspect pending input; its reply; PLAN.md; the proposals; the plan; Overseer: human review pending |
| `10-proposal-dashed.png` | still 68.7 s, say · the item for this task selected (`000687`) | the proposal in the Inspector; its mark on the lane; nothing is kept until you approve; From Relate |
| `11-your-words.png` | still 76.3 s, say · before Approve rule for this task (`000763`) | the composer's title; the owner's sentence; the button |
| `12-relate-confirms.png` | frame 107.2 s, a moment after that approval | Relate's line, *revision 1 of task-html-plain-js-no-build approved*; the Relate mark ringed by the pulse; your sentence; *Approved by you* |
| `13-memory-workspace-list.png` | still 138.5 s, memory · the list (`001385`) | scope and layout; the project rule; the item for this task; from your personal memory; sessions given it; Keep as a personal rule… |
| `15-memory-personal.png` | still 174.9 s, memory · Personal (`001749`) | scope; the home store's summary; the workspaces it has seen; the preference; the practice |
| `16-memory-task.png` | still 186.9 s, memory · Task (`001869`) | scope and task; the task; its session and harness; two packets; PLAN.md |
| `17-memory-session.png` | still 198.7 s, memory · Session (`001987`) | scope and session; two packets; PLAN.md |
| `18-memory-graph.png` | still 159.2 s, memory · Graph (`001592`) | Fit graph; Coding 1; a packet; R1 · current; the workspace; the card; the legends |
| `19-memory-mixed.png` | still 148.4 s, memory · Mixed (`001484`) | the graph; Nodes and Relationships; the records; the selection |
| `20-continue-the-open-task.png` | frame 278.9 s, the form as it opened for session 2 | Continue; the note on what this session is given; Instruction for this session |
| `21-four-deliveries.png` | still 279.8 s, build · session 2 at work (`002798`) | Delivery +3 (four, as the ledger lists); its first files; the two approved items; its instruction; Relate's line |
| `22-personal-items-received.png` | still 119.7 s, memory · session 1 did not ask again (`001197`), the Conversation tab | the brief; read_decision twice; *"The preference and practice are already saved…"*; propose_revision twice; its report |
| `24-settings.png` | still 221.9 s, grant · Settings open (`002219`); cropped above the saved-file path | in this workspace; the button; for every workspace; messages per session |
| `25-permission-given.png` | still 230.0 s, grant · after the press (`002300`) | In force · given here · up to 5; Take back; what it does and never does |
| `26-header-take-back.png` | still 237.1 s, grant · Settings closed (`002371`) | the Overseer line; Take back; *The chat is kept*; Settings |
| `27-stopped-with-steps-open.png` | still 286.5 s, build · session 2 stopped (`002865`) | its report; Coding 2; PLAN.md with step 1 ticked; Relate's line, *turn ended* |
| `28-sent-by-itself.png` | still 296.4 s, build · the Overseer sent by itself (`002964`) | authorized under your workspace permission, 1 of 5; the follow-up's words; acknowledged; the amber diamond; its recorded fact |
| `29-overseer-in-the-chat.png` | still 387.5 s, build · by hand, the Overseer's mark clicked (`003875`), the chat | the Overseer's heading; the items quoted; Claude Code's answer; its earlier report |
| `30-every-step-ticked.png` | still 341.1 s, build · every step ticked (`003411`) | its last report; the three follow-ups; their recorded facts; the files |
| `31-open.png` | still 452.4 s, after Open (`004524`, the Note before Go to start) | index.html selected; Open; served from this computer only; the behaviour check |
| `32-the-page.png` | `page-session2-2.png`, the served page after session 2 | the 13 ingredients; four ticked; Pancakes |
| `33-session-3-receives.png` | still 544.6 s, feature · session 3 at work (`005446`) | Delivery +3; its instruction; PLAN.md; Relate's line |
| `34-the-feature.png` | `page-session3-2.png`, the served page after session 3 | Pancakes; Just one ingredient away; Omelette, missing salt |
| `36-click-conversation.png` | still 387.5 s (`003875`) | the mark clicked; the message it reached |
| `37-go-to-start.png` | still 458.2 s, replay · after Go to start (`004582`) | History · read-only; the clock; Play recording; Live; Replay · connected |
| `38-replaying.png` | frame 503 s, during Play recording | Relate's replayed line; Coding 2 arriving; the clock; the scrubber; Live |
| `39-starchart-timeline.png` | still 1191.9 s (`011919`), the lanes at full size | each kind of mark: session, delivery, task request, your sentence, file, Overseer message and its facts, burst, item |
| `42-earlier-take-pending-rule.png` | earlier take, still 1289.7 s, feature · session 3 stopped (`012897`) | the banner with the pending key; Overseer: human review pending; Coding 3 |

## What has no picture

| Place in the guide | Why |
|---|---|
| 02, Relate fetched | A terminal; the take recorded the app's window only. The run log records the same Relate 1.0.1 and SHA-256 |
| 03, the launcher | A terminal, as above |
| The form with the brief typed in | The form shows in the recording only as it opens. Picture 06 shows the brief as the session received it |
| 08, the Workspace view's hexagons | The take opened the Workspace view on its Tasks tab |
| 14, Keep as a personal rule… pressed | Not pressed in the take: the preference and practice were already personal. The button shows in 13 |
| 23, the Inspector on a personal copy | No personal copy was selected in the take |
| 35, a click with the Inspector tab open | Not done in the take; 10 and 31 show the Inspector on a selection |
| 40, Starchart on the Workspace view | The Activity tab was not opened in the take |
| 41, query 05 in a terminal | A terminal; the guide gives the text of queries 06 and 07 on `demo/walkthrough.rl` instead |
