# Owned file versions: reviewed Windows component

26 November 2026. Accepted by Root and independent correctness/design reviewers.
Scope: explicit opt-in controlled production-helper/Run/Host/Relate behavior and internal
schema-only raw-output suppression. Installed-Claude/model acceptance is still pending.

## Confirmed causes and bounded changes

- The pre-publication proof could wait for a real lock after validating the failure marker.
  A marker appearing during that wait still allowed one Host callback. The producer now
  revalidates the sealed plan and marker after lock admission and after awaited row reads.
  Original37619 RED and76423 GREEN preserve the same real-lock case; corrected callbacks:0.
- Semantics-read snapshot bytes were not themselves checked against the immutable boundary
  digest. A physical A-to-B-to-A change validated B's arguments while retaining A's digest.
  SnapshotAsync now checks each actual returned pre/post byte array before semantic use.
  Original14826 RED and4602 GREEN preserve the exact physical read/restoration regression;
  corrected callbacks:0, capture unavailable, working bytes untouched.
- New capture-specific correlation coverage was missing. The24-case matrix now verifies foreign
  run/session/call/path/child scope, candidate-only and missing/failed results, duplicates,
  overlap/interleaving, unsupported or raw-mismatching semantics, newer user bytes and no false
  SUPERSEDES. Twenty refusal cases publish nothing; four positive cases retain exact receipts.
- Eight deliberate invalid-native cases exposed a test-fixture broken control pipe after the
  child had already ended. The fixture skips that write only after awaiting the exact original
  and positively confirming child closure and both drains. No I/O catch, runtime assertion,
  timeout, disposal join or uncertainty contract was relaxed. Original80583 remains49/8;
  corrected4178 passes24/24.
- The internal no-raw option requires a custom consumer, defaults to existing raw persistence,
  and replaces only the two raw sinks with Stream.Null. Seven checks verify both-stream fake
  marker absence across launcher-owned files, default retention, caps and original joins.
  Consumer and native-client independent persistence are outside this guarantee.
- Seven real-file guard cases cover1MiB,16paths,64calls,128boundaries,192MiB aggregate,
  exact retries at capacity, one-over refusal, invalid UTF8 and preservation. Authored guard
  fixtures remain labelled. Aggregate whitespace padding is deleted immediately; original tiny
  snapshots and compact witnesses remain. No large replayable padding is retained.

## Final command and evidence

Run once from the native non-elevated NoProfile Windows shell, with short D TEMP/TMP and
CLI-home paths, the shared existing NuGet cache, pinned Relate, normal D22 profile and no
parallel/settings overrides. Disposable Git init, actual symlink create/read/delete and durable
write prerequisites passed. The exact corrected build was reused without another build/restore.

    dotnet test D:\cq\c16\c\tests\Constellate.Recorder.Hooks.Tests\Constellate.Recorder.Hooks.Tests.csproj -c Release --no-build --no-restore -m:1 /nodeReuse:false --logger "console;verbosity=normal" --logger "trx;LogFileName=results.trx" --results-directory D:\cq\c16\e\hooks-implementation\root-component-02\test --blame-hang-timeout 5m --blame-hang-dump-type none

Output: Test Run Successful;483passed,0failed,0skipped. Exact426historical+57new cases,
483unique correctly linked names/testIds/executionIds/definitions/entries; no dropped cases.
OriginalRoot2393 is terminal0. Original44536/birth15:31:25.9527736Z exits0; both drains finish.
All82source inputs and physical copies,133output pins and21own-module copies match.

- TRX: D:\cq\c16\e\hooks-implementation\root-component-02\test\results.trx
- SHA256:035D19BE290F7820AC10F7B5738B9A1B253C97DD2169A09322E17948229D676A
- Receipt: D:\cq\c16\e\hooks-implementation\root-component-02\root-component-verification.json
- Complete failure histories: [resume report](2026-11-26-c9-resume-after-cleanup.md)

Both final reviewers independently accept source and completed component evidence, with no
remaining required findings in this scope. Lock-wait P2, snapshot-binding C1 and coverage C2
are closed. Defaults, Host-only authority, immutable retries, newer-edit protections, and
conservative cancellation/disposal semantics remain. Earlier cancellation03 inner cause stays
unconfirmed. Every original failed run is preserved. Original C checkout remains unchanged.

## Remaining gates

Next: bounded sanitizing schema collector and synthetic metadata/privacy proof, concrete
source/config/helper review, then one separately released actual Bitdeer/GLM installed-Claude
schema run. Normal production native capture and actual Host/Relate receipts follow.
No installed-native/provider/model, GUI, human, new integrated clean qualification, whole C9,
other-platform or release acceptance is claimed. The historical3,069-test qualification and
76/91milestone count are unchanged. Current outputs are retained for the next prerequisite;
replayable outputs will be cleaned after their use and compact evidence preservation close.

## Bounded diagnostic follow-up accepted

Source811dcf0 adds immutable first-refusal details and10 meaningful diagnostic regressions without changing validation guards/defaults/public exceptions. Final55focused and538full (513prior+15SDK+10diagnostic) pass; both independent source/component reviews accept, no requiredfindings. Exact92source/133module/21copy and originalexit/drain proofs are retained. See [complete diagnostic evidence and actual failed native-run limitation](2026-11-26-c9-schema-diagnostic.md). Actualm1cause remainsunconfirmed; no installed-native/schema success, productionnative, cleanqualification, GUI or wholeC9 acceptance follows.


## Native compatibility follow-up accepted

Source0e4feca (integration68d2f447) closes the observed builtin-SDK mirror metadata gap and missing schema-only lifecycle-emission flag.74focused/557full pass; both independent source/component reviews accept no requiredfindings, exact93source/133output/21copy and originaljoinsverified. Metadata remainsnonauthority/current-result/pathbound and normal launch/EXEC/protocol/Host/producer behaviorunchanged. [Full evidence and native limitations](2026-11-26-c9-schema-diagnostic.md). M1/m2remainfailed; freshcurrentnative, producer, cleanqualification, GUI/platform/human/releasegates remainopen.
