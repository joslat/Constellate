# Observed behavior assertions and exact-artifact receipts

E implementations940fd9a and4914b16 are integrated. Fresh adapters use the published AgentEval
package to assert a canonical Applied/Observed rule issuance before an exact artifact version,
and compare actual control bytes with a full SHA-256 baseline. Missing, malformed, raw, reported
or inferred evidence yields NotReported. Read-after-write fails the ordering assertion. Byte
equality proves the compared versions, not the absence of intermediate or reverted edits.

Known Passed/Failed results can become a Check only against the exact independently registered
artifact. The recorder rehashes its current bytes, checks identity/digest and requires the actual
/checks receipt. Unknown results are not submitted as false. No row/fault measurements are made up.
Control failures need an independently observed current version; the baseline cannot bypass hashing.

Independent correctness reviewer contract_tool_review and design reviewer lifecycle_design_review
closed both slices. A malformed-payload regression first failed with MindStoreException and was
fixed to return NotReported. The assertions added12 cases (25 Checks total); receipts added6
more (31 total), all passing with0 failed/skipped. The fixture suite remains10 passing tests.

The coordinator added actual integration assertions to RealLedgerFlowTests: both observed behavior
results are Passed, go through the real recorder/HTTP/host/Relate path, return Applied and resolve
to the exact artifacts with RowCount absent. The focused integration test exits0; the complete
`dotnet test Constellate.slnx -c Release` run exits0 with413 passed,0 failed,0 skipped. These two
extra measured events do not alter the authored21-event replay contract. Independent correctness
reviewer contract_tool_review inspected the coordinator's final diff and found no material issue:
canonical ordering, authenticated receipt path, registered/rehashed artifacts, store rereads and
absent synthetic row measurements support the asserted behavior. It did not rerun the full suite.

Not run: behavior checks against actual live model-produced source, latest three-platform CI or
whole E acceptance. The controlled fixture uses compiled known R1/R2 bytes; it is not model authorship.
