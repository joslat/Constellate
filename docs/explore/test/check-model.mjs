// Checks the explorer's numbers against Relate's own answers on the committed stores.
//
//   node docs/explore/test/check-model.mjs [path-to-relate-binary]
//
// The binary defaults to $CONSTELLATE_RELATE_BINARY, then tools/relate/bin/relate-<os>-<arch>. Every
// committed store is opened with --read-only; the one small graph built here is made in :memory:.
// relate 1.0.1 on Windows can hang at exit after a correct result,
// so each run has a time limit and is judged by its output. Exits 1 on any mismatch.
import { spawnSync } from 'node:child_process';
import { readFileSync, existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { decodeBuild, decodeLoop, staleWork, docsShare, commitsUnder, revisionsInForce, findDecision, shareUnder, BANDS,
  mostRewritten, rulesOlderThanFiles, underInstructions, rewritesSince, commitsMadeUnderBoth, phraseStood, pathsTheTreeNoLongerHas, loopTimeline, loopAt, wordedBy } from '../js/model.js';
import * as Q from '../js/cypher.js';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../../..');
const osName = { win32: 'windows', darwin: 'macos', linux: 'linux' }[process.platform];
const archName = { x64: 'amd64', arm64: 'arm64' }[process.arch];
const relate = process.argv[2] || process.env.CONSTELLATE_RELATE_BINARY ||
  path.join(root, 'tools/relate/bin', `relate-${osName}-${archName}${process.platform === 'win32' ? '.exe' : ''}`);
if (!existsSync(relate)) { console.error(`relate binary not found: ${relate}`); process.exit(1); }

const read = (p) => JSON.parse(readFileSync(path.join(root, p), 'utf8'));
const build = decodeBuild(read('docs/explore/data/build.json'));
const loop = decodeLoop(read('docs/explore/data/loop.json'));
const queries = read('docs/explore/data/queries.json');

function query(store, text, params = {}) {
  const extra = Object.entries(params).flatMap(([k, v]) => ['--param', `${k}=${v}`]);
  const access = store === ':memory:' ? [] : ['--read-only'];
  const r = spawnSync(relate, ['query', '-d', store, ...access, '--json', '--max-rows', '0', ...extra], { cwd: root, input: text, encoding: 'utf8', timeout: 60000 });
  const results = (r.stdout || '').split(/\r?\n/).filter((l) => l.startsWith('{')).map((l) => JSON.parse(l));
  const failed = results.find((x) => x.error);
  if (failed) throw new Error(`relate: ${JSON.stringify(failed.error)}`);
  return results.map((x) => x.data);
}
const fileText = (p) => { const f = queries.files.find((x) => x.path === p); if (!f) throw new Error(`queries.json lacks ${p}`); return f.text; };

let passed = 0, failed = 0;
function check(name, actual, expected) {
  const a = JSON.stringify(actual), e = JSON.stringify(expected);
  if (a === e) { passed++; console.log(`ok    ${name}: ${a}`); } else { failed++; console.log(`FAIL  ${name}: page ${a}, relate ${e}`); }
}

// Query files the page shows are the committed files, byte for byte (line endings as LF).
for (const f of queries.files) check(`text of ${f.path}`, f.text, readFileSync(path.join(root, f.path), 'utf8').replace(/\r\n/g, '\n'));

// Finding 1: work under the replaced first-harness revision (01b, statements 1 and 2).
const harness = findDecision(build, 'agents.loop.first-harness');
const old = harness.revisions[0];
const stale = staleWork(old);
const [t1, t2] = query('demo/constellate-build.rl', fileText('demo/build-queries/01b-work-under-a-replaced-rule-totals.cypher'));
check('01b files, code and test files, Copilot in name, .md, dated reviews, commits, code commits, days',
  [stale.files.length, stale.code.length, stale.copilotInName.length, stale.md.length, stale.datedReviews.length, stale.commits.length, stale.codeCommits.length, stale.firstDay, stale.lastDay],
  [t1[0].filesInTree, t1[0].codeAndTestFiles, t1[0].codeAndTestFilesWithCopilotInName, t1[0].mdFiles, t1[0].datedReviewRecords, t1[0].commits, t1[0].commitsOnCodeAndTest, t1[0].firstDay, t1[0].lastDay]);
const under = Object.fromEntries(t2.map((r) => [r.revisionInForce, r.commitsMadeUnderIt]));
check('01b commits made under #1 and #2', [commitsUnder(old).length, commitsUnder(harness.head).length], [under[old.id], under[harness.head.id]]);

// Query 01: code and test files per area.
const [perArea] = query('demo/constellate-build.rl', fileText('demo/build-queries/01-work-under-a-replaced-rule.cypher'));
const areas = {};
for (const f of stale.code) areas[f.area] = (areas[f.area] || 0) + 1;
check('01 code and test files per area', Object.entries(areas).sort(), perArea.map((r) => [r.area, r.files]).sort());

// Finding 2: documentation-only commits per day (04), and the docs band holds exactly those commits.
const [perDay] = query('demo/constellate-build.rl', fileText('demo/build-queries/04-commits-that-touched-no-code.cypher'));
const share = docsShare(build);
check('04 per day: commits, docsOnly, merges', share.days.map((d) => [d.day, d.commits, d.docsOnly, d.merges]), perDay.map((r) => [r.day, r.commits, r.docsOnly, r.merges]));
const docsBand = BANDS.findIndex((b) => b.id === 'docs');
check('docs band holds exactly the docsOnly commits', build.commits.filter((c) => c.band === docsBand).map((c) => c.i), build.commits.filter((c) => c.docsOnly).map((c) => c.i));

// Finding 3: the lean-delivery revision of 29 November. Commits made under it against all the others,
// with documentation-only commits, merges and day range, by the query the side panel shows.
const lean = findDecision(build, 'agents.delivery.2026-11-29-lean').revisions[0];
const leanShare = shareUnder(build, lean);
const [r3] = query('demo/constellate-build.rl', Q.shareUnder(lean).text);
const row3 = (x) => [x.commits, x.docsOnly, x.merges, x.firstDay, x.lastDay];
check(`finding 3, made under ${lean.id} (false, true): commits, docsOnly, merges, first day, last day`,
  [row3(leanShare.other), row3(leanShare.under)], [false, true].map((k) => { const r = r3.find((x) => x.madeUnderIt === k); return [r.commits, r.docsOnly, r.merges, r.firstDay, r.lastDay]; }));
check('finding 3 covers every commit', leanShare.under.commits + leanShare.other.commits, build.commits.length);
const replan = findDecision(build, 'agents.delivery.2026-12-04');

// Query 02: the file's latest commit, brief, revision count, five newest revisions.
const [q2] = query('demo/constellate-build.rl', fileText('demo/build-queries/02-file-back-to-its-rules.cypher'));
const file = build.files.find((f) => f.path === 'demo/constellate-loop.rl');
const inForce = revisionsInForce(file.last);
check('02 path from demo/constellate-loop.rl', [file.last.short, file.last.brief.id, inForce.length, inForce.slice(0, 5).map((v) => v.id)],
  [q2[0].lastCommit, q2[0].brief, q2[0].revisionsInBrief, q2.map((r) => r.revision)]);

// The queries the page writes for a pick: they run on the committed store and agree with the page.
const [g1, g2] = query('demo/constellate-build.rl', Q.revision(old).text);
check('generated revision query, replaced', [g1[0].filesInTree, g1[0].codeAndTestFiles, g1[0].commitsThatChangedThem, g2[0].commitsMadeUnderIt],
  [stale.files.length, stale.code.length, stale.commits.length, commitsUnder(old).length]);
const [h1] = query('demo/constellate-build.rl', Q.revision(replan.head).text);
check('generated revision query, current', h1[0].commitsMadeUnderIt, commitsUnder(replan.head).length);
const someCommit = build.commits.find((c) => c.short === '7770cad') ?? build.commits[build.commits.length - 1];
const [c1, c2] = query('demo/constellate-build.rl', Q.commit(someCommit).text);
check(`generated commit query ${someCommit.short}`, [c1.length, c2.map((r) => r.path)], [revisionsInForce(someCommit).length, someCommit.files.map((f) => f.file.path).sort()]);
const someFile = build.files.find((f) => f.path === 'src/Constellate.Recorder.Ahp/CopilotCodingRun.cs');
const [f1] = query('demo/constellate-build.rl', Q.file(queries, someFile).text);
check(`generated file query ${someFile.path}`, [someFile.last.short, revisionsInForce(someFile.last).slice(0, 5).map((v) => v.id)], [f1[0].lastCommit, f1.map((r) => r.revision)]);
const importer = loop.sessions.find((x) => x.props.role === 'Importer');
const [n1] = query('demo/constellate-loop.rl', Q.loopNode(importer).text);
check('generated loop node query, Importer', n1.length, importer.out.length + importer.in.length);

// Store totals.
check('build entries', build.meta.counts.entries, build.meta.counts.nodes + build.meta.counts.relationships);

// The recorded loop: stale holders (01) and the white path (02).
const [l1] = query('demo/constellate-loop.rl', fileText('demo/queries/01-stale-work.cypher'));
check('loop 01 stale holders', loop.stale.map((s) => s.session.props.role).sort(), l1.map((r) => r.session).sort());
const [l2] = query('demo/constellate-loop.rl', fileText('demo/queries/02-path-to-your-words.cypher'));
check('loop 02 path', loop.paths.map((p) => [p.check.props.rowCount, p.artifact.props.path, p.session.props.role, p.words.props.text]),
  l2.map((r) => [r.rows, r.file, r.session, r.words]));

// The links of the event log, the proposals and the approval (demo/queries/04), and who worded the approved sentence.
const [l4] = query('demo/constellate-loop.rl', fileText('demo/queries/04-what-the-event-log-recorded.cypher'));
const recordedBy = (e) => loop.outs(e, 'RECORDS');
const reachesRule = loop.of('SceneEvent').filter((e) => recordedBy(e).some((x) => ['INCLUDES', 'PROPOSES', 'APPROVES'].some((t) => loop.outs(x, t).length)));
check('loop 04: the entries that reach a rule, by sequence number and what they recorded',
  reachesRule.map((e) => [e.props.seq, recordedBy(e)[0].label]).sort((a, b) => a[0] - b[0]), l4.map((r) => [r.entry, r.recorded]));
const [alone] = query('demo/constellate-loop.rl', 'MATCH (n) WHERE NOT (n)--() RETURN labels(n)[0] AS label ORDER BY label');
check('loop: nodes without a relationship, in the data file and in the store',
  loop.all.filter((x) => !x.out.length && !x.in.length).map((x) => x.label).sort(), alone.map((r) => r.label));
check('loop: every event-log entry records exactly one node', loop.of('SceneEvent').map((e) => recordedBy(e).length).every((k) => k === 1), true);
check('loop: each proposal has its rule, its revision and its session; the approval its revision and its proposal',
  [loop.of('LedgerProposal').map((p) => [loop.ins(p, 'HAS_PROPOSAL')[0]?.props.key === p.props.key, loop.outs(p, 'PROPOSES')[0]?.props.id === p.props.revision, loop.outs(p, 'MADE_BY')[0]?.label]),
    loop.of('LedgerApproval').map((a) => [loop.outs(a, 'APPROVES')[0]?.props.id === a.props.result, loop.outs(a, 'ANSWERS')[0]?.props.revision === a.props.candidate])],
  [loop.of('LedgerProposal').map(() => [true, true, 'Session']), loop.of('LedgerApproval').map(() => [true, true])]);
// In the recorded run the Proposer's proposal held other words than the approved sentence: the label names no proposer.
const approvedRevision = loop.of('Revision').find((v) => v.props.state === 'approved');
const proposalEntry = JSON.parse(loop.ins(loop.ins(approvedRevision, 'PROPOSES')[0], 'RECORDS')[0].props.json);
check('loop: the approved sentence differs from the words of the proposal the log recorded, so no proposer is named',
  [proposalEntry.Payload.Revision.text === approvedRevision.props.text, wordedBy(loop, approvedRevision)], [false, null]);
// The same data with the proposal's words made equal to the approved sentence: the label names the session that proposed.
{
  const raw = read('docs/explore/data/loop.json');
  const eventRow = raw.nodes.rows.find(([, labels, props]) => labels[0] === 'SceneEvent' && props.seq === proposalEntry.Seq);
  const entry = JSON.parse(eventRow[2].json); entry.Payload.Revision.text = approvedRevision.props.text; eventRow[2].json = JSON.stringify(entry);
  const same = decodeLoop(raw);
  check('loop: where a session proposed the approved words exactly, the label names that session',
    wordedBy(same, same.of('Revision').find((v) => v.props.state === 'approved'))?.props.role, 'Proposer');
}

// ---- The recorded loop in time: the replay ---------------------------------------------------------
// Every mark the loop drawing shows has a moment taken from a recorded value, the three story steps resolve to
// recorded times in order, and at every moment the marks on screen are what the store had recorded by then.
const tl = loopTimeline(loop);
const relOf = (s, packet) => loop.rels.find((r) => r.type === 'RECEIVED' && r.start === s && r.end === packet);
const eventBySeq = (seq) => loop.of('SceneEvent').find((e) => e.props.seq === seq);
const eventOf = (kind, revisionId) => tl.events.find((e) => e.kind === kind && e.payload?.Revision?.id === revisionId);
const drawnLabels = ['Session', 'Revision', 'Interaction', 'Artifact', 'Check'];
check('replay: every mark the loop view draws has a recorded moment, and none is left unplaced',
  [loop.all.filter((x) => drawnLabels.includes(x.label)).every((x) => tl.items.some((i) => i.node === x && i.key)), tl.unplaced.length],
  [true, 0]);
const momentRows = [];
for (const it of tl.items) {
  let want;
  if (it.kind === 'session') want = it.node.props.started;
  else if (it.kind === 'delivery') want = relOf(it.session, it.packet).props.at;
  else if (it.kind === 'check' || it.kind === 'checked') want = (it.node ?? it.to).props.at;
  else if (it.kind === 'words') want = it.node.props.at;
  else if (it.kind === 'artifact' || it.kind === 'produced') want = eventBySeq((it.node ?? it.to).props.observedSequence).props.at;
  else if (it.kind === 'revision' || it.kind === 'proposed') want = eventOf('InputNeeded', (it.node ?? it.to).props.id).at;
  else if (it.kind === 'state' && it.record.state === 'approved') want = it.node.props.at;
  else if (it.kind === 'state' || it.kind === 'supersedes') { const newer = it.kind === 'state' ? loop.ins(it.node, 'SUPERSEDES')[0] : it.to; want = newer.props.at; }
  else if (it.kind === 'derived') want = it.to.props.at;
  momentRows.push([it.id, it.kind, it.at === want]);
}
check(`replay: each of the ${tl.items.length} items is placed at the recorded value it names`, momentRows.filter((r) => !r[2]).map((r) => r.slice(0, 2)), []);
check('replay: an approved revision\'s Revision.at is its InputAnswered entry\'s time, a first revision\'s is its InputNeeded entry\'s',
  loop.of('Revision').map((v) => (v.props.state === 'approved' ? eventOf('InputAnswered', v.props.id)?.at : v === v.decision?.revisions[0] ? eventOf('InputNeeded', v.props.id)?.at : v.props.at)),
  loop.of('Revision').map((v) => v.props.at));
check('replay: the event log has one entry per SceneEvent, ordered by seq, each with a kind', [tl.events.length, tl.events.every((e, i) => !i || e.seq > tl.events[i - 1].seq), tl.events.every((e) => e.kind)],
  [loop.meta.counts.nodesByLabel.SceneEvent, true, true]);
const v2 = tl.changed;
check('replay: the three steps are the proposal (an InputNeeded entry), the approval (Revision.at) and the passing check (Check.at), in that order',
  [tl.steps.map((s) => s.name), tl.steps.map((s) => s.at), tl.steps[0].index < tl.steps[1].index && tl.steps[1].index < tl.steps[2].index, tl.steps[2].index === tl.last],
  [['1 Proposal waits', '2 Rule changed', '3 Fix passes'], [eventOf('InputNeeded', v2.props.id).at, v2.props.at, loop.paths[0].check.props.at], true, true]);
const lastScene = loopAt(loop, tl, tl.last);
check('replay: at the last moment, the rule states, the holders of the replaced rule and the white path are those of the store',
  [[...lastScene.revisions].map(([v, r]) => [v.props.id, r.state, r.basis, r.text]).sort(), lastScene.stale.map((s) => s.session.props.role).sort(), lastScene.path === loop.paths[0]],
  [loop.of('Revision').map((v) => [v.props.id, v.props.state, v.props.basis, v.props.text]).sort(), loop.stale.map((s) => s.session.props.role).sort(), true]);

// Each moment against the store: the page's query for that moment, run on demo/constellate-loop.rl.
const stateWord = { superseded: 'replaced', approved: 'approved', proposed: 'proposed' };
const keyed = (rows) => rows.map((r) => JSON.stringify(r)).sort();
for (let i = 0; i < tl.moments.length; i++) {
  const sc = loopAt(loop, tl, i), step = tl.steps.find((s) => s.index === i);
  const [ss, dd, vv, ff, cc, ee] = query('demo/constellate-loop.rl', Q.loopMoment(sc.at, step?.name).text);
  const page = [
    keyed(sc.sessions.map((s) => [s.props.role, s.props.started])),
    keyed(sc.deliveries.map((x) => [x.session.props.role, x.revision.props.id, relOf(x.session, x.packet).props.at])),
    keyed([...sc.revisions].map(([v, r]) => [v.decision.props.key, v.props.id, stateWord[r.state] ?? r.state])),
    keyed(sc.artifacts.map((a) => [a.session.props.role, a.props.path, a.props.observedSequence])),
    keyed(sc.checks.map((c) => [loop.outs(c, 'CHECKED_AGAINST')[0].props.path, c.props.passed, c.props.rowCount])),
    keyed(sc.events.map((e) => [e.seq, e.kind])),
  ];
  const store = [
    keyed(ss.map((r) => [r.session, r.started])), keyed(dd.map((r) => [r.session, r.revision, r.received])), keyed(vv.map((r) => [r.rule, r.revision, r.state])),
    keyed(ff.map((r) => [r.session, r.file, r.seq])), keyed(cc.map((r) => [r.file, r.passed, r.rows])), keyed(ee.map((r) => [r.seq, r.kind])),
  ];
  check(`replay moment ${i + 1} of ${tl.moments.length} (${sc.at}${step ? `, ${step.name}` : ''}): sessions, deliveries, rule states, files, checks and event log by then`,
    page, store);
}
const atStep = (id) => loopAt(loop, tl, tl.steps.find((s) => s.id === id).index);
const brief = (sc) => [sc.sessions.map((s) => s.props.role), sc.checks.map((c) => `${c.props.rowCount}:${c.props.passed}`), sc.stale.map((s) => s.session.props.role), !!sc.path];
check('replay steps: sessions, checks, holders of the replaced rule, white path',
  ['proposal', 'approval', 'pass'].map((id) => brief(atStep(id))),
  [[['Importer', 'Control', 'Proposer'], ['23:false'], [], false], [['Importer', 'Control', 'Proposer'], ['23:false'], l1.map((r) => r.session).sort((a, b) => loop.sessions.findIndex((s) => s.props.role === a) - loop.sessions.findIndex((s) => s.props.role === b)), false],
    [loop.sessions.map((s) => s.props.role), ['23:false', '24:true'], l1.map((r) => r.session).sort((a, b) => loop.sessions.findIndex((s) => s.props.role === a) - loop.sessions.findIndex((s) => s.props.role === b)), true]]);

// ---- Query 01 on three revisions of one rule ------------------------------------------------------
// Revision 3 is current and SUPERSEDES 2, which SUPERSEDES 1. A session that received 1 and then 2 holds 2 only; one
// that received only 1 holds 1; one that received 3 holds nothing. The same small graph is built in Relate's memory
// and run through the committed query 01, and given to the page's model as a data file of the loop's shape.
{
  const at = (s) => `2026-01-01T00:00:${s}Z`;
  const revs = [['r1', 'v1', 'superseded', at('01')], ['r2', 'v2', 'superseded', at('03')], ['r3', 'v3', 'approved', at('05')]];
  const holders = [['s1', 'Moved past v1', at('00.1'), [['r1', at('02')], ['r2', at('04')]]], ['s2', 'Only v1', at('00.2'), [['r1', at('02')]]],
    ['s3', 'Has v3', at('00.3'), [['r1', at('02')], ['r3', at('06')]]]];
  const nodes = [['d', ['Decision'], { key: 'import.checkpoint' }]];
  const rels = [['h', 'HEAD', 'd', 'r3', {}], ['x3', 'SUPERSEDES', 'r3', 'r2', {}], ['x2', 'SUPERSEDES', 'r2', 'r1', {}]];
  for (const [id, text, state, when] of revs) nodes.push([id, ['Revision'], { id, text, state, basis: 'user-stated', at: when }]);
  const create = ["CREATE (d:Decision {key: 'import.checkpoint'})", ...revs.map(([id, text]) => `(${id}:Revision {id: '${id}', text: '${text}'})`),
    '(d)-[:HEAD]->(r3)', '(r3)-[:SUPERSEDES]->(r2)', '(r2)-[:SUPERSEDES]->(r1)'];
  for (const [id, role, started, got] of holders) {
    nodes.push([id, ['Session'], { id, role, started }]);
    create.push(`(${id}:Session {id: '${id}', role: '${role}'})`);
    got.forEach(([revision, when], k) => {
      const packet = `${id}p${k}`;
      nodes.push([packet, ['Packet'], { id: packet }]);
      rels.push([`${packet}r`, 'RECEIVED', id, packet, { at: when }], [`${packet}i`, 'INCLUDES', packet, revision, {}]);
      create.push(`(${id})-[:RECEIVED]->(:Packet {id: '${packet}'})-[:INCLUDES]->(${revision})`);
    });
  }
  const [, q01] = query(':memory:', `${create.join(',\n')};\n${fileText('demo/queries/01-stale-work.cypher')}`);
  const relateRows = q01.map((r) => [r.session, r.replacedRule]).sort();
  check('query 01 on three revisions: Relate lists the session that received 1 and 2 once, for 2', relateRows, [['Moved past v1', 'v2'], ['Only v1', 'v1']]);
  const fx = decodeLoop({ nodes: { rows: nodes }, relationships: { rows: rels } });
  const pageRows = (list) => list.map((x) => [x.session.props.role, x.replaced.props.text]).sort();
  check('query 01 on three revisions: the page\'s holders of a replaced rule', pageRows(fx.stale), relateRows);
  const fxTl = loopTimeline(fx);
  check('query 01 on three revisions: the page\'s holders at the end of the replay', pageRows(loopAt(fx, fxTl, fxTl.last).stale), relateRows);
}

// ---- Outside repositories ------------------------------------------------------------------------
// Each outside dataset beside the page against its own store: the questions of demo/outside-queries, answered
// by the page's model from the data file and by Relate from the .rl file.
const datasets = read('docs/explore/data/datasets.json').datasets;
check('datasets.json: this repository\'s own build is first', [datasets[0].name, datasets[0].file, datasets[0].kind], ['constellate', 'build.json', 'build']);
// A file per store for query 03, the ones its comment names.
const probe = { relate: 'relate/relate-executor/src/adjacency/bitpack.rs', goose: '.github/workflows/ci.yml', 'browser-use': '.github/CONTRIBUTING.md' };
const nowOf = (v) => { const k = rewritesSince(v); return k == null ? 'rule no longer in the file' : k === 0 ? 'still the current words' : `${k} rewrites since`; };
const tally = (list) => Object.entries(list.reduce((m, x) => ({ ...m, [x]: (m[x] || 0) + 1 }), {})).sort();
for (const ds of datasets.filter((d) => d.kind === 'outside')) {
  const raw = read(`docs/explore/data/${ds.file}`);
  const m = decodeBuild(raw), store = raw.meta.store, tag = ds.name;
  const text = (p) => raw.meta.queryFiles.find((x) => x.path === `demo/outside-queries/${p}.cypher`).text;
  const outsideQ = Q.outsideFiles(raw.meta);
  for (const f of raw.meta.queryFiles) check(`${tag}: text of ${f.path}`, f.text, readFileSync(path.join(root, f.path), 'utf8').replace(/\r\n/g, '\n'));
  check(`${tag}: dataset is the store named in datasets.json`, [raw.meta.name, raw.meta.repository, raw.meta.licence, outsideQ.files.every((f) => f.store === store)], [ds.name, ds.repository, ds.licence, true]);

  // The store's own counts, and the data file's tables against them.
  const [labels, types] = query(store, 'MATCH (n) RETURN labels(n)[0] AS label, count(*) AS n ORDER BY label; MATCH ()-[r]->() RETURN type(r) AS type, count(*) AS n ORDER BY type;');
  check(`${tag}: nodes by label`, Object.fromEntries(labels.map((r) => [r.label, r.n])), raw.meta.counts.nodesByLabel);
  check(`${tag}: relationships by type`, Object.fromEntries(types.map((r) => [r.type, r.n])), raw.meta.counts.relationshipsByType);
  const c = raw.meta.counts;
  check(`${tag}: entries, at most 20,000`, [c.entries, c.entries <= 20000], [labels.reduce((s, r) => s + r.n, 0) + types.reduce((s, r) => s + r.n, 0), true]);
  check(`${tag}: decoded commits, files, briefs, rules, revisions, LAST_CHANGED_BY, MADE_UNDER, SUPERSEDES, HEAD`,
    [m.commits.length, m.files.length, m.briefs.length, m.decisions.length, m.revisions.length, m.files.filter((f) => f.last).length,
      m.commits.filter((x) => x.brief).length, m.revisions.filter((v) => v.supersedes).length, m.decisions.filter((d) => d.head).length],
    [c.nodesByLabel.Commit, c.nodesByLabel.File, c.nodesByLabel.Brief, c.nodesByLabel.Decision, c.nodesByLabel.Revision, c.relationshipsByType.LAST_CHANGED_BY,
      c.relationshipsByType.MADE_UNDER, c.relationshipsByType.SUPERSEDES, c.relationshipsByType.HEAD]);
  // The paths the words name: the data file's namedPaths and names tables against the store's NamedPath nodes and
  // its NAMES, IS_FILE and LEFT_IN relationships.
  check(`${tag}: decoded named paths, NAMES, IS_FILE, LEFT_IN`,
    [m.namedPaths.length, m.revisions.reduce((k, v) => k + v.names.length, 0), m.namedPaths.filter((x) => x.file).length, m.namedPaths.filter((x) => x.leftIn).length],
    [c.nodesByLabel.NamedPath ?? 0, c.relationshipsByType.NAMES ?? 0, c.relationshipsByType.IS_FILE ?? 0, c.relationshipsByType.LEFT_IN ?? 0]);
  const [storedPaths, storedNames] = query(store, 'MATCH (p:NamedPath) OPTIONAL MATCH (p)-[:IS_FILE]->(f:File) OPTIONAL MATCH (p)-[:LEFT_IN]->(c:Commit) RETURN p.path AS path, p.inTree AS inTree, f.path AS file, c.hash AS leftIn ORDER BY path; MATCH (v:Revision)-[n:NAMES]->(p:NamedPath) RETURN v.id AS revision, p.path AS path, n.written AS written ORDER BY revision, path;');
  check(`${tag}: every named path, whether the tree has it, its file or the commit it left in, page against store`,
    m.namedPaths.map((x) => [x.path, x.inTree, x.file?.path ?? null, x.leftIn?.hash ?? null]), storedPaths.map((r) => [r.path, r.inTree, r.file, r.leftIn]));
  check(`${tag}: every NAMES relationship, with the words as written, page against store`,
    m.revisions.flatMap((v) => v.names.map((x) => JSON.stringify([v.id, x.namedPath.path, x.written]))).sort(), storedNames.map((r) => JSON.stringify([r.revision, r.path, r.written])).sort());
  check(`${tag}: every file's band is in meta.bands`, m.files.every((f) => f.band >= 0 && f.band < raw.meta.bands.length), true);
  const docsBand = m.bands.findIndex((b) => b.id === 'docs');
  check(`${tag}: the docs band holds exactly the docsOnly commits`, m.commits.filter((x) => x.band === docsBand).map((x) => x.i), m.commits.filter((x) => x.docsOnly).map((x) => x.i));

  // 01: the most rewritten rules, a variable-length SUPERSEDES path.
  const [q01] = query(store, text('01-most-rewritten-rules'));
  check(`${tag}: 01 most rewritten rules`, mostRewritten(m).slice(0, q01.length).map((r) => [r.file, r.rule, r.revisions, r.stillInFile, r.dates, r.newest.id]),
    q01.map((r) => [r.file, r.rule, r.revisions, r.stillInFile, r.dates, r.newest]));

  // 02 and 02b: files last changed while replaced words stood, per revision and per area.
  const staleRows = m.revisions.map((v) => ({ v, s: staleWork(v) })).filter((x) => x.s && x.s.files.length);
  const [q02] = query(store, text('02-still-as-it-was'));
  const key02 = (r) => JSON.stringify(r);
  check(`${tag}: 02 replaced revisions with files last changed under them (${q02.length} rows)`,
    staleRows.map(({ v, s }) => key02([v.id, v.at.slice(0, 10), v.supersededBy.at.slice(0, 10), s.replacing.short, s.files.length, s.areas.length, s.firstDay, s.lastDay])).sort(),
    q02.map((r) => key02([r.replaced, r.wordsFrom, r.replacedOn, r.replacedIn, r.files, r.areas, r.firstDay, r.lastDay])).sort());
  const [q02b] = query(store, text('02b-still-as-it-was-by-area'));
  check(`${tag}: 02b per area (${q02b.length} rows)`, staleRows.flatMap(({ v, s }) => s.areas.map((a) => key02([v.id, a.area, a.files]))).sort(),
    q02b.map((r) => key02([r.replaced, r.area, r.files])).sort());

  // 03: a file back to the words in force, committed with a parameter and as the page writes it.
  const pf = m.files.find((f) => f.path === probe[tag]);
  const words = revisionsInForce(pf.last);
  const page03 = [pf.last.short, pf.last.brief?.id ?? null, words.length, tally(words.map(nowOf))];
  const of03 = (rows) => [rows[0].lastChangedBy, rows[0].brief, rows.filter((r) => r.rule != null).length, tally(rows.filter((r) => r.rule != null).map((r) => r.now))];
  const [q03] = query(store, text('03-file-back-to-the-words'), { path: pf.path });
  check(`${tag}: 03 with --param path=${pf.path}`, page03, of03(q03));
  const [g03] = query(store, Q.outsideFile(pf, store).text);
  check(`${tag}: generated file query ${pf.path}`, page03, of03(g03));

  // 04: commits in scope and files in the tree, by whether an instruction file was in the tree.
  const u = underInstructions(m);
  const [s1, s2, s3] = query(store, text('04-work-after-the-first-instruction-file'));
  const by = (rows, k) => Object.fromEntries(rows.map((r) => [String(r[k]), r]));
  const r2 = by(s2, 'madeUnderInstructions'), r3 = by(s3, 'lastChangedUnderInstructions');
  const row4 = (x) => (x ? [x.commits, x.docsOnly, x.firstDay, x.lastDay] : [0, 0, null, null]);
  check(`${tag}: 04 first state of the instruction files`, [u.firstBrief.id, u.firstBrief.at.slice(0, 10)], [s1[0].firstBrief, s1[0].firstInstructionFileOn]);
  check(`${tag}: 04 commits in scope under an instruction file and not: commits, docsOnly, first day, last day`,
    [row4(u.under), u.other.commits ? row4(u.other) : row4(null)], [row4(r2.true), row4(r2.false)]);
  check(`${tag}: 04 files last changed under an instruction file and not`, [u.filesUnder, u.filesOther], [r3.true?.filesInTree ?? 0, r3.false?.filesInTree ?? 0]);

  // 05: rules that ended, with the date their next state without them was first seen.
  const [q05] = query(store, text('05-rules-that-ended'));
  check(`${tag}: 05 rules that ended (${q05.length})`, m.decisions.filter((d) => d.ended).map((d) => key02([d.path, d.title, d.last.seq, d.stood.seq, d.stood.at.slice(0, 10), d.endedAt?.slice(0, 10) ?? null])).sort(),
    q05.map((r) => key02([r.file, r.rule, r.revisions, r.lastWordsWereRevision, r.lastWordsFrom, r.nextStateWithoutItOn])).sort());

  // 06: current rules whose words name a file that changed after them.
  const [q06] = query(store, text('06-rules-older-than-the-files-they-name'));
  check(`${tag}: 06 rules older than the files they name (${q06.length})`, rulesOlderThanFiles(m).map(({ revision: v, file: f }) => [v.decision.path, v.decision.title, v.at.slice(0, 10), f.path, f.last.day, f.last.short]),
    q06.map((r) => [r.file, r.rule, r.wordsFrom, r.names, r.fileLastChanged, r.lastChangedBy]));

  // The finding cards: each card's query, run now, gives the values the data file carries, and the page's own
  // count from the data agrees where the card is about files last changed under replaced words.
  for (const f of raw.meta.findings) {
    const v = m.revisions[f.revisionIndex];
    const all = query(store, readFileSync(path.join(root, f.query), 'utf8'))[f.statement];
    // A query with one row per quoted phrase: the card's row names it by the values of some of its columns.
    const rows = f.row ? all.filter((r) => Object.entries(f.row).every(([k, x]) => String(r[k]) === x)) : all;
    check(`${tag}: finding "${f.title}" is one row, and the data file holds its values`, [rows.length, Object.fromEntries(Object.keys(f.values).map((k) => [k, rows[0]?.[k]]))], [1, f.values]);
    check(`${tag}: finding revision`, v.id, f.revision);
    if (f.phrase != null) {
      // Quoted words: the page walks back over SUPERSEDES from the data, and gets what Relate gets from the store.
      const r = rows[0], st = phraseStood(v, f.phrase);
      check(`${tag}: finding "${f.title}": the revisions that carry the words, by the page's walk, by the data file's carriers and by Relate`,
        [st?.carriers.map((x) => x.id), f.carriers.map((i) => m.revisions[i].id)], [r.carriedBy, r.carriedBy]);
      // Query 22 (a card with a path) returns no first and last day; its other columns mean what those of 20 and 21 do.
      check(`${tag}: finding "${f.title}": first revision, its date and commit, revisions of the rule, commits while the words stood${f.path != null ? '' : ', first and last day'}, counted by the page`,
        [st.first.seq, st.first.at.slice(0, 10), st.first.introducedBy.short, st.carriers.length, st.revisionsOfTheRule, st.commits.length, ...(f.path != null ? [] : [st.commits[0]?.day, st.commits[st.commits.length - 1]?.day])],
        [r.firstRevision, r.since, r.sinceCommit, r.revisionsCarryingIt, r.revisionsOfTheRule, r.commitsWhileItStood, ...(f.path != null ? [] : [r.firstDay, r.lastDay])]);
      if (f.path != null) {
        // Found with no phrase: the page's walk over the data file's NAMES rows gives the row the card was filled from.
        const found = pathsTheTreeNoLongerHas(m).find((x) => x.head === v && x.namedPath.path === f.path);
        check(`${tag}: finding "${f.title}": the path, the words as written, the commit it left in, the last commit that had it and the commits made after it left, by the page's walk over NAMES`,
          [found?.namedPath.path, found?.written, found?.left.short, found?.left.day, found?.last?.short, found?.after?.length, found?.carriers.map((x) => x.id)],
          [r.path, f.phrase, r.leftIn, r.leftOn, r.lastInTree, r.commitsAfterItLeft, r.carriedBy]);
      }
      if (r.inScope != null) check(`${tag}: finding "${f.title}": commits in the store's scope, counted by the page`, st.commits.filter((c) => c.inScope).length, r.inScope);
      check(`${tag}: finding "${f.title}": the card says what the tree has, with each git command and its output`,
        [typeof f.tree?.says === 'string' && f.tree.says.length > 0, (f.tree?.read ?? []).length > 0 && f.tree.read.every((x) => x.command.startsWith('git --git-dir=$') && typeof x.output === 'string')], [true, true]);
    }
    if (f.with != null) check(`${tag}: finding "${f.title}": commits made under both revisions, counted by the page`, commitsMadeUnderBoth(v, m.revisions[f.withIndex]).length, f.values.commitsMadeUnderBoth);
    const s = staleWork(v);
    if (s && f.values.files != null) check(`${tag}: finding files counted by the page`, s.files.length, f.values.files);
    if (s && f.values.rustFiles != null) {
      check(`${tag}: finding Rust files counted by the page`, [s.files.filter((x) => x.path.endsWith('.rs')).length, m.files.filter((x) => x.path.endsWith('.rs')).length],
        [f.values.rustFiles, f.values.rustFilesInTree]);
    }
    // The page's generated query for the picked revision agrees with the page.
    const g = query(store, Q.outsideRevision(v, store).text);
    const under = commitsUnder(v);
    if (s) check(`${tag}: generated revision query ${v.id}`, [s.files.length, s.commits.length, s.firstDay, s.lastDay, under.length, under.filter((x) => x.inScope).length],
      [g[0][0].filesInTree, g[0][0].commitsThatLastChangedThem, g[0][0].firstDay, g[0][0].lastDay, g[1][0].commitsMadeUnderIt, g[1][0].inScope]);
    else check(`${tag}: generated revision query ${v.id}`, [under.length, under.filter((x) => x.inScope).length], [g[0][0].commitsMadeUnderIt, g[0][0].inScope]);
  }
  // Queries 20 and 21, every row: how long each quoted phrase has stood, by the page's walk and by Relate.
  for (const qf of raw.meta.queryFiles.filter((x) => /\/2\d-[^/]+\.cypher$/.test(x.path) && x.text.includes(store))) {
    const [rows] = query(store, qf.text);
    const phrases = [...qf.text.match(/^UNWIND \[(.*)\] AS phrase$/m)[1].matchAll(/'([^']*)'|"([^"]*)"/g)].map((x) => x[1] ?? x[2]);
    const page = phrases.flatMap((p) => m.decisions.filter((d) => d.head && d.head.text.includes(p)).map((d) => {
      const st = phraseStood(d.head, p);
      return JSON.stringify([p, d.path, d.title, st.first.seq, st.first.at.slice(0, 10), st.carriers.length, st.revisionsOfTheRule, st.commits.length, st.carriers.map((x) => x.id)]);
    })).sort();
    check(`${tag}: ${qf.path.split('/').pop()}, every phrase and rule (${rows.length} rows), page against store`, page,
      rows.map((r) => JSON.stringify([r.phrase, r.file, r.rule, r.firstRevision, r.since, r.revisionsCarryingIt, r.revisionsOfTheRule, r.commitsWhileItStood, r.carriedBy])).sort());
  }
  // Query 22, every row, given no phrase: the paths a rule's current words name that the tree no longer has, by the
  // page's walk over the data file's NAMES rows and by Relate. A data file of a store with a scope does not carry
  // which parent is the first, so there the page gives no last commit and no count after the path left.
  {
    const [rows] = query(store, text('22-paths-the-tree-no-longer-has'));
    const whole = raw.meta.since == null;
    check(`${tag}: 22 paths the tree no longer has (${rows.length} rows), page against store`,
      pathsTheTreeNoLongerHas(m).map((x) => [x.decision.path, x.decision.title, x.written, x.namedPath.path, x.left.day, x.left.short, x.last?.short ?? null, x.first.seq, x.first.at.slice(0, 10),
        x.first.introducedBy.short, x.carriers.length, x.revisionsOfTheRule, x.commits.length, x.after?.length ?? null, x.carriers.map((v) => v.id)]),
      rows.map((r) => [r.file, r.rule, r.written, r.path, r.leftOn, r.leftIn, whole ? r.lastInTree : null, r.firstRevision, r.since, r.sinceCommit, r.revisionsCarryingIt, r.revisionsOfTheRule,
        r.commitsWhileItStood, whole ? r.commitsAfterItLeft : null, r.carriedBy]));
    // The same question without the HEAD: every stored path that left the tree, and how many commits have a
    // first-parent line that goes back to the commit it left in, when the data file can say which parent is first.
    if (whole) {
      const [walked] = query(store, 'MATCH (p:NamedPath {inTree: false})-[:LEFT_IN]->(left:Commit) OPTIONAL MATCH (left) (()<-[:PARENT {index: 1}]-())+ (later:Commit) RETURN p.path AS path, left.hash AS leftIn, count(DISTINCT later) AS later ORDER BY path;');
      const reaches = (c, left) => { for (let x = c.parents[0]; x; x = x.parents[0]) if (x === left) return true; return false; };
      check(`${tag}: commits whose first-parent line goes back to the commit each path left in (${walked.length} paths), page against store`,
        m.namedPaths.filter((x) => x.leftIn).map((x) => [x.path, x.leftIn.hash, m.commits.filter((k) => reaches(k, x.leftIn)).length]), walked.map((r) => [r.path, r.leftIn, r.later]));
    }
  }
  const top = mostRewritten(m)[0].newest;
  const [gc1, gc2] = query(store, Q.outsideCommit(top.introducedBy, store).text);
  check(`${tag}: generated commit query ${top.introducedBy.short}`, [revisionsInForce(top.introducedBy).length, top.introducedBy.files.map((x) => x.file.path).sort()],
    [gc1.length, gc2.map((r) => r.path)]);
}

console.log(`${failed ? 'FAILED' : 'PASSED'}: ${passed} passed, ${failed} failed`);
process.exit(failed ? 1 : 0);
