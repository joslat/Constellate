# Recorded Timeline and ledger Memory

D implementation6a279a9 adds the two recorded views. Source/test ownership remains App/App.Tests;
shared replay cursor, workspace/task scope, selection and Inspector live in ReplayController.
Projection helpers derive prefix facts; Avalonia views draw/select them without store writes.
Memory browses the actual two fixture decisions and revision lineage, not the mockup's extra
example facts. Ask/search and the replay composer remain disabled.

Author ran eight new view cases and the complete App suite:36 passed,0 failed/skipped. The build
used -p:UsedAvaloniaProducts= only to avoid a sandbox-denied Avalonia telemetry log path; no global
configuration/package was changed. Author inspected timeline.png, memory.png and memory-waiting.png
against current mockups24/25. Root independently reopened the first two actual headless images
and those design mockups: frame, time-scaled lanes, rule spans, delivery list, decision columns
and side-by-side lineage follow the design; missing source facts and unavailable search are
labelled. These remain application renders of authored data, not a live or native GUI recording.

Independent correctness reviewer contract_tool_review found two required fixes:

1. Captured non-user words were labelled as user words in Timeline/Inspector. Preserve their
   actual author and use neutral attribution for non-user content.
2. Internal lane sentinels collided with valid source Session IDs `you` and `unattributed`,
   hiding/mixing marks. Separate internal lane identity from displayed/selected source identity.

Root's independent design inspection accepted the cohesive projection/view/controller boundaries,
shared Night tokens and existing tool/domain knowledge; no additional framework is needed.
Two root hypotheses about pending successor timestamps/axis clipping were withdrawn after
checking canonical reducer and contract timestamp invariants; no unreachable-state fix is required.
The owner reproduced all four focused regressions, then fixed exact author attribution and
qualified internal keys with separate sourceSessionId. A Ground background also restores actual
session-label hit testing. Correctness re-review closed both findings on2408b25; root design
re-review reopened the diff and actual timeline-authors.png and accepted the focused changes.
Full App suite:40 passed,0 failed/skipped. Implementation6a279a9 plus2408b25 is integrated;
this recorded-view slice is accepted, while whole D and live composition remain open.

Not run: native desktop, real harness, G's search backend, latest solution/cross-platform tests or
whole D acceptance. The earlier281-test three-platform checkpoint does not contain these files.

## Live feed and human composer component

Implementation c62efa5 is integrated in71da3b0. LiveLedgerSession borrows the store and typed
host composer, validates ordered canonical pages and owns feed cancellation. A connected window
owns that session lifetime, preserves the last verified frame on conflicts and disables approval
when history cannot be trusted. Explicit Send preserves the exact textbox words and a stable
interaction identity/time across uncertain retries; no optimistic head or agent approval exists.

Independent correctness reviewer contract_tool_review and design reviewer lifecycle_design_review
reported no required findings on the final slice. Thirteen added tests exercise actual Relate and
the typed composer, including CRLF/Unicode words, competing approval, retry, raw tails, paging and
cancellation. `dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release`
reports53 passed,0 failed,0 skipped. The later integrated solution run reports413 passed,0 failed,
0 skipped. Controlled headless images explicitly state that no harness is attached.

Accepted: the feed/composer component. Not run: actual harness connection, live application startup
configuration, native desktop interaction or latest three-platform CI. Whole D remains open.
