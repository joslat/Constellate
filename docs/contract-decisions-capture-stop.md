# Where a session's file recording stopped

11 December 2026. A contract change the owner approved in chat, for issue 2, after the Overseer and the window learned to say
that a session's file recording had stopped: "what makes most sense to do on 3 timeline mark? I would add it, what do you
think? but make it so it can work with a previous timeline...". Built on `fix/capture-stop-timeline`, from `main`; it
reaches `main` only after the app tests pass and an agent that did not write it has checked it.

## What was missing

The file hook of an owned Claude Code process fails closed: when it refuses a call, the process records no more file
versions. Since the morning of 11 December the window says so while the process runs: a line under the header, a line in the
session's Inspector, a `capture`/`failed` line in the run log, and the Overseer stops instead of drafting from an old plan.
None of it was in the ledger. Once the process ended or the workspace was reopened, nothing showed where recording had
stopped, and a replay of the workspace could not show it either.

## What changes

1. **A new event, `FileCaptureStopped`.** One per process run, said by the session, observed, by Claude Code:
   `{"Capture":{"stage":"validate","timedOut":false,"exception":"InvalidDataException","phase":"pre","tool":"Write","ordinal":17}}`.
   Only `stage` and `timedOut` are required. The stages are the hook's own, plus `hook` (the hook stopped without saying
   where) and `recorder` (the recorder could take no more). `exception` is a type name and never a message. The closed object
   can hold no path, file content, input or message. Its source is `claude-capture-stop:` and the SHA-256 of the run's private
   folder name, made only by `FileCaptureStopEvent.Identity`. It projects with the `Files` capability. The store checks that the
   session exists, keeps the event in order and links it to the session; it writes no other node.
2. **The owned process records it as soon as it sees the stop**, beside the window's notice. If that record fails, nothing
   else changes: the window still says it.
3. **A previous timeline.** When a workspace is reopened, the app reads the earlier run folders of the workspace that are
   still on this machine (at most the newest 512), and records the stop of each run whose hook left `capture.failed` and
   whose stop the ledger does not hold. Its time is the time in the hook's record of why, written since the morning of
   11 December; for an older run, the time the hook wrote its marker, with the stage `hook`. A run folder that is gone leaves
   nothing, and nothing is inferred. This is how the Mac walkthrough's Coding 3 (10 December) gets its mark: reopened with this
   version on that Mac, its run folder still holds the hook's marker.
4. **What the window shows.** The Timeline draws ⊘ in the session's lane, in the warning colour, at the time of the stop,
   with "⊘ file recording stopped" in its legend. Clicking it selects the session: the Inspector says "File recording stopped
   at 00:34:39: the file hook could not record a change. Files the process wrote after this are not in the ledger.", and with
   the Conversation showing, the chat goes to the same line, in its recorded place. The Relate line says
   "Coding 3 · file recording stopped".

## Older ledgers and older apps

A ledger made before this change has no such event and reads exactly as before. An app older than this change does not know
the kind, as for every kind added since v1: a workspace that holds a recorded stop is for this version or a later one.

## Tests

- `FileCaptureStopTests` (contracts): round trip, the capability, the identity, and every way a path, file content or
  message could get in.
- `CaptureStopStoreTests` (store): kept once, linked to its session, refused for a session the ledger does not hold, raw
  without the capability, replayed the same.
- `ClaudeFileCaptureStopsTests` (recorder): the stop as an observation and back; earlier runs found with or without the
  hook's record, other workspaces' runs and mismatched manifests passed over.
- `OverseerPlanTests` (app): the real hook refuses mid-run, the stop is recorded and marked, and a reopen keeps one mark; a
  run folder that holds only an older hook's marker is marked once on reopen.
