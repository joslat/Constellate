# C11 native worktree qualification

The worktree phase is accepted for Windows/native CLI and headless presentation. [C18](2026-11-18-worktree-native-adapter.md) and the
[C19 V1 preparation](2026-11-18-worktree-controller.md) passed their scoped tests/reviews.
Zero-model preparation did not establish actual provider behavior.

## V1 actual: unconfirmed, immutable

Root verified all92 prepared source/runtime/tool files and evidence hashes, then issued one
CreateNew hash-bound grant for two Sonnet/low roots,max6 turns/120s execution each. The actual
controller reserved its one-shot marker before starting resources.

```powershell
dotnet .relate/worktrees/native-qualification-v1/bin/Release/net10.0/Qualification.dll --actual
```

Original command terminated exit1 with `QUALIFICATION_UNCONFIRMED`. Private case:
`.relate/worktrees/native-qualification-v1/actual-ad72429671de4d09924206c5ac995116`.
Both original CLI processes started. Root2 exited1; Root1 was stopped and exited-1 after the
controller detected early termination. Both original exits and stdout/stderr joins are positive.
Host/Store disposal, retained Relate exit and writer-lease release are positive. No Stop proxy
callback was observed; the separate required callback-proof check failed. No orphan or successful
native qualification is inferred.

Root2's retained stderr explicitly reports that print mode received no stdin in3s, then rejects
missing input. The controller had started Root2 while withholding its prompt until R1 existed.
Seven canonical records show two SessionStarted,two WorktreeObserved,one initial InputNeeded
proposal and two SessionEnded; no read_decision delivery was recorded. Root1 reached the real
initial proposal. There is no provider/account rejection or replacement-read proof here.

The V1 grant, consumed marker, source, manifest and original evidence remain untouched. There
was no resend. The sanitized failure summary is additional evidence, not a repair of the case.

## Corrective preparation

Create a fresh V2 controller using only the nine code/config/script/instruction files. Start
Root2 after R1 actually exists, then deliver its prompt promptly; preserve positive process
start/lifecycle ordering, both initial reads/Stop barriers, controlled composer labelling and
all model/turn/deadline/cleanup bounds. Test and independently review only this narrow startup
delta before any distinct V2 grant. C11 is not accepted while that work or native/App/final phase
proof remains pending. No native GUI or new human approval is claimed.

## V2 actual: initial reads and Stop observed; replacement unconfirmed

The startup-corrected source passed both narrow reviews and matching zero-model preparation.
Root verified its92 pins and issued a distinct one-shot grant with the same two-root/6-turn/120s
bounds. `dotnet .relate/worktrees/native-qualification-v2/bin/Release/net10.0/Qualification.dll --actual`
terminated1, case `actual-eccad12cd1714950be11ae6c08b1abc1`.

Both initial native R1 reads and both first native Stop callbacks reached the production helper.
The controlled composer changed the rule, but no R2 read was recorded before the controller
reported `native_protocol_unconfirmed`. Eleven canonical records contain the initial proposal,
two initial read deliveries, controlled words/approval, two lifecycle starts/ends and two checkout
observations. Both original parents/pipes, two retained proxy exits0, Host/Store/Relate/lease
settled positively; cleanup failures are empty. Native replacement remains unproved.

The native stream delivers the expected Stop feedback text containing the exact Host request,
then a root-matching `system/notification` with key `stop-hook-error`, priority `immediate`.
The private parser rejected that unrecognized subtype. Claude's primary
[Stop decision reference](https://code.claude.com/docs/en/hooks#stop-decision-control) describes
`decision:block` as continuing the conversation while displaying hook-error feedback. This
notification is not a delivery, successful task or provider denial. Unknown other frames remain
fail-closed; exact R2 packets and successful original settlement are still required.

V2 source/grant/marker/case remain immutable, unconfirmed and never resent. Fresh V3 will adjust
only the bounded observed notification grammar, retain all native call/packet/root/revision/word
checks, and pass narrow source/evidence reviews before any separate grant. Public WT2 behavior
is unchanged; the correction is in the qualification parser.

## V3 released after corrected preparation

Both narrow reviews close the V3 notification correction and matching zero-model evidence;
see [C19](2026-11-18-worktree-controller.md). Root independently verifies all92 pins and both
evidence hashes before the distinct one-shot grant. Bounds remain two Sonnet/low roots,
six turns and120s execution per root. No native result is established by that release.

The V2 App partial recording independently passes107 pure/headless assertions and four labelled
renders using unchanged accepted App assemblies. It shows two physical bands, exact controlled
R2 words/head, two R1 deliveries, zero R2 deliveries and two stale roots. Read-only selection and
sequence fences behave correctly. No file/check/task success is inferred. The canonical input's
SHA256 remains `2E3BA9A6379B97F720F47AE5DD3083D8535234425D2FEBF144E0AFC543E36352`.
Command: `& ./.relate/worktrees/app-native-verification-v1/run-partial-v2.ps1`, terminal0,
isolated verifier build0 warnings/errors. This supports partial presentation, not C11 acceptance.

## V3 actual: native replacement reads confirmed

```powershell
dotnet .relate/worktrees/native-qualification-v3/bin/Release/net10.0/Qualification.dll --actual
```

Root original13754 terminates0 with `ACTUAL_CONTROLLED_COMPOSER_QUALIFIED`. Private case
`actual-caf729e2b2ce48b9b47465bdbfe311f5` contains13 applied canonical records: two starts,
two checkout observations, one real initial proposal, one controlled answer/approval, four
tool deliveries, one turn end and two session ends. Both roots have exact correlated native
R1 and R2 tool calls/results. Stale counts after approval/release are2→1→0; notification alone
does not clear stale state. Two physical checkout bands share one Host/store/lease; a second
lease open was refused. No artifact, behavior check, new human input or model-use claim follows.

Both original parents exit0 with positive exit and stdout/stderr joins, without stop requests
or retention overflow/failure. All four retained Stop proxy exits are0. Host/Store/Relate disposal,
retained Relate exit observation (code-1) and writer-lease release are positive; cleanup failures
are empty. Native success is observed within each execution budget; cleanup is not claimed to
have a hard total deadline. Both roots report CLI2.1.327 and model `claude-sonnet-5-5`; serving
provider, availability and use/understanding of the rule remain not reported.

Canonical recording SHA256:
`4E0C555565622A149AC7481C4DB66747DE159CCCFD7189B91F50A03B498A0381`.
Final-facts SHA256: `2A1465196AA5F7AC83214F339D48AECF00758E17ACE05EC11D162A303BFDCE7A`.
V1/V2 remain immutable, unconfirmed and never resent.

## Final App and independent phase acceptance

```powershell
dotnet .relate/worktrees/app-native-verification-v1/bin/Release/net10.0/ControlledRuleChange.ActualNativeSessions.Verifier.dll .relate/worktrees/native-qualification-v3/actual-caf729e2b2ce48b9b47465bdbfe311f5/canonical-recording.json complete
```

The same frozen verifier terminates0 in2.13s without rebuilding:120 assertions, four labelled
headless renders, two roots/bands, two R1 and two R2 deliveries. Every applied prefix is checked;
approval at sequence9 shows stale2, deliveries10/11 change it to1/0. Exact controlled words,
checkout snapshots, actual pointer selection and read-only Inspector/composer are verified.
Input, eight accepted App paths, verifier and copied App assemblies remain unchanged; earlier
partial V2 outputs retain their hashes. Report SHA256:
`1675C6DC378160086322FA7EDC7B973C6C08542B30F0A27FD52C32CE85FA4735`.

Independent `contract_event_review` correctness and `lifecycle_design_review` design/workflow
audits are both closed, with no required findings remaining. Each inspected native/canonical
correlation, current pins/receipts, ownership/cleanup, App metadata and all four labelled images.
Root separately verified92 post-run pins and inspected approval/final renders. Reuse accepted
C17/A10/D13/B11/C18 source/component/integrated build and authored-replay evidence: their code is
unchanged. No current whole-solution count is manufactured from those separate checks.

This accepts C11 and the bounded worktree phase. Not run/established here: native GUI, current
macOS/Linux, a new human approval, model use, generated files/checks/task success, H6 repeatability,
frozen-build recording or full release/submission. Backend availability and serving provider
remain not reported. Other harness work is now eligible; later additions retain their order.
