# A8 extension: observe the retained native readback wait

20 November2026. Diagnostic extension accepted after both final reviews within qualification.
Earlier bounded crash-capture diagnostics remain accepted in their scope. This extension follows
the actual current Windows Store299 failure and the independent narrow source audit in
[the recovery review](../reviews/2026-11-20-build-resumption.md).

Controlled14/0/0 and the one declared native2/0/0 pool pass under unchanged policies. The
recurrence stays quiet, so this experiment is stopped. The original Windows Store298/1 and
native wait cause remain required/open; no current whole-Store303 or solution/reliability claim.
See [the final evidence](../reviews/2026-11-20-readback-output-observation.md).

## Bounded work

The unchanged exact-words Markdown helper reaches ExitWait36ms after entry, cancels at its
existing20s deadline, sees its original native child still live and then reaps/joins it correctly.
One complete row/121characters are captured after cleanup; their arrival time is unreported.
Read-only mode and parent stdin closure are already present. No caller-context, argv, telemetry,
worker, timeout or version fix is justified by these facts.

Add only a nullable first-complete-output-line time and the character count sampled at failure
to the existing test-helper observation. Keep one stdout reader and preserve exact output bytes/
characters/newlines, the original query/parameters/read-only/stdin-close sequence,20s deadline,
strict zero-exit assertion and original-child/pipe cleanup. The observation must not complete
the operation early, change the error or treat JSON as native success. No production API or
general tracing framework is needed.

Cover that small observation with controlled held-output/EOF cases so it can distinguish a line
arriving while its original reader still waits for EOF, preserve exact captured text and retain
unknown timing before any complete line. Then run one declared affected readback pool with the
changed observation, preserving any first failure. If quiet, stop that experiment and report the
cause unproved; do not widen into repeated whole-solution logging runs. Both independent source/
evidence reviews remain required. Change production or a dependency only after measured evidence
justifies a concrete repair and its acceptance scope.

Only Store source/test ownership is used. Preserve the accepted A9 draft/branch before a new
branch. Keep native artifacts private/ignored; no Root/user live store, transcript, account/key,
UI, global setting or memory dump. Full Windows regression, native macOS/B7 and the current phase
stay open regardless of whether this diagnostic itself passes. Final H4/H5/H6/H10/freeze/release
gates and fixed dates are unchanged.
