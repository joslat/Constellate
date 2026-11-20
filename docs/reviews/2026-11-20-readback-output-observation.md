# A8: readback output timing observation

20 November2026. This is the sole active diagnostic extension inside qualification, following
accepted A9 capability atdbb7cfc. The [earlier full Windows Store299 run](2026-11-20-build-resumption.md)
remains failed298/1/0; its native exact-words reader stayed live until20s and was reaped. Its
one post-cleanup JSON row does not locate output arrival or establish native success.

## Frozen change

Owner preserves accepted A9 draft in stash3936fa457cf74b04399b503337a8db54dfad0ca1, then uses
track/readback-first-line-observation fromdbb7cfc. The two-file freeze is
AD87365308547116339ED5549E1A61DCFEE84DFA5703B661CEB5DF91829AE362:

- StoreBehaviorTests.cs:FA5AAB759A27E391BD8657D8DA94342DE1AF6B1ABE2B3FBD806BBD0B4D941E40.
- ReadbackTimeoutDiagnosticsTests.cs:3B242EF39A0660C31C8F178DAC09C6F4DDB7EC6A0319122F5736FFB366DB0231.

The existing sole stdout reader is a ConfigureAwait(false) chunk loop preserving all characters.
Its guarded observation records the first LF-terminated line's elapsed milliseconds and total
characters. Snapshot these before original cleanup. CRLF and split surrogate pairs stay intact;
EOF alone is not an LF-terminated line. An observer/clock failure leaves unknown timing and must
not replace the original read/exception. No source text/values are added to the public report.

Query/parameters/read-only mode/stdin closure,20s deadline, strict zero-exit acceptance and the
original child/reap/pipe joins are unchanged. No production, API, contract, dependency, telemetry,
scheduler or retry changes. This is observation, not a native reliability repair.

## Controlled verification

Command: `pwsh -NoProfile -File .relate/recovery-2026-11-20/readback/run-windows.ps1 -Stage Controlled -Attempt v1`.
Root40456 is terminal0: clean build0warnings/errors8.38s, diagnostic class14/0/0 in1.1320s,
including four new controlled cases.471 source pins and launch outputs remain unchanged.
TRXSHA23CA133EDA18D2CCC5DCC5F3318ED01EEFA1BDD2B1967CBEE74EC3225DDE46F4.
Held-EOF checks prove a line can be observed without completing the original reader; exact
CRLF/Unicode/unterminated text survives, no-LF timing stays unknown, and a failed clock cannot
replace the original reader failure or manufacture a later first-line time.

Both independent source reviews are active. The single planned native pool is exactly the two
ReadMind callers: MarkdownReadbackPreservesOriginalIdentityAndExactApprovedWhitespaceAndNewlines
and MarkdownNamesDoNotCollideForCaseOrSanitizationAliases. It has not run yet. Preserve its first
failure; if quiet, stop this experiment with the cause unproved. Do not repeat whole Store/solution
logging runs or turn partial stdout into success. Native Linux/macOS, full regression, phase,
frozen-recording/final-artifact and release acceptance are not supplied by these controlled tests.

## Source reviews and single native pool

Independent correctness and design source reviews both accept the exact two-file freeze with
no required findings after reading the diff and the14 unique linked controlled passes. They
confirm one reader, preserved text, synchronized/failure-isolated scalar facts and unchanged
native acceptance/cleanup. First-LF time is parent-observed against the helper clock, not native
emission time, valid JSON or successful native exit. Both permit only the declared pool once.

Command: `pwsh -NoProfile -File .relate/recovery-2026-11-20/readback/run-windows.ps1 -Stage Native -Attempt v1`.
Root51268 is terminal0:2/0/0 in41.9586s, clean build0warnings/errors1.50s. Both intended methods
have individual linked results. Source471 and launch outputs remain unchanged.
Native resultSHABF1B64BD1A010DFC131A514B8E3394DB6BD002A6D22ABD1DEDC6F1EDFE88C6F0;
TRXSHA AF296D051F99E8958731D06FAC7CB620DD166FDEF01391128C075C8D874D00E1;
source pre/postAEBB5B54FDEC529D970D4F3C41C0224A42D474BB0719FFEBC27794525ECF6AD3.
Controlled resultSHA19FF3CF9F25E72406FBED8D8D82A1A52C1D8C4849C6422A9ADB081F2429BBA3F.

The recurrence does not reproduce; failure-only observations do not supply a new native timing
fact. Stop this experiment. The earlier full Windows Store298/1, native wait cause and required
regression/portable release acceptance remain open. No whole303-case Store or solution, native
Linux/macOS, new recording/model/UI, telemetry/worker/timeout change or repin is run here.
The same independent reviews are being extended with this final evidence; no additional
unchanged-source approval round is required.

Both final evidence extensions now close with no required findings. Correctness and design
independently verify unchanged source,14 controlled and the two intended native linked passes,
TRX/result hashes and stable source/output inventories. Accept only this diagnostic increment.
The earlier Windows298/1 remains required/open; the quiet pool is no causal finding or repair.
No further runtime is requested for unchanged observation code.

## Bounded upstream source audit

Primary upstream metadata now lists Relate1.2.0 (20November) and1.1.0 (17November) after1.0.2.
The [1.2.0 release](https://github.com/relatedb/relate/releases/tag/v1.2.0) changes the engine-sidecar
directory and requires an initial writable adoption before read-only use of older stores. This
is a compatibility concern, not a reason to silently replace Constellate's checksum-pinned1.0.1.
[PR260](https://github.com/relatedb/relate/pull/260) describes Windows static-CRT/install/startup
deployment changes; it does not document this readback-timeout repair.
[PR505](https://github.com/relatedb/relate/pull/505) changes telemetry delivery/exit budgets while
retaining the local-write query-session exit policy; it likewise supplies no established cause
or repair for the observed1.0.1 wait. Bounded Windows/hang issue searches find no matching report;
that is not an exhaustive proof of absence. No binary/configuration/telemetry change or new
native experiment is selected from this source audit.

Final regression, native macOS/B7, phase and release gates remain open. Read-only review of the
next independent reusable packaging-tool capability is now in progress; H5's existing freeze
edge remains unchanged until an explicit recorded amendment. No packaging implementation begins
under this diagnostic's acceptance.
