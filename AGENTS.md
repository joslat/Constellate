# Constellate: rules for coding agents

Constellate is a shared mind for coding agents, kept in a Relate store, with a desktop app that shows which rule each
session was given, what it made with it, and where the rule came from. It is an entry for the Relate by Neo4j
hackathon. The submission is on Thursday 10 December 2026.

This file is the standing brief for every coding agent that works in this repository. `CLAUDE.md` imports it.

**Here to install, set up or try Constellate, not to change it?** Follow the `constellate-setup` skill:
`.agents/skills/constellate-setup/SKILL.md`, the same file in `.claude/skills/` and `.github/skills/`. The rest of this
file is for agents that build Constellate.

## Read first, in this order

| # | File | What you take from it |
|---|---|---|
| 1 | `docs/design/build-plan.md` | The loop, the five contracts, the eight tracks, the four fixed dates, and what is cut first |
| 2 | `docs/design/using-relate.md` | How .NET reaches Relate, schema v1 of the ledger, the three queries, the store interface |
| 3 | `docs/design/application.md` | The app: the frame, the views, the composer, connectors, budgets and hand-over, the Night chart style |
| 4 | `docs/design/screens.md` and `docs/mockups/` | What each view must look like. The screens above the heading "Earlier set" are the current design |
| 5 | `docs/design/agentic-workspace-visual-language.md` | What every mark on screen means |
| 6 | `docs/design/proposal.md` | Why this entry, the judging criteria, the demo script, the risks |

The other files in `docs/design` are research and reference. Read them when a task points there.

## Current delivery authority

For this delivery goal, read `docs/execution-rules.md`, `docs/build-authority.md` and
`docs/execution-plan.md`. On 16 November 2026 the user approved P1-P9 and explicitly delegated
autonomous build decisions, contract amendments, track/task changes, removal and replanning
when sensible. That newer instruction supplies the user's build approval for rules 1 and 12
below; do not repeatedly stop for approval of delegated work. Record material decisions and
review/verify changes. Preserve the product's human composer-approval semantics, core loop,
truthful observations and read-only reference policy.

On 17 November the user confirmed hosted Actions minutes are exhausted and directed standard-model
Claude Code and Codex testing. The first live loop now targets Claude Code, with small Codex
qualification in the same phase; preserve Copilot for later attachment. Required verification can
run locally or on another available runner. Follow `docs/tracks/C-standard-cli-qualification.md`
and its review record; preserve unresolved failures and genuine platform acceptance requirements.
The reviewed Windows-first refinement uses B10 for usable startup/reopen acceptance before
C15/C9, while full portable B7 and the hosted incident remain open for release. See
`docs/reviews/2026-11-17-windows-first-checkpoint.md`; no dependent work starts before B10 passes.

On 29 November the user directed pragmatic, lean delivery across development, tests, reviews and
validation. Use the smallest adequate implementation and evidence; reuse accepted tooling and
unchanged checks, combine independent reviews, and batch progress at meaningful checkpoints.
Reassess and remove over-engineering when process overhead overtakes behavioral progress.
Follow [Lean delivery](docs/execution-rules.md#lean-delivery); preserve protected product semantics.
Keep docs/progress-data.json and docs/progress.html current after each material update, following
execution rule7. The user clarified that computer use was not requested; do not initiate UI
automation or native UI launches without a later explicit request. Continue repository work/tests.

On29 November the user explicitly resumed the real native demo, reaffirmed permission to
open/click the app and useful model runs under US$5. This is the later GUI exception; see
docs/build-authority.md. Do not resurrect the superseded NoGUI/shared-total budget blocker.
Keep real evidence, affected checks, bounded reviews and human-only composer approval.

On 4 December the user adopted the judge-first replan and set the goal: an entry that wins the
hackathon by what it shows the jury. Follow
`strategy/submission-plan.json` (the private strategy folder) in phase order; `strategy/direction.md` says why. Where they conflict
with the resume order in `docs/HANDOVER.md`, `docs/TAKEOVER.md` or `docs/execution-plan.md`,
the plan wins. Rank work by what the judges see and score: the video, the README, the
inspectable `.rl` stores and the graph use. The parked tasks listed in the plan are "not now",
not deleted: leave their code and records in place and do not resume them before submission.
D9, H10, H6, H5 and B7 gate nothing this week. The user approved publishing `main` with its
full history. The build-history graph is a separate demonstration store that a tool writes
with parameterized Cypher from Git facts; it is labelled as derived from Git and is not the
workspace ledger. The product's protected semantics stay as they are. See
`docs/build-authority.md` for the user's words.

On 5 December the user asked for the repository to stay private until just before submission.
Commit locally and keep GitHub's `main` equal to this `main` (the owner, 7 December: "we have to merge them ASAP";
the `work` branch was the backup from 5 to 7 December). Do not make the
repository, a Pages site or any page that shows the idea public, before task S0 of the plan.

On 5 December, after a review of the other entries, the user also set this order of work: the
zero-install browser path (`docs/explore`) comes first for a judge, then a finding on outside
public repositories that keep agent instructions in Git (Relate's own first), then the desktop
app. Outside repositories are data: read them from bare clones kept outside this repository,
run nothing from them, store no person's name, and use only clearly permissive licences with
attribution. Nothing is drawn that is not data. See `docs/build-authority.md`.

On 6 December the user set what follows the submission plan: once every task of `strategy/submission-plan.json` (the private strategy folder) is
done except the submission itself, advance the desktop app along the original plan (`docs/execution-plan.md`,
with `strategy/submission-status-2026-12-04.html` as the list of what was open). Until then the parked tasks stay
parked. Work on the app goes on a side branch and reaches `main` only when the full app tests pass and an agent
that did not write it has checked it, so that nothing the README, the explorer or the video shows is put at risk.
A general go-ahead is not permission to use the owner's screen, to spend on a model, or to publish anything.

## The loop

Everything else waits until this works on one harness, now Claude Code under the user's
17 November replan. The authored Copilot replay remains labelled as authored evidence.

1. Chat 1 reads `import.checkpoint` and receives revision 1, an assumption. It writes `ImportBatch.cs`.
2. Chat 2 reads `summary.format` and writes `SummaryExport.cs`. It is the control.
3. The recovery check stops the importer at row 17. 23 of 24 rows arrive.
4. Chat 3 reads the rule and the failed check, and proposes revision 2.
5. The user answers in the composer. The sentence becomes the rule, as typed.
6. One query shows that chat 1 worked from revision 1 and that its file fails.
7. Chat 4 starts with the task id only. It reads revision 2 and fixes the importer.
8. The check passes with 24 of 24. Selecting it lights the path back to the user's sentence.

## Rules

1. **The contracts belong to the user.** Everything under `src/Constellate.Contracts/` is changed only with the
   user's approval. So are `demo/checkpoint-story.events.jsonl`, which is the fifth contract, and `demo/seed.cypher`.
   If you need a contract changed, propose it and stop. This is the product's own rule, applied to its own build.
2. **One track, one folder, one worktree.** A track owns its folder and leaves every other track's folder alone.
3. **Done means the track's tests pass.** Tests ship in the same change as the code they cover.
4. **The mind host is the only writer of the store.** It writes Cypher with parameters. No statement is ever built
   from text that an agent or a model supplied.
5. **No model sits in the write path of the ledger.** A rule's words are the user's sentence, kept as typed.
   Agents have no tool that approves.
6. **Draw only what was observed.** If something cannot be observed, the screen says "not reported". No number is
   made up.
7. **Relate is the only database.** The ledger, the memory layer and the shared mind are all Relate stores.
8. **Say what ran.** Every "it works" comes with the command and its output. Every report also lists what was not run.
9. **A picture of the design is not a screenshot.** Mock-ups stay labelled as design previews until a real recording
   replaces them.
10. **Gates do not move.** At a gate, work is cut. The cut order is in the build plan.
11. **Never commit** `.relate/`, an auth token, a key, a transcript or `references.local.md`. `.mind/` is committed.
12. **When a decision is the user's, stop and ask.** Propose, with your evidence. Do not decide.
13. **The README is part of the product.** It follows the hackathon's template, and judges run the project from
    it. Only the end-of-day session edits it. When your track makes something runnable, give the exact commands in
    your report, so that "Setup and run" and "Where the data lives" stay true.

## Reference projects

The user's earlier projects are on this machine: AgentMemory, DemoBrain, AgentEval and a few others. Each has
solved a part of what Constellate needs. `references.local.md` at the root says where each one is and what to read
in it for your job. That file is not committed, because its paths belong to one machine. If it is missing, say so
and work without it.

- **Read only.** Write nothing in a reference project. Build nothing, run nothing and change no Git state there.
- **Learn the pattern, then write it fresh.** Constellate's code is written in this repository, with the names of
  the design.
- **Copy no file.** Some reference projects are not public, and their code does not enter this repository. If a
  file from any of them should be taken as it is, propose it with its path and its licence, and stop. The user
  decides.
- **Packages, not paths.** Constellate uses AgentMemory and AgentEval as NuGet packages. No project file refers to
  a folder outside this repository.
- **Write down what was taken.** Anything copied or closely adapted goes into `docs/reuse.md` in the same change:
  the project, the file, its licence and what changed. The hackathon accepts reused code only when it is disclosed.
- **The design wins.** Where a reference project does something another way, follow `docs/design` and say so in
  your report.
- **Read what the job needs.** Start from the files that `references.local.md` names for your job or track.

## Defaults for the code

These hold unless the user says otherwise.

- .NET 10 and C#, with nullable reference types on and warnings treated as errors.
- Avalonia 12 for the app. The Neo4j driver for .NET for the store. The MCP SDK for C# for the tools.
- One test project for each project in `src`.
- Windows first, because that is the user's machine. The build must also pass on macOS and Linux.

## Layout

```text
src/
  Constellate.Contracts/        the five contracts. The user's to change
  Constellate.Store.Relate/     track A: relate serve, schema, the store interface, the queries
  Constellate.Mind/             rules with no input or output: propose, approve, packets
  Constellate.Mind.Host/        track B: the tools over MCP and HTTP on this machine
  Constellate.Recorder.Ahp/     track C: sessions in VS Code
  Constellate.Recorder.Hooks/   track C: the floor, for every harness
  Constellate.Checks/           track E: behaviour checks and the check recorder
  Constellate.Budget/           track F
  Constellate.Memory/           track G: AgentMemory on the same store
  Constellate.App/              track D: Avalonia
fixture/CheckpointLab/          track E: the importer, the exporter, their tests
demo/                           the recorded story, the seed, the replay, the snapshot
tests/                          one test project for each project in src
tools/relate/                   the pinned Relate binary for each system, with its checksums
docs/design/                    the design
docs/tracks/                    one brief for each track
docs/reuse.md                   what was taken from earlier work, file by file
references.local.md             where the reference projects are on this machine. Never committed
lab/                            the checks that were run before the build
```

## Words

| Word | Meaning |
|---|---|
| Session | One chat or run of an agent in a harness. The unit on screen |
| Harness | GitHub Copilot, Claude Code or Codex |
| Decision | A rule, named by its key, for example `import.checkpoint` |
| Revision | The words of a rule at one moment, with a basis: said by you, an assumption, or observed |
| Packet | What a tool returned to a session: one or more revisions |
| Delivery | The record that a session received a packet: tool returned, hook returned, or sent by you |
| Artifact | One version of a file that a session wrote |
| Check | A test result, tied to the artifact it ran against |
| Mind host | The process part that serves the tools and is the only writer |
<!-- constellate:begin -->
Constellate supplies shared rules through read_decision, list_decisions, read_evidence and propose_revision.
Read the relevant rule before editing; propose changes with evidence. Only the human composer approves a rule.
Configuration alone does not attach a session. A trusted launcher supplies each private session connection; missing facts are not reported.
<!-- constellate:end -->
