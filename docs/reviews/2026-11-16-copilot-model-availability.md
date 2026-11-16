# Copilot default-route quota and model availability

Read-only audit and a separately reviewed metadata-only query supporting the current live
workflow package. The catalogue query has completed; it proves no inference entitlement.
No session/Create/Send API call or account/routing/billing change ran. Native internal inference
activity is not reported. The chronological entries below retain earlier failures and corrections.

## What the existing evidence proves

The fifth actual source task returns HTTP402 and SDK Quota/QuotaExceeded before MCP/source.
SessionOptions and the reviewed private source probe leave Model unset. The actual selected
model ID, billing regime and account scope are not reported. Therefore this proves rejection
of the default-routed request, not exhaustion for every available model.

The strict quota parser preserves literal bucket keys and seven original numeric/boolean fields.
Its retained public summary has two unlimited windows and one exhausted finite window denying
usage, but neither account continuity nor a model-to-bucket mapping. BudgetPolicy's lowest finite
window is a presentation choice, not model admission. Alternative-model readiness is not reported.

## Supported metadata and limits

Pinned GitHub.Copilot.SDK1.0.31/CLI1.0.109 exposes server-scoped models.list and
models.listTokenPriceUnits, with no session needed. Model IDs, policy and billing/pricing data
can narrow the catalogue. Missing/defaulted value fields must not become source-verified zeroes.
A listed/enabled model or zero billing multiplier is not an inference entitlement or free-use proof.

The pinned SDK client implements ListModelsAsync through models.list and caches the first
successful response. Its public typed Rpc.Models surface has explicit default-account semantics;
no account-selection or token parameter is needed. Empty-mode ownership and inference interception
are already used in Constellate's controlled preflights. Credential-bearing GetCurrentAuth and
account-roster snapshots are unnecessary for this catalogue question and will not be queried.

Current GitHub documentation distinguishes legacy annual request billing from newer AI-credit
billing. The former can retain included models after premium request exhaustion; the latter
prices CLI/model interactions using model/token data. This account's applicable regime is unknown;
no old free-model fallback is assumed. Catalogue metadata alone will not authorize inference.

Primary references:

- https://raw.githubusercontent.com/github/copilot-sdk/v1.0.31/dotnet/src/Client.cs
- https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs
- https://docs.github.com/en/copilot/how-tos/copilot-sdk/features/usage-and-billing
- https://docs.github.com/en/copilot/reference/copilot-billing/request-based-billing-legacy/copilot-requests
- https://docs.github.com/en/copilot/concepts/billing-and-usage/individuals/billing

The installed pinned XML reference is read only. No reference project, credential getter,
model/router setting, session, ledger write or native/browser UI is touched. Proposed metadata
execution must first have frozen source/two independent read-only reviews, fixed bounded outputs,
no session/send path, explicit transport limits, exact owned lifetime and confirmed/explicitly uncertain
shutdown. It is supporting readiness evidence, not another production feature package.


## Private source preparation review

A three-file ignored metadata-only candidate is prepared, unbuilt/unrun. Public typed RPCs
avoid adding a raw protocol adapter; FieldPresenceVerified remainsfalse. Initial source review
catches generated Rpc.ModelPolicyState being treated as a legacy string and default unit values
being labelled reported. The owner corrects typed Enabled/Disabled/Unconfigured comparisons,
blank values to InvalidSdkValue and unknowns to OtherSdkValue before any build/runtime.
Corrected ProgramSHA256:CB70027824755848A1E151120623E0291E049BC4E7C58040A909CE794E42D066.
Both final source rechecks are pending. No catalogue or inference call is implied by source review.


Both corrected-source reviews close with no material findings. Root builds the frozen helper:
`dotnet build .relate/model-catalogue-preflight/model-catalogue-preflight.csproj -c Release --verbosity minimal`
from the recorder worktree. Original91774 terminates exit0,0warnings/errors,11.73seconds.
The SDK build downloads/checks the pinned1.0.109 CLI assets; no runtime is started by this build.

Root separately releases one explicit metadata process:
`dotnet run --project .relate/model-catalogue-preflight/model-catalogue-preflight.csproj -c Release --no-build -- --read-model-catalogue`.
It terminates with fixed Stage=Setup/Failure=Io; ModelCalls0,PriceUnitCalls0,InferenceAttempts0,
no original read/shutdown or private projection. The shell reports exit1; no assumption is made
about that wrapper versus nominal program return2. This is not a quota result or inference attempt.

Read-only output inspection finds the helper's explicit runtime path was incorrect: the requested
bundle is under runtimes/win-x64/native, not the assembly root. The setup file guard failed before
constructing/starting a client. The owner is correcting only the ignored explicit native-path guard
and plan; fresh source rechecks/build release precede any actual catalogue query. There is no
fallback to a system runtime and no unchanged-process retry. Alternative-model readiness remains
not reported. The setup failure remains retained; it is not counted as a model/catalogue response.


The asset-path-only correction closes both source reviews. Root rebuilds:0warnings/errors,
exit0,1.40seconds. Separate corrected invocation terminates4.47seconds,Stage=ModelCatalogue /
Failure=Io; ModelCalls1,PriceUnitCalls0, no projection. OriginalReadSettled andShutdownReturned
aretrue,cleanupfailure null,wait-exceeded flagsfalse. Exact-owned-native-executable inspection
reports0remaining runtimes after terminal shutdown.

The interceptor refuses3callbacks while models.list is in progress. The existing field is named
InferenceAttempts, but its implementation counts every HTTP/WebSocket interception without
classifying request purpose. These are3denied callbacks, not proven3generative attempts.
All are refused before forwarding; no session/Create/Send path exists. No catalogue data or
changed quota/entitlement is established. A source-only SDK interception audit is needed before
any metadata transport adjustment; no blanket relaxation or unchanged query retry is performed.


Pinned SDK documentation/source explains RequestHandler intercepts all model-layer HTTP/WS,
including sessionless startup catalogue/capability requests. No supported literal catalogue URL
was found; a guessed URL classifier is not introduced. Root approves a private-probe-only
correction using SDK standard transport for the same two documented metadata APIs. There is
still no session/Create/Send, roster, credential getter, quota, account, routing or billing API.
Native internal traffic remains not reported; fixed NoSessionApiCalls/NoSendApiCalls are code
boundary facts. Production handlers are unchanged. Both source reviews close that correction.

Its next build fails before execution solely on the SDK's GHCP001 experimental metadata types:
removing the old handler had also removed the narrow pragma. No stale denying binary is run.
The owner restores only the documented file-scoped GHCP001 suppression/comment, with all other
warnings-as-errors preserved. ProgramBB7413D85CD7B8BD3C0395E93D6286591423594BDDF87F0AADFC23EDF9C8A9F7
awaits diagnostic-only source rechecks and a fresh build. No metadata/entitlement result exists yet.


## Completed metadata read and limits

Both final source reviews close at Program SHA256
BB7413D85CD7B8BD3C0395E93D6286591423594BDDF87F0AADFC23EDF9C8A9F7.
The diagnostic-only pragma repair preserves warnings-as-errors otherwise. Fresh build exits0,
0warnings/errors,1.57seconds. The same explicit metadata command then exits0 in3.2765seconds.

The safe summary reports Stage=Completed, ModelCalls=1, PriceUnitCalls=1, SDK-mapped models24,
price units23, policy-enabled17, zero multipliers0, token-price-reported23, AiCredit units23
and NanoAiu units0. Private projection is saved; no raw IDs, prices or credential/account data
are committed. These are typed SDK projections, with FieldPresenceVerified=false. They are not
source-verified zeroes or proof of a free route or generative admission. AccountScope, BillingRegime
and InferenceEntitlement remain not reported. No private projection needs publishing for this result.

OriginalReadSettled and ShutdownReturned aretrue; cleanup failure isnull, both wait-exceeded flags
arefalse and CleanupUncertain=false. Exact-owned-native-executable inspection after completion
reports0remaining runtimes. No Session/Create/Send API calls were made; standard transport was
configured without a RequestHandler. Those are source-boundary facts, not a native traffic audit:
NativeInferenceActivityNotReported=true. There is no supported reason yet to claim another model
is usable or change production routing. The previous default-routed quota rejection remains valid
for that observed request; catalogue metadata does not establish present all-model exhaustion.


## Fresh strict quota-only availability check

While original D10 platform CI runs, one fresh private-state read uses the existing reviewed
command, without rebuilding or creating any chat/prompt:

```powershell
$quotaProbeState = Join-Path ([IO.Path]::GetFullPath('.relate')) ('quota-availability-' + [Guid]::NewGuid().ToString('N'))
dotnet run --project src/Constellate.Budget -c Release --no-build -- --read-copilot-quota-strict --state-directory $quotaProbeState
```

Root captures JSON privately in memory and emits validated classifications only. Exit0,4.2173s:
Available=true, FieldPresenceVerified=true,3windows,2unlimited,1finite exhausted usage-denied,
0finite with positive remaining. AccountScopeReported=false. Owned output-folder native runtime
inspection afterward reports0remaining. No amounts, bucket IDs, credentials or account identities
are published. This refresh proves neither all-model exhaustion nor an alternative usable model;
there is still no model-to-bucket mapping. No unchanged inference attempt or routing/account/
billing change follows this read. Native internal traffic is not audited by this check.
