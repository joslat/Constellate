// goose only (demo/outside/goose.rl). The headline for block/goose: AGENTS.md and the Copilot code-review
// instructions describe the keyring differently. The Copilot review rule "What Our CI Checks" and AGENTS.md's
// "Test" rule, the line of each that names the keyring, when each rule's current text was written, the first
// revision of the Copilot rule that holds its keyring line (a variable-length path back over SUPERSEDES), when
// ci.yml was last changed, and the commits made under a brief that held both texts.
// Observed at fa09753: on 2026-10-09 3a17633 added "export GOOSE_DISABLE_KEYRING=1  # avoid system keyring prompts"
// to AGENTS.md's Test rule (its earlier words had no KEYRING). Copilot's rule still says "- Installs system
// dependencies (libdbus, gnome-keyring, libxcb)", a line in the rule since 2025-11-11; the rule's current text dates
// from 2026-07-02. ci.yml was last changed by 7388c7c on 2026-11-23. 370 commits, 2026-10-09 to 2026-12-04, were
// made while both texts stood.
MATCH (:Decision {key: '.github/copilot-instructions.md|### What Our CI Checks (`.github/workflows/ci.yml`)'})-[:HEAD]->(copilot:Revision)
WITH copilot, [l IN split(copilot.text, '\n') WHERE l CONTAINS 'keyring'][0] AS copilotSays
MATCH (copilot)-[:SUPERSEDES*0..]->(earlier:Revision)
WHERE earlier.text CONTAINS copilotSays
WITH copilot, copilotSays, min(earlier.at) AS copilotLineSince
MATCH (:Decision {key: 'AGENTS.md|### Test'})-[:HEAD]->(agents:Revision)-[:SUPERSEDES]->(agentsBefore:Revision)
MATCH (agents)-[:INTRODUCED_BY]->(changed:Commit)
MATCH (:File {path: '.github/workflows/ci.yml'})-[:LAST_CHANGED_BY]->(ci:Commit)
OPTIONAL MATCH (c:Commit)-[:MADE_UNDER]->(b:Brief)
WHERE EXISTS { (b)-[:INCLUDES]->(copilot) } AND EXISTS { (b)-[:INCLUDES]->(agents) }
RETURN left(copilot.at, 10) AS copilotWordsFrom, copilotSays, left(copilotLineSince, 10) AS copilotLineSince,
       changed.day AS agentsChangedOn, changed.short AS agentsChangedIn,
       [l IN split(agents.text, '\n') WHERE l CONTAINS 'KEYRING'][0] AS agentsSays,
       agentsBefore.text CONTAINS 'KEYRING' AS agentsSaidItBefore,
       ci.day AS ciLastChanged, ci.short AS ciLastChangedBy,
       count(c) AS commitsMadeUnderBoth, min(c.day) AS firstDay, max(c.day) AS lastDay;
