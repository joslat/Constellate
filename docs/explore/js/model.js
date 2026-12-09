// The explorer's data model. Pure functions over the data files, with no DOM, so that Node can check
// every number the page shows against Relate's own answer to the same question.

/** The bands below the horizon, top to bottom. A commit sits in the first band it touched. */
export const BANDS = [
  { id: 'src', label: 'src', note: 'product code' },
  { id: 'tests', label: 'tests', note: 'test projects' },
  { id: 'fixture', label: 'fixture', note: 'the demo fixture' },
  { id: 'demo', label: 'demo', note: 'stores, replay, queries' },
  { id: 'tools', label: 'tools', note: 'scripts' },
  { id: 'other', label: 'other', note: 'lab, .github, .mind, root files' },
  { id: 'docs', label: 'docs', note: 'docs/ and root .md' },
];
const BAND_INDEX = Object.fromEntries(BANDS.map((b, i) => [b.id, i]));

/** The brief files of this repository's own build, top to bottom above the horizon, with their short labels. */
export const BUILD_GROUPS = [['AGENTS.md', 'AGENTS.md'], ['docs/execution-rules.md', 'execution-rules.md'], ['docs/build-authority.md', 'build-authority.md']];

/**
 * An outside store keeps one LAST_CHANGED_BY per file and no TOUCHED, so a commit whose every changed file was
 * changed again later has no area in the data. It sits in this last band instead of in a band it may not belong to.
 */
export const LATER_BAND = { id: 'later', label: 'changed again', note: 'commits whose files were all changed again later; the store keeps only each file’s last change', later: true };

/** The band of one path. docs/ and a *.md file at the root are documentation, as docsOnly decides it. */
export function bandOf(path) {
  if (path.startsWith('docs/') || (!path.includes('/') && path.toLowerCase().endsWith('.md'))) return BAND_INDEX.docs;
  const top = path.split('/')[0];
  return top in BAND_INDEX && top !== 'other' && top !== 'docs' ? BAND_INDEX[top] : BAND_INDEX.other;
}

/** Code and test files, as query 01 counts them: under src/, tests/ or fixture/, and not .md. */
export function isCodeOrTest(path) {
  return (path.startsWith('src/') || path.startsWith('tests/') || path.startsWith('fixture/')) && !path.endsWith('.md');
}

/**
 * Decodes build.json, or an outside dataset (meta.kind 'outside', written by Export-OutsideData.ps1). An outside
 * dataset is lighter: commits.files lists only the files whose last change the commit is (LAST_CHANGED_BY), so a
 * file has a last change and no list of touches, and a rule whose heading left the file has no current words.
 */
export function decodeBuild(raw) {
  const t = (s) => Date.parse(s);
  const outside = raw.meta?.kind === 'outside';
  const bands = outside ? [...raw.meta.bands.map((b) => ({ id: b.id, label: b.label, note: b.note })), LATER_BAND] : BANDS;
  const files = raw.files.rows.map(([path, area, inTree, lastChangedBy, band], i) => ({
    i, kind: 'file', path, area: raw.areas[area], inTree, band: outside ? band : bandOf(path), touches: [], last: outside ? lastChangedBy : null }));
  const briefs = raw.briefs.rows.map(([id, at, firstSeenIn, blobs], i) => ({
    i, kind: 'brief', id, at, t: t(at), firstSeenIn, blobs, revisions: [], commits: [] }));
  const commits = raw.commits.rows.map(([hash, short, at, day, subject, docsOnly, brief, parents, fileIdx, status, fileCount, inScope], i) => ({
    i, kind: 'commit', hash, short, at, t: t(at), day, subject, docsOnly, brief: brief == null ? null : briefs[brief],
    parents, merge: parents.length > 1, files: fileIdx.map((f, k) => ({ file: files[f], status: status[k] })), band: -1,
    fileCount: outside ? fileCount : fileIdx.length, inScope: outside ? inScope : true }));
  const docsBand = bands.findIndex((b) => b.id === 'docs'), laterBand = bands.length - 1;
  for (const c of commits) {
    c.parents = c.parents.map((p) => commits[p]);
    if (!outside) c.band = c.files.length ? Math.min(...c.files.map((x) => x.file.band)) : -1;
    else if (c.fileCount === 0) c.band = -1;                  // lists no changed paths against its first parent
    else if (c.docsOnly) c.band = docsBand;                   // decided by every path it changed, as in the build store
    else {
      // The highest band among the files whose last change it is; with none outside docs, its area is not held.
      const own = c.files.length ? Math.min(...c.files.map((x) => x.file.band)) : docsBand;
      c.band = own === docsBand ? laterBand : own;
    }
    if (c.brief) c.brief.commits.push(c);
    if (!outside) for (const { file } of c.files) file.touches.push(c);
  }
  for (const b of briefs) b.firstSeenIn = commits[b.firstSeenIn];
  for (const f of files) {
    if (outside) { f.last = f.last == null ? null : commits[f.last]; continue; }
    // Latest commit that touched the file: the one with the latest committer date (ties: the later row).
    f.touches.sort((a, b) => a.t - b.t || a.i - b.i);
    f.last = f.touches[f.touches.length - 1] ?? null;
  }
  const decisions = raw.decisions.rows.map(([key, title, path, head, inTree], i) => ({
    i, kind: 'decision', key, title, path, head, inTree: outside ? inTree : true, ended: outside && !inTree, endedAt: null, last: null, stood: null, revisions: [] }));
  const revisions = raw.revisions.rows.map(([id, decision, seq, text, at, introducedBy, supersedes, inBriefs], i) => ({
    i, kind: 'revision', id, decision: decisions[decision], seq, text, at, t: t(at), introducedBy: commits[introducedBy],
    supersedes, supersededBy: null, briefs: inBriefs.map((b) => briefs[b]), isHead: false, ended: false, outside, names: [] }));
  // The paths the words name (an outside store's NamedPath nodes and NAMES relationships): file is the File a path
  // IS_FILE when the tree has it, leftIn the commit it LEFT_IN when the tree no longer has it.
  const namedPaths = (raw.namedPaths?.rows ?? []).map(([path, inTree, file, leftIn], i) => ({
    i, kind: 'namedPath', path, inTree, file: file == null ? null : files[file], leftIn: leftIn == null ? null : commits[leftIn], namedBy: [] }));
  for (const [revision, namedPath, written] of raw.names?.rows ?? []) {
    revisions[revision].names.push({ namedPath: namedPaths[namedPath], written });
    namedPaths[namedPath].namedBy.push(revisions[revision]);
  }
  for (const v of revisions) {
    v.decision.revisions.push(v);
    if (v.supersedes != null) { v.supersedes = revisions[v.supersedes]; v.supersedes.supersededBy = v; }
    for (const b of v.briefs) b.revisions.push(v);
  }
  for (const d of decisions) {
    d.revisions.sort((a, b) => a.seq - b.seq);
    d.last = revisions[d.head];
    if (d.ended) {
      // No HEAD in the store: the rule's heading is not in the file at the built commit. Its words stood until
      // the next state of the instruction files without them was first seen (query 05).
      d.head = null; d.last.ended = true;
      // The words that stood last are not always the newest revision: earlier words can come back (query 07).
      const lastBrief = d.revisions.flatMap((v) => v.briefs).reduce((m, b) => (m == null || b.at > m ? b.at : m), null);
      const next = briefs.filter((b) => lastBrief != null && b.at > lastBrief).reduce((m, b) => (m == null || b.at < m ? b.at : m), null);
      d.endedAt = next;
      d.stood = d.revisions.find((v) => v.briefs.some((b) => b.at === lastBrief)) ?? d.last;
    } else { d.head = d.last; d.head.isHead = true; }
  }
  const records = raw.records.rows.map(([path, kind, date, cites]) => ({ path, kind, date, cites: cites.map((c) => commits[c]) }));
  const days = [...new Set(commits.map((c) => c.day))].sort();
  const groups = outside ? raw.meta.instructionFiles.map((x) => [x.path, x.path.split('/').pop()]) : BUILD_GROUPS;
  // With a scope, the commits before its first day are held only because the graph needs them.
  const scopeStart = outside && raw.meta.since ? Date.parse(raw.meta.since + 'T00:00:00Z') : null;
  return { meta: raw.meta, outside, bands, groups, scopeStart, areas: raw.areas, commits, files, briefs, decisions, revisions, namedPaths, records, days,
    tracks: raw.tracks.rows, tasks: raw.tasks.rows, t0: Math.min(...commits.map((c) => c.t)), t1: Math.max(...commits.map((c) => c.t)) };
}

/** Commits made under a brief that held this revision. */
export function commitsUnder(revision) {
  const set = new Set(revision.briefs);
  return revision.briefs.length ? [].concat(...[...set].map((b) => b.commits)).sort((a, b) => a.t - b.t || a.i - b.i) : [];
}

/**
 * Work made under a replaced revision: files still in the tree that commits made under it changed,
 * and that no commit made under the decision's current revision changed. The shape of query 01.
 * Returns null for a revision that is the current one.
 */
export function staleWork(revision) {
  if (revision.outside) return staleLast(revision);
  if (revision.isHead) return null;
  const current = revision.decision.head;
  const touchedUnderCurrent = new Set();
  for (const c of commitsUnder(current)) for (const { file } of c.files) touchedUnderCurrent.add(file);
  const files = new Set(), changers = new Set(), codeChangers = new Set();
  for (const c of commitsUnder(revision)) {
    for (const { file } of c.files) {
      if (!file.inTree || touchedUnderCurrent.has(file)) continue;
      files.add(file); changers.add(c);
      if (isCodeOrTest(file.path)) codeChangers.add(c);
    }
  }
  const list = [...files].sort((a, b) => (a.path < b.path ? -1 : a.path > b.path ? 1 : 0));
  const code = list.filter((f) => isCodeOrTest(f.path));
  const days = [...changers].map((c) => c.day).sort();
  return {
    current, files: list, code,
    md: list.filter((f) => f.path.endsWith('.md')),
    datedReviews: list.filter((f) => f.path.startsWith('docs/reviews/20')),
    copilotInName: code.filter((f) => f.path.split('/').pop().toLowerCase().includes('copilot')),
    commits: [...changers].sort((a, b) => a.t - b.t), codeCommits: [...codeChangers],
    firstDay: days[0] ?? null, lastDay: days[days.length - 1] ?? null,
  };
}

/**
 * The lighter form for an outside store, which holds each file's last change and no touches: the files in the
 * tree whose last change was made under a brief that held these words and not the rule's current words, leaving
 * out the commit that replaced the words (it changed its files together with the rule). The shape of
 * demo/outside-queries/02-still-as-it-was.cypher, one revision at a time. Returns null for current words and for a
 * rule no longer in the file, which query 02 leaves out.
 */
export function staleLast(revision) {
  const current = revision.decision.head;
  if (revision.isHead || !current) return null;
  const replacing = revision.supersededBy ? revision.supersededBy.introducedBy : null;
  const files = [], changers = [];
  for (const c of commitsUnder(revision)) {
    if (c === replacing || !c.files.length || c.brief.revisions.includes(current)) continue;
    changers.push(c);
    for (const { file } of c.files) files.push(file);
  }
  files.sort((a, b) => (a.path < b.path ? -1 : a.path > b.path ? 1 : 0));
  const byArea = new Map();
  for (const f of files) byArea.set(f.area, (byArea.get(f.area) || 0) + 1);
  const areas = [...byArea].map(([area, n]) => ({ area, files: n })).sort((a, b) => b.files - a.files || (a.area < b.area ? -1 : a.area > b.area ? 1 : 0));
  const days = changers.map((c) => c.day).sort();
  return { light: true, current, replacing, files, commits: changers, areas,
    firstDay: days[0] ?? null, lastDay: days[days.length - 1] ?? null };
}

/** Commits made under a brief that held both revisions (query 11's commitsMadeUnderBoth). */
export function commitsMadeUnderBoth(a, b) {
  const other = new Set(commitsUnder(b));
  return commitsUnder(a).filter((c) => other.has(c));
}

/**
 * How long a quoted phrase has stood in a rule, as demo/outside-queries/20 and 21 ask it: from the rule's current
 * words back over SUPERSEDES while every revision holds the phrase. Returns the revisions that carry it, newest
 * first, the oldest of them, the number of revisions of the rule in all, and the commits made while one of them
 * stood. Null when the current words do not hold the phrase.
 */
export function phraseStood(head, phrase) {
  if (!head || !head.isHead || !head.text.includes(phrase)) return null;
  const carriers = [];
  for (let v = head; v && v.text.includes(phrase); v = v.supersedes) carriers.push(v);
  let all = 0;
  for (let v = head; v; v = v.supersedes) all++;
  const commits = [...new Set(carriers.flatMap((v) => commitsUnder(v)))].sort((a, b) => a.t - b.t || a.i - b.i);
  return { carriers, first: carriers[carriers.length - 1], revisionsOfTheRule: all, commits };
}

/**
 * The paths a rule's current words name that the tree no longer has, as demo/outside-queries/22 asks it, with no
 * phrase given: for each rule in the tree and each path its current words NAME that is not in the tree, the
 * revisions that name it walking back over SUPERSEDES, the commits made while one of them stood, and those of them
 * made after the path left: the commits whose first-parent line goes back to the commit it LEFT_IN. A data file of a
 * store with a scope lists only the parents the store holds, without their index, so there the first parent is not
 * known and last and after are null. Rows are ordered by file, rule and path.
 */
export function pathsTheTreeNoLongerHas(model) {
  const whole = model.meta.since == null;
  const rows = [];
  for (const d of model.decisions) {
    if (!d.head) continue;
    for (const { namedPath: p, written } of d.head.names) {
      if (p.inTree || !p.leftIn) continue;
      const carriers = [];
      for (let v = d.head; v && v.names.some((x) => x.namedPath === p); v = v.supersedes) carriers.push(v);
      let all = 0;
      for (let v = d.head; v; v = v.supersedes) all++;
      const commits = [...new Set(carriers.flatMap((v) => commitsUnder(v)))].sort((a, b) => a.t - b.t || a.i - b.i);
      const reaches = new Map();
      const afterLeft = (c) => {
        const walked = [];
        let x = c.parents[0], answer = false;
        for (; x; x = x.parents[0]) {
          if (x === p.leftIn) { answer = true; break; }
          if (reaches.has(x)) { answer = reaches.get(x); break; }
          walked.push(x);
        }
        for (const w of walked) reaches.set(w, answer);
        return answer;
      };
      rows.push({ decision: d, head: d.head, namedPath: p, written, left: p.leftIn, last: whole ? p.leftIn.parents[0] ?? null : null,
        carriers, first: carriers[carriers.length - 1], revisionsOfTheRule: all, commits, after: whole ? commits.filter(afterLeft) : null });
    }
  }
  const key = (r) => [r.decision.path, r.decision.title, r.namedPath.path];
  return rows.sort((a, b) => { const x = key(a), y = key(b); for (let i = 0; i < 3; i++) if (x[i] !== y[i]) return x[i] < y[i] ? -1 : 1; return 0; });
}

/** Steps from a revision forward to its rule's current words over SUPERSEDES, or null when the rule ended (query 03). */
export function rewritesSince(revision) {
  if (!revision.decision.head) return null;
  let k = 0;
  for (let v = revision; v && !v.isHead; v = v.supersededBy) k++;
  return k;
}

/**
 * The most rewritten rules: every chain of two or more revisions, newest to first, as
 * demo/outside-queries/01-most-rewritten-rules.cypher returns it (all rows; the query file keeps the first ten).
 */
export function mostRewritten(model) {
  const cmp = (a, b) => (a < b ? -1 : a > b ? 1 : 0);
  return model.decisions.filter((d) => d.revisions.length > 1).map((d) => ({
    decision: d, file: d.path, rule: d.title, revisions: d.revisions.length, stillInFile: d.inTree,
    dates: d.revisions.map((v) => v.at.slice(0, 10)), newest: d.revisions[d.revisions.length - 1],
  })).sort((a, b) => b.revisions - a.revisions || cmp(a.file, b.file) || cmp(a.rule, b.rule));
}

/**
 * Current rules whose words name a file in the tree that was last changed after the words were written, as
 * demo/outside-queries/06-rules-older-than-the-files-they-name.cypher returns them. A text match, not a stored link.
 * The instruction files are left out on the file side: one changes whenever any of its rules does.
 */
export function rulesOlderThanFiles(model) {
  const cmp = (a, b) => (a < b ? -1 : a > b ? 1 : 0);
  const instructionFiles = new Set((model.meta.instructionFiles ?? []).map((x) => x.path));
  const rows = [];
  for (const d of model.decisions) {
    const v = d.head;
    if (!v) continue;
    for (const f of model.files) if (f.last && f.last.at > v.at && v.text.includes(f.path) && !instructionFiles.has(f.path)) rows.push({ revision: v, file: f });
  }
  return rows.sort((a, b) => cmp(a.revision.decision.path, b.revision.decision.path) || cmp(a.revision.decision.title, b.revision.decision.title) || cmp(a.file.path, b.file.path));
}

/**
 * Work made with an instruction file in the tree (query 04, statements 2 and 3): commits in scope by whether
 * they were made under one, and files in the tree by whether their last change was.
 */
export function underInstructions(model) {
  const sum = (list) => {
    const days = list.map((c) => c.day).sort();
    return { commits: list.length, docsOnly: list.filter((c) => c.docsOnly).length, firstDay: days[0] ?? null, lastDay: days[days.length - 1] ?? null };
  };
  const inScope = model.commits.filter((c) => c.inScope);
  return {
    under: sum(inScope.filter((c) => c.brief)), other: sum(inScope.filter((c) => !c.brief)), inScope: inScope.length,
    filesUnder: model.files.filter((f) => f.last && f.last.brief).length, filesOther: model.files.filter((f) => f.last && !f.last.brief).length,
    firstBrief: [...model.briefs].sort((a, b) => a.t - b.t)[0] ?? null,
  };
}

/** Per day: commits, documentation-only commits and merges, as query 04 counts them. */
export function docsShare(model) {
  const byDay = new Map(model.days.map((d) => [d, { day: d, commits: 0, docsOnly: 0, merges: 0 }]));
  for (const c of model.commits) {
    const r = byDay.get(c.day);
    r.commits++; if (c.docsOnly) r.docsOnly++; if (c.parents.length > 1) r.merges++;
  }
  const days = [...byDay.values()];
  const total = { commits: model.commits.length, docsOnly: days.reduce((s, d) => s + d.docsOnly, 0), merges: days.reduce((s, d) => s + d.merges, 0) };
  return { days, total };
}

/**
 * Commits made under a brief that held this revision, against every other commit (made before the words
 * were in the briefs, or under no brief at all): count, documentation-only, merges and day range of each.
 */
export function shareUnder(model, revision) {
  const under = new Set(commitsUnder(revision));
  const sum = (list) => {
    const days = list.map((c) => c.day).sort();
    return { commits: list.length, docsOnly: list.filter((c) => c.docsOnly).length, merges: list.filter((c) => c.parents.length > 1).length,
      firstDay: days[0] ?? null, lastDay: days[days.length - 1] ?? null };
  };
  return { under: sum([...under]), other: sum(model.commits.filter((c) => !under.has(c))) };
}

/** Revisions in force for a commit: those in the brief it was made under, newest first (query 02's order). */
export function revisionsInForce(commit) {
  if (!commit.brief) return [];
  return [...commit.brief.revisions].sort((a, b) => (a.at < b.at ? 1 : a.at > b.at ? -1 : a.id < b.id ? -1 : a.id > b.id ? 1 : 0));
}

export function findDecision(model, key) { return model.decisions.find((d) => d.key === key) ?? null; }

// ---- The recorded loop -------------------------------------------------------------------------

export function decodeLoop(raw) {
  const nodes = new Map();
  for (const [id, labels, props] of raw.nodes.rows) nodes.set(id, { id, label: labels[0], labels, props, out: [], in: [] });
  const rels = raw.relationships.rows.map(([id, type, start, end, props]) => {
    const r = { id, type, start: nodes.get(start), end: nodes.get(end), props };
    r.start.out.push(r); r.end.in.push(r); return r;
  });
  const all = [...nodes.values()];
  const of = (label) => all.filter((n) => n.label === label);
  const outs = (n, type) => n.out.filter((r) => r.type === type).map((r) => r.end);
  const ins = (n, type) => n.in.filter((r) => r.type === type).map((r) => r.start);

  const sessions = of('Session').sort((a, b) => (a.props.started < b.props.started ? -1 : 1));
  const decisions = of('Decision');
  for (const d of decisions) {
    const head = outs(d, 'HEAD')[0] ?? null;
    const chain = [];
    for (let v = head; v; v = outs(v, 'SUPERSEDES')[0]) chain.unshift(v);
    d.head = head; d.revisions = chain;
    for (const v of chain) v.decision = d;
  }
  // What each session received: packet, the revisions in it, and the delivery's properties.
  for (const s of sessions) {
    s.received = s.out.filter((r) => r.type === 'RECEIVED').map((r) => ({ packet: r.end, delivery: r.props, revisions: outs(r.end, 'INCLUDES') }));
    s.produced = outs(s, 'PRODUCED');
    for (const a of s.produced) { a.session = s; a.checks = ins(a, 'CHECKED_AGAINST'); }
  }
  // The revisions newer than one: every revision that SUPERSEDES it over one or more steps, the head among them, as
  // (newer)-[:SUPERSEDES*1..]->(v) finds them.
  const newer = (v) => {
    const found = new Set(), todo = [v];
    while (todo.length) for (const n of ins(todo.pop(), 'SUPERSEDES')) if (!found.has(n)) { found.add(n); todo.push(n); }
    return found;
  };
  // Holders of a replaced revision who received nothing newer: the shape of demo/queries/01-stale-work.cypher. A session
  // that received two replaced revisions is listed once, for the newer of the two.
  const stale = [];
  for (const d of decisions) {
    for (const old of d.revisions.filter((v) => v !== d.head)) {
      const later = [...newer(old)];
      for (const s of sessions) {
        const got = (v) => s.received.some((x) => x.revisions.includes(v));
        if (got(old) && !later.some(got)) stale.push({ session: s, decision: d, replaced: old });
      }
    }
  }
  // The white path: passing check, artifact, session, packet, revision, your words (demo/queries/02).
  const paths = [];
  for (const check of of('Check').filter((c) => c.props.passed === true)) {
    for (const artifact of outs(check, 'CHECKED_AGAINST')) {
      for (const session of ins(artifact, 'PRODUCED')) {
        for (const x of session.received) {
          for (const revision of x.revisions) {
            for (const words of outs(revision, 'DERIVED_FROM')) paths.push({ check, artifact, session, packet: x.packet, revision, words });
          }
        }
      }
    }
  }
  return { meta: raw.meta, nodes, rels, all, of, outs, ins, newer, sessions, decisions, stale, paths };
}

/**
 * Who worded an approved revision. Returns the session whose proposal held exactly the approved words, or null when
 * the approved sentence differs from every proposal the event log holds for that rule (then the label names no
 * proposer). It walks the store's own relationships: the rule to its proposals (HAS_PROPOSAL), each proposal to the
 * event-log entry that recorded it (RECORDS) for the words as proposed, and to the session that made it (MADE_BY).
 */
export function wordedBy(loop, revision) {
  const p = revision.props;
  if (p.basis !== 'user-stated' || p.state !== 'approved' || !revision.decision) return null;
  for (const proposal of loop.outs(revision.decision, 'HAS_PROPOSAL')) {
    for (const event of loop.ins(proposal, 'RECORDS')) {
      let entry = null;
      try { entry = JSON.parse(event.props.json); } catch { /* an entry that does not parse names no words */ }
      if (entry?.Payload?.Revision?.text === p.text) return loop.outs(proposal, 'MADE_BY')[0] ?? null;
    }
  }
  return null;
}

// ---- The recorded loop, in time ------------------------------------------------------------------
// Every mark of the loop drawing gets its moment from a value the store recorded: a time on the node or on the
// relationship, or the event-log entry (SceneEvent) that recorded it. A mark with no such value gets no moment;
// the replay then shows it only at the end, and says so. Nothing here makes up a time or an order.

/** The three story steps of the desktop app, in its own words. */
export const LOOP_STEPS = [
  { id: 'proposal', name: '1 Proposal waits' },
  { id: 'approval', name: '2 Rule changed' },
  { id: 'pass', name: '3 Fix passes' },
];

/**
 * A sortable key for a recorded ISO time, exact to the digit: 2026-11-18T08:16:14.1340477Z becomes
 * 2026-11-18T08:16:14.134047700Z. Date.parse would round to the millisecond, and two marks 0.1 ms apart would tie.
 */
export function timeKey(iso) {
  if (iso == null) return null;
  const m = /^(\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2})(?:\.(\d+))?(Z|[+-]00:00)$/.exec(String(iso));
  if (!m) return null;
  return `${m[1]}.${(m[2] ?? '').padEnd(9, '0').slice(0, 9)}Z`;
}

/** The event log: every SceneEvent, with the entry it holds (its JSON), in the order of its sequence number. */
export function loopEvents(loop) {
  const byId = new Map(loop.sessions.map((s) => [s.props.id, s]));
  return loop.of('SceneEvent').map((node) => {
    let entry = {};
    try { entry = JSON.parse(node.props.json); } catch { /* an entry that does not parse places nothing */ }
    return { node, seq: node.props.seq, at: node.props.at, key: timeKey(node.props.at), kind: entry.Kind ?? null,
      session: entry.Session ? byId.get(entry.Session) ?? null : null, payload: entry.Payload ?? {} };
  }).sort((a, b) => a.seq - b.seq);
}

/**
 * The recorded run as a sequence of moments. Returns the event log, every item of the drawing with its moment and
 * the recorded value that gives it (source), the states each rule revision went through, the moments in time
 * order, the items with no recorded moment (unplaced), and the three story steps resolved to moments.
 */
export function loopTimeline(loop) {
  const events = loopEvents(loop);
  const items = [];
  const add = (item) => { item.key = timeKey(item.at); items.push(item); return item; };
  const eventSource = (e) => `SceneEvent ${e.seq} (${e.kind}).at`;

  for (const s of loop.sessions) add({ id: `n${s.id}`, kind: 'session', node: s, at: s.props.started ?? null, source: 'Session.started' });

  // Rule revisions: each state the event log records for it (InputNeeded proposes, InputAnswered approves), then
  // replaced at the approval of the revision that SUPERSEDES it.
  const states = new Map();
  const revisions = loop.of('Revision');
  for (const v of revisions) {
    const list = [];
    for (const e of events) {
      const r = e.payload?.Revision;
      if (!r || r.id !== v.props.id || (e.kind !== 'InputNeeded' && e.kind !== 'InputAnswered')) continue;
      list.push({ state: r.state, basis: r.basis, text: r.text, at: e.at, key: e.key, seq: e.seq, source: eventSource(e) });
    }
    if (!list.length && v.props.at) {
      // No entry in the log: the revision is placed at its own time, in the state the store holds, unless that
      // state is "replaced", which is placed below at the approval of the revision that replaced it.
      list.push({ state: v.props.state === 'superseded' ? 'recorded' : v.props.state, basis: v.props.basis, text: v.props.text, at: v.props.at, key: timeKey(v.props.at), seq: null, source: 'Revision.at' });
    }
    states.set(v, list);
  }
  const approvedAt = (v) => (states.get(v) ?? []).find((x) => x.state === 'approved') ?? null;
  for (const v of revisions) {
    for (const newer of loop.ins(v, 'SUPERSEDES')) {
      const a = approvedAt(newer);
      const at = a ? a.at : newer.props.at ?? null;
      const last = states.get(v)[states.get(v).length - 1];
      states.get(v).push({ state: 'superseded', basis: last?.basis ?? v.props.basis, text: last?.text ?? v.props.text, at, key: timeKey(at), seq: a?.seq ?? null,
        source: a ? `${a.source}, the approval of the revision that replaced it` : 'Revision.at of the revision that replaced it' });
    }
    states.get(v).sort((a, b) => (a.key < b.key ? -1 : a.key > b.key ? 1 : 0));
  }
  for (const v of revisions) {
    const list = states.get(v);
    if (!list.length) { add({ id: `n${v.id}`, kind: 'revision', node: v, at: null, source: 'no recorded time' }); continue; }
    add({ id: `n${v.id}`, kind: 'revision', node: v, at: list[0].at, source: list[0].source, record: list[0] });
    list.slice(1).forEach((rec, k) => add({ id: `s${v.id}.${k + 1}`, kind: 'state', node: v, at: rec.at, source: rec.source, record: rec }));
  }

  for (const w of loop.of('Interaction')) add({ id: `n${w.id}`, kind: 'words', node: w, at: w.props.at ?? null, source: 'Interaction.at' });

  // A file version: the event-log entry it names (Artifact.observedSequence), else the FileWritten entry for it.
  for (const s of loop.sessions) for (const a of s.produced) {
    const e = events.find((x) => x.seq === a.props.observedSequence) ?? events.find((x) => x.kind === 'FileWritten' && x.payload?.Artifact?.id === a.props.id);
    add({ id: `n${a.id}`, kind: 'artifact', node: a, at: e?.at ?? null,
      source: e ? `Artifact.observedSequence ${a.props.observedSequence}, so SceneEvent ${e.seq} (${e.kind}).at` : 'no recorded time' });
    add({ id: `e${s.id}-${a.id}`, kind: 'produced', from: s, to: a, at: e?.at ?? null, source: 'the file version\'s moment' });
    for (const c of a.checks) {
      add({ id: `n${c.id}`, kind: 'check', node: c, at: c.props.at ?? null, source: 'Check.at' });
      add({ id: `e${a.id}-${c.id}`, kind: 'checked', from: a, to: c, at: c.props.at ?? null, source: 'Check.at' });
    }
  }

  // Deliveries: one line from each revision in a packet to the session that received it, at RECEIVED.at.
  for (const s of loop.sessions) for (const x of s.received) for (const v of x.revisions) {
    add({ id: `d${s.id}-${v.id}`, kind: 'delivery', session: s, revision: v, packet: x.packet, from: v, to: s, at: x.delivery.at ?? null, source: 'RECEIVED.at' });
  }
  // The words a revision was made from, and the revision it replaced: at the approval.
  const later = (a, b) => (a == null || b == null ? null : timeKey(a) > timeKey(b) ? a : b);
  for (const v of revisions) {
    const a = approvedAt(v);
    for (const w of loop.outs(v, 'DERIVED_FROM')) add({ id: `e${w.id}-${v.id}`, kind: 'derived', from: w, to: v, at: later(a?.at ?? null, w.props.at ?? null), source: 'the approval, and Interaction.at' });
    for (const old of loop.outs(v, 'SUPERSEDES')) add({ id: `e${old.id}-${v.id}`, kind: 'supersedes', from: old, to: v, at: a?.at ?? null, source: 'the approval' });
    // A revision proposed by a session that never received it: the proposal is a line of its own.
    for (const s of loop.outs(v, 'PROPOSED_BY')) {
      if (s.received?.some((x) => x.revisions.includes(v))) continue;
      const first = states.get(v)[0];
      add({ id: `e${s.id}-${v.id}`, kind: 'proposed', from: s, to: v, at: first?.at ?? null, source: first?.source ?? 'no recorded time' });
    }
  }

  const placed = items.filter((x) => x.key != null), unplaced = items.filter((x) => x.key == null);
  const keys = [...new Set(placed.map((x) => x.key))].sort();
  const moments = keys.map((key) => ({ key, at: placed.find((x) => x.key === key).at, items: placed.filter((x) => x.key === key) }));
  const indexOf = (key) => (key == null ? -1 : keys.indexOf(key));

  // The story steps. The rule that changed: a revision that replaced another. Its proposal, its approval, and the
  // passing check on the white path from that check back to the approved words.
  const changed = revisions.filter((v) => loop.outs(v, 'SUPERSEDES').length && approvedAt(v)).sort((a, b) => (approvedAt(a).key < approvedAt(b).key ? -1 : 1))[0] ?? null;
  const proposal = changed ? states.get(changed).find((x) => x.state === 'proposed') ?? null : null;
  const approval = changed ? approvedAt(changed) : null;
  const passing = loop.paths.find((p) => p.revision === changed)?.check ?? null;
  const resolve = (id, at, source) => {
    const def = LOOP_STEPS.find((s) => s.id === id);
    const key = timeKey(at);
    return { ...def, at: at ?? null, key, index: indexOf(key), source };
  };
  const steps = [
    resolve('proposal', proposal?.at, proposal?.source ?? 'no proposal recorded'),
    resolve('approval', approval?.at, approval?.source ?? 'no approval recorded'),
    resolve('pass', passing?.props.at, passing ? 'Check.at of the passing check on the white path' : 'no passing check on the white path'),
  ];
  return { events, items, states, moments, unplaced, steps, changed, proposal, approval, passing, last: moments.length - 1 };
}

/**
 * What the drawing holds at one moment: every item recorded by then, each revision in the state it was in, and who
 * held a replaced revision by then. index -1 is before the first moment; the last index also shows unplaced items.
 */
export function loopAt(loop, tl, index) {
  const i = Math.max(-1, Math.min(tl.last, index));
  const key = i >= 0 ? tl.moments[i].key : null;
  const atEnd = i === tl.last;
  const shown = (item) => (item.key == null ? atEnd : key != null && item.key <= key);
  const items = tl.items.filter(shown);
  const visible = new Set(items.filter((x) => x.node).map((x) => x.node));
  const revisions = new Map();
  for (const [v, list] of tl.states) {
    if (!visible.has(v)) continue;
    const upTo = list.filter((x) => key != null && x.key <= key);
    revisions.set(v, upTo[upTo.length - 1] ?? list[list.length - 1] ?? null);
  }
  const deliveries = items.filter((x) => x.kind === 'delivery');
  // Holders of a replaced revision by then: sessions that had received it and, by then, no revision newer than it (one
  // that SUPERSEDES it over one or more steps). At the last moment this is the stale set of query 01.
  const stale = [];
  for (const d of loop.decisions) {
    for (const old of d.revisions.filter((v) => revisions.get(v)?.state === 'superseded')) {
      const later = [...loop.newer(old)];
      for (const s of loop.sessions) {
        const got = (v) => deliveries.some((x) => x.session === s && x.revision === v);
        if (got(old) && !later.some(got)) stale.push({ session: s, decision: d, replaced: old });
      }
    }
  }
  const path = loop.paths.find((p) => [p.check, p.artifact, p.session, p.revision, p.words].every((x) => visible.has(x))
    && deliveries.some((x) => x.session === p.session && x.revision === p.revision)) ?? null;
  const step = [...tl.steps].reverse().find((s) => s.index >= 0 && s.index <= i) ?? null;
  return {
    index: i, key, at: i >= 0 ? tl.moments[i].at : null, atEnd, items, visible, revisions, deliveries, stale, path, step,
    arrived: i >= 0 ? tl.moments[i].items : [],
    sessions: loop.sessions.filter((s) => visible.has(s)),
    artifacts: loop.of('Artifact').filter((a) => visible.has(a)),
    checks: loop.of('Check').filter((c) => visible.has(c)),
    events: tl.events.filter((e) => e.key != null && key != null && e.key <= key),
  };
}
