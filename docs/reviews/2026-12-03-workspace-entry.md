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
This increment adds the workspace entry point. User-entered coding briefs,
Finish, Archive and switching between saved workspaces remain product work.
The verified checkpoint rehearsal candidate stays available.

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
