# CLI observation contract amendment

17 November 2026. Adopted under the user's standing autonomous build authority after independent
correctness/design scope reviews. C14 and B10 are accepted; C15 is the sole active package.
Executable-contract review and verification remain required before downstream reliance.
No new user approval is requested.

## Evidence and purpose

The retained OWNED successful C14 Claude stream contains GUID `uuid` values on init, assistant,
user, rate-limit and terminal frames. Only assistant/user frames have native `timestamp` values;
init/rate-limit/result do not. Parent-tool fields are null in that sample. Root/author inspect
structural keys and presence/type facts only, printing no native IDs, words or tool contents.
The sample establishes these shapes, not every possible provider frame.

Existing `Native` requires a native GUID, native timestamp and SDK-kind grammar. Preserve it.
Do not label receipt time as native occurrence time or invent a native event/turn/stop identity.
Canonical MCP delivery remains a separately committed host fact. A captured stream alone cannot
mint delivery, approval, check or file-write authority.

## CO1: explicit CLI receipt observations, always raw-only

Add a separate payload union `{ "Cli": { ... } }` for ClaudeCode sessions. It is accepted only
for HarnessObserved, TurnStarted, TurnEnded, ToolCalled and ToolReturned. All variants return
false from structural projection recognition, even under EventCapabilities.All. SessionStarted,
SessionEnded, FileWritten, CheckRecorded and approval/tool-delivery payloads cannot carry Cli.
Mixing Cli with Native, Interaction, Packet, Artifact or other top-level fields is invalid.

Required Cli fields:

| Field | Meaning and bound |
|---|---|
| protocol | Exact `claude-code-stream-json-v1` |
| run | Trusted recorder's fresh run identifier; never native authority |
| ordinal | Positive Int64, ordinal of the actual complete stdout frame |
| receivedAt | Actual receiver timestamp, exactly the envelope At; required/non-default |
| frameDigest | Lowercase `sha256:` plus64hex over exact bytes before LF; retain any preceding CR |
| frameBytes | Integer1..262144, length of those exact retained bytes |
| type | Literal native type, ordinary bounded identifier; unknown types remain raw facts |

Optional literal/correlation fields are subtype, nativeSessionId, nativeEventId (nonempty GUID
only when reported), reportedAt (native timestamp only when present), messageId, parentToolUseId,
toolCallId, toolName and blockIndex (nonnegative Int32). Absence means not reported. Each supplied
identifier obeys existing identifier bounds; null is permitted for optional fields. No native
timestamp is synthesized. Raw turn kinds do not prove a native turn boundary unless supported
by an actual reported frame; the producer is responsible for truthful mapping.

The recorder keeps raw bytes in its fresh private ignored run directory and records their
digest/length/ordinal. An EOF-terminated last frame uses all remaining bytes. No trimming,
newline conversion, Unicode normalization or JSON re-encoding enters the digest/length oracle.
Ledger payloads contain metadata, not full prompts/tool arguments or
transcripts. Stable SourceId includes trusted run/ordinal/optional block index and scene kind;
a native frame UUID can legitimately have multiple tool blocks and is not the canonical identity.
Receipt validation and immutable same-source retries remain mandatory. Reusing an ordinal with
changed bytes/facts fails IN THE TRUSTED RECORDER: it retains one immutable frame per (run,ordinal)
before deriving any kind/block events. Changing kind/block index cannot evade that check. The
Store continues to enforce each event's SourceId/content identity; it does not enforce a new
cross-event run/ordinal constraint. Add cross-kind/index mutation tests at the recorder boundary.
Unknown protocol, invalid fields or cross-harness Cli fail structurally.
Structural validity grants no source registration or capability. The model receives only its
tools-only MCP credential; recorder lifecycle/file credentials remain outside its environment.

## CO2: positively observed owned CLI exit

Extend SessionEnded's origin with exact `owned-cli-exit`. This form requires an Int32 exitCode
and a non-default actual exit-observation timestamp. exitCode is legal only with that origin.
Existing empty/owned-delete-ack forms and Native grammar stay unchanged. Lifecycle capability
is still required. The producer emits this only after joining the exact original owned CLI
exit/streams and settling its bridge; a timeout, cancellation request, stdout result, native
stop message or guessed PID is not proof of physical exit. Nonzero exit is preserved literally;
it does not mean successful source generation. Failure to settle remains unconfirmed.

Canonical SessionStarted continues to mean the owner's observed process start before stdin.
Native init and terminal frames are separate Cli observations, never duplicate lifecycle nodes.

## Verification and scope

Root owns Contracts/contract tests and shared integration. Track C owns its Hooks source/tests.
Add tests for every allowed raw kind and All-capability nonprojection, missing/invalid/mixed
fields, timestamp provenance, optional native identifiers, cross-harness/None rejection, receipt
identity and old Native/delete-ack compatibility. Preserve existing MCP/file/check/approval
payloads and all prior tests. No database schema migration, extra model tool, approval route,
generic event framework, new database or full-harness attachment is added.

The C15 recorder implementation must additionally prove original process ownership, bounded
captures, exact canonical receipt correlation and independently captured file bytes. Those are
runtime requirements, not facts established by this contract-only amendment. No model/UI/native
run or implementation acceptance is claimed here.
