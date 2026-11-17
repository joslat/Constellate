# B7 stable reopening and fresh-session acceptance

17 November 2026. Scope/acceptance audit begins only after the file-approval exit gate passed.
Base1244c36511bf5761e39060f34e67a67f3892810c has complete local/all3CI1671/0/0 plus both source
reviews and actual controlled App-owner approval/publication evidence. Metadata-only accepted
recordbd91b32030e8a6a303ad1bab0e8053407a9b7825 changes no executable source/tests.
Follow [the bounded brief](../tracks/B-stable-reopen-acceptance.md), approved R8/twelve cases,
execution-rules.md and build-authority.md. Full B7/live/whole-track acceptance is still open.

## Read-only source audits

Store author and a separate App auditor inspect current source without edits, builds, tests,
native/UI/process execution, Git mutations or reference-project actions. Root reads the policy,
existing App/Store/Host fixtures and transport helpers. No production defect/new API is proved;
the primary missing evidence is cross-boundary acceptance.

Observed existing assertions include:

- Store SharedMindLifecycleTests293: actual child stop/start with complete lifecycle/event-page
  comparison and immutable retry. Cases160/348 cover recurrence generations/unrelated-note
  stability, but do not actually approve the obsolete candidate after recurrence.
- Lifecycle220 races reads with SESSION approval; file-specific resolution/race remains unproved.
  FileCandidateApprovalTests201/321 already cover dirty A+B and interrupted publication/restart.
- SelectedWorkspaceTests655 retains imported exact Unicode/CRLF, workspace/store/receipt prefix,
  ended old sessions/new session IDs and Seq12; not post-file-approval reopening or old-token
  rejection on the fresh host.
- Accepted actual file-owner case21 ends with raw post-close Store readback, not another App owner.
  Its explicit headless card/Send/None words/publication and owned cleanup are real controlled
  integration evidence; they must not be relabelled as the remaining reopen journey.
- SelectedWorkspaceTests560 covers same-path contention;613 sequential linked-home reuse;
 404 compatible published linked history/origins. Cross-linked contention and divergent App
  startup/cleanup remain unproved.
- App probe-based lost-ACK/fence tests protect UI authority and same-connection retry but cannot
  establish disk restart, native handle freshness or actual concurrent file resolution.
- Existing real Host/MCP loop and in-process None composer tests do not perform an actual Git
  clean-clone-to-empty-store-to-fresh-MCP journey. No such Git clone test is located in source.
- Known-commit/no-vault capture is not yet complete reconciliation acceptance. Some source/error
  and old-version refusal boundaries have code/comment evidence but need explicit runtime proof.

The bounded brief maps all twelve R8 cases to existing evidence and remaining work. Root owns
the Host clone/MCP integration, D the App workflow extensions, A the domain guard/fence cases.
The historical writer runtime fixture strategy is a separately open concrete source audit;
no proxy/comment is accepted as its runtime result and no archive/build is performed yet.

## Current disposition

Source audits only; no new tests/runtime outcomes are claimed. Brief correctness/design scope
reviews precede implementation assignments. Runtime remains serialized under Root grants.
Native/manual UI, actual Copilot/C7, independentF8 and later additions remain outside this slice.

## Concrete legacy-v1 source audit

The Store auditor locates actual v1 writer5f71a04ea415439351cad322caf0199ceabd524e. Its
RelateMindStore.OpenAsync27–31 calls Initialize;34–40 reads ConstellateSchema and rejects
version!=1 with DataIntegrityError before bindings41, DDL53–59, workspace publication61,
Bootstrap64 and RecoverExports66. A later212b26667a41f42ed7f959a02838bf4d9af7e321 preserves
that entry/guard. No compiled legacy DLL/EXE/package fixture exists in tracked tests.

The complete old implementation is7C#files/1068lines/70667bytes: RelateMindStore,
LedgerProjection, LedgerCommands, LedgerReads, MindExport, RelateProcess, WorkspaceBootstrap.
Its project references Contracts/Mind and the same Neo4j.Driver6.3.0, embedding schema/releases;
the old/current release manifests agree. API compatibility is source-supported, not compiled.

The brief now proposes an explicit immutable first-party test-library fixture with extern alias,
fixed source/resource hashes, no source edits/stubs, and a positive-v1→realmigration→samelegacy
refusal/no-mutation test. This is a justified test-only project exception, not a new production
layer. It works with shallow checkout without fetching source or building at test runtime.
Historical code would run against current compatible dependencies; no exact historical binary
claim is made. Scope reviewers must accept the concrete strategy before file creation/build.
No historical fixture, project, archive, branch/ref, build or runtime was created in the audit.

## Scope closes both independent reviews

Correctness and design/privacy each close without required findings at briefSHA256
A2574151E486BF6D8C925D464A8B3400D2207EC4FFC50F65CDF0F50B9EDB7D33 and pre-status reportSHA256
04898BCDAD1E9985B837CC4066FC9D0B5373EA24B3449C599A5942AD71479EF2. Root independently verifies
both exact files before adding this outcome. Both reviewers inspect the real historical5f71a04
entry guard and accept the bounded test-only7file extern-alias fixture, while preserving the
need to compile/execute its positive control/migration/refusal/no-mutation proof. This is not
runtime compatibility acceptance. No reviewer edit, build, test, native/UI or Git write occurs.

All12R8 cases remain covered by either actual existing assertions or explicit new acceptance
work. Exact provenance/fresh-authority/clone-history boundaries and ownership/slot/review gates
remain intact. Final code still needs both implementation reviews and integrated/platform tests.
Root may now save this scope and assign the owned App/Store and Root Host integration work.
First-party historical fixture reuse/provenance will be disclosed in docs/reuse.md at integration;
no external reference project is read, copied, built or executed.
