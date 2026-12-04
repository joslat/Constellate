# Development progress dashboard

Open [docs/progress.html](../../docs/progress.html) directly. No web server, account, network or
build is needed. It shows tracked task states, whole-track acceptance, review evidence, fixed gates,
next tasks and the exact scope of the latest local and cross-platform test results.

The coordinator updates [progress-data.json](../../docs/progress-data.json) after every material
implementation, test, review, integration, blocker or plan update, then runs from the repository:

```powershell
./tools/progress/Update-Progress.ps1 -Stamp
./tools/progress/Update-Progress.ps1 -Check
```

The generator works with Windows PowerShell5 and PowerShell7. It validates the task map, test
totals and local evidence links, records a normalized source/review fingerprint and embeds the
snapshot in the HTML template. CI runs -Check on all three platforms and rejects stale source
fingerprints or generated HTML. The check verifies freshness; it cannot infer semantic task status.
Update the data from actual evidence before stamping. Edit the template, not generated HTML.

The source fingerprint includes the repository's AGENTS/CLAUDE instructions, portable MCP
configuration and `.mind` ignore policy. Ignored `.relate` recovery and private runtime data
are excluded.

While open, the page optionally reloads the local snapshot every60seconds when visible and search
is not focused. Filters and expanded tracks are retained when browser file-origin storage allows
it. Regeneration is required for new data; the page does not monitor the repository or run tests.


Schema2 separates direct task predecessors, required delivery gates and external blockers.
The offline dependency explorer shows immediate predecessors/successors and concrete readiness
reasons. C7's actual quota blocker is separate from the deferred alternate C4 route. The generator
validates task and gate DAGs plus blocked reason/unblock/evidence fields. See
[the delivery map](../../docs/dependencies.md) for phase policy and joint acceptance cohorts.
