# F3 quota semantics and comparison safeguards

Active after accepted D10; this is part of the same live-loop phase. Read-only audit by
`contract_event_review`, followed by a bounded Budget source/policy increment. F4 rendering
and actual account-display comparison remain separate acceptance work; no requirement is cut.

## Evidence and limits

The pinned SDK1.0.31 exposes both the legacy account quota method and richer owned-session
quota observations. The latter distinguish acquisition, observation and quantity kinds, units,
observation time and optional budget/reset metadata. A provider ID alone does not prove account
continuity. The installed XML and [pinned generated schema](https://github.com/github/copilot-sdk/blob/v1.0.31/dotnet/src/Generated/SessionEvents.cs#L8229)
were inspected without runtime calls. Current [official usage guidance](https://docs.github.com/en/copilot/how-tos/copilot-sdk/features/usage-and-billing)
separates account entitlement from session cost; advisory/admission observations cannot supply
an authoritative percentage. Optional reset metadata is independent of reported percentage.

The legacy reader verifies original fields but establishes neither account binding nor the
meaning of its actual reset timestamps. [CLI issue4504](https://github.com/github/copilot-cli/issues/4504)
reports fetch-time reset values on1.0.80; [SDK issue2619](https://github.com/github/copilot-sdk/issues/2619)
reports caching on1.0.83. Those reports do not prove1.0.109 has either defect. Keep literal values
and label the result as allowance reported at acquisition, without promising backend freshness.
Do not infer the active billing regime, credits or inference entitlement from legacy field names.

The [CLI reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-command-reference)
and [official usage-display guidance](https://docs.github.com/en/copilot/how-tos/manage-and-track-spending/monitor-ai-usage)
do not establish a standalone noninteractive monthly-allowance display comparison here. Session
`/usage` metrics are a different measurement. SDK-to-SDK equality is not independent display
acceptance. No invented prompt/CLI flag, credential getter, roster or UI query is introduced.

## Bounded implementation

- Keep a validated, fresh acquired percentage available when reset metadata is absent, elapsed
  or unverified. Preserve source dates in the original window; do not invent a future period.
- Represent reset-semantic confidence explicitly. Existing legacy/typed readers leave it
  unverified. Expose no usable reset/countdown or period delta from unverified reset metadata.
- Retain strict missing/defaulted-field, invalid/unlimited/stale/future and exact-count behavior.
  Trusted deltas still require same source/account and known unchanged future period, and remain
  account-wide observations that may include concurrent use. Actual account scope remains null.
- Use source-backed regression tests: first reproduce a fresh percentage being hidden solely
  by an elapsed reset; test reset confidence and elapsed/missing resets independently of percent.
- Stay in Budget source/tests in the owned worktree. No provider-reader framework, new runtime
  acquisition, adapter/UI/contract changes, model calls or billing/routing changes in this increment.

Correctness and design reviews, focused/component verification and integration remain required.
No implementation or test result is claimed yet.

## Planning clarification

F3 verifies semantic policy and comparison safeguards. F4 owns the gauge and the actual
same-account/observation-window comparison with a supported Copilot account display. That
comparison remains unrun; current computer-use restrictions are preserved. Missing reset and
session-share evidence must be shown as not reported, not replaced with an example number.
The live gate still requires the observed gauge and actual story; this clarification moves no gate.
