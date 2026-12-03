# Retraction proposal and approval for shared review

3 December 2026. In live Memory, a published revision offers
**Propose retraction**. The exact reason is retained with that revision.
**Review retraction** opens the recorded reason for a separate explicit
approval. The mind host then prepares a guarded `.mind` note for shared
review. Its recorded approval keeps the same identity if publication
needs to be retried.

The real Relate fixture kept the proposal and approval separate, denied
an unbound target and competing approval, and verified that a conflicted
file publication could be retried without another approval. The exact
reason and prior revision remained readable after reopening. An imported
claim could not be reused as a local proposal. Existing read and delivery
behavior stayed intact. The Host rejects agent access to these actions.

In recorded replay with the target revision available, the draft appears
at its original clock and approval appears at its own clock. Raw and
authored events cannot create these states. The current file-publication
status appears only at the live clock. The two independent reviews
accepted the source binding, receipt recovery and human action boundaries.

```powershell
dotnet build Constellate.slnx -c Release --no-restore -m:2 -p:CopilotSkipCliDownload=true --nologo
dotnet test tests/Constellate.Store.Relate.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~RetractionProposal|FullyQualifiedName~CommittedRetractionClaim|FullyQualifiedName~RestartRecoversPendingExport'
dotnet test tests/Constellate.App.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~ReplayTests|FullyQualifiedName~RuleRetention|FullyQualifiedName~OwnedSessionCommand'
dotnet test tests/Constellate.Mind.Host.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~RecordingReplay|FullyQualifiedName~HostFlowTests'
dotnet test tests/Constellate.Contracts.Tests -c Release --no-build --no-restore -m:1 --filter 'FullyQualifiedName~RuleRetractionContract|FullyQualifiedName~SessionCommandContract'
```

No provider model was needed for this verification. Verified review
acceptance, activation and future-delivery exclusion still remain open.
A successfully written note is ready for shared review.
[Retraction contract](../contract-decisions-mind-restore.md#s06-retraction-review-and-delivery)

The Windows build and all 116 focused cases passed across four suites.
Both keyless checkpoint routes also passed with 21 authored and 22
recorded events.

## Native Memory proposal and review

An isolated Windows desktop opened a disposable Git workspace backed
by the actual Relate ledger. The controlled user action saved the exact
multiline reason. In the review dialog the reason was read-only and
Cancel had initial focus. Escape returned focus to the original review
button. Reopening showed the same receipt at clock 1 and the same reason.
Both desktop owners closed. This native run recorded zero approvals,
zero note writes and zero model starts.
[Native review dialog](../images/walkthrough/retraction-review.png)

```powershell
$root = '.relate/d9-retraction-actions-20261203'
dotnet build "$root/native-probe/Probe.csproj" -c Release --no-restore -m:1 --artifacts-path "$root/native-build" -p:CopilotSkipCliDownload=true --nologo
python "$root/native-probe/run.py"
```

The first two probe attempts did not record a draft. One failed before
the proposal control took focus and the second timed out before a draft
appeared. The final probe waited for layout and the enabled submit
control. The final native App SHA-256 is
`611D7B46D11B0D0B43FF70417E6A3B2559830962AB10EC894347BAF04CB03A64`.
The retained receipts are under `.relate/d9-retraction-actions-20261203`.
