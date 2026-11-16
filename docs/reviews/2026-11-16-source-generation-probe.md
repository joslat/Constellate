# First actual source-generation probe

Status: fixed error diagnostics and public entry paths are reviewed/integrated; combined967 tests
pass. The fifth fresh attempt reports HTTP402 and SDK Quota/QuotaExceeded before MCP or source.
Further model attempts await changed quota availability. Owned cleanup confirms; repository work continues.
Follow the reviewed
[two-role integration plan](../tracks/live-source-integration.md).

## Scope and dispositions

The three ignored coordinator files are under .relate/sdk-source-preflight: Program.cs,
GenerationPrompts.cs and sdk-source-preflight.csproj. They are diagnostics, not the public production
startup command; that deliverable remains open. No generated source or transcript enters Git.

One fresh host/Relate/owned SDK run executes importer then control, using only the accepted public
facade. It preserves original facts, actual file callbacks/receipts and immutable snapshots. The
control reads its exact key, proposes only on definite not_found and gets only its pure interface.
No prompt retry, human approval, source compilation, canonical source substitution or native UI
path exists. It ends awaiting manual source inspection before the independent fixture runner.

Correctness contract_tool_review found a required failure-reporting defect: event/source counts
were initialized to0 but populated only after both executions, so early failure could misreport
unobserved records as zero. Explicit full-pagination/source-verification flags now gate nullable
CanonicalEvents/VerifiedSourceVersions. Unrun PresentationVerified is null. Actual returned file
receipts are separately counted and retained with completion flags in a private manifest, including
on failure. The original failure is preserved; teardown independently attempts coding, host, store
and Relate, keeping receipt clients alive through coding cleanup.

Correctness recheck closes with no remaining required findings. Design lifecycle_design_review
also accepts the three-file scope and the reporting correction, with no required findings. Both
read source only; neither built, tested or ran native/auth/model/UI actions. Ignored-file status
was checked. Unknown control-audit and native-tail coverage cannot become complete isolation/tail
claims; reported-timestamp-to-receipt deltas are not independently measured transport latency.

Reviewed SHA-256 values, read with Get-FileHash -Algorithm SHA256:

| File | SHA-256 |
|---|---|
| Program.cs | 183A6D386B08DE8587575EA8B72780C0FA9DBA8503A1413212AC67B2FB27E8E0 |
| GenerationPrompts.cs | 03A2DB84ED971099992A85ECE453A5EEB1183124075F3CA13B3F78C909F240E7 |
| sdk-source-preflight.csproj | 6FEBE977D66FD481ACCADFC57040C715A08D1D56AC1672A28E8ED0141DD8DD15 |

Next: finish/review/integrate C; compile this helper against that exact API; resolve build issues
and review material changes; run one fresh generation attempt. Inspect the actual bytes before
any exact-source recovery experiment. No model-generated artifact or recovery outcome is claimed.

Coordinator now runs `dotnet build .relate/sdk-source-preflight/sdk-source-preflight.csproj -c Release
--verbosity quiet` on e8d887d: exit0,0 warnings/errors,3.58seconds. No source change from the
reviewed hash freeze was needed. Actual `--generate` execution remains next, after the verified
combined solution/replay and separate actual no-model production startup.

## First actual send: rejected before source generation

Coordinator runs the reviewed helper once on entirely fresh owned state:

```powershell
dotnet run --project .relate/sdk-source-preflight/sdk-source-preflight.csproj -c Release --no-build -- --generate
```

The command exits1 at execute-Importer,5.39seconds. Original SendAcknowledged=true, but its first
HTTP request is denied: HttpRequests=1, HttpDenied=1, McpDenied=0. SDK-mapped native session matches
the original handle. No valid HTTP AgentId/AgentInvocationId/ParentAgentId is reported by the fixed
diagnostics; those booleans do not distinguish absent fields from malformed values. The gate's
required valid root AgentId therefore cannot pass. No provider forwarding/source write/control
send, generated source, fixture compilation, human input or UI is claimed.

Importer remains Unconfirmed/WasUncertain=true; later roles stay NotStarted. Abort, accepted source
drain, recording receipts, exact native deletion, every bridge stop and runtime shutdown acknowledge.
Recording reports61 committed observations,0 pending/overflow/unavailability; full canonical event
collection/source verification remain null because the helper did not reach those stages. All four
original sessions close. Read-only scoped checks confirm0 remaining owned processes/descriptors.
Sanitized intent inspection finds an abort but no user/assistant message kind; denial may precede
emission, so this is not evidence for weakening message correlation or changing System provenance.
Native-tail completeness remains not reported. The failed run is retained, never retried/adopted.

Next: inspect pinned optional actor semantics and the existing root-only/no-child capability set.
Propose the smallest justified compatibility change under the delegated authority, independently
review it, add regressions and repeat full affected checks before a **new** owned native attempt.
Exact original-session routing and reported child/conflict rejection remain mandatory; missing
actor identity must stay not reported. Do not fabricate actors or relax message correlation from
this pre-emission failure. Production source acceptance and the full human story remain open.

## Second fresh send: HTTP passes, MCP permission denies

After reviewed1c8805f is integrated in a947896,879 solution tests and authored replay pass; the
same reviewed generation helper rebuilds with0 warnings/errors. Run the --generate command above
once on new owned state. Original30016 handle is polled to terminal: exit1,12seconds, at
execute-Importer. Send acknowledgement, exact message and assistant response correlations and
observed idle are all true. HTTP requests3, HTTP denials0, last actor state Valid, parent NotReported.
This clears the earlier gate on this run; it does not retroactively identify the old missing field.

McpDenied=1 makes the attempt unconfirmed and blocks Control. Sanitized observations show a
root list_decisions call, one tool completion, then a root propose_revision call. Both starts report
fixed server constellate-private-mind and the raw MCP names, while model-facing ToolName values
are constellate-private-mind-list_decisions and constellate-private-mind-propose_revision. No agent
or parent-tool attribution is reported. These native tool fields do **not** prove which ToolName,
managed marker or program context the distinct permission callback supplied; no prefix guess or
approval-policy relaxation follows from them.

No source callback/file, control send, generated-source execution, human input or UI occurs. The
failed attempt retains its actual facts:103 accepted committed observations,0 pending/unavailable/
overflow, abort/source drain/recording receipts/deletion/bridge/runtime acknowledgements. All four
original sessions close; a scoped read-only check confirms0 remaining processes/descriptors.
Full canonical collection/source verification remain null because the helper never reaches them.
Native-tail completeness remains not reported. Preserve this run unchanged as well.

Next: source-only investigation of the SDK permission mapping. If actual denial fields are not
observable, add narrowly fixed, secret-free reasons/comparisons without widening authority, test
and independently review before another fresh ordinary task attempt. Actual prepared metadata
may support an exact identity mapping; the native names above are not permission-field proof.
Raw managed human-required, reported child/program, wrong-session and invalid-call guards stay.

The separate exact-source checker now compiles with0 warnings/errors and passes independent
correctness/design source reviews with no required findings. It remains unrun: there are no
generated source bytes to inspect or execute. Its --after-source-inspection route validates the
successful generation manifest, canonical role/ID/digest and immutable bytes before calling the
existing exact-source experiment/check recorder; it contains no canonical source substitution.

## Third fresh send: exact permission identity is observed

After diagnostics-onlycdffe79 is reviewed/integrated in6d22b7f,888 solution tests and replay pass
and the helper rebuilds. A new --generate attempt on fresh ownership exits1 in12.97seconds;
original2711 handle is polled to terminal. Importer message/response/idle correlations pass,
HTTP requests3/denials0. No file/control send/source execution/human input/UI occurs.

The fixed permission diagnostics now identify ToolMismatch. Its single callback is active MCP,
matches the original session and fixed server, has allowed program scope and a valid call id.
The raw managed-human-required marker is null, not a claimed false/raw-field absence. Its ToolName
matches0 raw allowlist names and **exactly1 actual validated prepared MCP model-facing name**.
This establishes the permission identity comparison that the prior native ToolCalled names alone
could not prove. It does not justify a constructed prefix, generic name match or managed approval.

MCP requests1/allowed0/denied1 keeps the attempt Unconfirmed and blocks every later role. Accepted
recording103 from the prior run is not reused: this fresh run confirms102 committed observations,
0 pending/overflow/unavailability, abort/source-drain/receipt/deletion/bridge/runtime acknowledgements.
All four native sessions close; scoped process/path checks confirm0 remaining processes/descriptors.
Canonical collection/source-verification remain null; native-tail completeness is not reported.
Retain this failed run unchanged.

Next: review a narrow permission-identity amendment using only the four exact privately copied
prepared MCP names backed by the approved server/tool metadata. Preserve original wire call-id
immutability and every managed/program/session/child/capacity/lifetime guard. Unknown, custom-source
or ambiguous metadata names gain no permission. Code, regression tests and both independent reviews
must precede a new native attempt; no prior resource is resumed or adopted.

## Fourth fresh send: native error before MCP

After the reviewed exact prepared-name amendment a3bacdc is integrated in df7f4eb,939 solution
tests and authored replay pass. The unchanged reviewed helper rebuilds with0 warnings/errors.
The same --generate command runs once on entirely fresh ownership and exits1 after8seconds at
execute-Importer with IOException. SendAcknowledged and MessageCorrelated are true; root response
and idle completion facts remain false. HTTP requests2/denials0; MCP requests, allowed and denied
are all0. The new permission-name route was not exercised by this attempt.

Read-only inspection of sanitized observations shows user.message, assistant.turn_start,
assistant.turn_end, session.error and then session.idle. The error is recorded at14:11:50.546+01:00.
Later idle does not repair the latched failure. The original SDK error data was deliberately omitted
by the existing sanitizer, so provider/authentication/entitlement/transport causes are not established.
No retry or permission change follows from this evidence.

Importer remains Unconfirmed/WasUncertain; Control, Proposer and Fixer remain NotStarted. No file
receipt, generated bytes, source execution, human input or UI occurs. The retained manifest has
CanonicalReadComplete=false and CaptureVerificationComplete=false; full canonical/source counts
are not claimed. Recording confirms73 committed observations,0 pending/unavailable/overflow,
accepted drain and receipts. Abort, original deletion, all four session/bridge stops and runtime
shutdown acknowledge. Scoped read-only checks confirm0 remaining owned processes/descriptors.
Native-tail completeness stays not reported. This fourth failed run remains untouched.

Next: a diagnostics-only C increment adds fixed HTTP status/fault categories and immediately
sanitized typed SessionError facts through the bounded observation path. Retain no arbitrary error
strings, messages, stacks, provider values, URLs, request headers or bodies; keep ledger/outbox
payloads and all permission/failure decisions unchanged. Include regressions and independent
correctness/design reviews before another fresh native task. Model catalogue policy cannot prove
successful inference or this failure's cause and is outside this increment.

## Fifth fresh send: reported quota failure

After reviewed cd6639e is integrated in246eff9,967 solution tests and authored replay pass. The
unchanged reviewed probe rebuilds with0 warnings/errors; all three source hashes match. Root runs
the same --generate command once on new ownership. Original11383 is polled to terminal: exit1,
9.39seconds, execute-Importer/IOException and CleanupFailure=null.

The new fixed facts report two HTTP responses, last status402 (validated), with no forward/body
fault or unexpected native cancellation. One accepted native error reports DataReported=true,
ErrorType=Quota, ErrorCode=QuotaExceeded, StatusCode=402 and SubmittedMessageMatches=true.
These are the SDK's typed classifications for this actual request; they do not identify account,
billing configuration, remaining amount or reset time. The previous omitted error is not
retroactively classified from this run.

Send acknowledgement/message correlation are true; root response/idle completion remain false.
HTTP requests2/denials0; MCP requests/allowed/denied all0. The prepared-name permission route still
is not exercised. Importer stays Unconfirmed; the other three roles stay NotStarted. No source
receipt/bytes, fixture compilation, measurement, human input or UI occurs. Full canonical/source
stages are unreached and remain null/false rather than claimed successful zero counts.

Recording confirms73 committed observations,0 pending/overflow/unavailability, accepted drain
and receipts. Abort/source drain/original deletion, all four bridge/session stops and runtime
shutdown acknowledge. Scoped CIM inspection excluding the monitoring process confirms0 owned
processes and0 connection descriptors. Native-tail completeness stays not reported. Preserve this
fifth failed run unchanged.

Do not repeat inference or change permission/authentication paths to bypass this reported quota.
Another task attempt requires evidence that quota availability changed. Continue production
workflow, controlled tests, reviews and native crash investigation independently. The exact-source
checker remains unrun because no generated bytes exist. No user account/billing/UI action is taken.
