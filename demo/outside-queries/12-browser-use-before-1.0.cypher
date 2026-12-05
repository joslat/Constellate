// browser-use only (demo/outside/browser-use.rl). The headline for browser-use/browser-use: the files in the tree
// last changed while CLAUDE.md's opening still described the 0.x library, and not since (not counting the commit
// that changed the words), with the ones that are not images under static/.
// Observed at f109c38: on 2026-11-04 9830b54 replaced "Browser-Use is an async python >= 3.11 library that
// implements AI browser driver abilities using LLMs + CDP (Chrome DevTools Protocol)" with "Browser Use 1.0 is a
// browser agent on [Pydantic AI](https://ai.pydantic.dev)". 21 of the 148 files in the tree were last changed
// while the old words stood, from 2025-09-02 to 2026-11-04; 13 are not images, among them .github/CONTRIBUTING.md,
// bin/lint.sh, bin/test.sh and browser_use/__main__.py.
MATCH (:Decision {key: 'CLAUDE.md|# CLAUDE.md'})-[:HEAD]->(current:Revision)-[:SUPERSEDES]->(old:Revision)
MATCH (current)-[:INTRODUCED_BY]->(replacing:Commit)
MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)<-[:LAST_CHANGED_BY]-(f:File)
WHERE c <> replacing
WITH current, old, replacing, f, c ORDER BY f.path
WITH current, old, replacing, collect(f.path) AS paths, min(c.day) AS firstDay, max(c.day) AS lastDay
MATCH (everyFile:File)
RETURN left(old.at, 10) AS oldWordsFrom, replacing.day AS replacedOn, replacing.short AS replacedIn,
       split([l IN split(old.text, '\n') WHERE l STARTS WITH 'Browser-Use is'][0], '. ')[0] AS before,
       split([l IN split(current.text, '\n') WHERE l STARTS WITH 'Browser Use 1.0'][0], '. ')[0] AS after,
       size(paths) AS files, count(everyFile) AS filesInTree, firstDay, lastDay,
       [p IN paths WHERE NOT p STARTS WITH 'static/'] AS notImages;