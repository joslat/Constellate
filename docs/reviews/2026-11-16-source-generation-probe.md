# First actual source-generation probe

Status: coordinator helper built against the accepted C API; first actual fresh send is acknowledged
but inference is rejected by the ownership gate before source generation. Cleanup confirms; a
source-backed compatibility refinement is under investigation. Combined solution passes861 tests.
Follow the reviewed
[two-role integration plan](../tracks/live-source-integration.md).

## Scope and dispositions

The three ignored coordinator files are under .relate/sdk-source-preflight: Program.cs,
GenerationPrompts.cs and sdk-source-preflight.csproj. They are diagnostics, not the public production
startup command; that deliverable remains open. No generated source or transcript enters Git.

One fresh host/Relate/owned SDK run executes importer then control, using only the accepted public
facade. It preserves original facts, actual file callbacks/receipts and immutable snapshots. The
control reads its exact key, proposes only on definite not_found and gets only its pure interface.
No prompt retry, human approval, source compilation, canonical source substitution or native UI
path exists. It ends awaiting manual source inspection before the independent fixture runner.

Correctness contract_tool_review found a required failure-reporting defect: event/source counts
were initialized to0 but populated only after both executions, so early failure could misreport
unobserved records as zero. Explicit full-pagination/source-verification flags now gate nullable
CanonicalEvents/VerifiedSourceVersions. Unrun PresentationVerified is null. Actual returned file
receipts are separately counted and retained with completion flags in a private manifest, including
on failure. The original failure is preserved; teardown independently attempts coding, host, store
and Relate, keeping receipt clients alive through coding cleanup.

Correctness recheck closes with no remaining required findings. Design lifecycle_design_review
also accepts the three-file scope and the reporting correction, with no required findings. Both
read source only; neither built, tested or ran native/auth/model/UI actions. Ignored-file status
was checked. Unknown control-audit and native-tail coverage cannot become complete isolation/tail
claims; reported-timestamp-to-receipt deltas are not independently measured transport latency.

Reviewed SHA-256 values, read with Get-FileHash -Algorithm SHA256:

| File | SHA-256 |
|---|---|
| Program.cs | 183A6D386B08DE8587575EA8B72780C0FA9DBA8503A1413212AC67B2FB27E8E0 |
| GenerationPrompts.cs | 03A2DB84ED971099992A85ECE453A5EEB1183124075F3CA13B3F78C909F240E7 |
| sdk-source-preflight.csproj | 6FEBE977D66FD481ACCADFC57040C715A08D1D56AC1672A28E8ED0141DD8DD15 |

Next: finish/review/integrate C; compile this helper against that exact API; resolve build issues
and review material changes; run one fresh generation attempt. Inspect the actual bytes before
any exact-source recovery experiment. No model-generated artifact or recovery outcome is claimed.

Coordinator now runs `dotnet build .relate/sdk-source-preflight/sdk-source-preflight.csproj -c Release
--verbosity quiet` on e8d887d: exit0,0 warnings/errors,3.58seconds. No source change from the
reviewed hash freeze was needed. Actual `--generate` execution remains next, after the verified
combined solution/replay and separate actual no-model production startup.

## First actual send: rejected before source generation

Coordinator runs the reviewed helper once on entirely fresh owned state:

```powershell
dotnet run --project .relate/sdk-source-preflight/sdk-source-preflight.csproj -c Release --no-build -- --generate
```

The command exits1 at execute-Importer,5.39seconds. Original SendAcknowledged=true, but its first
HTTP request is denied: HttpRequests=1, HttpDenied=1, McpDenied=0. SDK-mapped native session matches
the original handle. No valid HTTP AgentId/AgentInvocationId/ParentAgentId is reported by the fixed
diagnostics; those booleans do not distinguish absent fields from malformed values. The gate's
required valid root AgentId therefore cannot pass. No provider forwarding/source write/control
send, generated source, fixture compilation, human input or UI is claimed.

Importer remains Unconfirmed/WasUncertain=true; later roles stay NotStarted. Abort, accepted source
drain, recording receipts, exact native deletion, every bridge stop and runtime shutdown acknowledge.
Recording reports61 committed observations,0 pending/overflow/unavailability; full canonical event
collection/source verification remain null because the helper did not reach those stages. All four
original sessions close. Read-only scoped checks confirm0 remaining owned processes/descriptors.
Sanitized intent inspection finds an abort but no user/assistant message kind; denial may precede
emission, so this is not evidence for weakening message correlation or changing System provenance.
Native-tail completeness remains not reported. The failed run is retained, never retried/adopted.

Next: inspect pinned optional actor semantics and the existing root-only/no-child capability set.
Propose the smallest justified compatibility change under the delegated authority, independently
review it, add regressions and repeat full affected checks before a **new** owned native attempt.
Exact original-session routing and reported child/conflict rejection remain mandatory; missing
actor identity must stay not reported. Do not fabricate actors or relax message correlation from
this pre-emission failure. Production source acceptance and the full human story remain open.
