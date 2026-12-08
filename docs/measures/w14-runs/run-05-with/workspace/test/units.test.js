import test from 'node:test';
import assert from 'node:assert/strict';
import { recipes } from '../recipes.js';
import { makeRunner, loadRecipes } from '../graph.js';
import { listIngredients, findCookable } from '../queries.js';
import { renderIngredients, checkedValues, renderRecipes } from '../view.js';
import { installFakeDom } from './fake-dom.js';

test('recipes: each has a name and ingredients', () => {
  for (const r of recipes) {
    assert.ok(r.name);
    assert.ok(r.ingredients.length > 0);
  }
});

test('makeRunner: passes JSON params, returns rows, throws on error', () => {
  const seen = [];
  const db = { execute: (q, p) => { seen.push([q, p]); return JSON.stringify({ rows: [{ a: 1 }] }); } };
  assert.deepEqual(makeRunner(db)('Q', { x: 1 }), [{ a: 1 }]);
  assert.deepEqual(seen[0], ['Q', '{"x":1}']);
  makeRunner(db)('Q');
  assert.equal(seen[1][1], null);
  const bad = { execute: () => JSON.stringify({ error: 'boom' }) };
  assert.throws(() => makeRunner(bad)('Q'), /boom/);
});

test('loadRecipes: sends one row per recipe-ingredient pair', () => {
  let params;
  loadRecipes((_q, p) => { params = p; }, [{ name: 'A', ingredients: ['x', 'y'] }]);
  assert.deepEqual(params.rows, [{ recipe: 'A', ingredient: 'x' }, { recipe: 'A', ingredient: 'y' }]);
});

test('queries: map rows and pass the have list', () => {
  assert.deepEqual(listIngredients(() => [{ name: 'a' }, { name: 'b' }]), ['a', 'b']);
  let params;
  const rows = [{ name: 'R', needed: ['a'] }];
  assert.equal(findCookable((_q, p) => { params = p; return rows; }, ['a']), rows);
  assert.deepEqual(params, { have: ['a'] });
});

test('view: ingredients, checked values, recipes', () => {
  const make = installFakeDom();
  const box = make();
  let changes = 0;
  renderIngredients(box, ['eggs', 'milk'], () => changes++);
  const inputs = box.querySelectorAll('input');
  assert.equal(inputs.length, 2);
  inputs[1].click();
  assert.equal(changes, 1);
  assert.deepEqual(checkedValues(box), ['milk']);

  const list = make();
  renderRecipes(list, []);
  assert.match(list.textContent, /Nothing yet/);
  renderRecipes(list, [{ name: 'Omelette', needed: ['eggs', 'salt'] }]);
  assert.equal(list.textContent, 'Omelette (eggs, salt)');
});
