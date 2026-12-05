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
    i, kind: 'decision', key, title, path, head, inTree: outside ? inTree : true, ended: outside && !inTree, endedAt: null, last: null, revisions: [] }));
  const revisions = raw.revisions.rows.map(([id, decision, seq, text, at, introducedBy, supersedes, inBriefs], i) => ({
    i, kind: 'revision', id, decision: decisions[decision], seq, text, at, t: t(at), introducedBy: commits[introducedBy],
    supersedes, supersededBy: null, briefs: inBriefs.map((b) => briefs[b]), isHead: false, ended: false, outside }));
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
      const lastBrief = d.last.briefs.reduce((m, b) => (m == null || b.at > m ? b.at : m), null);
      const next = briefs.filter((b) => lastBrief != null && b.at > lastBrief).reduce((m, b) => (m == null || b.at < m ? b.at : m), null);
      d.endedAt = next;
    } else { d.head = d.last; d.head.isHead = true; }
  }
  const records = raw.records.rows.map(([path, kind, date, cites]) => ({ path, kind, date, cites: cites.map((c) => commits[c]) }));
  const days = [...new Set(commits.map((c) => c.day))].sort();
  const groups = outside ? raw.meta.instructionFiles.map((x) => [x.path, x.path.split('/').pop()]) : BUILD_GROUPS;
  // With a scope, the commits before its first day are held only because the graph needs them.
  const scopeStart = outside && raw.meta.since ? Date.parse(raw.meta.since + 'T00:00:00Z') : null;
  return { meta: raw.meta, outside, bands, groups, scopeStart, areas: raw.areas, commits, files, briefs, decisions, revisions, records, days,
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
  // Holders of a replaced revision who received nothing newer: the shape of demo/queries/01-stale-work.cypher.
  const stale = [];
  for (const d of decisions) {
    for (const old of d.revisions.filter((v) => v !== d.head)) {
      for (const s of sessions) {
        const got = (v) => s.received.some((x) => x.revisions.includes(v));
        if (got(old) && !got(d.head)) stale.push({ session: s, decision: d, replaced: old });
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
  return { meta: raw.meta, nodes, rels, all, of, outs, ins, sessions, decisions, stale, paths };
}
