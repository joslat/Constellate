# Native integration qualification workload

Selected19 November2026 under the standing [build authority](build-authority.md), following
[execution rules](execution-rules.md). This defines the candidate test workload. It does not
explain or repair any historical failure.

## Selected candidate profile

| Suite | Parallel collections | Maximum parallel test threads | Algorithm |
| --- | --- | --- | --- |
| App | Enabled | 4 | Existing conservative algorithm |
| Store | Existing enabled policy | Existing4 | Existing policy |
| Other suites | Existing policy | Existing policy | Existing policy |

Before this profile, App inherited xUnit3.2.2's hardware-derived maximum. Separate App collections can
each start independent Relate, HTTP, Git and build owners. That framework scheduling choice
is not a product requirement to operate one App workspace per logical processor. The current
product scope is one loaded workspace; supported parallel sessions/worktrees and intentional
ownership/contention scenarios remain explicitly exercised inside their tests.

A fixed App collection budget makes the workload reproducible across developer machines and
runners. Four is selected once, before execution, as a small fixed fixture budget consistent
with Store's established value. It is not a measured resource limit, an optimum, or a promise
of four native processes. A test may deliberately own several concurrent operations.

Both independent correctness/design assessments find this a legitimate candidate specification,
subject to the conditions below. Hardware-derived fanout is not itself an acceptance criterion.
No observation establishes resource exhaustion as the cause of the earlier failures.
The [official xUnit parallelism guidance](https://xunit.net/docs/running-tests-in-parallel)
distinguishes test-internal concurrency from collection scheduling.

## Conditions

- Preserve all509 App cases and2839 current solution cases, their assertions, deadlines and
  cancellation/cleanup requirements. Preserve collection parallelism and every intentional
  same-store, worktree, held-operation and original-owner concurrency test.
- Add only App's runner configuration and output-copy wiring. Preserve the existing algorithm.
  Make no production, timeout, retry, wait, provider, global scheduler or Store policy change.
- Pin the configuration and compiled candidate. Verify the output copy's hash and the runner's
  effective four-thread/conservative settings with no thread/algorithm command-line override.
- Run one complete exact-candidate qualification, including App509, all eleven suites, separate
  preflight, both replays and source/output stability. Do not assemble a whole pass from scoped
  results or reduce the cap repeatedly until a run becomes green.
- Retain all default-policy failed runs and unresolved Memory/Git/cleanup causes. A passing
  candidate qualifies this declared workload; it cannot retrospectively accept those runs or
  prove a performance cause. Any canonical-data, approval, ownership or cancellation defect
  remains required regardless of the test budget.

The existing LiveLaunch collection remains nonparallel as already configured. This profile
does not turn native/headless tests into native desktop or new-person evidence, supply a Mac,
advance the feature phase, or close B7/freeze/release by itself.

Implementation and copied/effective-setting verification pass both source audits. The source
and output configuration hashes match, all509 cases are discovered, and the runner reports
four threads with conservative scheduling. Reviewed candidate80d9d3b is pinned/pushed and its
complete Windows qualification passes2839/0/0 across eleven suites, separate71, both keyless
replays and stable source/output pins. Exact-candidate native Linux App4 qualification also
passes the complete protocol. Both final combined correctness/design audits accept the declared
Windows/Linux workload with no required findings. Native macOS, full B7, native/manual UI,
new-person/H10, freeze and release acceptance remain pending. No historical cause is proved.
Evidence is recorded in [the current qualification review](reviews/2026-11-19-release-candidate.md).
