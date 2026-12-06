# Owned Claude settings on Windows

## Claude account shortcut and live terminal Opus

The checkpoint shortcut selects Bitdeer GLM-5.3. The new
`Start-Constellate-Claude.cmd` checks the default local Claude Code sign-in
and opens a separate local workspace with the same pinned `1b8a500`
Windows App. The ordinary route uses the same inherited environment
allowlist as its owned Claude process. It prints only the credential source
label and restores the caller's environment. The in-app picker offers
Sonnet and Haiku. Its coding tool policy permits Read, Write and Edit plus
the scoped Constellate MCP bridge.

```powershell
.\Start-Constellate-Claude.cmd -VerifyOnly
pwsh -NoProfile -File ./tools/release/Start-Constellate-Live.ps1 -FrozenSource 1b8a500 -VerifyOnly
```

The batch shortcut also passed from D:. The first-party and frozen
preflights each verified 690 files. The mixed provider selection and
wrong-root reopen were refused. Dummy provider and proxy overrides did
not reach the auth probe and the caller's values were restored. The
pinned App passed `--verify-live-startup` twice with the ordinary launch
arguments and retained the same workspace identity. Those startup checks
were headless and ran no model. The earlier native Haiku selection below
remains the in-app live evidence.

A separate one-turn terminal run with the same native Claude Code 2.1.334
client used the signed-in Claude account, `--model opus`, `--tools ''`,
`--max-turns 1`, and `--max-budget-usd 0.20`. It returned the expected
single-word reply with `claude-opus-5-5` and exit 0. The client estimated
US$0.0198258. Provider billing is unreported. The private sanitized receipt
`D:/Constellate/runs/Constellate-Claude-Account-Verification-20261204/opus-terminal.json`
has SHA-256 `72A7A0D17F97DB5FE88E5350EF3565E7DB302BF739CBBE5CC224FBC096C7836E`.
Opus was exercised in the terminal. The Windows desktop picker and AHP
attachment were outside that run.
[Claude Code model aliases](https://code.claude.com/docs/en/model-config)

On 3 December, the Windows App at `6ef73ff` prepared a fresh isolated
workspace with the real Mind host and pinned Relate 1.0.1. The probe used
the App's production coding owner for one Importer phase, with zero starts
before release. Both reviews accepted exact manifest SHA-256
`6159372B34B8E32E97B613758400E61CFCD4BD76DC201C58409E148B62C00989`.
The probe contains no calls to the composer or the source execution path.
The migrated j11 viewer and history were outside the attempt.

## Original attempt

Claude Code 2.1.334 with SHA-256
`2D475C75332DFEB351A5B3596AFDEF2D9C9A221364B8C975C52BF350A3F62886`
started, reported `zai-org/GLM-5.3` and `default` permission mode, and
reported the `constellate` MCP server connected. The advertised tools were
the existing role's Read, Write and three permitted Mind tools. The init
listed one additional bundled plugin, exactly `cc-plugin-verbs`, with
`path=builtin` and `source=cc-plugin-verbs@builtin`.

The recorder rejected the init using its prior four-name allowlist. It
preserved the rejected frame at canonical sequence 2 without settings. The
original process ended with literal exit `-1`. The bridge and local workspace
closed, and the canonical store retained three records. There were zero Mind
reads, file writes, checks, or approvals, and no result frame. The observed
startup fields therefore did not become Inspector settings. The owned
diagnostic exited `1`. Provider use and billing are unreported.

The original evidence stays under `.relate/owned-settings-20261203/a1`.
Its result SHA-256 is
`83A2DDCCEB231659F3486B518317CF666AB2387F4F87AFC1DFD985C639267D45`.
The retained init SHA-256 is
`96173DA90C58FB1B7F35EE07F2FB289E99AE393CF95EFA678C8AA8DAF9CE843E`.

The reviewed attempt used the configured Bitdeer route, the Claude client
budget of US$0.25, eight turns, and configured limits of 131,072 context
tokens and 8,192 output tokens. The working reservation was US$1. At the
advertised rates the eight-turn token scenario computes to about US$0.79,
or US$1.76 at the listed undiscounted rates. These are client settings and
estimates. [Bitdeer model pricing](https://www.bitdeer.ai/en/services/ai-inference/mdl-danujva0a5a5rh87sdlg)

## Compatibility check

The C9 candidate `b3f2212` adds only the exact bundled identity to the shared startup
metadata allowlist. It keeps the existing exact three-property shape, path,
source and uniqueness checks, the allowed tools and MCP server checks, and
the real Mind read requirement. The regression covers the previous four-name
init, the new fifth name, and rejection of a user-installed path even for the
new name. Both reviewers inspected the diff and matched the native record.

The original restricted VSTest command aborted after its test host could not
connect. The same baseline test binaries with loopback available ran 49
protocol cases. The new native metadata case was the one failure. The first
candidate run of the protocol, coding and hand-over classes finished with
147 passed and two failures. The synthetic Importer and Control reported
`CleanupUncertain` while draining stdout. The original reports are retained.
The prepared second native owner timed out waiting for release and confirmed
cleanup. It recorded `Attempted=false`. The same 149-case scope was repeated
with the same test binaries and timeouts. Both capture failures passed. The
serial run finished 148/149, with a different hand-over case timing out
during Git setup before CLI startup. That exact case passed in isolation on
the same binaries. The union covers 149 distinct passing cases. All original
failures are retained. The serial commands use xUnit RunSettings to serialize
the test collections. [xUnit RunSettings](https://xunit.net/docs/config-runsettings)

```powershell
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~StandardCliProtocolTests'
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~StandardCliProtocolTests|FullyQualifiedName~ClaudeCaptureTests|FullyQualifiedName~ClaudeHandoffTests'
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~StandardCliProtocolTests|FullyQualifiedName~ClaudeCaptureTests|FullyQualifiedName~ClaudeHandoffTests' -- xUnit.ParallelizeTestCollections=false
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~RootHookObservationsUnpairedMissingIdsAndRepeatedStdinStayLiteral' -- xUnit.ParallelizeTestCollections=false
```

The first command used the baseline build with the regression test already
present. The candidate commands used the C9 worktree with the Windows
Relate binary pinned through `CONSTELLATE_RELATE_BINARY`. All five reports
are retained separately under `.relate/owned-settings-20261203/checks`.

## Successful owned Windows run

Both reviewers approved one fresh attempt on manifest SHA-256
`C1EDDEBA887FA1980DF29C15B11FA8F719C1BE2174595DD8E9F38FAEB62DC317`.
It used the same Windows CLI, App and runtime pins, with C9 `b3f2212` Hooks
SHA-256 `D68F80DED2FAC7A4ACFE9AA9044BBBC47A31EF8A95BD70E9A2729191657AD945`.
The probe exited `0`. The native child, both pipes, bridge and workspace
settled. One real Mind read and one source write were recorded. The
captured source was never executed. The canonical readback contained 38
events, including 21 raw CLI receipts and no check or approval.

| Canonical sequence | Original CLI ordinal | Verified settings |
|---|---:|---|
| 2 | 1 | Model `zai-org/GLM-5.3`, startup permission mode `default` |
| 36 | 585 | Same model and native session, reported context window 131,072 tokens |

Both settings receipts retained their original frame digests and had
one raw-only receipt each. No effort value was reported. Claude's result
estimated US$0.075749. Provider billing remains unreported. Both reviewers
verified the terminal run and accepted the compatibility repair.

The same App binary loaded that new readback in a disconnected Windows
Timeline at 1100×760 and scale 1. The Inspector displayed unknown settings
at sequence 1, Model and Mode at sequence 2, and the reported window at
sequence 36. Effort and actual context use stayed unreported. All three
captures passed their named-control assertions. Replay closed with no
composer authority, no model, and the same input hash. The proof used
programmatic selection and replay controls.

The terminal native record and the canonical readback remain private under
`.relate/owned-settings-20261203/a3`. The result SHA-256 is
`D9A32D3D39457BC3FD56CB25281F78DBBD9980B54614CBAADD99624D490A56AA` and
the canonical readback SHA-256 is
`C6C0E7F42CF4E2ECF385BFC547414EDD7C1E4A654C457829A9BF9F0663E1F98E`.
The three renders and their receipt fences are under `windows-s10` and
`windows-s10.log` in the same ignored parent.

```powershell
& $dotnet $ownedSettingsProbe $attemptRoot $dotnet $relate $claude
& $nativeSettingsProbe $canonicalReadback $newCaptureDirectory
```

This verifies the forward read-only Claude settings path for the single
Windows Importer. Historical j11 settings remain governed by their original
receipts. Additional harnesses, D9's human walkthrough and rating, and the
fresh frozen H10 workflow retain their own gates.

## Settings replay on the current packaged App

The exact `c5f97da` App loaded the original 38-event Importer readback
on two isolated native Windows desktops at scale 1. It opened the
selected session in Timeline and rendered four history moments at both
1440×900 and 1100×760.

| Fence | Settings shown |
|---|---|
| 1 | Model, Mode, Context and Effort all read “not reported” |
| 2 | Model and Mode appear with their startup attribution. Context and Effort remain unreported. |
| 36 | The reported 131,072-token context capacity appears. Context use and Effort remain unreported. |
| 1 again | Rewind restores all four unknown states. Both viewport captures match their own initial bitmap. |

The live allowance control stayed hidden in every historical frame.
This verifies the historical boundary relevant to S08. A verified
same-account numerical allowance remains open for the selected live
Bitdeer route. The context capacity is a reported CLI setting.

Both native replays closed normally with exit 0 and empty stderr, on
isolated desktops with no foreground input. All 121 packaged viewer
files matched, and the original canonical readback stayed byte-identical.
No CLI model, account refresh or composer action ran. The full settings
matrix for other harnesses and the actual human review remain open.
Both independent reviewers matched the settings labels, image hashes
and retained input and accepted this bounded presentation evidence.

| Windows client | Trace SHA-256 | Result-frame SHA-256 |
|---|---|---|
| 1440×900 | `B36E03C482FD59370139BB6269E9D593EA8A2C32F98691F64D7B2FCE74C64339` | `1E5BDBF047996BB0940215E052811C6924C76206A439DDA29C7501B600C13E2B` |
| 1100×760 | `81C2C0550D949A36E71A5B4C283FCAB14D46FBF1A5BCFC91E951231A873C3B08` | `9B6EBDCF4D6D3F19F0A9A7F5CF2243340AE66BD3311971410D16A8AF8AE106ED` |

```powershell
$probe = '.relate/d9-docking-20261203/native-settings'
dotnet build "$probe/probe/Constellate.NativeSettingsReplay.csproj" -c Release -m:1 -nr:false -p:UseSharedCompilation=false
python "$probe/run_settings.py"
```

Private traces and captures are under
`.relate/d9-docking-20261203/native-settings`.

## 4 December first-party Haiku rule brief

The pinned Claude Code 2.1.334 executable reported an active first-party
sign-in without saving account identity in the preflight. One disposable
Windows Git workspace ran a read-only brief through the published
`cbcf591` recorder, mind host and Relate 1.0.1. The probe passed the test-only
arguments `--max-budget-usd 0.10` and `--max-turns 3` to the native CLI and
set a 60-second launch timeout. The client reported **US$0.00087526**.
The threshold and estimate are client figures. Provider billing was
unreported. [Claude Code CLI flags](https://code.claude.com/docs/en/cli-reference)

The launcher requested `haiku`. The original process reported
`claude-haiku-5-5`, a connected Mind bridge and no Write tool. It returned
success with zero tool denials. Relate recorded eight canonical events.
The exact owned session began at event 4, recorded the native model at
event 5, received the applied delivery of the controlled fixture revision
at event 6, and ended at event 8. Both the original session and Relate
closed cleanly. No file or composer answer was recorded.

The pinned Relate CLI exported all eight events from a byte-matched copy
of the closed store with `--read-only`. The original and copied files
retained their hashes. The ten exact packaged `cbcf591` product modules
then verified the Inspector in a separate Windows headless replay.

| Clock | Inspector model |
| --- | --- |
| 4 | Not reported before Claude's startup observation |
| 5 | `claude-haiku-5-5` · reported at startup |
| 8 | Same model after the recorded exit |
| 4 again | Not reported, with the same session selected |

Context, Mode and Effort stayed unreported. The readback was disconnected
with no composer authority. The XML recorded one passing case with no
failures or skips. Both independent reviews accepted the bounded model
and presentation evidence. Native model selection, additional settings,
account allowance and the D9 participant walkthrough remain open.

```powershell
pwsh -NoProfile -File .relate/haiku-owned-settings-preflight-20261204/Run-HaikuProbe.ps1
pwsh -NoProfile -File .relate/haiku-settings-replay-20261204/Run-Readback.ps1 -Attempt attempt-1
```

The first script guards its single original run directory. The second
used the saved recording without a model call. The original attempt and
its initial compile failure are retained under
`.relate/haiku-owned-settings-preflight-20261204`. The readback and test XML
are under `.relate/haiku-settings-replay-20261204`. Their SHA-256 values are
`25951A7C0862C554EDA3AF64B5C4C6A5F82B70DB0CFEDF02D986E55E450841DF`
and `377AD83D276579036467E6959E092A057A1C32B3793A382561EFC3C6043CC2B5`.

### Native Windows readback of the Haiku model

A private read-only viewer opened the same eight-event Relate export
with the production Avalonia window and Inspector from the `ddd4231`
Windows replay-only kit. It preselected the owned session at event 4.
Windows Computer Use changed the native Timeline slider through UI
Automation. The accessibility tree reported the clock, selection,
read-only history and settings at each stop.

| Event | Model exposed by the native Inspector |
| --- | --- |
| 4 | Not reported |
| 5 | `claude-haiku-5-5` · reported at startup |
| 8 | `claude-haiku-5-5` · reported at startup |
| 4 after rewind | Not reported |

Context, Effort and Mode stayed unreported. The native window opened at
1440×832 DIPs and 175% scale. Normal close returned exit 0 at event 4
with the same session selected. The viewer stayed disconnected and
read-only, with no composer authority. No model, account refresh or
new live session ran.

The first helper launch displayed the .NET install or update dialog with
its framework-dependent configuration. The retry used the kit's existing
self-contained runtime and closed normally. Both owned processes exited.
The viewer build passed with zero warnings and errors. All 511 packaged
App files and the exact original eight-event export matched their pins
before and after the run.

```powershell
pwsh -NoProfile -File .relate/haiku-native-20261204/Stage-NativeReview.ps1
pwsh -NoProfile -File .relate/haiku-native-20261204/Stage-NativeReview.ps1 -CheckOnly
```

The private evidence directory holds the initial runtime configuration,
four slider and Inspector receipts, the package checks and the terminal
lifetime receipt. The latter has SHA-256
`68E8E3BB636B4901E64DAEDD78058035F8501ADF12EE7ECE7BAA8B0EAE286E49`.
Both independent reviews accepted the scoped S10 observation. The
human walkthrough, native model selection and other harness settings
remain open.

### Native Haiku selection in an owned session

On 4 December the full Windows kit from `cf194d7` opened an isolated
Git workspace with the pinned Claude Code 2.1.334 executable and
Relate 1.0.1. The native **Start session** form defaulted to Sonnet.
The operator used the keyboard to select **Haiku**, enabled **Review
shared rules only**, and submitted a single short test brief. The
Timeline opened the resulting coding session and its Inspector showed
`claude-haiku-5-5` as reported at startup. After the turn completed,
**End Session** recorded the request and the observed process exit 0.
The Inspector retained the model after exit.

A read-only query on a snapshot of the closed store verified six
canonical events. Events 1 and 2 linked the exact brief and session.
Event 3 retained the native initialization with the model and
`ruleReadOnly=true`. Event 4 retained the native success result for
the same Claude process. The two native frames were raw-only
observations. Events 5 and 6 recorded the targeted end request and
the observed exit. The test created zero tracked or visible file
changes. The original store and snapshot kept their hashes.

```powershell
pwsh -NoProfile -File .relate/d9-native-model-selection-20261204/Start-NativeModelSelection.ps1
# Select Haiku and Review shared rules only in Start session, then end the test session and close the App.
pwsh -NoProfile -File .relate/d9-native-model-selection-20261204/Copy-ClosedModelLedger.ps1
python .relate/d9-native-model-selection-20261204/Verify-ModelSelection.py
```

The operator trace captured the picker value changing from Sonnet
to Haiku before submission. The native App, read-only query and final
verifier exited 0. The receipt directory holds the post-exit Inspector
observation and exact closed-store export. Both independent reviewers
accepted the bounded native run and readback. The export SHA-256 is
`30E69C2BFA8B5ABC7FB3697AA8C3B6B2599DAA69A0CF4E602C7A949C1E22E096`.
Provider spend for the first-party turn is unreported. This evidence
covers native Haiku selection. Other model choices and harness settings
retain their applicable scope, and the human D9 walkthrough remains open.

### Empty owned workspace entry

The native model-selection run opened a fresh workspace whose breadcrumb
said **Recorded workspace**. The Workspace view showed a missing importer
check before any task had run. The source fix uses the configured workspace
name and explains **Start session** before the first ledger event. It
keeps the importer example accessible as **Checkpoint demo**. Starting
the demo reveals the Inspector. An attempt that becomes unconfirmed
before recording a receipt offers inspection of the retained state.

The focused test reproduced the breadcrumb failure before the fix. Its
controlled cancellation covers the unconfirmed state at zero events.
Both independent reviewers accepted the revised interaction and its
scope. The walkthrough uses the pinned `850b624` viewer and the native
Haiku evidence uses the `cf194d7` H10 option.

The initial correction passed all 35 filtered App tests across desktop
workspaces, live workflow, runtime, keyboard continuity and harness
filtering. The first focused rerun used a round trip to Timeline and
stalled. The retry refreshed the current view
directly and passed in nine seconds with the pinned Relate binary and a
controlled Claude executor. This verifies the source change. Native
packaging and a repeat of the Haiku turn were outside this check.

```powershell
$env:TEMP = 'D:/Constellate/runs/Constellate-Opening-Failure-20261204/temp'
$env:TMP = $env:TEMP
$env:CONSTELLATE_RELATE_BINARY = 'C:/git/Constellate/.relate/full-published-kit-20261204/Windows full kit/relate/relate-windows-amd64.exe'
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --no-restore `
  --artifacts-path D:/Constellate/runs/Constellate-Opening-Failure-20261204/final-artifacts `
  -m:1 -nr:false -p:UseSharedCompilation=false -p:CopilotSkipCliDownload=true -p:CopilotCliBinaryPath= `
  --filter 'FullyQualifiedName~FreshOwnedWorkspaceLeadsWithSessionStartAndKeepsTheCheckpointDemo' `
  --logger 'trx;LogFileName=green-verified.trx' --logger 'console;verbosity=normal' `
  --blame-hang-timeout 45s --blame-hang-dump-type none --results-directory .relate/fresh-workspace-entry-20261204
```

## 4 December current package and Conversation retest

The exact `e662b83` Windows App passed two headless opens with the
packaged Relate and direct pinned Claude Code 2.1.334. Both opened and
disposed the workspace, preserved its identity, and reported zero
Claude starts, zero role results and zero model execution. The manifest,
App executable, App DLL, Relate and Claude hashes were unchanged.

One isolated native engineering attempt selected **Review shared rules
only** and **Haiku** and submitted a synthetic brief. The test inserted
a temporary executable to limit the attempt to one turn at a US$0.20
Claude client threshold. Conversation showed no reply or ready reply box
before the 65-second observation deadline. The window closed and Relate
exited. Application workspace disposal was unconfirmed in this attempt.
The read-only query of a verified copy of the closed store returned
exactly two applied events, `TaskCreated` and `SessionStarted`. There
was no recorded Claude protocol initialization, completed turn or
session exit. Model execution and cost for that attempt are unreported.

A local no-model reproducer exercised the temporary executable's
Windows process setup. A dummy child given one line over a pipe returned
its acknowledgement directly. With the same no-window, non-redirected
intermediate process used by the budget executable, the child timed out
and neither output stream reached the parent. Explicit forwarding restored
the input, acknowledgement and both output streams. This reproduces a
defect in the test setup. The normal launcher uses the direct Claude
executable. That first attempt left live Conversation unverified. The
earlier native `cf194d7` receipt records a
successful first-party Haiku rule-review turn on that revision.

Private engineering receipts remain under
`D:/Constellate/runs/Constellate-E662-FirstParty-Conversation-20261204`. Reproduction
commands used and receipt SHA-256 values follow.

```powershell
$evidence = 'D:/Constellate/runs/Constellate-E662-FirstParty-Conversation-20261204'
pwsh -NoProfile -File "$evidence/Verify-DirectFirstPartyStartup.ps1"
dotnet build "$evidence/relay-check/RelayCheck.csproj" -c Release --nologo -p:NuGetAudit=false
python "$evidence/relay-check/check.py"
```

| Receipt | SHA-256 |
| --- | --- |
| `direct-first-party-startup/verification.json` | `EB08AAC895C585FBD8116212E83E3694AC89A175FED6DEE58B9B0AB5B0DB2626` |
| `one-turn/trace.jsonl` | `A996215DF36B7E27ECDDDB3F5D40A4711BF07E4720DE774EA628EE90BC0596ED` |
| `canonical.jsonl` | `2016023159ED07C7D5D9DF1C68EC544DF4E1E5C6509F8C2A8FD5A87AEC48F183` |
| `relay-check/result.json` | `DAA637C5E8CAA9B06915C59BE7CF78201EDDA29A16431676EA3B03BDC5586329` |

The direct startup script requires a fresh output path. Copy the
`relay-check` fixture before rerunning it to preserve its receipt.
The native attempt was made once. D9 human acceptance and the H10 fresh
approved run remain open.

### First-party Haiku reply on the current Windows App

The same packaged `e662b83` App submitted one **Haiku** brief with
**Review shared rules only** selected on the signed-in Claude Code
account. The test used a fresh Git workspace and a separate inactive
Windows desktop. The corrected budget wrapper forwarded all three process
streams to the same pinned Claude Code 2.1.334 executable. Two independent
reviewers approved the exact 18-pin attempt manifest. No-model checks
verified the Haiku form, two-way stream traffic and EOF, and forced
cleanup of a test process and its descendant.

The native App displayed the expected initial reply in **Conversation**
and the **Message this session** composer reported **Ready**. The native
startup reported `claude-haiku-5-5` and the rule-only tool policy. After
the test requested session end, Claude exited 0, the App closed and
disposed the workspace, and Relate exited. The turn reported a client
cost estimate of **US$0.0007518**. The wrapper configured one turn at a
US$0.20 client threshold. Provider billing remains unreported.

The read-only query on a verified copy of the closed Relate store found
seven events. The task, session start, exact Claude reply, end request
and observed exit were applied. The native initialization and result
were raw-only observations. The reply and exit belonged to the same
session. The test recorded no file change, user follow-up, or human
rule approval. The copied snapshot and original store kept their hashes,
and the disposable Git workspace had zero visible changes.

These commands produced the retained one-turn receipts.

```powershell
$evidence = 'D:/Constellate/runs/Constellate-E662-FirstParty-Piped-20261204'
python "$evidence/Run-LiveReply.py" one-turn 6B2C63252103FF520B34BD1538373AE583652E15315D71735818238E5016810E
pwsh -NoProfile -File "$evidence/Copy-ClosedLedger.ps1"
python "$evidence/Verify-Observation.py"
```

The one-turn probe and the read-only query exited 0. The first local
summarizer used the wrong event field casing. The corrected summarizer
exited 0 on the same retained export. The sealed run remains single-use.

| Private receipt | SHA-256 |
| --- | --- |
| Native trace | `4E2A697B12E18D24A9565A17962BC3DDADBAEA43CC369DCEFE87A8BFACC11F5E` |
| Closed canonical export | `EEF6BA7CDD27725A2491B8B4909F8CABB433DA12BBA0DB34BB39BA1E7662BDE5` |
| Sanitized ledger observation | `B83F982151E09DF95FC71CD7E6ABCE29833A36455D777085680C5367A5A18633` |

This one-turn test verifies the packaged App's first-party initial reply
through the test budget wrapper. The direct production launcher has its
own model-free verification above.

### Follow-up and recall in the signed-in Haiku conversation

The same packaged Windows App from `e662b83` started one Haiku
session with **Review shared rules only** on the signed-in Claude
account in a fresh Git workspace.
The initial brief supplied a synthetic code and asked for a fixed reply.
After **Message this session** reached **Ready**, the test entered one
follow-up in Conversation and clicked **Send**. Claude recalled the code
from the first brief. The second reply and the initial reply both
remained visible in the original thread.

The native probe verified one exact follow-up command targeted the
original session. It observed Claude's input echo and successful turn
result before the second visible reply. A read-only query on a verified
copy of the closed Relate store confirmed the same ordering and exact
reply. Both native initialization frames reported `claude-haiku-5-5`
and rule-only operation for the same native session. Relate kept 12
canonical events, including two applied reply observations, the request,
echo, result and the observed exit 0. It recorded zero rule approvals
or file-write events. The original store and snapshot kept their hashes,
and the Git workspace had zero visible changes.

The Windows probe used an inactive desktop and the reviewed budget
wrapper. The wrapper allowed one process and configured a US$0.20
client threshold. The probe sent the initial brief and exactly one
follow-up. Claude's final result reported **US$0.00034759** in the
client cost field. That field is a reported value at close. The combined
provider bill is unreported. The wrapper, App and Relate closed
normally.

```powershell
$evidence = 'D:/Constellate/runs/Constellate-E662-FirstParty-FollowUp-20261204'
python "$evidence/Run-NativeFollowUp.py" two-turn 4C442D83DEC17C0996526298E61D31499E7B805338331F93AE478E95804580DA
pwsh -NoProfile -File "$evidence/Copy-ClosedLedger.ps1"
python "$evidence/Verify-FollowUp.py"
```

These commands produced the retained receipts and exited 0. The first
local ledger summary assumed a single initialization frame and did not
report its model. The corrected summary verified both frames against
the same native session on the original read-only export. Both
independent reviews accepted the active-session evidence.

| Private receipt | SHA-256 |
| --- | --- |
| Native two-turn trace | `710356E4EB8C1F2B6B411CF98ADF702A71E23D78F099C0C189D8DD08C60D0343` |
| Closed canonical export | `2AC6AA92CEA1D8A8F74F7857862D88F93AA8389980DC3E37F0D156C443A598F9` |
| Sanitized ledger verification | `A3C2723CA48AA5B02AB84587D3D9945F0F7452E4B94970E883488FABFFB44721` |

This verifies follow-up and retained context during one active owned
session. Resume after closing the app, VS Code attachment, human D9
and the fresh H10 recording remain separate.

## Signed-in Sonnet file capture on Windows

The `e662b83` Windows full kit started an owned session through the
signed-in Claude account and observed `claude-sonnet-5-5`. The model
wrote the requested disposable C# file and returned a successful turn.
Relate retained six events and no file observation. The native probe
timed out waiting for the linked file. Its bounded relay recorded exit
3 in Relate after the original process timed out.

A model-free launch of the exact packaged helper reproduced the failure.
The self-contained App publish gave the four-file helper a runtime
configuration that required a nearby `hostpolicy.dll`. Converting that
configuration by itself still left a bundled runtime-pack entry in the
dependency manifest and failed to resolve CoreCLR. The `bbeb34f` fix
stages both metadata files for the supplied installed .NET runtime.
It seals the private copies and preserves the managed DLL bytes. A
synthetic control on Windows ran both staged hook commands. It
recorded the file as absent before Write and captured the same bytes
as the checkout after Write. All 28 focused source tests passed.

The clean `bbeb34f` Windows package verified its 583 payload files and
both keyless replays. A single signed-in Sonnet run then produced two real
matching Write boundaries, one applied `FileWritten` receipt and a file
link in Conversation. The link opened the file in Inspector. The native
probe stopped waiting for an exact source preview. Ordinary owned-session
files show **Source code is unavailable for this file version**. The
model returned a successful turn. The probe never reached **End Session**.
The relay timeout again led to recorded exit 3.

A separate native reopen started zero models and retained all seven
original receipts. **Verify checkout file against this version** appended
one passing digest check. A query on the closed Relate copy verified
`WORKS_ON`, `PRODUCED` and `CHECKED_AGAINST` on the same task,
session and artifact. The recorded and measured SHA-256 values and the
post-Write snapshot bytes matched the checkout. The two live attempts
each used a US$0.20 client threshold and three-turn limit. Provider billing
was unreported.

```powershell
$before = 'D:/Constellate/runs/Constellate-E662-Sonnet-File-20261204'
$after = 'D:/Constellate/runs/Constellate-BBEB34F-Sonnet-File-20261204'
$env:CONSTELLATE_RELATE_BINARY = 'C:/git/Constellate/.relate/freeze-engineering-e662b83-20261204/Windows full kit/relate/relate-windows-amd64.exe'
pwsh -NoProfile -File "$before/Verify-PatchedPackageHelper.ps1"
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj -c Release --no-restore -m:1 -p:CopilotSkipCliDownload=true -p:CopilotCliBinaryPath= --filter 'FullyQualifiedName~ClaudeHookHelperTests|FullyQualifiedName~ClaudeBriefRunTests|FullyQualifiedName~ClaudeHandoffFileVersionTests|FullyQualifiedName~RootHookObservations'
python "$after/Run-NativeCoding.py" coding F1FE96133DB71171C464705AE64E175DE6B7C5642D568352ECBB75A0ECF0327E
python "$after/Run-Readback.py"
pwsh -NoProfile -File "$after/Copy-CheckedLedger.ps1"
python "$after/Verify-FileReadback.py"
```

| Private receipt | SHA-256 |
| --- | --- |
| Corrected Windows package manifest | `2914AA4241231F7C3978A0B75F8289070BD76A78072EBD292440B7516DBF0838` |
| Synthetic packaged-helper control | `438E8827E4AE9227174FDE49F822559D5EB3F51642700EB99A36199D7BA19983` |
| Corrected live trace | `7E8788832B120EDAF5B402B621F61D16F0365B75E92E6A2A06A0FF874044FCAC` |
| Model-free native readback | `40A906D7F5E8906C9132ACEDAECA763ED8E4FE638C1058C036ED2CAA68B11098` |
| Relate graph query | `AFB78140CA1E76787830E365AFADE245ADF02BA8BA36345630C51534B06A8702` |

Both independent reviewers accepted the signed-in Windows file capture
and digest evidence for one owned session. The corrected kit reports
`ReleaseReady=false`. This run reached the file link and digest check.
A source preview and normal live closure were outside the observed result.

### Previewing retained Sonnet source in Inspector

The `d8d45a0` Windows package opens an ordinary Claude file link in
Conversation and shows the exact version in the read-only Inspector.
The preview reads the private retained snapshot for the selected applied
Relate receipt and verifies its SHA-256. Reopening requires the retained
capture under the configured run root. A missing or changed snapshot
leaves the source unavailable.

The native test used a disposable copy of the `bbeb34f` Sonnet workspace
and its eight canonical receipts. It rebound the private capture's
locator fields to the copy, preserved all original captured bytes and
deliberately changed the checkout file in the copy. The **Conversation**
file link opened the original source. Rewind before the write hid it.
Returning to the later clock restored the same preview. The App, workspace
and Relate closed. The copied ledger returned the original eight event
rows byte for byte. The test started zero models.

All 13 focused Recorder and 68 targeted App tests passed. The 583-file
Windows engineering kit passed both keyless replays and reports
`ReleaseReady=false`. Both independent reviewers accepted the retained
source readback. A later run on the same package verified a fresh live
write, exact source preview, normal Claude exit and archive reopen.
Shell and build tools, VS Code attachment, human D9 and H10 remain open.
[Signed-in Sonnet through archive](2026-12-03-live-session-through-archive.md#signed-in-sonnet-file-through-archive-on-windows)

| Private receipt | SHA-256 |
| --- | --- |
| Windows package manifest | `64122A6E93EF11CDA22C348F6B21717E849CD75067254C374A8C46B97A17EE6E` |
| Native preview and rewind trace | `5B24846927AF35CCB1F8DBBD7D82E0C088EBCB699C1907FAF6979E7CBD327305` |
| Read-only ledger verification | `31039262D9A740EA41C182F3714A15CFD29C4DF412D311933A2A7AC5CCFF713C` |

The private evidence is under
`D:/Constellate/runs/Constellate-Ordinary-Source-Preview-20261204`. The local signed-in
shortcut, `Start-Constellate-Claude.cmd`, now selects this package.
Its `-VerifyOnly` result confirmed the signed-in account route and all
583 payload files. A separate headless first open and reopen preserved
the same workspace identity and recorded zero model starts.

```powershell
$preview = 'D:/Constellate/runs/Constellate-Ordinary-Source-Preview-20261204'
python "$preview/Run-Preview.py"
pwsh -NoProfile -File "$preview/Verify-PreviewLedger.ps1"
.\Start-Constellate-Claude.cmd -VerifyOnly
pwsh -NoProfile -File "$preview/Verify-AccountStartup.ps1"
```
