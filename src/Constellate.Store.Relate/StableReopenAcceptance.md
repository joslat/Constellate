# Store R8 acceptance slice

Source baseline: reviewed Main `bcb1679f01cbfce601fdbe77926ac6c1a5daf061`, executable-equivalent
to accepted1244c36/all-platform1671tests. This slice extends acceptance inside B7. It does not
introduce a new lifecycle port, schema, publisher, approval route, database or production API.
Production changes require a demonstrated failing behavior; no such change has been made here.

## New bounded journeys

- `ConcurrentLifecycleReadsNeverPlacePendingFileCandidateAtOrAfterItsActualApprovalFence` uses
  the real Store writer and actual file approval, not a presentation probe. Concurrent snapshots
  must agree with their canonical prefix, note resolution and immutable imported claims.
- `ObsoleteBApprovalCannotAdoptTheNewBGenerationAfterARealRecurrence` exercises B-to-A-to-B and
  B-to-C-to-B, actual obsolete approval rejection with unchanged source/head/events/state, immutable
  old-observation retry, and a real approval for the new B generation.
- `StableSourceAcceptanceTests` covers known-commit/no-vault reconciliation and pinned absence
  after a later committed vault appears; it rejects assigning that working graph historical
  provenance. Actual task/session/personal source scopes, an owned malformed Git configuration,
  an actually removed pinned loose blob and null-commit/non-null-tree all fail without changing
  established domain/source/Seq/receipts. Only positively owned test Git files are altered and restored.
- `LegacyWriterRefusalTests` invokes the actual first-party historical writer against a real
  Relate server: v1 open/positive writes, current trusted-source migration to2, then the SAME v1
  implementation's actual refusal. Domain facts, schema/Seq, receipts, source and protected config
  must remain unchanged. There is no handwritten expected-version proxy.

These are acceptance additions. The first authorized run passed existing behavior immediately;
no production defect/RED is claimed from missing tests or from a fixture/build failure. The
saved terminal results establish11 new passing cases, as detailed below.

## Historical source provenance

The nested test-only library at `tests/Constellate.Store.Relate.Tests/Fixtures/LegacyStoreV1`
contains exactly seven unchanged C# files from own-repository commit
`5f71a04ea415439351cad322caf0199ceabd524e` (1,068lines/70,667bytes):
`RelateMindStore.cs`, `LedgerProjection.cs`, `LedgerCommands.cs`, `LedgerReads.cs`, `MindExport.cs`,
`RelateProcess.cs`, `WorkspaceBootstrap.cs`. Its exact old schema and pinned-release JSON are
also copied. These are Apache-2.0 first-party Constellate assets, not an external reference reuse.
Original source paths/blob IDs/SHA-256/lengths/resource names and the root licence blob are in
`provenance.json`; its SHA-256 is
`9DE5EFF5D399C85F12650550E04EF237A9847EB16460FC4517D65DC3EE65E4CF`.
The runtime test verifies that manifest and every embedded input's SHA-256 and Git blob identity.

The fixture has an explicit compile/resource whitelist, unique assembly name and original
resource logical names. The outer test project excludes the fixture subtree from compilation
and references the library with `extern alias LegacyV1`. Local exact-path `-text` attributes
preserve historical source/manifest bytes across OS checkouts. No historical C# is edited,
stubbed or namespace-rewritten; no runtime source fetch/archive extraction/compiler/ALC is added.
The library uses current compatible Contracts/Mind and existing Neo4j.Driver6.3.0. This exercises
historical implementation source on today's dependencies, not a byte-identical old release binary.
Its new project needs ordinary restore once and adds no package version. The existing test
project references it, and ordinary solution membership keeps the selected build configuration
consistent. Offline execution needs the normal SDK/
package cache. Root owns the corresponding first-party source-list/licence entry in `docs/reuse.md`.

## Twelve-case acceptance boundary

R8.1/3/5/6/11 App-owner reopen/fresh grants/linked contention are D-owned extensions. R8.2's
actual export/commit/offline-clone/fresh authenticated MCP read is Root/Host-owned. Existing real
Store restart/immutable-retry tests cover R8.1/4; file approval/restart/publication tests cover
R8.5/8/11; linked source and publication-intent restart tests cover the domain parts of R8.6.
Existing graph/version/source atomicity and these real source negatives address R8.4/10/12.
The new actual recurrence and file-fence cases complete the specifically missing Store journeys
for R8.7/9. This mapping does not duplicate dirty-A+B or publisher/ACL frameworks, and is not a
claim that all R8 acceptance is closed.

## Verification

Root granted the sole runtime slot after the other owners' original operations terminated. The
first run used the normal Windows owner context, restored the nested fixture and built the exact
source once, then executed the focused acceptance/helper cases with this command:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --filter 'FullyQualifiedName~LegacyWriterRefusalTests|FullyQualifiedName~StableSourceAcceptanceTests|FullyQualifiedName~ObsoleteBApprovalCannotAdoptTheNewBGeneration|FullyQualifiedName~ConcurrentLifecycleReadsNeverPlacePendingFileCandidate|FullyQualifiedName~SharedMindSourceTests|FullyQualifiedName~SupportedMigrationPreservesOriginalFactsSequenceAndReceipts' --logger 'trx;LogFileName=r8-store-v1.trx' --results-directory .relate/store-r8 --logger 'console;verbosity=minimal'
```

Original45156 was retained through terminal exit0:22passed/0failed/0skipped,55seconds console.
The durable `.relate/store-r8/r8-store-v1.trx` is Completed with22 individual Passed results and
zero errors/timeouts/notExecuted. Its11 new cases and11 existing source/migration cases all pass.
The same stem's `.log`, `-exit.txt`, `-before.json` and `-after.json` retain the exact run and all19
source hashes. They matched before/after testing. Afterward, only this evidence note and exact-path
Git whitespace metadata change: the pinned provenance JSON's intentional CRLF is recognized as
CR-at-EOL while normal trailing-space/blank checks remain enabled. No executable or immutable
manifest/asset bytes change. No replacement or unchanged rerun was started. The runtime slot was explicitly released.

This actual run verifies the old implementation's v1 positive write, modern source-bound migration,
real legacy refusal and stored no-mutation assertions. Its embedded provenance check verifies all
nine original assets against the fixed manifest/Git blobs/SHA-256. It also verifies the actual
file-approval/fence, obsolete-reference recurrence, full known-commit absence, unsupported-scope
and owned Git-error/missing-object journeys. These are Windows results on current dependencies;
no historical release-binary or other-platform runtime equivalence is inferred. Normal initial
restore was intentional; later commands can use `--no-restore`.

Production and protected schema remain unchanged; schema SHA-256 is
`E8AF47F9F51C2B3FDC3EC94BA0AFC1083A93DB2926C73DA5155B85C32373A75C`.
Independent frozen-source reviews, full component/integration/replay and changed-source platform
proof remain required. Root's Host clean-clone and D's App-owner journeys have separate evidence
and are not claimed here. No actual Root store/profile, SDK/model, reference project or native UI
was used. The historical unexplained native readback incident is not declared fixed.

Root's initial complete solution run66181 passes1,685 tests, but its build log places the fixture
under Debug despite the solution's Release command. The earlier standalone full Store run
uses Release and passes215. After preserving that completed original and all282 unchanged
source hashes, Root adds one normal solution entry and this explanation. Historical source,
resources, project and aliased reference remain unchanged. Both wiring reviews and actual
Release mapping verification are required before treating this correction as accepted; the
initial passing result is not relabelled as corrected-configuration evidence. Full details are
in docs/reviews/2026-11-17-stable-reopen-acceptance.md.
