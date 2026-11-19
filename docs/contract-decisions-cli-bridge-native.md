# CO3.1: stable native creation identity

19 November 2026. Root-coordinated portability repair under the standing
[build delegation](build-authority.md), extending [CO3](contract-decisions-cli-bridge.md).
Status: implementation and both independent correctness/design audits close with no required
findings at bounded component scope. Current Linux/Windows bridge components pass;
whole-candidate native qualification remains pending. No further user approval is required
for this delegated build decision. See [the evidence record](reviews/2026-11-19-release-candidate.md).

## Observed defect

The first native Linux run of4eabdd9 preserves2783passes/24failures. Three real Host child
tests measure different UTC creation ticks for the same PID in producer and parent, differing
by0.3811–1.9242ms. The eight Recorder failures share the matching boundary as a supported
candidate; their individual causes still need changed-source proof. App's thirteen failures
are a separate temporary-root fixture defect.

The pinned [.NET10.0.14 managed implementation](https://raw.githubusercontent.com/dotnet/runtime/v10.0.14/src/libraries/System.Diagnostics.Process/src/System/Diagnostics/Process.Linux.cs)
constructs Linux StartTime using a process-local cached boot-time estimate. Its
[native implementation](https://raw.githubusercontent.com/dotnet/runtime/v10.0.14/src/native/libs/System.Native/pal_time.c)
samples boot and coarse real-time clocks separately. Exact cross-process equality of that
reconstructed UTC value is therefore unsuitable as Linux birth identity. Preserve strict
identity matching; do not add timestamp tolerance or weaken closure assertions.

## Effective wire amendment

Replace the private identity's CreationTicks field with a required, bounded CreationStamp:

```text
CliBridgeIdentity(Run: string, Pid: int, CreationStamp: string)
CliBridgeCompletion(Identity: CliBridgeIdentity, Disposed: bool)
```

CreationStamp is a canonical versioned value, at most96characters:

- Windows: `v2:windows:<positive UTC creation ticks>`; preserve the existing exact native
  process-creation comparison.
- Linux: `v2:linux:<canonical lower-case boot UUID>:<raw unsigned proc start counter>`.
  Read the kernel boot identifier and field22 of `/proc/<pid>/stat`, retaining its exact
  since-boot counter rather than converting it to a wall-clock timestamp. PID namespace and
  private launch remain the existing shared local scope.
- macOS: `v2:macos:<positive UTC creation ticks>`; preserve current behavior pending actual
  native macOS qualification. This amendment claims no new macOS evidence.

The stamp's prefix versions the private wire. Reject missing/unknown/legacy identity shapes,
unknown stamp versions/platforms, malformed values and mismatches. Do not accept the old
CreationTicks shape as a fallback. These files are single-attempt ephemeral launch signals;
old private runs are not resumed. Preserve all historical recordings/evidence unchanged.
Connection descriptor v1, four tools, ledger/events, human approval and public replay remain
unchanged. The stamp contains no endpoint, credential, user words or raw process arguments.

## Implementation boundary

Keep Contracts as primitive wire types with no filesystem/process implementation. A single
small internal reader in `src/Shared/CliProcessCreation.cs`, linked explicitly into Host and
Recorder.Hooks, owns the platform reading/formatting rule. No new project, package, provider
hierarchy or generic process framework is needed. Host tests see the Host-linked internal;
Recorder tests see its Recorder-linked internal. Existing friend-assembly boundaries preserve
that separation. The synthetic StandardCliQualification producer/consumer uses the same rule.

Read only the known kernel files for the positive numeric PID. Bound reads, validate the stat
PID and parse after the final command-name parenthesis so spaces/parentheses in names cannot
shift field22. Validate the boot UUID and counter canonically. Unreadable/disappeared/malformed
process state fails closed; never fall back to approximate UTC matching or process-name scans.

Retain the original private GUID run, signal bounds, atomic publication, process handle and
original exit task. Metadata alone supplies no ownership. Exact run/PID/creation identity is
required before any stop authority. The synthetic qualification retains the positively matched
birth stamp and original exit task alongside the original process at admission: closing after
exit must not reopen `/proc` or reacquire a PID. CLI settlement, physical exit, literal code, disposal ACK
and stop request stay distinct. Completion must contain the exact admitted identity. Preserve
the existing limits against adversarial concurrent filesystem/process races; claim no OS sandbox.

## Verification and scope

Use the retained Linux Host3/Recorder8 failures as the first counterexample. Add canonical
wire/legacy rejection and bounded parser coverage, actual producer-to-parent agreement, wrong
run/PID/boot/counter/stamp-version/completion negatives and original-handle/wait checks. Keep
all existing tool/privacy/canonical and closure assertions. Verify Linux affected Host/Recorder
cases, then their current component suites and the newly pinned candidate's full native matrix.
Windows affected tests protect unchanged ownership semantics. Actual models/accounts/UI are
not part of this repair. MacOS, Windows whole-workload incidents, B7 and release acceptance
remain separate obligations; do not infer their completion from these checks.
