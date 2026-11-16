# Explicit fixed-source inspection and final recording

`GetFixedSourceInspectionAsync` deliberately exposes verified copies of the accepted last Fixer
importer and original exporter. Its sealed handle binds this owner, original version objects and
the private accepted generation evidence. Byte access reuses `BaselineInspectionSource`, returns
clones and is excluded from default serialization. String representations contain no private
data. Possession is not proof that a human read source.

`RunFixedCheckAfterInspectionOnceAsync` is the explicit trusted local acknowledgement. It accepts
no paths, source, words, roles, revision or check selection. It creates no Interaction or approval.
One task is published and retained, including after failure/cancellation/close. Foreign/stale
handles reject admission. Once admitted, no rerun, repost or different selection is adopted.

Before inspection, and after acknowledgement before execution, the owner rereads accepted
generation prefix/content/receipt facts, exact composer mapping/words/current heads, all original
and Fixer source associations/full hashes, the failed baseline check, allowed issuance/native
starts, pure projection and actual stale query. Extra activity after accepted generation rejects
inspection. The check uses the last verified Fixer importer and the original exporter only.

The shared concrete sequence in `InspectedRecovery.cs` handles both baseline and fixed checking:
fresh owned directory, validated trusted dotnet, actual E at row17/Before, exact source/result/
assembly validation, retained original result and actual measurement, HTTP CheckRecorder,
canonical/evidence reread and pure check projection. Phase admission and revalidation remain in
their owners; no generic workflow, model control or recovery framework is introduced. Existing
baseline API/status names remain. `FixedCheckStatus.Recovery` reuses those scalar observations,
with separate nullable trace/stale confirmations. Recorded does not imply a passing measurement.

The original failed-check and generation guards stay strict. After a positive returned receipt
has independently matched canonical evidence, the fixed phase may exclude only that exact
receipt when revalidating generation. It separately requires exactly the original failed check
and final check. A committed response lost before receipt confirmation grants no filtering
authority and no retry. Actual measurement remains available after recording/readback/trace
uncertainty, even when it reports22 rows or a failed verdict. Build/exporter/boundary failures
produce no measurement; invalid returned identities remain private unconfirmed returns.

Actual `TraceAsync` paths are retained before validation. Every path must match the measured
Fixer artifact, original Fixer, approved revision, exact composer words and author you, original
Proposer and failed supporting check. Packet IDs must match canonical approved-rule issuance
before the selected artifact; the actual path set must cover those canonical packets. A late
issuance cannot become prewrite proof. The actual stale query/control isolation is checked again.
No source-consumption, client-receipt, model-use or durable read-proof claim is added.

Close cancels and drains the original check and active inspection reads before clients, host or
store are released. Public status never includes source, paths, identities, words, raw provider
errors or provenance payloads. Whole loop UI actions and actual model/native acceptance remain
separate. Tests use controlled coding with actual host/MCP/HTTP/Relate and deliberately inspected,
test-authored E sources. The real public R1/R2 case measures23/missing17 then24/24 with the original
exporter and actual word provenance; it is not evidence of model-generated source compatibility.

Verification on 16 November 2026: `dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~FixedSourceRecoveryTests|FullyQualifiedName~BaselineRecoveryTests' --logger 'console;verbosity=normal'`
returned 59 passed, 0 failed/skipped, exit 0. The full App command with `--no-build --no-restore`
and the same configuration/logger returned 260 passed, 0 failed/skipped, exit 0. No actual SDK,
authentication/model, model-generated source, native UI or reference-project execution ran.
