# C9: owned root-hook recording

29 November 2026. Selected after native tool recording accepted at51b6c5f. This remains the sole C9
implementation package. Preserve owned-file8/8, nativeM25 and all prior evidence. No paid/native-model
run is selected: shared estimated allowance4.99/5,0.01 remaining, actual charges unknown.

## Required production behavior

Ordinary ClaudeHandoffRun can explicitly select recording of actual root UserPromptSubmit and Stop
hook notifications through sealed private helper files, the existing durable recorder and a trusted
Host callback. Hook JSON is not stream-JSON output and must carry its own closed provenance grammar.
The hook records notification receipt, not turn completion, task success or process exit. Missing,
interrupted or blocked turns remain unreported; never synthesize a Stop from EOF or assistant text.

Official reference: https://code.claude.com/docs/en/hooks#userpromptsubmit and #stop (read29November).
Prompt submission hooks run before model processing; another hook can block them. Stop callbacks can
continue the conversation and are absent for some interruption/error paths. Their native prompt UUID,
when supplied, provides correlation; absence stays absent. Print no hook stdout or context/decision.

## Closed provenance contract (Root-owned)

A payload contains only Hook. Its event is HarnessObserved, harness ClaudeCode, non-null session,
and basis Observed. Hook requires protocol=claude-code-root-hook-v1, run, ordinal, receivedAt,
frameDigest, frameBytes, event and nativeSessionId. Events are exactly UserPromptSubmit or Stop.
Optional nativePromptId is a nonempty UUID when present; absence/null stays unreported. Stop requires
boolean stopHookActive; UserPromptSubmit forbids that field. No prompt/reply body, file, packet,
Interaction/approval, tool, lifecycle or child authority enters this metadata grammar.

receivedAt is the observer's actual intake timestamp, equal to SceneEvent.At; it is not a native
emission timestamp. Frame SHA256 and byte count bind bounded original stdin retained privately.
Metadata never projects, even under all capabilities. Existing stream-JSON/authoritative contracts,
store schema/port, exact composer words and Host-only writes remain unchanged. New contract validation
gets focused tests and both independent reviews before downstream implementation relies on it.

## Wiring and boundaries

Root owns Contracts/tests, minimal trusted Host configuration/admission/tests, shared wiring and
records. Track C owns Hooks source/tests inD:/cq/as1/c, codex/c20-root-hook-observations. Host tree is
D:/cq/c16/b, codex/b13-root-hook-observations. Both start51b6c5f, with accepted runtimes archived and
inactive build outputs cleaned. Authors never execute/build/test/Git/models or access credentials.

Reuse private staging/ACL/hash seals and CliEventRecorder's immutable intents, original sink tasks,
recovery and frozen results. Add explicit hook provenance; do not pass native hook input to the
stream-JSON event factory. No generic plugin/watch service, new database, global/root harness settings,
new credentials, App change, permission decision or transcript import. Default behavior stays intact.
Selected recording requires explicit private raw retention, no raw bodies/config/env/key dumps in
reports or Git. Hooks receive no Host/ledger authority; clear inherited credentials before managed
input/config/file work, preserving existing documented OS-isolation limitations.

Validate bounded original stdin, duplicate keys, event-specific authority fields, exact checkout,
root native session from validated initialization and non-child scope. Do not publish a hook merely
because a private file exists. Retain admitted immutable candidates, publish only a validated prefix,
close new admission at SessionEnded, allow only exact already-admitted recovery afterward, and join
original pumps/sinks before end/disposal. Missing prompt IDs or stop pairs are never fabricated.
Preserve existing Stop control behavior and all file/recovery/newer-user-edit protections.

## Exit checks

Small meaningful RED, bounded implementation, affected checks, simultaneous correctness/design
reviews. Real controlled helper child processes must use actual launcher hooks, actual Host/Relate,
two prompt IDs/stops, immutable raw-only receipts and store reopen. Cover default isolation, scope/
child/tamper/duplicate-candidate/unknown pair/missing pair/cancellation/lost reply and original joins.
A repeated native invocation without a native invocation ID is another literal observation, not proof
of a new turn or a duplicate; recovery of the same observer candidate keeps its exact source identity.

A controlled test is not installed-native acceptance. That later gate remains explicitly open until
an authorized affordable actual run exists. Git proof/watching, genuine occurrence-to-store latency,
automatic attachment, broader harnesses, Unicode fidelity and UI/human/platform/release remain open.
No full solution qualification repeat is selected without a concrete integration question.