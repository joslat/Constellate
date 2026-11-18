# Claude root Stop adapter

Explicit C11 opt-in for the accepted WT2 read-only notification wire. This is separate from the
hook-disabled checkpoint launcher/protocol and the existing subagent observer/outbox.
It neither enrolls a checkout nor issues a Packet/Delivery, reads a rule, approves, queues or resends.

## Trusted setup

The coordinator retains one Host/store/writer owner and supplies its dedicated no-tools/no-event
observer registration with the original native root and applied checkout association. See
[Host Worktree observations](../Constellate.Mind.Host/WorktreeObservations.md).
The separate model/MCP and lifecycle credentials do not enter this hook config.

```csharp
var binding = new ClaudeRootStopHookBinding(
    new Uri(host.Address, "hooks/claude/stop"), nativeRootId, workingDirectory, observerSecret);
var launch = await ClaudeRootStopHookLaunch.PrepareAsync(
    privateProfileParent, dotnetExecutable, hooksAssembly, binding, ct);
```

`ConfigurationPath` is an owner-private version1 config containing the trusted binding.
`SettingsPath` contains only the root Stop command hook. Exec form uses the absolute dotnet
executable and argument vector `Hooks.dll claude-root-stop-hook --config PRIVATEPATH`; no shell
interpolation, credential argument/environment, hook prompt or default user-settings edit.
Command paths containing control characters or provider `${...}` expansion markers are refused.

Use every `IsolationArguments` item on the dedicated launch: empty settings sources, the private
overlay, and empty built-in tools. The coordinator supplies its own explicit strict MCP config
and permitted model tools so the continued root can make its real `read_decision` call. This
adapter supplies no MCP config, model startup, child authorization or inherited approval.
The actual process working directory and `--session-id` must match the binding.

## Intake and response

Native stdin is limited to64KiB, parsed with bounded depth and duplicate rejection including
nested ignored fields. Require event `Stop`, matching `session_id`, the configured real working
directory in `cwd`, and boolean `stop_hook_active`. A child `SubagentStop` is refused. Current
provider extras including `effort` may be ignored; assistant words, transcript paths and ignored
metadata are never persisted or forwarded. Private config is read through the existing protected
DACL/owner/reparse boundary; no native capture journal is created.

One no-redirect/no-proxy HTTP send goes to the configured numeric-loopback `/hooks/claude/stop`
endpoint, with exactly `nativeRootId`, `hook_event_name` and `stop_hook_active`. The Host validates
its physical/live checkout binding. Successful response must be exactly `{}` or
`{"decision":"block","reason":"..."}`. Reject duplicate/extra fields, wrong types, empty reason,
non200 status, oversized response and reason exceeding8192 UTF8 bytes. Recursive callbacks must
receive `{}`; a recursive block is refused. Decoded accepted reason text is preserved exactly.

Only validated JSON is printed to stdout on exit0. Otherwise stdout stays empty and stderr is
fixed `claude_root_stop_unconfirmed`, exit1; native/transport/server errors, secrets and paths
are not echoed. A lost reply or cancellation leaves uncertainty, with no local retry or queue.
An HTTP reply/notification is not Delivery: only the root's later real authenticated read issues
its existing Packet/RECEIVED record, and native correlation remains required.

The helper's input/HTTP observation budget is10s; executable Main has its existing15s cancellation
budget and the settings hook timeout is20s. These are observations, not a claim about the whole
owner cleanup deadline. A qualification controller coordinating held callbacks should hold them
before invoking the helper rather than turning its request into an unbounded queue.

## Verification

Initial mode-missing RED: new two-case CLI normalization/recursion regression builds clean and
fails2/2 because the old command dispatcher returns1 instead of the new mode's0. No fake HTTP
request is made. Results are retained under ignored `.relate/root-stop-adapter/red.*`.

```powershell
dotnet build tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-restore -m:1
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~ClaudeRootStopHookTests|FullyQualifiedName~ClaudeSubagentHookTests' --logger 'console;verbosity=normal'
```

Build0warnings/errors;81/0/0 (42 new RootStop cases plus39 existing SubagentHook cases),2.3140s.
Controlled tests cover exact scope/recursion normalization, duplicate/unknown/bounded JSON,
response UTF8 boundary/privacy, lost replies/cancellation without retry, config privacy and
exec-form arguments, and old CLI error compatibility. Fake HTTP contains no ledger; these cases
prove no extra adapter request/journal, not new actual Host/Store behavior.

Full Hooks verification follows because executable dispatch is shared. Actual provider/native
root callbacks, real MCP replacement receipt correlation, two-root qualification, GUI and new
platform acceptance are not established by these controlled tests.

Pre-cancellation-fix shared-dispatch verification:

```powershell
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 --logger 'console;verbosity=normal' --logger 'trx;LogFileName=full.trx' --results-directory .relate/root-stop-adapter --blame-hang-timeout 5m --blame-hang-dump-type none
```

Original83047 terminal0:249passed,0failed,0skipped,21.0403s. This includes controlled
Git/Host/Relate, owned synthetic CLI/bridge/helper and legacy checkpoint lifetime cases.
All four C# source/test hashes remain equal before/after the run. The native test lease is
released after original terminal. No real provider/native harness/model/GUI was launched.
The final Git freeze normalizes text line endings to repository LF only; no behavior changed.

## Completed-EOF cancellation repair

A controlled response stream can return valid bytes and cancel the caller while returning
completed EOF. The helper now rechecks its linked observation token after the response read,
and the CLI rechecks its caller token immediately before publishing validated JSON. Neither
check replaces the original request or its response disposal; cancellation still produces only
the fixed failure, empty stdout, one request and no resend or journal.

The two new direct-helper/CLI cases failed against the prior code: no cancellation exception
and exit0 respectively. Original34324 terminal1 retained2failed/0passed; its build had0warnings
and0errors,7.08s. Results/source/managed outputs remain under ignored
`.relate/root-stop-eof-cancellation/red.*` and its private evidence subdirectories.

The same Release build and RootStop/Subagent filter above then passed83/0/0 (44 RootStop plus39
legacy Subagent cases),2.1381s, with0build warnings/errors,2.75s. The exact repository-LF C#
source/test bytes were saved before that build and remained equal after terminal. The full249
result above predates this repair; the new whole Hooks inventory is251 and was not rerun here.
No real provider/native harness/model/GUI was launched.
