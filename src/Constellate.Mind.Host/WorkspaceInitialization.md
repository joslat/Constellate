# B7 first source slice: configured, unbound workspaces

This component creates filesystem/configuration only. It opens no Relate store, creates no
credential, grant, session, rule or approval, and launches no agent. A configuration entry is
neither attachment nor a delivery. Full B7 remains open: operational `.mind` restoration,
stable existing-workspace App startup, C9 production hooks and actual harness attachment
still require their separate implementation and evidence.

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
A bounded manifest records target ids and expected/desired full SHA-256 values, not paths
or configuration values. Original/desired bytes are flushed before managed publication.

Every target is rechecked immediately before publication. Missing files use exclusive
`CreateNew` and flush; concurrent user creation is never overwritten. This is bounded
creation, not an atomic multi-file transaction or atomic visibility of a newly created
file during an interrupted write. Existing files use `File.Replace` with a unique retained
backup of the **actual displaced bytes**. The backup is compared against the planned
original. Publication consumes a separately created/flushed `.publish` file; `.desired`
remains immutable recovery evidence even after replacement. A final check-to-replace race therefore reports conflict and preserves the
displaced user version rather than silently losing it. No automatic rollback can overwrite
a still newer edit. Windows displaced files retain their original DACL when renamed;
the backup is explicitly restricted to the current user in `finally`, including when
replacement reports an error after creating a backup. The target's own access rules are
not changed by this backup protection. Unix backups are explicitly mode 0600. If backup
protection itself fails, initialization fails and privacy of that retained backup is
unconfirmed; no private-retention success is claimed. Original bytes are not deleted.
See [Windows file-security semantics](https://learn.microsoft.com/en-us/windows/win32/fileio/file-security-and-access-rights).
Unsupported/cross-volume replacement fails closed without copy/delete
fallback. Parent-directory substitution by an adversarial concurrent process is outside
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
This six-path source candidate awaits both final rechecks; B7 is not complete.

Tests use owned temporary repositories, a Windows owned junction (removed nonrecursively),
real CLI children, and the actual stdio/HTTP host with a test store. They cover fresh/linked
worktrees, byte/no-op preservation, config conflicts, malformed/duplicate input, bounded
inputs, redirects, ambient Git overrides, cancellation, concurrent edits including the
last publication race, partial recovery, private failure output and cross-session refusal.
No actual repository configuration, Copilot SDK/runtime/model, generated source, global
configuration, reference project or native UI is executed or modified. Unix execution,
native interpolation/harness attachment and full init/restore acceptance are not claimed.
