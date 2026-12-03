# Windows rehearsal launch with Claude client limits

The reviewed implementation is `1ee04d6b412e8100d980f9fc06f4245239e43c86`.
The [morning runbook](../tracks/H-demo-and-submission.md#3-december-morning-rehearsal)
uses the same client settings as the successful owned Windows Importer on
Claude Code 2.1.334 and Bitdeer `zai-org/GLM-5.3`.
[Earlier Importer evidence](2026-12-03-claude-owned-settings.md)

`--claude-bitdeer-client-limits` is an explicit opt-in for the existing
scoped route. Each Importer, Control, Proposer and Fixer child receives
an eight-turn limit and a US$0.25 client-estimate threshold. Its
environment caps output at 8,192 tokens, configures a 131,072-token
context window and disables 1M mode. The flag requires an explicit
Bitdeer model. Tests exercised invalid launch combinations before
credential lookup, the ordinary route, and the exact arguments and
environment for each role. The existing process-only `BITDEER_API_KEY`,
tool permissions and human approval gate remain in force.

| Command or verification | Observed result |
|---|---|
| `dotnet test tests/Constellate.App.Tests --filter "FullyQualifiedName~BitdeerAppRouteTests\|FullyQualifiedName~BitdeerAppAllowanceTests\|FullyQualifiedName~LiveLaunchTests\|FullyQualifiedName~LiveCohortTests"` | 94 passed, 0 failed. |
| `dotnet test tests/Constellate.Recorder.Hooks.Tests --filter "FullyQualifiedName~ClaudeBitdeerRouteTests\|FullyQualifiedName~ClaudeFileSchemaCostControlTests"` | 22 passed, 0 failed. The first compile identified one old property reference in a qualification test helper, corrected before this run. |
| `Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory <kit>` | Clean source, publish exit 0, 658 files, manifest SHA256 `4572DF6CBA4693BEEE0FCE2BBE1F2BFC17FFF9799A84A474FF096A0962943809`. |
| `Test-ReplayKit.ps1 -KitDirectory <relocated-kit> -ManifestSha256 <above>` | Same manifest and payload after both runs. Authored 21 events and recorded 22 events, exit 0, 24 passing rows, exact approval, expected stale holders and confirmed original-child closure in each. |
| `Test-ReplayKitCliNotice.ps1 -KitDirectory <relocated-kit>` | Six checks passed. |
| Published `Constellate.App.exe --verify-live-startup` with the runbook's Claude settings | Bounded first open reported configured, ordinary reopen reported false, bounded reopen reported configured. All returned 0, ready and disposed, with zero CLI starts or roles, no Avalonia initialization, one unchanged workspace identity and zero visible Git changes. |

The two independent candidate reviews accepted the limited source and
test scope. Native verification used the relocated kit outside Git,
the pinned Relate 1.0.1, the verified Claude binary, and a placeholder
environment value for the no-model startup probe. The app host SHA256 was
`C9F910E4A23C88453044FC226F330235ED13306DB2CA7F8FF7B604C7F423A381`.
TRX, per-command output and exit records, and the relocation pointer
remain local under `.relate/claude-limits-20261203`.

This increment used zero external model calls. The threshold is enforced
by the Claude client against its own estimates. An aggregate billed amount
or provider cap remains unreported. A fresh bounded four-role run, actual
D9 human walkthrough, frozen H10 recording, native macOS and final
release qualification are still open.

## 4 December Bitdeer startup diagnostic

Direct startup previously exited with an unhandled .NET exception when
the Bitdeer key was missing or malformed, or the model name had an invalid
format. The App entry point now returns exit 1 and directs the operator to
`BITDEER_API_KEY` and `--claude-bitdeer-model` before opening a workspace.
The diagnostic uses fixed text. The existing parser and route validator
continue to enforce the same local checks.

The Windows regression first reproduced all three process failures with
the old entry point. The corrected App passed all 72 affected launch and
route cases on each of Windows and native Linux. The test invokes the App
CLI, checks the exit and diagnostic, and confirms an empty run root.
The Windows source-built apphost also returned exit 1 with the diagnostic
on redirected stderr. A subsequent startup and reopen kept the same Git
workspace identity with no Claude starts, and both keyless replays passed.

```powershell
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore -m:1 -p:CopilotSkipCliDownload=true --nologo
& tests/Constellate.App.Tests/bin/Release/net10.0/Constellate.App.Tests.exe -class Constellate.App.Tests.LiveLaunchTests -class Constellate.App.Tests.BitdeerAppRouteTests
pwsh -NoProfile -File .relate/bitdeer-startup-diagnostic-20261204/Verify-WindowsEntry.ps1
```

Receipts are under `.relate/bitdeer-startup-diagnostic-20261204`. The native
Linux runner applied the two changed source files to `0449c16`. The Windows
and Linux affected XML SHA-256 values are respectively
`5361C2BFEB590644318C397C810476B10DCAB7CAC1191B3B31B61A03BFA69259` and
`976723C11E701AD7D38046CF0E5F58844208614611E61814571712446A38F8AA`.
Both independent reviewers accepted the source and validation scope.

The checks cover local startup validation. The
conditional `0449c16` freeze command has its own verified missing-key guard.
Freeze selection and a fresh H10 live recording still need their own evidence.
