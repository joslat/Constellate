# The design

These twelve files are the design of Constellate, written between 12 and 15 November 2026 and saved from one
working document. Read them in this order.

| File | What it holds |
|---|---|
| [`proposal.md`](proposal.md) | The entry: why this idea, the judging criteria, the design in short, the demo script, the plan and the risks |
| [`application.md`](application.md) | The application: the frame, the views, the composer, stores and folders, connectors and settings, budget and hand-over, the Night chart style |
| [`screens.md`](screens.md) | The 28 mock-ups, each with what it shows and what you can do |
| [`build-plan.md`](build-plan.md) | The loop, the five contracts, eight tracks, four fixed dates, and what is cut first |
| [`using-relate.md`](using-relate.md) | How Relate is used: what was run, the schema, the queries, the store interface |
| [`repository.md`](repository.md) | The name check, the README part by part, and the first prompt for a coding agent |
| [`comparison.md`](comparison.md) | This design against a second proposal, and what was taken from it |
| [`relate-research.md`](relate-research.md) | What Relate is, what it can do, and what was tested |
| [`t3-code-and-vs-code-agents.md`](t3-code-and-vs-code-agents.md) | Two existing workspaces for agents, the gap between them, and the Agent Host Protocol |
| [`graph-visual-language.md`](graph-visual-language.md) | The marks, layout, gestures and animation for a graph on screen |
| [`agentic-workspace-visual-language.md`](agentic-workspace-visual-language.md) | The marks for agent work: sessions, rules, deliveries, attention states and budgets |
| [`sources.md`](sources.md) | Every page that was read, and every check that was run |

## Reading notes

- Every screen in [`../mockups`](../mockups) and every picture in [`../images`](../images) is a drawing of the
  design. None is a screenshot of running code.
- The files were written against a working folder on one machine. Where they say `lab\...`, read
  [`lab/`](../../lab) in this repository. The `codex` folder and the second proposal that
  `comparison.md` reviews are not in this repository.
- Where a file says "I ran this", the test code is in [`lab/`](../../lab), with the output of each run.
