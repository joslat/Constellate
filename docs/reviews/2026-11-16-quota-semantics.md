# F3 quota semantics and comparison safeguards

F3 follows accepted D10 within the same live-loop phase; its bounded policy increment is now accepted. Read-only audit by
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
Author verification reports meaningful runtime RED:2 failed,0 passed,0 skipped,exit1.
After the bounded correction:27 focused and72 full Budget tests pass,0 failures/skips,exit0.
The four-path candidate is frozen as3d21fc54d1c232d10da762ada1b9430496daa9fb, based on47a8b4f.
At that freeze, independent correctness/design reviews and integration were pending; current
results appear below. The240a9fd-to-3d21fc5
follow-up changes only inline historical documentation; Root source/test identity, clean scope
and whitespace guards pass. Reviewers use the final commit; tested binaries remain unchanged.
Exact commands/outputs are retained in the candidate component QuotaReader.md. No SDK/runtime/
model/UI query ran in these tests.

## Planning clarification

F3 verifies semantic policy and comparison safeguards. F4 owns the gauge and the actual
same-account/observation-window comparison with a supported Copilot account display. That
comparison remains unrun; current computer-use restrictions are preserved. Missing reset and
session-share evidence must be shown as not reported, not replaced with an example number.
The live gate still requires the observed gauge and actual story; this clarification moves no gate.


## Final independent reviews and integration

Both reviews close at3d21fc54d1c232d10da762ada1b9430496daa9fb with no required findings.
Correctness: contract_tool_review verifies actual-reader defaults, separate confidence/percentage,
unknown/stale/unlimited guards, source/account/period comparability and exact Int64 deltas. One
independent documented focused command, adding --no-build --no-restore, passes27/0/0, exit0,
61ms tests/1.6595s command. Design: lifecycle_design_review accepts the two minimal init properties,
pure policy boundary and truthful current/history wording; source-only, no test execution. Both
verify exact four-path scope, clean frozen tree, whitespace and doc-only final follow-up.

Root merges the exact candidate as84b8b79. Complete solution build:

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:1
```

Original35207 terminates exit0:0warnings,0errors,13.81s. Integrated Budget verification:

```powershell
dotnet test tests/Constellate.Budget.Tests/Constellate.Budget.Tests.csproj -c Release --no-build --no-restore --logger "console;verbosity=minimal"
```

Direct terminal exit0:72passed,0failed,0skipped,800ms tests/2.513s command. Integrated Budget
inputs exactly match the reviewed candidate. App has no Budget project reference; no other
production project references Budget at this point. App/replay runtime inputs, fixture/story,
pinned Relate, shared build inputs and CI configuration remain byte-identical to verifieda9b27ac
(path-scoped git diff --quiet exits0). Accordingly no unchanged local whole-suite or authored
replay repeat is run; both reviewers' verification scopes are preserved. At that integration stage, current platform CI was still required and the full verified baseline
was a9b27ac1272/0/0;72 component passes were not substituted for a full-solution result. The
subsequent terminal platform evidence below supplies the new1285/0/0 current-source result.

No actual SDK/quota/model/auth/native UI or reference execution accompanies the fix/tests.
Reset/account attestation, independent account-display agreement, F4 and whole live-phase/track
acceptance remain open. Legacy and typed readers continue to report confidencefalse/accountnull.


## Increment accepted

Reviewed checkpoint7dc553f is published. Original
[CI43935109933](https://github.com/joslat/Constellate/actions/runs/43935109933) completes successfully:
Windows133537547267,macOS133537547074,Linux133537546572. Each decoded log contains11suites,
1285 passed,0 failed,0 skipped; all3 build/freshness checks pass. Runtime/test/build/CI inputs
match integrated84b8b79 exactly. Both final source reviews are closed. F3's bounded semantics/
safeguards increment is accepted; no whole-track or whole live-phase completion is inferred.

Actual reset/account attestation and supported same-account/window display comparison remain
unproved and must be represented as such. At F3 acceptance, F4 became the next active package.
F4 implementation/actual acquisition is now verified; required independent comparison remains
explicitly blocked under F8. C7 route qualification is active within the same live phase. No new source query, native UI or model
call accompanies this acceptance record.
