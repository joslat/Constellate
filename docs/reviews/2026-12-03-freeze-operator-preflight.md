# Freeze operator and judge preflight

3 December 2026. The Windows freeze guide now contains the exact launch
for `c434a8952ee271c012858f1583b87937e7cb2009`, conditional on D9 and
selection at freeze. The README opens with the captured public recorded
replay and the terminal command a judge can run from source. The capture
comes from the 22 selected observations. The accepted j11 run supplies
separate evidence of four real Claude Code roles and human composer approval.
[Freeze guide](../acceptance/freeze-rehearsal.md) · [Public recording](../../demo/recordings/first-live-claude/README.md) · [Accepted native run](2026-11-30-native-joint-acceptance.md)

## Judge route from source

Both README commands exited 0 with empty stderr from a fresh extraction
of the reviewed `c434a89` Git archive on the Windows SDK host. The package
cache was available. The launcher acquired the pinned Relate binary and
verified its SHA-256. Each replay reached 24 rows and confirmed the owned
Relate process had exited. No UI or model ran.

| Input | Events | Earlier-rule recipients | Rows from direct Relate proof |
| --- | --- | --- | --- |
| Public recording | 22 | Importer and Proposer | 1 |
| Authored fixture | 21 | `chat-1` | 0 |

The one proof row matches the packaged result for the earlier 23 of 24
rows, the missing row 17, the recovered 24 of 24 rows, the separate
Control and the exact approved sentence. Both five-file replay stores and
both `.rl` clones kept their hashes during the direct query. The recorded
clone's SHA-256 is
`892EF91A56E1197766DB5B17C266FAB4D1E69874F4D9A9696BCCE37986465A99`.
The qualified Linux x64 Relate executable also opened both Windows-created
snapshots read-only in a native Linux temporary directory. The recorded
snapshot returned the same row byte for byte. The authored snapshot returned
zero rows. The Linux copies and original Windows snapshots kept their hashes.
This is a source rehearsal. H6 still needs its documented clean-machine or
fresh-person release artifact run after H4 and H5.

```powershell
pwsh -File ./demo/replay.ps1 -Recording ./demo/recordings/first-live-claude/manifest.json -Verify -Moment Passing
pwsh -File ./demo/replay.ps1 -Verify -Moment Passing
```

## Conditional live launch

The documentation block SHA-256 is
`C97640DCA2F01925A5EE4391944BDCD9C72E4FB97078816530BADFCE4265225C`.
The exact block verified five input hashes and stopped at the missing-key
guard. For startup verification, the same inputs and arguments used
`--verify-live-startup` in a fresh disposable workspace. The bounded
process runner verified first startup and reopen. Both exited 0, settled
disposal and reported zero Claude starts and zero role results. Both
observed the same workspace identity. The initial dry attempt using
direct PowerShell invocation returned before it produced startup results.
The waited run supplies the evidence. The live guide calls for closing
the App before manually reopening the workspace.

The required live H10 evidence is a new cohort with actual human composer
approval on the frozen build after D9. The test used a placeholder only
for startup verification and made no model call.

## Submission inputs

The official rules still call for a public GitHub repository tagged
`relate`, reproducible setup, a demo, and disclosure of the Relate,
third-party and AI tools used. The organizer also asks for a persistent
graph judges can inspect. Judges supply their own API keys. The internal
10 December target precedes the official 11 December deadline at 18:00
PST. GitHub reported the working repository private and listed zero
topics. Public repository selection and submission are open.
[Official rules](https://relate.devpost.com/rules) · [Organizer checklist](https://relate.devpost.com/)

The official Relate image used as the store identifier matches its
documented source digest. The executable uses the original Constellate
mark. [Reuse record](../reuse.md)

Private receipts are under `.relate/freeze-operator-fea23c1-20261203`.
Independent reviewers checked the README claims, source replay, live launch
pins and startup observations.
