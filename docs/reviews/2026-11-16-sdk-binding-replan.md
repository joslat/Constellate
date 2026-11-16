# SDK binding rule: evidence and proposed refinement

Status: implemented, independently reviewed and verified on one actual newly owned empty SDK session.
The earlier proposal/evidence below records the reasoning under delegated build authority. This is C's private acceptance boundary,
not a protected contract amendment.

## Measured evidence

The reviewed diagnostics are integrated in2afb244. `dotnet test Constellate.slnx -c Release
--no-restore` exits0:473 passed,0 failed,0 skipped; C144 replaces114. The earlier443-test checkpoint
09160db remains the latest verified Windows/macOS/Linux CI proof.

The coordinator ran exactly one second fresh isolated empty session via the same ignored probe:
`dotnet run --project .relate/sdk-empty-probe/sdk-empty-probe.csproj -c Release`. It reports:

| Fact | Observed SDK result |
|---|---|
| Creation | Matching generated identity acknowledged |
| History | Exactly1 event, exactly1 session start,0 other events |
| Start identity, working directory, producer | Each matches the required owned values |
| Start Git root | Not reported |
| Metadata lookup | Null; all metadata checks remain NotReported |
| Prior use | false |
| Model provider | Not reported |
| Strict old guard | Rejected with InvalidDataException; no binding granted |
| Cleanup | Local attachment disposed, owned deletion acknowledged, shutdown returned |
| Uncertainty / elapsed | false /0.89seconds |

No prompt, model/tool action, supplied credential, authentication flow, existing session or UI ran.
The first SDK attempt also acknowledged creation and confirmed owned cleanup; its uninstrumented
binding rejection did not identify the missing fields. The two earlier AHP uncertain resources
remain separate and are not adopted or retried.

## Primary-source limits

The pinned client is a thin nullable session.getMetadata call; null is a documented possible
result documented as metadata not found. It supplies no local/liveness proof and does not independently
disprove the separate creation/start evidence. GitRoot is optional.
Empty mode disables host Git operations and the shared cross-session session store, but source
documentation does not prove that either setting caused the metadata omission. Do not claim that
causal explanation or enable extra storage merely to make a presence check pass.

Sources: [nullable metadata call](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs#L1983-L2012),
[empty defaults](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Client.cs#L976-L989),
[configuration semantics](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs#L3978-L3989),
[optional context](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Types.cs#L4748-L4803).

## Proposed minimum proof and conflict rules

Keep the unforgeable owned handle, matching creation acknowledgement on the pinned application-owned
local runtime, one uniquely observed empty start with exact session ID and working directory,
expected producer and no reported prior use. A metadata lookup can never replace those start facts.
The generated workspace is independently initialized/verified before runtime creation; the exact
observed start working directory binds that workspace without inventing native Git information.

Allow only actual null/missing optional Git roots; reject non-null blank, whitespace, relative,
malformed or conflicting roots. Distinguish absent metadata explicitly with a scalar MetadataReported derived from a
non-null SDK result. Entirely absent metadata is optional; a present metadata object must have
the exact identity and working directory, the SDK-mapped local value and no supplied Git conflict.
Present-but-incomplete or inconsistent metadata fails closed. Its mapped boolean still does not
attest original wire-field presence. Unknown provider/Git/metadata facts stay NotReported.

Retain one shared evaluator for diagnostics and actual binding, existing bounded owned-only read/
cleanup serialization, and no binding authority from a diagnostic read. Preserve denial of prompts,
tools and authentication in this feasibility slice. Tests must cover absent versus empty metadata,
each required start failure, every supplied path/identity conflict, duplicates/conversation events,
prior use and unchanged diagnostic/ownership semantics.

This removes two self-imposed optional-presence requirements while preserving positive observed
identity/scope and all reported conflicts. It does not substitute a scripted session for the live
loop, weaken composer approval, grant a tool, establish a model provider or complete C. A newly
reviewed implementation and another controlled actual observation are still needed.

Correctness reviewer contract_tool_review and design reviewer lifecycle_design_review independently
accepted this route with the explicit presence, blank-root rejection, mandatory start, historical
observation and no-diagnostic-authority conditions above. They performed source/proposal review only,
not a live binding check. The implementation and actual result follow.

## Implementation, code reviews and actual proof

Implementationf3b829f is integrated in28a248c. Both reviewers closed the final seven-path code
without material findings. Explicit adapter metadata presence, inconsistent-absence rejection,
present partial/conflicting metadata, null-only optional roots and mandatory start/cardinality/
prior-use requirements satisfy the reviewed policy. The first45-case matrix ran22failed/23passed
before implementation. The final52-case matrix and existing coverage give196 AHP tests; Hooks4
also pass. Root's full solution run on28a248c exits0 with525 passed,0 failed,0 skipped.

The coordinator then ran exactly one third newly owned empty SDK session through the same ignored
probe command. Actual diagnostic output reports1event/1start/0other, exact start identity/workspace/
producer matches, MetadataReported=false, metadata/Git checks NotReported, AlreadyInUse=false and
ModelProviderReported=false. StrictBindingAccepted=true; the separate ObserveBindingAsync returned
the owned binding and set BindingVerified=true. Final phase complete, Failure=null, own local
attachment disposed, own deletion acknowledged, shutdown returned, WasUncertain=false;0.92seconds,
exit0. A separate process check found0 children at the owned probe/recorder executable paths.

No prompt, model/tool call, supplied credential, authentication flow, existing session or UI ran.
This proves the minimum observed identity/workspace route on this Windows pinned runtime. It is a
historical attestation of that empty session, which is now closed, not continuing liveness, a
reported Git/model-provider value, private MCP attachment, live recorder or whole C completion.
The next scoped component attaches the fixed private bridge to another still-owned verified session.
