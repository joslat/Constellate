# Bridge-record read-sharing repair plan

25 November 2026. Scoped Hooks test-helper repair within H14 qualification; no implementation
yet. The original d9f980b full run is terminal and preserved: 2,888 executed, 2,887 passed,
one failed, zero unexecuted across eleven linked suites. Store325 passes. Test stage exits1;
SDK/Relate/restore/build exit0. No later helper/kit/replay stages ran. Source remains clean and
all9reviewed pins match. Original failed JSON SHA256:
4FCDF046C0215F1BC544FC3ED2CC28937D97855468977A49E14827CBF8C9B1B2.

The fully rehashed archive retains94sourcefiles plusinventory,20,907,383bytes. SHA256:
71704AC1E354EA33506E2EDAC511DC56607A998C719FC07D3996F024DDACFE71.
Original source, runtime/evidence and archive are not overwritten or relabelled.

## Observed boundary and uncertainty

The only failure is the ClaudeCode/qualification.rule synthetic-native bridge integration
case. FileStream Open/Read/FileShare.Read throws a sharing IOException at
StandardCliQualification.ReadAsync163 via ObserveBridgeAsync110. The producer already
serializes, flushes and closes a CreateNew pending file before non-overwriting File.Move.
Neither a partial/open data writer nor the original lock holder is established. Hooks code
is unchanged from the previously accepted H13 source. No causal link to the notice matcher
or storage pressure is inferred.

## Conditional bounded candidate

Both independent read-only analyses support first reproducing a DELETE-access sharing
conflict on Windows. Use an owned live fixture child and valid private-GUID identity.
Publish complete closed pending bytes while a DELETE-only native handle remains held across
rename. Require the old observer to fail specifically with sharing violation32. Only then
change the test-helper reader to FileShare.Read|FileShare.Delete, retaining FileAccess.Read.
Require exact live PID/creation stamp, retained original handle/exit task and unchanged strict
JSON bounds/schema/duplicate/EOF checks. An active WRITE-access holder must remain refused.
No DeleteOnClose, broad IO retry, delay, timeout increase, post-exit admission or production
change. The original historical holder remains unconfirmed even if the mechanism reproduces.

Use a separate owned C test checkout based on d9f980b. Run deterministic RED, focused native
sharing controls and the original three bridge integration cases, then complete Hooks checks.
Obtain both independent source/component reviews before integration and new clean full
qualification. All original failed runs stay retained. These controlled engineering regressions
do not count as the user's no-mock joint harness/app acceptance.

Primary API reference: https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew
