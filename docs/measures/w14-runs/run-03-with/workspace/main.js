import { RECIPES } from './recipes.js';
import { createGraph } from './graph.js';
import { bind } from './view.js';

const BASE = 'https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/';
const mod = await import(BASE + 'relate.js');
await mod.default({ module_or_path: BASE + 'relate_bg.wasm' });

const graph = createGraph(new mod.RelateDb());
graph.load(RECIPES);
bind(graph, {
  ingredients: document.getElementById('ingredients'),
  recipes: document.getElementById('recipes'),
});
