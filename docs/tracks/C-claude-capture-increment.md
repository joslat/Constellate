# C15: Claude lifecycle and exact source capture

17 November 2026. The sole active live-phase package, after accepted C14/B10/D5. Follow
AGENTS.md, execution-rules.md, the [CLI contract amendment](../contract-decisions-cli-observations.md)
and the [capture evidence record](../reviews/2026-11-17-claude-capture.md). This increment serves
the actual first-harness loop; component greens do not complete C15 or the live phase.

## Ownership and scope

Track C owns Hooks source/tests in `.worktrees/recorder`, on a fresh branch from the reviewed
Main contract handoff after preserving clean `track/standard-cli-qualification` at f96f4d9.
Root owns Contracts, production Host bridge composition, shared integration and governance.
App adaptations use the App worktree and owned files, coordinated as the same package.
No external reference source is used. No native UI, global settings/login changes, API keys,
billing changes, later sub-agent/worktree/full-harness feature or new database/server is added.

Planned recorder paths: narrow extensions in StandardCliLaunch.cs/OwnedStandardCliRun.cs;
new ClaudeCodingRun.cs, ClaudeCodingProtocol.cs, ClaudeSourceCapture.cs and CliEventRecorder.cs;
corresponding protocol/source/run tests and the existing SyntheticCliProgram test helper.
Names may be simplified where the implementation warrants it. Preserve C14's public behavior,
strict read-only protocol, correlation allowlist, original callback/exit/drain ownership and tests.
Use a small internal consumer seam, not a generic agent runtime framework.

## Four fresh sequential roles

| Role | Mind activity | Files in its minimal private CWD |
|---|---|---|
| Importer | Discover task; definite-not-found initial assumption if needed; read r1 | ABI only initially; one Write to ImportBatch.cs |
| Control | Read/create summary.format under the existing definite-not-found policy | ABI only initially; one Write to SummaryExport.cs |
| Proposer | Read r1 and the EXACT failed check; propose with that evidence | ABI and verified sealed failed importer; Read only |
| Fixer | Fresh task-id-only start; discover/read the approved current rule | ABI and sealed failed importer; one Write to ImportBatch.cs |

No canonical importer/exporter implementation is staged or substituted. Permissions select the
role's fixed target; the control source never enters importer/fixer CWDs. The first bounded source
qualification may use a clearly labelled synthetic Mind setup; that cannot stand for the actual
four-session initial-assumption/story acceptance. Genuine human composer approval separates
Proposer from Fixer. Agents have no approval tool and cannot populate trusted composer words.

## Launch, observations and source proof

1. Ordinary Claude Code Sonnet-low, one controller invocation, existing first-party login,
   restricted/manual/no-prompt, strict private MCP, no fallback/bypass/global preference change.
   Use only intended Read/Write builtins and role-specific `Edit(./target.cs)` write preapproval;
   Write(path) rules do not match. CWD read permissions are NOT an allowlist: isolation comes
   from minimal staged contents, per-run outside-working-directory blocks and independent path
   checks. CLI permission policy is not an OS sandbox. Unexpected tools/parent scope/hooks fail
   the bounded role; managed/builtin metadata retains the existing truthful policy.
2. Model credential is tools-only; the trusted observer owns separate Lifecycle/Files credentials
   outside the child environment. Commit canonical owner process-start before stdin. Native
   init is a raw Cli frame, not a second SessionStarted. Preserve actual receive/native time
   separately and one immutable frame per run/ordinal before deriving kind/block identities.
3. Capture native tool_use plus its matching successful tool_result; partial input or model text
   alone proves no executed write. Raw turn/tool facts must be supported by actual native fields;
   controller invocation boundaries and native assistant turns are different observations.
   Missing native turn IDs and external native-tail completeness remain not reported.
4. Canonical Mind delivery/proposal comes from the real Host tool path. Correlate native key/
   packet/revision and existing canonical immutable receipts without minting a second delivery.
   Keep SDK-only idle/delete/server/tool-routing assertions out of Claude evidence.
5. After joined original CLI/pipes and positively identified bridge exit, read only the fixed
   owned target with real-path/reparse/size/UTF-8/digest checks. A completed permitted write plus
   exact quiescent bytes creates one immutable snapshot and FileWritten event. Preserve bytes,
   full SHA-256, logical path, role/session identity and exact Applied receipt; no intermediate
   version or successful generation is inferred after uncertain/failed capture.
6. Never retry model inference for transport uncertainty. Retain original sink tasks and immutable
   event identities/results; lost acknowledgements may retry the SAME intent according to the
   existing ledger contract. Duplicate native IDs, changed frame/write facts, peer sessions,
   extra/unpermitted writes or unconfirmed receipts make the operation unavailable.

## Root integration obligations

Production positive bridge identity/creation/original-exit proof currently lives only in C14's
test helper. Add the narrow production Host composition and consumer proof before actual C15
model qualification; preserve existing `bridge` behavior and four Mind tools. No product references
Tests or requires a Hooks-to-Host implementation dependency. Record/review its wire details.

Current App ILiveCodingRun/BaselineEvidence/FixedSourceEvidence use Copilot-specific facts,
tool names and harness values. Adapt the application boundary/evidence requirements for actual
Claude facts, keeping Copilot's existing requirements intact. Do not synthesize IdleObserved,
SessionDeleted, SDK server identity or read_source/write_source. Missing usage remains not reported.
The current SourceRecoveryExperiment/CheckRecorder already consume exact immutable artifact
identity/path/digest; no fixture rewrite is indicated. Inspect generated source before compiling
or running it. New UI rendering is compared with current designs through permitted headless
previews; native/manual UI is still a separately unrun requirement.

## Verification and acceptance

Meaningful tests cover split UTF-8/CRLF/EOF framing; ordinal immutability across kind/block changes;
timestamp/native-ID absence; foreign/parented/duplicate/out-of-order tools; exact write results;
outside/redirected/oversized/changed source; successful and uncertain original shutdown; sink lost
ACK/changed receipt/retained operation; C14 regressions; real Host/Relate canonical raw/applied
dispositions and source/check identity. Source/frame boundary tests use independent byte oracles.

Root serializes all builds/tests/native/model operations; owners retain original handles to
terminal and save unique logs/TRX/exits/pre-post source hashes. Both independent source reviews
and fixes/re-review precede actual inference. A single owned standard-model writer qualification
proves real emitted source/receipt/cleanup; it does not close the full loop.

C15 is the technical capture/controller milestone. Its exit requires the reviewed recorder and
App adapter, controlled coverage of all four roles, integrated checks and authored replay, and
one actual bounded writer with exact source/receipt/owned-closure proof and Root inspection of
the immutable bytes. That qualification stops before generated-source compilation/execution.
Synthetic Mind setup cannot prove that story Chat1 created/read its initial assumption.

After C15 passes, A6/B8/C8/D6/E6 consume one actual four-session cohort within the SAME live
phase. They still require the control exporter,23/24 failure, evidence-backed proposal, genuine
exact human composer sentence, stale query, fresh task-only r2 fix,24/24 pass and selected-check
provenance to those words, saved as actual evidence. H3 retains the first-live recording evidence
and its later frozen-recording obligations; its whole task is not completed by this first run.
Only acceptance of this full cohort closes the LIVE phase and unlocks later additions. C15-done
does not mean live/story/all-harness acceptance. Full portable B7 and release/native/manual claims
remain open. A real counterexample reopens affected acceptance. No date or core requirement is cut.

## Current integration repair: observed Git timeouts

The fresh integrated68007 run is terminal1957passed/2failed/0skipped; all346 App tests and
all recorder tests pass, while two Store cases cancel at the production Git process-wait
boundary despite the observed four-worker policy. Replay did not run. All324 source hashes
and copies remain stable. This keeps C15 technical acceptance open; the policy is no reliability
guarantee and the earlier failure causes remain unproved.

The next owned Store increment adds only safe timeout-stage observations to the actual process
helper. Preserve its signature, deadlines, cancellation, original failure and owned joins.
Record bounded monotonic Start/failure/cleanup observations, original task states and the
existing process-exit/stop facts; omit raw paths, arguments, output and messages. Test-only
failure formatting targets the two failed cases, with its limited scope explicit. Controlled
actual-method cancellation/cleanup and safe-format checks, two source reviews and fresh frozen
workload evidence precede further acceptance. No blind timeout, retry, another cap or successor
cohort is authorized by this diagnostic step. Follow the capture review record for exact scope.