# D15: allowance windows and reported reset inventory

18 November 2026. Both native allowance readers passed their component, integration and actual
Windows acquisition gates with both final reviews. See [F5](F-multi-harness-allowance.md),
[Claude evidence](../reviews/2026-11-18-claude-usage.md) and
[Codex evidence](../reviews/2026-11-18-codex-usage.md). This is the next package in the same
budget/hand-over phase; memory and presence remain later.

## Scope refinement and ownership

The original F5 combined readers and reset hearts. Keep its completed reader work as F5,
move visible windows/reported Codex resets to D15, and retain user-entered Claude balances as
planned F9. This preserves the full scope and exposes the actual predecessors. B9/F6/D7
hand-over follows D15/F9. Optional Codex reset spending remains F7 and keeps its cut priority.

D owns only src/Constellate.App and its tests in the App worktree. Preserve its old clean branch
and start a new branch from the coordinator's accepted checkpoint; do not reset or overwrite it.
Root owns shared wiring and the dashboard. No Budget, Contracts, Host, ledger, fixture, design
or README edits belong to this package. Flag a necessary cross-boundary change with evidence.

## Observable result

1. Extend the existing allowance flow to the qualified Claude/Codex readers while retaining
   Copilot and its strict original-field protection. Use trusted executable discovery/configuration
   already present in the repository. Missing configuration is reported; never copy credentials,
   start login or auto-read on startup/view changes. Refresh is an explicit user action.
2. Keep coding attachment distinct from an account-only report. A source selector may expose
   configured account readers, but it must not invent a coding session or label an unattached
   source as attached. Source identity, pending/failure/cancellation/expiry and source observations
   cannot leak across harnesses. Preserve existing call sites/test injection where sensible.
3. Show the tightest valid window in its chip and every reported window in the sheet. Preserve
   literal labels/durations/dates and unknown counts/flags. Percent-only reports have no invented
   used-before/session-added segments. A quota or permission flag alone does not mean a session
   stopped or recovered. Keep backend freshness and coding-account match unverified.
4. Render Codex's authoritative reported reset count, followed by up to four hearts (zero has
   one struck heart), using the Night chart design. Detail length does not supply the count.
   Distinguish absent/null/empty details and omitted expiry from explicit non-expiring null.
   Show source/acquisition basis; do not decrement a backend count from local expiry calculations.
   Claude's balance is unreported until F9 supplies explicit user entry; Copilot has no reset row.
   Credits/spend permission remain separate from quota. No reset/spending/hand-over actions yet.
5. Keep refresh off the dispatcher. Retain and settle original read tasks on cancellation/window
   closure. Codex's state/cwd must be private and physically outside Git as its adapter requires.
   Native failures expose no raw diagnostics/identity. History, replay and borrowed views remain
   read-only and receive no live account values/actions. The local clock only updates presentation.

Use application.md's Budget section, current screens and mockup27. Mockups remain design previews;
headless captures must say controlled/headless, not native desktop screenshots. Favor the existing
small presentation flow and one concrete source-selection boundary; no provider UI framework.

## Verification and exit

Add meaningful behavior coverage for source selection/isolation, missing versus zero values,
all-window/tightest selection, reset count versus capped details, expiry presence, explicit refresh,
pending/failure/age transitions, responsive dispatch and joined closure. Preserve existing allowance
and replay/ledger-no-write regressions. Use controlled readers for ordinary tests; native account
reads are not part of the default suite. Source observers and recorded actual data stay labelled.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --filter FullyQualifiedName~Allowance
dotnet build Constellate.slnx -c Release
```

The owner supplies exact scoped commands/output and immutable source/evidence to the same two
independent correctness/design audits. Root integrates and checks current affected behavior and
headless frames against the design. Real account-refresh-through-App qualification follows the
source gates if it adds needed integration evidence; no model prompt or native UI/CUA launch.
Acceptance closes D15 only. F9, hand-over, current other-OS runs and whole-track acceptance remain open.
