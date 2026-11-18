# F6 recommendation policy review

Accepted 18 November 2026. Both final correctness/design audits close without required findings.

18 November 2026. B9 and C21 gates are accepted; C21 is pushed at a343a05. F6 is the next sole
implementation milestone, followed by D7's App sheet/action. The older tracker title incorrectly
assigned the sheet to F6; the accepted C21 update clarifies Budget policy versus App ownership and
records the chosen C21→F6 sequence. No original behavior is removed.

[The bounded brief](../tracks/F-handover-policy.md) follows the application preference order:
wait, supported hand-over, evidenced held reset, explicitly enabled paid usage. It retains unknowns
and never executes an action. The author first preserves accepted dirty F5-B2 worktree state before
branching. API/edge-policy proposal, implementation, current Budget tests, both independent audits
and Root build/replay remain pending. No D7 implementation or native/account/reset/UI action starts.

The Budget owner preserves all nine accepted dirty F5-B2 paths with recorded hashes and one
targeted stash, 8c64511a26c361b62293563e12001c9d9002a210. The old track/budget branch remains
at bc858d7; all four earlier stashes and ignored evidence remain. The new clean
track/handover-policy starts at a343a05. Recorder/Store/App worktrees are untouched.

The small API proposal reuses existing Contracts.HarnessId and BudgetPolicy, returning only
immutable suggestion/reason/evidence data. Coordinator review resolves three interpretations
before tests/freeze: route capability comes from explicit trusted input rather than a hardcoded
pair in Budget; any positive fresh reported remaining percentage is room (80% is presentation);
fresh positive manual Claude counts retain a qualified reset proposal with unreported expiry,
because accepted F9 collects basis/date rather than expiry. Known expiry and scope constraints
remain enforced. No paid/reset/transfer authority follows from a proposal. No new dependency,
provider hierarchy, account lookup, model action or App edit is introduced.

## First component and integrated evidence

The three-path component freeze is09FB3C1A6728048E5B2A5482443E8F9F4CD5E2CCCE6A7EDB25E8951476A8C3CF.
Original 36198 exits0 with full Budget **245/0/0**,23s (182 existing +63 new); all 29 before/
after/current pins match. Component build passes0 warnings/errors,1.10s. TRX
D819E324C10ED2A3F4E18876A1C3569F4C2AD935F4FCDCBFF16AE1784DF75DD9. Correctness closes
that source/component pass. Design finds the required Low case below.

Root's immutable pre-fix integration 49649 also exits0: solution build0 warnings/errors,28.62s;
Budget245/0/0,23s; authored21-event no-UI replay0; 31 source pins unchanged. Result
2F7ECD748CA4F8094DA9560F5173C9FBC41C38E0682E46B5077C6E05FA80C3DD. This remains pre-fix
evidence and does not close the required review repair or dependent D7 gate.

## Required review repair

Low, HandoverPolicy.cs stopped-input check: default DateTimeOffset passed the <=now comparison
and became an invented reported stop. With unknown allowance, unfinished task and an eligible
destination, it could trigger a proposal. The new deterministic regression genuinely fails
against unchanged production6CB97310…: **0passed/1failed**,27ms, exit1. Original RED artifacts are
retained in f6-default-stop-red-v1. The repair requires a nondefault captured timestamp before
stopped becomes true, preserving valid historical-stop behavior. Current full-suite/build and
both changed-code review closures remain pending. No account/model/reset/UI action ran.

## Repaired component and current integration

The genuine default-stop RED is3B729382AC11E1BB0C6138356EE38AEACA0073963298ECD650220AA8649546C4.
The one-line nondefault guard now passes full Budget **246/0/0**,23s, with all 64 new policy cases
and 182 prior cases; component build passes0 warnings/errors,1.13s. Original 76049 exits0.
Current TRX B6466BDA3E5BD57CC0C2BB1E54464ECE37070A479A75CD3E4E61FFD5060B4D01;
three-path freeze959355FA17C272754DA5BC4D98267DD99BD583B906085F2C6907C04B35E4508A.
Both source/component reviews close the Low finding with no remaining required issue. The
only post-test change is the declared component-note update; tested code/test pins are stable.

Current Root integration 25363 exits0 with solution build0 warnings/errors,18.33s; Budget
246/0/0,23s; authored21-event/24-row/exact-word replay0, UiInitialized=false and reported child
absent. All **31 normalized source pins** match before/after/current. Result
F223D66046E47511B4BC45D00F086C36E08BA88863BE6927949FAB37366A9901; TRX
28847E8D240D6EC0AFEBEA4A508FCEC70AB9C06C62A7B478C5C263D10F20DD89. Final evidence
reviews are pending in the same two audits. No current full-solution tests, other-OS, actual
account/model/reset/UI run or D7 implementation occurred.

## F6 accepted

Both final independent reviews verify the repaired source, genuine RED, current full Budget 246,
31 stable normalized source pins, clean integrated build and authored no-UI replay. There are no
remaining required findings. Continue to D7's sheet/explicit Start and later shared phase review;
this pure policy does not grant any action authority or complete the hand-over phase by itself.

The accepted-status header in the component note and brief is a declared documentation-only
substitution after audit closure. Both tested C# files and every existing Budget source remain
unchanged. Original v1/v2 freezes/results/RED are preserved; the adopted source freeze records
only the new status prose. No additional runtime or review round is needed for that substitution.
