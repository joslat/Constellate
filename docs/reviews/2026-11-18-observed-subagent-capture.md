# Observed sub-agent capture: technical increment

18 November 2026. C10 technical work only. D12 presentation, actual native qualification and
joint phase acceptance remain open. This record follows the accepted [SG1/SG2 contract](2026-11-18-observed-subagent-contracts.md).

## Integrated scope

Main129aa99 plus Store2700918, Hostdfdade8, Recorder5a6f66d and its privacy correctionfe1f318.
Root adds the approved Run uniqueness constraint, a test-only Hooks reference/partial test split,
the controlled cross-component test and progress-policy fingerprint coverage. This source is
integrated in the working tree for verification, not yet accepted or published as a completed feature.

The controlled test uses authenticated ordinary initial proposal/read calls for the root rule,
Recorder's private immutable metadata outbox and HTTP client, real Host/Relate projection,
repeated starts for one distinct child, an empty-type stop, explicit controlled root closure,
Host/Relate reopen with original invocation retry and application-only recorded replay.
It verifies no child packet inheritance or manufactured child process end, no count-based group
end, unchanged receipts on retry, old unmarked Run retention and no sensitive hook words/paths
in canonical events. It uses controlled hook JSON; no native child or physical root exit is claimed.

## Reviews and findings

Independent correctness reviewer: contract_event_review. Independent design reviewer:
lifecycle_design_review. Both final combined source/test-evidence reviews are **closed with no
remaining required findings**. No reviewer authored or executed the increment.

- T1, required fixture correction: Root initially seeded a live Store through replay-only
  Bootstrap authority. Both reviewers identified the guard mismatch before the first test run.
  Root replaced that setup with ordinary authenticated propose_revision/read_decision calls.
  Production guards remain unchanged; the corrected controlled workflow passes.
- T2, required Medium: Read/Edit denials around the observer bearer file did not remove shell
  tools from a same-user model. Recorderfe1f318 adds the dedicated positive `--tools Agent`
  filter, retaining empty strict MCP, and strengthens the exact-argument regression. The affected
  controlled class passes38/38. Native qualification must use a fixed custom child with no tools
  and bounded turns; arbitrary child confinement remains unverified. No checkpoint-launcher
  source changed. The final design review closes this bounded source finding; native limits remain.
- T3, required lifecycle edge: closing before the first observed child returned no durable fact,
  allowing a late start to open a group after owner closure. The bounded fix records stable
  observer attachment plus RunEnded even with zero members, preserving the closed boundary on
  restart. This invents no child. Host9b895a1 and the controlled real-Relate reopen regression
  now pass. Existing applied invocation retries remain idempotent; changed close time
  conflicts. The two-event write remains explicitly non-atomic/uncertain on partial failure.

## Verification so far

Contracts288/0/0 and its two final reviews are accepted separately. Owned component evidence:

- Store original12674 terminal0: Release build0warnings/errors; full231/0/0 including all218
  existing and13new real-Relate cases,7.7993minutes. Includes ownership, atomic rejection,
  uniqueness, recurring activity, canonical replay and native Store reopen. Source hashes/copies
  stayed stable. Case: `.worktrees/store/.relate/observed-runs-full-v1-588cbf725507494bbfc156fc73da2a4e/`.
- Host managed/fake-store115/0/0, exit0,2.3972s. Initial red5failed/1passed retained; fixed
  route/replay focus46/0/0. Exact commands are in `src/Constellate.Mind.Host/ObservedSubagents.md`.
- Recorder controlled38/0/0 and Release build0warnings/errors, including the privacy filter
  correction. Initial test-helper compile and ACL-fixture setup failures are retained in
  `.worktrees/recorder/.relate/observed-subagents-recorder-controlled/`.

Root build47187 terminal0 (18.76s) compiled the new shared test before its setup correction.
Root build81382 terminal0 (16.20s) compiled the corrected test with integrated Store/Host/Recorder,
both0warnings/errors. Then this command returned exit0:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore -m:1 --filter FullyQualifiedName~ControlledSubagentHooksPersistRetryAndReplayWithoutInheritingRootRules --blame-hang-timeout 2m --blame-hang-dump-type none --logger "trx;LogFileName=integrated-v1.trx" --results-directory .relate/subagents/integrated-v1 --logger "console;verbosity=normal"
```

Output:1passed,0failed;4.2875s total.345selected source/config paths were unchanged pre/post.
Private command/log/TRX/source manifest/result are retained in `.relate/subagents/integrated-v1/`.
That run predates the isolated launch-filter correction, a surface this constructor-based test
does not invoke. The final integrated broader check includes that correction.

Root original88202 is terminal0 at `.relate/subagents/technical-v1/`: whole-solution Release
build0warnings/errors in20.32s, full Host285/0/0 in1.2803minutes, then full Hooks206/0/0 in28.2292s.
Both TRX counters/result counts/distinct test IDs agree;345selected source paths stayed stable.
This includes the controlled checkpoint loop/authored replay. It predates T3 and is retained
with that exact scope. Store231 is reused rather than rerunning unchanged persistence code.
The affected Host slice and two shared real integration cases will verify T3; no full new-source
solution test count is claimed.

T3 was reproduced against real Relate before repair: Root14611 terminal1, clean build,
new case expected409Conflict for a late hook after no-child closure but observed200OK.
The assertion precedes receipt-shape checks; this proves actual bad admission. Source copies,
logs and TRX remain in `.relate/subagents/close-before-child-red-v1/`. The author's independent
managed red31passed/3failed became34/0/0 after the same narrow correction.

Final affected integrated command, Root5233 terminal0:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore -m:1 --filter "FullyQualifiedName~ClaudeSubagentObservationTests|FullyQualifiedName~ControlledSubagentHooksPersistRetryAndReplayWithoutInheritingRootRules|FullyQualifiedName~ControlledRootCloseBeforeFirstChildSealsObservationAcrossNativeStoreReopen" --blame-hang-timeout 2m --blame-hang-dump-type none --logger "trx;LogFileName=technical-v2.trx" --results-directory .relate/subagents/technical-v2 --logger "console;verbosity=normal"
```

Preceding Release Host.Tests build0warnings/errors,15.83s. Output:36passed/0failed/0skipped,
5.3700s total:34managed observer cases and two controlled real-Relate journeys. All345selected
source paths were unchanged pre/post. Both independent reviewers read the final TRX/result;
correctness additionally compared all345 manifest hashes with current source. T1/T2/T3 are
resolved and this **technical capture increment is accepted** on current Windows. TRX SHA256:
3343DC82B98CFB97DD7A530EF2A925C1E988288F548810BD08E071821C6106CD.
No new full solution test count is claimed. C10 technical capture is done; its native
qualification is explicit C16. C16 and D12 can proceed independently against this accepted
grammar inside the same phase. The phase remains open until both and their combined acceptance pass.

Not run: actual Claude hooks/model qualification, D12 App rendering/tray, native UI, current
macOS/Linux or hosted Actions. The historical authored21-event and actual132-event story stay
unchanged. No reference source was copied/adapted or executed. The full A–H goal remains open.
