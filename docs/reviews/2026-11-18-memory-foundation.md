# G1/G2 memory foundation review

18 November2026. Current phase starts after accepted/pushed D7 at95e3c08. Follow
[the foundation brief](../tracks/G-memory-foundation.md). Fresh track/memory-index worktree is
created at that exact base; earlier worktrees/stashes/evidence remain unchanged.

## Decisions before implementation

- G1/G2 are one first foundation package; remove the artificial serial edge. G3, integrated A7,
  D8/G4 and Presence remain inactive behind the foundation/memory gates.
- Lean published AgentMemory.Neo4j/Core2.3.1, caller-owned driver through a fresh borrowed
  INeo4jTransactionRunner, fixed neo4j database. No extraction/coding-service/second database.
- Existing canonical RecordedEvent input and component-local records suffice; no protected
  contract or IMindStore operation amendment for this foundation.
- Persist exact Interaction identity/text/author/time and first canonical source provenance in
  supported Message.Metadata. Keep actual Session=null when recorded; technical library partition
  is not a coding Session. Validate durable Conversation profile metadata on reopen.
- Single Host-owned instance serializes writes/rebuild. Same-profile missing-row repair only;
  conflicts, unknown surviving rows/profile or incompatible vector dimensions fail closed. No
  automatic model migration, destructive deletion or ledger mutation.
- Existing local bge-m3:latest,1024D,8192 context,digest7907646426070047a77226ac3e684fbbe8410524f7b4a74d02837e43f2146bab.
  Loopback/no proxy/redirect, bounded cancellable HTTP, no silent truncation/hash/cloud fallback.

## Observed provider inventory

Root's local bge-m3 probe returns two finite1024D vectors in4.086s for public rule/query text,
truncate:false/keep_alive:0. Inventory result SHA256
2B870B77AEE86018E582ECC281E22C4454B8C0768FBE60E7852D9A684F829A4A under ignored .relate/memory/.
The all-minilm candidate returns384D vectors but has512-token context; it is not selected.
No cloud/account/store operation occurs. This verifies availability/shape, not recall quality.

## Review and acceptance status

Implementation/test work is active only in Memory source/tests/component note. No feature,
package build, real-Relate integration, semantic source-selection, final source freeze or independent
implementation review is accepted yet. Controlled tests must establish persistence/scope/conflict/
retry/reopen/reindex/provider failure and caller-driver lifetime. A separate bounded actual local
provider/search qualification follows source/tests and both audits. Root then verifies integration
and authored replay before G1/G2 acceptance. No dependent Host/UI work begins on a scaffold pass.

## Early implementation review and first suite

The same two independent audits begin during implementation, without an extra approval gate.
They identify required guards before freeze: publish the original disposal task before cancellation
callbacks can reenter/throw, always join held original work, reject changed provenance at the same
canonical sequence, and strictly validate all restored durable provenance fields (including missing
versus explicitly null Session). Root also catches an ignored false payload-validation result.
These are source-supported draft findings, not claimed runtime REDs. The owner adds the narrow
guards and controlled lifecycle/tampered-metadata/source tests; no framework or deadline change.

Initial build-v1/v2 fail at sandbox NuGet.Config access, before compilation. A temporary child-only
profile triggers SDK first-use work; original39524/build-v3 eventually compiles0warnings/errors.
Subsequent builds use the normal environment with authorized cache/config access; no global config
or credential is copied/edited. First tests-v1/v2 stop on compile/analyzer fixes, with no behavioral
verdict. Original39890 runs the full Memory test project as tests-v3 with a5min hang guard,
then terminates1: **34passed/4failed/0skipped**,38 cases,25s. The three enum-tamper tests
correctly refuse earlier at Open while their assertions expected Search-time refusal; the authored
trace fixture requests nonexistent r2-17-after instead of the recorded r2-17-before. These are
fixture expectation/identifier errors, not claimed product REDs. The original remains preserved.
After terminal, correct the assertions and complete required post-commit/lost-acknowledgement,
concurrent and caller-cancel coverage before the final pinned suite. Source stays frozen during
each live original; final outcome/freeze/reviews are still pending.

Root prepares an unbuilt/unrun private foundation qualification under
.relate/memory/foundation-native-v1. It will use controlled Host composer turns on one real Relate
driver, then actual local bge-m3 for bounded source selection and durable reopen/repair checks.
It is not production Host/App indexing integration or physical human input. Actual execution waits
component tests/freeze and both source audits; no extra model/account/GUI action has run.

## First green pool and readback-status counterexample

After fixture corrections/coverage completion, original52268 exits0: **40passed/0failed/0skipped**,
24s; component build0warnings/errors,0.89s. This includes actual committed-write/lost-acknowledgement
and concurrent/caller-cancel coverage with controlled providers. Source manifests and earlier
failures remain retained. It is a pre-final pool, not G1/G2 acceptance.

The owner then finds a concrete false-status edge: an existing Message missing its persisted vector
can return AlreadyIndexed when only provenance is checked. Preserve the40-case green evidence;
add a real-Relate missing-vector regression against unchanged behavior before a narrow readback
vector guard and final pool. Missing/wrong-size/nonfinite vectors must not fabricate indexed status.
No new feature/API, provider call or dependent work is introduced.

## Final component candidate

The missing-vector regression genuinely exits1 with0passed/1failed: after an actual persisted
embedding is removed, unchanged behavior throws no exception and claims AlreadyIndexed. Its TRX
SHA256 is4D4AD6FEE5335C65735175A4A159D642BE4F5AA0AC24BC939082CD70F821A204. A shared
finite/dimension validator now covers stored vectors, injected generator results and HTTP output.

Original51977 then exits0: **41passed/0failed/0skipped**,25s, component build0warnings/errors,
0.92s. Frozen12-path scope (including scaffold AssemblyTests deletion):
.worktrees/memory/.relate/memory/memory-review-freeze-v1.json SHA256
98C054B3CA902A8124500093F93F41B9A7856723A19C3EDE3C66FA8886FD2584.
Final TRX SHA256 isB28F4E062DC5487036C64322130DEFDA37B9314507B31E48B1AAEBA8B2D83666;
before/after source manifests bothCA36A3CD002CFE39B78178F913839E9514653FAD7CDE191A6F523D1D139F0594.
Only the declared component-note terminal paragraph changes afterward. All prior failures remain.

Both same-audit final component reviews now inspect the frozen code/tests and prepared private
qualification. Root copies exactly the12 paths and original78829 runs cached test-project restore,
current solution build, full Memory41 and authored no-UI replay under .relate/memory/integrated-v1.
No actual provider operation occurs before those technical reviews close. G1/G2 and the memory
phase remain unaccepted; G3/A7/D8/Presence stay behind their gates.

## Integrated v1 and required metadata repair

Root original78829 exits0: cached local restore, solution build0warnings/errors26.91s,
Memory41/0/0 in25s, authored21-event/no-UI replay0 and original replay Relate absent. All432
product/test/fixture/demo inventory pins (including the scaffold deletion marker) stay unchanged.
Result SHA256 BDF15D4D1F791EB64D1667918444409A7A1B93EF643C93638013F29FF72AF63A;
TRX E3E4C685915DA49DB0482C71CA0BA6C672422D1EBC916CFAC7DF495EBA26419A;
before/after manifests both8DA7B4AE8018FA39436F44547FCF0E3A158A634302A394543B11B2D44F363AC0.
This remains pre-repair evidence, not final foundation acceptance. Existing progress tooling's
tracked-file inventory needs the intentional scaffold deletion staged before regeneration; only
that known deletion is staged, with no commit or source change implied.

Both audits close the earlier lifecycle/required-ID/vector findings but identify related required
durable provenance edges. Missing JSON Session/How/Harness fields can become plausible defaults;
approval EventAt can precede its Interaction time; same-sequence record equality can ignore original
timestamp offsets. Strict presence (explicit Session:null stays valid), original-kind chronology and
exact same-sequence offsets are required. The prepared qualifier has no other required source finding.

Owner original37233 genuinely exits1: **0passed/6failed**,7s, all reaching No exception was thrown
against unchanged v1 production after real stored-row/source mutations. Original v1 bytes/freeze
and all prior evidence stay preserved. The small repair adds JsonRequired to durable members,
approval chronology and EqualsExact for same-sequence timestamps. A later-reference positive case
retains first provenance while allowing equivalent Interaction instants in a different offset.
One pinned full47 pool follows; final child freeze/reviews/actual qualification remain pending.

## Repaired component and actual local qualification

The repaired child freeze is
.worktrees/memory/.relate/memory/memory-review-freeze-v2-metadata.json SHA256
CC2258F91AC5291FC3617CD6CBE33DAB123276C9A5E2C258A315A73888B6EB07. It links parent98C054B3,
all12 scope entries, exactly4 declared changed paths and8 unchanged. Original91358 passes
**47/0/0**,43s, build0warnings/errors1.36s; TRX SHA256
A1CE28491C979724221E3FE7C23F274385E839DE80D1F9C563DA748F4F08033E. Both technical audits close
all required findings after verifying strict required-member presence, chronology, exact offsets,
retained RED0/6 and current47 evidence. No actual provider is run before those closures.

Root original55856 then exits0: cached restore, current solution build0warnings/errors17.00s,
Memory47/0/0 in31s, authored21-event/no-UI replay0 and original Relate absent. All432 source
inventory pins remain unchanged. Result0287DDB3385A663F5413EE827A6398D09C92C27A1A9CAEC2FBAA893BC085E1B7;
TRX2B43F30407C4026E2AA0323F3275B694790B00F53CA9DE1EE412C6DA1830D312;
before/after pinsC8FE041C4141A8ACEF923495300AFBBBCD96F37BE69161F07ECD6249738C23E4.

The reviewed private qualifier builds0warnings/errors2.03s and validation-only exits0. Program
SHA256 CCE3204884D7039015BD0B843CC9617C27831DFF51B6F46DABD88AB186AE31B7;
project27F83ACD4B15360F2D8F5363F2CB32F01377E1176699EB6B8C98120C0A9340BB.
After both source gates, **one actual original8276 exits0** on19November local time. Three
controlled Host/composer Interactions are indexed on the same real Relate driver using local
bge-m3. Five logical embedding operations complete; two natural-language questions each rank
the expected original turn first, with exact text/first source/receipt/sequence/basis and actual
Session:null preserved. Reopen/repair makes no extra embeddings. The caller driver survives
component close; canonical events and approved heads remain byte-identical. Cleanup failures are
empty and original Relate PID74992 is absent. No cloud/account/generative harness/native UI call.

Result .relate/memory/foundation-native-v1/actual-v1/result.json SHA256
930BC4229DA6011938E991C499126A03CE142BB36B9696DE2FB9ED610E8F339D;
runtime-before/after bothE086FAA6A5FB0D49099AFEA025D587288062512044D2CEFF3681174E4D2089CA.
Independent final same-audit evidence closures now follow. This is a controlled-composer foundation
qualification, not physical human input, production Host/App indexing, general recall quality or
executing-weight attestation. G1/G2 and the memory phase are not yet declared accepted.

## Final foundation disposition (19 November)

Both independent correctness and design audits close with no remaining required finding.
They independently verify current47 unique passes, clean solution build/restore/replay,432 stable
source inventory pins, exact adopted child12 and all46 unchanged qualifier runtime files. Both
returned top sources match unique first Applied canonical TurnEnded captures with exact words,
author, original timestamp offsets, workspace, Session:null, source/sequence/receipt/kind/harness/
basis; canonical events and heads are byte-identical. All five logical local embedding operations
complete, reopen avoids reembedding, borrowed driver survives and original cleanup is positive.

**G1/G2 foundation is accepted for this bounded current-Windows scope.** The whole memory phase,
G3/A7/D8, production Host/App indexing, physical human evidence, general recall quality, executing-
weight attestation, native/manual UI, current other-OS and release acceptance remain open. No
failed evidence is overwritten. Commit/push this reviewed package, then verify the next same-store
A7 gate before the dependent Host indexing/UI work. The fixed delivery gates remain unchanged.
