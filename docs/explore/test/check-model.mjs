// Checks the explorer's numbers against Relate's own answers on the committed stores.
//
//   node docs/explore/test/check-model.mjs [path-to-relate-binary]
//
// The binary defaults to $CONSTELLATE_RELATE_BINARY, then tools/relate/bin/relate-<os>-<arch>. Every
// store is opened with --read-only. relate 1.0.1 on Windows can hang at exit after a correct result,
// so each run has a time limit and is judged by its output. Exits 1 on any mismatch.
import { spawnSync } from 'node:child_process';
import { readFileSync, existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { decodeBuild, decodeLoop, staleWork, docsShare, commitsUnder, revisionsInForce, findDecision, shareUnder, BANDS } from '../js/model.js';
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

function query(store, text) {
  const r = spawnSync(relate, ['query', '-d', store, '--read-only', '--json', '--max-rows', '0'], { cwd: root, input: text, encoding: 'utf8', timeout: 60000 });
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

console.log(`${failed ? 'FAILED' : 'PASSED'}: ${passed} passed, ${failed} failed`);
process.exit(failed ? 1 : 0);
