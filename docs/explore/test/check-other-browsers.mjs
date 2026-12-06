// Opens the explorer in WebKit (Safari's engine) and Firefox and checks what a judge would do first: Relate's
// repository draws, a finding opens, Cypher runs in the page, the recorded run replays to its end and its stale-work
// query returns two rows, another repository draws, and nothing is logged as an error.
//
//   node check-other-browsers.mjs [webkit] [firefox]
//
// Needs Playwright with those two browsers (npm install playwright; npx playwright install webkit firefox), run
// from a folder where 'playwright' resolves, and the docs folder served on this machine:
//   EXPLORER_BASE   default http://127.0.0.1:8765        SHOTS   a folder for pictures and report.json
// The other checks in this folder use Chrome; this one is separate so that they need no extra download.
import { webkit, firefox } from 'playwright';
import { mkdirSync, writeFileSync } from 'node:fs';

const BASE = process.env.EXPLORER_BASE || 'http://127.0.0.1:8765';
const OUT = process.env.SHOTS || 'other-browser-shots';
mkdirSync(OUT, { recursive: true });
const engines = { webkit, firefox };
const wanted = process.argv.slice(2).length ? process.argv.slice(2) : ['webkit', 'firefox'];
const report = [];

async function drawn(page) {
  // How many canvases hold something other than one flat colour.
  return page.evaluate(() => [...document.querySelectorAll('canvas')].filter((c) => c.width > 50 && c.height > 50).map((c) => {
    try {
      const g = c.getContext('2d'); if (!g) return { id: c.id, note: 'no 2d context' };
      const d = g.getImageData(0, 0, c.width, c.height).data; const seen = new Set();
      for (let i = 0; i < d.length; i += 4 * 97) { seen.add((d[i] << 16) | (d[i + 1] << 8) | d[i + 2]); if (seen.size > 12) break; }
      return { id: c.id, w: c.width, h: c.height, colours: seen.size };
    } catch (e) { return { id: c.id, note: String(e) }; }
  }));
}

for (const name of wanted) {
  const r = { engine: name, checks: [], errors: [] };
  const ok = (what, pass, detail = '') => { r.checks.push({ what, pass: !!pass, detail }); console.log(`${name}: ${pass ? 'pass' : 'FAIL'}  ${what}${detail ? '  (' + detail + ')' : ''}`); };
  let browser;
  try {
    browser = await engines[name].launch();
    r.version = browser.version();
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    page.on('pageerror', (e) => r.errors.push('pageerror: ' + e.message));
    page.on('console', (m) => { if (m.type() === 'error') r.errors.push('console: ' + m.text().slice(0, 300)); });
    const loaded = () => page.waitForFunction(() => document.querySelector('#status')?.hidden === true, null, { timeout: 60000 });

    // 1. The first link of the README: Relate's own repository.
    await page.goto(BASE + '/explore/?repo=relate', { waitUntil: 'load' });
    await loaded(); await page.waitForTimeout(5000);
    let c = await drawn(page);
    ok('Relate\'s repository: the page loads and its drawing is not blank', c.some((x) => x.colours > 12), JSON.stringify(c));
    const findings = await page.locator('#findings .finding[data-finding]').count();
    ok('findings are listed', findings > 0, findings + ' findings');
    // The page opens its first finding by itself after the opening sweep; pick the second one.
    await page.locator('#findings .finding[data-finding]').nth(1).click();
    await page.waitForTimeout(2500);
    const picked = (await page.locator('#inspector').innerText()).trim();
    const pressed = await page.locator('#findings .finding[data-finding]').nth(1).getAttribute('aria-pressed');
    ok('a finding opens when it is clicked', pressed === 'true' && /^FINDING/i.test(picked), picked.slice(0, 70).replace(/\s+/g, ' '));
    await page.screenshot({ path: `${OUT}/${name}-relate.png` });

    // 2. Cypher in the page on Relate's repository (Relate's WebAssembly build).
    await page.selectOption('#live-examples', 'outside:relate|demo/outside-queries/01-most-rewritten-rules.cypher');
    await page.waitForTimeout(500);
    await page.locator('#live-run').click();
    const t0 = Date.now();
    await page.waitForFunction(() => document.querySelector('#live-out')?.querySelectorAll('table tr').length > 1 || /could not|error|failed/i.test(document.querySelector('#live-time')?.textContent || ''), null, { timeout: 120000 });
    const rows = await page.evaluate(() => Math.max(0, document.querySelectorAll('#live-out table tr').length - 1));
    const printed = (await page.locator('#live-time').innerText()).trim();
    ok('Cypher runs in the page on Relate\'s repository', rows > 0, `${rows} rows in ${Date.now() - t0} ms; page says: ${printed.slice(0, 140)}`);
    await page.locator('#live-out').scrollIntoViewIfNeeded();
    await page.screenshot({ path: `${OUT}/${name}-relate-cypher.png` });

    // 3. The recorded run: replay to the end, then the stale-work query.
    await page.goto(BASE + '/explore/#loop', { waitUntil: 'load' });
    await loaded(); await page.waitForTimeout(3000);
    await page.locator('#rp-end').click(); await page.waitForTimeout(1500);
    c = await drawn(page);
    ok('the recorded run draws', c.some((x) => x.colours > 6), JSON.stringify(c));
    const clock = await page.evaluate(() => { const k = document.querySelector('#rp-clock'); return k.value + ' of ' + k.max; });
    ok('End moves the clock to its last moment', /^(\d+) of \1$/.test(clock), clock);
    await page.screenshot({ path: `${OUT}/${name}-loop.png` });
    await page.selectOption('#live-examples', 'demo/queries/01-stale-work.cypher');
    await page.waitForTimeout(500);
    await page.locator('#live-run').click();
    await page.waitForFunction(() => document.querySelector('#live-out')?.querySelectorAll('table tr').length > 1 || /could not|error|failed/i.test(document.querySelector('#live-time')?.textContent || ''), null, { timeout: 120000 });
    const rows2 = await page.evaluate(() => Math.max(0, document.querySelectorAll('#live-out table tr').length - 1));
    ok('the stale-work query returns its two rows in the page', rows2 === 2, rows2 + ' rows');

    // 4. Another repository, by the chooser.
    await page.goto(BASE + '/explore/?repo=goose', { waitUntil: 'load' });
    await loaded(); await page.waitForTimeout(4000);
    c = await drawn(page);
    ok('block/goose draws', c.some((x) => x.colours > 12), JSON.stringify(c));
    await page.screenshot({ path: `${OUT}/${name}-goose.png` });
    ok('no page error and no console error', r.errors.length === 0, r.errors.slice(0, 3).join(' | '));
  } catch (e) {
    ok('the run finished', false, String(e).slice(0, 400));
  } finally {
    if (browser) await browser.close();
  }
  report.push(r);
}
writeFileSync(`${OUT}/report.json`, JSON.stringify(report, null, 2));
const failed = report.flatMap((r) => r.checks.filter((c) => !c.pass).map((c) => r.engine + ': ' + c.what));
console.log(`\n${report.map((r) => `${r.engine} ${r.version || '?'}: ${r.checks.filter((c) => c.pass).length} of ${r.checks.length} pass`).join('; ')}`);
process.exit(failed.length ? 1 : 0);
