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

## When a call is open

A call is closed only by its own recorded return frame: Claude Code's `tool_result` with the same call id. The mind host's
record that it gave a rule names the packet it returned, not the call that asked for it, so it is drawn as a delivery line
from its own record and closes no call; no call names a packet.

Without its return frame, a call is drawn at work (`Working · read_decision since 14:02:09`, the ring, the tool's name) only
while this app runs the process that reported it:

- a session this window launched with Start session…, or a kept chat it continued, until that process's input closes at its
  exit, and only if no later process of the chat was started after the call;
- a role of the checkpoint workflow, which this app also starts, until that role's process has ended (reported by the
  recorder when its run of the process returns, after the process exits and its output drains, and before the bridge,
  cleanup and capture settle; output held open keeps it waiting, at most until the launch deadline);
- and in each case only until the call's turn ends, its session ends, or another process of its session reports.

Any other session (a recording, a ledger another app writes, a hand-over recipient), a session whose process has stopped, and
every session after the app was closed and opened again, shows the neutral line `… · return not reported` with no ring, also at
the live moment and in history. Seen from history, a process this app still runs keeps its earlier open calls at work, still.

## What is drawn

- **Workspace.** While a session has an open call, its hexagon carries a working ring of three arcs and the tool's name
  beside it (`read_decision`; `Write ImportBatch.cs` once the file observation of that same call is recorded; otherwise
  the tool's name). The ring turns once every eight seconds, only while the window follows a live ledger; in history and
  under Less motion it is still, and it is redrawn every 125 ms. When the call's own return frame is recorded, the name fades
  over 600 ms; turning on Less motion during a fade ends it at once. Full detail adds one tick per call off the top of the
  session's stem.
- **Conversation.** One folded line per call: `Read · 14:02:07 · returned 14:02:08`; while open,
  `Working · Read since 14:02:07`; otherwise `… · return not reported`. A live owned session's open call adds that the reply
  is recorded when the turn ends.
- **Timeline.** A small bead under the session's bar at its recorded times, from the call to its own return: filled in the
  harness colour once it returned, hollow while open, dashed when its return was not reported. A bead starts at its call.
  Its span, to its return or, while open, to the latest recorded moment, never passes the session's recorded end (or, while
  the session has none, the latest recorded moment). The limit applies to the span, not to the call's recorded start: a call
  frame recorded after the session's end is drawn at its own recorded time. A bead's minimum width (6 px, 14 px when dashed)
  is drawing geometry, not a recorded time: near the end it is kept by reaching back over the call, so the bead still covers
  its call. Beads that would touch stack in up to four rows. A burst denser than that is drawn as one bracket over its
  recorded span, from its first call to its last return, with its count (`12 calls`), within the same limit and with the
  same minimum width. No bead is moved off its time. The legend names both when tool calls are shown.
- **Tooltip.** Each line's tooltip says what the record holds: the tool's name, its native call id, the type, protocol,
  digest, size and position of each frame, and the time it arrived; and that arguments and output are not recorded.

Nothing on screen says that the agent read, used or followed anything: a call is a call, and a delivery is a rule given.
