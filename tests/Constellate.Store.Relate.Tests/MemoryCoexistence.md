# A7: same-store ledger and memory acceptance

This test-only increment starts from accepted G1/G2 checkpoint
5288ada3e355781cc02a1b9423b95e326eb5e7b7. Production Store, Memory, Host, App and contracts are unchanged.
The existing 47-case G suite and separately accepted local-provider evidence remain their original proof.

One new case uses the unchanged TestStore owner, one caller IDriver and one owned Relate process.
It applies the 21-event authored checkpoint story, then compares all three headline query results,
both nonempty current heads, paged canonical records/receipts and the ordered stored canonical JSON
bytes at each stage: before memory; while indexed; after component close; after scoped memory
Message/Conversation removal; during same-profile rebuild; and after rebuilt component close.

Every snapshot also checks the concrete expected domain values:

- chat-1 still holds checkpoint-r1/ctx-import-01, produced ImportBatch.cs@1 and has its failed check;
- r2-17-before passes through ImportBatch.cs@2/chat-4/ctx-import-02/checkpoint-r2 to the exact user's
  sentence, with chat-3 proposal and r1-17-before evidence;
- the r2 recipient is exactly chat-4/ctx-import-02/ImportBatch.cs@2;
- heads remain checkpoint-r2 and summary-format-r1 with their complete exact words.

Removal uses fixed parameterized statements only for the observed test-owned Interaction's Message
and its observed Conversation ID. It never deletes a ledger label, schema/index or arbitrary graph
scope. Rebuild uses retained canonical events under the identical profile, caller driver and child.
Controlled search still returns the original Interaction/source/sequence/session and Inferred basis.
Constant fixture vectors establish coexistence only, without a semantic quality claim.

Each G close leaves the borrowed driver usable and the borrowed generator undisposed. The test
finally joins the owned TestStore/Relate close and positively asserts that original child is absent.
Four controlled generator calls are explicit: two index operations and two searches. No provider,
account or model-generation request occurs. Host/App indexing and Ask-the-mind remain G3 work.

## Verification

```
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~MemoryCoexistenceTests|FullyQualifiedName~CheckpointStoryTests" --logger "trx;LogFileName=store.trx" --results-directory .relate/a7/acceptance-v2 --blame-hang-timeout 5m
```

Acceptance-v2 completed directly: 2 passed / 0 failed / 0 skipped, approximately 2 s test duration, exit 0.
Release compilation occurred in that command. No standalone build or broad unchanged Store/G suite
was run. All test/production source pins match before/after. The earlier acceptance-v1 original 67459
failed fixture compilation (collection expression targeting ReadOnlyMemory); no tests/child ran.
That failure/log/exit and its source pins remain retained. The array conversion correction is the
only disposition; no product failure or native fix is inferred.

The accepted B9 nine-path candidate was pinned, preserved in one targeted include-untracked stash
86787e0cab82a1779ca31c77762ab405d89440c6, and its old branch and all prior stashes/evidence retained.
The new track/memory-coexistence branch is uncommitted. This note was added after terminal; test
and project bytes are unchanged from the passing run. Exact scope/evidence hashes are in ignored
`.relate/a7/a7-review-freeze-v1.json`. Root owns shared progress/docs and acceptance/reviews.

No new reference-project consultation or code reuse was needed. This uses accepted Constellate
fixtures and the published-library adapter API; no reference project was run, built or copied.
