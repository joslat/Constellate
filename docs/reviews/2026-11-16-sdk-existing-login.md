# Existing login: headless status-only SDK observation

The coordinator ran one ignored sdk-auth-probe against GitHub.Copilot.SDK1.0.31/runtime1.0.109.
It creates a fresh private BaseDirectory/COPILOT_HOME, selects Empty mode and the pinned owned
stdio runtime, retains only the established OS-path/home environment allowlist, omits token/runtime
override variables and selects UseLoggedInUser=true. HTTP/WebSocket inference is explicitly denied
and counted. It invokes only StartAsync and GetAuthStatusAsync, then one owning ForceStop followed
by disposal. It creates no session and invokes no Login, credential setting, token extraction or
provider fallback; no credential file/home is copied or global configuration changed.

```powershell
dotnet run --project .relate/sdk-auth-probe/sdk-auth-probe.csproj -c Release
```

Exit0,1.51seconds. SdkMappedAuthenticated=true, LoginReported=true, AuthTypeReported=true,
Failure=null, ShutdownReturned=true, InferenceAttempts=0. Names, authentication-type values and
credentials are not printed or committed. A separate read-only process check found0 executables
under that probe's owned output paths after exit.

This verifies existing-login compatibility for this pinned headless configuration on this Windows
machine. It does not prove session-specific authorization, model entitlement, the offered six-tool
set, inference, actual coding or a human approval. Unknown/error status must still fail closed in
the production controller. No prompt, model/tool call, interactive/browser flow or UI ran.

Primary source: [pinned Client.cs](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs)
shows --headless launch, UseLoggedInUser flag handling, private COPILOT_HOME/keytar behavior, and
GetAuthStatusAsync issuing only auth.getStatus. The probe uses the public SDK, not private API/reflection.

## 4 December Windows Copilot preparation

The exact `e662b83` Windows package passed a fresh headless startup
using the existing Copilot sign-in. A status-only SDK process first
reported authenticated, created no session and attempted zero inference
requests. The App then authenticated and prepared the Importer,
Control, Proposer and Fixer. Each reached its fixed **Complete**
readiness stage. All four original contexts closed and were deleted.
The Copilot runtime and Relate exited.

An isolated comparison used the same packaged App and environment
allowlist. The only deliberately changed variable was Windows
`PATHEXT`. With that
`PATHEXT` variable removed from the probe process, App startup
stopped at **Preparation**. The first Copilot role reported
**ClientAuthentication · Failed**. All four owned contexts closed.
Restoring the original `PATHEXT` in a fresh probe restored successful
preparation and closure for all four. The production Copilot launcher
already includes `PATHEXT` in its environment allowlist. The environment
change was confined to probe processes. All runs recorded zero model turns.

The original retraction rehearsal had stripped `PATHEXT` before the
Copilot launch and recorded the same top-level preparation failure.
The new comparison reproduces that failure. The original receipt
contains only its top-level stage. [Retraction rehearsal](2026-12-03-shared-retraction-activation.md#prepared-native-retraction-workspace)

A direct read-only query against a verified copy of the positive run's
closed Relate store found four applied starts and four applied ends for
the same four sessions, plus 44 raw-only harness observations. The ledger
recorded zero turns and file-write events. The original store and queried snapshot kept
their hashes. The 696 package files and staged App files also matched
their pins. The disposable checkouts had zero Git-visible changes.

```powershell
$review = 'D:/Constellate/runs/Constellate-E662-Copilot-Preparation-20261204'
dotnet build "$review/probe/Probe.csproj" -c Release --nologo -p:NuGetAudit=false
python "$review/Run-CopilotPreparation.py"
python "$review/Compare-WithoutPathext.py"
python "$review/Compare-RestoredPathext.py"
```

The final build had zero warnings and errors. Each Python command
exited 0 and saved the diagnostic outcome. The middle case expected and
observed a startup refusal. The direct Relate clone and read-only query
exited 0. Both independent reviewers accepted the scoped startup evidence.

| Private receipt | SHA-256 |
| --- | --- |
| Positive App and status-only SDK checks | `7110751D55C6DE2AC0E54576E44EB15844EF42A2364BF55834EFCF82BCD58258` |
| Probe without `PATHEXT` | `723691FA1A9DD030CE4F61B29C722DC993A908FD9FBC17C3C830EBCABCFE14D5` |
| Probe with `PATHEXT` restored | `87EB5C8DE46B599DF6CCAFA3F0CC00369E114249CDB4D8C17F5DACE108987522` |
| Read-only Relate result | `6B988173F6DDE736A70A16C96E1D031CD5071E268FBC00AF407F0A853DDF9013` |

This covers the packaged owned Copilot startup. Native UI, a real
Copilot coding turn, a user-started hand-over and VS Code AHP session
control remain separate verification steps.
