# Opt-in Claude source qualification

Source-only helper candidate from Main1011011. This Tests-only composition uses production
ClaudeCodingRun and production Host.dll bridge-owned. No product references Tests. C14's
opt-in command, native protocol and production source remain unchanged.

After separate review and runtime authorization, the intended Windows command is:

```text
dotnet tests/Constellate.Recorder.Hooks.Tests/bin/Release/net10.0/Constellate.Recorder.Hooks.Tests.dll --qualify-claude-source --allow-actual-model C:/Users/josla/AppData/Roaming/npm/node_modules/@anthropic-ai/claude-code/bin/claude.exe
```

The command requires exactly that mode, explicit opt-in and one absolute existing native Claude
file; wrappers, relative paths and extra arguments are rejected before execution. The path above
is machine-specific, not a portable installation promise. The reviewed production launcher selects
Sonnet-low, existing login, managed controls, restricted/manual/no-prompts and private MCP. It
inherits no API-key/provider override and performs no controller retry, fallback or approval.
Configured/reported model labels do not establish which model served inference internally.

The helper creates one fresh current-user-private ignored qualification directory under
Hooks.Tests/obj/actual-claude-source/. Relate and Host are real. The synthetic setup session is
explicitly named/labelled synthetic and registers its initial agent-inferred rule through the
authenticated Host /events and /tools/propose_revision paths; no human interaction is fabricated.
The model registration is tools-only, while the observer's Lifecycle/Files credential and setup
credential remain outside its environment. Actual owner SessionStarted is still recorded after
child creation, before stdin, by the accepted production runner.

Trusted ABI is extracted from the tracked fixture/CheckpointLab/LiveSourceRecovery.md importer
interface and importer support-type section. Its document/staged digests are saved privately.
No R1/R2 implementation or exporter source is staged. The fixed task asks the actual session to
read its Mind rule and write exactly one ImportBatch.cs; the rule's words are not in that request.

Raw native output, exact retained frames, immutable source snapshot, canonical before/after
receipts, typed capture facts, source proof and status stay private. Canonical reads are bounded
and paged; saved JSON is bounded. The summary prints only fixed scalar facts, never source,
rule words, identifiers, paths, exceptions or credentials. Exact bridge identity/exit, nullable
normal-disposal ACK, literal exit code and stop attempt remain separate. Source qualification
requires confirmed original ownership/exit, canonical correlation, full digest/source receipt and
completed disposal of the original CLI/Host/store/Relate owners.

The helper STOPS before compilation or execution of generated source. Root must inspect the
immutable snapshot first. There is no call to a source compiler, recovery runner, check recorder,
human composer or approval path. Success would prove one actual emitted source version and its
receipt/closure against explicitly synthetic Mind setup; it would not prove the four-session
story, initial assumption by Chat1, 23/24 or24/24 behavior, human approval, stale query or provenance
to genuine user words. A later full-loop cohort remains separate.

Controlled tests use the same helper composition with the existing synthetic CLI seam and real
Host/Relate/production bridge. They cover explicit dispatch/no accidental invocation and both
qualified/unavailable outcomes with no generated source execution. Their emitted source remains
synthetic and cannot establish actual-model acceptance. Both read-only helper source reviews
closed at a8edd51. The first focused Release run compiled and finished 9 passed/1 failed/0 skipped:
the controlled success case returned unqualified before CLI creation. Its retained private run
contains only partial Git initialization, no staged ABI, and no model/source/bridge events. Its
extra controlled-directory nesting produced a 239-character workspace path. A separate new private
owned case with that same length and identical initializer arguments/environment exited 1 with a
filename-too-long error. Its original process/exit/streams all settled without a stop request;
the failed test directory was untouched. This measures the bounded fixture failure, not general
production long-path support. The controlled test now uses a shorter private owned parent; its
strict proof checks are unchanged. This source correction awaits execution. Full Hooks and actual
inference remain unrun for this helper. Root
owns serialized runtime and will authorize any actual call only after source closure.
