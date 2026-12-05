// browser-use only (demo/outside/browser-use.rl). The headline for browser-use/browser-use: the files in the tree
// last changed while CLAUDE.md's opening still described the 0.x library, and not since (not counting the commit
// that changed the words). The change came at the end of a run of commits made the same day: a variable-length
// path (a quantified path pattern) over PARENT with index 1 walks the replacing commit's first-parent line back
// while the committer's day stays the same. The files whose last change is one of those commits are counted apart, and the other files that are
// not images under static/ are listed.
// Observed at f109c38: on 2026-11-04 9830b54 replaced "Browser-Use is an async python >= 3.11 library that
// implements AI browser driver abilities using LLMs + CDP (Chrome DevTools Protocol)" with "Browser Use 1.0 is a
// browser agent on [Pydantic AI](https://ai.pydantic.dev)". 21 of the 148 files in the tree were last changed
// while the old words stood. 3 of them were last changed by the 29 commits of that same day just before it on its
// first-parent line; the other 18 from 2025-09-02 to 2026-10-15, 10 of them not images, among them
// .github/CONTRIBUTING.md, bin/lint.sh and browser_use/__main__.py.
MATCH (:Decision {key: 'CLAUDE.md|# CLAUDE.md'})-[:HEAD]->(current:Revision)-[:SUPERSEDES]->(old:Revision)
MATCH (current)-[:INTRODUCED_BY]->(replacing:Commit)
OPTIONAL MATCH (replacing) ((a:Commit)-[:PARENT {index: 1}]->(b:Commit) WHERE b.day = replacing.day)+ (earlier:Commit)
WITH current, old, replacing, collect(DISTINCT earlier) AS sameDay
MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)<-[:LAST_CHANGED_BY]-(f:File)
WHERE c <> replacing
WITH current, old, replacing, sameDay, f, c, c IN sameDay AS bySameDay ORDER BY f.path
WITH current, old, replacing, sameDay, collect(f.path) AS paths,
     collect(CASE WHEN bySameDay THEN f.path END) AS sameDayPaths,
     min(CASE WHEN NOT bySameDay THEN c.day END) AS firstDay, max(CASE WHEN NOT bySameDay THEN c.day END) AS lastDay
MATCH (everyFile:File)
RETURN left(old.at, 10) AS oldWordsFrom, replacing.day AS replacedOn, replacing.short AS replacedIn,
       split([l IN split(old.text, '\n') WHERE l STARTS WITH 'Browser-Use is'][0], '. ')[0] AS before,
       split([l IN split(current.text, '\n') WHERE l STARTS WITH 'Browser Use 1.0'][0], '. ')[0] AS after,
       size(paths) AS files, count(everyFile) AS filesInTree,
       size(sameDay) AS sameDayCommits, size(sameDayPaths) AS filesBySameDayCommits, sameDayPaths,
       size(paths) - size(sameDayPaths) AS otherFiles, firstDay, lastDay,
       [p IN paths WHERE NOT p IN sameDayPaths AND NOT p STARTS WITH 'static/'] AS otherNotImages;
