# Real Claude Code session through archive and reopen

3 December 2026. An isolated 1440×900 Windows desktop ran the App from
clean source `678e94ec301c785b8c8360ba81601b8bb4d72e2e` against the
actual mind host, pinned Relate 1.0.1 and a fresh disposable Git checkout.
The probe prepared the checkout with Git, then used the production UI
controls. It started Claude Code 2.1.334 with Bitdeer GLM‑5.3 from a
user-brief form, interrupted the active turn, and sent a follow-up to
the same process. Relate retained the command acknowledgement, the
exact follow-up echo and its successful result. End Session led to
an observed exit 0.

The same window rewound Timeline behind the exit and returned to the
latest clock. Finish Task recorded the outcome and linked the original
session. Archive moved the task out of the active list. A second
credential-free desktop reopened the same workspace and displayed
the archived outcome and its session link. All 14 ordered receipt
IDs matched. Both desktop owners settled. Claude reported a
US$0.005375 client estimate under a US$0.25 per-child threshold.

This run did not exercise the workspace chooser, automated Overseer
reply, human rule approval, or the five-task usability check. Earlier
native evidence covers the chooser. The checkpoint run `j11` covers
the human rule approval and Relate provenance.
[Workspace chooser](2026-12-03-workspace-entry.md) ·
[Real checkpoint acceptance](2026-11-30-native-joint-acceptance.md)

```powershell
$root = '.relate/owned-lifecycle-real-20261203'
dotnet build "$root/native-probe/Probe.csproj" -c Release -m:1 --artifacts-path "$root/artifacts" -p:CopilotSkipCliDownload=true --nologo
python "$root/native-probe/run.py"
python "$root/native-probe/run.py" --reopen-only owned-live-8f6nlv37
```

The build and live/reopen pair exited 0. The native App SHA-256 is
`D8C7A1645806A14CA4EDA75B29163E2943AA1573A143D9CD270DE2B61A1216B7`.
The ordered receipt digest is
`1A24E56D79191CF10B7080B86D38B59D1EF698A90694C64DA42BC3E9EC51411E`.
The last command recaptured the archive after its entrance transition
without starting a model. [Reopened native archive](../images/walkthrough/owned-session-live-archive.png)

## Signed-in Sonnet file through archive on Windows

On 4 December the signed-in Claude account route ran on the
`d8d45a0` Windows package in a disposable Git workspace. The
checkout was initialized with Git. From **Start session**, Claude Code
2.1.334 reported `claude-sonnet-5-5` and wrote one small C# file.
**Conversation** linked the file. **Inspector** showed the exact
captured source and **Verify checkout file against this version**
recorded a matching digest.

The probe clicked **End Session** after the successful turn. Relate
recorded the explicit request at event 8 and the observed exit 0 at
event 9. The relay confirmed the original Claude process also exited 0.
**Finish Task** recorded the test outcome at event 10 with the exact
session, file version and digest check attached. **Archive Task**
recorded the transition at event 11.

A second native window reopened the same workspace with zero new
model starts and showed the archive, outcome and file link. All 11
canonical receipts remained byte-identical. A read-only Relate query
confirmed the check, artifact, session and task path and all three
completion evidence links. Both windows and Relate children closed.
One initial brief used a three-turn limit and a US$0.20 client
threshold. Provider billing was unreported.

```powershell
$proof = 'D:/Constellate/runs/Constellate-D8D45A0-Owned-Claude-Lifecycle-20261204'
python "$proof/Run-NativeLifecycle.py" coding E0D26F6496B00969077F108131ADD645119F12EA0482A46AA5A0A4931E277CA2
pwsh -NoProfile -File "$proof/Copy-ClosedLedger.ps1"
python "$proof/Run-NativeLifecycle.py" reopen
pwsh -NoProfile -File "$proof/Copy-ClosedLedger.ps1" -AfterReopen
python "$proof/Verify-Lifecycle.py"
```

| Private evidence | SHA-256 |
| --- | --- |
| Windows package manifest | `64122A6E93EF11CDA22C348F6B21717E849CD75067254C374A8C46B97A17EE6E` |
| Native live trace | `0C18973899B56C990E9BB969106B6936A3FF949BBA627AD778D5223A1320BC20` |
| Native reopen trace | `D7107B9F28920D1F7FCBF4C814C8FC18287CBE8CA80C105558DD0279BCA74DDF` |
| Canonical export before and after reopen | `4D37877328E86E6A32FA26D72415D621989F7756863CF8657BB84DB6BF2B6947` |

Both independent reviewers accepted the signed-in file and archive
evidence from native controls and a synthetic outcome. The workspace chooser, follow-up,
interrupt and Overseer have separate evidence. The human walkthrough,
fresh checkpoint approval and release acceptance remain open.

## Windows replay kit from the same source

Clean `678e94e` published and relocated a 669-file Windows x64 kit.
The manifest SHA-256 is
`5C84D4CCCD72A53BEF8DF99076519C56124CA084247C26DFE8F4B6E5A2421F80`.
Both keyless replays exited 0 with 21 authored or 22 recorded events,
24 passing rows and the expected stale holders. The package retained
all its hashes. The Copilot and Relate notice checks passed 18 and five
cases, and all 21 native artifact checks passed. The pinned Relate CLI
queried a fresh closed-store clone and returned one row with 23 of 24,
row 17 missing, then 24 of 24, the earlier recipients and the exact
human sentence. The five store files and snapshot kept their hashes.
[Proof query](../../demo/checkpoint-proof.cypher)

The retained command outputs are in
`.relate/freeze-current-678e94e-20261203`. The aggregate
`Invoke-ReplayKitQualification.ps1` exited 1 at the prerequisite
Windows directory symlink fixture under
`.relate/native-qualification/c59bbdd7ef2e48e3898ae713e7d6fa7f`.
The direct checks above retain their bounded scope. Full native
Windows confinement, native macOS, candidate selection, and a fresh
frozen recording are still open.
