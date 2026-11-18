# WT2: root Stop notification followed by a real rule read

18 November 2026. Accepted under standing build authority after
[B11's tests and independent reviews](reviews/2026-11-18-worktree-host.md), before C11's native adapter depends on it. Complements
[WT1](contract-decisions-worktrees.md); adds no ledger operation, model tool, approval or queue.

## Trusted composition

The existing application owner selects the injected workspace store, its writer lease and
`MindHostOptions.WorktreeHome`. Host validates that home as an ordinary Git checkout. It does
not prove an injected IMindStore's OS lease or database path through the store port, and opens
no additional store. This is a trusted composition boundary, not a request-body assertion.

`WorktreeObservationBinding.DiscoverAsync(expectedHome, checkout, observedAt)` positively
discovers physical common/admin bindings and retains its original labels/time. Attach it to
`SourceRegistration.WorktreeObserver` in process. `MindHost.ObserveWorktreeAsync(source)` is
application-only and writes WT1 through the single store writer. Fresh physical validation
precedes each observation/retry; current branch changes never rewrite the original snapshot.
The snapshot describes Git state at discovery time, at the trusted caller's observation instant.
It can precede process start and the association write. Later validation does not resample labels
or attest the model's start-time/current branch or branch use; the owner binds the launched root
to the verified physical checkout. No time resampling, new API or branch-equality rule is implied.

Root Stop is a separate opt-in: `SourceRegistration.ClaudeRootStop` binds the native root id.
It requires Claude Code, the checkout binding and a dedicated credential with no external event
capabilities or agent tools. The public source capability mask is unchanged. Model/body fields
cannot enroll a root, choose a database/home, write an association or grant approval.

## Normalized private callback

Authenticated `POST /hooks/claude/stop` accepts exactly:

```json
{"nativeRootId":"registered-native-id","hook_event_name":"Stop","stop_hook_active":false}
```

No canonical session/workspace/path/revision/text field is accepted. The native adapter must
validate/normalize the actual provider callback; this normalized shape alone does not prove
that Claude invoked it. Native callback qualification remains C11 work.

The host freshly validates physical scope and an applied, observed, original live root plus
its exact applied checkout association. Derived children, closed roots, missing associations,
foreign tokens/native ids and redirected/missing physical metadata cannot select a recipient.
Recursive `stop_hook_active: true` returns `{}` after scope validation, preventing a stop loop.

For a normal stop, list current approved heads and find this root among each key's
stale holders. Revalidate physical/live scope before returning. No changed keys returns `{}`;
otherwise return `{"decision":"block","reason":"..."}` containing a fixed request to call
`read_decision` for the JSON-encoded key list. No revision words, packets or invented receipt
are returned. More than16 keys or an8192-byte UTF8 reason fails closed with payload_too_large;
there is no silent truncation or claim that every update was delivered.
Basis remains provenance; an approved observed head is eligible too. This notification neither
changes its basis nor grants approval authority.

## Delivery, races and failure

The Stop operation uses read-only store methods. It must not call ReadDecisionAsync, RecordAsync,
approval or any other writer. A successful HTTP/helper reply or repeated callback changes no
delivery and does not clear staleness. A failed/lost reply leaves durable revision/recipient state
available for a later callback; no generic queue or automatic model resend is created.

Only the session's actual authenticated `read_decision` issues its existing Packet/RECEIVED
record. Its current-head selection and issuance semantics remain unchanged. A concurrent approval
can make that read newer than the notification's observation; never promise a frozen revision id
or model usage. A root closing during stale checks is rejected by the final live-scope check.
Qualification needs both native Stop evidence and the correlated real MCP packet return, followed
by truthful App stale state and positive owned process/pipe/store cleanup.

Applied/Observed recorded worktree history may reconstruct a presentation replay binding.
Raw-only/authored history never upgrades, and observer credentials/native runtime authority are
not reconstructed. The original story, words, stale-work query and provenance remain unchanged.

## Current verification state

Initial route/replay, approved-head policy and receipt-integrity REDs are retained. The final
shared receipt guard checks both returned Event.SourceId and Receipt.SourceId because canonical
content excludes SourceId. Final author54 and Root integrated55 pass, with stable source hashes,
both reviews closed, clean solution build and authored no-UI replay. Root's55 includes real Git,
Relate/restart, controlled MCP transport and replay after the repair. Prior53/full313 retain their
pre-repair scope. Native Stop/model, GUI and full C11 qualification remain unrun.
