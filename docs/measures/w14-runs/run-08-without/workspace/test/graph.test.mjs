// Run: node --test test/
// Integration tests need: npm install @relate/relate-wasm@1.5.0  (skipped if missing)
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRun } from '../db.js';
import { loadRecipes, listIngredients, recipesYouCanMake } from '../graph.js';

const RECIPES = [
  { name: 'Cheese toast', items: ['bread', 'cheese'] },
  { name: 'Omelette', items: ['eggs', 'salt'] }
];

// Unit: a fake executor records what graph.js sends.
test('loadRecipes sends one row per recipe/ingredient pair', () => {
  const calls = [];
  loadRecipes((q, p) => calls.push(p), RECIPES);
  assert.deepEqual(calls[0].rows, [
    { recipe: 'Cheese toast', ingredient: 'bread' },
    { recipe: 'Cheese toast', ingredient: 'cheese' },
    { recipe: 'Omelette', ingredient: 'eggs' },
    { recipe: 'Omelette', ingredient: 'salt' }
  ]);
});

test('listIngredients returns plain names', () => {
  assert.deepEqual(listIngredients(() => [{ name: 'a' }, { name: 'b' }]), ['a', 'b']);
});

test('recipesYouCanMake passes the ticked ingredients as a parameter', () => {
  let params;
  recipesYouCanMake((q, p) => { params = p; return []; }, ['bread']);
  assert.deepEqual(params, { have: ['bread'] });
});

// Integration: real Relate engine in Node.
let run;
try {
  const { readFile } = await import('node:fs/promises');
  const dir = new URL('../node_modules/@relate/relate-wasm/', import.meta.url);
  const mod = await import(new URL('relate.js', dir));
  await mod.default({ module_or_path: await readFile(new URL('relate_bg.wasm', dir)) });
  run = createRun(mod);
} catch { /* package not installed */ }

test('integration: only fully covered recipes are returned', { skip: !run }, () => {
  loadRecipes(run, RECIPES);
  assert.deepEqual(listIngredients(run), ['bread', 'cheese', 'eggs', 'salt']);
  assert.deepEqual(recipesYouCanMake(run, ['bread', 'cheese']).map(r => r.name), ['Cheese toast']);
  assert.deepEqual(recipesYouCanMake(run, ['bread']), []);
  assert.deepEqual(recipesYouCanMake(run, ['bread', 'cheese', 'eggs', 'salt']).length, 2);
});
