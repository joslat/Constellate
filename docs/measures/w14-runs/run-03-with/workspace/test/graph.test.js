import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createGraph } from '../graph.js';
import { fakeDb } from './fakes.js';

const recipes = [
  { name: 'B', ingredients: ['x', 'y'] },
  { name: 'A', ingredients: ['x'] },
];

test('ingredients lists each once, sorted', () => {
  const g = createGraph(fakeDb());
  g.load(recipes);
  assert.deepEqual(g.ingredients(), ['x', 'y']);
});

test('makeable returns only fully covered recipes', () => {
  const g = createGraph(fakeDb());
  g.load(recipes);
  assert.deepEqual(g.makeable(['x']).map(r => r.name), ['A']);
  assert.deepEqual(g.makeable(['x', 'y']).map(r => r.name), ['A', 'B']);
});

test('values are passed as parameters, not pasted into the query', () => {
  const db = fakeDb();
  const g = createGraph(db);
  g.load(recipes);
  g.makeable(["x'; DROP"]);
  assert.ok(!db.calls.at(-1).query.includes('DROP'));
});

test('errors from Relate are thrown', () => {
  const g = createGraph({ execute: () => JSON.stringify({ rows: [], error: 'boom' }) });
  assert.throws(() => g.ingredients(), /boom/);
});
