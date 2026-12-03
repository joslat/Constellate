# Windows takeover assessment · 2 December 2026

Development resumed in `C:/git/Constellate`. The checkout was clean on `main` at `828451b` and
matched the local `origin/main` reference. Git has one working tree and no external object
alternate. The copied app, package/runtime caches, genuine j11 workspace and evidence, and
consolidation inventory are on C:. Eight sampled files matched the I: copy by SHA256, including
the app executable and assembly, the saved sentinel, and the consolidation records. The
disposable j11 workspace copy matched all 69 source file hashes before startup. I: was read only.

## Current-source Windows startup and reopen

The Windows Release App at `c4a59d6` passed headless startup with native Claude Code 2.1.334
(binary SHA256 `2D475C75332DFEB351A5B3596AFDEF2D9C9A221364B8C975C52BF350A3F62886`), the
real local Mind host and pinned Relate. A fresh owned `--live-root` passed first. In a separate
empty Git checkout, first open and same-workspace reopen both exited 0 with `Outcome=verified`.
Each reported `Ready=true`, `Prepared=true`, `CanonicalStarts=0`, `RoleResults=0`, successful
disposal and no uncertainty. The workspace identity matched across both opens, the store was
present, and Git showed zero visible changes. No model, UI or approval ran.

```powershell
& $dotnet $app --verify-live-startup --dotnet $dotnet --relate-binary $relate `
  --live-root $privateRunRoot --workspace $ownedEmptyCheckout --harness claude-code `
  --claude-executable $nativeClaude --claude-bitdeer-model zai-org/GLM-5.3
```

The first restricted attempt exited 1 with `Outcome=unavailable` and did not expose a stage.
The accepted runs used local loopback access. Private `.relate/s10` retains `startup-l01.json`,
`startup-l02.json` and the first/reopen reports and `startup-l03-summary.json`. The summary
SHA256 is `29F50A7831E6758D9FD70E8BEF0AFAB0E713384A0CDA8322C8B2D2A9E28E252C`.
This verifies fresh C: setup and repeat launch. The relocated j11 Live reconciliation and the
forward settings receipt from an actual owned model session remain open.

## Results on this Windows PC

| Check | Command or method | Result |
| --- | --- | --- |
| Toolchain and disk | `dotnet --version`, `dotnet --list-runtimes`, `Get-PSDrive C,I`, pinned Relate `Get-FileHash` | .NET SDK 10.0.403, matching .NET 10 runtimes, about 233 GiB free on C:, and the Windows Relate 1.0.1 executable matches its pinned checksum. Git, PowerShell 7, Node, Claude and Codex entry points are present. |
| Offline App restore | `dotnet restore src/Constellate.App/Constellate.App.csproj --artifacts-path <scratch>/b --source <cache> -p:NuGetAudit=false -m:1 /nodeReuse:false -v minimal` | Exit 0, 11 projects restored from the transferred package cache. |
| Release App build | `dotnet build src/Constellate.App/Constellate.App.csproj -c Release --no-restore --artifacts-path <scratch>/b -m:1 /nodeReuse:false -v minimal` | Exit 0, 0 warnings and 0 errors after placing the retained Copilot SDK runtime in the recorder project's expected intermediate cache. The first attempt tried to fetch the checksum and failed DNS with `MSB3923`. The normal SDK build targets ran on the cached retry. |
| Keyless recorded replay | `dotnet <retained-app> --verify-replay --recording demo/recordings/first-live-claude/manifest.json --relate-binary <pinned-relate> --moment Passing --replay-root <scratch>/replay-native` | Exit 0 with local loopback access. Relate replayed 22 observations with two rule heads, two stale holders and one passing provenance path to the exact approval. The recorded passing result is 24 rows with none missing. The sandboxed attempt timed out. A separate probe found Relate listening while the sandboxed client could not connect. |
| Relocated j11 Live startup | `dotnet <retained-app> --verify-live-startup --dotnet <dotnet> --relate-binary <pinned-relate> --workspace <scratch>/relocated-j11 --live-root <scratch>/live-native` | Exit 1 with local loopback access. The verify command reported `unavailable` with no startup or close status. The original workspace was left untouched. |
| Copied j11 graph | `relate query <fixed read query> --database <scratch>/relocated-j11/.relate/store --read-only --format json` | Exit 0. 140 events, sequence fence 140, a failed check of 23 rows missing row 17, a passing check of 24 with none missing, and one exact recorded approval. One shared-mind source still declares the original `.mind` path. There are zero unresolved exports. This establishes evidence retention independent of Live startup. |

Here `<scratch>` is the ignored `.relate/takeover-20261202` under the C: checkout, `<cache>` is
`.relate/n`, `<retained-app>` is `.relate/app/Constellate.App.dll`, and `<pinned-relate>` is
`tools/relate/bin/relate-windows-amd64.exe`. Private commands, output and the copied workspace
stay under `.relate`. No provider sign-in or billing was exercised.

## Delivery status

H15 remains historically accepted at 8/8 and the tracker remains at 77/91. D9 still needs
specification dispositions, two independent category ratings, and the actual five-task human
repeat. Its two-round cap, score threshold and hard gates remain in force. Prior native evidence
and the earlier qualification failures retain their original scope.

Prioritize a safe, read-only way to inspect the genuine transferred history before the five-task
repeat. Preserve approvals, exact text, source identities and recovery guards. The feature freeze
is 4 December and submission is 10 December. Final Windows qualification, native macOS,
the frozen recording, fresh-person acceptance and release artifacts remain open. No native UI,
component suite, frozen qualification, actual human repeat or paid model was run in this assessment.

## Windows qualification preflight

The current account can initialize a disposable Git checkout on C:. The checkout verified the
pinned Windows Relate executable and .NET SDK 10.0.403. PowerShell reported 7.6.9 and C: had
212.8 GiB free. The file and directory symbolic-link round trips used by qualification both
failed with `A required privilege is not held by the client`, including the repeat outside the
Codex sandbox. The Developer Mode registry value was absent and the current token did not report
`SeCreateSymbolicLinkPrivilege`. The original probe outputs are in ignored
`.relate/preflight-20261202`. A qualified Windows host or session must pass both link probes
before the full confinement suite runs. No Windows setting was changed.

The qualification tool keeps relocated kit and runtime data outside the source checkout.
For this machine, use a clean linked worktree under `C:/git/Constellate/.worktrees` and a
separate TEMP/TMP directory under `C:/git/Constellate/.relate`. This keeps the work on C:
and lets the tool verify that its relocated kit has no dependency on the qualification checkout.
The qualification run remains subject to the release gates and was not started in this preflight.

## 3 December copied j11 source binding

A read-only follow-up used the relocated Windows kit's pinned Relate
1.0.1. The current source derives the physical source key from the
normalized Git common directory, Git directory and branch. The key
derived from the copied checkout had zero matches in the store, and
the copied `.mind` directory had zero matching source records. The
original workspace identity still addressed one pinned source, two
canonical decisions, 140 canonical events at fence 140 and zero
unresolved exports.

Six parameterized `relate query --read-only --jsonl --no-agent-mode`
commands against the copied store returned exit 0. The local aggregate
is `.relate/takeover-20261202/relocation-binding-summary.json`. The
historical checkout and its original store stayed closed. The earlier
Live failure was reported at Store/Reconcile. The follow-up establishes
the source-binding difference and leaves the exact failing reconcile
condition unclassified. Use the current
[read-only history walkthrough](../acceptance/ui-ux-legend.md) for j11
and the [fresh workspace](../tracks/H-demo-and-submission.md#3-december-morning-rehearsal)
for the live rehearsal.
