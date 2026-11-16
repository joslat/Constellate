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
