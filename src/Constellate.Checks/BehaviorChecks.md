# Observed behavior checks

This E slice uses the unchanged AgentEval1.0.0-rc.2 NuGet package (MIT) for actual tool/key
assertions. It creates no model, agent run, transcript, database or ledger write. Constellate's
adapter is fresh code. Reference ToolUsageAssertions/WorkflowAssertions, Abstractions models
and trace recording/replay sources were consulted read only; the design's old Models folder
reference had moved to AgentEval.Abstractions. No reference project was built/run/changed/copied.

`RuleIssuedBeforeWrite` must receive canonical records from the authenticated/in-process store
read boundary. It checks increasing positive sequence, unique workspace/source identities,
matching receipts, metadata and the shared structural validator before evaluating. Receipt
consistency is not an offline signature or permission grant. Only applied, Observed facts in
the exact workspace/session qualify; reported/inferred/raw data cannot prove live behavior.

AgentEval checks `read_decision` and its recorded key on the required revision's host-served
results. Missing/wrong tools remain NotReported, including under ambient soft assertion scopes.
SourceIds identify result evidence, not a guessed native tool call id. A file observation is not
invented as a tool call; canonical Seq orders the actual issuance and exact artifact version.
Late source timestamps cannot reverse host observation order. A later read is a counterexample;
missing reads/writes are unknown. A pass establishes issuance before observed write, not model
use or transport acknowledgement.

`ControlBytesUnchangedAsync` compares a full baseline SHA-256 with freshly read file bytes.
Changed bytes fail, equal bytes pass, and missing/inaccessible bytes or an illustrative short
digest are NotReported. It explicitly does not prove absence of intermediate/reverted edits.
The caller must capture the baseline at the intended start; this method cannot attest when a
caller-supplied digest was acquired. Whole E still needs complete live workflow evidence.

Ran in the fixture/checks worktree:

```powershell
dotnet test tests/Constellate.Checks.Tests/Constellate.Checks.Tests.csproj -c Release --no-restore
```

25 passed,0 failed/skipped: original13 receipt/measurement tests plus12 behavior cases. A focused
malformed-payload case first failed with MindStoreException, then passed after the evaluator
handled unusable evidence as NotReported. Tests cover ordering/late clocks, exact revision,
scope, raw/reported/inferred records, missing writes, receipt mismatch, duplicates, malformed
payloads, wrong tool names, actual byte changes and missing files.

Not run/done in this slice: evaluating the real HTTP/MCP/Relate loop with these new methods,
behavior-check receipts through the host, live harness/full capture, cross-platform integration
or whole-track acceptance. The existing recovery recorder/fixture acceptance remains unchanged.

## Known-result receipt increment

Known behavior results now carry their exact target ArtifactId. BehaviorMeasurement submits
only Passed/Failed for that target through the existing CheckRecorded contract and /checks.
The payload contains id, passed, at and Artifact.id; row counts, missing rows and fault locations
are absent because these behavior checks did not measure them. NotReported is never encoded
as false. Current-control failure targets the newly observed current-version identity; a caller
must obtain its independent observer registration before submitting it, rather than attaching
new bytes to the baseline artifact.

Both recovery and behavior submission share the existing registered id/digest check, source
rehash and explicit HTTP200/applied/canonical receipt verification. The check recorder still
cannot invent FileWritten. Six new recorder cases bring Checks to31 passing tests,0 failed or
skipped: exact shape/target, unknown/mismatched rejection, applied/raw-only receipts, and changed
source before submission. Independent correctness/design reviews accepted this increment.

The prior function slice also passed the real HTTP/MCP/Relate/recovery-process loop once through
the coordinator's integration assertion. Behavior receipt integration and cross-platform reruns
for this new recorder method are still due; no real harness or whole E acceptance is claimed.
