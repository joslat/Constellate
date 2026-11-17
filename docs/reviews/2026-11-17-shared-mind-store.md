# B7 Store lifecycle implementation evidence

17 November 2026. Active scope: [Store brief](../tracks/A-shared-mind-lifecycle-increment.md)
and accepted [R1–R8 policy](../contract-decisions-mind-restore.md). Typed contract/platform
acceptance is recorded in the preceding contract review report. Full B7 and the live gate remain open.

## Baseline and genuine missing-behavior RED

The owner validates clean track/store29068cf, proves it is an ancestor, and fast-forwards to
exact5f71a04 without discarding work. Only a new SharedMindLifecycleTests.cs is initially edited.

`dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~SharedMindLifecycleTests --logger "console;verbosity=normal"`

Direct terminal chunk06473e (no live handle):0 passed/2 failed/0 skipped,exit1,3.3017seconds.
The actual pinned Relate store reports schema1 instead of2, and the real Store does not implement
the accepted lifecycle read port. This is missing feature behavior on owned fixtures, not a
regression in the accepted main1446 checkpoint. No production or protected edit preceded it.

## Root-owned isolated schema handoff

Root changes only `.worktrees/store/src/Constellate.Contracts/schema.cypher`, separately
committed as07dc0df9382ec0acd846f49e85615e773dde9b28 against5f71a04. Source SHA256
E8AF47F9F51C2B3FDC3EC94BA0AFC1083A93DB2926C73DA5155B85C32373A75C. Five fixed SharedMind
operational labels gain unique id constraints; ON CREATE initializes version2,Seq0,lifecycle0.
Existing version1/version/Seq are not changed by MERGE. Runtime validation and supported migration
must precede writes/recovery; the schema alone is not safe integration with the old runtime.

Root verifies the initial index is empty, stages/commits only the protected schema and preserves
the author's untracked test. Main's schema remains unchanged. Independent correctness/privacy
(contract_tool_review) and design/privacy (lifecycle_design_review) close the exact single-file
diff/hash/index/whitespace with no required findings. They run no tests/store/CLI/runtime actions.
Root releases the schema handoff for A's coordinated implementation; no migration acceptance is claimed.

## Runtime boundary and remaining work

The agreed Store-owned binding option/factory must validate source before migration/export
recovery. App.Open and the Host real-ledger integration caller need Root-coordinated binding
updates before merge; A never edits their folders. First core freeze covers source materialization,
schema transition, transactional reconciliation and read fence. Real file-candidate composer/
source-bound publication and App restart/clone/new-session evidence remain required afterward.

No corrected runtime result, imported store, migration, schema2 main integration or full B7
acceptance is claimed yet. No Root actual store/ACL/init, SDK/model, native UI or reference-project
execution occurs. Only owned test stores run. Progress Stamp/Check and whitespace checks remain
the current documentation verification; author commands/results will be appended as they settle.

The owner next adds Store-owned GitWorkspaceDiscovery and SharedMindSourceBinding source plus
source-factory tests. This is work in progress, not a verified import or factory result. It uses
ordinary/linked Git layout and pinned/null baseline concepts, bounded Git-object versus working
copies and fixed pinned-Relate queries; no YAML parser/network/model is introduced. No factory
compatibility run has been reported yet. The two original lifecycle REDs remain the only runtime
outcome at this point. Root starts a read-only App/Host caller integration audit within this same
B7 package so the eventual schema/runtime/caller result can be coherent before merge.

## Pinned private-copy read-only initialization constraint

Original source-factory test6592 terminates with3 passed/1 failed,16.0639seconds. A changed-format
single case also terminates1 in4.0172seconds. The checksum-verified pinned1.0.1 CLI reproduces
the same owned synthetic-copy refusal: `read-only open requires an existing database`. These
are private-copy observations, not a failed working-store reconciliation. Original live/Git
`.mind` is never queried or modified. A fixture readonly Git-object cleanup issue was separately
corrected; it is not represented as another product RED.

The [primary CLI source reference](https://github.com/relatedb/relate/blob/v1.0.1/docs/api/cli/spec.md)
describes the existing-database read-only boundary. Root reads it via the GitHub connector after
web cache misses; guide details beyond the actual checksum-pinned CLI observation are not treated
as available pin capabilities. The actual executable refusal is decisive.

Root records a narrow R3 adapter clarification: in the positively owned exclusive private copy
only, initialize engine metadata via fixed `RETURN 1 AS initialized` with explicit Markdown/body
mapping, join the child, prove copied source bytes/file set unchanged apart from known engine
sidecars/locks, then fixed --read-only fact queries. Any rewritten/new unsupported note fails.
No original-source engine open, supplied Cypher, working-store graph write or approval occurs.
Both independent narrow policy rechecks precede relying on this as accepted loader behavior;
the owner may run the bounded owned-fixture experiment meanwhile. Full core remains unimplemented.

## Latest source-copy preservation result

The owner reports the targeted native warmup case terminates exit1,1failed,4.2472seconds
(chunk b06e63): `Private shared-mind initialization changed protected source bytes.` Even after
excluding exact engine metadata and reserved derived views, actual synthetic concept notes
change: the Decision remains95bytes but differs, and the Revision changes156→157bytes. The
guard remains strict. No original Git/working source is opened or modified. This is a failed
compatibility experiment, not source-factory acceptance or permission to normalize imported words.

Separately, the two original lifecycle/schema2 requirements now pass against owned real stores:
chunk c77766, terminal exit0,2passed/0failed,3.4137seconds. These focused results do not accept
the incomplete reconciliation, migration, composer/export or reopening behavior.

The next bounded experiment initializes an empty positively owned private Markdown engine,
joins it, then installs protected synthetic note copies before fixed read-only fact queries.
Every actual note/configuration byte must remain exact afterward. This is test-only compatibility
investigation; production reliance requires an explicit reviewed adapter policy and runtime proof.

That empty-engine-first synthetic probe then terminates exit0 (chunk750e14): both children exit0,
read-only queries report2nodes/1edge/0errors and Decision/Revision/config bytes remain unchanged.
The expected `n.text` value does not match, so the loader is still unaccepted. The owner is
investigating the pinned codec's body mapping; no text fallback or source normalization is assumed.

The next inspection rules out the body-property hypothesis: `text` exists and `body` is absent.
The bare synthetic Markdown body loses outer whitespace in the parsed value despite unchanged
file bytes. Exporter-compatible frontmatter/body fixtures and exact value checks are still
required. This is investigation evidence, not an accepted workaround or permission to trim text.

The bounded exporter-compatible cohort then completes successfully: chunk920438,terminal exit0,
1.3414seconds. Three owned pinned1.0.1 children are retained through closure: create an independent
synthetic producer with fixed parameterized graph data and explicit `Revision=text;Interaction=text`
Markdown mapping; initialize an empty private copy with fixed `RETURN 1 AS initialized;`; install
only node/config copies and read them with fixed `--read-only` fact queries. All children exit0.
Results include2Revision rows, exact outer-whitespace/Unicode/CRLF value, representable body and
HEAD/history preservation, and4protected files with unchanged bytes/file set. No original input
source is engine-opened. This supports selecting an adapter approach; its policy/runtime review
and production loader integration are still required. Earlier failed sequences remain recorded.

## Accepted private-engine adapter policy

Root replaces the failed warmup-after-copy sequence with empty-engine-first initialization in
R3. Policy SHA2562C7BB8213D2797790BC24C52D83AF58AFAB8A3AA264627A92804F9E06C008EC4 closes
both independent correctness/privacy and design/privacy reviews with no required findings.
The fixed initialization child settles before protected copies are installed; subsequent queries
are read-only with explicit `Revision=text;Interaction=text`, exact bytes/file set and parsed
values. Exact engine root entries and reserved derived views are named, never a general prefix
or Markdown exemption. Original source and working ledger authority remain unchanged.

The [pinned codec ADR](https://github.com/relatedb/relate/blob/v1.0.1/docs/adr/0406-markdown-vault-snapshot-codec.md)
defines reserved derived view names. The [body-property ADR](https://github.com/relatedb/relate/blob/v1.0.1/docs/adr/0460-markdown-body-properties.md)
defines explicit per-label mapping and frontmatter preservation for values a bare body cannot
represent. These proposed design references inform interpretation; the checksum-pinned executable
cohort is the actual compatibility evidence. Root reads both through the GitHub connector.

A is released to implement and test this adapter in its loader. Policy closure accepts no
production loader, transactional reconciliation, migration, composer/export or App reopening.

## Frozen source seam and required corrections

A freezes source-onlyb23e9240b27b93e44187694bc5bb8a0d0cef09ea, parent Root schema07dc0df.
Its six committed paths are GitWorkspaceDiscovery.cs, SharedMindSourceBinding.cs,
SharedMindValidation.cs, SharedMindSource.md, SharedMindSourceTests.cs and TestStore.cs.
Owner's exact source filter54078 terminates exit0:6passed/0failed/0skipped,15.3207seconds.
It opens owned Git/private pinned-CLI copies, no working ledger/server. Four transaction WIP
files are uncommitted and excluded: RelateMindStore.cs, LedgerProjection.cs,
SharedMindLifecycle.cs and SharedMindLifecycleTests.cs. No full runtime acceptance is inferred.

Both independent source reviews require two fixes before acceptance:

| Finding | Evidence and required disposition |
|---|---|
| Integrity: ambiguous digest framing | Path+NUL+raw content has no content/count framing. A normal three-file source hashes identically to a one-file .gitignore containing the concatenated encoding; UTF8 NUL is accepted and metadata-only graph is allowed. Final source recheck can miss a structural change. Use unambiguous framing and a deterministic noncollision regression. |
| Low privacy: malformed timestamp error | DateTimeOffset.Parse receives source-derived n.at and can embed it in FormatException. Reject with a fixed typed validation error; test a marker, unchanged source and private-copy cleanup. Do not invent missing-offset or unsupported-precision values. |

Correctness supplies the explicit pre-hash digest counterexample; design concurs. Neither reviewer
runs tests/builds/native actions and neither reads the four transaction WIP files. A is assigned
the two corrections, preserving that WIP byte-for-byte, then a terminal narrow rerun and frozen
correction for both rechecks. The source seam remains unaccepted.

The owner reproduces both defects before the correction: original53638 terminates exit1,
4failed/0passed/0skipped,12.9471seconds, using the filter
`FullyQualifiedName~DigestFramesTheFileSet|FullyQualifiedName~InvalidTimestampsReject`.
The digest pair collides before framing; a malformed timestamp leaks its synthetic marker;
missing-offset and unsupported fractional precision are accepted by the old parser. A preceding
test compilation error is corrected and is not counted as a behavioral RED. Transaction WIP
hashes are captured and unchanged. Corrected source results and both rechecks remain required.

## Corrected source seam accepted locally

The owner freezes correction91e51dd2eba92c6929d32487d1738974feb352ed atopb23e924. Exactly four
paths change: SharedMindSourceBinding.cs, SharedMindValidation.cs, SharedMindSource.md and
SharedMindSourceTests.cs. Digest framing now includes a domain, fixed-width file count and
path/content byte lengths, including the empty graph. Revision and Interaction timestamps use
one fixed-error parser requiring an explicit offset/Z and supported fractional precision.

Both independent rechecks close with no remaining required findings. Design verifies the four
hashes/scope/whitespace without runtime execution. Correctness verifies those plus unchanged
excluded transaction WIP hashes and runs exactly one independent frozen-source verification:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~SharedMindSourceTests --logger "trx;LogFileName=source.trx" --results-directory .relate/source-review-91e51dd --logger "console;verbosity=normal"
```

Original95846 terminates exit0:10passed/0failed/0skipped,25.9656seconds. Durable source.trx,
console.log and exit-code.txt remain in the Store worktree's ignored results directory. Root
independently reads TRX Total/Executed/Passed=10, Failed/NotExecuted=0 and exit code0.

The owner's earlier corrected original34195 has an UNCONFIRMED final exit/count/duration because
its final output was lost; three visible timestamp passes are partial evidence only. It is not
counted as a green run and was not restarted. The later independent run above supplies acceptance
evidence for the changed source. No model/provider experiment is retried.

The six-file source seam plus four-path correction is accepted for its narrow local scope;
Main integration/platform proof remain separate. No working ledger/server, full Store/lifecycle,
composer/publication or App reopen is accepted. A resumes its preserved transaction implementation;
Root retains schema and cross-track integration ownership.

## Main source-only integration and reopened export repair

Root cherry-picks only the reviewed source commits into Main as1481245 and1a31a55. The schema,
RelateMindStore.cs and LedgerProjection.cs hashes are equal before/after; isolated schema07dc0df
and all transaction WIP stay out of Main. Exact six-file integration scope is verified.

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --logger "console;verbosity=minimal"
```

Original98376 terminates exit0:74passed/0failed/0skipped,25seconds. This verifies the reviewed
source API plus existing Store tests on Main. It is not a new full-solution/platform total or
transactional lifecycle acceptance. The current composer CI remains its original68b6722 run.

A separately proves the legacy export hash has the same framing defect: original31908 ends
exit1,1passed/1failed,10.5655seconds, with vault-frame-red.trx retained. Removing exported notes
and folding their path/NUL/content encoding into .gitignore incorrectly reports export Succeeded.
This is a required existing export-protection defect, beyond the earlier passing simple cases.

Root therefore reopens A4 as a live-phase regression repair within B7 and adds it as a direct
B7 prerequisite. Earlier recorded-loop acceptance is historical evidence; the new case must
pass before A4/B7 close. Verified milestone count intentionally decreases. No scope is cut or
date moved. A's framed MindHashAsync fix uses the already reviewed source digest helper and
is independent of migration options; A will isolate it plus the legacy-API regression after its
current original full Store run settles, preserving other Core WIP.

The independent A4 repair is now reviewed/integrated and passes Main75 Store/3 real Host tests
plus authored replay; [its report](2026-11-17-export-integrity.md) keeps that scope separate.

## Transaction core review and correction

Owner core805a38e freezes nine Store-owned paths, excluding full R7 publisher/checkpoints,
None/file approval and App/Host callers. Owner focused16965 passes19/0/0; full48328 passes90/0/0.
Both independent reviewers require two Medium fixes: import without a bound Workspace could
commit orphan revisions/source/result without Decision/HEAD; genuinely new unchanged-digest
requests could bypass pending candidates' expected-head checks after a real session approval.

Owner reproduces both with actual APIs: original83217 exits1 with2failed/0passed in14.5254seconds.
Correction0c6a84594866f1d987afb3e855987f53a82ea209 changes exactly SharedMindLifecycle.cs, its tests
and component note. Exact prior-request return stays first; Workspace validation is transactional
before additions, and new observations validate pending heads before the unchanged-digest path.
Original58359 passes2/0/0 in18.5412seconds; corrected full69426 passes92/0/0 in1.7525minutes with
durable TRX counters re-read. No live process remains.

Both final source/privacy rechecks close with no remaining required findings. They verify the
three correction hashes/scope/whitespace and exact old retries, atomic no-workspace refusal and
actual session-approval stale-head rejection. Reviewers run no additional tests/native actions.
This accepts the first Core slice locally; Main/schema/caller/platform integration remains open.

Root prepares the isolated Host worktree atc7e9fd5 from current Main plus Root-owned schemafc4d453
and reviewed Core3ae0302/c7e9fd5. Schema hash remains the acceptedE8AF47…3A75C; Main still uses
schema1. Host owner adapts verified-binding real-ledger callers and shared Git discovery only.
App owner safely fast-forwards its clean worktree to0c6a845 and implements stable storage/source
startup and live imported display. Both remain in the single B7 package, use owned/headless tests
and leave None/file approval and full R7 publication for their later dependency increment.
