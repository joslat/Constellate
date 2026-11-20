# A9: pinned-engine release snapshot capability

20 November2026. Bounded capability accepted after both final reviews inside qualification.
The [recovery review](../reviews/2026-11-20-build-resumption.md) explicitly replaces A9's former
freeze gate with accepted Presence; A5 remains its direct technical predecessor. Windows/Linux
App4 qualification is accepted at80d9d3b. Full portable B7/native macOS remains blocked.

The new three-case capability passes on Windows and native Linux; both public replay pairs
pass, and a Windows-created bundle is inspected read-only on Linux without changing its bytes.
**The current Windows Store regression remains failed298/1/0 of299**, with the unchanged native
Markdown readback timeout preserved. Linux Store299 passes. Accepting A9 does not accept that
Windows run, prove a causal separation or close Track A/the phase/B7/freeze/release. See the
[final evidence and disposition](../reviews/2026-11-20-build-resumption.md).

## Scope

Prove the smallest reusable route from an isolated, closed Constellate ledger to an inspectable
single-file Relate bundle. Prefer real-engine integration checks and an exact CLI recipe.
No current consumer needs a new public snapshot service; introduce no project, contract,
database, general export framework or model operation. Store owns its source/tests; Root owns
the integration and this documentation. Preserve the existing Store worktree's accepted draft
before changing branch. Reference projects are unnecessary and remain untouched.

Pinned Relate1.0.1's measured help specifies:

```text
relate clone SOURCE DEST
```

Each side may be a native directory or a single-file bundle ending in`.rl`. The command reads
the LSN visible at open, does not follow, and says it does not write the source. Query help
supports`--database PATH --read-only --jsonl --no-agent-mode`. Use structured argument lists,
the existing checksum validation and bounded owned-process runner; do not invent flags.

## Acceptance

1. Populate only an owned isolated store from the committed21-event authored fixture, labelled
   design data. Capture exact canonical events/receipts/dispositions, schema, heads and the three
   headline-query witnesses, including passing24/control and the approved words.
2. Close/join the original Store/process before cloning its directory to a fresh owned`.rl`.
   Inspect the bundle through the measured read-only CLI route. Restore it to a separate fresh
   directory and open it normally (not Replay:true, which correctly rejects nonempty stores).
   Assert exact preserved canonical history/schema/query results and independent physical paths.
3. Reopen the original and compare its canonical facts. Check the bundle remains byte-identical
   through read-only inspection/restore. Test actual existing-destination refusal/no overwrite
   and invalid-source failure with positively owned sentinels; measure the pinned command's
   behavior before promising it. Never promote a nonzero/partial result as a complete snapshot.
4. Reuse the accepted native runner's cancellation/cleanup ownership. No public asynchronous
   snapshot adapter is introduced in this test-only increment; do not claim new cancellation
   or exceptional-kill guarantees from a test helper. Any necessary production adapter must be
   proposed with its concrete consumer and reviewed before implementation.
5. Run the new real-engine acceptance cases, appropriate current Store regression coverage,
   the unchanged public keyless replay witnesses, and two independent final correctness/design
   reviews. Record exact source, OS, commands, exits and stable pins. Reuse unchanged accepted
   component evidence; reserve the next entire-solution qualification for stable integrated
   candidate source. Do not sum component results into a new whole-solution pass.

All outputs stay under ignored, owned test directories. No Root live store, transcript,
credential, new model/account/reset operation or UI launch is part of this package. These are
capability tests, not H4's final snapshot or H10's fresh frozen-build/human-approval evidence.
H4/H5/H6/H10/freeze/release remain gated, and native macOS remains honestly unrun.
