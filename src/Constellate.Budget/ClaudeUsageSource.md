# F5-B1: Claude control-only allowance reader

18 November 2026. Uncommitted component candidate on `track/budget`, based on integrated
`a927e23907409191bb3f5bd9fb06a75ce6b0cbed`. The preceding three F5-A files were first verified
equal to that integrated commit, then preserved in targeted stash
`3e2ebe5575d9c48283a3d671a063aa41c8a0f118`; the branch advanced by fast-forward, without reset.

## Source and launch boundary

The binding is installed Claude Code2.1.327 help and the published
[@anthropic-ai/claude-agent-sdk0.3.327 declarations](https://www.npmjs.com/package/@anthropic-ai/claude-agent-sdk/v/0.3.327).
They declare stream-JSON control requests, initialization account metadata and experimental
`get_usage` with `skip_behaviors:true`. That option skips the seven-day local-transcript scan.
The locally retained help/declarations/version evidence is hashed in the ignored review freeze.
No vendor/reference implementation was copied. The reader does not attest the version of an
arbitrary caller-supplied executable; the later native qualification must pin it explicitly.

`ClaudeUsageReader.ReadOwnedAsync(executable, privateStateDirectory, executablePrefix?, ct)`
accepts absolute executable/private-state paths and an optional trusted launcher prefix. It
creates one unique private cwd and settings file beneath the supplied application-private root.
It never copies credentials, reads credential files or changes global settings. It preserves
vendor-managed authentication and administrator policy. Every launch argument uses ArgumentList,
with no shell. The fixed arguments after any trusted host prefix are:

```text
--print --verbose --input-format stream-json --output-format stream-json
--no-session-persistence --safe-mode --setting-sources "" --settings OWN_PRIVATE_SETTINGS
--tools "" --strict-mcp-config --mcp-config {"mcpServers":{}}
--disable-slash-commands --no-chrome --permission-prompts none
```

The private JSON sets disableAllHooks=true, enabledPlugins={} and autoMemoryEnabled=false.
There is no --bare, prompt, type:user message, model/tool operation, retry, login, reset or
paid-usage route. Only initialize, then one correlated get_usage(skip_behaviors:true), are sent.
Explicit non-first-party/API-key initialization metadata fails acquisition before that usage read;
missing/unavailable subscription limits remain unavailable. Account identity is not retained.

Private disableAllHooks/safe mode do not override managed hooks/plugins. Only an administrator's
managed tier can do that; see [the vendor hook hierarchy](https://code.claude.com/docs/en/hooks#disable-or-remove-hooks).
This follows the recorded F5-C1 decision. The reader requests no inference, but does not promise
hook-free initialization or prove zero vendor-internal activity. Bounded startup/hook metadata is
discarded. Unexpected model/tool/control requests, unsupported frames and nonempty reported
tool/MCP initialization lists fail acquisition. No additional policy-inventory framework is used.

## Literal data and lifecycle

Known nullable rate-limit windows are five_hour, seven_day, seven_day_oauth_apps, seven_day_opus,
seven_day_sonnet and model_scoped. Reported utilization must be finite within0..100; remaining is
its percentage complement. Null stays unknown. ISO reset timestamps require an explicit zone and
stay literal. Counters, unlimited, overage and Copilot permission flags stay null; account scope
and reset-semantic attestation are not manufactured. No session delta, reset balance, stopped/
recovered session, ordinary usage permission or spending authorization follows.

The optional BudgetWindow.DisplayLabel retains bounded literal model_scoped labels, without
asserting a canonical model identity. ModelScopedWindowsReported distinguishes an absent array
from a reported empty array. Missing fixed windows are omitted; a present window with null
utilization/reset retains both nulls. Duplicate model labels are rejected rather than collapsed.

ClaudeExtraUsage keeps is_enabled, monthly_limit, used_credits, utilization and optional currency
separately. Supplied numbers must be finite; no undocumented numeric scale or sentinel meaning
is assigned, including to negative values or utilization over100. No unit conversion or quota
gauge uses those fields. Session/model_usage/behavior contents are not retained; behaviors must
be null after the explicitly skipped scan. Consumed fields require correct original types and
presence. Malformed values, duplicate JSON members, truncated/oversized frames and correlation
errors are rejected without raw source/diagnostic/identity exposure.

The acquisition budget is10seconds, starting before private setup and process launch, with2seconds
for EOF closure before forced termination. Monotonic elapsed-time and cancellation checks guard
launch, control sends and positive result admission. Synchronous OS launch cannot be preempted;
a late return from launch is rejected before control I/O. Completed awaits cannot bypass expiry.
The original Process, exit wait and both pipe tasks remain owned through settlement. Closing
stdin is EOF, not a shutdown protocol acknowledgement. Success requires exit0, successful pipe
completion and no forced termination. Nonzero exit, forced-close and pipe facts remain separate
from availability. Cancellation propagates only after cleanup. Forced tree termination joins the
original tasks; OS settlement may outlast the acquisition budget, and no available result precedes
that settlement. Private state directories remain caller-owned; the reader stores no raw streams.

## Commands and evidence

Runnable command, **not run against Claude/account data in this increment**:

```powershell
dotnet run --project src/Constellate.Budget -c Release --no-build -- --read-claude-usage --executable ABS_NATIVE_PATH --state-directory ABS_PRIVATE_PATH
```

The existing Copilot modes are preserved. The new mode validates its exact arguments, emits only
sanitized typed result JSON plus generic status, and does not expose executable stderr/identity.
Strict Copilot readers/parser/framing and existing tests remain byte-unchanged.

Actual verification, from this isolated worktree:

```powershell
dotnet restore tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj --ignore-failed-sources -p:NuGetAudit=false -m:1
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore -m:1 --logger 'trx;LogFileName=claude-budget-tests-v3.trx' --results-directory .relate/f5-b1 --logger 'console;verbosity=minimal'
dotnet build src/Constellate.Budget/Constellate.Budget.csproj -c Release --no-restore -m:1
```

Restore completed0 using cached dependencies and the package-free controlled fixture. Initial
v1 stopped at three CS0165 compile errors before tests; it is not behavior RED. After declaration
fixes, v2 passed131/0/0. Final v3 passed **133/0/0**, exit0,5seconds (command9.14s):101 retained
cases plus32 new cases. Completed TRX has133 results/definitions/entries, no errors/timeouts or
unexecuted cases. Source hashes match before/after. The component build completed0 with0warnings/
0errors,0.99s. All original commands completed directly without yielded runtime handles.

The tiny .NET controlled child is explicitly not Claude. The outer test project excludes its
sources from its own compile glob and copies its portable build outputs. It checks launch args,
private settings, exact two-message control sequence/skip flag and final stdin EOF. Tests prove
original child absence/pipe settlement on success, nonzero7, malformed/error/correlation/reverse/
duplicate/truncated/oversized frames, late model output, API-key/third-party/missing-profile data,
forced hang and caller cancellation. Parser cases establish literal/null fields, arbitrary model
labels, missing-versus-empty model inventory, ISO resets and separate unscaled extra usage.
Ignored logs/TRX/exits/source manifests are under `.relate/f5-b1/`; restore artifacts retain their
original distinct names under `.relate/f5-a/claude-restore-v1.*`.

Both source audits identified deadline admission and permissive date parsing. Root reproduced
these against the unchanged implementation: focused review-red-v1 returned exit1 with3 failures
and8 passes (late observation admitted; two non-ISO whitespace dates accepted). The narrow fix
moves/guards the budget as described above and uses JsonElement.TryGetDateTimeOffset with an
explicit-zone guard. A positive timestamp case retains fractional ticks and a nonzero offset.
The complete repaired Budget suite review-green-v2 returned exit0:137passed/0failed/0skipped,5s.
This includes the prior133 and four new cases. The original133-pass freeze stays retained.
The new source freeze is captured after this command; no pre-test v2 hash manifest is claimed.
Root is the sole repair writer, and integrated verification will pin sources before/after.

No real Claude CLI/profile/account/quota/auth/model call, Codex reader, App/Host/Relate/Contracts,
native GUI/CUA, external reference build/copy, full-solution or cross-platform acceptance ran.
No reader CLI wiring beyond the single Budget command or provider framework was added. Native
runtime compatibility/actual allowance acquisition remains gated on both final source/evidence
reviews and the coordinator's separate bounded qualification. This is not F5/whole-track or
hand-over acceptance.
