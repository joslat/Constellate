import { createApp } from './app.js';
import { recipes } from './data.js';
import { makeRun } from './run.js';

const BASE = 'https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/';
const mod = await import(BASE + 'relate.js');
await mod.default({ module_or_path: BASE + 'relate_bg.wasm' });
const db = new mod.RelateDb();

createApp(makeRun(db), recipes, {
  ingredients: document.getElementById('ingredients'),
  results: document.getElementById('results'),
});
