# Owned AHP preflight and recorder portability

C implementation ec83ffe is integrated. The read-only public observer keeps its existing API;
private RPC transport is shared with a separate single-attempt empty-session launcher. The
launcher mints cleanup authority only after correlated creation success and validates actual
provider, session/chat membership, workspace and empty state before emitting a private binding.

Independent correctness reviewer contract_tool_review identified three issues and closed them
after fixes: creation/disposal ownership race, empty-history proof based on a projected empty
turn list, and ignored chat scope overrides. Root's independent design review also identified
the lifecycle gap and accepted the corrected boundary: one private transport, a read observer
and narrowly owned control; no general action/auth/approval API. Shared awaitable disposal and
the operation gate serialize ownership publication/cleanup. Bounded1-turn snapshots reject
history cursors, active/pending work and malformed/conflicting scope values.

The owner reproduced four failing regressions, then ran the full AHP suite:53 passed,0 failed,
0 skipped. Published helper acceptance:4 passed, exit0,12.3979seconds. The macOS fixes shorten
socket test names and resolve every physical temporary-root ancestor before unchanged helper
state capture/verified cleanup. The correctness reviewer accepted both repairs; remote rerun
is still required. No reference project or published package was changed.

The sole actual live creation reached its60-second deadline without an acknowledgement. It
was not retried. A passive catalogue read saw34 sessions/3Copilot and no exact isolated-workspace
match; provisional sessions may be hidden. Original nonce and reverse-request counters were not
retained, so they are not reported. No owned handle/binding/cleanup success or B grant/harness
connection is claimed. No prompts/tool actions were sent and existing sessions were untouched.
See the full [preflight evidence](../../src/Constellate.Recorder.Hooks/OwnedSessionPreflight.md).

Next: preserve an original-attempt ticket and sanitized reverse-request counters before any
new controlled live attempt; recover ownership only from positive authenticated proof bound
to that ticket. The current uncertain outcome does not authorize arbitrary adoption/disposal.
UI/live capture, latency and the complete live loop remain open. Whole C is not complete.
