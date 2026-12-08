import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtemp, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { makeRunner } from '../graph.js';
import { start } from '../app.js';
import { installFakeDom } from './fake-dom.js';

const BASE = 'https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/';

// Node cannot import https URLs, so fetch the same files and load them locally.
async function realRunner() {
  const dir = await mkdtemp(join(tmpdir(), 'relate-'));
  const js = join(dir, 'relate.js');
  await writeFile(js, await (await fetch(BASE + 'relate.js')).text());
  const bytes = new Uint8Array(await (await fetch(BASE + 'relate_bg.wasm')).arrayBuffer());
  const mod = await import(pathToFileURL(js).href);
  await mod.default({ module_or_path: bytes });
  return makeRunner(new mod.RelateDb());
}

test('page flow: tick ingredients, see cookable recipes', async (t) => {
  let run;
  try { run = await realRunner(); } catch (e) { return t.skip(`Relate wasm unavailable: ${e.message}`); }
  const make = installFakeDom();
  const ingredients = make();
  const results = make();
  await start(ingredients, results, run);

  const box = (name) => ingredients.querySelectorAll('input').find((i) => i.value === name);
  assert.match(results.textContent, /Nothing yet/);

  for (const n of ['bread', 'cheese']) box(n).click();
  assert.match(results.textContent, /Cheese Toast/);
  assert.doesNotMatch(results.textContent, /Omelette/);

  for (const n of ['eggs', 'butter', 'salt']) box(n).click();
  assert.match(results.textContent, /Omelette/);
});
