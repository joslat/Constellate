# A session can continue the open task

7 December 2026. Taken under the delegation of contract amendments (16 November) to fix finding 6 of
[the live walkthrough of 7 December](reviews/2026-12-07-live-walkthrough.md): every "Start session…" created a new task,
so an item kept "for this task" (W5, [the memory ladder](contract-decisions-memory-ladder.md)) reached only the session
that proposed it. The design's ladder (session, task, workspace, you) needs several sessions on one task. Built on
`lane/continue-task`, from `lane/walkthrough-e2e`; it reaches `main` only after the full app tests pass and an agent that
did not write it has checked it.

## What changes

1. **The form offers where the session goes.** "Start a session" shows "Continue: <the open task's name>" and "New task".
   The open task is, of the tasks the owner wrote, the one whose session started last, while it has no recorded outcome
   and is not archived. Its name is its brief's first line, shortened as the task list shortens it. Continuing is the
   default when there is an open task; a new task otherwise, and "Continue" is shown disabled ("Continue: no open task").
   Both are radio buttons in one group, reachable with Tab. With "Continue" the text box is "Instruction for this
   session"; with "New task" it is the "Task brief", as before.
2. **A continuing session records its own words, not a new brief.** The host records `TaskContinued` before it starts the
   process: `{"Task":{"id":"task:…"},"Session":{"id":"session:…"},"instruction":"…"}`, observed, sessionless, harness
   none, source `host:task-continued:` and a hash of the workspace and the session, owner `constellate-workspace-tasks`
   with the `TaskCreation` capability (the authority of `TaskCreated`: both are the owner's request for work). The store
   keeps it as `TaskContinuation {session, instruction, requested, sequence}` held by the Task (`HAS_CONTINUATION`) and
   leaves the task's `goal` as written. The session is told exactly the instruction.
3. **One task, several sessions.** A task's first session keeps the identity it always had: `session:` and the task's
   identity. A continuing session has its own `session:<uuid>`, named by the continuation. The host's owner name for an
   owned process is now made from the session's identity (`workspace-task:<identity>`); for a first session that is the
   name it always had. The store admits a `SessionStarted` from an owned process only for the task's first session or a
   session a continuation requested, and a requested session only on its own task. Session commands (follow-ups, rule
   deliveries, the Overseer's messages, interrupts) are admitted for a continuing session as for a first one. A kept chat
   is reopened by its task and its own session.
4. **Delivery follows the task.** Nothing changes in `LedgerStatements.Deliverable`: a continuing session `WORKS_ON` the
   task, so it is given the task's items with the workspace's and the personal ones. The Overseer quotes what the session
   received, as before.
5. **The screen shows both.** The Inspector of a continuing session shows the TASK BRIEF and, below it, INSTRUCTION FOR
   THIS SESSION with when it was recorded. The Conversation shows the task brief, then the instruction ("You ·
   instruction for this session", or "Recorded author · …" when this window does not own the session). Reopening the
   workspace and the replay clock show the same.
6. **Numbering is unchanged.** Coding 1, 2, 3 count the starts in the workspace, whatever their task.

## Older stores

Nothing migrates and no store is rewritten. A store written before this change has no `TaskContinued` and every owned
session is its task's first, with the owner name and session identity it always had; it opens and reads as it did, and its
open task can be continued. A kept-chat record of the earlier shape stays valid: a record may now also name another
session on the same task.

## What does not change

- Only the host writes the ledger, with parameterized Cypher; the instruction travels as a parameter.
- No model is in the write path and no agent approves: a continuation is the owner's form action, recorded before the
  session starts, and the session is told the owner's words exactly.
- The checkpoint demo keeps its own task and behaviour: its task is not one the owner wrote, so the form never offers it.

## Not in this change

- Choosing a task other than the open one (an older unfinished task) from the form: the Workspace's task list shows them,
  but the form offers only the open task or a new one.
- Continuing a finished or archived task: the store refuses it (Conflict).
- `demo/queries/05` still names each session's task by the task's brief (`t.goal`); the instruction is on the
  TaskContinuation, `MATCH (t:Task)-[:HAS_CONTINUATION]->(c {session: s.id})`.
