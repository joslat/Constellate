# C15 Claude source capture

Track C candidate, 17 November 2026. Implements the reviewed fixed four-role capture brief and
CO1/CO2/CO3 on the preserved recorder worktree. The C14 branch remains at f96f4d9. Root contract
handoffs 3ddaf84 and28f0b1d, and production Host producer bf2cef5, are consumed unchanged. Only
Hooks source/tests and this component note are authored here. No external reference source is used.

`ClaudeCodingRun` executes one fresh role with trusted ABI bytes, task instructions and separate
observer sink/canonical reader. Importer and Control stage ABI only; Proposer and Fixer additionally
verify and stage the sealed failed importer. Only the fixed role file can be written. Proposer is
Read-only and must correlate the exact failed check before proposing once. Fixer's actual stdin
is exactly the task identifier's UTF-8 bytes, with no prefix/newline/action/ABI/caller instruction.
Only Fixer selects explicit BOM-free strict UTF-8 stdin encoding; the other launch defaults remain unchanged.
Every nonempty Fixer Instructions value is rejected, including paraphrases. A compile-time fixed
general policy is appended to Claude's existing system prompt; no caller input is relocated there.
The approved revision remains a trusted comparison oracle. Initial assumptions require definite
absence, the configured literal assumption and no evidence, a positive IsHead acknowledgement,
and a subsequent actual read of that exact acknowledged revision.
Initial proposal/read calls cannot overlap in either direction; no unchecked packet can arrive
while the initial acknowledgement is still pending, even if its revision ID matches.
The model has only the existing four Mind tool contracts as selected for its role. It has no
observer credential, approval tool, shell, code execution, extra server or delegation capability.

Launch uses ordinary Sonnet-low, existing login, restricted/manual/no-prompts, strict private MCP,
empty unrelated settings sources, the existing exact bundled-plugin metadata classifier, and no
controller retry/fallback. Managed controls remain in force. Read/Write schemas are selected by
role; path write preapproval uses `Edit(./target.cs)`, because Write(path) rules do not match.
Read permissions do not form a CWD allowlist: the CWD is staged minimally, outside-working-directory
blocks are set per run, and native paths and resulting files are independently checked. This is
CLI permission policy, not an OS sandbox or protection against an adversarial concurrent filesystem.
See [Claude file permissions](https://code.claude.com/docs/en/permissions#read-and-edit),
[headless output](https://code.claude.com/docs/en/headless) and
[Write behavior](https://code.claude.com/docs/en/tools-reference#write-tool-behavior). The fixed
Fixer policy uses the documented [system prompt append flag](https://code.claude.com/docs/en/cli-reference#system-prompt-flags),
preserving the default policy; it does not replace or bypass managed controls.

The C14 original process owner gains an internal asynchronous byte-frame consumer and the actual
CLI exit-observation timestamp. Its public read-only protocol/default arguments stay intact.
One retained frame per run/positive ordinal precedes derived scene kind/block identities. Its
digest and byte count cover all bytes before LF only, including CR; EOF retains all remaining
bytes. Raw frame files are private. Raw Cli envelopes contain bounded structural metadata, not
source content or packet/rule words. Native UUID/timestamp/session/message/call fields are recorded
only when actually present; native turn IDs and external native-tail completeness stay not reported.
Native reportedAt retains its validated literal string, including extra fractional precision and
the explicit offset; ambiguous timestamps lacking an offset remain unconfirmed rather than gaining
a local offset. Actual receivedAt stays separate.
Unknown tools, parent scope, hooks/retry frames, duplicate identities, malformed results, wrong
keys, unexpected writes and changed canonical receipts make the role unavailable.

Ordering and authority are explicit:

1. The owner records one canonical SessionStarted after actual child creation and confirms its
   Applied receipt before stdin. Native init is raw Cli, never another canonical start.
2. Exact native frames and derived tool observations commit RawOnly while stdout drains, using
   actual frame receivedAt as envelope At. Optional native reportedAt remains distinct.
3. Mind delivery/proposal authority comes from the Host tool path. The recorder compares native
   packet/revision/proposal facts with the immutable canonical prefix and exact new receipts;
   it never creates a second delivery or approves a candidate.
4. The original CLI, stdout/stderr and callback tasks settle; the production CO3 observer retains
   a same-run PID/creation-matched handle and its original exit wait. The CO3 observer's direct
   bridge stop attempt occurs only after CLI settlement. Existing C14 CLI cancellation still
   stops its owned process tree and can affect bridge descendants before that; no new early-stop
   exclusion is claimed. Identity, actual exit, literal exit code, nullable disposal ACK and
   owner stop attempt stay separate. Missing ACK/nonzero exit is not an inferred vendor mechanism.
5. Only after that quiescence and correlation does a completed native Write plus matching
   successful tool_result permit reading the fixed source. Exact UTF-8 bytes, full SHA-256 and
   an immutable private snapshot produce FileWritten with an exact Applied receipt. Its At is
   the actual post-quiescence source observation time; no intermediate version is inferred.
6. SessionEnded commits afterward, so its Seq follows FileWritten for a successful writer. Its
   At is the retained CLI exit-observation timestamp and can precede FileWritten.At; its payload
   is owned-cli-exit plus literal CLI exitCode. This is neither SDK idle nor delete acknowledgement.
   `ClaudeCodingFacts.CliExitObservedAt` exposes that timestamp; Bridge exposes the distinct CO3 facts.

Bounded Execute observation may return Unconfirmed while an original callback/sink/observer is
pending. One published disposal task precedes cancellation and final disposal joins all original
tasks through settlement; it promises no forced wall-clock completion. Explicit recording flush
reconciles only the same immutable transport intents, never a second model invocation. The
flush is admitted and registered under the lifecycle lock before any retry starts; disposal
publication rejects subsequent flush admission and close joins admitted flushes before recorder
disposal. The production consumer uses only its original private launch, strict bounded final JSON signals,
exact process creation and retained wait; neither a completion file nor later PID absence grants
ownership. Malformed final signals are terminal, not partial files to keep polling.

Synthetic tests cover byte/ordinal/receipt boundaries, all four role protocols, path/source
tampering and controlled original lifetimes. The real Host/Relate synthetic writer uses the actual
Host.dll bridge-owned producer, tools-only model registration and a separate Lifecycle/Files
observer registration. Its emitted source is explicitly synthetic and is not actual model evidence.
The symlink-specific test exercises redirection where the platform grants symlink creation; that
platform capability must not be inferred from a test count alone.

Verification on Windows, normal-owner context, for the original executable candidate8cf146e:

| Attempt | Observed result |
|---|---|
| c15-v1 | Compile-only exit1: two CS4014 warnings-as-errors on retained owner-close task statements. No tests or RED claim. |
| c15-v2 | Production compiled; tests compile-only exit1: xUnit2012 assertion-form diagnostic. No tests or RED claim. |
| c15-v3, original19376 | Release focused filter FullyQualifiedName~Claude:47 passed,0 failed,0 skipped; exit0. |
| c15-full-v4, original12127 | Release full Hooks:115 passed,0 failed,0 skipped; exit0. |

Both successful commands used:

```text
dotnet test tests/Constellate.Recorder.Hooks.Tests/Constellate.Recorder.Hooks.Tests.csproj --no-restore -c Release [--filter FullyQualifiedName~Claude] --logger trx;LogFileName=<attempt>.trx --results-directory <private-attempt-directory> --blame-hang-timeout 5m --blame-hang-dump-type none
```

The bracketed filter was present only for v3. Exact argv, original log/TRX/exit, source copies and
23-path before/after hashes are retained under ignored Root/.relate/claude-source-capture/ for
each uniquely named attempt. All23 hashes match within every attempt. That executable source was
unchanged between v3 and full-v4; its final evidence update changed the note only. The full
suite includes the existing73 C14 cases and42 new controlled cases. The real Host fixture is
explicitly synthetic; no model was called, and its source was not compiled/executed.

Both independent reviews then required four bounded corrections: exact task-only Fixer stdin,
lifecycle-locked flush admission/settlement, binding an initial proposal's head acknowledgement to
the later read, and preserving the reported timestamp literal. Focused Release c15-v5, original85158,
compiled and reported67 passed,1 failed,0 skipped, exit1; all24 pre/post hashes match. Its only
failure is the new actual-child Unicode Fixer byte oracle: Windows' default OEM stdin encoding
replaced Unicode bytes. The ASCII/injection, flush-race, timestamp and both real Host initial
assumption cases passed. Installed Claude --help exited0 and confirmed --append-system-prompt;
that check called no model. The approved Fixer-only strict UTF-8 correction is now present.
Prior47/115/67 results retain their own exact source scope.
The prepared c15-v6 snapshot was never executed: a re-review found the initial read/proposal
overlap gap before launch. Both-direction guards and ordered transcript regressions are included
in the fresh c15-v6-overlap source; no unchanged-source run was made to manufacture RED evidence.
The shutdown prose also distinguishes the CO3 direct stop from C14's existing CLI process-tree
cancellation. No actual writer helper is added.

| Final repair attempt | Observed result |
|---|---|
| c15-v6-overlap, original59465 | Release focused FullyQualifiedName~Claude:74 passed,0 failed,0 skipped; exit0. |
| c15-full-v7, original77469 | Release full Hooks:142 passed,0 failed,0 skipped; exit0. |

These final commands use the same arguments/settings above and unique matching attempt names.
All24 pre/post hashes match within each run; executable source is unchanged between them. The
full142 includes the existing73 C14 cases and69 C15 controlled cases. Exact artifacts and source
copies are under Root/.relate/claude-source-capture/c15-v6-overlap/ and c15-full-v7/. The final
freeze manifest is c15-full-v7/final-freeze-hashes.json; this evidence update changes the note only.
Both independent source rechecks closed with no remaining required findings at ProtocolB2A50B39,
LaunchB1E22120, Run51CE8474 and Recorder6AB09C7D. Root records the full review dispositions.

Native UI, SDK/model calls, actual generated-source qualification, the four-session loop, genuine
composer approval, actual generated-source check runs, solution integration and other-platform
acceptance are not established by these component results.
C14's retained actual qualifications remain scoped to their original hashes. Root owns the
serialized runtime, both reviews, App truth adaptation, actual source qualification, generated-code
inspection/execution and full loop acceptance. The existing opt-in helper still qualifies only
C14 Mind reads; an actual C15 writer must compose the production API with a real native executable,
production Host.dll, trusted ABI and separate observer/reader authority, after review.
