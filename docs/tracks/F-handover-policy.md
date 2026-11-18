# F6: pure hand-over recommendation policy

Accepted 18 November 2026 after both final audits, full Budget 246 cases, clean solution build
and authored no-UI replay. B9 and C21 are accepted; C21 is pushed at a343a05. D7 owns the next sheet and explicit
Start; memory/presence remain gated. Follow [application design](../design/application.md#when-a-harness-runs-low),
[track F](F-budget-and-handover.md), [HO1](../contract-decisions-handover.md) and the execution rules.

F owns only Budget and its tests/component note in the Budget worktree. Preserve the nine dirty
accepted F5-B2 paths with recorded hashes and an explicit targeted stash before creating the new
branch from a343a05. Preserve the previous branch, stashes and ignored evidence. Root owns shared
docs and later App integration; no future D7 implementation/preparation starts before F6 passes.

## Behavior

The design's overseer proposes a move when a task is unfinished and either the source actually
stopped on a limit or its observed tightest window passes 95% used. The 80% gauge marker alone
does not trigger a move, and a percentage never proves a session stopped. This function returns
data/reasons; it performs no transfer, reset, paid action, account acquisition or model call.

Preserve the design's preference order:

1. Wait when verified future reset evidence for the constraining window(s) is within one hour.
   Reuse BudgetPolicy's confidence/age semantics; tied restrictive windows must not cause a
   misleading earlier recovery claim. A proposal does not prove that a stopped session recovered.
2. Hand over when an attached, configured supported task destination in a different harness has
   fresh reported room. Current public support is Copilot→Claude. A quota reader or reset inventory
   does not make Codex a task adapter. Known ordinary-usage denial excludes a destination. Preserve
   unknown capacity and backend freshness; percentages are not comparable task-cost guarantees.
   Route/task capability is an explicit trusted input, default false; Budget does not hardcode the
   adapter matrix. Positive reported remaining allowance is room; the 80% low marker is not an
   additional refusal threshold. Use stable configured destination order without a scoring engine.
3. Propose a held reset for the current source only when its availability/basis/date/expiry is
   evidenced. Distinguish user-entered Claude counts from reported inventory. Stale or expired
   observations do not manufacture a held reset. The optional F7 spending action stays separate.
   F9's fresh positive user-entered Claude count can support a qualified proposal when expiry is
   unreported, preserving its basis/date and that uncertainty. A known elapsed expiry excludes it;
   every restrictive scope still needs known coverage. Do not silently make F9's supported manual
   evidence unusable by demanding an expiry field that its accepted contract does not collect.
4. Propose paid continuation only with explicit enabling evidence. Credits, a date passing or a
   nullable/default field do not grant spending permission.
5. Otherwise return an explanation that no move is evidenced, retaining missing/unavailable facts.

Use explicit now/max-age inputs and existing gauge validation/tightest selection rather than
duplicating reader semantics. Keep ranking/ties deterministic and explain the observed basis.
Prefer a few cohesive immutable inputs/result types and a pure function; do not introduce a
provider hierarchy, scoring engine, new project dependency, database operation or wire contract.
Root will integrate the accepted API with D7; policy output never grants Host authority.

## Verification and limits

Test actual-stop versus percentage, task completion and strict 95% boundary; ordered fallbacks;
verified/unverified/elapsed/stale/future reset evidence; multiple/tied windows; unsupported/same/
detached/denied destinations; missing or malformed values; user-entered versus reported counts;
explicit paid opt-in; deterministic ties and unchanged inputs. Run the current Budget suite with
the new behavior, build the component and freeze source/tests with truthful failure history for
independent correctness/design reviews. Root verifies the solution/authored no-UI replay before
F6 acceptance. No native account/model/reset/UI run is required or authorized for this pure slice.
