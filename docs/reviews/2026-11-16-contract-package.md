# Contract recommendation package review

16 November 2026. Target: [contract-decisions-v1.md](../contract-decisions-v1.md).
Baseline: current untracked planning/protected drafts, before any implementation track starts.
This is review of a proposal, not approval or acceptance of a completed implementation track.

## Reviewers and scope

- contract_event_review: independent read-only correctness analysis of OPEN 1-18, then review
  and re-review of the combined event/store/proposal/export recommendations.
- contract_tool_review: independent read-only tool/identity/protocol analysis of OPEN 19-27 and
  the missing reads, then review and re-review of the combined tool/receipt/helper recommendations.
- plan_scope_review: separate planning/ownership audit recorded in 2026-11-16-plan-readiness.md.

## Material findings and resolutions

| Finding | Resolution in the proposed package | State |
|---|---|---|
| Delivered assumptions could be rewritten when confirmed | P5 preserves text/basis once HEAD or issued; confirmation creates a superseding revision | Accepted on re-review |
| Initial assumption confirmation could conflict with its own installed head | P5 expects that candidate as current head for the initial-assumption branch | Accepted on re-review |
| Retried approval could fail its stale-head test after succeeding | P5 uses workspace/candidate/Interaction identity and checks its committed receipt before the old head | Accepted on re-review |
| Six-method interface cannot serve required queries/tailing; provenance is multi-row | P3 proposes four explicit reads and a collection result on the single store port | No material objection at proposal scope |
| Raw-only projection and export recovery were not visible in result shapes | P1-P3 expose canonical event, immutable receipt and separate current projection/export metadata | Resolved on re-review |
| Canonical retry comparison and mutable fields were unclear | P1 specifies host normalization, object/array/string/numeric comparison and excluded metadata | Resolved on re-review |
| Receipt lookup and externally asserted ToolReturned could bypass trust | P1/P2 require current capability checks and independently authorized delivery/check projection | Resolved on re-review |
| Cross-route check deduplication was ambiguous | P7 preserves one Check/content invariant; stable check retries append nothing, new generic SourceIds may preserve distinct raw observations | Resolved on re-review |
| Helper recall anchors and exact routes were omitted | P9 includes the three project routes and bounded optional anchors without a traversal claim | Resolved on re-review |
| Generic callers could preempt implicit SourceIds | P1 reserves the host: namespace and enforces source ownership before lookup/append | Final explicit condition applied by coordinator |
| Helper remember retries could duplicate captures/timestamps | P9 derives workspace/session/turnId identity, reuses jobId/event/time and rejects changed content | Final explicit condition applied by coordinator |

The tool reviewer accepted the corrected wording for user review conditional on the final two
identity sentences, now applied. The event/store reviewer found no remaining material problem in
its reviewed sections. Exact protected C# result/signature definitions still need review against
the approved behaviors before implementation. No review substitutes for the user's contract decision.

## Source-inspection limits

The helper protocol findings came from read-only AgentMemory source and its coding contract,
including CodingTurnHook, CodingHookHttp, CodingHookContext, CodingSessionStartHook, CodingAnchors
and CodingHookAnchors. No source was copied or executed. The installed-helper spike, real Relate
constraint tests and all implementation acceptance tests remain unrun for this proposal.

## Ran and not run

Read-only document/source inspection and two rounds of proposal analysis ran. The coordinator
edited planning documents only. No build, unit/integration test, reference-project execution,
Git mutation, protected-contract edit or implementation track ran as part of this review.
