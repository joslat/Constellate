# Trusted local shared-mind source: first infrastructure cohort

This is the Store-owned source discovery/materialization seam for the accepted B7 restoration
contract. It is not full B7, migration, import, composer or publication acceptance. The separate
Root-owned schema2 commit is `07dc0df9382ec0acd846f49e85615e773dde9b28`; transaction/runtime work
is outside this narrow source cohort and remains uncommitted while this seam is reviewed.

## Public API and boundary

```csharp
Task<GitWorkspaceLocation> GitWorkspaceDiscovery.DiscoverAsync(string directory, CancellationToken ct = default);
Task<SharedMindSourceBinding> SharedMindSourceBinding.OpenAsync(
    string workspace, string checkout, string privateDirectory, string relateBinary,
    MindSourceIdentity? pinned = null, CancellationToken ct = default);
Task<MindSnapshot> SharedMindSourceBinding.CaptureAsync(CancellationToken ct = default);
```

The binding's `Identity` is typed metadata; `MindDirectory` is trusted local configuration,
excluded from JSON and safe `ToString` output. No data field registers authority. The later
store integration must compare any pinned identity with its original durable source before
import/recovery; a caller-supplied pin alone is not historical import permission.

Discovery validates an ordinary `.git` directory or both directions of a linked-worktree
administrative binding. It rejects path/reparse redirects and unsupported Git layouts. Read-only
Git subprocesses use structured arguments, disable ambient Git/global/system overrides and
fsmonitor, have bounded reads/deadlines, and retain/join their original process and output tasks.
Source identity distinguishes repository/common directory and worktree/branch; a linked checkout
does not become another home store. Baseline commit/tree absence is explicit: only successful
Git operations can establish unborn HEAD or a commit without the selected `.mind` subtree.
Pinned Git objects are read locally, with no fetch, reset, hooks, repository code or reference run.

Baseline Git blobs and working files share the cumulative8MiB/4096-file budget. Graph records
are additionally bounded/validated through the shared pure validator (10,000 nodes/20,000 edges,
existing identifier/text limits, closed topology, duplicate/ownership/cycle/scope checks).
Git symlink/submodule blobs, physical reparse paths, escapes, portable path aliases, malformed
UTF-8 and unsupported source files reject before import. Iterative history traversal avoids a
call-stack limit on a permitted deep history. This cohort does not grant store mutation.

The source digest is domain-separated and frames the file count, each UTF-8 path length and
each content length as fixed-width little-endian integers before their bytes, in ordinal path
order. File boundaries cannot be supplied by content, including a valid UTF-8 NUL in a config
file. The empty file set uses this same framing. Individual note hashes remain hashes of their
exact bytes. Source timestamps require an explicit numeric offset or `Z` and at most seven
fractional-second digits; unsupported or malformed values produce a fixed typed input error,
without including source text or an inner parse exception. No local offset or rounded instant
is inferred.

## Pinned reader adaptation and exact preservation

The verified Relate1.0.1 binary cannot open a sidecar-free Markdown copy with `--read-only`:
the actual native error was that an existing database is required. Initializing an already
populated private copy was also rejected by the byte guard: the pin reordered a synthetic
Decision note and added a final newline to a synthetic Revision note. Neither result is
described as a successful import or silently normalized.

The separately accepted R3 adapter initializes an EMPTY positively owned private engine with
fixed `RETURN 1 AS initialized`, explicit Markdown format and `Revision=text;Interaction=text`.
After that original child settles, it installs protected source copies and runs fixed read-only
node/relationship queries. Every actual node/config byte and allowed file set is compared after
the query. Unexpected additions or changes fail closed. Original Git/working `.mind` is never
opened by the engine or modified. Only this owned scratch child is cleaned up; no old run is adopted.

Exact engine exceptions are root `.cypherlite/`, `.cypherlite.lock`, `.cypherlite.writer`;
`index.md`/`log.md` are reserved derived basenames at any level. A nested directory merely
named `.cypherlite` does not hide unsupported input. These are the pinned codec's known
metadata/views, not a general Markdown exclusion. See the primary
[Markdown codec ADR](https://github.com/relatedb/relate/blob/v1.0.1/docs/adr/0406-markdown-vault-snapshot-codec.md).

The [body-property ADR](https://github.com/relatedb/relate/blob/v1.0.1/docs/adr/0460-markdown-body-properties.md)
defines exporter-compatible values: outer-whitespace text remains in frontmatter rather than
an unrepresentable bare body. A synthetic bare-body experiment was correctly not accepted as
an exact value test. The successful separate compatibility fixture used the actual pinned
producer, then empty-engine-first read-only loading: both outer-whitespace/Unicode/CRLF and
representable-body values, HEAD/history, four protected node/config files and original child
joins were verified (direct terminal `920438`, exit0,1.3414s). This did not by itself prove the
public source loader. An early handwritten YAML fixture also used invalid UTF-16 surrogate
escapes; the test emitter now uses YAML scalar escapes. Production has no YAML parser, text
trimming, inferred identity, stringified-result fallback or source rewrite.

## Cohort verification and remaining work

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter FullyQualifiedName~SharedMindSourceTests --logger "console;verbosity=normal"
```

The cohort resolves the existing pinned binary without opening a ledger/server. It covers
verified absence/pinning, actual native baseline-versus-working exact values and source-byte
protection, linked-worktree binding, unsupported/invalid UTF-8 preservation, exact root-engine
scope, and a cumulative baseline+working size rejection before private engine creation.
An initial five-case original `98396` passed5/0/0 in14.2211s before the final cumulative-bound
case and typed malformed-UTF8 assertion were added. Final terminal evidence follows below.

Final original `54078` settled exit0 with6passed/0failed/0skipped in15.3207 seconds. The
preceding original `59495` passed the same6cases in15.1308 seconds before the cleanup guard.
The only intervening code change adds refusal of a redirected fixture cleanup root. All
source tests run independently of ledger/server startup. Source/transaction WIP compiled in
the same project is not exercised or accepted by this filter. No tests are repeated for
documentation-only evidence updates.

The source-review correction adds one actual-file-set digest collision regression and three
timestamp cases (malformed private marker, missing offset, unsupported fractional precision).
Before the correction, the following original command failed all four cases, exit1,
12.9471 seconds, session `53638`:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore --filter "FullyQualifiedName~DigestFramesTheFileSet|FullyQualifiedName~InvalidTimestampsReject" --logger "console;verbosity=normal"
```

An earlier span-across-await compilation error ran no tests and is not a behavioural RED.
After the correction, the full source-cohort command above ran once as original `34195`.
The three timestamp cases were observed passing. Its final output was context-truncated;
the completed handle is unavailable and no durable result logger was configured, so final
counts, exit status and duration are not claimed. The unchanged command was not restarted
to replace that missing evidence. An independent review check remains necessary. The four
unrelated transaction WIP files were preserved byte-for-byte during this repair.

The earlier lifecycle/schema REDs (two failures, direct terminal `06473e`,3.3017s) and later
two-case schema/empty-read green (`c77766`,3.4137s) belong to separate transaction WIP, not this
source freeze. No full Store/solution, platform CI, stable App reopen, actual clone-to-MCP,
sessionless approval, source-bound publication, SDK/model or UI acceptance is claimed here.
All failures and compatibility experiments used owned synthetic repositories/copies; no actual
Root `.mind`, user configuration or reference project was modified or executed.
