# Give a rule to an owned Claude session

3 December 2026. In live Memory, the rule Inspector offers **Give to
session** when the original owned Claude session can accept a follow-up.
The confirmation identifies the recipient and presents the exact
selected revision. Cancel leaves the scene unchanged. Choosing **Give
these words** starts a turn under the existing receipt and retry rules.

The mind host verifies the revision's workspace lineage and exact words
before admitting the command. The matching input echo records one
`sent by you` packet in the same Relate transaction. The graph and
Inspector distinguish acknowledgement, model use and turn result.
Files observed before the echo cannot acquire a provenance link through
this packet. Pinned state, rule text and publication retain their existing
authority. Old recorded packets keep their existing read behavior.

The Windows checks passed 16 Contracts cases, 34 Host cases, 19 Relate
Store cases and 57 App cases. The real Relate fixture exercised public
ingress refusal, mismatched and missing revisions, no packet on request,
exact retry, one packet after echo, file ordering, reopen and recorded
replay. The App fixture rejected authored and raw-only command events.
Both keyless checkpoint routes passed with 21 authored and 22 recorded
events. The original App run is retained. The authored bootstrap fixture
needed its harness, the Memory assertion now checks the selected edge,
and the graph spring timing case passed in the affected rerun.
Two independent reviews accepted the corrected authority, chronology,
recipient, focus and evidence presentation.

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:2 -p:CopilotSkipCliDownload=true --nologo
dotnet test tests/Constellate.Contracts.Tests -c Release --no-build --filter 'FullyQualifiedName~SessionCommandContract'
dotnet test tests/Constellate.Mind.Host.Tests -c Release --no-build --filter 'FullyQualifiedName~OwnedSessionCommands|FullyQualifiedName~RecordingReplay'
dotnet test tests/Constellate.Store.Relate.Tests -c Release --no-build --filter 'FullyQualifiedName~StoreBehaviorTests'
dotnet test tests/Constellate.App.Tests -c Release --no-restore -m:1 -p:CopilotSkipCliDownload=true --filter 'FullyQualifiedName~OwnedSessionCommand|FullyQualifiedName~MemoryGraph|FullyQualifiedName~WorkspaceStory|FullyQualifiedName~ReplayTests|FullyQualifiedName~RuleRetention'
```

On an isolated native Windows desktop, real Claude Code 2.1.334 with
Bitdeer GLM‑5.3 completed its first turn. The App preview showed the
exact imported rule and exact session. Cancel had initial focus. Escape
closed the dialog and returned focus to the rule action. The ledger
sequence and empty command and delivery lists stayed unchanged. Claude
exited 0 and the workspace owner settled. Claude's client estimate
was US$0.008363. [Native dialog capture](../images/walkthrough/give-rule-preview.png)

```powershell
$root = '.relate/d9-rule-delivery-20261203'
dotnet build "$root/native-probe/Probe.csproj" -c Release --no-restore -m:1 --artifacts-path "$root/native-build" -p:CopilotSkipCliDownload=true --nologo
python "$root/native-probe/run.py"
```

The first preview failed at workspace startup. It used a CRLF fixture.
The passing rerun used LF fixture bytes and an explicit checkout
selection, and passed a keyless startup check before the model started.
Both results are retained under `.relate/d9-rule-delivery-20261203`.
The passing trace SHA-256 is
`3F4B2BFCE91008F5A3A7C914DEBC08C7CD1FAABAA3AD3202A0CC533BC0B8A740`.
Human confirmation and the resulting live delivery, Retract, the
five-task usability repeat and the frozen live recording remain open.
