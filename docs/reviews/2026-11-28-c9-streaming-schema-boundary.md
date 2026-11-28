# C9 bounded streaming-schema qualification amendment
Scope accepted on 28 November under [standing build authority](../build-authority.md) and
[execution rules](../execution-rules.md). This is an explicit diagnostic-policy amendment,
not preservation of the old physical-frame invariant. Both independent scope reviews accept
revised proposal B3C9B253 and policy67649216 without remaining required findings; the closed
telemetry-vocabulary P2 is resolved and regression coverage is required.

Root releases ONLY prospective tests and minimum callable internal profile/controlled-fixture
seams for a meaningful behavioral RED. The collector still enforces the old128 behavior in
that stage, and the new native entry remains unavailable. Root must inspect/freeze exact source,
selection and normal-profile runner inputs before one RED. Implementation follows only after
Root confirms that behavioral result. Final affected/full component verification and both final
source/evidence reviews precede any fresh actual input inspection and model release.

No new source/native/gate acceptance is claimed here. Current accepted source remainsf3866ba,
component605, published throughb38f492/report336adbb. M10 and every earlier failure remain intact.
Gate06/07/08 criteria, human approval, ledger authority and ordinary production defaults stay
separate. Scope is the six Hooks-test-infrastructure files below; no production/Host/Contracts
or ordinary owner/protocol implementation is authorized by this amendment.
## Accepted diagnostic decision

Introduce a separately named diagnostic qualification profile, not a change to the legacy physical-frame invariant. Preserve the single real cohort: canonical Mind reads; original Write A1, Edit A1-to-A2, Write B and denied outside Write; production EXEC helper chain and immutable snapshots/preimages; newer-user-edit protection; unchanged sentinel; zero FileWritten publication; all original child, pipes, lifecycle, bridge, Host/Store/Relate ownership joins.

The proposal is worthwhile because M7 and M10 exhausted128 physical records before file calls:121 of128 retained records were typed system/thinking_tokens metadata. A finite split would lower exposure per case, but independent runs cannot establish that the same read proof, call/helper chain, denial and closure belonged to one joint run. This proposal preserves that joint assertion. It does not guarantee4096 records suffice, vendor reasoning stops, or the model follows the task.

## Explicit modes and immutable release binding

- Existing CLI entry --qualify-claude-file-schema and constructor/control defaults remain legacy-physical128-v1, acceptance, refusal ordering, budgets and defaults unchanged (additive policy/accounting exports are not claimed byte-identical). Its existing128-at/129-refused regression remains unchanged.
- New opt-in CLI entry: --qualify-claude-file-schema-streaming, with the SAME explicit --allow-actual-model, executable/model/evidence arguments, fresh roots, executable pin and prepared-manifest-bound one-shot release.
- New fixed internal profile: Streaming4096Semantic128. No arbitrary integer budget option, environment switch, auto-upgrade or fallback.
- New manifest Mode: installed-native-streaming-schema-prerequisite; controlled analogue: controlled-authored-streaming-schema. BudgetPolicy: streaming-physical4096-semantic128-v1. Bind exact physical4096, semantic128, telemetry classifier, per-stream1048576 bytes, owner120000ms, outer180000ms, line262144 bytes, decode/shape bounds and complete-accounting policy in the manifest before Root's release. Status/schema exports repeat the selected policy and actual counters.
- Dispatch recognizes the new name explicitly; malformed/missing opt-in never reads the route credential. No native entry becomes operational during the initial RED/seam-only step.
- The new profile is diagnostic-only and creates no production FileWritten producer or Host Files grant. ProductionNativeMode remains false even after success.

## Every-frame processing, accounting and refusal

A physical record is each stdout newline-delimited record plus a nonempty unterminated final record, using the retained original reader ordinal. In the new profile set the existing CliFrameConsumer.IncludeEmptyFrames=true: an empty delimited record is a malformed JSON refusal, not a silent omission. CRLF remains the existing raw record bytes/JSON whitespace contract. No owner/reader rewrite, filtering, coalescing, skipping, renumbering or replay.

For each record within the physical budget: bounded JSON decode, duplicate rejection, existing shape/depth/node/unknown-key checks, fixed shape trace at the ORIGINAL ordinal, and scope/session checks. The telemetry root vocabulary is CLOSED to exactly seven keys: type, subtype, session_id and uuid are String; timestamp, estimated_tokens and estimated_tokens_delta are Number. A record only earns the exemption after exact type=system/subtype=thinking_tokens, selected-model/init already validated, an explicit session_id equal to that initialized session, and a required nonblank uuid of at most256 UTF16 code units under the existing Identifier contract all pass. Timestamp is optional; either estimate may be optional but at least one estimate is required. Preserve existing supported numeric kinds; do not add guessed token arithmetic or billing meaning. Any eighth key REFUSES before exemption or semantic side effects, including globally-known message and parent_tool_use_id even when null. No extra parent/scope key is allowed. Missing/foreign session, absent/invalid uuid, unknown/globally-known extra key, wrong kind, duplicate/malformed frame or failed scope is a refusal, never exempt progress. The explicit new-profile requirements do not alter legacy acceptance/order/budgets.

ALL other records count as semantic, including init, assistant text/thinking/tool use, user results, hook lifecycle/progress and terminal result. Semantic budget is128 for the entire run, not reset per turn/tool. Check before read/tool/hook/result authority side effects. A new-mode retained refused129th semantic record may describe its failure but is never admitted as a129th semantic event. Physical4097 is an explicit budget refusal at original ordinal4097; no4097th trace record is retained. The legacy128 boundary/order remains untouched.

Keep a bounded accounting summary: physical records seen, trace records retained, fully validated telemetry, admitted semantic records, attempted semantic records, first refused ordinal and complete-vs-refused-prefix coverage. Fully decoded/validated records must be1:1 with trace entries and original ordinals. For malformed/decode/shape failures inside budget retain only a fixed refused/unavailable trace entry and the existing first-refusal detail; do not claim that record validated. Every seen record is either represented or is the explicitly identified one-over-budget refusal.

Success requires no refusal, semantic<=128, physical<=4096, contiguous1..N original ordinals, N=trace count=validated telemetry+admitted semantic, exact complete terminal proof AND the original reader/child successful EOF/pipe drains. The final record is still validated; trailing records after terminal fail. No unaccounted record can contribute to success. After a refusal, preserve OwnedStandardCliRun's existing kill-owned-tree and drain behavior. Its remaining tail is bytes only, physical count not reported, coverage explicitly incomplete and qualification false. Do not invent decoded tail coverage or continue callbacks to manufacture completeness.

Telemetry only contributes bounded shape/ordering metadata and counters. It never supplies a read receipt, delivery, authority, rule, artifact, file success, denial, billing/cost or model-success fact. The existing fixed task/input equality, canonical Host reads, native/helper/candidate correlation and final proof checks are unchanged.

## Resource bounds (derived JSON bound, not RSS)

Current accepted options are1048576 bytes PER stdout/stderr stream, owner timeout2min, outer qualifier native timeout3min; SchemaOptions does not override the2min default. Keep both time bounds and the262144-byte record limit, JSON max depth16, shape depth12/visited256, unknown descriptor cap8 and no-raw ownership guarantee unchanged.4096 is a new physical budget only in the new mode.

At most4096 trace entries. At most255 retained field labels per semantic shape under the current256-node walker. Valid telemetry has only7 possible root fields. A successful trace therefore has at most128*255+3968*7=60416 labels. A failed trace may include one refused semantic record: conservatively129*255+3967*7=60664 labels. Unknown descriptors occur only on the first refused record and remain capped at8.

For the pinned collector/metadata source, the longest simple fixed field identifier is35 UTF16 code units; dynamic map keys use fixed <selected-model>/<observed-call> labels. At shape depth12, a field path+kind is bounded by4+12*(35+1)+1+9=446 code units. With JSON/default escaping and separators,576 UTF8 bytes per semantic label and64 per telemetry label are conservative bounds. Reserve1024 bytes per fixed frame envelope (four SHA256 identities, fixed labels/counts) plus8*1024 for the one unknown-key set. Thus129*255*576+3967*7*64+4096*1024+8*1024=24927232 bytes, below32MiB for the Frames projection even with one refused record. The successful bound is24772608 bytes, below24MiB. This is a source-derived serialized Frames bound, not a process-memory guarantee or a new output cap. Internal JsonDocument/clones/runtime object overhead are not claimed as RSS.

Before acceptance, authored boundary/serialization evidence must confirm field counts, fixed-label geometry and projection size under this pinned policy. Changing label vocabulary/depth/shape limits later requires re-derivation. The total export includes only existing bounded fixture/call/hook/refusal metadata outside Frames, never raw content, arbitrary names/values or transcripts. No giant allocation or4096 helper-process runs is needed: physical boundary tests use small authored metadata records; one real controlled joint cohort exercises helpers once.

## Small proposed ownership scope

Only Hooks TEST infrastructure, six files:
1. ClaudeFileSchemaCollector.cs: fixed internal profile with legacy default; separate new-mode physical/semantic accounting, validated exemption and fixed trace/refusal export. Preserve legacy branch/order; no accepting a previously rejected core semantic frame.
2. ClaudeFileSchemaQualification.cs: explicit profile threading, manifest/status policy/accounting, new-profile IncludeEmptyFrames, same preparation/release/owner/proof/cleanup flow. No route/input/prompt/permission changes.
3. SyntheticCliProgram.cs: recognize the single explicit new diagnostic entry.
4. ControlledHandoffFileFixture.cs: default-off controlled-only opt-in in its private authored configuration, absent from old config by default.
5. ControlledHandoffFileChild.cs: default-off authored200 telemetry records at fixed points around canonical reads/tool phases in the SAME existing child/session; ordinary fixture output unchanged.
6. NEW ClaudeFileSchemaStreamingTests.cs: partial existing test class using the real existing helpers/Host/Relate and synthetic owned child as appropriate. No framework.

No src/, HandoffProtocol, Host, Contracts, launch settings, producer, owner/callback/drain implementation, global configuration, model fallback, UI or credentials changes.

## Meaningful RED then bounded GREEN plan

Initial admission should authorize only prospective tests plus the MINIMUM callable internal profile/control-fixture signatures needed to compile them. Keep actual collector128 guard/legacy defaults unchanged and native streaming Dispatch unavailable. A callable new profile that still executes the old128 behavior gives a behavioral RED at original ordinal129 for the >128 streaming positives, not a missing API/compiler/reflection failure. Any extra missing-accounting assertions come AFTER original acceptance/refusal/closure assertions. No claim this reproduces M10 literal records; it reproduces the observed budget mechanism with authored safe frames.

Prospective new22 rows, finalized at source freeze:
- LegacyPhysicalLimitRemainsExact:2 rows (default and explicit legacy),128 accepted/129 rejected.
- StreamingPhysicalBoundaryIsFinite:2 rows (4096 admitted trace /4097 physical refusal; incomplete protocol never becomes qualified).
- StreamingSemanticBudgetCountsAllOtherFrames:2 rows (128 /129), interleaved with validated progress and no authority from telemetry.
- StreamingInvalidProgressNeverEarnsExemption:9 rows (unknown field, globally-known non-telemetry message field, duplicate field, wrong estimate kind, missing estimates, pre-init, absent session, foreign session, nested scope).
- StreamingMalformedPhysicalRecordsAreNeverSkipped:2 rows (blank line, malformed JSON), owned original ordinals/refusal.
- StreamingInterleavingRetainsEveryOrdinalAndOnlySafeMetadata:1 row, exact accounting plus recursive canary/no-value/no-arbitrary-name/hash leaks.
- StreamingEntryAndManifestAreExplicit:2 rows (legacy/default isolation, new fixed policy); absent/malformed opt-in must not read credentials.
- StreamingJointControlledCohortRequiresExactReleaseAndCompleteProof:2 rows (matching/mismatching prepared release), real Host/Relate, all four original tool attempts, actual production helper/preimages/snapshots/newer-edit protections/denial/sentinel, zero publication, original start/end/child/pipe/bridge/fixture joins, >128 physical records only in matching authored run.

Current605 plus22 would be627 if this inventory is unchanged; no count is evidence until Root verifies actual selected identities. Focus also includes unchanged MetadataCaps3, existing composed-release2, both-stream no-raw privacy1, explicit schema/normal argv/settings isolation1 and relevant existing owner byte/record/cancellation/cleanup guards selected from actual method inventory. Root owns one retained RED, one affected GREEN and proportionate full candidate run, exact source/module pins/original joins and both independent final correctness/design reviews. No source/native acceptance from this proposal alone.

## Gate and stop conditions

This is a material diagnostic budget amendment requiring Root's recorded authority/design decision and scope verdicts before edits. All M1-M10 and isolated controls remain unchanged. No real model attempt is authorized here. A fresh original native attempt, if later granted, uses a new clean pinned checkout/evidence root and actual prepared-policy/input inspection, not an unchanged M11 retry.

Gate06 only passes on the full real joint schema/helper/denial/closure proof under the expressly reported new policy. It does not qualify ordinary production attachment or broaden normal defaults. The current production ClaudeHandoffProtocol treats system records as init-only and does not accept thinking_tokens; record that as future gate07 compatibility work. DO NOT implement it before06 passes.

If4096 physical,128 semantic,1MiB, existing deadlines or any schema/proof/privacy/closure gate fails, preserve the exact failure and stop for evidence-based replanning. Never silently raise a cap, suppress telemetry, split evidence then call it joint, change a configured model/account or relabel an incomplete run passed.

## Implementation release after the authored RED

Root original91486 completed build0/test1 with22cases:10controls pass and12fail. The matching
joint fixture's safe trace proves the original128physical guard refuses ordinal129 before file
calls, with owned child/pipes/bridge/lifecycle closed. Originalsource97/module133 pins are stable;
TRX851F79340C8FAB40910E778CA7BA8A2EC4A902B825F84CC80EDA69BBB098F244 and safe joint metadata
are retained in root-streaming-schema-red-02. The earlier prestart metadata mismatch and actual
build-only namespace failure remain preserved and do not count as behavioral RED.

After that evidence Root releases the reviewed six-file implementation and the specified test
expectation correction. Require FixtureCleanupConfirmed only for the successful matching case;
the intentionally rejected release retains no-native-start/no-bridge/mismatch assertions and
truthful unconfirmed failure metadata. No operational cleanup change is justified by that test.
This does not accept implementation or authorize native/model execution. Affected/full checks,
pinned resource evidence, both final reviews and actual-input one-shot release remain required.
## Final controlled implementation acceptance and publication

Both independent final correctness and design/privacy reviews accept sourceee3e284, integrated
and pushed as911c0f4, without required findings. All six reviewed/tested Git blobs match.
Actual38affected/full627 cases and exact605+22 identity union/219methods,97source/133modules/
21copies, original process/drain closure,226-frame joint proof and pinned serializer resource
bounds verify. Earlier failures and the explicit budget-amendment rationale remain preserved.
This acceptance does not prove actual installed-native/model success, gate06, productiongate07,
wholeC9, UI, portability, historical timing-cause resolution or release acceptance. FreshM11
requires separate actual policy/input inspection and one hash-bound release after preparation.