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

The checks cover local startup validation. Freeze selection and a fresh
H10 live recording still need their own evidence.

### Matching Windows and Linux rehearsal packages

Clean `12f3216afde37d9983f388a84a80b7c8a7988e63` built self-contained x64
engineering packages on Windows and Linux. Both relocated kits passed the
21-event authored and 22-event recorded replay routes with 24 passing
rows, the exact expected sentence and the original Relate children gone.
Each passed 18 Copilot and five Relate notice checks. The 72 affected
App cases on each platform loaded the ten exact packaged product modules.

| Platform | Files | Manifest SHA-256 | Affected App results SHA-256 |
| --- | ---: | --- | --- |
| Windows x64 | 669 | `03BCFDB4FCCB8B1567ECD6677B49C847A49A9B7A331C68996B8E85D18C8EC5C2` | `0608F631794E3D903B4715F211B11021384AC4CF4132716BB0F13E0D92CF66CF` |
| Linux x64 | 648 | `8D2FEBC896D3CB94DBB78D53989934B3EB24B90CE68ADDD01B1C8C5347FAE2A2` | `CA32D8C8E423BBF185EAA2CD8A82BFB60047DC71F8D400337B61AAAA44F99878` |

The relocated Windows apphost returned exit 1 with its actionable message
on captured stderr and no run directory for the missing-key case. The
valid-shaped local fixture passed startup and reopen with the same
workspace identity and zero Claude starts. The Linux runtime-only container
ran both replays offline and independently read the new Windows `.rl`
copy. Its one-row output matched Windows and the input SHA-256 stayed at
`EC26A82F42D9A82F25525BD0BEB454ABCA6911E9B9FB0CA892A54F5AF977E834`.

The [conditional H10 guide](../acceptance/freeze-rehearsal.md#2-record-the-fresh-live-run-after-d9-and-freeze)
now names the `12f3216` Windows package. The operator preflight verified
all five hashes and stopped at the documented missing-key guard before
launching the App or creating a workspace. The D9 participant guide uses
the read-only `0449c16` viewer.

```powershell
pwsh -NoProfile -File tools/release/Build-ReplayKit.ps1 -RuntimeIdentifier win-x64 -OutputDirectory .relate/bitdeer-candidate-12f3216-20261204/windows/kit
pwsh -NoProfile -File .relate/bitdeer-candidate-12f3216-20261204/windows/Verify-PackagedStartup.ps1
pwsh -NoProfile -File .relate/bitdeer-candidate-12f3216-20261204/windows/Verify-OperatorPins.ps1
```

The Linux runner used `linux/qualify.sh`, and the isolated Linux replay used
`offline/verify-offline-kit.sh`. Both scripts and their receipts are under
`.relate/bitdeer-candidate-12f3216-20261204`.
Both independent reviewers accepted the bounded evidence.
Freeze selection, full platform qualification and the fresh human-approved
recording remain open. Both kits report `ReleaseReady: false`.
