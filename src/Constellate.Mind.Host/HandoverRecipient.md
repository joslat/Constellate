# C21 recipient transport and exact issued results

Accepted with C21 on 18 November 2026 after both final source/integration/native evidence audits.
Current Host 140 / Recorder 167 checks, clean build/authored replay and one actual task-only
recipient receipt qualification pass. The dated component draft below preserves its earlier state.

This increment follows accepted B9/a70c031. StdioBridge now negotiates the authenticated
upstream's tool names once during its bounded startup. Only the known normal-four or recipient-two
catalogue is accepted; unknown, mixed, duplicate or incomplete names refuse startup. The proxy
serves the corresponding fixed local schemas/allowlist. An immutable registration determines scope;
no descriptor field, native metadata or tool text can select another session or grant a tool.
Existing envelope forwarding and application metadata/cancellation behavior remain unchanged.

Canonical read_decision receipts identify packet/revision ids, not the entire returned Revision
snapshot. Generic recipients cannot compare with a preselected head, because a legitimate rule
may change around their read. HandoffService therefore retains a defensive snapshot of each
acknowledged recipient Packet. Owner-only ReadIssuedPacketAsync(id) returns that exact read-time
result, including words/basis/state/IsHead, without a new read/delivery or transport route. It
does not consult the current head. Recorder remains Contracts-only through a trusted delegate.
Native results still require canonical context/key/recipient receipt correlation before Root/App
can call ConfirmNativeReadsAsync. A conflicting reused packet id cannot replace the first result.

The service serializes these lookups with existing workflows and applies the same cancellation/
closed publication guards. A read that commits but returns after cancellation is not acknowledged
or cached as successful. The committed ledger fact is retained. Results remain available after an
observed recipient exit for correlation, and cease to be callable after owner closure.

Two genuine controlled stdio RED cases are retained in .relate/handover/stdio-red-v2:0passed/
2failed. They demonstrate the recipient's wrong four-tool catalogue and acceptance of an unknown
upstream catalogue. An earlier attempt failed test compilation on delivery/transport types; that
failure is retained separately and is not production RED evidence. Controlled tests also cover
read-time snapshots across a later controlled composer head change, immutable caller results,
conflicting packet ids and late canceled reads. Current expanded verification/source audits are
pending. No model, account/reset, native UI/CUA or reference-project execution ran.
