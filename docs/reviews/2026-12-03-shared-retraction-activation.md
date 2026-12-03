# Verify a merged retraction and stop future delivery

3 December 2026. In live Memory, **Verify merged pull request** checks the
original approved note after publication. The operator confirms the GitHub
repository ID, base branch and pull request. The verified receipt binds the
repository and review IDs, the reviewed head, the merged commit, its
`.mind` tree and the note digest. The Inspector reports **Retracted for
future delivery** after the receipt is committed. It shows the review from
that clock onward.

The adapter reads GitHub through its fixed API endpoint. It checks a
pre-merge approval on the exact head from an account distinct from the PR
author. Repository permission is observed at verification time. Later
adverse decisions disqualify that approval. The local proof requires the
merged note in the current base commit. The operator can supply the
read-only `CONSTELLATE_GITHUB_READ_TOKEN` when the repository or collaborator
permission data requires authentication.
[Pull request API](https://docs.github.com/en/rest/pulls/pulls) ·
[Review API](https://docs.github.com/en/rest/pulls/reviews) ·
[Collaborator permissions](https://docs.github.com/en/rest/collaborators/collaborators#get-repository-permissions-for-a-user)

New decision listings, keyed delivery, recall, hand-over and Give no
longer issue the retracted revision. A new approved successor is available.
Earlier receipts and the echo of a Give admitted before activation stay
visible. The older raw activation envelope and the source note remain
readable. Only an applied receipt with the complete proof and prior
approval can restore an activation in isolated replay.

## Verification scope

The Store fixture uses real Git commits and a real Relate ledger. Its
controlled GitHub responses exercise a stale approval, a reviewer without
write access, a changed repository ID and a later adverse review. The
fixture confirms the existing source guard rejects a checkout with a local
graft. With the graft removed, it verifies actual commit ancestry, records
activation once, blocks new delivery and records the echo of a Give requested
before activation. Reopen keeps the original rule and receipt. The first two
tests of the Give extension stopped in fixture setup. The final fixture uses
Claude for both the start and echo and registers Claude alongside Copilot.
A later attempt expected a graft to pass the existing source guard and was
corrected to assert its refusal. The original failures stay in local evidence.

The independent correctness and design reviews checked destination binding,
exact note proof, raw history compatibility, confirmation copy and delivery
admission. The resulting code requires explicit confirmation of the
provider ID, accounts for later adverse review, reads ancestry without local
grafts, preserves legacy raw receipts and leaves the original approval
unchanged when review confirmation supplies the destination.

A live GitHub pull request, human activation in native Windows, and the
five-task D9 walkthrough remain open. This work used zero model calls.

The Windows Release build passed with zero warnings and zero errors. The
focused groups passed 34 Store cases, including the final successful case
above, 18 Contracts cases, 53 Host cases and 16 App cases. Both keyless
routes reported 24 passing rows across 21 authored and 22 recorded events.

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:2 -p:CopilotSkipCliDownload=true --nologo
dotnet test tests/Constellate.Store.Relate.Tests -c Release --no-restore -m:1 --filter 'FullyQualifiedName~ReviewedRetraction'
dotnet test tests/Constellate.Contracts.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~RuleRetractionContractTests|FullyQualifiedName~SessionCommandContractTests'
dotnet test tests/Constellate.Mind.Host.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~HelperAdapter|FullyQualifiedName~OwnedSessionCommandsRetainOneTargetResultAndIndependentLateControl'
& tests/Constellate.App.Tests/bin/Release/net10.0/Constellate.App.Tests.exe -class Constellate.App.Tests.ReplayTests -class Constellate.App.Tests.OwnedSessionCommandTests -class Constellate.App.Tests.OverseerGuidanceTests
```

The other 33 Store checks came from the same production code's
`RetractionProposal`, `CommittedRetractionClaim`, `RuleRetentionTests` and
`HandoffStoreTests` run. The final isolated case used the corrected fixture.

The companion viewer loaded the ten current Release product assemblies and
verified the original native j11 recording read-only. It found all 140 events,
the pending request at event 95, four sessions, two rule heads and two checks.
Composer authority was disabled and the original recording and viewer hashes
matched before and after verification. The current App SHA-256 was
`258EC2E4205D1D0ED57E9E6B851E10E63B2FA754969038E6B0F7E6B8D9DECD4D`.
The private receipt is `j11-latest-verify.json` under
`.relate/d9-retraction-activation-20261203`.
