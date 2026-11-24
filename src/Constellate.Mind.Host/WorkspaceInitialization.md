# B7 first source slice: configured, unbound workspaces

This component creates filesystem/configuration only. It opens no Relate store, creates no
credential, grant, session, rule or approval, and launches no agent. A configuration entry is
neither attachment nor a delivery. Full B7 remains open: operational `.mind` restoration,
stable existing-workspace App startup, C9 production hooks and actual harness attachment
still require their separate implementation and evidence.

Current Windows comparison scope: planning/prepublication rechecks remain strict. Final
handle-setter verification accepts only the measured one-way AutoInherited conversion.
Displaced-backup admission uses raw equality or the separately measured legacy inherited-marker
loss described in the final section. Its cause is not inferred, and indistinguishable late
marker-only user edits cannot be promised live preservation.

## API and files

`WorkspaceInitialization.PlanAsync(workspace, ct)` discovers the checkout and home checkout
through one bounded, read-only Git invocation using structured arguments. Git environment
overrides are removed, global/system configuration disabled, and fsmonitor disabled. The
returned checkout must contain the requested path. Ordinary repositories and linked
worktrees using the home `.git` directory are supported; separate/nonstandard Git-dir
layouts fail closed. Ordinary checkout `.git`, reported common directory and reported Git
directory must be the same real directory. Linked checkout `.git` must point to the reported
direct `common/worktrees/<name>` admin directory, whose `commondir` and `gitdir` files must
point back to that same common directory and checkout marker. A `core.worktree` ancestor or
sibling redirect cannot substitute for this positive layout binding. See the primary
[Git worktree layout documentation](https://git-scm.com/docs/git-worktree#_details) and
[Git path discovery options](https://git-scm.com/docs/git-rev-parse#_options_for_files).
Paths and existing ancestors must be real, with no symbolic links,
junctions or other reparse redirects. Git discovery has a five-second cancellation budget
and bounded output; its original process and both output reads are joined on every exit.

The single-use plan snapshots/preflights all five targets before any apply:

| Recovery target id | Location |
| --- | --- |
| 0 | home checkout `.relate/.gitignore`, self-ignore `*` |
| 1 | selected checkout `.mind/.gitignore`, `.cypherlite/` and `*.lock` |
| 2 | selected checkout `AGENTS.md`, one `constellate:begin` / `constellate:end` block |
| 3 | selected checkout `CLAUDE.md`, standalone `@AGENTS.md` import when absent |
| 4 | selected checkout `.mcp.json`, only `mcpServers.constellate` |

Existing UTF-8 bytes, BOMs, unrelated JSON values, instruction text and line endings are
preserved. JSON duplicate properties at any depth, malformed JSON/UTF-8, conflicting owned
entries or instruction markers, and ignore-file negations are conservative conflicts.
CLAUDE imports inside fenced examples/comments do not count. Fence character and opener
length are retained; only a matching whitespace-terminated closing run of at least that
length closes the example, and comment syntax inside the fence is literal text.
Each input and resulting file is bounded to 256 KiB, JSON nesting to 32. JSON edits insert
only the new property; existing semantically identical owned entries are byte no-ops.
Repeated successful initialization changes no managed bytes and creates no new recovery run.
Root `.gitignore`, existing hook/settings files and the user profile are never edited.

The portable MCP entry uses `dotnet` with literal arguments
`${CONSTELLATE_MIND_HOST_DLL}`, `bridge`, `--connection-env`,
`CONSTELLATE_MIND_CONNECTION`, and the four existing Mind tool names. Init does not expand
or store either variable's value. Root owns portable packaging/launch wiring. A trusted
launcher restricts the actual bridge child to one positively observed chat, supplies the
DLL/private descriptor and secret environment, and retains cleanup ownership. It must
not set a shared editor-wide session grant. Native environment interpolation/attachment
is not established by the generated-argv transport test.

`bridge --connection-env NAME` accepts a bounded ASCII environment-variable name and reads
only its absolute descriptor path. It delegates to the unchanged private descriptor,
loopback endpoint, named bearer and fixed-registration checks. Missing/invalid handoff
fails closed; no session lookup, registration or approval is added. Existing direct
`bridge --connection PATH` remains supported. CLI success prints only `configured_unbound`;
failures print `init_failed` / `bridge_start_failed`, and interrupted init prints
`init_cancelled` with nonzero exit. No configuration/error/path/secret values are printed.

## Apply, races and recovery limits

`plan.ApplyAsync(ct)` rechecks every original target before changes. It prepares exclusive
recovery under home `.relate/init/<fresh-guid>/`, protected to the current Windows user or
Unix mode 0700 and self-ignored **before** copying any original/desired bytes. Originals
may contain unrelated user credentials, so these files must stay private and ignored.
A bounded manifest records target ids, expected/desired full SHA-256 values and planned Unix mode, not paths
or configuration values. Original/desired bytes are flushed before managed publication.

Every target is rechecked immediately before publication. Missing files use exclusive
`CreateNew` and flush; concurrent user creation is never overwritten. This is bounded
creation, not an atomic multi-file transaction or atomic visibility of a newly created
file during an interrupted write. Windows existing files use `File.Replace` with a unique
retained `.replaced` backup. Publication consumes a separately created/flushed `.publish`
file; `.desired` remains immutable recovery evidence even after replacement. Windows
displaced files can retain inherited access, with the measured marker-only transition below.
Their actual raw descriptor is captured before the backup is explicitly restricted to the current user in `finally`, including when
replacement reports an error after creating a backup. The target's own access rules are
not changed by this backup protection. If backup
protection itself fails, initialization fails and privacy of that retained backup is
unconfirmed; no private-retention success is claimed. Original bytes are not deleted.
See [Windows file-security semantics](https://learn.microsoft.com/en-us/windows/win32/fileio/file-security-and-access-rights).
The initial candidate's use of Unix `File.Replace` was unsafe: the pinned
[.NET 10.0.14 implementation](https://github.com/dotnet/runtime/blob/v10.0.14/src/libraries/System.Private.CoreLib/src/System/IO/FileSystem.Unix.cs#L110-L164)
links/copies a backup separately from renaming its source. It does not atomically retain
the actually displaced destination, and it does not copy the destination mode. The final
Unix path does not call that implementation.

For existing files on Linux/macOS, `UnixFileExchange` makes one native atomic exchange:
Linux `renameat2(RENAME_EXCHANGE)` or macOS `renamex_np(RENAME_SWAP)`. A bounded two-file
probe in the private recovery directory checks both exchanged slots before any managed
target is published. Only the native atomic operation is used: unavailable symbols,
unsupported filesystems and cross-volume operations fail closed, with no ordinary
rename/copy/delete fallback. The planned Unix permission mode participates in unchanged
checks and is applied/verified on the exclusive flushed publication copy before exchange.
After confirmed exchange, `.publish` itself holds the actual displaced inode/bytes/mode;
`.exchanged` records that the native call returned successfully. That slot is compared
against the planned original bytes **and mode**, while immutable `.original` / `.desired`
remain separate. A mode or content conflict stops application. No Unix displaced inode or
live target is chmodded afterward, and no swap-back can overwrite a later user version C.
The private recovery directory remains mode 0700; displaced Unix files retain their mode.
This preserves Unix permission bits, not an unproven owner, ACL or xattr guarantee.
The private probe demonstrates the available primitive on its filesystem; it is not a
power-loss/durability proof or protection against a malicious filesystem implementation.

Primary API semantics: [Linux rename flags](https://man7.org/linux/man-pages/man2/rename.2.html),
[Apple RENAME_SWAP declaration](https://github.com/apple-oss-distributions/xnu/blob/main/bsd/sys/stdio.h),
[Apple APFS rename support](https://developer.apple.com/library/archive/documentation/FileManagement/Conceptual/APFS_Guide/ToolsandAPIs/ToolsandAPIs.html).
No source files were copied or adapted from these references; only the public native API
signatures/flag values and documented semantics are used.

For both platforms the actual displaced version is retained and compared, and no rollback
overwrites later user edits. Parent-directory substitution by an adversarial concurrent process is outside
the BCL path-check guarantee; no stronger filesystem isolation is claimed.

Cancellation/I/O/conflict may leave a prefix applied. Private originals, desired bytes,
actual replaced versions and per-target applied / complete / incomplete markers remain
for inspection. A fresh plan converges after a between-file interruption while preserving
current newer edits. An incomplete new file or a displaced-version conflict can require
explicit inspection/recovery; init does not guess which user version should win or import
old recovery runs automatically. Marker writes can themselves fail on storage failure;
retained files remain evidence, not a claim of a crash-atomic journal or power-loss proof.
The internal test-boundary hook is not public; it deterministically injects filesystem
edits/cancellation around the same production check/publication operations and after
replacement. The three-version race proves original A, immutable desired bytes and
actually displaced B all survive while a later current C remains untouched.

## Verification

Run from this worktree root:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --filter FullyQualifiedName~WorkspaceInitializationTests --logger "console;verbosity=normal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~WorkspaceInitializationTests|FullyQualifiedName~GeneratedPortableArguments" --logger "console;verbosity=normal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --logger "console;verbosity=normal"
```

Initial behavioral RED: first command, original handle 71168, exit 1, 2 failed/0 passed.
Earlier attempts were setup failures (missing restore assets; sandbox NuGet.Config access),
not behavioral RED. First implementation focused run 99201: 23 passed/1 failed; only failure
was owned Git-object read-only teardown, corrected in the fixture. An additional focused
`--filter FullyQualifiedName~JsonInsertionTargetsOnly` run reproduced one JSON preservation
defect (1 failed/0 passed); parser correction and preflight output validation followed.
Focused command above, original 75491: exit 0, 34 passed/0 failed/0 skipped, 8.83 seconds.
Full command above, original 49288: exit 0, 118 passed/0 failed/0 skipped, 9.13 seconds.
The full run includes the final CLI cancellation-publication checks and Git-marker redirect
check added after the focused run. No tests were repeated for this documentation update.
Initial reviews required four corrections: positive checkout binding, fence-length-aware
imports, immutable desired evidence, and explicit displaced-file protection. A targeted
behavioral RED command used the same project/configuration/`--no-restore`/logger with
`--filter "FullyQualifiedName~AnAncestorWorktreeRedirect|FullyQualifiedName~DisplacedWindowsBackup|FullyQualifiedName~FinalExistingFileRace|FullyQualifiedName~ExamplesAndCommentedImports"`:
terminal exit 1, 5 failed/3 passed, 2.58 seconds. These were runtime requirement failures,
not compilation failures. Final repair focused command above, original 81767: exit 0,
39 passed/0 failed/0 skipped, 9.74 seconds. Final full Host command above, original 27895:
exit 0, 123 passed/0 failed/0 skipped, 10.19 seconds. Both original processes are terminal;
Windows ACL success and post-replacement-failure paths ran, and the target ACL stayed
unchanged. No tests were repeated for the final documentation-only result update.
Those four findings closed at `8b1f170`, but a further required high Unix publication
finding kept the candidate unaccepted. The atomic-exchange correction adds one cohesive
private helper, expanding the complete candidate to seven paths without a new public API,
dependency or framework. Five new Linux/macOS-only test bodies cover actual native exchange,
restrictive mode preservation, atomic saves B/C, mode-only conflict and failed-exchange
bytes/mode integrity. They are deliberately not executed on Windows; Windows runner pass
counts include their guarded no-op entries and are not evidence of Unix compatibility.
No Unix RED or native compatibility is claimed from this Windows host. Real Linux/macOS
execution remains required in platform CI. Final Windows affected command above, original
71991: exit 0, 44 passed/0 failed/0 skipped, 11.12 seconds. Its five Unix-only bodies returned
at the platform guard; the other 39 focused cases exercised assertions. Full Windows Host
command above, original 86947: exit 0, 128 passed/0 failed/0 skipped, 10.12 seconds, including
the same five guarded entries. Both original processes are terminal. A preceding affected
attempt failed compilation with CA1416 in a test callback; its explicit platform guard was
corrected. That was not behavioral RED. No Linux/macOS native test body has run locally:

- `UnixExistingInitializationPreservesRestrictiveModeAndAllRecoveryVersions`
- `UnixAtomicSaveRaceRetainsActualDisplacedBAndDoesNotRollBackOverC`
- `UnixModeOnlyConcurrentEditIsAConflictBeforeManagedWrites`
- `UnixExchangeFailureLeavesCurrentBytesAndModeUntouched`
- `UnixNativeExchangeSwapsBothExistingSlotsWithTheirModes`

No tests were repeated for the final documentation-only result update. This candidate
awaits both rechecks and B7 is not complete.

## Fixture ancestry correction after first platform CI

At source `22fe679`, the original macOS CI job reported 21 Host failures at the initial
`PlanAsync` / `RealPath` check, before Git discovery or exchange. The throw establishes
a reparse ancestor in the requested fixture path; its exact location was not reported.
The old factory used `Path.GetTempPath()` directly. Pinned
[.NET Unix path behavior](https://github.com/dotnet/runtime/blob/v10.0.14/src/libraries/System.Private.CoreLib/src/System/IO/Path.Unix.cs)
returns `TMPDIR` as supplied and intentionally does not resolve symlinks in `GetFullPath`.
macOS `/var` is a plausible ancestor alias, but it was not directly observed in that log.
The direct exchange tests did not fail; they bypass the initializer's ancestry guard and
therefore do not establish complete init acceptance.

This repair changes only the test factory/regression and this component document. It
follows the existing in-repository Hooks/Ahp physical-temp setup pattern: resolve every
existing temp-base ancestor before creating an owned GUID directory, including links
within a resolved target path, with a bounded link-resolution loop. Retain that same
physical base for exact direct-child cleanup checks. No production redirect checks or
native ABI are changed, and no process-wide temporary-directory variable is modified.

`FixtureTempAncestorAliasIsResolvedButProductionStillRejectsTheAliasPath` creates an owned
ancestor junction on Windows or symlink on Unix, with its target and child repository
inside owned temporary state. The canonical child must initialize; the same child reached
through the alias must still be refused without changed managed bytes. Child cleanup must
leave the physical base empty, and only the known link is removed nonrecursively.
Before the correction, this controlled Windows case reproduced `RealPath83` / `Plan23`
and exited 1 with 1 failed/0 passed (1.04 seconds), using:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~FixtureTempAncestorAlias --logger "console;verbosity=normal"
```

This is genuine runtime RED with successful owned-link setup, not a compilation/setup
failure or a claim of macOS execution. The affected command listed above, original 78217,
settled exit 0 with 45 passed/0 failed/0 skipped (10.05 seconds). The full Windows Host
command above, original 75616, settled exit 0 with 129 passed/0 failed/0 skipped (11.45
seconds). Both originals are terminal. The five Unix-only bodies returned at their
Windows guards; the owned junction regression and other Windows assertions ran. No
tests were repeated for this final documentation-only outcome update. Production/ABI
files remain byte-identical to `678c6c8`. This two-file correction awaits independent
reviews; corrected macOS/Linux init acceptance still requires actual platform CI.

Tests use owned temporary repositories, a Windows owned junction (removed nonrecursively),
real CLI children, and the actual stdio/HTTP host with a test store. They cover fresh/linked
worktrees, byte/no-op preservation, config conflicts, malformed/duplicate input, bounded
inputs, redirects, ambient Git overrides, cancellation, concurrent edits including the
last publication race, partial recovery, private failure output and cross-session refusal.
No actual repository configuration, Copilot SDK/runtime/model, generated source, global
configuration, reference project or native UI is executed or modified. Unix execution,
native interpolation/harness attachment and full init/restore acceptance are not claimed.

## Windows inherited-access preservation follow-up

After corrected platform CI passed, an actual normal-owner init exposed a distinct Windows
access problem: the replaced AGENTS file retained only one inherited rule instead of the
readable peer files' rule set. Its exact pre-init descriptor was not captured. The earlier
protected/explicit-rule tests did not cover an unprotected target inheriting its access
from the workspace. An owned parent/child fixture reproduced changed inherited access
with the previous publication path (original 47667, exit 1, 1 failed/0 passed, 1.06 seconds):

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~WindowsInheritedTargetAccess --logger "console;verbosity=normal"
```

The pinned [.NET Windows implementation](https://github.com/dotnet/runtime/blob/v10.0.14/src/libraries/System.Private.CoreLib/src/System/IO/FileSystem.Windows.cs)
delegates replacement to Win32. [ReplaceFileW](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-replacefilew)
describes DACL preservation and states that the result has the replacement file's ID.
The inherited-target/private-stage failure is measured here; no undocumented general
inheritance-merging algorithm or exact historical Root descriptor is inferred.

The Windows plan now snapshots and rechecks the same target's access descriptor. It stores
the expected descriptor privately as `<id>.windows-expected-access`; after replacement it
records the observed displaced descriptor as `<id>.replaced.access` **before** protecting
the backup. The capture also runs when a reported native failure created a backup. These
files can contain security identities, stay private/ignored, and are never logged or put
in the public manifest. Null DACLs and changed observed descriptors fail closed. No peer
ACL is cloned and no owner/group/SACL, global permission or Git-trust change is made.

A metadata-only BCL handle with `ReadPermissions | ChangePermissions` and share
`ReadWrite | Delete` is retained on the exclusive publication object. It has no data/delete
access. Empirical fixtures prove compatibility with ReplaceFile's replacement open. After
successful replacement and matching displaced metadata, the original protection flag and
explicit/inherited access rules are restored and verified **through that retained handle**,
including the error path. It never updates `targetPath` after publication. The handle-based
[BCL ACL API](https://github.com/dotnet/runtime/blob/v10.0.14/src/libraries/System.IO.FileSystem.AccessControl/src/System/IO/FileSystemAclExtensions.cs)
persists security to the SafeFileHandle; [SetSecurityInfo](https://learn.microsoft.com/en-us/windows/win32/api/aclapi/nf-aclapi-setsecurityinfo)
identifies the object by handle. Failed capture/restoration/verification remains incomplete,
while backup protection still runs in `finally`. This is not an automatic migration of an
already changed workspace ACL or a reconstruction of an unrecorded historical descriptor.

The handle has a real sharing limitation on this Windows/runtime: `File.Move(overwrite:true)`
is temporarily refused with access/80070005 while it remains open. A controlled same-files,
same-ACL comparison proves Move succeeds without the handle; with it, both source/target
bytes and descriptors survive unchanged; and the exact surviving Move succeeds after the
handle closes. This limitation is library-induced and is not described as mere fixture
noise or universal user-save compatibility. The handle is disposed on every exit, but no
hard wall-clock bound on filesystem/security operations is claimed.

The distinct later-C proof uses editor-style `File.Replace`, which can install a separate
user object during that window. Its bytes and chosen DACL remain untouched by restoration
through the original publisher handle, with and without an injected post-save error.
There is no user-save retry, rename fallback or rollback in production. The interim 7849
run had 48 passed/2 failed because its Move-based fixture did not actually install C;
a fixed phase/category/HResult check then identified access/80070005. Those failures were
not observed C corruption. The corrected editor-style tests passed 4/0/0 (1.67 seconds),
and the causal Move sharing test passed 1/0/0 (0.91 seconds).

Original 98244 affected tests passed 50/0/0 (10.96 seconds), and original 38056 full Host
passed 134/0/0 (11.30 seconds), before Root requested the additional causal Move comparison.
Final checks including that new comparison used the same commands above with
`--no-build --no-restore`: affected original 37207 settled exit 0 with 51 passed/0 failed/
0 skipped (10.95 seconds); full Host original 32526 settled exit 0 with 135 passed/0 failed/
0 skipped (11.35 seconds). Both are terminal. The five Unix-only bodies returned at their
Windows guards; no new Unix execution is claimed. No tests were repeated for the final
documentation-only result update. This three-file candidate still requires independent
reviews and integrated acceptance. No
actual Root file/ACL, SDK/model/runtime, user profile or native UI was changed by the owner.

### Raw observation precedes null-DACL validation

The final design recheck of `89678a3` found one recovery gap: its displaced read rejected
a null DACL before writing the observed descriptor. A late user change could therefore be
privately hardened without retaining that actual metadata. `WindowsLateNullDaclIsRetainedRawBeforeRejectionAndBackupHardening`
reproduced it on one owned temporary file: successful controlled null injection followed
by missing `.replaced.access` (exit 1, 1 failed/0 passed, 1.07 seconds), using the project/
Release/`--no-restore`/console-normal command with `--filter FullyQualifiedName~WindowsLateNullDacl`.

Raw displaced bytes are now captured and flushed privately first, independently of
supported-descriptor validation. A null DACL still rejects planning/rechecks and explicitly
cannot enter the publisher-restoration predicate. The test proves original A, immutable
desired bytes, actual B and actual-null access metadata remain available; backup access
is private, initialization is incomplete, and later targets/callbacks are not advanced.
The test alone simulates the unsupported user change; production never sets a null DACL.
Unix publication and all earlier sharing/identity boundaries remain unchanged.

Affected original 54898 settled exit 0 with 52 passed/0 failed/0 skipped (11.12 seconds).
Full Host original 99325 settled exit 0 with 136 passed/0 failed/0 skipped (11.44 seconds),
using the full Release/`--no-restore`/console-normal command above. It includes the final
closed-message assertions that avoid dumping descriptor values. Both originals are
terminal; no tests were repeated for this documentation-only result update. No actual
Root ACL or other files were changed, and the five Unix-only bodies still return on Windows.

## Initial Windows runner comparison diagnostics (historical, no policy change)

Original Windows CI job `133696634301` at `7c539ed` retained 12 Host failures before the
post-replacement callback. Selected log inspection found no descriptor-shape diagnostics;
it does not establish whether the difference is control flags, generic-mask mapping,
inheritance, ACE content or something else. A later-C fixture whose callback was never
reached is not evidence that C was overwritten. Production comparison, restoration,
concurrent-change refusal and private recovery remain byte-identical in this diagnostic slice.

`WindowsAccessDiagnosticsTests.DefaultInheritedInitReportsOnlyFixedComparisonFactsOnFailure`
creates one ordinary default-inherited target and calls real Plan/Apply. On failure it
reads this owned fixture's already-private expected/displaced descriptor snapshots before
normal cleanup, then emits a fixed JSON summary: availability/failure enums, null/protection
facts, control flags, ACL revisions/counts/inherited counts, ordered type/flags/SID/mask
equality, diagnostic file-generic-mask equality, supported-shape and other-payload equality.
Unknown/missing/unsupported facts remain unavailable/null. No SID, SDDL, GUID, mask/opaque
payload, private path or raw exception is serialized. Inputs are bounded to 64 KiB and 64
ACEs per descriptor. Raw buffers remain private during classification; ordinary fixture
cleanup still removes them, with no raw artifact upload or durable CI-audit claim.

The mapping comparison follows the public Windows
[generic access-right model](https://learn.microsoft.com/en-us/windows/win32/secauthz/generic-access-rights)
and [FILE_GENERIC definitions](https://github.com/microsoft/win32metadata/blob/main/generation/WinSDK/RecompiledIdlHeaders/um/winnt.h).
It is diagnostic only: it neither normalizes the production comparison nor proves effective
access or a server root cause. ACE order/flags, deny types, SIDs and object/opaque metadata
are not discarded. Pure control/generic/SID/deny cases and missing/invalid/privacy cases
exercise the classifier without granting filesystem authority.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~WindowsAccessDiagnosticsTests --logger "console;verbosity=normal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --logger "console;verbosity=normal"
```

Affected original 24439 settled exit 0 with 6 passed/0 failed/0 skipped (1.12 seconds).
The default-inherited native case passes on this Windows machine, so it does not reproduce
the server failure. Full Host original 73020 settled exit 0 with 142 passed/0 failed/
0 skipped (11.67 seconds), including snapshot-read error shielding added after the
focused run. Both original processes are terminal; no tests were repeated for the final
documentation-only result update. The five Unix-only bodies still return on Windows;
the new diagnostic cases are Windows-only and return on other platforms.
Production must remain unchanged until a reviewed changed-source CI run supplies actual
runner facts; neither a normalization nor a Windows acceptance claim is made here.

## Final handle-setter conversion and additional runner facts (8db0736 stage)

This records the preceding candidate. Its strict backup policy and pending flag evidence
are superseded only by the bounded backup-admission section below; the final-setter policy remains unchanged.

Changed-source CI `43984561184`, Windows job `133709255160`, stopped at the early diagnostic
with 5 passed/1 failed; the complete Windows suite did not run. The default-inherited case
reported equal control 32772, non-null/unprotected revision-2 DACLs with three ACEs, and an
inherited count of 3 before replacement versus 1 in the backup. Ordered types, SIDs, raw
masks and other payload matched, while flags differed. This alone does not establish which
flag bits changed. The original Linux/macOS jobs each passed 1386/0/0; that is separate from
Windows acceptance and this new candidate.

Three bounded local observations used the same controlled case and exact command:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~ControlledLegacyInheritedShape --logger "console;verbosity=detailed"
```

All were direct terminal results, with no yielded session handle. Each failed one test,
exit 1: output chunk `f954c2` (1.2449 seconds), `bb50be` (1.0300 seconds), then `a131b1`
(0.9871 seconds). All backups retained inherited count 3, so none reproduced the server's
3-to-1 backup transition. The first used a synthetic legacy descriptor; the second aligned
its parent but still differed in final ordered SIDs. The third copied the actual inherited
parent order before clearing only the legacy marker. It isolated a final setter RED:
control 32772 became 33796, adding only `DiscretionaryAclAutoInherited` (0x0400), with exact
ordered DACL bytes. This distinct observed conversion is not evidence for a backup allowance.

Microsoft documents that [SetSecurityInfo imposes the current inheritance model and marks
converted descriptors AutoInherited](https://learn.microsoft.com/en-us/windows/win32/secauthz/automatic-propagation-of-inheritable-aces);
the [control definition](https://learn.microsoft.com/en-us/windows/win32/secauthz/security-descriptor-control)
identifies that bit as 0x0400. Final publisher verification now accepts the existing exact
case, or only an unprotected, non-null legacy DACL gaining that one marker, with all other
control bits and the full serialized raw DACL (revision and ordered ACE bytes) unchanged.
Required-inheritance/protected inputs cannot use this fallback; reverse/removal and any
other control, flag, SID, mask, order, deny, object or opaque-data difference reject. This
is access-only setter verification, not general effective-access equivalence. It changes
neither owner/group/SACL nor the OS marker to force equality.

The same-object handle, displaced raw descriptor capture/privacy, null guard, later installed
editor-style C isolation, and measured Move sharing limitation remain unchanged. Two real
marker-change tests show the final-only allowance cannot authorize a concurrent change at
preflight or backup admission. The shared `SameWindowsAccess` implementation and its original
call sites remain strict. No current target-path setter or rollback is added.

Runner diagnostics additionally report fixed `OtherFlagBitsEqual`,
`OnlyInheritedFlagDifferences`, `LostInheritedCount` and `AddedInheritedCount`. Equal-count
ordered ACE pairs are required; unavailable comparisons stay null. These diagnostics grant
nothing, preserve raw snapshots privately, and print no descriptor/SID/opaque value. Synthetic
lost/added/other/unchanged cases verify the distinction. An initial 31-case green used synthetic
descriptor literals in theory display names; final tests use closed case names instead, so no
descriptor text appears in those names. No actual descriptor was printed in that initial run.
That initial scoped green used the WindowsAccessDiagnosticsTests filter/Release/`--no-restore`/
console-normal command above: direct terminal chunk `4fee32`, exit 0, 31/0/0 in 1.7588 seconds.

Final affected and full checks use:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~WorkspaceInitializationTests|FullyQualifiedName~WindowsAccessDiagnosticsTests" --logger "console;verbosity=normal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore --logger "console;verbosity=normal"
```

Affected original `91578` settled exit 0 with 82 passed/0 failed/0 skipped (11.0857 seconds).
Full Host original `24866` settled exit 0 with 167 passed/0 failed/0 skipped (11.1763 seconds).
Both original tasks are terminal; no test was repeated for this documentation-only result update.
This includes the real legacy RED-to-green, negative matrix, inherited/protected/private
recovery, installed-C and Move-limit assertions. Five Unix-only bodies returned at Windows
guards, so their reported passes are not Unix execution evidence. New Windows-only bodies
likewise return on other platforms. The server flag delta remains strict and pending the
next reviewed changed-source diagnostic CI; no Windows server/full B7 acceptance is claimed.
No Root file/ACL, SDK/model/runtime, user profile or native UI was changed by the owner.
The exact three-file candidate still requires independent correctness/design rechecks.

## Measured inherited-marker loss at displaced-backup admission

Changed-source CI `43987928758` at `2d4a530`, Windows job `133720794538`, settled with
30 passed/1 failed/0 skipped in 2.8404 seconds in the targeted 31-case step. Only the default
inherited case failed; full Windows tests were skipped. Both controls were 32772, DACLs
non-null/unprotected, revision 2/count 3, inherited count 3-to-1. The new diagnostics reported
`OtherFlagBitsEqual=true`, `OnlyInheritedFlagDifferences=true`, `LostInheritedCount=2` and
`AddedInheritedCount=0`. Ordered types/SIDs/raw rights/other payload were equal. This is actual
native evidence of only two lost Inherited markers; it does not establish the internal cause.
The same original macOS/Linux jobs each passed 1411/0/0 including Host167; that is not acceptance
of this correction on the Windows runner.

Only backup admission changes. Both expected/observed DACLs must be non-null. Exact control
and serialized raw ACL equality admit the unchanged case, including exact protected/current
descriptors. The fallback requires equal legacy/unprotected controls, with no AutoInherited
or AutoInheritRequired bits, equal ACL revision/count, at least one lost Inherited marker
and no gained marker. It clears only each actually lost expected marker in an independent
parsed comparison copy, then compares all ordered raw ACL bytes. Other flags, order, type,
SID, raw rights, deny, callback, object and opaque data remain exact; no sorting or generic
rights mapping participates. Original expected/observed buffers remain byte-for-byte unchanged.
The purpose-specific raw comparison is conservatively stricter than SDDL for representations
that SDDL cannot fully express. Shared preflight/recheck `SameWindowsAccess` is unchanged;
the final handle-setter predicate is unchanged apart from its explanatory backup-policy comment.

There is an irreducible race limit: a user change after the exact precheck that only loses
the same inherited markers can be indistinguishable from the measured native transition.
Such a change can be admitted, and the planned access policy restored to this publisher
through its original handle. The actual displaced raw policy remains privately retained,
but live preservation of that late marker-only intent is not promised. This is not an atomic
ACL compare-and-swap, proof that all metadata conflicts are detected, or general effective-access/
future-inheritance equivalence. Material ACL changes still reject. No target-path ACL setter,
rollback over newer C, raw-buffer mutation, null restoration or global flag normalization is added.

The controlled policy RED used:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~BackupAdmissionAcceptsTheObservedTwoLostInheritedMarkers --logger "console;verbosity=normal"
```

Direct terminal chunk `c57386` (no yielded handle): exit 1, one failed/zero passed in 0.7165
seconds, `observed_loss_only_backup_rejected`. This recreates the policy rejection using
controlled descriptor data; native server reproduction remains the CI evidence above.

An initial additional preflight fixture attempted a local user-save marker-only shape.
The command below with the old `AnInheritedMarkerLossBeforePreflight` name settled direct
chunk `b06ec0`: exit 1, 26 passed/1 failed in 0.9649 seconds, `controlled_loss_shape_unavailable`.
That is fixture-shape failure, not a second product RED. The corrected test supplies a controlled
prior access snapshot to the real filesystem preflight comparison and proves rejection/no
managed writes/current bytes+access unchanged. Existing real concurrent access, late-null,
private recovery and installed-C/error tests remain in the affected/full checks.

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~BackupAdmission|FullyQualifiedName~ControlledPlannedInheritedMarkerLoss" --logger "console;verbosity=normal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore --filter "FullyQualifiedName~WorkspaceInitializationTests|FullyQualifiedName~WindowsAccessDiagnosticsTests" --logger "console;verbosity=normal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore --logger "console;verbosity=normal"
```

Policy direct terminal chunk `2da215`: exit 0, 27 passed/0 failed/0 skipped, 0.9009 seconds.
It covers loss-only/exact cases, balanced loss+gain, every other flag/control, protection,
AI/AR, null, revision/count/order, SID/raw rights/generic-only/type/object/callback/opaque
changes and input-buffer immutability. Affected original `43239` settled exit 0 with
109 passed/0 failed/0 skipped in 10.9969 seconds. Full Host original `1874` settled exit 0
with 194 passed/0 failed/0 skipped in 11.5987 seconds. Both original processes are terminal;
no check was repeated for this documentation-only result update. Five Unix-only bodies still return at the
Windows guards; no new Unix execution is claimed. Actual runner acceptance and full B7
remain open pending independent source rechecks and changed-source CI. No Root file/ACL,
SDK/model/runtime, user profile or native UI was changed by the owner.

## Shared Git discovery and Core-based Host callers

This bounded B7 integration uses the separately reviewed source and transaction Core prepared
by Root at `c7e9fd5`. Host adds one acyclic project reference to Store.Relate and calls its public
read-only `GitWorkspaceDiscovery.DiscoverAsync` from `WorkspaceInitialization.PlanAsync`.
The duplicate Host repository/common-directory/linked-worktree validator and Git subprocess
implementation are removed. A typed discovery conflict is translated to the existing fixed
`initialization_conflict` input error. The shared implementation retains actual checkout/home
binding, forward/common/back-pointer validation, physical-path checks, bounded original Git
task joins, disabled ambient Git configuration and branch validation. Init still performs no
store open, reconciliation, session binding or model call. Its target bytes, writer-sidecar
ignore, configured_unbound response, static four-tool handoff and publication/ACL/race policies
are unchanged.

The real Host checkpoint-loop caller now creates a fresh owned fixture Git repository using
the existing test factory's fixed `git init --template=` and disabled ambient configuration.
It asserts that shared discovery selects exactly that fixture as both checkout and home,
rather than inheriting the enclosing real repository. Private fixture stores/readbacks live
under its ignored `.relate`; original owners close before the fixture cleanup runs. An explicit
`SharedMindSourceBinding` and real empty-baseline reconciliation pin the source before the
scripted HTTP/MCP loop. The first rules still come from actual tool proposals; metadata and
source registration create no approved rules. All prior exact-word, successful-export, control,
measured-check, stale-holder, provenance, canonical receipt and helper-retry assertions remain.

A new real Host test obstructs the owned `.relate/mind-exports` directory with a regular file.
The valid pinned binary and source reach actual publication I/O failure after the composer
approval commits. It requires Pending export, the exact Unicode/CRLF/outer-space sentence,
unchanged obstruction and installed approved head. Removing only that test obstruction lets
the same source-bound original intent recover to Succeeded without new canonical events or a
changed receipt. Composer retry returns the same approval. No invalid binary, bypassed source
guard, file-candidate approval or synthetic receipt is used to manufacture this boundary.

### Verification and limits

Durable TRX, console logs and exit-code files are retained in this worktree's ignored
`.relate/host-core-adaptation`. The existing real-loop test first reproduced the integration
failure as original `89695`: exit1,0passed/1failed, at the verified-source startup guard. Its
TRX run duration was1.8712s. This is caller adaptation to the new fail-closed precondition;
the Store guard was not weakened.

Adding the project reference required restore. The first affected command's implicit restore
and then an explicit private-config restore both failed to read the sandbox-inaccessible
normal NuGet configuration, before compilation/tests. Those setup failures are retained and
are not behavioral REDs. The same explicit restore ran with normal owner access and succeeded
(`5782ff`); no package version, user configuration or tracked NuGet setting changed. The
temporary configuration is ignored. Subsequent test commands use the restored assets:

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore -p:UsedAvaloniaProducts= --filter "FullyQualifiedName~RealLedgerFlowTests|FullyQualifiedName~WorkspaceInitializationTests|FullyQualifiedName~WindowsAccessDiagnosticsTests" --logger "trx;LogFileName=host-core-affected-v2.trx" --results-directory .relate/host-core-adaptation --logger "console;verbosity=minimal"
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-build --no-restore --logger "trx;LogFileName=host-core-full.trx" --results-directory .relate/host-core-adaptation --logger "console;verbosity=minimal"
```

Affected original `82297` settled exit0:114passed/0failed/0skipped,16.0924s between TRX run
timestamps. Full Host original `58027` settled exit0:209passed/0failed/0skipped,16.4018s between
TRX timestamps. Each command ran once after the required restore, and saved TRX counters agree
with the terminal output and saved exit0. The Avalonia property suppresses build telemetry for
the existing App test dependency; it changes no runtime or test assertion. Five Unix-only
initialization bodies still return at their Windows guards; actual Unix execution is not claimed.

Protected schema, Store/Contracts source and tests, App and Root configuration remain untouched
by this Host-only increment. Root owns schema/Main integration. Full R7 publication checkpoints,
None/file-candidate approval, caller startup beyond these tests, stable App/clone acceptance,
full solution/replay and changed-source platform CI remain separate. This is not full B7.
No actual Root init/store/ACL, native Copilot SDK/session/auth/model, generated model source, native UI or reference
project was read, executed or changed. The real I/O/process tests use controlled fixture data.

## Clone initializer failure diagnostics (diagnostic candidate)

17 November2026. Base `740ac9dc45a5ef1380d175620d250127b723373b`, preserving the old clean
Host branch at `cc6edf18`. Original CI44097583475/Windows134088694233 fails the new clone
journey at RealLedgerFlowTests122, before clone/Store/MCP. The stack identifies
ReplaceWindowsAsync214: File.Replace has returned, the actual raw displaced access snapshot
has been captured at208–209, and backup admission rejects before the AfterReplace callback
or retained-publisher restoration221–227. Private backup protection still runs in finally.
The installed file may already contain the desired bytes; this is not a before-write rejection.

The source fixture makes target1 (`.mind/.gitignore`) the likely existing-file replacement:
its home `.relate/.gitignore` already contains `*`, its shared-mind ignore has the legacy two
lines, and AGENTS/CLAUDE/MCP files are absent. This is source-supported inference; the original
runner target and descriptor facts were not recorded and the fixture was disposed. Existing
default-inherited diagnostics read only target2 and cannot resolve this new failure. The
observed runner cause remains unknown; the publisher's separate AutoInherited setter rule is
not evidence for any new backup allowance.

This three-path test-only slice wraps only the clone journey's real initializer. On Windows
failure, before Repository disposal, it reports actual availability/comparison facts for all
target IDs0–4 using the existing bounded classifier. The new RawAclBytesEqual Boolean compares
the entire serialized ACL; controls, revisions/counts, inherited deltas and ordered equality
remain separate facts. No diagnostic comparison grants initialization authority.

Only existing expected/raw-displaced access buffers of at most64KiB are copied byte-for-byte
with create-new files into a fresh protected current-user-only leaf under this checkout's
ignored `.relate/host-init-diagnostics`. The diagnostic derives that root from the test checkout,
not a caller-selected archive path. Owned fixture/recovery ancestry, GUID recovery scope and
nested reparsepoints are checked before reads. Original raw buffers remain unchanged; raw
buffers are never uploaded or printed. Console output contains only fixed JSON property names,
numeric target IDs, closed availability values, flags/counts and equality/delta facts. It contains
no descriptor/SDDL/SID/path/token/words or raw exception. If evidence capture fails, a fixed
`owned-initialization-diagnostics-unavailable` label is emitted; output failure is also shielded,
and a bare throw retains the original initializer exception.

Controlled tests cover all target IDs, invalid/oversized/missing buffers, private archive/file
access and byte identity, nested recovery redirection, privacy and original exception shielding.
They supply only owned synthetic descriptors/fixtures and do not claim a native reproduction
of the runner failure. Existing native inherited/protected/null/concurrent/installed-C tests and
both production access comparators are unchanged. No production/API/contract/CI/environment,
global/profile ACL, native UI, SDK/model or reference-project change belongs to this slice.

Source editing and read-only `git diff --check` ran. Proposed serialized runtime:
Release/normal-owner/no-restore targeted
`WindowsAccessDiagnosticsTests|CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient`
with unique logs/TRX/exit and pre/post hashes, retaining its original process through terminal.
A local green would qualify the diagnostic tests, not establish the CI cause or a production
fix. Both independent reviews and changed-source platform evidence remain required. Root owns
the separate reviewed CI step-budget adjustment and shared integration.

Original diagnostic v1, session37042, terminates exit1 during compilation before test discovery
or TRX creation. CA1416 requires a Windows check inside the new Record.Exception callback even
though its containing test already returns on other platforms. All four pre/post source hashes
agree; log/exit/source snapshots remain in ignored `.relate/host-clone-init-diagnostics-v1`.
The test-only correction adds the same explicit callback Windows guard used by existing race
tests. No diagnostic/production predicate changes and no test/product RED or executed count
is inferred. Corrected-source compilation and runtime were pending Root's serialized grant at
that checkpoint.

Original diagnostic v2, session69287, compiles and terminates exit1:63executed/62passed/1failed/
0skipped in25.4744seconds. The actual clone journey passes locally in24seconds; this does not
reproduce or explain the CI admission failure. All existing comparator/native/default cases and
the new nested-redirect/diagnostic-output/original-exception shielding cases pass. One new
controlled archive fixture incorrectly expects Invalid from an invalid expected buffer with a
missing observed partner. The existing classifier intentionally returns Missing when either
partner is unavailable. The correction supplies the invalid observed partner as well and
checks its private byte-exact archive; it changes no Missing precedence, diagnostic predicate,
production guard or other assertion. Saved TRX/exit and all four unchanged pre/post hashes
agree; exact v2 source/log/artifacts remain under `.relate/host-clone-init-diagnostics-v2`.
This is a test-fixture failure, not a product RED. Corrected v3 runtime was then unrun.

### Corrected focused diagnostic verification

```powershell
dotnet test tests/Constellate.Mind.Host.Tests/Constellate.Mind.Host.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~WindowsAccessDiagnosticsTests|FullyQualifiedName~CleanGitCloneRestoresPublishedWordsAsImportedHistoryForAFreshMcpClient' --logger 'console;verbosity=normal' --logger 'trx;LogFileName=host-clone-init-diagnostics-v3.trx' --results-directory .relate/host-clone-init-diagnostics-v3
```

Original normal-owner v3, session63832, terminates exit0:63executed/63passed/0failed/0skipped in
21.8990seconds. Saved TRX counters, all63individual outcomes, console summary and exit-code.txt
agree. The actual clone journey passes in21seconds. New archive/privacy/bounds/byte-identity
and nested-redirect cases pass, as do both diagnostic/output-failure shielding cases. Existing
backup matrix25, final-setter matrix18, flag-delta4, classifier4, concurrent setter2 and remaining
native/default/legacy/preflight/privacy cases all pass. These are Windows assertions; no new
Unix body execution is claimed by this local run.

All four pre/post hashes agree. Frozen C# hashes exercised by v3:

- `RealLedgerFlowTests.cs`: `351ACCD8C9E2733A1A4300CE1C339C2A0AF94BA4F4A72BE9014FE000F26CB6D8`
- `WindowsAccessDiagnosticsTests.cs`: `1CB7A8262579043595629BE587EB5F4E352375C1460F539A95859982A92A577C`
- Unchanged production `WorkspaceInitialization.cs`: `837F281FE7B994E60424A651E2B088AED964C26AF59432C9D134686E540B883E`

Unique v1/v2/v3 logs, exit files, TRX when tests ran, four pre/post hashes and before-source
snapshots remain ignored under `.relate/host-clone-init-diagnostics-v*`. The v3 directory also
contains the decoded individual-outcomes.json; no raw security buffer was printed/uploaded.
Only this component evidence note changes after v3. Read-only diff checks pass. Both final
implementation reviews, full Host, shared integration and changed-source platform results remain
required. No additional test run is claimed for this note-only update. Local clone success
does not establish the CI descriptor delta, root cause or a guard fix; production admission,
restoration and publisher-handle safety remain unchanged.

### Refused Windows publication: private final containment

The nested-target investigation adds the clone's exact legacy `.mind/.gitignore` shape under
temporary and repository-local ancestry, with default and controlled legacy inheritance. It
checks the three exact ignore lines, unchanged unrelated notes, idempotence, original/displaced
bytes and paired private access snapshots. Four shapes pass in the first native run.

Two controlled late-policy changes initially fail a NEW stronger assertion that the installed
publisher must retain the concurrent target's policy on refusal. That was beyond the documented
incomplete-prefix guarantee. Fixed comparison facts show native replacement already changed the
publisher policy. These REDs are retained; they do not reproduce the old hosted counterexample.
Review rejects copying the newer policy onto our content: a newer `.mcp.json` may remove private
data before granting broader access. Combining those different versions would be unsafe.

The chosen final-state contract is conservative. When admission fails or replacement/evidence
capture throws, the retained publisher object is restricted to a protected current-user-only
DACL. If replacement installed it, desired bytes can remain installed privately as an incomplete
prefix. The actual displaced bytes/raw policy and original/desired evidence remain private;
later targets stop. Successful admission still restores and verifies against the ORIGINAL
planned policy, with the unchanged comparator. The shared private-policy helper also protects
the displaced backup. Cleanup acts through the retained publisher handle, never a later user's
replacement path. A setter/verification failure throws and does not prove containment.

This does not promise uninterrupted confidentiality during native `File.Replace`: Windows can
merge the target policy before post-replacement checks. Rechecks are not an atomic bytes/policy
compare-exchange, and no power-loss, hostile-filesystem or all-or-nothing guarantee is added.

Initial v1:68executed/66passed/2failed; narrowed fixed-facts v2:2executed/2failed. v3 runs122
initializer/diagnostic cases:121passed/1failed because its new null-DACL fixture calls the
production null-rejecting reader before native publication. The corrected fixture captures raw
BCL access bytes, preserving the production guard. v4:122passed/0failed/0skipped, exit0;
all30 pre/post Host hashes agree. Both new changed-content MCP cases and the existing later-C
replacement cases pass. Artifacts, source snapshots, original exits and TRX remain ignored in
`.relate/host-nested-init-v1` through `v4`. v4 source subsequently receives a review correction
to retain the original admitted-policy verification operand. Full Host verification and final
independent reviews of that corrected source remain pending. No current Unix/body execution,
whole B7 acceptance, original hosted cause, real credentials, model or native UI is claimed.

### Native Windows legacy-backup preservation (24 November candidate)

A controlled legacy checkout reproduces File.Replace changing the displaced object's raw
inherited access entries when its backup is created directly in the private recovery root.
The publisher's retained-handle restoration is a separate boundary and already preserves
object identity. The candidate creates a fresh private-effective inheritance carrier from
the checked original parent for each native backup. Its inherited-only rules reach the
backup without granting other accounts effective access to the carrier itself. Raw native
readback verifies the derived carrier; source and actual displaced comparisons stay strict.

The actual displaced descriptor is captured privately before containment. The same backup
object is then protected and retained in the established root recovery slot. Existing
original/desired/manifest names and incomplete-prefix behavior remain unchanged. If snapshot
capture or final retention also fails, the original native/callback error remains primary;
fixed cleanup facts record secondary failures and any unretained actual backup stays private
inside its carrier. Publisher restoration/containment remains through its original handle,
so later user replacements are not rewritten through their path. Final independent reviews
and complete clean qualification remain required; focused and affected evidence is in
[the repair record](../../docs/reviews/2026-11-24-windows-access-repair.md).

Complete native Host component now passes379/0/0, exit0; affected125/0 and primary-error/containment regressions pass. Both source reviews have no required findings; clean full qualification remains pending. See the repair record for exact commands, hashes and preserved RED evidence.

25November follow-up: owned metadata carriers use explicit native drive/UNC spelling and READ_CONTROL/GetSecurityInfo raw readback, preserving stored legacy Inherited flags. Public publisher-handle restoration and admission/recovery comparers stay unchanged. Current affectedHost125/0 and completeHost379/0 pass. See docs/reviews/2026-11-25-windows-native-paths.md; clean full requalification remains required.
