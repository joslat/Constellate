# Initial assumptions in the real four-chat run

Decision: use the existing actual model/MCP proposal path for each initial assumption. Do not
weaken the live store's Bootstrap prohibition or load a replay into the operational ledger.

The actual importer context first introduces import.checkpoint through propose_revision with
empty evidence, then calls read_decision and writes from that issued rule. The control context
similarly introduces/reads summary.format. Common system instructions may state the demo's
initial assumption and fixture interface, but never the later R2 user sentence or canonical source.
These extra setup calls remain actual model actions, not controller-created fictional deliveries.

Independent source review by contract_tool_review verified LedgerCommands/ProposeEventAsync and
Tools.md: a first proposal in a fresh key becomes an agent-inferred IsHead=true revision. The app
excludes that installed head from pending approval gates. A real observed/registered SessionStarted
must precede the tools; verify actual proposal basis/head and the actual packet before accepting
the source write. Scope is a fresh isolated run, never replacement of existing user rules.

This preserves read-R1/write/fail/propose/human-words/fresh-read-R2/pass. If actual model calls are
missing, misordered or produce a different recovery outcome, retain that result; do not rewrite
bytes, substitute fixture code or manufacture23/24. Proposals are not idempotent: after an uncertain
initial call, inspect the actual head instead of blindly proposing again. Later head replacement
still requires check evidence and real human composer words. No new store operation, contract,
approval route, fake session or model action ran in this planning review.
