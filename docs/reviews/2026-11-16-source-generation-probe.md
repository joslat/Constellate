# First actual source-generation probe

Status: coordinator helper implemented and independently source-reviewed; **not built or run**.
It depends on C phase2b's public API, which is still in implementation and requires separate frozen
correctness/design reviews before integration/native use. Follow the reviewed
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
