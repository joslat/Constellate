# Actual four-context readiness preflight: partial proof, offer unverified

Coordinator ran one ignored sdk-coding-preflight against reviewed integrated a083416, using only
the public CopilotCodingRun facade. No Send API exists; inference remains denied. The sink counts
and rejects source callbacks. Fresh generated private state/Git workspace, one owned SDK runtime,
an isolated pinned Relate child and fixed per-context Mind host registrations were used. There was
no prompt, model/source-tool execution, credential extraction/login/fallback, browser or native UI.

```powershell
dotnet build .relate/sdk-coding-preflight/sdk-coding-preflight.csproj -c Release --verbosity quiet
dotnet run --project .relate/sdk-coding-preflight/sdk-coding-preflight.csproj -c Release --no-build
```

Build: exit0,0 warnings/errors. Preflight: nonzero (exec reported1),3.1seconds. Four fresh role
contexts were created with distinct acknowledged identities in one workspace; all four verified
binding. Importer verified both existing client and session authentication, then readiness failed
with sanitized IOException. OfferVerified=false; Control/Proposer/Fixer preparation was not tried.
InferenceEnabled=false for every context. Ledger events before/after0/0; source callbacks0;
ObservationOverflowed=false. Run WasUncertain=true, ShutdownReturned=true; no cleanup exception.
A separate read-only process-path check found0 remaining owned SDK/bridge/Relate processes.
Exactly1 private mind-bridge.connection.json descriptor remains (223bytes, regular non-redirected
file). Per-session deletion and bridge-stop acknowledgements are therefore unconfirmed; shared
runtime shutdown is not equivalent to complete session cleanup. Retain this ignored evidence.

This is positive creation/binding and first-session authentication evidence, not six-tool offer or
coding success. The facade intentionally hides raw native exception text, but currently loses the
readiness stage. Therefore bridge attachment, initial metadata, allowlist update and final metadata
cannot yet be distinguished. No unsupported root cause or filter-prefix assumption is asserted.

Next increment adds bounded fixed-stage/known-identity metadata diagnostics and the reused owner's
existing safe acknowledgement/status booleans for each context after disposal, without changing
capabilities or exposing native names/errors/paths/tokens. It must pass both independent reviews
before another fresh no-model preflight. Do not reuse/adopt this run or relax the exact offered set.
Recorder/outbox, send/abort/drain, actual generated-source checks and human approval remain open.
