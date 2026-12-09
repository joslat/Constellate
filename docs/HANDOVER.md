# Constellate agent handover

> **Internal build log.** Written by and for the coding agents that built this entry. If you are judging it, start at the [README](../README.md).


**Superseded for the final week.** Late on 4 December the owner adopted a judge-first replan.
Follow submission-plan.json (`strategy/submission-plan.json`, in the private strategy folder) in phase order and read
direction.md (`strategy/direction.md`, in the private strategy folder) for the reasons. The resume order and open-task table below are
kept as the record of the pause; their gates (D9, H10, H6, H5, B7) are parked as "not now".

**4 December 2026. Work paused at the owner's request because credits are low.**
The internal submission target is 10 December. The tracker records **85 of
101 tasks accepted**. D9's separate UI/UX score is unassessed. The formal
freeze, final release and submission are open. Resume on the owner's signal.

## Workspace and operating rules

- Work in `C:/git/Constellate` on `main`. At handover the last engineering
  state before this documentation commit was `7418babd7fff48ad28154e04fb9f387d075bbdbb`.
  Check `git status --short --branch` and `git log -4 --oneline` on entry.
  The branch carries unpublished local commits. Use D: for private
  fixtures and receipts. Treat `I:/git/Constellate` as a read-only reference.
- Read `AGENTS.md`, [the design build plan](design/build-plan.md),
  [build authority](build-authority.md) and [execution rules](execution-rules.md).
  [TAKEOVER.md](TAKEOVER.md) is the detailed development and recovery record.
  [ReadThisFirst.md](ReadThisFirst.md) is the short operator index.
- Keep the exact human rule words and the human-only approval in Inspector.
  The mind host is the only ledger writer and Relate is the only database.
  Keep observations, proposals, approval, delivery, file writes and checks
  distinct. Leave live vendor facts unknown when they were unavailable.
- Keep keys, transcripts, `.relate`, raw private captures and personal paths
  out of public payloads. Preserve earlier failed outputs. Use new disposable
  workspaces for verification. External publication needs explicit authorization.
- Run model work only after resumption. Standing authority for a useful run
  is below US$5 per run or evaluation. Record the actual route and spend
  basis. Replays, preflights and local packaging require zero model turns.

## What works and what to open

| Purpose | Entry point and evidence |
| --- | --- |
| Safe D9 participant review | `C:/git/Constellate/Open-Constellate-Review.cmd` uses `e662b83`. The 121-file viewer binds all 140 genuine j11 events and is read-only. [Participant tasks](acceptance/ui-ux-legend.md) |
| Keyless recorded replay | `C:/git/Constellate/Open-Constellate-Replay.cmd` opens `e662b83`. Inspect the 23-row failure, exact correction and 24-row success, including synchronized Timeline and Conversation. [Official walkthrough](walkthrough.html#replay) |
| Live checkpoint | `C:/git/Constellate/Start-Constellate-Live.cmd` points to `e662b83` for rehearsal. It reads `BITDEER_API_KEY` from the process or Windows user environment. The frozen run must use the source recorded at the freeze via `-FrozenSource`. [Frozen run](acceptance/freeze-rehearsal.md#2-record-the-fresh-live-run-after-d9-and-freeze) |
| Signed-in Claude coding | `C:/git/Constellate/Start-Constellate-Claude.cmd` opens `d8d45a0`. A real Sonnet task wrote a file, showed its exact retained source, passed its digest check, ended with exit 0, finished and reopened from Archive with the same 11 receipts. Haiku also verified same-session follow-up and recall. [Windows lifecycle](reviews/2026-12-03-live-session-through-archive.md#signed-in-sonnet-file-through-archive-on-windows) |
| Desktop and Memory | The native app has the header, collapsible rails and resizable Inspector. Its Memory Navigator supports scope filtering, graph and list selection, and recorded rule lineage. Local Pin was verified. Live Give and shared Retract still have human checks. [Design and evidence](reviews/2026-12-03-d9-specification-disposition.md) |
| Engineering packages | `88e715f` Windows compact ZIP has 585 files including its manifest. Linux full has 669 payload files. Both reproduced the same Relate proof. All 52 Windows and 51 Linux dependency notice rows are populated. Native graphics, PDF and Lato assets have signed-package and loader evidence. [Package evidence](tracks/H-release-candidate.md#package-distributed-agentmemory-notice) |

The matched test baseline is `291b79f` with 710 Windows App cases and
3,912 Linux solution cases. `d8d45a0` adds 81 matched affected App/Recorder
cases plus Linux packaged source readback. `88e715f` is an engineering
packaging check. Its Windows and Linux kits report `ReleaseReady=false`.
[Matched engineering evidence](tracks/H-release-candidate.md#matched-windows-and-linux-qualification-for-retained-source)

Private Windows ZIP and Linux package receipts are under
`D:/Constellate/runs/Constellate-AgentMemory-NuGet-20261204`. The graphics audit is under
`D:/Constellate/runs/Constellate-Graphics-Notice-88E715F-20261204`. The original j11 recording
and verified viewer recovery are indexed in the [recovery report](reviews/2026-12-03-freeze-recovery.md#4-december-recovery-of-the-e662b83-windows-walkthrough).

## Resume in this order

1. Verify the viewer, prepare a blank observation sheet, and run the five
   tasks with a real participant. Record familiarity, time, help, viewport
   and the actual physical top-row Ctrl+3 behavior. Ask the independent
   reviewers for their remaining ratings after evidence exists.

   ```powershell
   Set-Location C:\git\Constellate
   .\Open-Constellate-Review.cmd -VerifyOnly
   .\Open-Constellate-Review.cmd -PrepareObservation
   .\Open-Constellate-Review.cmd
   ```

2. Work through the remaining applicable D9 rows in the [operator guide](acceptance/freeze-rehearsal.md).
   Use the separate live **Give**, **Retract**, and Copilot source task
   fixtures. The clean Copilot source launcher is
   `D:/Constellate/runs/Constellate-D9-Handover-Donor-20261204/Open-Handover-Donor.cmd`.
   Detached preflight observed four Copilot sessions linked to one task
   and closed them with zero turns. Live task output and the human's
   hand-over action remain to be verified in the same open workspace.
   Proper retraction activation needs a genuinely reviewed merge. Compare
   the evidence against the [D9 rubric](acceptance/ui-ux-gate.md).
3. After D9 passes, record and verify one formal freeze source. Run H10 on
   that exact package with a human correction, a fresh Claude Fixer and
   same-workspace reopen. Keep the failed and passing check receipts, the
   untouched Control, exact approval and new rule delivery. H4 then curates
   the `.rl` snapshot and verifies the direct Relate query.
4. In parallel, use a Windows account that can create both file and directory
   symlinks for B7/C9. Native macOS is parked. On H5, review the exact
   shipping contents and redistribution terms. The replay-only Windows
   profile excludes the downloaded Copilot CLI. The full profile has
   separate CLI terms. If the platform gate cannot be met in time, record
   an explicit release-scope decision with the owner.
5. After H4, H5 and B7, run the exact judge handoff with a fresh participant
   or clean setup. Complete H7 and H8 from verified evidence. The video
   should show the initial failure, human correction, fresh Fixer and the
   24-row result tracing back to the exact sentence. The private 1:50 edit
   is the starting point. [Demo and publishing checklist](tracks/H-demo-and-submission.md#remaining-submission-steps)

## All open tasks

The visual worklist (`strategy/submission-status-2026-12-04.html`, in the private strategy folder) gives estimates
and demo importance. Task states below describe readiness at pause.

| Priority | Tasks | State and next proof |
| --- | --- | --- |
| P0 | **D9** | Active. Human walkthrough, physical shortcut, applicable live specification and final ratings. |
| P0 | **H10 → H4** | Planned. Fresh frozen recording, followed by the matching inspectable `.rl`. |
| P0 parallel | **B7**, **H5** | B7 blocked on Windows symlink capability and complete platform disposition. H5 open for exact frozen artifacts and whole-kit redistribution. Native macOS parked. |
| P0 | **H6 → H7 → H8** | Planned. Require the applicable upstream gates. Judge handoff, final media and authorized publication. |
| P1 parallel | **C9** | Active. Recheck the 19 Windows link cases on the same capable runner as B7. |
| P1 after core | **D21** | Active. One bounded Overseer rule lookup is real and verified. Repeat the full workflow with actual owner consent. |
| P2 after submission | **D25**, **C12** | Planned. Resume the exact opted-in Claude chat after app restart, then broaden harness attachment after its prerequisites. |
| P3 | **C7**, **F8** | Blocked. Qualify real Copilot model/file activity and separately compare the allowance gauge against a supported same-account display. |
| P4 | **C4**, **F7** | C4 deferred. External Agent Host creation remains a separate experiment. F7 is an optional Codex reset. |

## Product follow-up after the core submission path

- **VS Code and AHP.** The Windows diagnostic found 18 sessions and read
  one retained Claude turn. Desktop attachment is open. First open the
  same existing chat in Conversation. Then reply, approve one tool and
  compare the same action and build result in both apps. VS Code/host
  permissions and reported skills or MCP servers determine what an attached
  session can use. [Probe and limits](reviews/2026-11-16-recorder-feasibility.md#4-december-read-only-claude-session-in-vs-code-insiders)
- **Owned coding.** Build a workspace-bound command route and prove a
  real edit, build and test with command, output and exit status visible.
  Then expose the selected harness's tools, skills and MCP configuration.
  The current owned Claude route has scoped file tools and the Constellate
  MCP bridge. [Workbench plan](tracks/D-workbench-and-lifecycle.md#coding-tools-and-vs-code-attachment)

After a material update, update the corresponding review, takeover and
tracker data. Regenerate and verify the tracker before closing the work.

```powershell
pwsh -NoProfile -File tools/progress/Update-Progress.ps1 -Stamp
pwsh -NoProfile -File tools/progress/Update-Progress.ps1 -Check
git diff --check
```
