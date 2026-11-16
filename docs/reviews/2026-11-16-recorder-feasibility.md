# Agent Host feasibility spike

Bounded Track C implementation in .worktrees/recorder is ready for independent reviews; not yet
integrated or accepted as the complete recorder. Coordinator decision: proceed with AHP as feasible
for VS Code, preserve hooks/tools as the floor, and require the later live-delivery/latency check.

The fresh BCL-only C# client reads the schema2 local endpoint registry, connects by WebSocket over
a Windows named pipe with the advertised upgrade token, initializes, lists and passively subscribes.
It exposes no model prompt/action/session-creation API. The CLI reports counts and protocol stages,
not transcripts or tokens. The local VS Code source and official
[lifecycle](https://microsoft.github.io/agent-host-protocol/specification/lifecycle.html) and
[subscription](https://microsoft.github.io/agent-host-protocol/specification/subscriptions.html)
specifications were consulted read-only; no reference code was copied, built or run.

Implementation worker commands/results:

```
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore
Passed:17, Failed:0, exit0.
dotnet src/Constellate.Recorder.Ahp/bin/Release/net10.0/Constellate.Recorder.Ahp.dll "C:\Users\josla\AppData\Roaming\Code - Insiders" 0
exit0; EndpointCount2; stale endpoint timed out; live VS Code Insiders negotiated AHP1.1.0;
34 sessions,3 Copilot, no further pages.
```

Earlier passive watch with final argument15: exit0, one chat channel, three retained real turns,
zero new live notifications during idle watch; TranscriptPrinted=false, PromptSent=false.
The retained-turn result establishes real transport/subscription feasibility, not a live arrival
latency result. No model was started or prompted and no user config, reference project or store
was changed by the spike. A stale live-PID endpoint was skipped after a bounded timeout.

Tests cover message fragmentation, reverse-request refusal, cancellation/disconnect, bounded size,
binary-frame rejection, RPC errors/negotiation, stale/malformed discovery and token redaction.
Only Ahp source/tests changed; Hooks is unchanged and no package/project was added.

Correctness reviewer plan_scope_review found raw status/protocol diagnostics could print sensitive
untrusted metadata. Three secret-bearing regressions failed before fixes. Status now requires Int32
and protocol is a canonical numeric version; other values say not reported. Full29 tests passed
afterward; no live probe was repeated. Correctness re-review closed the finding. Independent design
reviewer recorder_design_review inspected all new files, boundaries, cancellation/bounds/privacy and
read-only methods and reported no actionable findings. Both reviews were read-only, without reruns.
Reviewed commit2b12d8b is integrated. Whole-track acceptance remains pending the later live work.

Not run: new live notifications, action-to-SceneEvent normalization, host
ingestion, Git file watcher, hook/installed-helper compatibility, sub-agent/worktree capture,
second harness or macOS/Linux runtime. Those remain required in the later track slices.
