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
