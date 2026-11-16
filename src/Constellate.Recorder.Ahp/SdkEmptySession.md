# SDK-owned empty-session feasibility slice

16 November 2026. **Source and synthetic requirements only. No native Copilot runtime, actual
session, model prompt, tool action, authentication flow or quota read ran in this slice.**

## Route and scope

External AHP creation twice remained uncertain, including the reviewed original-ticket attempt
with a 120-second wait. See [the measured note](../Constellate.Recorder.Hooks/OwnedSessionPreflight.md).
Those attempts are not retried or adopted. The bounded alternative is an application-owned Copilot
SDK runtime and one empty session, giving the application a positively acknowledged identity before
any later connector grant. This does not remove AHP observation, the manual hook/tool floor or the
live-loop acceptance requirement. The existing public AHP read client is unchanged.

`CopilotSdkEmptySessionLauncher` exposes creation of its one fresh session and disposal. Its
unforgeable owned handle exposes observation and closure. Neither accepts a session id from a
caller. Neither exposes SDK client/session objects, prompt/send, resume, tools, authentication,
permission approval or arbitrary deletion. An internal SDK adapter is the replaceable test boundary;
it is not a public runtime-registration or external-runtime connection API.

## Isolation and configuration

Creation mints a new GUID session id and a fresh generated directory beneath an existing absolute
private parent. Redirected ancestors are refused. Separate `workspace` and `state` children hold
a newly initialized Git repository and SDK BaseDirectory/ConfigDirectory. Unix permissions restrict
the generated parent to its owner. No previous workspace, user session or state is reused. Production
cleanup uses the SDK API; it does not recursively delete arbitrary caller-supplied directories.

Git initialization also replaces the inherited process environment with the OS-path allowlist.
All ambient `GIT_*` repository/config overrides are omitted. Global/system configuration is disabled
using an owned empty configuration file, and `--template` points to a fresh empty owned directory.
Before creating the runtime adapter, the sandbox requires a real non-redirected `.git` directory with
its expected files and checks Git's own `rev-parse --absolute-git-dir` result against that exact
workspace child. It neither initializes nor imports a caller's external repository/template.

The client explicitly selects `CopilotClientMode.Empty`, its bundled stdio runtime, isolated
BaseDirectory and working directory. Its replacement environment keeps a short OS-path allowlist,
omits token/runtime-override variables and disables Copilot telemetry. It uses `UseLoggedInUser=false`
(no automatic login), supplies no token, and changes no host environment or global configuration.
Whether an unauthenticated empty session can be initialized is deliberately unmeasured; any later
credential decision is a separately reviewed scope. The SDK's empty mode also disables keychain
persistence in favor of the private Copilot home.

Session configuration explicitly supplies `AvailableTools=[]`, no custom tools, no MCP servers,
no plugin/agent/skill/hook directories, no configuration discovery, no custom instructions, no
file hooks or host Git operations, no session store, memory or compaction, and no selected model.
Permission callbacks always return `UserNotAvailable`; no auth callback is supplied. A public SDK
inference interceptor overrides both HTTP and WebSocket paths to return a fixed denial without
calling upstream. Synthetic tests exercise those overrides; native runtime routing through that
guard has not run. The experimental interception API is suppressed locally with `GHCP001`, not
solution-wide. SDK empty mode supplies its own additional safe defaults and empty installed-plugin
option patch before returning a session.

## Ownership and observations

Cleanup authority follows only a successful `CreateSessionAsync` result whose id equals the freshly
requested GUID. A rejection, mismatched id or unknown completion supplies no handle, read authority,
delete authority, retry or adoption route. The original creation task remains correlated independently
of the caller's wait. Disposal cancels caller waits, serializes lifecycle operations and briefly
drains that original completion. A matching late acknowledgement can be cleaned up. An unresolved
completion remains uncertain; no catalogue match invents SDK ownership.

A usable binding separately requires `GetEventsAsync` to report exactly one `session.start` with
the exact acknowledged id and verified workspace, producer `copilot-agent` and no reported
`AlreadyInUse=true`. Metadata is optional only when the SDK returns no metadata object. A present
object must report the exact id and workspace and the SDK-mapped local value. Every supplied Git
root must match the workspace; only actual null/missing roots are optional. Blank, malformed,
relative or conflicting roots reject. An absent start, duplicate, extra, unknown or conversational
event fails closed; metadata can never replace that mandatory start proof. Event contents are not
inspected for inferred success or exported. Missing optional corroboration cannot erase ownership
of the newly acknowledged session, so only that owned session can still be closed.

The harness identity is GitHub Copilot because the application owns the pinned Copilot runtime and
its matching acknowledged session; observed producer reinforces that evidence. `ProviderId` in
`session.start` is the selected **model** provider. It remains nullable/not reported when omitted;
it is not an AHP provider, native chat id or MCP conversation id. The returned binding contains
private connector inputs and has a safe `ToString`; it registers no host authority. Status flags
record facts already observed, rather than a continuing empty-chat attestation.

Public `CopilotSession.DisposeAsync` is best-effort local attachment release and does not prove a
remote detach acknowledgement. The status distinguishes that local completion from successful
`CopilotClient.DeleteSessionAsync` for only the newly acknowledged id. The latter requires a success
response and is the deletion confirmation. Cleanup is shared/idempotent across Close and Dispose.
No caller-selected id is ever deleted. Private workspace/configuration directories remain available;
deleting an owned SDK session is not a claim that every generated directory was removed.

Default bounds are two minutes for preparation/start/create, eight seconds per observation and
eight seconds for shutdown draining/closure and waiting for SDK process cleanup. For this empty,
inference-denied app-owned runtime, public `ForceStopAsync` is the initial process-stop operation;
normal `DisposeAsync` follows only after that owning task completes (successfully or with an error).
One retained cleanup task is shared by all waits. A deadline stops waiting and reports uncertainty;
it does not start competing cleanup or convert a completed second call into proof that the first
owner finished. Underlying cleanup remains retained and may complete after that caller deadline.
No process-stopped flag is invented. Caller cancellation stops waiting; uncertain remote results
remain uncertain. No transcript or native diagnostic exception is returned by the facade.

## Pins, primary sources and licences

The existing C project now references **GitHub.Copilot.SDK 1.0.31** and explicitly pins
`CopilotCliVersion=1.0.109`. Installed NuGet XML established the compiled API signatures; its props
file and the downloaded runtime's package metadata confirmed the runtime pin. Build-time assets
were downloaded/checksummed by the SDK target but never executed. No external project reference,
reference-checkout execution, copied file or copied SDK implementation was introduced.

- [Official .NET SDK guide](https://github.com/github/copilot-sdk/blob/main/dotnet/README.md):
  Empty mode, explicit tool allowlist, custom SessionId, metadata and lifecycle APIs.
- [Official pinned client source](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs):
  creation id matching, safe-mode option patch, replacement process environment, bundled runtime
  selection, delete success handling and owned-process stopping.
- [Official session source](https://github.com/github/copilot-sdk/blob/main/dotnet/src/Session.cs):
  event history and best-effort Dispose/detach semantics.
- [Official types](https://github.com/github/copilot-sdk/blob/main/dotnet/src/Types.cs):
  SessionMetadata/Context and empty-mode options. Public main source is supporting research;
  compiled compatibility is checked against the installed pinned package, not assumed from main.

The SDK NuGet licence is [MIT](https://github.com/github/copilot-sdk/blob/main/LICENSE). Its nuspec
names source revision `6bbff9d354a12fec60642daefce48628722b4ae6` in the runtime repository;
that exact repository source was not publicly retrievable during initial research. The public
SDK `v1.0.31` client source was subsequently inspected for cleanup-ownership semantics. The unmodified
bundled binary has the separate [GitHub Copilot CLI License](https://github.com/github/copilot-cli/blob/main/LICENSE.md),
also read from the exact downloaded 1.0.109 bundle. Its redistribution terms require retaining its
licence/notices. The integration/release owner must account for both licences; the SDK's runtime
copy target excludes the root `LICENSE.md`, so package restoration alone is not the release notice
step. No runtime binary is checked in by this change.

## Verification and remaining work

Fresh synthetic requirements first compiled and ran against a placeholder facade: **16 failed,
1 passed, exit 1**. Their command was:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CopilotSdkEmptySessionLauncherTests" --logger "console;verbosity=minimal"
```

After implementation, the full command passed **108 tests, 0 failed, 0 skipped, exit 0**
(2 seconds reported duration): the existing 84 AHP cases plus 24 new SDK cases.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Coverage includes fresh Git/state, explicit empty configuration, permission and inference denial,
matching/mismatched/rejected acknowledgement, separate ownership/binding, exact scope and empty
history, real pinned SDK DTO deserialization (including nullable/reported model provider), cancellation,
late acknowledgement, bounded unresolved shutdown, actually overlapping idempotent Close/Dispose,
safe formatting and absence of public send/resume/arbitrary-id methods. Runtime calls are replaced
by a synthetic boundary; the tests only start `git init` in their generated temporary repositories.
Test cleanup verifies its generated absolute prefix and resolves physical temporary ancestors for
macOS portability. An initial short test deadline was corrected to cancel after the synthetic
create boundary, and DTO fixtures were corrected to the pinned SDK's required event fields/GUIDs.

Independent correctness review found ambient Git environment/template leakage and a false SDK
shutdown completion: the pinned SDK takes its connection before awaiting cleanup, so a competing
ForceStop after timed-out graceful Dispose can return without owning the child. Five new focused
regressions failed before the fixes (**5 failed, 0 passed, exit 1**):

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~AmbientGitOverrides|FullyQualifiedName~SdkShutdown" --logger "console;verbosity=minimal"
```

The three Git cases use only process-local overrides pointing to owned temporary decoy repositories,
templates and configuration. A nonparallel test collection restores those variables on every path;
the decoy repository is unchanged after isolated initialization. Two delayed-cleanup cases reproduce
the SDK's first-owner/second-no-owner behavior and require all waiters to await the one force-stop
owner before normal disposal. They start no native SDK process. After fixes, the full command above
passed **113 tests, 0 failed, 0 skipped, exit 0** (3 seconds reported duration). This includes the
initial 108 and five correctness regressions. Source/design re-review is required before a native
probe. These changes authorize no UI automation or app launch.

Not run: an actual SDK process or session, actual auth behavior, model/inference, MCP/plugin launch,
B grant/proxy linkage, VS Code/AHP/native-hook identity pairing, helper reruns, solution-wide tests,
macOS/Linux CI or the live loop. This is not an actual binding or live-loop acceptance claim.

Root source/test review comes before any explicitly scoped one-session native probe. Connecting
one private MCP grant after positive ownership needs separate public SDK update/resume-owned
configuration research and a reviewed ordering. This slice neither configures MCP before ownership
nor resumes anything. Native metadata never becomes authority and no workspace multiplexing is added.

## Separate sanitized observation diagnostics

The coordinator subsequently reported one actual isolated headless empty-session probe after
integration: creation acknowledged in 1.06 seconds, strict binding observation rejected, newly
owned session deletion and local attachment disposal confirmed, shutdown returned and uncertainty
was false. No binding was established. That probe sent no prompt/tools/credentials and used no UI;
it was not run by this implementation agent. Its exact command remains coordinator-owned evidence.
No new native probe ran while implementing the diagnostic change below.

`OwnedCopilotSdkEmptySession.ObserveDiagnosticsAsync(ct)` uses the same owned-only bounded read and
lifecycle gate as strict observation. It returns only total/start/other event counts, an exact-start-only
boolean, fixed `NotReported`/`Matches`/`Mismatch` checks for metadata/start identity, workspace,
Git root, local flag and producer, a nullable prior-use flag, model-provider-presence boolean and
strict-acceptance boolean. It contains no observed strings, ids, paths, arbitrary event kinds,
provider/producer values, event content or native exception details. Diagnostics are typed-SDK
checks, not new wire-presence attestation or continuing session liveness proof. `SdkMappedLocal`
evaluates the SDK-mapped `SessionMetadata.IsRemote` value; that property is non-nullable and defaults
false, so a match does not prove original wire-field presence. At the original 144-test diagnostic
checkpoint, absent metadata reported NotReported and rejected binding. Optional prior use retains
'no reported true', without inventing explicit false.

Counts and a uniquely observed start event's facts are extracted before the exact-one-event gate.
Extra startup events therefore no longer suppress useful start predicates. Multiple starts remain
ambiguous and provide no selected start facts. That diagnostic change kept the then-existing guard
unchanged, including required Git roots and metadata. The separately reviewed binding refinement
below replaces those two optional-presence requirements. Missing model provider remains allowed/
not reported.

One shared evaluator supplies both diagnostics and strict acceptance. Diagnostic reads never mint
a binding or change `Status.BindingVerified`; only successful `ObserveBindingAsync` can set that
flag. Reads after deletion/disposal fail before the SDK boundary. Cancellation and the ordinary
operation timeout remain bounded, and errors retain the existing fixed facade message. No connector,
MCP registration/update, resume, extra tool, auth or model capability was added.

The new pure requirements first ran red: **25 failed, 0 passed, exit 1**, including a real regression
showing that an extra startup event previously erased the unique start's facts. The focused command:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CopilotEmptyObservationDiagnosticsTests" --logger "console;verbosity=minimal"
```

After implementation, the full C test command above passed **144 tests, 0 failed, 0 skipped,
exit 0** (3 seconds). This is the 114-test baseline including the separate CI fixture repair plus
30 diagnostic cases. Coverage checks every missing/mismatched mandatory predicate, extra/unknown/
duplicate/no-start counts, optional prior-use/model-provider handling, strict rejection, unchanged
binding authority, deletion/disposal/cancellation and serialization of malicious synthetic observation
values into fixed scalars/enums only. No actual SDK process/session/model, UI, connector, helper,
solution-wide tests or macOS/Linux CI ran for this diagnostic slice. Independent source reviews and
an explicitly scoped coordinator-owned native observation remain prerequisites for actual evidence.

## Reviewed optional-corroboration binding refinement

The coordinator's second actual isolated empty-session probe reported one matching start, exact
acknowledged id/workspace and `copilot-agent` producer, with no prior use or other events. Metadata
was null and the start's Git root was not reported. The old guard rejected; owned deletion, local
attachment release and shutdown were confirmed, with no uncertainty. This implementation agent did
not run that probe, and no actual SDK runtime/session was run for this refinement.

The minimum proof now follows the independently reviewed
[binding proposal](../../docs/reviews/2026-11-16-sdk-binding-replan.md): the unforgeable owned handle,
matching acknowledgement from the isolated pinned local runtime, and exactly one empty start with
the exact generated id and independently verified workspace, expected producer and no reported
prior use. It is not a general acceptance rule for caller-supplied facts or external runtimes.

`MetadataReported` is a fixed public/internal scalar derived solely from `metadata != null` at the
SDK adapter. An empty or partial object is reported, and must pass the exact id/workspace/mapped-local
checks; empty fields cannot masquerade as absent metadata. The shared evaluator rejects any supplied
Git conflict, including empty/whitespace, relative and malformed paths. Null roots remain NotReported.
Entirely absent metadata leaves all its checks NotReported; it neither proves local execution nor
session liveness. The pinned client documents null as 'session not found'. Empty-mode host-Git and
shared-session-store settings do not establish why this result occurred, and no extra storage or
configuration was enabled. See the proposal's primary-source links for these limits.

Metadata cannot substitute for missing/mismatched start identity, workspace, producer or exact
event cardinality. `AlreadyInUse=true` rejects; null remains unreported and supplies no new freshness
proof. Missing model provider stays unknown. Diagnostics use the same evaluator but never mint a
binding or change `BindingVerified`; existing owned lifecycle/read deadlines and inference/tool/auth
denials are unchanged. The scalar is output only, with no public override/adoption/bypass API.

The first 45 matrix requirements ran before production changes:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CopilotSdkBindingProofTests" --logger "console;verbosity=minimal"
```

Result: **22 failed, 23 passed, 0 skipped, exit 1**. Failures exposed the missing presence scalar,
rejection of the newly permitted absence and empty Git paths being classified as NotReported.
Additional cases cover absent/present metadata with missing start facts and the owned diagnostic/
binding boundary. This source-only slice awaits two independent code reviews and a separately
authorized coordinator-owned observation; it does not establish actual binding or live-loop success.

Final verification after this refinement:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

AHP: **196 passed, 0 failed, 0 skipped, exit 0**, 4 seconds reported duration. Hooks: **4 passed,
0 failed, 0 skipped, exit 0**, 10 seconds. The final matrix has 52 new cases; two old missing-Git
rejection cases were replaced by the null-versus-supplied-path matrix, and two owned diagnostic cases
were added for absent metadata. The unchanged Hooks suite exercises the published helper against
its test host; it launches no Copilot session or model. No actual Copilot SDK/runtime/session probe,
model/auth/UI action, connector implementation, solution-wide run or cross-platform CI rerun was
performed for this refinement. Source is frozen uncommitted for correctness and design review.
