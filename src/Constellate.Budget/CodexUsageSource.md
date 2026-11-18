# F5-B2: Codex allowance through a verified local control boundary

18 November 2026. Candidate based on `bc858d73a8c44ce7ab4ecb5dd0773dadba3a006f`, `track/budget`.
The nine accepted Claude files matched that integrated commit before targeted preservation in
stash `63c86d0e125f9ab7bdb2f63d18d013f737dda5a6` and a fast-forward. Earlier F5-A stash
`3e2ebe5575d9c48283a3d671a063aa41c8a0f118` remains preserved. No reset/discard was used.

## Source and owned request sequence

This uses the installed0.160.0 generated Initialize, ConfigRead and GetAccountRateLimits JSON
schemas, the installed CLI/MCP help, and the accepted offline F5-I1 inventory/inline-map proof.
The [official OpenAI app-server documentation](https://learn.chatgpt.com/docs/app-server)
describes the initialize/initialized handshake and account/rateLimits/read. The local schemas
bind this implementation's precise fields; their hashes are retained in the ignored freeze.
OpenAI Docs was applied. No credential/key helper is used or needed: login stays vendor-managed.
Vendor/reference implementation files were read for declarations/patterns, not copied or run.

`CodexUsageReader.ReadOwnedAsync(absoluteNativeExecutable, absolutePrivateStateDirectory, ct)`
creates one private unique cwd outside a Git checkout. Trusted existing aliases are resolved
with the .NET link facilities first; actual physical Git ancestry is then checked and the physical
cwd is used. An alias into a checkout remains unavailable; a normal temporary-directory alias
outside Git is supported. No home/profile/auth copy or global config
write occurs. The optional internal launcher prefix exists only for controlled-child tests;
the public API/CLI takes a trusted native executable and uses ArgumentList with no shell.

1. Construct the fixed policy arguments once and apply them to both the metadata command and
   app-server. Own one `mcp list --json` process under that policy. Bound its output, parse only names/enabled, reject duplicate
   names/types/invalid Unicode, then settle that exact process and both pipes. Raw inventory,
   environment, headers and transport details are never logged or persisted by the reader.
2. Own `app-server --listen stdio://` with one `-c mcp_servers={...}` argument, including every
   exact inventory name as an inline-table key with only enabled=false. The merge preserves
   inherited transport data; no configuration file is edited. The name disable map is added only
   to app-server, after inventory. Generated app entries therefore follow the same disabled-app
   policy at both stages, without any name filter or transport inspection. Keys use TOML Unicode-scalar
   escaping, including eight-digit astral escapes, quotes, backslashes and escaped controls.
   Invalid UTF-16 surrogates are rejected. JSON surrogate-pair escaping is not used as TOML.
3. Set apps/plugins/hooks/multi_agent/memories/shell_tool/view_image/goals features false, web_search
   disabled, analytics.enabled=false, skills.bundled.enabled=false and project_doc_max_bytes=0.
   Send only initialize, initialized, config/read, then account/rateLimits/read. Effective config
   must report the exact inventory name set, every entry disabled and all stated policy overrides
   before the usage request. New/enabled entries or an altered policy fail without a retry.
4. The usage request explicitly sets supportsLunaReserve=false. It enables no fallback/experiment
   capability and requests no other account/identity/banner/token-activity method. Only the
   correlated usage reply supplies allowance. No thread, turn, model, tool, login, reset, spend,
   nudge/email or implicit retry route exists. Unexpected server requests/model/tool frames fail.
   Exact id-less remoteControl/status/changed, account/updated and account/rateLimits/updated
   notifications require bounded object params and are discarded before/between/after replies.
   They never replace a missing correlated reply, merge state, authorize another request or
   become allowance observations.

The unsupported ignore-config, empty-map merge and per-key quoting attempts remain preserved
offline outcomes. This candidate neither reruns them nor claims their isolation worked. This
reader still requires the later real-profile qualification after both source/evidence audits.

## Literal allowance, permission and reset observations

Primary/secondary usedPercent must be an original Int32 within0..100. Only those actual quota
windows drive BudgetReading gauges; counters, quota Unlimited and Copilot overage/permission
fields stay null. Duration is nullable Int64; Unix reset seconds remain literal and convert to a
representable UTC date for the shared gauge. No acquisition time implies upstream freshness or
earned reset/recovery. ResetSemanticsVerified stays false, so no usable countdown or counter
delta is manufactured. A supplied accountId becomes an opaque namespaced SHA256 scope; the raw
identity is not retained in any result.

The required legacy rateLimits snapshot is preserved as metadata. A nonempty rateLimitsByLimitId
map supplies gauge windows exclusively, avoiding duplicated legacy mirrors; missing/null/empty
map states remain distinguishable via BucketMapReported plus nullable/empty Buckets. Empty/null
maps retain the legacy gauge when it actually reports windows. Bucket labels stay bounded literal
source labels. No canonical model name is inferred.

ordinaryUsageAllowed false, null and true retain independent backend meaning. Neither quota
percentage nor elapsed reset overrides it. Credit balance is a bounded literal string with its
own hasCredits/unlimited flags; credits unlimited does not become quota unlimited. Spend-control
reached state, individual limit/used strings, Int32 remainingPercent, reset seconds and reached
type remain separate metadata. Decimal strings are not parsed into a lossy number or given an
unreported currency/unit. Individual limits do not become quota gauges or execution permission.

Reset availableCount stays exact nonnegative Int64 and authoritative even above2^53 or when rows
are missing, null, empty or capped. DetailsReported distinguishes an omitted list; no count is
derived from row length/status. Rows retain bounded opaque id, literal type/status/grant/expiry
and optional text. ExpiresAtReported distinguishes missing expiry from explicit null, which
means non-expiring in this source schema. This is read-only inventory, not reset consumption.
Missing original required types, duplicate JSON/ids, malformed supplied quota values and oversized
data fail acquisition rather than creating typed zeros/default permissions.

## Lifecycle and verification

Both readers now use the same small internal OwnedUsageProcess/UsageJsonLines implementation
for concrete process/pipe settlement and bounded frames. Claude's public API, control sequence,
strict ISO parser and all137 prior test cases are retained. This is a demonstrated two-reader
boundary, with no provider hierarchy or generalized RPC launcher.

Codex's20-second linked/monotonic acquisition budget begins before cwd setup and spans inventory,
launch, every control send and positive admission. Synchronous OS launch cannot be preempted;
post-launch checks prevent a late launch from issuing control requests. EOF starts closure,
with2seconds before forced tree termination. The exact original wait/pipe tasks remain owned and
joined; OS settlement may outlast acquisition. Exit code, pipe completion and forced termination
stay separate facts for each process. Success requires both original children exit0/pipes settled,
no force and an unexpired observation budget. EOF is not a protocol shutdown acknowledgement.
Caller cancellation propagates after settlement. Vendor/backend internal activity is unverified;
the only application requests are the metadata/control sequence above.

Run from this isolated worktree:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-restore -m:1 --logger 'trx;LogFileName=codex-budget-tests-v4.trx' --results-directory .relate/f5-b2 --logger 'console;verbosity=minimal'
dotnet build src/Constellate.Budget/Constellate.Budget.csproj -c Release --no-restore -m:1
```

Original17030 completed exit0: **182 passed,0 failed,0 skipped**,23seconds. Completed TRX has182
results/definitions/entries, zero errors/timeouts/unexecuted cases; all source/test hashes match
before/after. The45 new cases cover parser distinctions, exact/capped resets, scalar-safe TOML,
verified pre-read policy, correlation/reverse/model failures, both original children's closure,
late positives/cancellation and no launch inside a checkout. All137 retained cases pass. Build
completed0 with0warnings/0errors (`codex-budget-build-v3`). No unchanged extra full run is claimed.

Both initial audits required two corrections to the frozen v1 candidate: normal temporary-path
aliases must resolve physically rather than be rejected, and declared passive account notifications
must be tolerated without becoming a usage source. Genuine focused RED29472 on unchanged v1
production finished4passed/2failed, exit1: outside-Git owned alias and valid passive notifications
were incorrectly unavailable. The four negative guards passed. Focused GREEN27898 finished6/0/0,
exit0; full181-case original48870 includes stronger nested-checkout/physical-cwd assertions.
Those corrections passed both audits. Skills/doc policy was unchanged by them.

The owned Windows junction succeeds outside Git and its physical cwd is checked; an alias into a
nested directory below an owned fake .git root is refused before launch. Unix uses the small .NET
symbolic-link fixture, but no macOS/Linux execution is claimed. This corrects the normal macOS
/var-to-/private/var case by resolving ancestors, not by special-casing an OS path. Notification
fixtures send both passive types before/between/after replies; differing percentages in them never
replace the reply's80%-used observation. Notification-only, malformed params, reverse ids and all
earlier model/tool rejection cases remain unavailable. The original175-case v1 and its freeze
remain preserved as pre-correction evidence.

The coordinator's subsequent native public CLI attempt remains preserved as unavailable:
inventory exit0, app-server exit1, no allowance data,0.521seconds. A separate startup-only
diagnostic with closed stdin and zero protocol/usage/model requests isolated an invalid generated
apps transport: unrestricted inventory included an app-derived name, but disabling apps for
app-server removed its inherited transport before the disable map recreated that entry. A second
coordinator diagnostic applying the same policy to metadata first observed two inventory entries
and app-server exit0/pipes settled, still without protocol/usage/model calls. These are bootstrap
findings, not successful account acquisition. Original cases/pins are not rewritten.

The general correction above applies one fixed policy array at both stages, with no special-case
name filter or transport/env/header retention. `codex-policy-inventory-red-v2` reproduced the
failure on unchanged v2 reader code:0passed/1failed, exit1,344ms. Its earlier v1 fixture compile
failure is retained and excluded from behavior RED. Focused green-v1 passed1/0/0, exit0,404ms.
The new controlled fixture exposes an app-derived entry only under unrestricted metadata and
asserts the complete metadata/server policy plus the server-only map. The182-case full result
above includes this regression; the earlier181-case v2 result remains honest pre-bootstrap proof.

The first original14522 completed174passed/1failed, exit1. Its retained failure was the existing
Claude cancellation fixture reading a marker during File.WriteAllText publication, an observed
Windows sharing violation. The fixture now closes a temporary marker before atomic final-name
publication; assertions and production policy were not weakened. The changed-fixture result above
supersedes acceptance, not the original evidence. Ignored logs/TRX/exits/manifests remain under
`.relate/f5-b2/`. Original process handles were retained through terminal results.

Later public qualification command, **not executed against Codex/profile/account data here**:

```powershell
dotnet run --project src/Constellate.Budget -c Release --no-build -- --read-codex-usage --executable ABS_NATIVE_PATH --state-directory ABS_PRIVATE_PATH_OUTSIDE_GIT
```

Only the existing Program gains that explicit mode with exact argument validation, generic
status and sanitized typed JSON. Strict Copilot sources/tests remain byte-unchanged. No App,
Host/Relate/ledger/Contracts/shared solution/docs, actual vendor/model/auth/account/quota/reset/
paid action, native GUI/CUA, external project build/copy or full-solution/platform acceptance
belongs to this candidate. The worktree reference index is absent; no reference code was reused.
Both bootstrap-repair rechecks and later successful native qualification remain pending; F5 and
hand-over are not complete.
