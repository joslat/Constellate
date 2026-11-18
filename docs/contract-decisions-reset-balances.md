# Entered reset balance decision RB1

18 November 2026. Adopted under [delegated build authority](build-authority.md); both independent
[contract audits closed](reviews/2026-11-18-entered-reset-balances.md) before downstream F9 implementation. D15 is accepted at14e8985;
budgets/hand-over remains the sole active phase.

Use the existing SettingsChanged event and canonical receipt/history, not another database or
store operation. This is a workspace-scoped human entry, not a vendor-account fact. No vendor
read, model call or reset action is needed to save or reopen it.

```json
{"resetBalanceProtocol":"claude-user-reset-v1","ResetBalance":{"kind":"weekly","count":2,"expiry":"not-reported","expiresAt":null,"basis":"user-entered","enteredAt":"2026-11-18T19:00:00+01:00"}}
```

The closed grammar allows five-hour/weekly/fable kinds, nonnegative Int64 counts (including0),
and not-reported/at/non-expiring expiry. At requires an ISO timestamp; the other states require
expiresAt:null. Count:null is an explicit clear with not-reported expiry. Omission, fractions,
negative/overflow values, unknown fields/kinds and mixed bootstrap/native payloads are invalid.
The sessionless ClaudeCode/Observed envelope has an actual entry capture time; enteredAt must
match exactly, including its offset. A past expiry is preserved and labelled, not silently removed.

Only an app-owned in-process Host service captures a new mutation, makes its reserved stable
SourceId from an entry interaction id, supplies basis/time and writes through IMindStore.RecordAsync.
There is no new MCP tool, HTTP route or public registration capability. Projection requires
EnteredResetBalances+HostIdentity, observed normalization, reserved host source identity and exact
trusted owner constellate-reset-balances. A claimed user-entered payload without those internal
facts remains raw-only. Retries retain the same captured entry/time/id; changed same-id input
conflicts under the existing canonical equality rules. Do not infer a human-origin attestation
from controlled test input.

Applied entries are canonical ledger setting state; no extra graph entity/schema or store method
is needed. Store requires the bound workspace to exist and atomically commits receipt/disposition.
It must not route these entries to bootstrap. Last Applied Seq wins per workspace/kind, including
explicit clear, regardless of enteredAt order. Read via existing canonical event pages; reopening
must restore the same count, expiry and basis/date. Raw-only entries cannot replace that state.
No rule approval, packet/delivery, session, story count or .mind export changes.

Trusted application-only recorded replay explicitly restores the internal entry role only for an
asserted Applied balance with its reserved host identity. Its replay capability retains Bootstrap,
which a live store refuses. Authored input and recorded RawOnly entries never receive that role.
This restores recorded read-only setting state, not original operational or physical human-origin
authority; composer-word authority remains excluded. No event field selects live replay mode.

Displayed balances use the coherent loaded canonical fence in current-live view and only Applied
entries at or before the selected Seq in history/replay. Later saves/clears never overlay an earlier
view; raw-only entries never win. Verify entry, edit/clear, then seek before/after each change.
Borrowed/history/replay views may show those recorded balances with their recorded basis/date.
App entry controls require its owned, connected, current-live view; borrowed/replay/history views
cannot write. Saving is explicit and serializes its captured attempt; loading/polling/selection
never saves. Failure/cancellation must not announce success, discard a retry identity or publish
after owner closure. Display all three kinds, entered basis/date, exact count then at most4hearts
(one struck at0). Clearing says not reported. Expiry never decrements the saved balance. Keep this
human entry separate from current vendor allowance availability and unverified coding-account match.
No reset spending, automatic replenishment, account mapping, login, payment or hand-over in RB1.

F9 exit needs contract tests and both reviews first, then host/store real-Relate retry/reopen/
unauthorized-input coverage, headless App input/read-only/cancellation/closure coverage and two
final technical audits. Preserve the original D15 helper failure; use awaited async headless
disposal in new controlled verification, with final success recorded only after cleanup.
