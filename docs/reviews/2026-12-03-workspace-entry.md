# Create and open a workspace from the App

3 December 2026. Ordinary desktop `--live` without `--workspace` opens a
chooser before starting a workspace owner. Choose **Open Git repository…**
and select the checkout root, or enter a name under **Create workspace…**
and select its parent folder. Explicit `--workspace`, headless verification,
cohort and keyless replay keep their launch routes. A selected repository
displays its checkout name in Workspace and Presence.

A new checkout initializes in an exclusively reserved staging directory beside
its destination. Publication preserves an occupied destination, even if it
appears after validation. A later startup failure can leave a published Git
checkout that the user can reopen. Opening a repository from the picker
rechecks the chosen root and Git metadata paths before creating workspace
state. The `.relate` identity and store remain under the selected repository's
Git home, which linked worktrees share.
The Windows path was executed. Linux and macOS use the corresponding native
exclusive operations and still need native qualification.
[Windows directory move](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefilew) ·
[Linux no-replacement flag](https://kernel.org/doc/html/v6.18/filesystems/vfs.html) ·
[Darwin rename flags](https://raw.githubusercontent.com/apple-oss-distributions/xnu/main/bsd/sys/stdio.h)

## Verification

The Windows Release build finished with zero warnings or errors. All 32
opening and launch cases passed. Six further ownership cases passed and
covered durable creation and reopen, refusal to adopt or replace occupied
directories, and rejection of a selected nested checkout that disappears
between selection and startup. The test fixture records controlled role
starts. The separate native probe supplies the zero-start production owner
evidence. The initial combined xUnit filter selected zero cases, and an
early assertion incorrectly expected no fixture-start receipts. The final
separate invocations and the original results stay in the local evidence.

The production `--live` route opened the chooser on a private Windows
desktop. Cancel returned 130 and left no run directory. Two further native
probes exercised the actual chooser controls with test-supplied folder
responses. The production Claude owner created and reopened the same
named workspace at event 0. Both runs matched the Git configuration and
the original workspace identity. Both App and Relate processes exited,
and Claude reported zero coding starts and zero role results. The operating
system's folder dialog was outside the create and reopen probes.

The authored and recorded keyless routes both exited 0 with their expected
21 and 22 events and passing results. They did not initialize the UI.
This startup increment added the workspace entry point. The verified
checkpoint rehearsal candidate stays available.

```powershell
$proof = '.relate/workspace-entry-20261203'
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --artifacts-path "$proof/build" -p:CopilotSkipCliDownload=true -m:1 --no-restore --nologo
$runner = "$proof/build/bin/Constellate.App.Tests/release/Constellate.App.Tests.exe"
& $runner -class Constellate.App.Tests.DesktopOpeningTests -class Constellate.App.Tests.LiveLaunchTests -xml "$proof/final-opening.xml"
$methods = @(
    'WorkspacePickerCreatesADurableRepositoryAndReopensItWithTheSameIdentity'
    'WorkspaceSelectionIsExplicitAbsoluteOptionalAndLiveOnly'
    'DefaultFreshStartupUsesOnlyItsOwnedGitCheckoutAndNeverCwdAsSource'
    'SelectedRepositoryReopensOriginalIdentityHeadAndReceiptsWithFreshOwnedSessions'
    'PickerRechecksItsExactGitRootBeforeCreatingWorkspaceState'
    'NewWorkspacePublicationNeverAdoptsOrReplacesAnOccupiedDirectory'
)
$filters = @($methods | ForEach-Object { '-method'; "Constellate.App.Tests.SelectedWorkspaceTests.$_" })
& $runner @filters -xml "$proof/final-ownership.xml"
dotnet build "$proof/probe/Probe.csproj" -c Release --nologo
python "$proof/run_native_entry.py"
```

The native App SHA-256 was `1FAFCBA1AA6915F44B3C92CC89DF585DC7EE75F6166715D080BAD20B26E3CF61`.
The [chooser capture](../images/walkthrough/workspace-picker.png) is the
500×340 Windows view with no user folder or credential shown. Local
receipts are in `.relate/workspace-entry-20261203`, including
`final-opening.xml`, `final-ownership.xml` and `native-4u9m27uk`.
Both independent reviews accepted the implementation and the bounded Windows evidence.

The `c434a89` rehearsal on 4 December also opened the production chooser
and the Windows **Choose where to create the workspace** dialog. The
computer-use helper could read the attached dialog but rejected input
against its separate screenshot ID. The workspace name was accepted by the
chooser and the parent selection was incomplete. The original App process
was gone on readback and no workspace or run directory was created. Earlier
controlled-folder creation and reopen remain the completed evidence.

## In-app workspace switching

In the Claude Code live development build, open **Presence → Workspaces…**
or press **Ctrl+Shift+O**. The chooser lists the windows open in the current
app. New and Open use the same local Git picker as startup. Opening a saved
folder reuses its Relate identity. Each open window keeps its own view,
clock, draft and workspace owner. The chooser checks the selected Git
binding and persisted workspace identity before bringing an existing
window forward. A different linked checkout cannot open a second owner for
the same store. Reopening a recently closed window waits for the previous
owner to finish closing.

The native Release probe passed at **1440×900** and **1100×760** on
isolated Windows desktops. It used the production owner, pinned Relate and
installed Claude Code. It exercised the routed keyboard shortcut and
Escape, verified focus return and distinct identities, restored a
minimized window with its draft and view, and confirmed both owners closed
with zero Claude starts. The probe supplied local folder selection and
dispatched routed keys. The OS folder dialog and physical keyboard were
outside this run. The first probe reached a control before its window was
ready to focus. After waiting for the view to settle, both sizes passed.

```powershell
$proof = '.relate/d18-workspace-switching-20261203'
dotnet build "$proof/probe/Probe.csproj" -c Release --no-restore -p:CopilotSkipCliDownload=true -m:1
python "$proof/run-native.py"
```

Release build output reported zero warnings and zero errors. The App SHA-256
was `198CB46FFE4937EDA082FD5EE1CC703E28F8B2669D7CE2BD1800CF3CCBDC0673`.
The receipts and captures are in `native-fo615m1z` under the proof folder.
Both keyless routes passed against the same Release build with the pinned
Relate binary. `--verify-replay` returned 21 events for the authored
`--events demo/checkpoint-story.events.jsonl` and 22 for
`--recording demo/recordings/first-live-claude/manifest.json`. Both reported
the passing 24-row result and both left the UI uninitialized. The complete
outputs are `authored.json` and `recorded.json` under the proof folder.
All **57 affected App cases** passed on Windows, with zero failures or
skips. The cases include saved receipt identity, stale checkout rejection
from both chooser routes, and waiting for the original owner's shutdown.
The two earlier 34-case runs passed before the final affected-group run.

```powershell
dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj --no-restore -p:CopilotSkipCliDownload=true -m:1 --filter 'FullyQualifiedName~DesktopWorkspacesTests|FullyQualifiedName~DesktopOpeningTests|FullyQualifiedName~LiveLaunchTests|FullyQualifiedName~PresencePresentationTests|FullyQualifiedName~SelectedWorkspaceTests' --results-directory $proof --logger 'trx;LogFileName=workspace-switch-verified.trx'
```

The TRX SHA-256 is `F1FB96E4C4F8A39EEF4B6ADA00E9702015F4666AB055761C147C93ED202D7511`.
Both independent source reviews accepted the bounded change. This increment
uses a chooser for currently open windows and local Git paths for reopening
saved workspaces. Launcher parity, a persistent workspace registry and native
macOS or Linux switching verification remain outside this increment.
