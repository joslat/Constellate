import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { openDb } from '../db.js';
import { start } from '../app.js';
import { makeDoc, boxFor, recipeNames } from './fakedom.js';

// Whole page: real Relate wasm (needs network for the CDN) + app wiring + view.
test('page: ticking ingredients lists the recipes that can be made', async () => {
  const doc = makeDoc();
  start(await openDb(), doc);
  const ing = doc.getElementById('ingredients');
  const list = doc.getElementById('recipes');

  assert.match(list.children[0].textContent, /Nothing yet/);

  for (const n of ['eggs', 'butter', 'salt']) boxFor(ing, n).click();
  assert.deepEqual(recipeNames(list), ['Omelette']);

  for (const n of ['flour', 'milk']) boxFor(ing, n).click();
  assert.deepEqual(recipeNames(list), ['Omelette', 'Pancakes']);

  boxFor(ing, 'eggs').click(); // untick
  assert.match(list.children[0].textContent, /Nothing yet/);
});

test('page: index.html has the elements and module entry the app needs', () => {
  const html = readFileSync(new URL('../index.html', import.meta.url), 'utf8');
  assert.match(html, /id="ingredients"/);
  assert.match(html, /id="recipes"/);
  assert.match(html, /from '\.\/app\.js'/);
});
