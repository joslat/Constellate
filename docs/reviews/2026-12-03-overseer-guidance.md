# Overseer guidance at the selected clock

3 December 2026. The D21 Observe and Suggest slice is available in the session Inspector. It can point to a pending proposal, an unconfirmed command acknowledgement, an unfinished ended session or an earlier delivered rule. The rule guidance links the delivered packet and the exact current approved revision. If the user stopped the session, guidance leaves the next action with them.

For a live owned session ready for a follow-up, **Prepare a follow-up…** opens an editable draft. An existing draft stays in the text box and the proposed text appears separately with an explicit replacement action. The draft asks the session to read the current rule and report how it affects its plan. The user sends it through the regular follow-up control. Recorded history exposes evidence links and guidance.

The isolated Windows App replayed the public 22-event store recording through Relate. The direct stale query returned two sessions. The Inspector matched one session's earlier packet and approved revision, hid the advice before the approval at event 103, and opened the earlier packet at the unchanged clock. At 1440×900, the recorded screen showed both provenance links and the read-only composer. The App and its Relate process closed cleanly. The run used zero model calls.

The isolated Windows App suite passed **42 cases**, covering the current clock, unaffected Control, fresh Fixer, previous receipt, and explicit interruption. The two independent reviews accepted the scoped guidance after checking authority, interruption wording and draft preservation.

[Native Overseer replay](../images/walkthrough/overseer-guidance.png)

```powershell
dotnet test tests/Constellate.App.Tests -c Release --no-restore -m:1 --artifacts-path .relate/d21-guidance-20261203/build -p:CopilotSkipCliDownload=true --filter 'FullyQualifiedName~OverseerGuidance|FullyQualifiedName~OwnedSessionCommand|FullyQualifiedName~KeyboardFocus|FullyQualifiedName~ReplayTests' --logger 'trx;LogFileName=d21-guidance-v3.trx' --results-directory .relate/d21-guidance-20261203
dotnet build .relate/d21-guidance-20261203/native-probe/Probe.csproj -c Release --no-restore -m:1 --artifacts-path .relate/d21-guidance-20261203/build -p:CopilotSkipCliDownload=true --nologo
python .relate/d21-guidance-20261203/native-probe/run.py
```

The native App SHA-256 is `C7A8DFCAC95A266A3A602D5437857CE6BFC6A725847CDAF30DC45BA16CCC294E`. The test report SHA-256 is `15DCC72DD04990B1F31B283BD7FA2133A1DE6F9FF3DCB5F7646B43D0EF7EDDA5`. The final native receipt is under `.relate/d21-guidance-20261203/d21-native-20hdz5e_`.

The live suggestion dialog and the opt-in reply still need their own acceptance. The recorded approval in this probe comes from the existing public recording.
