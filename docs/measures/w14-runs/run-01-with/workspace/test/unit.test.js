import test from 'node:test';
import assert from 'node:assert/strict';
import { makeRun } from '../db.js';
import { loadRecipes, allIngredients, makeableRecipes } from '../graph.js';
import { renderIngredients, checkedValues, renderRecipes } from '../view.js';
import { RECIPES } from '../recipes.js';
import { makeDoc, boxFor } from './fakedom.js';

test('recipes: every recipe has a name and ingredients', () => {
  for (const r of RECIPES) {
    assert.ok(r.name);
    assert.ok(r.ingredients.length > 0);
  }
});

test('db.makeRun: passes params as JSON and returns rows', () => {
  const calls = [];
  const run = makeRun({ execute: (q, p) => (calls.push([q, p]), '{"rows":[{"a":1}],"error":null}') });
  assert.deepEqual(run('Q', { x: 1 }), [{ a: 1 }]);
  run('Q');
  assert.deepEqual(calls, [['Q', '{"x":1}'], ['Q', null]]);
});

test('db.makeRun: throws on error envelope', () => {
  const run = makeRun({ execute: () => '{"rows":null,"error":"boom"}' });
  assert.throws(() => run('Q'), /boom/);
});

test('graph: loadRecipes sends one row per recipe/ingredient pair', () => {
  let sent;
  loadRecipes((q, p) => (sent = p), [{ name: 'A', ingredients: ['x', 'y'] }]);
  assert.deepEqual(sent.rows, [{ recipe: 'A', ingredient: 'x' }, { recipe: 'A', ingredient: 'y' }]);
});

test('graph: allIngredients and makeableRecipes map rows and pass have', () => {
  assert.deepEqual(allIngredients(() => [{ name: 'a' }, { name: 'b' }]), ['a', 'b']);
  let params;
  const out = makeableRecipes((q, p) => ((params = p), [{ name: 'R', needs: ['a'] }]), ['a']);
  assert.deepEqual(params, { have: ['a'] });
  assert.deepEqual(out, [{ name: 'R', needs: ['a'] }]);
});

test('view: ingredients render as checkboxes and report checked ones', () => {
  const doc = makeDoc();
  const el = doc.getElementById('ingredients');
  let changes = 0;
  renderIngredients(doc, el, ['a', 'b'], () => changes++);
  boxFor(el, 'b').click();
  assert.equal(changes, 1);
  assert.deepEqual(checkedValues(el), ['b']);
});

test('view: renderRecipes lists recipes or an empty message', () => {
  const doc = makeDoc();
  const list = doc.getElementById('recipes');
  renderRecipes(doc, list, [{ name: 'R', needs: ['a', 'b'] }]);
  assert.equal(list.children[0].textContent, 'R (a, b)');
  renderRecipes(doc, list, []);
  assert.match(list.children[0].textContent, /Nothing yet/);
});
