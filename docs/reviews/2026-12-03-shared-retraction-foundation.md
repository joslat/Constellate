# Shared rule retraction foundation

3 December 2026. The contract distinguishes a human proposal, its
approval for publication, and activation after the applicable reviewed
change. The portable `.mind` note carries the proposal ID, exact reason,
approval timestamp and one target revision. A committed note imports as
a source claim. This build preserves the claim and leaves issuance intact.

The bound Relate and Git fixture imported a committed note and kept the
original rule deliverable. A separate normal rule approval regenerated
the shared Markdown through the guarded publisher. Readback preserved
the retraction ID, exact reason, timestamp and target, and the former
revision retained its original words. An unrelated dirty retraction note
conflicted during reconciliation. Recorded replay rejects an asserted
applied retraction at preflight and retains authored or raw-only input
without applying it.

The two independent reviews checked the absence of activation authority,
the typed reader and publisher behavior, and compatibility of older
publication intents without a retractions field. An earlier App could read
ordinary Markdown rules but would reject the new note type. No live
retraction change was published to a user repository.

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:2 -p:CopilotSkipCliDownload=true --nologo
dotnet test tests/Constellate.Contracts.Tests -c Release --no-build --no-restore -m:1
dotnet test tests/Constellate.Store.Relate.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~CommittedRetractionClaim|FullyQualifiedName~SharedMindSourceTests|FullyQualifiedName~RestartRecoversPendingExport'
dotnet test tests/Constellate.Mind.Host.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~RecordingReplay'
dotnet test tests/Constellate.App.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~ReplayTests|FullyQualifiedName~RuleRetention|FullyQualifiedName~OwnedSessionCommand'
```

The final Windows build exited 0. The complete Contracts suite passed
452 cases. The affected Host, App and Relate Store runs passed 34, 40
and 12 cases respectively, with no skips. Both keyless checkpoint
routes exited 0 with 21 authored and 22 recorded events. The first
Contracts run exposed the prior exact mask assertion after the new host
capability was allocated. Original and final evidence is in
`.relate/d9-retraction-foundation-20261203`.

The next dependency is the live human proposal and approval writer,
followed by the activation adapter and admission checks. Local commit
identity establishes the bytes and cannot establish actual pull
request acceptance. No external model was used.
[Retraction contract](../contract-decisions-mind-restore.md#s06-retraction-review-and-delivery)
