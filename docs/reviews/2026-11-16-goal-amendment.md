# Goal amendment and standing build delegation

16 November 2026. The user approved P1-P9 and requested autonomous decisions, contract amendments,
track/task changes and replanning without repeated user questions. The standing grant is recorded
verbatim in [build-authority.md](../build-authority.md), applied to AGENTS.md, execution rules,
track briefs and the persistent objective.

The installed tool's status-only interface could not edit the objective. The coordinator used the
user-authorized, documented local [thread/goal/set API](https://learn.chatgpt.com/docs/app-server),
then independently read the result through the native get_goal tool. Both the updated objective and
status active were confirmed. No raw goal database files or authentication settings were edited.
Earlier local control-socket probes were unavailable; the documented stdio transport succeeded.

## Amended objective

> Deliver Constellate end to end under AGENTS.md (including Current delivery authority), docs/design/build-plan.md and the mandatory docs/execution-rules.md and docs/build-authority.md. Complete tracks A-H and the actual checkpoint loop, verified additions and release/submission artifacts; do not shrink success to the scaffold or an easier substitute. The user approved the full P1-P9 package on 16 November 2026 and explicitly instructed: "i approve it all and you can take decisions autonomously if they make sense and change the tracks and tasks, modify and remove, replan if needed. please add this to the goal so you do not ask me. also you as an agent are to proceed autonomously not requiring the user. (add this all to the goal)" This is standing build authority. Proceed autonomously without requiring the user or asking repeated build approvals: make sensible engineering/product build decisions, amend contracts, modify/remove/replan tracks and tasks when needed, record material decisions and evidence, and continue implementation, tests, reviews, fixes and integration. The earlier contract-approval blocker is resolved. Read and comply with all nine rules in docs/execution-rules.md, whose goal now explicitly includes that delegation. Preserve the intended product, core checkpoint loop, exact user words, honest observed/reported/inferred distinctions, Relate-only storage, single host writer and the product's human composer approval semantics. Keep reference projects read only. Use owned track worktrees, DRY/KISS/SRP/SOLID/Clean Architecture with pragmatic judgment, small tested increments, independent read-only correctness and design reviews for each track, fixes and re-review, real Relate and integration/replay evidence, current mockup comparisons and platform verification. Maintain docs/execution-plan.md and review/command evidence. Preserve actual delivery constraints and the 20 November, 27 November, 4 December and 10 December 2026 gates/cut priorities unless a justified replan within the user's delegated scope is needed; do not silently move an external deadline or claim cut work shipped. Follow applicable tool and external-action authorization boundaries. Keep going through the whole delivery plan; mark complete only when the required behavior, reviews and deliverables have concrete evidence. A permission/tool limitation, unavailable platform, budget limit or unexecuted requirement is not success.

## Verification

```text
PASS: goal objective amended (2441 characters) and status active.
PASS: standing autonomy, contract amendments and track/task replanning are explicitly included.
```

Previous returned usage was 229315 tokens / 1199 seconds. The API documentation describes usage
replacement on objective changes; the native readback retained prior usage in its accounting.
No budget was added or changed. The goal remains active and incomplete; no delivery completion
or skipped-check success is claimed.
