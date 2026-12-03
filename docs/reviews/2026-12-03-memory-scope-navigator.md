# Memory scope navigator on Windows

3 December 2026. The user made workspace and session lifecycle and memory
exploration the top product priorities. This App increment implements the
first read path against the current workspace's existing Relate evidence.
[Priority and authority](../build-authority.md#product-priority-update--3-december-2026)

## Scope and behavior

**Workspace** preserves the existing rule and revision browser, retention
and optional Ask. **Task** shows the exact revisions in recorded packets
for sessions with that observed task. **Session** shows the selected
session's recorded packets, even when its task is unreported. The existing
harness filter applies across Task and Session. Both scopes follow the
selected clock and link to packet evidence. A packet records host-side
issuance. The App keeps acknowledgement and model use unreported.

Current and superseded revisions have explicit labels. Focus follows the
same packet control across refresh, or returns to the scope selector if
the clock or filter removes it. Workspace search and retention controls
are disabled outside their scope, including stale control activations.
**Personal** reports the unavailable home mind. The home Relate store,
cross-project exploration and facts about individual harnesses remain
future work. No ledger schema or write route changed.

## Verification

```powershell
$proof = '.relate/memory-scope-20261203'
dotnet build tests/Constellate.App.Tests/Constellate.App.Tests.csproj -c Release --artifacts-path "$proof/build" -p:CopilotSkipCliDownload=true -m:1 --no-restore --nologo
& "$proof/build/bin/Constellate.App.Tests/release/Constellate.App.Tests.exe" -class Constellate.App.Tests.RecordedViewsTests -class Constellate.App.Tests.SurfaceMotionTests -class Constellate.App.Tests.WorktreePresentationTests -xml "$proof/verified-affected.xml"
& "$proof/build/bin/Constellate.App.Tests/release/Constellate.App.Tests.exe" -method Constellate.App.Tests.SelectedWorkspaceTests.OwnedMemoryPinsTheExactImportedRuleAcrossReopenAndKeepsHistoryReadOnly -xml "$proof/retention.xml"
dotnet build "$proof/probe/Probe.csproj" -c Release --nologo
python "$proof/run_native_scopes.py"
```

The final Release build produced zero warnings and errors. All 31 affected
rendering, motion and worktree cases passed. The owned retention case passed
through reopen and verified that the hidden Session-scope action left the
ledger fence unchanged. The scope regression checks exact Task and Session
text, filtering, rewind, keyboard focus, and hidden search actions.

Both isolated native Windows runs passed all six observations at 1440×900
and 1100×760. They used the public 22-event curated recording with Relate.
At event 132, Task showed three distinct revisions and Control's Session
showed one. Rewind to event 0 removed the future delivery and returning
restored it. Personal stayed unavailable. Switching back to Workspace kept
the passing selection and clock. Both App runs exited 0 and their Relate
children exited. The runs were keyless and involved no live harness or
composer action.

The native App SHA-256 was
`7D63A1FA96F20B030E8EC69471EEE7F76F5F23FAC5C5D72CD4EC8F78235E400C`.
The [public minimum-size capture](../images/walkthrough/memory-task-recorded.png)
has SHA-256 `9C977E27223F3D7A3EEF35FB646624E43235AF19AC04FF42337AC076ED11DCD1`.
Local receipts are under `.relate/memory-scope-20261203`.
Both independent reviews accepted the implementation and these bounded
source, keyboard and native-rendering results.

The preceding packaged App remains the baseline for the recorded freeze
evidence. The new navigator has the scope verified above. The broader
Memory actions, the human D9 repeat and the release gates remain open.
[Exact baseline Windows App results](2026-12-03-windows-app-source-suite.md#full-suite-on-the-packaged-windows-docking-candidate)
