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

## Fresh diagnostic preflight after reviewed integration

After9f299be diagnostics and b0814d6 exporter prerequisites were merged (f045a55), the complete
solution passes670 tests. The updated ignored preflight builds with0 warnings/errors. Coordinator
ran the same no-build preflight command once on entirely fresh owned state, with no Send/model/UI.

Result: nonzero,2.93seconds. All four bindings verify. Importer client/session authentication and
private bridge start/catalogue/stop acknowledgements verify. The failure is now measured at
InitialMetadata: reported=true,count0,known Mind/source identities0. Final metadata was not read.
No tool-filter update or readiness success is claimed. The earlier uncertainty between bridge and
metadata is resolved: bridge catalogue succeeds, initialized offered metadata is empty.

Each context acknowledged its creation and local attachment disposal, but Deleted=false and
WasUncertain=true for all four. The bridge itself acknowledges stop without bridge uncertainty.
Shared runtime shutdown returns; a read-only path check finds0 owned processes and1 descriptor
in this fresh run. Thus runtime stop, bridge stop and session deletion remain separate facts.
Ledger events before/after0/0; source callbacks0; observation overflow=false.

Next: source-backed narrow discovery/filter sequencing and the per-role-config/client-directory
deletion mismatch hypothesis are being investigated. No root cause for deletion is yet established.
Any staged discovery replan must remain no-model, preserve fixed bridge/source authority and
verify the final exact six identities before readiness. No previous run will be adopted or retried.

## Fresh exact-six and cleanup proof on the reviewed correction

After reviewed6bd6b8e was integrated in9b62050, the full solution passes696 tests. The ignored
preflight was rebuilt with0 warnings/errors and the same no-build command ran once on fresh state.
Exit0,5.19seconds, Phase=ready-no-model, no failure/cleanup exception. All four contexts verify
binding, existing client/session authentication and the initial/final exact six-tool metadata:
four fixed Mind identities plus the two exact source handlers, with identical narrowed names.
Every context reports Complete/Succeeded, local attachment disposal and Deleted=true, uncertainty
false. Every private bridge acknowledges start/catalogue/stop. Shared runtime shutdown returns,
observation overflow=false and run uncertainty=false.

Ledger events remain0/0 and source callbacks0. InferenceEnabled=false for all contexts. A separate
read-only check finds0 owned processes and0 descriptors in this fresh run. Earlier retained runs
and their unconfirmed resources were not adopted, retried or cleaned through a different path.

This proves the staged source-qualified filter/name candidates and shared-state cleanup work in
this pinned Windows configuration. It does not prove model entitlement/execution, native tool
permission/invocation, source writes by a model, recorder latency, actual generated-source checks,
human composer approval, four-chat story completion, native UI or other-platform SDK compatibility.
The next reviewed increment is recorder correlation/outbox and bounded execution/abort/drain.
