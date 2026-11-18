# F5: reported allowance across harnesses

18November2026. The second-harness phase passed both final audits at779c49d. This is the
first implementation package in the budget/hand-over phase. Follow
[execution rules](../execution-rules.md) and [track F](F-budget-and-handover.md). Memory,
presence, hand-over launch and reset spending remain later work.

## F5-A: nullable observations and unchanged Copilot guarantees

The installed schemas expose percentage-only windows. Existing `BudgetWindow` requires
Copilot request counts and flags, which cannot be invented for other sources. In the existing
Budget project, make request counts, remaining percentage, unlimited and overage fields
nullable. Optional duration/display label may be added without changing current constructor
call sites. Do not introduce a parallel gauge framework or a provider class hierarchy.

- Null means not reported. Literal zero/false remain literal observations.
- Gauge only a valid reported percentage. Keep the tightest eligible window and80% threshold.
  Unknown unlimited status does not manufacture unlimited entitlement; known unlimited retains
  its existing no-percentage presentation.
- Validate every present number; never clamp malformed source data or convert missing data to0.
  Counter deltas need both literal counts, comparable entitlement/account/source/period and
  the existing verified reset boundary. Percentage-only input cannot become request counts.
- Keep strict Copilot acquisition's required original-field/type checks unchanged. Nullable
  domain fields do not relax vendor parsing or grant original-field attestation to typed defaults.
- Preserve acquisition age, unknown backend freshness, literal reset dates and the distinction
  between a usable reset time and proof that a stopped session recovered.

F owns only `src/Constellate.Budget/` and its tests in the clean `track/budget` worktree, now
based on779c49d. Build/test that component; do not edit App consumers. Root coordinates minimal
nullable formatting compatibility after this API is independently reviewed, before integration.
Main remains buildable during component work. No Contracts, ledger or provider operation changes.

Meaningful tests establish percent-only gauges with unknown counters/flags, null versus literal
zero, malformed present values, no invented session deltas, retained known-count deltas and all
existing strict Copilot regressions. Both correctness/design reviews close findings before
dependent App changes consume the amended API.

Both independent F5-A correctness/design audits closed with no required findings on18November
at freeze1276F9CD. The component has101 passing cases (29new), unchanged strict Copilot readers
and a clean component build. Root integrated minimal App formatting compatibility; its25 headless
allowance checks and both integration audits pass, with a clean solution build. The combined
increment is accepted; F5-B readers are next. See
[the review record](../reviews/2026-11-18-nullable-allowance.md).

## F5-B: vendor adapters after verified startup boundaries

Use small vendor-specific parsers/readers. Percentage acquisition and original-field provenance
are separate from account permission, credit balances and earned resets. Ordinary usage
permission, spend controls and individual limits must retain their own optional meaning; do not
map them to Copilot's overage permission. No permission follows from elapsed reset dates.

Codex's documented local app-server has percentage windows, optional meter buckets and reset
inventory; authoritative count can exceed the supplied detail rows. Credit “unlimited” is not
quota unlimited. See [official protocol](https://learn.chatgpt.com/docs/app-server).
Installed0.160 schemas are the exact version binding. Claude's published SDK0.3.327 declares
experimental `get_usage(skip_behaviors:true)`; qualify it against installed2.1.327 before claiming
runtime support. Status-line values need an API response and cannot establish fresh zero-inference
acquisition. Claude reset counts remain unreported until explicitly entered by a user.

The Codex exec-only ignore-config flag is unavailable on app-server. An offline no-auth probe
also proves `mcp_servers={}` does not clear inherited entries. Preserve those outcomes. The next
offline check used vendor MCP inventory and explicit disabling. Quoted dotted CLI key paths
failed startup. A single TOML inline-table value, with quoted names and `enabled=false`, then
disabled simple/dotted/quoted entries while preserving inherited transports. The no-auth
fixture's canary did not run; original processes exited0/pipes joined and effective features
were disabled. Preserve all three outcomes; live account access is still unqualified.

**F5-I1 startup boundary:** inventory configured names using vendor metadata, construct one
merge-disable map, start an owned account-only app-server with private cwd/known disabled
features, then verify effective configuration before the usage read. Every discovered/current
MCP entry must be disabled; a new enabled entry or changed effective policy makes acquisition
unavailable, with no implicit retry. Never log/persist inventory environment or headers. Account
identity from the quota reply may establish an opaque scope when reported; do not request extra
identity fields unnecessarily. Keep authentication vendor-managed; never copy credentials or
change global configuration. The real-profile boundary still needs the later reviewed reader
qualification; offline success alone is not account availability.

**F5-I2 policy-consistent inventory:** the first real-profile attempt exposed a generated apps
entry in unrestricted inventory. Disabling apps only for the later server removed that entry's
transport, and the merge map recreated an invalid transportless entry. Preserve that failed
attempt. Construct one fixed policy and apply it before both metadata inventory and server
startup; use those policy-effective names for the map and exact configuration check. A separate
closed-stdin diagnostic verified startup after this change, with zero protocol/usage/model
requests. It is not a successful usage read. No entry-name exception or transport inspection
replaces the general policy boundary; source regression/rechecks are required before qualification.

Only initialize/config metadata and the required usage read belong to a reader. No thread/turn,
tool, login, reset consumption, paid-usage change or notification/email operation is permitted.
Use private cwd/settings, bounded capture/correlation/cancellation and retained original
process/pipe settlement. Physical exit, numeric exit and graceful acknowledgements are distinct.
Do not add implicit retries or inference fallback.

**F5-C1 Claude startup scope:** installed help and the published SDK confirm that private
`disableAllHooks`/safe mode disable ordinary customizations while retaining administrator-managed
hooks/plugins. Only the administrator's managed tier can disable those hooks. See
[the vendor's hook hierarchy](https://code.claude.com/docs/en/hooks#disable-or-remove-hooks).
Do not modify or bypass that policy, copy authentication into an isolated profile, or claim
hook-free initialization. The reader may use normal vendor-managed authentication and policy
with a private cwd, safe mode, empty tools, strict empty MCP and private disabled local hooks.
Its only outbound protocol requests are initialization and one `get_usage(skip_behaviors:true)`;
it never sends a user message or a model/tool operation. Test and qualify that bounded request
sequence. Unexpected model/tool frames fail acquisition. Report managed startup activity as
unverified rather than equating control-only requests with proof that no vendor-internal activity
occurred. This narrows an overstrong coordinator requirement, not the product's usage semantics;
mandatory vendor policy is not an application feature to disable. At that admission decision,
no live read had run; the accepted Claude qualification is recorded below.

After adapters, tests and both source audits pass, qualify one bounded zero-inference usage
read per vendor. Record literal acquired fields and unknowns, source/version/argv, ownership,
sanitized evidence and unrun limits. A schema or login status is not an actual allowance read.

### F5-B2: Codex implementation sequence

Claude's accepted checkpoint isbc858d7. The Budget owner now implements the Codex reader in
the same track worktree, after preserving the accepted candidate and advancing non-destructively.

1. Parse installed0.160 usage JSON directly: primary/secondary windows and optional meter buckets,
   with no duplicate gauge windows from the legacy mirror. Keep duration/reset/labels literal;
   preserve optional-map presence. Only reported valid quota percentages drive the shared gauge.
   Credit balances/unlimited, ordinary-usage permission, spend controls and decimal-string
   individual limits stay separate. Hash a reported account id for opaque scope; retain no identity.
2. Implement the F5-I1 owned metadata/control path with private cwd outside a Git checkout.
   Inventory names, pass one correctly escaped TOML disable map and verify effective policy
   before one usage read. JSON escaping alone is not a complete TOML Unicode encoder. Keep
   original process/pipe settlement, monotonic/cancellation admission and generic private failures.
3. Extend the controlled .NET child and parser cases, then run the full Budget suite and component
   build. Freeze source and pre/post evidence for both audits. A small existing-Program mode,
   `--read-codex-usage --executable ABS_NATIVE_PATH --state-directory ABS_PRIVATE_PATH`, supplies
   the later single native qualification without an additional private runner framework.

Reset inventory is read-only. Its Int64 availableCount is authoritative even when details are
null or capped; an empty detail array differs from missing details. An explicit null expiresAt
means non-expiring, while an omitted expiry is unreported. No count follows from detail length.
No reset consumption, spending, model session, profile copy, global configuration change, App,
Host, ledger or later-phase implementation belongs to this increment. Native Codex account
access remains gated on tests and both source audits; the offline probe is not that qualification.

## Later in this same phase

F5-B1 Claude is accepted by both final audits:137 Budget cases, clean integrated solution build
and one pinned native2.1.327 usage-only acquisition of two windows, parent exit0 and settled pipes.
No user/model request was sent. Missing counters/permissions/account scope stay null and managed
startup/backend freshness remain unverified. See [the evidence](../reviews/2026-11-18-claude-usage.md).
F5-B2 Codex is also accepted after the F5-I2 repair: 182 Budget cases, clean integrated build,
one changed-code native usage acquisition and both final audits. Its original bootstrap failure
remains preserved. See [the Codex evidence](../reviews/2026-11-18-codex-usage.md).
The refined reader milestone F5 is complete. Its original remaining scope is preserved in
[D15: allowance windows/reported resets](D-allowance-windows.md) and planned F9: user-entered
Claude balances on Relate. This split exposes the different owners and acceptance gates; it
does not close track F or the budget/hand-over phase. B9/F6/D7 follows D15/F9.

User-entered Claude reset balances need explicit basis/date and approved persistence semantics.
The App then renders supported windows/hearts and the user-started hand-over sheet. Those
packages depend on accepted reader/policy boundaries. No reset is spent automatically, paid
usage remains opt-in, and the clean-branch rule/fresh task-only mind read remain required.
