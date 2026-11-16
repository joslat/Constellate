# Initial H replay launcher and integration close

Implementation32d8227 is integrated in421dc3c. demo/replay.ps1 acquires the pinned native
Relate binary, then launches D's owned, isolated replay. Arguments are passed separately;
installer and app errors stop the command. It defaults to Waiting and supports Impact/Passing.
This is an initial H slice, not release packaging or whole-track acceptance.

Independent read-only reviewer plan_scope_review found no material concerns in argument/path
handling, error propagation, environment scope or isolation. The installer changes only the
binary-path variable; the launcher uses .relate/replay and opens no live store or shared mind.
Independent design reviewer contract_tool_review also found no material concerns: acquisition
and lifetime stay with their existing owners, and the script duplicates neither hash knowledge
nor store/protocol logic. Both rounds close this initial slice; whole H acceptance remains due.

Ran in both H's worktree and integrated root checkout:

```powershell
./demo/replay.ps1 -Verify -Moment Passing
```

Both exited0. Root output: Origin="Authored design preview", ObservationBases=["Inferred"],
21 committed/applied events, checkpoint-r2 HEAD, only chat1 stale on checkpoint-r1,
r2-17-before passed/24 rows/no missing rows, and one provenance path back to the exact sentence:
"The importer must save each row and its checkpoint together."
DataPath was .relate/replay/run-d604c2c163f147e68a58143e0e6ca286/store; UiInitialized=false;
shared-mind export was disabled. Owned PID58720 was confirmed absent after exit. In the H
worktree the equivalent PID64924 was also confirmed stopped.

The output explicitly states that this command replays authored checks and executes no harness
or recovery test. Actual process recovery and HTTP/MCP/Relate checks ran separately in the
243-test integrated suite (0 failed/skipped); F/G still have scaffold tests. Mockups remain
labelled design previews. README commands/data/status were updated by the integration coordinator.

Not run: native desktop visual acceptance, new-person/clean-machine run, macOS/Linux, remote CI,
self-contained packaging, snapshot clone, live/frozen recording, video or submission. No whole
track or delivery-goal completion is claimed. Dates and cut order are unchanged.
