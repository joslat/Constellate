# An agent at work: its tool calls as they happen

Plan W11, design gap 3. The visual language says a running tool is work, and that the hexagon shows the tool's name.

## What is recorded

For a session Constellate starts (Start session…), the recorder keeps each top-level `tool_use` block of Claude Code's
stream as a `ToolCalled` observation and its `tool_result` as `ToolReturned`. Each is a raw native frame
(`{Cli:{...}}`, raw-only, never projected): the tool's name, the call's native id (to pair the return with its call), the
frame's digest, its size, its run and ordinal, and the time it arrived. The call's arguments and its output are never
recorded. A sub-agent's calls (a frame with a `parent_tool_use_id`) and a return for a call that was never reported are
left out, as is any frame larger than the contract admits. The fixed checkpoint workflow already recorded its calls the
same way; nothing about it changed. No contract changed: these record kinds and fields existed for the fixed workflow.

## What is drawn

- **Workspace.** While a session has an open call, its hexagon carries a working ring of three arcs and the tool's name
  beside it (`read_decision`; `Write ImportBatch.cs` once the file observation of that same call is recorded; otherwise
  the tool's name). The ring turns once every eight seconds, only while the window follows a live ledger; in history and
  under Less motion it is still. When the call returns, the name fades over the time the delivery line takes to draw. The
  mind host's own record that it gave a rule to a `read_decision` call closes that call, so the line and the fade start
  in the same frame. Full detail adds one tick per call off the top of the session's stem.
- **Conversation.** One folded line per call: `Read · 14:02:07 · returned 14:02:08`; while open,
  `Working · Read since 14:02:07`; with no recorded return after the turn or the session ended,
  `… · return not reported`. A live owned session's open call adds that the reply is recorded when the turn ends.
- **Timeline.** A small bead under the session's bar, from the call to its return: filled in the harness colour once it
  returned, hollow while open, dashed when its return was not reported. The legend names it when one is shown.

Nothing on screen says that the agent read, used or followed anything: a call is a call, and a delivery is a rule given.
