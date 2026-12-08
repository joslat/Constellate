// Whole-page flow with the real Relate WASM build (needs network access to jsDelivr).
import test from 'node:test';
import assert from 'node:assert/strict';
import { startApp } from '../app.js';
import { createDoc } from './fakedom.js';

const BASE = 'https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/';

test('page: ticking ingredients lists the recipes you can make', async () => {
  const mod = await import(BASE + 'relate.js');
  await mod.default({ module_or_path: BASE + 'relate_bg.wasm' });
  const doc = createDoc();
  startApp(doc, new mod.RelateDb());

  const ingredients = doc.getElementById('ingredients');
  const recipesEl = doc.getElementById('recipes');
  assert.match(recipesEl.text, /Tick the ingredients/);

  const tick = (name) => ingredients.querySelectorAll('input').find((b) => b.value === name).click();
  tick('bread');
  tick('butter');
  assert.match(recipesEl.text, /Buttered Toast/);
  assert.doesNotMatch(recipesEl.text, /French Toast/);
  tick('eggs');
  tick('milk');
  assert.match(recipesEl.text, /French Toast/);
  assert.match(recipesEl.text, /Omelette|Pancakes|Buttered Toast/);
});
