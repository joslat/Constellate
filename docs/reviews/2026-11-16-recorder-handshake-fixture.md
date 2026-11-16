# Recorder fixture handshake coordination

Status: candidatebb130b9cea997e8207213949cd6fd564d91ecde2 closes final independent correctness
and design reviews with no material findings; Root integration is recorded in Git. H9 remains
open pending fresh platform verification. The original Windows scheduling cause is unproven.

## Observed failure

c40be8e WindowsCI43916757476/job133472864054 finishes1256/1/0; macOS/Linux each1257/0/0.
The invalid-chat-provider row of UnprovenOrNonemptyChatCannotBecomeABindingButOnlyItsOwnedSessionIsCleanedUp
cancels during initial Initialize send after2seconds, before the mismatch assertion. The call
stack starts in PipeStream/ManagedWebSocket.SendFrameFallbackAsync, then RPC Send/Request/Initialize
and launcher Initialize. No real harness, source model or mismatched-state assertion runs there.

## Scoped change

The exact one-file14-addition/8-deletion test diff reuses InitializeClientAsync, which prearms
the fake peer's receive and retains/joins both original initialization tasks. Remaining peer
work starts directly through a local async function, before the client verification workflow.
Task.WhenAll retains both originals through completion/fault before Pair disposal. Exact
InvalidDataException, owned creation/close and all mismatch assertions remain; IsClosed is
also asserted.2s creation/operation,500ms shutdown and10s fixture limits remain unchanged.
There is no production, global parallelism, threadpool, retry, sleep or configuration change.

This repairs a concrete fixture coordination/retention gap. The single remote failure does not
prove its scheduling cause; a local pass does not establish remote stability. No generic peer
send/cancellation layer is added without a reproduced need. The reviewed connection retains
its reader beyond operation cancellation; the bounded synthetic receive handles missing followups.

## Commands and results

The observed Windows CI is the failing-before evidence. The owner runs:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~UnprovenOrNonemptyChatCannotBecomeABindingButOnlyItsOwnedSessionIsCleanedUp|FullyQualifiedName~FailedInitializationReplyStillJoinsTheOriginalClientBeforeThePeerCloses" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Focused19/0/0,exit0,203ms test duration/7.112s command wall time; no yielded handle.
Full564/0/0,exit0,59s test duration; original38710 is retained to terminal, with no restart.
Both commands allow builds. Correctness independently repeats the same focused filter with
--no-build --no-restore:19/0/0,exit0,205ms. No source or test is changed after compiled freeze.
Both reviewers recheck immutable clean scope/hash/whitespace atbb130b9; design is source-only.
Frozen SHA256:EDC4BC4493680EC20644D58A7CE0953A1851B1EB93B7CDF56F96FA3D501DC521.

Only the recorder test file changes versus c40be8e. Runtime/build/fixture/demo/CI inputs remain
identical; other full-suite evidence is retained. Root does not rerun unrelated C#suites merely
for this test-only integration; fresh current-source CI runs all11 suites on each platform.
No original-case unchanged rerun, actual model/SDK/auth, browser/native UI, reference or
debugger/probe action or new behavioral test mirroring implementation is introduced. Product UI remains deferred until H9.

Root merges the immutable candidate as33a36ab; the merged test SHA256 matches the freeze.
