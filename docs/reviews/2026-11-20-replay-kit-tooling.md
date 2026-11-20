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
| Source identity captured before publish can become stale despite unchanged product bytes | Recheck HEAD and source status before promotion, alongside the existing byte inventory | Correctness re-review closes the source fix |
| Provenance verification cross-compares returned values without the complete expected witness | Validate expected passing check/artifact/revision/packet/proposer/supporting evidence and recorded source declarations/receipts against the public inputs | Complete vectors and explicit lowercase-manifest mapping pass correctness re-review |
| Published Story content globs can include untracked source-evidence files despite the seven tracked-input checks | Require exactly the seven approved public Story paths and bytes in builder and verifier; refuse extra source data before publish | Correctness re-review closes the source fix |

All three findings close in the two accessible scripts. Full source and runtime acceptance
remain pending; this is not complete H11 acceptance.

The design re-review checks the two updated scripts and finds no additional required findings.
The owner runs only the PowerShell7.7.0 parser on those two files: zero errors, original exit0.
Build hash3819D4F64273E01E817C7A43DA289E1A665D30F96A5C521D23462AAEFA2484FF;
final Test hash71B2B22171B7ED791E9917EB95ADE9C663A8C533BB9F676F6F49A4139A7EE4F6.
The earlier Test hashB0ACE494A016ADBA08A6C0278BB1C270ADE8129BD406B2E08369D1CADB1BAB5C
is superseded. No runtime acceptance follows from parsing. Only the two readable files are
preserved in draft commit bd1b15120ff4f34debe6bdd907e565eaf1b997cf; it is explicitly partial,
unverified and not integrated into main. The user's later request to push all source snapshots
publishes it to backup/2026-11-20/replay-kit-tooling; see [the backup record](2026-11-20-source-backup.md).

Both reviewers also inspect the author's last Common text supplied internally, without restoring
or executing it. They agree on two required findings against that **reconstruction only**:

| Severity | Finding | Required disposition |
|---|---|---|
| High | Sequential cleanup can skip later original child/read settlement and mask the triggering error | Preserve the primary failure; independently attempt required cleanup and both reader joins; report unconfirmed cleanup and emit success only after settlement |
| Medium | Case-sensitive temp-root equality disagrees with Windows case-insensitive descendant checks | Normalize and compare exclusions with OS semantics, or reject the new candidate's containment before creating it |

These remain unfixed in verified source because the helper/security state is unresolved.

## Observed execution limitation

Normal-owner Get-FileHash/Get-Content cannot read ReplayKit.Common.ps1. A read-only Windows
Restart Manager query identifies PID5516, Bitdefender Virus Shield (VSSERV), as the exclusive
holder. The owner's one bounded retry also fails. Its inert reconstruction from last authored
patch text is preserved under the worktree's ignored .relate/replay-kit-tooling/ directory, but
that file is also unreadable at that checkpoint. It is not a verified source freeze or an executable fallback.

After the other source fixes, Root's one final read now returns FileNotFound (original exit2).
A normal-owner directory listing confirms both the helper and its reconstructed text are absent;
the two scripts and partial freeze records remain present. The reason for removal, including
whether quarantine occurred, is not confirmed. No vendor Windows Event provider was returned by
the bounded metadata lookup. Original partial-freeze records remain unchanged and a separate
missing-file observation is recorded. The user has been asked whether Bitdefender displayed a
detection alert; there is no request to disable protection or an automatic restoration attempt.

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

## Manual published-App preflight: retained failure and wiring repair

Root independently invokes ordinary dotnet publish on the already reviewed App while the tooling
helper is unavailable. This uses no missing-helper code and cannot accept the builder/verifier.
Fresh ignored output retains the original command/logs and293 stable before/after product-input
hashes. Original Root22433 is terminal1; publish exits1 after85.18seconds:

```powershell
dotnet publish src/Constellate.App/Constellate.App.csproj -c Release -r win-x64 --self-contained true --nologo -m:1 -nr:false -p:UseSharedCompilation=false -p:PublishSingleFile=false -p:PublishTrimmed=false -p:PublishAot=false --output .relate/replay-kit-qualification/manual-windows-v1/app
```

Selected original output:NETSDK1152, multiple publish files share the same relative path.
Both Recorder.Ahp and Budget contribute CopilotCLI1.0.109 native runtime bundle assets through
GitHub.Copilot.SDK1.0.31. No apphost replay runs after that failed publish. Result SHA256:
3FA2996D83E5654A09256BAE646484EDF6201526F110FB2980406425B5F66C43;
full stdout SHA25627A2C0BD96667113DAFEEB5BE3CA5E3078973F465DB7F68B2FA5636D330C7D8A.

Root handles this shared project wiring inside the same H11 package. The App's Budget
ProjectReference now supplies AdditionalProperties="CopilotSkipCliDownload=true", leaving
Recorder's same pinned bundle as its native runtime provider. Budget's standalone project
defaults and both managed SDK dependencies remain unchanged. The installed SDK's documented
property skips its download/copy/register targets for that reference context. No conflict-error
suppression, dependency deletion, version change or new framework is used. Both independent
source reviews support this default SDK-path correction. An explicit CopilotCliBinaryPath has
different SDK gating and is outside the verified scope; arbitrary external overrides are not
claimed fixed.

### Corrected Windows publish and actual relocated replay

Root27885 terminates0: the same publish command with fresh manual-windows-v2/app output exits0
after33.60seconds, zero warning/error lines and empty stderr. All293 input pins remain unchanged.
App project SHA2562C73C5F69009F85792A0C2BC10A2C8110EB52B9AA896BFA03C983C4D9647B4C5.
Runtimeconfig declares included Microsoft.NETCore.App and Microsoft.AspNetCore.App10.0.14.

An actual GetCopyToPublishDirectoryItems query inventories all103 Recorder native payload items;
every target path and SHA256 matches the published App, including applicable emitted notice
files. A separate Budget property query confirms its standalone skip property is empty and
CLI version remains1.0.109. This verifies the default bundle, not notice completeness.

Root's first manual native invocation captures empty stdout/stderr and fails its witness guard.
Its shell exit value is not reliable original-app attestation. That attempt, launcher and an
explicit invalid-attestation observation remain in initial-apphost-invocation/. No runtime pass
is attributed to it. The corrected launcher uses Start-Process with explicit redirected streams,
Hidden/PassThru/Wait and the original Process.ExitCode, retaining the existing published bytes.

Root11100 terminates0. Both native apphost routes run from a relocated directory outside the
checkout, with bundled pinned Relate and fresh outside-payload runtime roots:

- Authored design preview:21 events, original exit0, correct passing24/fault17/before/missing0,
  complete expected provenance to the exact sentence, only chat1 stale, UiInitialized=false;
  original Relate PID45468 absent after exit.
- Store recording:22 events, original exit0, the expected recorded check/artifact/session/packet/
  revision/proposer/evidence and exact words, correct two stale holders, UiInitialized=false;
  original Relate PID68316 absent after exit.
- The full relocated payload remains615 files/718,226,596bytes with identical before/after
  inventory hashes. No existing user store, model, harness or missing helper runs. Stored check
  results are replayed; no new recovery check is claimed executed by these presentation routes.

Exact actual apphost arguments, working directories, runtime roots, raw JSON/stderr and original
exits are retained in .relate/replay-kit-qualification/manual-windows-v2/. Key proof SHA256:

| Proof | SHA256 |
|---|---|
| publish-result.json | 4E9E376E66953E4A200E3F63C5EBDE1B70A4FDC4714A1996AF6E4D6A1B389C28 |
| replay-result.json | 3AA88741520140B1D38BF446A7D76B2606C29C6CCAC6023A5F60F9A9E6C8B0EF |
| recorder-native-bundle.json | 9C9E7A63F667837C9AE16F7113096DC934519E1C8F4E32B9936D6B4A7FFF1DF4 |
| standalone-budget-properties.json | 2A62A8158AEBA888284153FD28CE5E7221E6993E3A63B748B08F2DF6AD1A76FF |
| source-before.json = source-after.json | C725C425C854BCF6EE8C22F8E2306D49A8D65D383BB545BF674CB3662402DEE6 |
| relocated-before.json = relocated-after.json | FA16FFDDF7D8E9A497CE3525FEFA5E02E4FA143DADADB0E32A723B3D35FFDEDE |

Both final independent evidence audits accept only the default SDK-path wiring correction and
manual Windows published-App capability, with no required source/evidence finding in that scope.
It runs on the SDK-equipped builder, so it is not an SDK-free machine, new-person, GUI, native
macOS, full regression, final package or H11 builder/verifier acceptance. License/notice review,
the missing helper and its two required findings, original Windows298/1 and final gates stay open.

Native Linux preparation preserves the exact earlier A9 untracked test in scoped stash
d7cb6f3cbd3b66df828c277d3c656c16557727a5 before advancing the owned SDK-container checkout
from a0b1f7b to c22dd5b and copying the exact reviewed App project. UID1654 and ext2/ext3 are
observed; no Windows bind filesystem or user profile/auth configuration is copied. This is
preparation only; native Linux publishing/replays have not run yet.

Not run: final PowerShell7 parser checks for all three scripts; the actual H11 builder/verifier;
destination/RID/tamper/confinement/nonpromotion checks; tool-generated relocated replay pairs;
manual Linux publishing/replays; SDK-free packaged execution; native macOS/manual UI/new-person acceptance. The
original Windows Store298/1 and all H4/H5/H6/H10/B7/freeze/release requirements remain open.
