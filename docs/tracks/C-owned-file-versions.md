# C9 owned Claude file-version capture

26 November 2026. Coordinator-selected next C9 package after clean Windows 0dd4c93
(code 07d9d4e), accepted by both final reviews and published through ba6d225.
Status: concrete scope proposal; independent correctness/design review precedes source edits.
This is not whole C9, installed beside-mode, Copilot, native-arrival-latency or release acceptance.

## Result required

An explicitly opted-in task-only Claude handover recipient records actual intermediate versions
of ordinary files in its trusted Git checkout. A successful native Write or Edit, an independently
captured immutable version, and the original CLI's matching tool identity/result establish each
FileWritten observation. Later observed versions can supersede earlier versions of the same path
only where their order is positively established. The parent sends through its existing authorized
Host event sink; the Host remains the only ledger writer.

Implement a bounded reusable producer for confined project paths and multiple calls. Do not add
another special two-Write ImportBatch role. Two versions are the minimum acceptance example,
not the production schema or a fixed workflow limit. Preserve the old fixed-role C15 mode and
the default handover behavior. The existing Handoff path already offers Read/Write/Edit when
AllowFileTools is explicitly enabled, but currently reports FileCapture as not reported.

The target demonstration is a real recipient that reads its handover and required rule packets,
writes a version of one project file, changes it, and writes a second project file. Both versions,
their separate exact digests, the control file and genuine same-path lineage reach Relate. This
does not assert which rule the model actually applied, task success, or code correctness.

## Authority and boundaries

This is one bounded C9 package with explicit cross-track ownership. The Track C implementation
owns Hooks source/tests in its isolated worktree. Root owns the minimal Host HandoffConfiguration/
HandoffService source and Host tests in a separate isolated worktree, plus this brief and shared
integration/records. Reuse existing Artifact/SUPERSEDES payloads; add no ledger field by convention.

Current HandoffConfiguration deliberately requires recipient Capabilities=None and forbids any
second registration for its session. Preserve both restrictions. An ordinary Files registration,
a null-session observer or a different session cannot substitute for the recipient's attribution.
Use a default-off trusted Host opt-in and a narrowly scoped owner-only HandoffService callback,
following existing ObserveStarted/ObserveEnded callbacks. Do not expose a new HTTP/MCP route,
grant Files to the model recipient, add another same-session registration or supply a bearer
secret/ledger endpoint to the hook. Hooks remain independent of the Host project; trusted owner
wiring bridges the existing SceneEvent sink and narrow Host API.

The callback accepts only valid FileWritten observations for the exact current authorized,
admitted and positively started HandoffAttempt, with fixed workspace/recipient/harness/basis,
bounded immutable source identity and strict Artifact/SUPERSEDES grammar. It supplies Files
authority internally, never a caller-selected capability. Parent correlation must verify actual
native handover/rule packets against trusted issued packets/canonical receipts before publishing
a file fact; postponed final-run correlation alone is insufficient for live publication.

The production integration point is an optional trusted file-observation configuration on
ClaudeHandoffOptions/Run, separate from model credentials and task stdin. Keep actual task-id-only
stdin and handover/rule correlation unchanged. Optional callbacks remain in the trusted parent.
A parent event sink and canonical reader carry existing authorization. No observer bearer secret,
ledger endpoint, proposal/approval ability or arbitrary callback is supplied to the native hook.
No model participates in approving or rewriting rule words.

Source shape and factory details are reviewed implementation choices. Do not start a generic
plugin framework, database, alternate Store, global watcher service, UI change or broad harness
adapter. If existing Host/contracts cannot express the necessary behavior, return the exact
cross-boundary requirement to Root; coordinate and review it before relying on a change.

Native UI remains stopped after Escape. No app launch, mouse/keyboard action, global account,
security, SDK, settings or billing change follows from this selection. C12 stays behind C9/C7.
Do not retry quota-rejected Copilot routes or revive uncertain C4 resources.

## Capture and matching contract

1. Private per-run PreToolUse/PostToolUse configuration observes only supported file operations.
   Native hook processes write bounded immutable candidates and exact private file snapshots.
   They receive no Files/ledger authority, do not invoke MCP, and return no context, permission decision or approval. Inherited environment limits below remain explicit.
   Preserve managed settings/permission enforcement and the existing offered tool set.
2. Candidate identity binds the trusted run, literal native session, tool-use ID, tool name and
   normalized confined path. Match the original CLI's actual init/session and tool_use plus
   successful matching tool_result. Hook/OS/Git notification, model text or tool name alone is
   insufficient. Foreign or child scope is rejected; missing facts remain unconfirmed.
3. Read actual bounded file bytes at the hook boundary. Preserve version 1 before version 2
   replaces it. Never reconstruct an overwritten version solely from model arguments.
   Validate UTF-8/encoding and native operation semantics explicitly. A failed or unsupported
   operation cannot create a made-up success or substitute another current version.
4. Write capture requires exact independently read bytes consistent with the successful native
   Write. Edit capture requires an immutable actual preimage and postimage plus unambiguous
   supported native edit arguments/result. A content transformation or newline assumption must
   be justified by installed-version evidence; otherwise that capture remains unconfirmed.
5. A matching candidate is a literal file observation, independent of overall task success.
   Publish after original tool-result correlation while the run may still be active. Do not
   defer every artifact until process exit: that would preserve the final-only behavior and
   cannot advance the live-arrival goal. Actual run/lifecycle closure continues to require the
   original process/streams/bridge guards. Do not label a captured version as completed work.
6. Never reread a newer working file and attribute it to an earlier call. After a valid immutable
   capture, a later edit does not change the earlier snapshot. A mismatch during capture, unstable
   file, conflicting operation, ambiguous same-path overlap or changed duplicate is unavailable.
   No restore, source rewrite, forced retry, Git commit/reset/index mutation or user-file repair.
7. SUPERSEDES needs positive same-path order, not timestamps or directory enumeration. Different
   paths never supersede each other. Overlapping same-path calls cannot manufacture a sequence.
   Preserve observed partial facts without claiming complete history or unseen versions.
8. Deduplicate/retry the original immutable intent and receipt. Same native operation with changed
   payload/source is a conflict, not a new version. Lost replies must not duplicate artifacts or
   replace their snapshots. Recovery sends only already established intents; no credential,
   process ownership, missing tool success or old result is reconstructed.
9. Git root/real-path checks establish confinement and repository identity. A commit is absent
   for dirty/unborn/unverified bytes. Populate Artifact.commit only when those exact bytes are
   positively verified in that commit. Do not equate an observed HEAD with inclusion of the file.
10. Preserve actual receipt/SourceId/scope/projection correlation, private permissions, owner and
    fresh identity checks, reparse refusal, snapshot hashes and cancellation/late-join protections.
    All original operations are retained and joined. A late operation cannot promote a frozen
    unavailable result. The old strict modes, budgets and result meanings remain intact.

The proposed limits are 1 MiB per version, 16 distinct paths and 64 versions per run, within
the existing native frame/call limits. Review exact limits before implementation. Limits are
not performance thresholds and do not authorize widening any existing default.

On 11 December 2026 a real session on a Mac wrote its 17th file and its recording stopped (issue 2). The owner raised the
limits of an owned session's capture to 256 distinct paths and 128 versions per run; 1 MiB per version and 192 MiB per run
stay. Hand-over runs keep 16 paths and 64 versions (`HandoffService`). Each hook call reads every earlier boundary, so
versions cost time: one full read at 256 boundaries took about 3 s on a busy Windows PC and 0.1 s on a Mac.


## Host intent admission, exit and recovery

The Host opt-in is false by default. Keep all existing exclusivity and recipient refusal tests;
the new integration must instantiate the actual HandoffConfiguration and HandoffService.

- New immutable file intents are admitted only for the exact live owner/current attempt after
  authorization, launch admission and positive start, before recipient-end admission. Admission
  occurs before the first Store append, under the existing serialized/retained operation boundary.
  Bind the entire literal event, timestamp, source identity and lineage at that point.
- An exact previously Host-admitted intent can reconcile after recipient exit while the original
  Host owner/attempt authority is still retained. Lost replies do not manufacture a second event,
  resample a timestamp or change a snapshot. Changed duplicates conflict before another append.
- A client outbox entry or hook candidate not admitted by the Host before end cannot create a new
  post-end observation. Mere source-file/receipt presence is not admission or authorization.
- Owner/service disposal rejects new calls, including new retry admission, and joins operations
  already admitted. No host restart reconstructs attempt authority, process ownership or native
  success from files. If the externally retained original authority is unavailable, preserve the
  outbox and report unavailable; do not promise automatic full Host/application restart recovery.
- Establish exact replay semantics for append-committed/reply-lost, admitted/send-failed,
  cancellation racing admission/end and a stale attempt. Keep the original result immutable.
  Positive tests must include an admitted exact retry after exit; negative tests must reject a
  new or changed post-end intent and every attempt to resurrect a closed owner.

This is a Host-owned observation API, not an arbitrary event writer. Default-off, wrong kind,
foreign workspace/session/harness, unadmitted/stale attempt, extra approval/delivery markers,
model endpoint access and recipient file-capability escalation must be refused.
## Capture integrity and inherited environment

For this new opt-in only, require the private run/capture area and every hook configuration,
helper binary and snapshot to be outside the file-tool-editable checkout. Reject overlapping
checkout/private roots before launch; add no private directory as an allowed working directory.
Resolve and revalidate real paths, owner/permissions and exact configured helper/config/snapshot
bytes across asynchronous waits and before each publication. A redirected, replaced or changed
candidate/config/helper/snapshot fails capture; retain it as unavailable evidence. Existing
default modes are unchanged. Native permission settings must continue to deny reads and writes
outside working directories and protect the repository's reserved paths.

This combines trusted launcher configuration, native call/result correlation and actual immutable
file observations. An ACL, hidden path, hook JSON or OS notification alone cannot authenticate
a candidate. The same-user native CLI and its supported permission policy remain trusted; this
does not create an OS sandbox or claim protection against arbitrary hostile same-user execution.
Controlled checks must cover nested/equal/redirected capture roots and helper/config/snapshot
tampering across a wait. Installed-mode acceptance must establish the selected native version's
relevant outside-directory policy using a safe disposable sentinel, not read private credentials.

StandardCliLaunch gives the original CLI its private MCP connection/token and, on the selected
BYOK route, provider configuration/credential. Native command-hook processes can inherit that
environment before managed entry. Do not claim that their process environment never contains
credentials, or that withholding a new observer secret creates isolation. The hook entry must
clear these inherited connection/token/provider variables before reading input, inspecting files,
logging or launching any child; preserve only the required OS/runtime variables. It must not use,
copy, return or persist credential values. No MCP/network/store operation is available through
the capture helper; Files authority remains exclusively with the original trusted parent/Host.

Environment tests use synthetic sentinels and verify their absence from helper-owned outputs,
candidate files, snapshots and descendants. Capture only redacted non-secret presence/clearing
facts if native proof requires them; do not dump process environment, arguments containing secrets
or model transcripts. The original CLI may still hold its required credentials. Actual native
proof must distinguish these two process boundaries and cannot infer credential absence from a
redacted trace. Avoid adding a new shell/plugin/global-settings surface to enforce this boundary.
## Native compatibility prerequisite

The current fixed-role protocol rejects hook_started/progress/response frames. Enabling hooks
is an explicit new mode, not a transparent settings change. The opted-in handover protocol must
handle only positively supported sanitized control metadata while preserving original frame,
tool and Mind correlation. Default modes retain their current behavior.

The [official Claude hook reference](https://code.claude.com/docs/en/hooks) describes pre/post-tool
callbacks and tool-use identifiers. Its current schemas do not establish this machine's installed
version or actual ordering. A separately reviewed, bounded native schema qualification must
establish the selected executable/version, hook firing, relevant frames, Write/Edit results and
original closure. Do not fabricate native fixtures or call documentation a native run.

Root may release one explicit real run after source/component gates or a separately reviewed
schema-only prerequisite if necessary. Use the approved existing Bitdeer/GLM route without
credit/account fallback, with credentials confined to the existing trusted launch route, inherited hook limits above, and excluded from trace.
No actual model run is released by this brief alone.

## Acceptance evidence

- A meaningful missing-capability regression demonstrates that the current generic handover can
  perform file tools but supplies no intermediate version observations. Preserve original evidence.
  If a new opt-in API scaffold is needed to compile the prospective integration test, label that
  scaffold and its RED scope explicitly; do not call an unconfigured default or compile failure
  a behavior regression. The positive test must opt in through the real production API.
- Controlled actual processes perform Write then Edit on file A and a Write on file B, invoking
  separate real hook helper processes. At least A's two different physical snapshots survive
  replacement and are confirmed while the original run is positively held active.
- Real Host and Relate persist exact FileWritten receipts, PRODUCED links and same-path lineage.
  Close/reopen/query the actual store and compare exact snapshots/digests, canonical source IDs
  and packet/session provenance. A direct Store fake is not this integration evidence.
- Cover foreign run/session/call/path/child scope, missing or failed native results, candidate-only
  input, malformed/duplicate/unsupported metadata, changed duplicate, unrelated newer user edits,
  same-path overlap, distinct-file interleaving, source/snapshot tamper, weak permissions/reparse
  redirection, raw/canonical text differences, lost acknowledgement, cancellation and late joins.
- Preserve default-mode behavior and all existing strict-file, permission, recovery and task/
  rule/handover tests. Run affected and the Hooks component; run other component checks only for
  actual cross-boundary changes. Host affected/full checks are required here. Both final
  independent source/evidence reviews must accept.
- Complete one separately released real installed-Claude run for Write/Edit/two-file capture and
  actual Host/Relate receipts before claiming this native mode. No mocks, authored frames or
  controlled .NET children substitute for that native gate. Inspect generated source before
  executing it; a file observation does not authorize running model code.
- Then freeze the reviewed integrated source and run the original clean Windows qualification
  once after focused gates pass. Preserve every failed/uncertain original. No unchanged retries
  or relaxed deadlines solely to obtain green evidence.

Whole C9 remains open for general installed lifecycle/tool hooks, complete Git/file observation,
actual Copilot source evidence and real native-occurrence-to-arrival acceptance. H15/D9, current
other-platform, human, freeze and release gates remain separate. No milestone is marked done,
date moved or denominator changed by this proposal.

## References and current evidence

Read-only assessment of ba6d225 and the current Recorder brief/maturity record:
the coding protocol accepts one Write; final capture waits for physical closure; generic handover
allows Read/Write/Edit but has no artifact sink. FileWritten requires a session and creates
PRODUCED, so OS/Git change notifications alone cannot establish authorship.
No active Constellate rule tools are exposed to this agent; no tool-delivery claim is made.
No reference code/configuration is copied. Named AgentMemory reference documentation paths
remain unavailable as previously recorded.

No new build, test, harness/model call, native UI, worktree mutation or source edit ran to produce
this scope. Root's earlier qualification and all sealed C14 evidence are unchanged.
## Scope review history

Original proposal SHA C1EBAB8DADED40EA6AC8C6CC0AC53EF3BF67AF536C7991D4C54245E63C84E45E.
The first design review's generic Files-registration conclusion was withdrawn after correctness
identified HandoffConfiguration's recipient exclusivity. Scope-F1 (P2, required) is addressed by
the explicit default-off Host-owned API above, preserving public registration restrictions.
Scope-F2 (P2, required clarification) distinguishes Host intent admission from immutable retries
after exit and disallows authority reconstruction after owner closure/restart. Final independent
review of this amended brief is required before implementation; these dispositions are proposals
until those reviews accept them. No source edit or native/model run has started.
Scope-F3/F4 amendment: the new opt-in now rejects overlapping editable/private roots, requires
fresh immutable helper/config/candidate/snapshot validation and defines the inherited credential
boundary truthfully. The prior C4030D89 revision is preserved unchanged privately. These new
dispositions require both independent scope reviews before source work.
