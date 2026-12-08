import test from 'node:test';
import assert from 'node:assert/strict';
import { recipes } from '../data.js';
import { createRunner, loadRecipes, listIngredients, cookable } from '../graph.js';
import { renderIngredients, selectedIngredients, renderRecipes } from '../ui.js';
import { createDoc } from './fakedom.js';

test('data: every recipe has a name and ingredients', () => {
  assert.ok(recipes.length > 0);
  for (const r of recipes) {
    assert.ok(r.name);
    assert.ok(r.ingredients.length > 0);
  }
});

test('graph: runner passes params as JSON and returns rows', () => {
  const calls = [];
  const db = { execute: (q, p) => (calls.push([q, p]), JSON.stringify({ rows: [{ a: 1 }], error: null })) };
  const run = createRunner(db);
  assert.deepEqual(run('Q', { x: 1 }), [{ a: 1 }]);
  assert.deepEqual(calls[0], ['Q', '{"x":1}']);
  run('Q');
  assert.equal(calls[1][1], null);
});

test('graph: runner throws on error', () => {
  const run = createRunner({ execute: () => JSON.stringify({ rows: null, error: 'bad' }) });
  assert.throws(() => run('Q'), /bad/);
});

test('graph: loadRecipes sends one rows parameter', () => {
  let sent;
  loadRecipes((q, p) => (sent = p), [{ name: 'A', ingredients: ['x', 'y'] }]);
  assert.deepEqual(sent.rows, [{ recipe: 'A', ingredient: 'x' }, { recipe: 'A', ingredient: 'y' }]);
});

test('graph: listIngredients maps names; cookable skips empty selection', () => {
  assert.deepEqual(listIngredients(() => [{ name: 'a' }, { name: 'b' }]), ['a', 'b']);
  let called = false;
  assert.deepEqual(cookable(() => (called = true), []), []);
  assert.equal(called, false);
});

test('ui: ingredients render, selection is read, change fires', () => {
  const doc = createDoc();
  const box = doc.getElementById('ingredients');
  let changes = 0;
  renderIngredients(doc, box, ['eggs', 'milk'], () => changes++);
  const inputs = box.querySelectorAll('input');
  assert.equal(inputs.length, 2);
  inputs[1].click();
  assert.equal(changes, 1);
  assert.deepEqual(selectedIngredients(box), ['milk']);
});

test('ui: recipes render list and both empty messages', () => {
  const doc = createDoc();
  const el = doc.getElementById('recipes');
  renderRecipes(doc, el, [{ name: 'Toast', needed: ['bread'] }], true);
  assert.match(el.text, /Toast \(bread\)/);
  renderRecipes(doc, el, [], false);
  assert.match(el.text, /Tick the ingredients/);
  renderRecipes(doc, el, [], true);
  assert.match(el.text, /No recipe matches/);
});
