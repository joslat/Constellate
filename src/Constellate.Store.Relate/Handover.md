# HO1 Store and Git foundation

18 November 2026. Uncommitted Store-only candidate on `track/handover-store`, from accepted
contract `dcccd9651e242216317ac2e2774e89f6aa1fb8ac`. The prior clean
`track/worktree-snapshots-store` at `00f49a1c635176a2e1f38558d5f8c8f7ece41bb4` remains;
no stash/reset/discard was needed. Prior App nine-path freeze/stashes and native recordings are
untouched. Root owns Host, Contracts and shared documentation/integration.

## Canonical effects

The unchanged ten-operation store recognizes the three reviewed HO1 variants only after the
existing EventContext authority check. Reserved Host identity, observed normalization, exact
`constellate-handover` owner and internal Handovers/HostIdentity are required. Ordinary model/
recorder claims stay raw-only; raw-first retries never upgrade. Current authority is still checked
before returning a prior Applied receipt. Stable identity retries return the same immutable
receipt; different content conflicts.

HandoffRequested requires the source's existing harness and WORKS_ON assignment to a Task in the
bound workspace. The supplied trusted goal must exactly match that Task.goal. Target Session must
be absent and unreserved by another Handoff; its different Harness must already be configured.
The request creates one Handoff with immutable exact payload snapshot, linked source/task and
planned target metadata. It creates no recipient Session, packet or delivery. The source is not
ended or credited with success. Quiescence and explicit runtime authorization remain Host/App
responsibilities rather than inferred Store observations.

An actual recipient Session with the matching harness/task must precede context issuance. The
first context receipt captures the exact complete key set returned by the current ListDecisions
task boundary (workspace decision HEADs after validating the bound task), at most 64 distinct keys.
The fixed HEAD query is shared with ListDecisions; no new read operation is introduced. Issuance
creates no rule packet. Later rule additions cannot rewrite that captured key set; another
context identity conflicts, while retrying the original canonical identity returns its receipt.

SessionContinued requires that exact Applied context receipt, recipient/task/harness and distinct
packet references covering its captured key set exactly. Each packet must have a matching Applied
canonical read_decision event JSON/key/recipient and the exact recipient RECEIVED/INCLUDES graph
association. Current HEAD changes do not rewrite an already issued packet. Empty key sets have
no fabricated packet. Only then is HANDED_TO created. Native result correlation remains outside
Store; this event records trusted tool-returned receipt semantics, not model use or task success.

One additive internal SceneEvent.packetId is written only after a recognized read_decision
projection succeeds as Applied. Agent/raw claims and context/composer events do not populate it.
It narrows canonical packet lookup, but is never sufficient authority: JSON and graph ownership
are checked too. Missing historical metadata safely refuses continuation; restoring through the
normal replay projection recreates the field. No backfill, new public operation or schema change
was added here. The accepted contract already supplies the unique Handoff.id constraint.

No hand-over projection approves a rule, creates an artifact/check/interaction, exports .mind,
changes source lifetime, or changes the original story graph. All effects and their canonical
receipts commit in the same existing write transaction.

## Read-only Git stamp API

`HandoffGitStamp.CaptureAsync(checkout, allowDirty=false, ct)` returns a sealed, privately
constructed immutable stamp. `RevalidateAsync(ct)` refuses drift. Read-only properties are
Repository, Folder, Branch, Commit, Dirty, DirtyOverride and ObservedAt; Checkout is JsonIgnore.
Repository uses the same opaque normalized-common-directory SHA-256 identity as worktree bands.
ToPayload returns exactly HO1's six camel-case Git fields. ToString exposes no local path.

The factory reuses GitWorkspaceDiscovery.GitAsync: ArgumentList, isolated Git environment,
fixed commands, no fsmonitor, bounded output and retained original child/pipe settlement.
Ordinary and linked physical layouts are positively rediscovered. Named branches and full
40/64-hex committed HEADs are required; unborn/detached/malformed states are refused. Two matching
observations are required for capture and revalidation. Staged, unstaged and untracked status
uses bounded NUL-delimited porcelain bytes, with untracked cache disabled. Those exact bytes,
physical checkout/common/Git-directory identity, branch and HEAD are rechecked even after an
explicit dirty override. No Git state is stashed, committed, switched or modified by production.

Configured filters are unsupported: a bounded names-only effective config query refuses them
before status, without reading/logging command values or suppressing the filter's semantics.
Gitlink/submodule repositories are likewise refused from bounded index mode/name metadata before
status. They are never silently ignored and called clean; no recursive submodule policy was
introduced. These are explicit first-slice limitations.

Capture and revalidation require a trusted local Git installation and trusted, quiescent local
repository policy. Config, included config, attributes and index policy must remain stable across
these operations and the caller's launch admission. Concurrent policy mutation is unsupported.
The filter check precedes status: a subsequent drift check does not prevent the policy check/use
race or guarantee that no repository-configured code could execute after a concurrent change.
This API is not an untrusted-repository sandbox and does not supply an exclusive repository lock.

This is a point-in-time observation, not an exclusive repository lock or a snapshot/hash of
uncommitted file contents. Content can change without changing its porcelain status category;
an override does not capture those bytes. Per-command acquisition is bounded by the existing
five-second process boundary; joining original OS cleanup can outlast that observation budget.
Caller cancellation is checked before probes and before positive stamp publication.

## Verification

From this isolated Store worktree:

```powershell
dotnet test tests/Constellate.Store.Relate.Tests/Constellate.Store.Relate.Tests.csproj -c Release --no-restore -m:1 --filter 'FullyQualifiedName~HandoffStoreTests|FullyQualifiedName~HandoffGitStampTests|FullyQualifiedName~CheckpointStoryTests' --logger 'trx;LogFileName=ho1-focused-v3.trx' --results-directory .relate/ho1 --logger 'console;verbosity=minimal'
dotnet build src/Constellate.Store.Relate/Constellate.Store.Relate.csproj -c Release --no-restore -m:1
```

Original 4854 terminated exit 0: **42 passed, 0 failed, 0 skipped**, 35s. This comprises 30 HO1
real-Relate cases, 11 real-Git cases and the unchanged authored checkpoint story/seed/query
regression. All eight code/test pins match before/after; only this new component note follows
the run. Release component build completed exit 0, 0 warnings/errors, 1.04s. Logs/TRX/exits/pins
remain ignored under `.relate/ho1/`. Every fixture awaits original child/store disposal before
success, including a real Relate process stop/restart/readback and separate replay restoration.

Coverage includes exact snapshot/goal/source/task/harness/freshness; immutable context keys and
64-key truncation refusal; raw/authority/conflicting retries; packet claims, borrowed packets,
missing graph associations, spoofed/missing lookup metadata; zero-key continuation; actual
restart/replay; clean/dirty staged/unstaged/untracked and explicit override; ordinary/linked Git;
unborn/detached/branch/HEAD/status/physical drift; configured-filter marker absence; gitlink refusal;
and precancelled capture/revalidation. The physical replacement keeps branch/HEAD/status equal
while changing the supported physical Git-directory identity. Actual Git fixtures use SHA-1;
a SHA-256 repository and current macOS/Linux execution were not qualified in this run.

A genuine pre-production RED is retained: request-red-v2 ended 0 passed/1 failed because an
Applied request had no Handoff node. The prior request-red attempt stopped at a test-only xUnit
version compile mismatch and is excluded as behavior evidence. Focused v1 ended 40 passed/1
failed; v2 ended 41 passed/1 failed (with the original story added). Both failures occurred while
the physical-drift fixture tried to overwrite a Windows linked .git pointer, before revalidation.
Clearing ReadOnly did not resolve it, so that cause was not established and no ACL/production
workaround was made. The final fixture uses Git's own move/recreate operations on checked owned
paths; production hashes are identical across all three focused attempts. All earlier outcomes
remain unchanged rather than being labelled flakes or combined into a fictitious full pass.

The correctness audit explicitly accepted the trusted-local, quiescent-policy prerequisite above.
This clarification follows the original nine-path freeze as a declared component-note-only
substitution. All eight code/test pins and original test/build evidence are unchanged; no runtime
race reproduction or additional test run is claimed.

No full Store/solution suite, new Host/HTTP/MCP integration, native recipient/model/account/profile,
native GUI/CUA or current other-OS acceptance ran. Root owns those next boundaries. The worktree
reference index is absent; no external reference source was required, copied or adapted. Both
independent Store correctness/design audits and integrated B9 acceptance remain pending. C21,
F6/D7 and whole hand-over/phase completion are not claimed here.
