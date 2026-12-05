// goose only (demo/outside/goose.rl). The headline for block/goose: two harness files, two descriptions of the
// test setup. The Copilot review rule "What Our CI Checks" and AGENTS.md's "Test" rule, the line of each that
// names the keyring, when each was written, when ci.yml was last changed, and the commits made under a brief that
// held both texts.
// Observed at fa09753: on 2026-10-09 3a17633 added "export GOOSE_DISABLE_KEYRING=1  # avoid system keyring prompts"
// to AGENTS.md's Test rule (its earlier words had no KEYRING). Copilot's rule still says "- Installs system
// dependencies (libdbus, gnome-keyring, libxcb)", words from 2026-07-02. ci.yml was last changed by 7388c7c on
// 2026-11-23. 370 commits, 2026-10-09 to 2026-12-04, were made while both texts stood.
MATCH (:Decision {key: '.github/copilot-instructions.md|### What Our CI Checks (`.github/workflows/ci.yml`)'})-[:HEAD]->(copilot:Revision)
MATCH (:Decision {key: 'AGENTS.md|### Test'})-[:HEAD]->(agents:Revision)-[:SUPERSEDES]->(agentsBefore:Revision)
MATCH (agents)-[:INTRODUCED_BY]->(changed:Commit)
MATCH (:File {path: '.github/workflows/ci.yml'})-[:LAST_CHANGED_BY]->(ci:Commit)
OPTIONAL MATCH (c:Commit)-[:MADE_UNDER]->(b:Brief)
WHERE EXISTS { (b)-[:INCLUDES]->(copilot) } AND EXISTS { (b)-[:INCLUDES]->(agents) }
RETURN left(copilot.at, 10) AS copilotWordsFrom,
       [l IN split(copilot.text, '\n') WHERE l CONTAINS 'keyring'][0] AS copilotSays,
       changed.day AS agentsChangedOn, changed.short AS agentsChangedIn,
       [l IN split(agents.text, '\n') WHERE l CONTAINS 'KEYRING'][0] AS agentsSays,
       agentsBefore.text CONTAINS 'KEYRING' AS agentsSaidItBefore,
       ci.day AS ciLastChanged, ci.short AS ciLastChangedBy,
       count(c) AS commitsMadeUnderBoth, min(c.day) AS firstDay, max(c.day) AS lastDay;