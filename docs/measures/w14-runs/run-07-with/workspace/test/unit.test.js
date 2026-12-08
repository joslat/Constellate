import test from 'node:test';
import assert from 'node:assert/strict';
import { recipes } from '../data.js';
import { loadRecipes, ingredientNames, makeableRecipes } from '../graph.js';
import { renderIngredients, renderRecipes } from '../ui.js';
import { createApp } from '../app.js';
import { makeRun } from '../run.js';

test('run: parses params in and rows out, throws on error', () => {
  const db = {
    execute: (q, p) => JSON.stringify(q === 'bad' ? { error: 'x' } : { rows: [JSON.parse(p)] }),
  };
  const run = makeRun(db);
  assert.deepEqual(run('ok', { a: 1 }), [{ a: 1 }]);
  assert.throws(() => run('bad', { a: 1 }), /x/);
});

test('data: every recipe has a name and ingredients', () => {
  assert.ok(recipes.length > 0);
  for (const r of recipes) {
    assert.ok(r.name);
    assert.ok(r.ingredients.length > 0);
  }
});

test('graph: loadRecipes passes recipes as a parameter', () => {
  const calls = [];
  loadRecipes((q, p) => calls.push([q, p]), recipes);
  assert.deepEqual(calls[0][1], { rows: recipes });
  assert.match(calls[0][0], /UNWIND \$rows/);
});

test('graph: ingredientNames maps rows to names', () => {
  assert.deepEqual(ingredientNames(() => [{ name: 'a' }, { name: 'b' }]), ['a', 'b']);
});

test('graph: makeableRecipes skips the query when nothing is ticked', () => {
  const run = () => assert.fail('should not query');
  assert.deepEqual(makeableRecipes(run, []), []);
});

test('graph: makeableRecipes passes ticked ingredients as a parameter', () => {
  let seen;
  makeableRecipes((q, p) => ((seen = p), []), ['eggs']);
  assert.deepEqual(seen, { have: ['eggs'] });
});

test('ui: renderIngredients escapes and marks checked', () => {
  const html = renderIngredients(['a<b', 'c'], ['c']);
  assert.match(html, /value="a&lt;b"/);
  assert.match(html, /value="c" checked/);
});

test('ui: renderRecipes handles empty states and lists', () => {
  assert.match(renderRecipes([], false), /Tick/);
  assert.match(renderRecipes([], true), /No recipe/);
  assert.match(renderRecipes([{ name: 'X', ingredients: ['y'] }], true), /<strong>X<\/strong>/);
});

test('app: ticking updates results', () => {
  const run = (q, p) => (p && p.have ? [{ name: 'Omelette', ingredients: ['eggs'] }] : []);
  let handler;
  const els = {
    ingredients: { innerHTML: '', addEventListener: (_, h) => (handler = h) },
    results: { innerHTML: '' },
  };
  const app = createApp(run, recipes, els);
  assert.match(els.results.innerHTML, /Tick/);
  handler({ target: { value: 'eggs', checked: true } });
  assert.match(els.results.innerHTML, /Omelette/);
  handler({ target: { value: 'eggs', checked: false } });
  assert.equal(app.have.size, 0);
  assert.match(els.results.innerHTML, /Tick/);
});
