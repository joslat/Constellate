// Whole-page test: real Relate WASM from the CDN, real data, the same wiring main.js uses.
import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtemp, writeFile, readFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { createApp } from '../app.js';
import { recipes } from '../data.js';
import { makeRun } from '../run.js';

const BASE = 'https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/';

async function loadRelate() {
  const dir = await mkdtemp(join(tmpdir(), 'relate-'));
  const js = await (await fetch(BASE + 'relate.js')).text();
  await writeFile(join(dir, 'relate.js'), js);
  const wasm = Buffer.from(await (await fetch(BASE + 'relate_bg.wasm')).arrayBuffer());
  const mod = await import(pathToFileURL(join(dir, 'relate.js')).href);
  await mod.default({ module_or_path: wasm });
  return new mod.RelateDb();
}

test('page: index.html has the elements and script main.js needs', async () => {
  const html = await readFile(new URL('../index.html', import.meta.url), 'utf8');
  assert.match(html, /id="ingredients"/);
  assert.match(html, /id="results"/);
  assert.match(html, /<script type="module" src="main.js">/);
});

test('page: ticking ingredients lists the recipes you can make', async () => {
  const db = await loadRelate();
  const run = makeRun(db);
  let handler;
  const els = {
    ingredients: { innerHTML: '', addEventListener: (_, h) => (handler = h) },
    results: { innerHTML: '' },
  };
  createApp(run, recipes, els);
  assert.match(els.ingredients.innerHTML, /value="eggs"/);

  for (const v of ['eggs', 'butter', 'salt']) handler({ target: { value: v, checked: true } });
  assert.match(els.results.innerHTML, /Omelette/);
  assert.doesNotMatch(els.results.innerHTML, /Pancakes/);

  for (const v of ['flour', 'milk']) handler({ target: { value: v, checked: true } });
  assert.match(els.results.innerHTML, /Pancakes/);

  handler({ target: { value: 'eggs', checked: false } });
  assert.doesNotMatch(els.results.innerHTML, /Omelette/);
});
