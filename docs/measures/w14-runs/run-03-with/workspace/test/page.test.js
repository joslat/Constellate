import { test } from 'node:test';
import assert from 'node:assert/strict';
import { RECIPES } from '../recipes.js';
import { createGraph } from '../graph.js';
import { bind } from '../view.js';
import { fakeDb, fakeEls } from './fakes.js';

test('page flow: tick ingredients, see makeable recipes', () => {
  const graph = createGraph(fakeDb());
  graph.load(RECIPES);
  const els = fakeEls();
  bind(graph, els);

  assert.match(els.recipes.innerHTML, /Nothing yet/);
  els.ingredients.tick('eggs');
  assert.doesNotMatch(els.recipes.innerHTML, /Omelette/);
  els.ingredients.tick('butter');
  els.ingredients.tick('salt');
  assert.match(els.recipes.innerHTML, /Omelette/);
  assert.doesNotMatch(els.recipes.innerHTML, /Pancakes/);
});
