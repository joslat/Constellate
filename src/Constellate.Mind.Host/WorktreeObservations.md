# Trusted checkout observations and Claude root Stop

B11 serves the accepted WT1 contract through the existing Store port. It adds no database,
store operation, model tool, approval route, `.mind` reconciliation or publisher retargeting.
The existing public SourceRegistration capability mask still rejects Worktrees.

## Trusted composition

The existing application owner selects one workspace, store and writer lifetime. Its ordinary
Git home is trusted configuration, not a hook's working-directory claim:

```csharp
var checkout = await WorktreeObservationBinding.DiscoverAsync(ownerHome, checkoutDirectory, observedAt, ct);
var observer = new SourceRegistration(observerSecret, observerOwner, rootSession, HarnessId.ClaudeCode)
{
    WorktreeObserver = checkout,
    ClaudeRootStop = new ClaudeRootStopBinding(nativeRootId)
};
var options = new MindHostOptions(workspace, [observer, lifecycleSource, modelSource]) { WorktreeHome = ownerHome };
await using var host = await MindHost.StartAsync(existingStore, options, ct);
var actualReceipt = await host.ObserveWorktreeAsync(observer, ct);
```

The Stop opt-in requires a separate Claude root registration with no tools or ordinary event
capabilities. Lifecycle/model credentials stay separate. No child receives observer credentials.
Worktree observation itself is in process only and requires the original registration object.
SourceRegistration still cannot grant Worktrees through its public capability argument.

GitWorkspaceDiscovery validates ordinary/linked checkout, Git admin, common-directory and home
bindings. Startup pins the expected ordinary home/common directory; every observation, privileged
receipt retry and Stop freshly validates those physical bindings. Missing, redirected, repointed,
foreign or unsupported layouts fail. Host uses the injected store only. IMindStore exposes no
OS lease/database-path attestation: selecting the matching store and retaining its original
writer/owner lifetime is a trusted composition requirement, not a claim Host discovered it.

Opaque repository identity is SHA-256 of the full validated common-directory path; checkout
identity hashes its validated Git directory. Paths use uppercase on Windows for identity. Prefixes
are `repo:` and `worktree:`. Neither identity contains branch. They are machine-local identifiers,
separate from branch-sensitive shared-mind restoration identities. Absolute paths stay private.

The sealed binding retains the trusted caller's observation timestamp and the folder/branch
labels captured by DiscoverAsync. That Git observation may precede process launch or
ObserveWorktreeAsync. It does not attest the model's start-time/current branch, working
directory or use of that checkout.
Later physical revalidation retains the original labels/time rather than making those claims.
Branch drops only
Git's `refs/heads/` prefix; a positively detached HEAD becomes an explicit JSON null. Contract
validation refuses unsafe or overlong labels without truncation. Retain the original binding
for retry/Host/native-store reopen: a branch change does not replace its labels or timestamp.
Fresh discovery for another observation is not permission to rewrite an existing session snapshot.
The event SourceId is the existing host length-prefixed UTF-8 hash convention with prefix
`host:worktree-observed:` and parts `(workspace, observerOwner, rootSession)`.

The fixed event is Observed WorktreeObserved with `worktreeProtocol:"worktree-v1"`. Only the
in-process context grants Worktrees|HostIdentity and its exact WorktreeEventBinding. The actual
Store enforces root existence, harness, live-new/closed-retry, owner, repository, immutable
association and child exclusion. A returned receipt is checked for exact canonical content,
timestamp offset, source, sequence and Applied disposition before acknowledgement.

## Root Stop wire for Recorder

The separate opt-in route is `POST /hooks/claude/stop` with the observer bearer. It accepts exactly:

```json
{"nativeRootId":"the-configured-root","hook_event_name":"Stop","stop_hook_active":false}
```

Recorder may sanitize native `session_id` into nativeRootId after matching its original launch.
No Session, workspace, path, checkout ID, rule, revision, transcript or assistant words are accepted.
Unknown/duplicate fields and non-boolean recursion state fail. Wrong root/event fails without writes.

The official [Claude hooks reference](https://code.claude.com/docs/en/hooks#stop) describes Stop as
the main agent finishing a response, distinct from session closure; an interrupt does not produce
this callback. The recursion flag marks an existing Stop continuation. The native adapter remains
separate and unqualified here: this package tests controlled callbacks, not actual Claude behavior.

Host requires a canonical Applied Observed original SessionStarted, no Applied end/child binding,
and the exact Applied original checkout association. Registration alone is insufficient. Recursive
`stop_hook_active:true` yields `{}` after scope validation, without replacement queries. Otherwise
Host lists current decisions and asks FindStale for approved current heads regardless of basis. A matching
root stale holder selects its key. No current change yields `{}`. A selected change yields:

```json
{"decision":"block","reason":"Shared rules changed. Call read_decision for each key in this JSON array: [\"import.checkpoint\"]."}
```

Keys are ordinal sorted and JSON encoded as data, never concatenated as free instructions. The
limit is 16 keys and 8192 UTF-8 bytes of reason, including JSON escaping of key data. Oversize
fails explicitly (413); it never silently truncates or suggests all changes were reported. No
rule words, revision IDs or invented metadata enter the instruction. Store unavailability returns
the existing closed 503 error. Invalid/foreign/closed/unassociated scope fails, with no mutation.

Stop calls only ReadEventsAsync, ListDecisionsAsync and FindStaleAsync. It never calls
ReadDecisionAsync, records an event, issues a Packet/Delivery or approves. Lost replies may be
retried read-only and may repeat the instruction; staleness remains until a real read commits.
Host revalidates physical and canonical live scope after queries. It does not lock lifecycle/head
writers across the response: a later close or approval can race the response. Only the later
actual authenticated read_decision obtains the then-current head and records its delivery. A
notification establishes neither receipt, model use nor understanding.

## Replay and evidence

RecordingReplay reconstructs WorktreeEventBinding only for explicitly Applied, structurally
recognized Observed recorded WorktreeObserved events. It uses the exact labels and timestamp.
RawOnly and authored input never upgrade; presentation replay restores no observer/Stop credential.
Non-observed asserted Applied worktree input fails whole-input validation before the first append.

Behavioral RED first: two existing/public HTTP/replay tests compile, run and fail: missing Stop
route returns 404 instead of observer-only denial; Applied worktree replay lacks its binding.
Terminal exit1,2 failed,0 passed,0 skipped,0.9872s. Later controlled tests caught an empty response
from an inferred minimal-API overload; explicit Task<IResult> fixes the response. Separate fixture
failures (child event parent scope, absent temporary base, mismatched test token and missing replay
bootstrap) are setup failures, not product REDs. Their original terminal outcomes are retained.

Affected verification:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~WorktreeHostTests|FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~TwoPhysicalCheckoutsShareOneStoreAndStopOnlyRequestsARealLatestHeadRead|FullyQualifiedName~PublicRegistrationCannotGrantComposerReplayOrHostPrivileges' --logger 'console;verbosity=normal' --logger 'trx;LogFileName=b11-final-focus.trx' --results-directory .relate/worktrees/b11-final-focus-v1
```

Original58725 terminal0:52passed,0failed,0skipped,27.9739s. Source manifests before/after match.
Coverage includes real ordinary/linked Git, physical IDs, detached null, immutable branch/time
retry, missing/repointed metadata, explicit root scope, receipt loss/corruption, recursion, closure
during query, no packets/writes, failure/retry, escaped-byte/key bounds and raw/authored isolation.
One deliberately controlled integration uses one actual Relate store/owner for both roots,
real HTTP/MCP, exact test-authored composer words, actual stale transition only after read,
closed-new/closed-retry/child Store guards, native-store reopen and Applied recorded replay.

Full Host verification command:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore --logger 'console;verbosity=minimal' --logger 'trx;LogFileName=b11-full.trx' --results-directory .relate/worktrees/b11-full-v1
```

Original96775 terminates0:313passed,0failed,0skipped,313 unique test identities, reported1m11s.
All eight code/test paths match before/after. This is pre-policy-change full-suite evidence:
a subsequent approved tool-observed head regression fails (original98207:1passed,1failed,0skipped,
exit1,6.2307s), because an extra user-stated basis filter incorrectly suppresses the notification.
The minimal correction uses State=approved and IsHead only; basis remains provenance, not an
extra permission to receive a changed key. Final affected verification follows that correction;
the full313 result is not relabelled as a final-policy full-suite run.

Final-policy affected command is the same affected filter above with results directory
`.relate/worktrees/b11-final-focus-v2`. Original43906 terminates0:53passed,0failed,0skipped,
53 unique test identities,33.5255s, including both approved provenance bases and the complete
controlled real-Relate flow. All eight final code/test paths match before/after/current hashes.
The component note is the only path updated afterward. Full-suite and focused TRX/source
manifests are retained under the corresponding private results directories; Root requested
reuse of the pre-policy full run plus this final affected delta rather than another full run.

The final source review found that canonical content comparison deliberately excludes SourceId.
The receipt helper also needs the returned Event.SourceId to equal the expected event identity,
independently of Receipt.SourceId. Two regressions preserve the original valid receipt and change
only Event.SourceId, once on the observation return and once on Stop's canonical checkout read.
Original17459 terminates1:0passed,2failed,0skipped,4.5337s (silent acknowledgement and HTTP200
instead of rejection). The explicit event-source guard closes both uses of the same helper.
The prior53 and full313 results above are pre-event-source-repair evidence.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~WorktreeHostTests|FullyQualifiedName~RecordingReplayTests|FullyQualifiedName~PublicRegistrationCannotGrantComposerReplayOrHostPrivileges' --logger 'console;verbosity=normal' --logger 'trx;LogFileName=b11-event-source-fixed.trx' --results-directory .relate/worktrees/b11-event-source-fixed
```

Original83061 terminates0:54passed,0failed,0skipped,36.3132s. All eight code/test source hashes
match before/after/current; only this note is updated afterward. These final affected cases use
controlled managed HTTP/replay and owned Git fixtures, including both wrong-event-source paths.
The unchanged positive real-Store path reuses the earlier controlled real-Relate flow; no new
native Relate or full-suite run was needed for this narrow identity guard.

No models, actual Claude/native harness callbacks,
native GUI, reference execution or new platform acceptance is claimed by this package. The
actual two-checkout Claude Stop-to-read qualification remains C11 work after B11 acceptance.
