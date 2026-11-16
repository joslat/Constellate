# Applied contract review and resolution

16 November 2026. User-approved P1-P9 plus [standing autonomous build authority](../build-authority.md).
Independent reviewers: plan_scope_review (correctness) and contract_design_review (design), neither
an author of the applied C# implementation. Both reviewed the applied code/docs and re-reviewed fixes.

## Findings and decisions

| Finding | Resolution | Verification |
|---|---|---|
| Payload times could disagree with the event | Compare primary times by DateTimeOffset instant; approval may cite earlier captured words, never future words | Five primary-site regressions, offset equivalence and prior/future interaction cases |
| Missing role forced an invented observation | Optional/null SessionStarted.role and nullable StaleHolder.Role | Missing/null role cases and nullable projection contract |
| Fault/missing row ids exceeded read DTO range | Positive Int32 row identifiers; nonnegative Int64 rowCount | Overflow and valid boundary cases |
| read_decision could claim hook/composer routes | tool returned only; separate bounded recall/hook payload and existing composer form | Route/basis and packet-bound cases |
| Direct duplicate JSON checks leaked JsonException | Stable MindStoreException invalid_input from all public helpers | Four direct entry-point cases |
| User-stated bootstrap could omit approved state | Explicit approved state; omission/default proposed only for inferred assumptions | Missing/wrong state cases |

The trusted helper recall shape was added under delegated authority to support the required helper
packet path without pretending it called read_decision. It remains structurally recognized data,
not authorization to project a delivery. No authorizing capability comes from How or payload text.

Coordinator recorded 21 regression cases failing before the fixes and the full 54-case contract
suite passing afterward. Whole solution verification then passed with 0 warnings/errors and 63
passing tests; the real-store replay proof is intentionally skipped until A supplies the store.
See [full regression/build output](2026-11-16-contract-regression-output.md) and
[schema/application output](2026-11-16-contract-application-output.md).

Both independent reviewers accepted the corrected implementation with no remaining material
findings in scope. Runtime transactional authorization, unsupported-version refusal, actual replay
and platform behavior still require A/B/integration evidence; static review does not establish them.

## Ran and not run

Coordinator ran the commands recorded in the linked evidence. Reviewers inspected code/docs only.
No reference project was built, executed, copied or changed. No implementation track is accepted
by this contract review. The schema/event metadata stays separate from story-node properties.
