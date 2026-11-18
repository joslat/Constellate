# C21: generic task-only Claude recipient

Integrated and accepted on 18 November 2026 after both final audits, current Recorder 167 / Host
140 checks, clean build/authored replay and one actual context/rule receipt qualification with
positive owned cleanup. The donor/task/input are controlled; file tools are off in that native
check and task success is not reported. The component freeze below records the original candidate.

18 November 2026. Uncommitted Recorder-only candidate on `track/handover-recipient`, from accepted
B9 `a70c031e7a7b4be012c84ef782a9a84ae6162b9e`. The prior clean `track/worktree-stop-recorder`
at `4b191547a220f530f0feb19d89ff425feb4c5f27` is preserved, without stash/reset/clean. The accepted
Store and App worktree freezes/stashes and prior native recordings remain untouched.

## Owner API and scope

ClaudeHandoffOptions carries trusted native/dotnet/bridge paths, private parent, selected checkout,
task id, existing StandardCliBinding, a defensive clone of the captured Handoff JSON and trusted
positive-start/observed-exit/canonical-reader/issued-packet delegates. These are application wiring,
never model/transport fields. Production still references Contracts only. The exact issued-packet
oracle is needed because canonical read_decision events contain ids rather than the full returned
Revision; comparing a current head at finish would incorrectly reject a legitimate earlier read.
Root supplies its owner-only HandoffService.ReadIssuedPacketAsync snapshot, with no new store op.

`await ClaudeHandoffRun.PrepareAsync(options, ct)` writes only fresh private configuration. It
starts no CLI or model, invokes no Git operation and changes no selected-checkout file. Root/App
must authorize the same immutable action and consume fresh Git/quiescence admission before
`ExecuteAsync(ct)`. The one original execution task is published behind a small admission gate;
repeated execution calls reuse it, including an uncertain result. They never start another root.
Dispose is idempotent and joins original callbacks, canonical/oracle reads, CLI exit/pipes and
bridge observation before closing resources. Cancel callback failures do not bypass those joins.

The new internal StandardCliLaunch recipient mode retains the existing process/configuration
boundary but uses the selected checkout. It does not initialize an empty Git workspace, copy
source, stage FixtureApi, use a fixed decision key prompt or reuse the checkpoint Fixer policy.
UTF-8 stdin is exactly the task id, without a prefix, newline, BOM, note, goal, rule words or
answer. Generic appended policy instructs read_handover for that task, then current read_decision
for every returned key before continuing the captured goal/note. Sonnet/low is configured; only
an actual reported model is observation. No provider/account/reset/fallback action was added.

The default AllowFileTools=false supplies only the two recipient MCP tools. Explicit trusted
configuration can enable Read/Write/Edit within the selected checkout; no shell, delegation or
proposal/approval/start tool is offered. Vendor permission settings deny outside-directory access
and Git/private/mind/harness configuration writes; reported paths are also checked for containment,
private names and redirects by the protocol. This is trusted native-tool configuration and
observation, not an untrusted-process sandbox. No Artifact, captured file version or task-success
claim follows from a reported file tool. Result.TaskSuccess and FileCapture stay not reported.

## Native and canonical evidence

The bounded stream parser requires an initialized native session and the exact supported MCP
connection/tools. Parent/foreign sessions, unexpected tools, duplicate identities, wrong task or
key, premature rule/file calls, native errors and missing results fail confirmation. Assistant
prose/thinking never supplies a receipt. Known MCP text/structured containers are unwrapped with
duplicate checks; recipient error envelopes fail. A small shared content helper preserves the
existing checkpoint parser's default behavior, verified by its retained regressions.

The observed context must match the captured Handoff, including goal, exact note and Git, the
trusted working directory, reserved contextSourceId and a distinct bounded key list. Each native
rule result is retained as a Packet and independently compared in full with the exact issued
oracle result. Canonical workspace/recipient/harness/receipt/key/revision ids and Applied context
issuance must match too; an immutable prefix cannot change. Later unrelated canonical rule-head
changes do not rewrite the issued result. Zero keys invent no packet or oracle call. Repeated
reads remain observations; the owner chooses distinct key references when confirming HO1.

The actual owned process-start callback completes before stdin. Its returned Applied lifecycle
receipt is checked against task/scope/time and later canonical state. An end callback uses the
original process wait's observed exit time, including after cancellation; disposal alone is not
an observed exit. Caller/owner cancellation is rechecked after callback/canonical/oracle waits
and at final publication. Late success cannot publish ReadsCorrelated/Observation after close.
Known operation failures produce an unconfirmed result; cleanup uncertainty stays distinct.

The adapter never calls ConfirmNativeReads or writes HANDED_TO. Root/App owns authorization,
Git admission, Host confirmation and recipient-before-Host/Store/Relate shutdown. Existing owned
bridge identity/physical-exit facts are retained separately from optional disposal ACK/exit code;
missing facts are not converted into graceful closure or task success. Root owns the C21 Host
delta that negotiates a frozen known normal-four or recipient-two stdio catalogue and supplies
the exact issued-packet oracle. No descriptor field grants extra authority.

## Verification

From this isolated Recorder worktree:

```powershell
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~ClaudeHandoffTests|FullyQualifiedName~StandardCliProtocolTests|FullyQualifiedName~StandardCliRunTests|FullyQualifiedName~StandardCliShutdownTests|FullyQualifiedName~ClaudeFixerRequestTests|FullyQualifiedName~ClaudeCaptureTests|FullyQualifiedName~ClaudeRoleTests' --logger 'trx;LogFileName=c21-affected-v2.trx' --results-directory .relate/c21 --logger 'console;verbosity=minimal'
dotnet build src/Constellate.Recorder.Hooks/Constellate.Recorder.Hooks.csproj -c Release --no-restore -m:1
```

Original 85590 terminated exit 0: **167 passed, 0 failed, 0 skipped**, 15s. This is 36 new C21
cases and 131 retained shared-launch/shutdown/fixer/capture/role/parser regressions. The TRX has
167 results/definitions/entries with no errors/timeouts/unexecuted cases. All nine code/test pins
match before and after; only this new component note follows. Component build completed exit 0,
0 warnings/errors, 0.88s. Logs/TRX/exits/pins remain ignored under `.relate/c21/`.

New coverage includes task-only bytes and selected cwd, no preparation-side launch/init, closed
tool configuration, exact context/goal/note/Git/working directory, empty scope, native ordering/
session/tool/error/missing-fact faults, MCP wrappers/error envelopes, canonical ownership/prefix/
raw/missing receipts, altered full text with identical ids, a later canonical head, contained
file-tool configuration, one original execution, ignored start cancellation and late successful
canonical/oracle reads after cancellation. Handoff-specific execution tests use a controlled .NET
child emitting explicit frames, canned canonical data and controlled bridge facts, not a provider
or actual hand-over. They do not attest physical human input. The legacy pool includes real owned
Relate/Host/stdio paths for its normal/fixed-role scopes; each fixture awaits original disposal.
Root's separate current Host recipient-two/oracle tests and final combined integration are not
claimed as this Recorder run.

Earlier attempts remain: focused-v1 stopped at test-only xUnit analyzer errors. Focused-v2 ended
24 passed/4 failed: the synthetic entrypoint rejected extra native launch flags, preventing the
success/held-read gates; the canned canonical fixture also seeded the same context twice. The
fixture corrections preserve their original outcomes rather than claiming a production RED.
Paired valid controls now precede each canonical-negative mutation. Focused-v3 passed 28/0/0;
affected-v1 passed 167/0/0. The final affected-v2 strengthens wrapper equality to the entire
Packet JSON, with production unchanged. No further model/source scope was added.

No actual Claude/Codex/provider/account/profile/reset/model, native UI/CUA, full Hooks/solution
suite, current authored replay or macOS/Linux qualification ran here. The Root native runner was
read only for API compatibility; it was never built or executed by this owner. The local reference
index is absent; existing repository patterns suffice, with no reference file copy/adaptation.
The accepted Store/App freezes/stashes are untouched. Both final independent Recorder audits,
Root integration/current build/replay and any explicitly released native recipient qualification
remain pending. F6/D7, a working public hand-over sheet and whole-phase acceptance are not claimed.
