// The Cypher behind each view. Where a view is one of the committed query files, the panel shows that
// file's text exactly (from data/queries.json). Otherwise it shows a query written here in the same
// shape, with the picked value written in as a quoted literal, so that a judge can paste it as it is.
// These texts are for display and for the judge to run; the page fills its own store with parameters.

export const BUILD_STORE = 'demo/constellate-build.rl';
export const LOOP_STORE = 'demo/constellate-loop.rl';

/** A Cypher string literal. */
export function lit(value) {
  return "'" + String(value).replace(/\\/g, '\\\\').replace(/'/g, "\\'") + "'";
}

export function fromFile(queries, filePath, title, also = []) {
  const f = queries.files.find((x) => x.path === filePath);
  if (!f) return null;
  return { title, file: f.path, store: f.store, text: f.text, also, outside: f.store !== BUILD_STORE && f.store !== LOOP_STORE };
}

export function overview(store = BUILD_STORE) {
  return {
    title: 'What the sky draws: every decision and revision above the horizon, every commit and file below it.',
    store,
    text: `// What the sky draws, counted.
MATCH (d:Decision) WITH count(d) AS decisions
MATCH (v:Revision) WITH decisions, count(v) AS revisions
MATCH (b:Brief) WITH decisions, revisions, count(b) AS briefs
MATCH (c:Commit) WITH decisions, revisions, briefs, count(c) AS commits,
     sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) AS docsOnlyCommits
MATCH (f:File)
RETURN decisions, revisions, briefs, commits, docsOnlyCommits, count(f) AS files;
`,
  };
}

export function revision(v) {
  const key = v.decision.key;
  if (v.isHead) {
    return {
      title: `The commits made under ${v.id}, the current words of ${key}.`,
      store: BUILD_STORE,
      text: `// Commits made under a brief that held ${v.id}, the current revision of ${key}.
MATCH (v:Revision {id: ${lit(v.id)}})-[:INTRODUCED_BY]->(i:Commit)
MATCH (v)<-[:INCLUDES]-(b:Brief)<-[:MADE_UNDER]-(c:Commit)
RETURN v.id AS revision, i.short AS introducedBy, left(v.at, 10) AS introducedOn,
       count(DISTINCT b) AS briefs, count(c) AS commitsMadeUnderIt, min(c.day) AS firstDay, max(c.day) AS lastDay;
`,
    };
  }
  return {
    title: `Work made under ${v.id}, a revision that was later replaced, and never changed under the current words.`,
    store: BUILD_STORE,
    text: `// Work made under ${v.id}, which was later replaced: files still in the tree that commits made
// under it changed, and that no commit made under the current revision of ${key} has changed.
// The shape of demo/build-queries/01b; code and test files are any file under src/, tests/ or fixture/ that is not .md.
MATCH (old:Revision {id: ${lit(v.id)}})
MATCH (:Decision {key: ${lit(key)}})-[:HEAD]->(current:Revision)
MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)-[:TOUCHED]->(f:File {inTree: true})
WHERE NOT EXISTS { (f)<-[:TOUCHED]-(:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(current) }
WITH collect(DISTINCT f.path) AS paths, collect(DISTINCT c.hash) AS commits
RETURN size(paths) AS filesInTree,
       size([p IN paths WHERE (p STARTS WITH 'src/' OR p STARTS WITH 'tests/' OR p STARTS WITH 'fixture/') AND NOT p ENDS WITH '.md']) AS codeAndTestFiles,
       size(commits) AS commitsThatChangedThem;
MATCH (:Revision {id: ${lit(v.id)}})<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)
RETURN count(c) AS commitsMadeUnderIt, min(c.day) AS firstDay, max(c.day) AS lastDay;
`,
  };
}

/** The third finding: commits made under a brief that held a revision, against all the others. */
export function shareUnder(v) {
  return {
    title: `Commits made under a brief that held ${v.id}, against every other commit: how many changed only documentation.`,
    store: BUILD_STORE,
    text: `// Commits made under a brief that held ${v.id}, against every other commit (made before
// the words were in the brief files, or under no brief). docsOnly is decided by path, as in query 04;
// a merge lists no files and is never documentation-only. This shows what was in the brief, not what was followed.
MATCH (v:Revision {id: ${lit(v.id)}})
MATCH (c:Commit)
WITH c, EXISTS { (c)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(v) } AS madeUnderIt
RETURN madeUnderIt, count(c) AS commits,
       sum(CASE WHEN c.docsOnly THEN 1 ELSE 0 END) AS docsOnly,
       sum(CASE WHEN c.parents > 1 THEN 1 ELSE 0 END) AS merges,
       min(c.day) AS firstDay, max(c.day) AS lastDay
ORDER BY madeUnderIt;
`,
  };
}

export function commit(c) {
  return {
    title: `Commit ${c.short}: the brief it was made under, the revisions in force, and the files it changed.`,
    store: BUILD_STORE,
    text: `// Commit ${c.short}: the brief in its first parent's tree, and the revisions that brief held, newest first.
MATCH (c:Commit {hash: ${lit(c.hash)}})-[:MADE_UNDER]->(b:Brief)-[:INCLUDES]->(v:Revision)
RETURN c.short AS commit, c.subject AS subject, b.id AS brief, v.id AS revision, left(v.at, 10) AS revisionDate
ORDER BY v.at DESC, v.id;
// The files it changed, with Git's status letter.
MATCH (c:Commit {hash: ${lit(c.hash)}})-[t:TOUCHED]->(f:File)
RETURN t.status AS status, f.path AS path
ORDER BY path;
`,
  };
}

export function file(queries, f) {
  if (f.path === 'demo/constellate-loop.rl') {
    return fromFile(queries, 'demo/build-queries/02-file-back-to-its-rules.cypher', `The path from ${f.path} to the brief in force: query 02 as committed.`);
  }
  return {
    title: `The path from ${f.path} to the brief in force: query 02 with this path.`,
    store: BUILD_STORE,
    basedOn: 'demo/build-queries/02-file-back-to-its-rules.cypher',
    text: `// The path from a file to the brief in force: the file's latest commit, the brief in that commit's first parent
// tree (MADE_UNDER), how many revisions that brief holds, and its five newest revisions with the commit that first
// carried each one's words. Query 02, with this file's path.
MATCH (f:File {path: ${lit(f.path)}})<-[:TOUCHED]-(c:Commit)
WITH c ORDER BY c.at DESC LIMIT 1
MATCH (c)-[:MADE_UNDER]->(b:Brief)-[:INCLUDES]->(held:Revision)
WITH c, b, count(held) AS revisionsInBrief
MATCH (b)-[:INCLUDES]->(v:Revision)-[:INTRODUCED_BY]->(i:Commit)
RETURN c.short AS lastCommit, c.day AS madeOn, b.id AS brief, revisionsInBrief, v.id AS revision,
       left(v.at, 10) AS revisionDate, i.short AS introducedBy, left(v.text, 90) AS words
ORDER BY v.at DESC, v.id
LIMIT 5;
`,
  };
}

/** A node of the loop store and its relationships. */
export function loopNode(n) {
  const [prop, value] = n.props.id != null ? ['id', n.props.id] : n.props.key != null ? ['key', n.props.key] : ['path', n.props.path];
  return {
    title: `${n.label} ${value}: its properties and every relationship.`,
    store: LOOP_STORE,
    text: `// One ${n.label} of the recorded loop, and every relationship it has.
MATCH (n:${n.label} {${prop}: ${lit(value)}})
OPTIONAL MATCH (n)-[r]-(m)
RETURN properties(n) AS node, type(r) AS relationship, startNode(r) = n AS outgoing,
       labels(m)[0] AS other, coalesce(m.role, m.key, m.path, m.id) AS otherName
ORDER BY relationship, other;
`,
  };
}

/**
 * What the loop store had recorded by one moment of the replay: each kind of mark the drawing shows, with the
 * recorded value that places it in time. Times are stored as datetimes, so they are compared as datetimes.
 */
export function loopMoment(at, label) {
  const t = `datetime(${lit(at)})`;
  return {
    title: `What the store had recorded by ${at.slice(11, 19)} UTC${label ? `, the moment “${label}”` : ''}: its sessions, deliveries, rule states, files, checks and event log, each with the recorded value that places it in time.`,
    store: LOOP_STORE,
    text: `// What demo/constellate-loop.rl had recorded by ${at}${label ? ` (${label})` : ''}.
// Sessions, by Session.started.
MATCH (s:Session) WHERE datetime(s.started) <= ${t}
RETURN s.role AS session, s.started AS started ORDER BY started;
// The rules each session received, by RECEIVED.at.
MATCH (s:Session)-[r:RECEIVED]->(:Packet)-[:INCLUDES]->(v:Revision) WHERE datetime(r.at) <= ${t}
RETURN s.role AS session, v.id AS revision, r.basis AS basis, r.at AS received ORDER BY received;
// Rule revisions: proposed when the event log first names one in an InputNeeded entry; approved at Revision.at;
// replaced when a revision that SUPERSEDES it was approved.
MATCH (d:Decision)-[:HEAD]->(:Revision)-[:SUPERSEDES*0..]->(v:Revision)
MATCH (e:SceneEvent) WHERE e.json CONTAINS v.id AND e.json CONTAINS '"Kind":"InputNeeded"'
WITH d, v, min(e.at) AS proposed WHERE datetime(proposed) <= ${t}
RETURN d.key AS rule, v.id AS revision, proposed,
       CASE WHEN EXISTS { MATCH (newer:Revision)-[:SUPERSEDES]->(v) WHERE datetime(newer.at) <= ${t} } THEN 'replaced'
            WHEN v.state = 'approved' AND datetime(v.at) <= ${t} THEN 'approved'
            ELSE 'proposed' END AS state
ORDER BY proposed;
// Files written, by the event-log entry each file version names (Artifact.observedSequence).
MATCH (s:Session)-[:PRODUCED]->(a:Artifact) MATCH (e:SceneEvent {seq: a.observedSequence}) WHERE datetime(e.at) <= ${t}
RETURN s.role AS session, a.path AS file, e.seq AS seq, e.at AS written ORDER BY seq;
// Checks, by Check.at.
MATCH (c:Check)-[:CHECKED_AGAINST]->(a:Artifact) WHERE datetime(c.at) <= ${t}
RETURN a.path AS file, c.passed AS passed, c.rowCount AS rows, c.missing AS missing, c.at AS at ORDER BY at;
// The event log by then, in the order of its sequence numbers.
MATCH (e:SceneEvent) WHERE datetime(e.at) <= ${t}
RETURN e.seq AS seq, e.at AS at, split(split(e.json, '"Kind":"')[1], '"')[0] AS kind ORDER BY seq;
`,
  };
}

// ---- Outside stores ------------------------------------------------------------------------------
// An outside store (demo/outside/<name>.rl) holds LAST_CHANGED_BY from each file to its latest commit and no
// TOUCHED. These views ask the questions of demo/outside-queries for one picked mark.

/** The query files of an outside dataset, in the shape fromFile reads, each tied to that dataset's store. */
export function outsideFiles(meta) {
  return { files: meta.queryFiles.map((f) => ({ path: f.path, text: f.text, store: meta.store })) };
}

export function outsideRevision(v, store) {
  const key = v.decision.key;
  const under = `MATCH (:Revision {id: ${lit(v.id)}})<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit)
RETURN count(c) AS commitsMadeUnderIt, sum(CASE WHEN c.inScope THEN 1 ELSE 0 END) AS inScope, min(c.day) AS firstDay, max(c.day) AS lastDay;
`;
  if (v.isHead || !v.decision.head) {
    return {
      title: v.isHead ? `The commits made under ${v.id}, the current words of this rule.` : `The commits made under ${v.id}, the newest revision of a rule no longer in the file.`,
      store, outside: true,
      text: `// Commits made under a brief (a state of the instruction files) that held ${v.id}.
${under}`,
    };
  }
  return {
    title: `Files last changed while ${v.id} stood, and not since: query 02 for this revision.`,
    store, outside: true, basedOn: 'demo/outside-queries/02-still-as-it-was.cypher',
    text: `// Files in the tree whose last change was made under a brief that held ${v.id} and not the current words
// of the rule, leaving out the commit that replaced these words. Query 02 for one revision.
MATCH (:Decision {key: ${lit(key)}})-[:HEAD]->(current:Revision)
MATCH (newer:Revision)-[:SUPERSEDES]->(old:Revision {id: ${lit(v.id)}})
MATCH (newer)-[:INTRODUCED_BY]->(replacing:Commit)
MATCH (old)<-[:INCLUDES]-(b:Brief)<-[:MADE_UNDER]-(c:Commit)<-[:LAST_CHANGED_BY]-(f:File)
WHERE c <> replacing AND NOT EXISTS { (b)-[:INCLUDES]->(current) }
WITH collect(DISTINCT f.path) AS paths, collect(DISTINCT c.hash) AS commits, min(c.day) AS firstDay, max(c.day) AS lastDay
RETURN size(paths) AS filesInTree, size(commits) AS commitsThatLastChangedThem, firstDay, lastDay;
${under}`,
  };
}

export function outsideCommit(c, store) {
  return {
    title: `Commit ${c.short}: the brief it was made under, the revisions in force, and the files whose last change it is.`,
    store, outside: true,
    text: `// Commit ${c.short}: the brief in its first parent's tree, and the revisions that brief held, newest first.
MATCH (c:Commit {hash: ${lit(c.hash)}})-[:MADE_UNDER]->(b:Brief)-[:INCLUDES]->(v:Revision)
RETURN c.short AS commit, c.subject AS subject, b.id AS brief, v.id AS revision, left(v.at, 10) AS revisionDate
ORDER BY v.at DESC, v.id;
// The files in the tree whose last change it is. This store keeps no other link from a commit to its files.
MATCH (c:Commit {hash: ${lit(c.hash)}})<-[:LAST_CHANGED_BY]-(f:File)
RETURN f.path AS path
ORDER BY path;
`,
  };
}

export function outsideFile(f, store) {
  return {
    title: `From ${f.path} back to the words in force at its last change: query 03 with this path.`,
    store, outside: true, basedOn: 'demo/outside-queries/03-file-back-to-the-words.cypher',
    text: `// From a file back to the words in force when it was last changed, and from each revision forward to its
// rule's current words over SUPERSEDES. Query 03, with this file's path written in.
MATCH (f:File {path: ${lit(f.path)}})-[:LAST_CHANGED_BY]->(c:Commit)
OPTIONAL MATCH (c)-[:MADE_UNDER]->(b:Brief)-[:INCLUDES]->(v:Revision)
OPTIONAL MATCH p = (:Decision)-[:HEAD]->(:Revision)-[:SUPERSEDES*0..]->(v)
RETURN f.path AS file, c.short AS lastChangedBy, c.day AS changedOn, b.id AS brief, v.decision AS rule, v.seq AS revision,
       left(v.at, 10) AS wordsFrom,
       CASE WHEN v IS NULL THEN 'no instruction file in the tree' WHEN p IS NULL THEN 'rule no longer in the file'
            WHEN length(p) = 1 THEN 'still the current words' ELSE toString(length(p) - 1) + ' rewrites since' END AS now
ORDER BY length(p) DESC, rule;
`,
  };
}

export function commandLines(view) {
  const file = view.file ?? 'query.cypher';
  // An outside query can return more than the CLI's default of 100 rows, so these lines ask for every row.
  const rows = view.outside ? ' --max-rows 0' : '';
  return {
    bash: `relate query -d ${view.store} --read-only${rows} --markdown < ${file}`,
    powershell: `Get-Content -Raw ${file} | relate query -d ${view.store} --read-only${rows} --markdown`,
  };
}
