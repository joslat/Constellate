# Hooks component: consolidated concurrency and fixture diagnosis

26 November 2026. The C9 latency candidate remains isolated; no increment or release
acceptance follows from this diagnostic work. Published `a7506ba` remains byte-equivalent
to qualified Windows source `33915cd` for build/public inputs, with 3,029 passing tests.

## Actual evidence

Full-v3 original `29146` completed 1: **409 executed, 400 passed, nine failed, zero unexecuted**.
All nine reviewed fixture-correction cases passed. New latency cases passed 21/23. Root
independently verifies all identities, unchanged full case set, 58 source/47 module pins and
preserved copies. TRX SHA256:
`6C167F4DEA44DDF338BDEA9AFAAFCD3F5CCF172F5AD3FF734554A4884AB7A2E5`.
Root receipt: `root-full-v3-reconciliation.json`. All original full1/full2/full3 failures,
source copies, modules, runner versions and terminal records are retained.

The full-v3 TRX has **16 overlapping test intervals**, independently recomputed. This is
observed test overlap, not a managed ThreadPool thread count. Hooks uses xUnit 2.9.3 and
VSTest adapter 3.1.4 without a collection/assembly parallel override or runner JSON. App and
Store explicitly use maxParallelThreads=4; App also selects the conservative algorithm.
`-m:1` limits build/test-project scheduling and did not serialize these test collections.
The [official xUnit RunSettings reference](https://xunit.net/docs/config-runsettings) documents
MaxParallelThreads and conservative scheduling for these framework/runner versions.

| Failed case/group | Confirmed boundary and limit |
|---|---|
| Prefix pending | `intent-publication:timeout` before the intended sink-admission prerequisite. |
| Pending latency callback | Captured sink observation is null at assertion. The unsynchronized closure and missing admission gate prevent concluding whether it never entered, was queued, or had a visibility race. |
| Lifetime synchronous retry | Second sink entered and blocked; the outer 5-second observation expired before the expected internal failure surfaced. |
| Initial-absence overlap-read-first, Importer and Control | Positive initialization failed; underlying recorder category was not retained. |
| Standard Codex alternate packet | Owned bridge shutdown exited 1. Native CLI result assertions were not reached; no native-exit cause is established. |
| AgentMemory ASCII | Profile helper returned a failure notice after direct Host profile succeeded; before recall. |
| Latency timestamp-unavailable integration | Production result was Unconfirmed; detailed cause/private fixture pointer was not emitted. |
| Actual helper/store recovery | Initial recovery failed after positive helper exit, original canonical receipt and reopened-prefix checks. Wrapped error does not distinguish timeout/internal failure. |

No single shared cause, historical starvation, storage cause or leaked process is proven.
The author inspected native async/blocking ownership: deliberate synchronous sink gates can
occupy ThreadPool workers, sinks use Task.Run, and publication includes durable flushing.
These can amplify contention but are not historical causal proof. No shared mutable sink or
in-process poison-environment setter was found; fixtures use separate GUID directories.

Root read current Windows counters after the run: 16 logical processors, approximately
3.4 GB available out of 32 GB and 84% commit, alongside other active applications/VMs and
idle build workers. These are point-in-time observations, not conditions proved during the
failure. No process, app, WSL or Docker state was changed. Private resource JSON v1/v2/v3 is
retained; v3 explicitly supersedes v2's unreliable CPU-list ordering, not its role classification.
No diagnostic counters/tracing CLI was found on PATH; none was installed.

## Confirmed fixture hazards and selected bounded repair

Two source-level ownership hazards are real even though no actual leaked original is proven:

1. The new late/pending callback fixture uses an unsynchronized captured reference and has no
   finally settlement of its held response on assertion/setup failure.
2. The contended-clock fixture waits for initial setup before entering its release/join finally.
   It passed after the earlier failures, so it did not cause those failures here.

Root authorizes only ClaudeFrameReceiptLatencyTests.cs changes: explicit TaskCompletionSource
sink admission, guaranteed settlement/join of every admitted original before disposal, and
release/join coverage around the entire clock setup. Preserve every existing timeout and
measurement/failure/no-repost/snapshot assertion. Add conditional ITestOutputHelper snapshots
only under private CONSTELLATE_C9_DIAGNOSTIC_PAIR=1: fixed stage, actual PID/UTC, ThreadPool
thread/pending/completed/available counters and working set. This is sparse per-test observation,
not complete sampling. Include no words, tool arguments, credentials or transcripts. No background
sampler, extra dependency, production edit or generalized diagnostics framework is selected.
One affected invocation covers these two method groups plus the held-second-receipt case;
freeze exact source/modules and obtain both independent source/focused reviews before proceeding.
No historical failure is claimed fixed by this source hardening.

## Proposed single diagnostic A/B pair: not yet run

After fixture-source acceptance, use identical newly frozen compiled modules and all 409 cases
for a predeclared pair, **16 then 4** maximum parallel test threads. Both use conservative
scheduling, the same diagnostic logging, same environment/budgets, --no-build --no-restore,
unchanged assertions and existing hang safeguards. Only the declared RunSettings parallel limit
and owned evidence names differ. Preserve settings/argument/source/module hashes and both outcomes.
No permanent project configuration change or acceptance is inferred in advance.

Record actual overlapping intervals, per-test safe ThreadPool observations, and external
CPU/memory before/after each arm. Missing samples remain not reported. Native occurrence,
actual model/harness latency, pipe backlog, exact commit time and UI timing are outside this
experiment. Existing controlled-clock integrations stay labelled deterministic, not performance.

The pair tests concurrency sensitivity under current machine conditions. A quieter pass alone
cannot establish a historical cause. Fixed order, cache warmth and changing outside workloads
are limitations. Every explicit within-test concurrency/ownership/recovery assertion still runs.
If an arm hangs/aborts or owned cleanup is uncertain, retain its original owner/evidence and
resolve that condition before admitting the other arm. Do not adopt or kill unknown processes.
There is no retry-until-green, blanket budget increase, reduced case set, model/provider request,
native UI action, reference execution or new full release qualification. Final source/component
acceptance and any permanent test-policy decision require actual evidence and both reviews.

## One-file repair: focused pass and review acceptance

Original `54182` completed 0: **4 executed, 4 passed, zero failed/unexecuted**, 2.7813 seconds;
build reports zero warnings/errors. Root and both independent reviewers verify every identity,
58 source/47 module before/after pins and copies, eight frozen source bindings and the exact
one-test-file delta. Other 57 source inputs, every production file and all 16 TimeSpan call
expressions remain unchanged. Eight safe entry/exit records were retained; no failed-admission
sample occurred. This is sparse observation, not a complete ThreadPool trace.
TRX SHA256: `7DE9456116DB9CF7549B6F4D3F04F4E4C2927E4DA39D5882B364845DC60E53D7`.
Frozen-v4 handoff SHA256:
`D06E36933D0D0DFC741B408E08A12D2D926F694911430A220A6F3A0E26DBAEA1`.
Root receipt: `root-fixture-ownership-v1-reconciliation.json`.

Both independent correctness/design source/focused reviews accept the TCS admission,
guaranteed held-response/original-task settlement and clock-setup release/join repair with
no required findings. They also accept the bounded diagnostic A/B plan, retaining all its
limits and cleanup gate. This fixes confirmed fixture ownership hazards; no historical leak,
starvation, storage cause or full-component acceptance is inferred.

Root authorizes the **single predeclared pair**, but only arm A at16 may start now. Reuse
identical compiled54182 source/modules with no build/restore; pin both official RunSettings
inputs before A. Both arms have the same conservative algorithm, diagnostic flag/logging,
all409cases, budgets and safeguards. A separate private runner retains the exact original
dotnet process and stdout/stderr drain tasks and records PID/birth provenance.

After A, record actual terminal outcome, log drain, testhost closure and positively owned
fixture cleanup. **Arm B at4 is held for Root's cleanup/evidence check**; abort/hang/unresolved
ownership is not permission to start it or kill unknown processes. No permanent project
settings change or acceptance is authorized. Root captured resource counters at00:26:24UTC,
with7.7GBavailable/74%commit, before A start was reported; compare exact invocation times
before classifying that observation. Earlier postrun3.4GB/84% and later values show changing
outside conditions, not a failure cause. No apps/VMs/processes were changed by these reads.

## Diagnostic arm A16: failed; cleanup gate inspected

Original `28131` reached terminal1. Original dotnet PID15548, birth00:27:37.1531414UTC,
positively exited at00:29:31.1752826UTC; both retained output drains completed. Normal finished
TRX: **409 executed,405passed,4failed,0unexecuted**,1.8672minutes. Root independently verifies
all identity links, identical409case set,58source47module/reference/copy hashes, pinned inputs
and actual16overlapping intervals. TRX SHA256:
`4BC78DA9A349B18774228886F416ECEA6599935429FE9C66F59CA8A6AC345E71`.
Root receipt: `root-pair-arm-a-reconciliation.json`.

Failures: positive Control overlap-read-first protocol setup; controlled composition coding
expected exit0/actual1; lost-ack fixture expected sink-response timeout but actually
intent-publication timeout; timestamp-unavailable integration expected Closed/actualUnconfirmed.
These are retained actual outcomes, not proof of a common cause. Forty sparse safe snapshots
identify testhost50868; sample maxima are pending work13/thread count36. Neither is a complete
peak trace or starvation proof; no failed-admission sample occurred.

Root directly checked closure at00:32:19UTC: original dotnet identity and recorded testhost
are absent, and a read-only process query finds no dotnet/testhost/Relate ownedL/ltpath or
original/testhost-parent hints still live. Positive recovery/helper and passing controlled
facts also retain their recorded closure. The failed timestamp-unavailable individual fixture
still lacks a positive path/closure artifact; do not invent one from timestamps or infer its
cause. The reviewed source joins its original handles in finally, normal testhost completion
and current process absence provide the available cleanup observations. No known positively
identified owned cleanup remains unresolved; no process was adopted or changed.

Root admits the predeclared **B4 arm only**, after this gate. Same pinned runner/settings/argv,
identical source/modules and all409cases/budgets/logging; no build/restore/source/config change.
The true pre-A snapshot was00:26:24UTC, before actualAstart; pre-B00:33:19UTC shows4.6GBavailable,
77%commit and outside resource activity. Conditions differ from A's7.7GB/74%, so workload/cache/
order limitations remain material. B must reach its own original terminal and cleanup evidence
before comparison. No permanentcap, cause, performance or increment acceptance follows yet.

The admitted B4 arm is now live under original `70886`. Positive original runner PID24248
birth00:33:45.7362896UTC and dotnet PID49492 birth00:33:47.4543856UTC were recorded before
waiting; original process and drain tasks remain retained. Its58source/47module pre-manifest
hashes equal A exactly, and all settings/argument pins remain unchanged. No build/restore or
source/configuration change occurred. Pre-B00:33:19UTC is positively before actualBstart.
No B result, comparison conclusion or acceptance is claimed yet; follow this same owner terminal.

## Complete pair: A16 405/409; B4 409/409

B4 original `70886` completed **0**: **409 passed,zero failed/unexecuted**,1.2510minutes.
Original dotnet49492 positively exited at00:35:03.7474313UTC; both retained drains completed.
Root independently verifies every409identity link and the exact same test IDs/names as A,
all58source47module pre/post/reference/copy hashes, pinned settings/argv, and actual4overlap.
B TRX SHA256: `C355C20A23FC79624E68B3A41629A8DBFFF69D18C0E7BC7CB1ABB66BBBB9C5C4`.
Root receipt: `root-pair-arm-b-reconciliation.json`. Forty sparse class snapshots report
sample maxima pending0/threads18, versus A13/36; these are not complete peaks or starvation proof.
All three controlled production-facts cases in B retain positive child/drain/bridge closure.

Root directly finds original dotnet49492 and testhost32648 absent, with no current ownedpath/
parenthintprocesses; no process was adopted or changed. Post-Bresource snapshot00:36:27UTC
has5.3GBavailable/78%commit; outsideconditions changed across the fixed-order pair.
The preserved author comparison SHA256 is
`5777878771F5D57ACA60910F39AEA1544859617DD7C842C57B5E03D570DD34E4`.
Both outcomes are retained. This supports concurrency sensitivity under observed conditions;
it does not prove a common historical cause, storage latency or actual model/harness performance.
No further arm, source edit or permanent setting has been applied.

## Proposed bounded test-harness policy: under independent review

Root proposes maxParallelThreads4/parallelizeTestCollectionstrue/conservative in a Hooks
xunit.runner.json copied by its test csproj, following the existing native App/Store resource
policy. Purpose: bounded reproducible independent-fixture resource use across CPU counts.
This proposal uses the paired evidence plus existing test-project policy; a quiet pass alone
is not a cause proof. All409cases and explicit within-test concurrent/ownership/recovery/timing
assertions remain; production behavior/default deadlines, real harness capacity and performance
gates are unchanged. A16failures remain documented stress counterexamples, not declared fixed.

Both independent reviewers now assess the complete pair, claim limits and this two-file policy
proposal before any implementation. If accepted, review the exact configuration diff and run
one ordinary full Hooks command WITHOUT --settings using the declared copied profile, verifying
actual configuration/overlap/all409cases before integration. There is no new A/B pair or broad
budget adjustment. Final source/component/increment acceptance still awaits that decision,
concrete verification, independent artifact dispositions and appropriate integration/replay.

## Policy scope accepted; normal-profile implementation selected

Both independent reviewers verified the complete pair, input/case/module equality, sampled
counter limits and cleanup receipts. They accept the two-file Hooks resource-policy scope
with no required issues, based on reproducible independent-fixture resources and existing
App/Store practice. This is a policy choice, not a proven starvation/storage/historical fix.

Root authorizes only Hooks xunit.runner.json (maxParallelThreads4, parallel collections true,
conservative) and its test csproj copy item. Build once to materialize it, bind source/output
configuration bytes, freeze the actual diff/module pins, then run one ordinary full command
without --settings or xUnit command overrides. The private diagnostic flag is absent in that
normal invocation; user/global environment is unchanged. No production C# or package change,
case removal, timed-fixture change, additional A/B pair or real performance/harness claim.
Final source/configuration and component acceptance awaits actual copied-profile proof,
all409 identities/actual overlap, original process/log cleanup and both final dispositions.

## Normal-profile result and final review disposition

The implemented two-file policy passes the ordinary full command once: original30140 exit0,
409 passed/0 failed/0 unexecuted, actual overlap4, without settings overrides or diagnostic flag.
Both final independent source/component reviews accept with no required findings. Root verifies
all59source/48module pins, exact copied profile and all409 identities; original process/log/testhost
closure and three controlled helpers are recorded. [Exact command, hashes and scope](2026-11-26-c9-receipt-latency.md).
This closes the bounded policy/component gate, with clean integrated qualification still pending.
Earlier full/A16 failures remain preserved stress counterexamples; their underlying causes remain
unconfirmed. Concurrency sensitivity supports predictable fixture resource use, not a starvation,
storage, actual performance, production capacity or broader product acceptance claim.
