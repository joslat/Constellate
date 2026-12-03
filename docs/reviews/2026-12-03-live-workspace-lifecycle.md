# Real Windows workspace lifecycle check

3 December 2026. A fresh, disposable Git workspace opened with the relocated
`c5f97da` Windows package. The user requested a real bounded check and a
comparison of the seven-step product lifecycle with the current build.
[Product lifecycle table](../what-is-constellate.html#lifecycle)

## Command and result

From `C:\git\Constellate`, using the local verification helper and the
configured Bitdeer key in process memory:

```powershell
dotnet build .relate/lifecycle-20261203/probe/Probe.csproj -c Release --nologo
python .relate/lifecycle-20261203/run_lifecycle.py
```

Final probe build passed with zero warnings and errors. The probe drives the
packaged App on private native Windows desktops at 1440×900. It uses the
production launch parser and owner and invokes the actual **Start checkpoint
task** and **Review immutable files** buttons. It renders the packaged Timeline
and then closes and reopens the same workspace. The installed pinned Claude
Code 2.1.334 uses `zai-org/GLM-5.3` through Bitdeer. The standard client limits
applied per child, including a US$0.25 estimate threshold and eight turns.

| Observation | First open and run | Reopen |
| --- | --- | --- |
| Initial sequence | 0 | 69 |
| Model launches and confirmed role results | 2 and 2 | 0 and 0 |
| Timeline at sequence 69 | 2 ended Claude sessions, 2 deliveries, 2 file versions | Same counts and workspace identity |
| Native workflow | Immutable-source review opened and exposed the explicit local-check action | Saved history available, generation unavailable |
| Shutdown | App and its Relate child exited | App and its Relate child exited |

Both CLI children reported success, closed and drained their output pipes.
The two original Claude result estimates were US$0.044591 and US$0.058984,
totalling US$0.103575. Provider billing remains unverified. Both App runs
exited 0, and all 614 staged product files matched before and after. The
desktop remained on the user's original surface throughout the probe.
[Native Timeline capture on reopen](../images/walkthrough/timeline-live-reopened.png)

The run stopped at source review. Generated source was left unexecuted, and
no rule approval or proposal was submitted. This evidence covers the fixed
workflow’s launch, source-review boundary, observed session endings and history
retention. Arbitrary briefs and follow-ups, autonomous Overseer actions, a
general Finish action and in-app Archive remain open. H15 retains the earlier
completed real four-session workflow and human approval. D9 and the frozen
release gates retain their existing scope.
[Accepted four-session Windows result](2026-11-30-native-joint-acceptance.md)

Private receipts, command helper and raw observations are under
`.relate/lifecycle-20261203/e2e-ewb7l_3n/` and `.relate/lifecycle-20261203/probe/`.
The first helper compile exposed that the saved-history flag is internal. The
successful probe verifies the rendered saved-history message and Start button
availability through public UI state. Both independent reviews accepted the
bounded lifecycle evidence and the corrected product overview. No production
code changed.
