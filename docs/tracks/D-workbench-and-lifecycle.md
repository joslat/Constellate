# Track D desktop workbench and session lifecycle

The seven lifecycle steps are product work. The verified checkpoint loop remains the baseline for the 4 December freeze and the 10 December submission candidate. The general lifecycle has its own acceptance evidence. [Product overview](../what-is-constellate.html#lifecycle) · [Live checkpoint lifecycle evidence](../reviews/2026-12-03-live-workspace-lifecycle.md)

D16 and D17 passed the bounded Windows verification, including the converging title route and zoom-aware midpoint labels. D18, D19, D20, D22, D23, and D24 passed for the owned Claude Code task route on Windows. D21 remains open for opt-in supervision. [Desktop and Navigator evidence](../reviews/2026-12-03-workbench-header-and-relationship-labels.md#converging-header-and-selected-relationship-labels) · [Workspace switching verification](../reviews/2026-12-03-workspace-entry.md#in-app-workspace-switching) · [Native command verification](../reviews/2026-12-03-claude-session-control-qualification.md#verified-windows-desktop-flow)

## Conversation and Inspector correction

The native Windows replay reproduced the gap. **History Waiting** opened
Conversation and replaced the displayed material with a rule proposal.
The same pane showed selected archived turns, while an owned Claude
follow-up still used a separate dialog. [Design](../design/application.md#conversation-and-inspector)

The first source adjustment now opens the collapsed Inspector from
**History Waiting**. On a native Windows replay of the bundled recording,
it showed the earlier proposal and failed check, with replay read-only.
In that first adjustment, the Conversation tab still used its older presentation.
The live **Approve rule** label uses the existing human composer command.

The first Windows test invocation hit a compiler output lock. The
serialized repeat passed 82 affected cases. A fresh build of the final
routing patch then passed five sidebar and harness-filter tests, including
opening the collapsed Inspector from History Waiting. The native replay
closed with exit 0. No model ran for this routing check.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false --filter 'FullyQualifiedName~SidebarLayoutTests|FullyQualifiedName~HarnessFilterTests'
```

### Verified owned Claude Conversation

On Windows, Claude Code 2.1.334 with Bitdeer GLM-5.3 opened a fresh local
workspace with the US$0.25 client limit. Conversation showed the initial
reply, sent one follow-up inline, and showed `chat-proof.txt` and the
second reply. The file link opened Inspector on the recorded file
version. **Verify checkout file against this version** recorded a matching
digest. Returning to Conversation retained the same thread, both replies,
the file check and the unsent draft. **End Session** recorded exit 0.

A read-only Relate query on a copied snapshot found two exact reply texts
for the same session, one follow-up, one file version, its check and the
observed exit. Neither reply carried composer approval authority. The
snapshot hash stayed identical. The trial used no extra model turn for
the file check. The provider charge was not reported.

The next native launch reopened the same workspace without a model call.
Conversation showed both replies and the file check. Rewinding to event 7
kept the thread selected, showed the first reply, and hid the second reply
and Send. Returning to the latest ledger restored both replies. The app
and owned processes closed cleanly.

Conversation shows final replies captured from the owned process. The
thread is read-only in Presence and replay. It separates task context,
session messages, file evidence and rule approval. Earlier sessions may
have command results without captured reply text. Overseer suggestions use
the current rule evidence, and acknowledged delegated commands are labeled
separately. The scoped grant remains in Inspector. This trial did not
exercise a fresh live Overseer grant or memory saving.

Eleven recorder checks, 53 Windows App cases on the initial chat build,
and 25 focused App cases after review passed. The initial focused rerun
found a missing read-only heading in Presence. The final run restored the
heading and passed that case. The native paid trial preceded the final
Presence and Inspector refinements. The separate native reopen exercised
the same retained replies under the revised thread presentation. Two
independent reviewers checked the source and bounded evidence.

```powershell
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false --filter 'FullyQualifiedName~ClaudeBriefInteractionTests|FullyQualifiedName~ClaudeBriefRunTests'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false --filter 'FullyQualifiedName~OwnedSessionCommandTests|FullyQualifiedName~WindowTests.ContextTabs|FullyQualifiedName~PresenceTests|FullyQualifiedName~OverseerGuidanceTests'
```

The private Windows receipts are under
`D:/Constellate/runs/Constellate-Owned-Conversation-20261204`. `native-proof.json`
records the exact reply texts, command count, file check, observed exit,
and copied snapshot hash. The test workspace and receipt files stay local.

### Conversation and Timeline synchronization

With Conversation open, selecting a file version, check or recorded
session reply in Workspace or Timeline targets the corresponding row in
its thread. A link inside Conversation opens Inspector. Timeline scrubbing,
Play, **Go to start** and **Go to end** move the open thread through the same
event fence. The thread follows its newest visible row during history review.
Less motion brings the row into view immediately. Keyboard focus enlarges
the scrubber thumb, leaving the track unobstructed.

The native Windows check used one real Claude Code turn with Bitdeer
GLM‑5.3 and pinned Relate in a disposable Git folder. Claude wrote
`hello.txt` with the requested contents and replied “Done.” Clicking
the file mark highlighted that row with the live reply box visible.
Rewind hid the later rows and reply input. Play and the end button restored
the recorded reply, and returning to Live restored the composer. The native
run used a US$0.25 client limit. The provider did not report the billed cost.
[Live screenshot and instructions](../walkthrough.html#owned-session)

The 55 focused Windows checks passed. They cover animated scrolling in an
overflowing thread, immediate Less motion navigation, a collapsed panel,
file and check observations sharing an ID, replay fences,
keyboard scrubbing and the existing human approval route. The motion
timing and shared-ID regression use headless App fixtures.

The design review kept the live capture and the overflow test separate.
The correctness review found that a collapsed panel could conceal a
selected check or reply, and that a shared ID could select the wrong
evidence. The final route opens the panel and carries the observation
type through Conversation, Inspector and the Workspace archive filter.

```powershell
dotnet test tests/Constellate.App.Tests -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false -p:CopilotSkipCliDownload=true --filter 'FullyQualifiedName~WindowTests|FullyQualifiedName~SurfaceMotionTests|FullyQualifiedName~OwnedSessionCommandTests|FullyQualifiedName~HarnessFilterTests|FullyQualifiedName~DetailLevelPresentationTests|FullyQualifiedName~LiveLedgerTests'
```

### Windows approval and Inspector regression check

The full Windows App run on `9d2b7b6` passed 699 of 706 cases. Six
approval cases opened the former Conversation path. The remaining case
found that reviewing a pending proposal hid the receipts for the rule in
effect. The corrected Inspector keeps the proposal evidence and current
rule receipts visible at the same clock. Approval stays in Inspector. A
test checks that Conversation rejects a stale approval click and that
returning to Inspector restores the exact draft.

The isolated ledger run passed 18 cases. The combined run after the
Inspector correction passed 25 cases with zero failures or skips. The
original full receipt is retained under `D:/Constellate/runs/Constellate-Windows-Full-App-9d2b7b6-20261204`.
The corrected run is under `D:/Constellate/runs/Constellate-Inspector-Receipts-20261204`.

```powershell
dotnet test tests/Constellate.App.Tests -c Release --no-restore -m:1 -nr:false -p:UseSharedCompilation=false -p:CopilotSkipCliDownload=true --filter 'FullyQualifiedName~DetailLevelPresentationTests|FullyQualifiedName~LiveLedgerTests'
```

| Order | Change | Acceptance |
| --- | --- | --- |
| 1 | Route proposals, file-edit evidence and the Waiting replay moment to Inspector. Name the exact human action **Approve rule**. | The Waiting moment shows the earlier proposal in Inspector. The Composer stays read-only in replay. An owned live approval records the exact human sentence through the existing path. |
| 2 | Put one explicitly opened session in Conversation with its own thread, draft and inline **Send**. Start with owned Claude and reuse D20 request, echo, result and retry handling. Show observed replies, with file and check links back to Inspector and Timeline. | Start a real low-cost owned Claude session, send a follow-up, see its reply and file, inspect the file, then return to the same thread with any unsent draft preserved. Reopen verified recorded messages and rewind without sending. A missing reply shows as unavailable. |
| 3 | Show Overseer suggestions as a third participant in the same thread. A user can review and send the suggestion with the normal reply control. An explicit, revocable permission can let Overseer send one bounded reply to this session. Start with the verified rule-read case. | The thread shows the exact suggestion, who sent it, what was authorized, the evidence and the independent Claude receipt. The grant ends after one use or invalidated evidence. It carries no rule-approval authority. |
| 4 | Offer separate suggestions to save an exact fact, preference or instruction to its proposed memory scope. | The user chooses the scope and confirms the exact wording. Graph and Memory can link back to the source. |

Keep inspected evidence independent of the active chat recipient. The first
real chat test uses one owned Claude session within the US$5 run limit.
Overseer remains suggestion-only unless a user grants the scoped reply.
The judged checkpoint recording keeps its separately pinned acceptance
route until the changed desktop behavior is verified.

## Priorities 1 and 2 · Desktop workbench and Memory Navigator

| Priority and task | Scope and acceptance |
| --- | --- |
| 1 · D16 Desktop frame | Leave a chevron icon at the head of each rail in both states. Collapse the left rail to icons with name and purpose on hover and focus. Minimize and restore the contextual panel, resize it by pointer and keyboard, and restore its last usable width. Preserve the active view, tab, clock, selection and unsent draft. Check ease-in-out motion, Less motion and layout at both Windows sizes. [Main window design](../main-window-design.html) |
| 2 · D17 Memory Navigator | Explore recorded nodes and relationships with Workspace, Task and Session scope, synchronized graph and record selection, zoom, pan, drag return and Graph detail. Selections and filters must follow the selected ledger clock. Report Personal as unavailable until a home Relate store is connected. [Native list and scope baseline](../reviews/2026-12-03-memory-scope-navigator.md) · [Interactive graph design](../memory-navigator.html) |

## Priority 3 · Owned workspace lifecycle

Complete D18 → D19 → D22 → D23 → D24 on one owned Claude Code workspace. Then verify D20 before any D21 operation that sends a reply. Each numbered row is one lifecycle step. The wave column gives the implementation order.

| Step | Task and wave | Current evidence | Next acceptance |
| --- | --- | --- | --- |
| 1. Create a workspace | D18 · Open and switch | The Claude Code live development build can create or reopen a Git workspace and switch among its open windows from Presence. Windows checks verified separate owners and identities, existing history, retained draft and view, and zero Claude starts. [Windows workspace switching](../reviews/2026-12-03-workspace-entry.md#in-app-workspace-switching) | Expand to other harness routes as their ownership qualifies. A persisted workspace registry is separate from the verified chooser. |
| 2. Create and start a session | D19 · Owned brief | **Start session…** sends an exact user brief to an owned Claude Code session. The Windows Bitdeer run wrote the requested file. The task, session, reported model and end reopened from the same Relate ledger. [Owned session verification](../reviews/2026-12-03-owned-brief-task-receipt.md#owned-claude-code-launch-on-windows) | Qualify additional model and harness routes. Follow-up and interrupt belong to D20. |
| 3. Manage and drive it | D20 · Session control | **Interrupt turn** and **Follow up…** worked on the same owned Claude Code process in the Windows App. Timeline and Inspector show the request, acknowledgement and result independently. Native close and reopen retained all 12 receipts. [Native command verification](../reviews/2026-12-03-claude-session-control-qualification.md#verified-windows-desktop-flow) | [D25](#continue-a-reopened-session) covers replying in that same chat after an app restart. Qualify commands on other harnesses as their capabilities are verified. |
| 4. Let the Overseer manage it | D21 · Opt-in supervision | The session Inspector offers an editable suggestion or one authorized rule check in a verified rule-review-only Claude session. Real Claude and Relate recorded the exact rule issuance and outcome. Windows exercised the permission preview and keyboard Cancel. [Rule-check evidence](../reviews/2026-12-03-overseer-rule-read.md) | Run the complete walkthrough with actual human consent and rule approval at the proper points. Expand beyond the scoped rule check and supported harness. |
| 5. See what happened in Timeline | D22 · History | A native Windows run showed a rule delivery, Claude-written file and matching digest on the same Timeline and Memory clock. Rewind showed the task before the session started. Clean native close and reopen retained all eight receipt identities. [D22 evidence](../reviews/2026-12-03-owned-task-evidence.md#native-close-and-reopen) | Extend the route as other harness observations qualify. |
| 6. Finish it | D23 · Finish and end | **Finish Task** saved an exact outcome and three linked evidence items, retained through reopen. **End Session** recorded a separate request and observed exit for a real owned Claude process. Both events reopened. [Windows verification](../reviews/2026-12-03-owned-task-finish-and-end.md) | Extend Finish and End as additional harness ownership is qualified. |
| 7. Archive it | D24 · Archive and reopen | **Archive Task** moves a finished task to the Workspace Archive list. Its read-only evidence remains accessible, including the session and rule packet. **Restore Task** returns it to Tasks. Reopen retained both transitions and all prior receipts. [Windows verification](../reviews/2026-12-03-task-archive-and-restart-recovery.md) | Add whole-workspace archive and reviewed portable export. |

### Continue a reopened session

D25 is the next owned-session lifecycle feature after freeze. Reopen the
workspace, select the saved session in Conversation, and choose **Resume
session** beneath its messages when Claude's saved context is available.
Claude Code resumes inside Constellate. The same thread opens its usual
reply box when Claude confirms it is ready. New turns and their evidence
follow the thread in Timeline.

Closing Constellate leaves a saved, opted-in conversation eligible to
resume. **End Session** ends the conversation and keeps its history available.
Reopening a workspace loads its history immediately and waits for the
user to choose **Resume session** before launching Claude.

Today the workspace restores its recorded conversation and evidence. The
current launcher uses `--no-session-persistence` and cleans its private
run directory. On 4 December, `claude --help` on 2.1.336 listed resume by
session ID and stated that `--no-session-persistence` disables resume.
[Claude Code CLI reference](https://code.claude.com/docs/en/cli-reference#cli-flags)

Qualify opt-in private harness retention. Tie the retained native session
to the exact workspace, checkout and owned run. Resume with fresh
process ownership and scoped tool registration. Preserve the earlier
exit and record the new process boundaries on the same thread. In a real
Windows acceptance run, close the app, reopen the workspace and verify that
Claude recalls context from the earlier conversation without repeating it
in the new prompt. Confirm the reply and any new evidence at the live
Timeline clock. With two sessions in the same workspace, confirm that
resume picks the one selected. Verify that reopening alone launches no
harness and that an explicitly ended session offers history for review.
If Claude's saved context is unavailable,
explain why in the thread and offer **Start new session** with evidence
the user chooses. Archive and replay remain read-only. Reopen leaves
recorded requests and pending approvals visible. The next message requires
an explicit **Send**.

### Built on 6 December, on branch `lane/chat-resume`

Until 8 December, no real Claude Code session had resumed through this code (see the update below). The tests use a controlled stand-in for the Claude Code
process. The real restart and the context check described above are still open. Until that run is done, the screen
states nothing that only a real session could show: each sentence says what Constellate did or observed.

**Update, 8 December.** A real Claude Code 2.1.337 session (Haiku) has resumed through this code, headless, in
`ChatResumeRealTests` (opt-in, `CONSTELLATE_REAL_CLAUDE=1`): after the workspace was closed and opened again in the
test process, **Resume session** continued the same native session on the same ledger session, and the chat answered
with a codeword it had been told only in its earlier turn; a control session on a new task could not. The opt-in's note now says
that, with its date, in place of the sentence below. See [the review](../reviews/2026-12-08-chat-resume-real.md).

- **Opt-in.** The **Start a session** form has a second checkbox, off by default: "Keep this chat so it can be continued
  after a restart". With it the launcher leaves out `--no-session-persistence`. Without it the launch arguments are
  unchanged. The note beneath it says what the option does and ends with "Continuing a kept chat has not yet been
  verified with a real Claude Code session." Remove that sentence when the real restart run has been done.
- **Private record.** When Claude Code reports its native session id, the app writes one file under its run root, in
  `resumable-chats`: the workspace, the ledger session and task, the harness, the native session id, the checkout, the
  model, the tool scope, the observed exit of the chat's last process, whether the cleanup of that process was confirmed,
  and whether Claude Code refused to continue the chat. It holds no message and no credential, and it is refused if the
  run root lies inside the repository. It is deleted only when the ledger holds the session's end.
- **Resume.** A kept chat that is open in the ledger and has no running process shows **Resume session** in its Inspector
  and beneath its recorded messages. Resuming starts Claude Code with `--resume` and the saved id, on the same ledger
  session, with a fresh credential. The ledger gets no second session and no second start. Reopening alone starts nothing.
- **Decision: a kept chat has no ledger end until it is ended.** The ledger takes no command on an ended session, and a
  session can start only once. So for a kept chat the exit of a process is not recorded as `SessionEnded` when the app
  closes or the launcher's time bound stops it. The exit is held in the private record. **End Session**, with or without a
  running process, records the owner's request and then that exit. This differs from "preserve the earlier exit and record
  the new process boundaries on the same thread": the ledger has no event for a process boundary inside one session, and
  adding one would change a contract. The continued process is visible in the ledger as CLI frames with a new run id.
  While the chat is open and no process runs for it, its Inspector shows the held exit: "Last Claude Code process exited
  … The chat is kept, so the ledger records no end."
- **Decision: an exit whose cleanup is unconfirmed never becomes a session end.** The contract for `SessionEnded` with
  origin `owned-cli-exit` requires that the process, its streams and its bridge have settled. When the launcher cannot
  confirm that, for a kept chat as for every owned session, the ledger gets no end. The private record is kept and holds
  what was seen: the exit time and code, marked as unsettled. The Inspector says "Last Claude Code process exited … with
  code … Its cleanup is unconfirmed, so the ledger records no end." and "End Session is not offered here: no confirmed
  exit of this chat's last Claude Code process is held." If the chat is still offered, **Resume session** starts a new
  process, and its settled exit can end the chat. A chat that was refused, or that was asked to end, with only an
  unsettled exit stays open in the ledger, as an owned session without the opt-in does in the same case, and its task
  cannot be archived. Recording that exit as the end would need a change to the contract, which is the owner's.
- **Not established: when real Claude Code starts its bridge.** The launcher confirms cleanup only when it has seen the
  session's MCP bridge start and close. The stand-in starts its bridge with the first message of a process, and before a
  refusal unless a test asks otherwise. Whether real Claude Code starts the bridge before it refuses a resume, or before
  the first message of a continued process, is not known. If it does not, a refusal, **End Session** right after
  **Resume session**, and closing the app right after **Resume session** all end with unconfirmed cleanup: the app
  starts no further owned session in that run and reports unconfirmed cleanup when it closes. Tests cover these three
  cases with the stand-in.
- **Decision: a continued process numbers its frames after the session's earlier ones.** Each Claude Code process counts
  its output frames from one, and the ledger ties a command to its echo and its result by frame ordinal within the
  session. Without this, the second message after a restart reused an ordinal of the first process and the ledger refused
  its echo. So at resume the app takes the highest frame ordinal the ledger holds for the session and the launcher adds it
  to every frame ordinal of the continued process. No contract and no store rule changed. Sessions without the opt-in
  have one process and are numbered as before.
- **Refusal.** If the continued process ends, or reports another native session, before it reports the saved one, the
  thread says "Claude Code did not resume this chat." and then what was observed. For an exit: "Claude Code exited with
  code … before it reported the saved session. Constellate started nothing in its place." For another session: "Claude
  Code opened a different session than the saved one. Your message had already been sent to it. Constellate stopped that
  process and recorded none of its reply." When no message had been written to that process, the cause ends instead
  with "Constellate stopped that process." Nothing says that no new chat was started: Claude Code did open one. When cleanup is confirmed the exit closes
  the ledger session and the record is removed. When it is not, the thread adds "The end of this session is not
  confirmed, so the ledger records none.", the record is kept and marked refused, and the chat is not offered again,
  also after a restart. Any exit before the first report counts as a refusal, so a failure that might pass, such as no
  sign-in, also ends the chat. Whether such an exit should leave the chat offered is open for the owner.
- **Continuations are marked from the ledger.** The thread line "Claude Code was started again here to continue this
  chat. …" is placed where the session's CLI frames change to another run id, so an earlier continuation is still marked
  after the app is closed and opened again. A continuation that has recorded no frame yet is marked for the current run.
- **One change outside the opt-in.** Conversation shows "Session closed. End requested … The recorded conversation is
  kept." for every session that has an end request and an end, also one started without the opt-in, and also in a
  recording and in the archive. The line is read from the ledger. The recorded story holds no end request, so it is
  unaffected.
- **A resume that fails before any process reports.** For example the checkout no longer names the workspace. The thread
  says "Resume did not complete. Whether Claude Code started is not reported. Resume session can be tried again." It
  marks no continuation, the ledger and the record are unchanged, and the chat is still offered.
- **Limit.** A chat whose last message has no recorded result cannot take another turn, because the ledger refuses a
  follow-up while one is unsettled. The thread says so. It can still be ended.

## Coding tools and VS Code attachment

Constellate starts its own Claude Code CLI session. That route offers file
tools and the Constellate MCP bridge. The Windows account launcher can use
the signed-in Claude Code account with Sonnet or Haiku. Its current tool
policy omits shell commands and loads only the supplied MCP configuration.
[Claude account walkthrough](../walkthrough.html#claude-account) ·
[Verified first-party follow-up and recall on the Windows App](../reviews/2026-12-03-claude-owned-settings.md#follow-up-and-recall-in-the-signed-in-haiku-conversation)

The corrected `bbeb34f` Windows package captured one real Sonnet Write
and showed the recorded file in Conversation. The same workspace reopened
without a model call and verified the file against its recorded digest.
The later `d8d45a0` Windows package opened the exact retained version in
Inspector despite a changed file in the copied checkout. A fresh
signed-in Sonnet session wrote a file, showed its exact captured source,
passed the digest check and exited 0. The finished archive reopened with
the original session, file and check links.
[Signed-in Sonnet evidence](../reviews/2026-12-03-claude-owned-settings.md#signed-in-sonnet-file-capture-on-windows)
· [Live lifecycle evidence](../reviews/2026-12-03-live-session-through-archive.md#signed-in-sonnet-file-through-archive-on-windows)

The next coding capability is a workspace-bound command route for an
owned session. A first acceptance case should edit a real test fixture,
run its build and tests, and show the command, output and exit status in
Conversation and Timeline. An embedded terminal can follow as its own UI
decision. Workspace tool settings should show which skills and MCP servers
are available to the selected harness, where they came from, and what the
session is allowed to use.

Agent Host Protocol supports a different entry point. Attaching to a
VS Code-owned session would use the tools and permissions provided by
that host. The read-only diagnostic now also subscribes to an existing
Claude chat. The local host advertises eight Claude models, including
an Opus entry. Opening a retained VS Code turn in Conversation is an
attachment checkpoint. A usable shared-session workflow also needs to
send a reply, surface an actionable approval and show the resulting
command receipt in both clients. For everyday coding, the owned session
build-and-test case above gives us an end-to-end target without requiring
that VS Code attachment first.
[Windows Claude AHP diagnostic](../reviews/2026-11-16-recorder-feasibility.md#4-december-read-only-claude-session-in-vs-code-insiders)

## Ownership and verification

- **D19 contract decision, 3 December.** The owned app captures the user's brief as `TaskCreated` before attempting the harness launch. The mind host persists the task and its workspace relationship. `SessionStarted` attaches a positively observed process to that task using the existing `WORKS_ON` relationship. This keeps workspace identity, receipt retries and the user's exact brief available for Timeline, Finish and Archive. The new event has its own host authority, leaving the replay bootstrap and composer approval paths intact. [Ledger contract](../../src/Constellate.Contracts/Ledger.md#user-created-workspace-tasks)
- **D22 contract decision, 3 December.** Reuse `PRODUCED` for verified Claude Write/Edit file versions. An explicit `file-digest` check compares a measured checkout digest with that exact recorded version and uses `CHECKED_AGAINST`. Preserve checkpoint recovery as a distinct check and require real file-boundary evidence before displaying a produced version. [Ledger contract](../../src/Constellate.Contracts/Ledger.md#fixed-loop-payload-schemas)
- **D23 contract decision, 3 December.** Record `TaskFinished` with the exact human outcome and any selected evidence belonging to the task. Record `SessionEndRequested` before signalling the owned process and wait for the independent `SessionEnded` receipt. Rewind presents each event at its recorded time. [Ledger contract](../../src/Constellate.Contracts/Ledger.md#user-created-workspace-tasks)
- **D24 contract decision, 3 December.** Archive and restore change the state of a finished task. Archiving requires recorded exits for its linked sessions. The transaction compares the previous archive action and retains the task, outcome, and evidence. Dedicated Workspace lists keep archived tasks available for inspection and explicit restore. [Ledger contract](../../src/Constellate.Contracts/Ledger.md#user-created-workspace-tasks)
- **D20 contract decision, 3 December.** Persist an explicit follow-up or interrupt request before dispatch. A scoped native observation records a correlated input echo, control reply or result. A follow-up owns its result. An interrupt links to its target and carries its own control reply. Recorded history cannot send a command. [Ledger contract](../../src/Constellate.Contracts/Ledger.md#owned-session-commands) · [Reviewed decision](../reviews/2026-12-03-claude-session-control-qualification.md#reviewed-command-contract)
- **D21 implementation order, 3 December.** Start with selected-clock observation and editable suggestions. For the first automatic reply, use an explicit grant for one active owned session and the approved rule it should review. Verify a read-only harness capability for that turn and bind the original request, permission and current revision before dispatch. A matching input echo confirms receipt. A new delivery of the exact revision can confirm the requested rule read. Keep each fact distinct from task completion, rule approval and process exit.
- **D21 scoped rule check, 3 December.** **Review shared rules only** launches the original owned Claude session with no built-in file tools, disabled project hooks, and a private Constellate bridge that offers only `read_decision`. The observed native initialization must confirm that tool and connection. One explicit permission binds the selected session, original initialization, earlier packet and exact human-approved revision. Before admission the operator can revoke it or leave the live selection. After admission the existing command protocol records the echo and result. The writer permits one read after that echo and only while the authorized revision is the current, deliverable head. It writes the command ID on the resulting packet receipt. A changed head or retracted revision makes the read unavailable. Manual coding sessions retain the editable suggestion.
- **D** owns the App, interaction and end-to-end evidence. **A** owns Relate persistence, snapshots and archive readback. **B** owns ledger writes, command admission and task and session state. **C** owns supported harness launch, observations, follow-up and interrupt receipts. **F** owns budget and hand-over policy. **G** owns Memory indexing and future Personal and cross-project memory.
- Read recorded state through the selected workspace and clock. The mind host owns writes. The human composer remains the only rule approval route. Record unknown or unconfirmed facts without inferring success from a command request or a process exit.
- Start with affected local checks and a recorded Windows replay. Use one useful owned live run for boundary evidence only when needed, within the user-approved US$5 per run or evaluation. Track the current task, selected route, output, spend basis and unverified cases in the review record. The existing human, freeze, release and portable acceptance gates retain their recorded status.
