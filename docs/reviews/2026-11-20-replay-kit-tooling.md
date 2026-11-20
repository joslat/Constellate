# H11 replay-kit tooling: implementation review in progress

This is the sole active qualification package under [the reviewed plan](2026-11-20-replay-kit-plan.md)
and [the H11 brief](../tracks/H-replay-kit-tooling.md). No H11 acceptance, final package or phase
completion is claimed. The implementation remains in the owned demo worktree on
track/replay-kit-tooling, based on2960ce800be4752383db421b45373fd6305cbcfa.

## Independent source reviews

recovery_correctness and recovery_design did not author the scripts. They inspect accessible
Build-ReplayKit.ps1 and Test-ReplayKit.ps1 read only; the shared helper remains unreadable under
an exclusive antivirus lock. No reviewer runs a build, process probe, Docker, native UI or model.

The provisional design review finds the two visible responsibilities coherent: native-only
self-contained folder publishing with actual input/notices identity, and strict native replay
verification with external runtime state and before/after payload hashes. No required design
finding is reported in those two files. Confinement, inventory, process settlement and runtime
directory helpers still need inspection after the lock clears.

The provisional correctness review identifies three medium findings for the owner to fix:

| Finding | Required disposition | Current state |
|---|---|---|
| Source identity captured before publish can become stale despite unchanged product bytes | Recheck HEAD and source status before promotion, alongside the existing byte inventory | Owner implementing |
| Provenance verification cross-compares returned values without the complete expected witness | Validate expected passing check/artifact/revision/packet/proposer/supporting evidence and recorded source declarations/receipts against the public inputs | Owner implementing |
| Published Story content globs can include untracked source-evidence files despite the seven tracked-input checks | Require exactly the seven approved public Story paths and bytes in builder and verifier; refuse extra source data before publish | Owner implementing |

Final source hashes, finding closure and both final reviews remain pending. These are substantive
open checks, not review acceptance.

## Observed execution limitation

Normal-owner Get-FileHash/Get-Content cannot read ReplayKit.Common.ps1. A read-only Windows
Restart Manager query identifies PID5516, Bitdefender Virus Shield (VSSERV), as the exclusive
holder. The owner's one bounded retry also fails. Its inert reconstruction from last authored
patch text is preserved under the worktree's ignored .relate/replay-kit-tooling/ directory, but
that file is also unreadable. It is not a verified source freeze or an executable fallback.

No antivirus settings, permissions or processes are changed. The earlier Codex-panel freeze's
cause remains unproved; this observation establishes only the current file lock.

## Commands and remaining verification

The Root progress generator runs in normal PowerShell7.7.0:

```powershell
./tools/progress/Update-Progress.ps1 -Stamp
./tools/progress/Update-Progress.ps1 -Check
git diff --check
```

Output:8 tracks,87 milestones; freshness check passes; git diff --check exits0. The dashboard's
2,839 passing-test baseline remains the previously accepted80d9d3b Windows/Linux result, not
a new run. The sandbox Windows PowerShell5.1 attempt was refused by its script execution policy;
the normal-owner PowerShell7 run succeeded without changing that policy.

Not run: final PowerShell7 parser checks for all three scripts; builder/actual self-contained
publish; destination/RID/tamper/confinement/nonpromotion checks; relocated Windows/Linux apphost
replay pairs; SDK-free packaged execution; native macOS/manual UI/new-person acceptance. The
original Windows Store298/1 and all H4/H5/H6/H10/B7/freeze/release requirements remain open.
