# Owned SDK session: private Mind catalogue attachment

16 November 2026. Source and synthetic tests only for this increment. No actual Copilot SDK/runtime,
session, MCP server, Mind host, model, tool call, authentication flow or UI ran in this implementation
slice. It is uncommitted for independent correctness and design review.

The coordinator separately reports a third fresh empty-session probe on the reviewed binding rule:
one matching start/id/workspace/producer, absent metadata and Git root, accepted binding, confirmed
owned deletion/shutdown, no uncertainty, 0.92 seconds. That session was closed. This is coordinator
evidence for the prerequisite, not an attachment result or an implementation-agent runtime action.

## Bounded public surface

`OwnedCopilotSdkEmptySession.AttachMindBridgeAsync(CopilotMindBridgeLaunch, ct)` requires its original
acknowledged, still-owned handle and a successful `ObserveBindingAsync`. A diagnostic read cannot
authorize attachment. Creation and observation remain those in [the empty-session note](SdkEmptySession.md).
The operation shares the same lifecycle semaphore, cancellation and default eight-second operation
deadline. It exposes no SDK session/client/RPC, arbitrary server name, command arguments, resume,
adoption, tool execution, prompt or authentication API.

The launch object is trusted application input for one existing fixed B registration. Its Constellate
session id may differ from the SDK session id. Only the coordinator's one-handle/one-registration
composition establishes that association; strings, descriptor fields and caller metadata are not
proof or registration. Nothing writes Relate directly, and no B project dependency was added.

Launch validation requires existing absolute real files named `dotnet.exe` on Windows (`dotnet` on
Unix) and `Constellate.Mind.Host.dll`, without redirected ancestors. Paths are normalized and checked
again inside the owned operation. This checks the shape and filesystem scope, not a signature or
claim that a caller-selected binary is trusted. The application must supply its own trusted build
and real dotnet path; a symlink such as `/usr/bin/dotnet` must first be resolved by the trusted caller.
The endpoint must be HTTP to an IP-literal loopback address at exactly `/mcp`, without userinfo,
query or fragment. Grant/workspace/session and bearer inputs have bounded lengths; controls and
invalid bearer whitespace are rejected with fixed messages.

The public launch class has no public serializable properties and a fixed `ToString`; bearer and
identity/path values stay in internal immutable properties. Default JSON serialization produces
`{}`. This is not an agent/model input type. There is no arbitrary config or environment dictionary.

## Fixed child and descriptor

Only the constant session-scoped server `constellate-private-mind` can be started or stopped. Its
closed stdio configuration is:

```text
command: trusted absolute dotnet executable
args: [trusted absolute Constellate.Mind.Host.dll, bridge, --connection, owned descriptor]
cwd: the verified SDK-owned workspace
tools: [read_decision, list_decisions, read_evidence, propose_revision]
env: CONSTELLATE_MIND_BRIDGE_TOKEN only
```

`mind-bridge.connection.json` is created exclusively under the launcher's generated private SDK
state directory. Redirected ancestors and existing descriptor collisions are refused. The descriptor
contains B's closed version-1 fields: endpoint, grantId, workspace, session and tokenVariable, plus
version. It contains neither the bearer nor `vscode.conversationId`: an SDK id is not attestation of
that native metadata identity. Unix creation mode is 0600 within the existing private generated tree.
No user/global config or process environment is changed. The secret is passed through the private
session RPC as the bridge child's environment value; it is never a command argument, descriptor
value, returned fact or diagnostic message. The runtime controls its own ephemeral child transport.

Pinned SDK `StartServerAsync` accepts an object and converts it with the concrete runtime type.
`McpStdioServerConfig.Type` has JsonIgnore, so passing that DTO directly omitted the discriminator in
a pure regression. The adapter now emits an explicit six-field JSON object (`type`, `command`,
`args`, `env`, `cwd`, `tools`) with `type="stdio"`; the test passes it through the SDK's public
`ToJsonElementForWire` conversion to confirm preservation. No reflection/private RPC or copied SDK
implementation is used.

Only the named server's `IsServerRunningAsync` and `ListToolsAsync` are read after startup. The
catalogue must have exactly four unique names matching the approved set, with ordinal comparison.
No native descriptions, schema text, error strings or unapproved names are returned. Success returns
fixed running/count facts and copies of only the four approved names. `BridgeStatus` separately
reports attempted/start-acknowledged/catalogue-verified/stop-acknowledged/historical-uncertainty flags.
These describe responses already observed, not continuing connectivity or model tool availability.

## Correlation and cleanup

The first verified attachment reserves that exact launch once, including a failed preparation or
uncertain start. Changing the launch, retrying it or attaching a second registration is refused.
The original start task uses no caller cancellation and remains retained after the bounded caller
wait ends. Cancellation/timeout never becomes permission to start another server or report success.
Catalogue reads are bounded; a late catalogue cannot set verification after the operation timed out.

Close/dispose shares the existing cleanup owner. It drains that original start, then makes one
retained stop request for only the constant server on the owned session, before local attachment
release and exact acknowledged-session deletion. A stop error stays unconfirmed/uncertain while
owned-session cleanup still proceeds. A pending stop is not treated as completed when a caller
deadline ends; later waiters share the same retained close/stop work. Default shutdown bounds and
the original SDK ForceStop-owning task remain unchanged. No arbitrary process kill is added.

The descriptor is deleted only after owned-session deletion succeeds, and only if this launcher
created it exclusively. An existing collision is never overwritten, imported or deleted. Unconfirmed
cleanup preserves uncertainty and the original tasks; it does not claim a child stopped. Private SDK
state/runtime internals are not independently audited for secret retention by these synthetic tests.

`AvailableTools=[]`, denied HTTP/WebSocket inference, `UseLoggedInUser=false`, no automatic login and
`UserNotAvailable` permissions are unchanged. Catalogue attachment cannot show that a model was
offered or used any tool. Initial empty-start proof is historical; intentional MCP startup may add
events and is not a new claim of continuing empty history.

## Sources and verification

Primary pinned sources and installed SDK 1.0.31 XML establish the public session-scoped ephemeral
start/stop/running/catalogue APIs and fixed stdio fields. This uses the existing SDK 1.0.31 / bundled
runtime 1.0.109 pins and previously documented SDK/CLI licensing; no new package/reference source or
external file copy was introduced.

- [Public generated MCP methods](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/Rpc.cs)
- [SDK JSON conversion](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs)
- [Stdio configuration and JSON metadata](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs)
- [Coordinator's connector proposal](../../docs/reviews/2026-11-16-sdk-connector-feasibility.md)

The initial 32 feature requirements compiled against a minimal unsupported API shell and ran red:
**32 failed, 0 passed, exit 1**. After implementing the behavior, those 32 passed. The independent
wire-serialization regression then ran red with **1 failed, 0 passed, exit 1**, before the explicit
discriminator fix. All commands ran from the recorder worktree:

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~CopilotSdkMindBridgeTests" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~ClosedWireConfigHasExplicitStdioDiscriminatorAndOnlyApprovedFields" --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Final full AHP result: **233 passed, 0 failed, 0 skipped, exit 0**, 7 seconds reported duration.
The 37 new cases cover fixed wire shape, launch/path/endpoint/credential validation and redaction,
required verified ownership, descriptor exclusivity, exact catalogue, late start/stop correlation,
cancellation/default deadline, launch revalidation and cleanup failure/ordering. Runtime doubles and
dummy launch files never execute SDK/MCP/host binaries. Tests use fresh owned temporary Git fixtures.

Not run: actual SDK/MCP/host/Relate composition, tools/call, model/auth/UI, native notifications,
Hooks helper/host suite, solution-wide tests or cross-platform CI. Two independent code reviews
precede any coordinator-authorized fresh owned compatibility probe. The full live loop remains open.

## Correctness review: completed-task cancellation

The independent reviewer demonstrated .NET 10's completed-task `WaitAsync` shortcut returning a
result even after the supplied token was cancelled. Two new synthetic cases synchronously cancel
the caller inside start and catalogue callbacks before returning completed tasks. They first ran
**2 failed, 0 passed, exit 1**: attachment advanced or returned verification despite cancellation.
The fix rechecks deadline/stopping after the retained start await, before reading the catalogue,
and inside the same `state` lock that publishes catalogue verification. Disposal sets stopping and
cancels waits under that lock, so it cannot interleave between the final stopping check and commit.
A check under the original start-publication lock also prevents already-cancelled preparation from
starting the child. Original start/stop correlation, one-attempt reservation and cleanup are unchanged.

```powershell
dotnet test tests/Constellate.Recorder.Ahp.Tests/Constellate.Recorder.Ahp.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~SynchronouslyCancelledCompletedStartOrCatalogueCannotAdvanceOrPublishVerification" --logger "console;verbosity=minimal"
```

After the correction, that focused command passed **2/2, 0 skipped, exit 0**. Both cases also require
no subsequent catalogue read after cancelled start, no catalogue-verification flag, no retry, and
one retained stop followed by owned deletion. No actual runtime/SDK/MCP/host/model/UI action ran.
The full AHP command above then passed **235 tests, 0 failed, 0 skipped, exit 0**, 7 seconds reported
duration: the 196-test binding baseline plus 39 bridge/cancellation cases. Source is frozen again
for correctness and design re-review; the earlier 233-test result remains the pre-fix checkpoint.
