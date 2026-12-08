// UI only: renders checkboxes and the recipe list.
import { openDb } from './db.js';
import { RECIPES } from './recipes.js';
import { loadRecipes, listIngredients, recipesYouCanMake } from './graph.js';

const BASE = 'https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/';
const $ = id => document.getElementById(id);

try {
  const run = await openDb(BASE);
  loadRecipes(run, RECIPES);

  const box = $('ingredients');
  box.replaceChildren(...listIngredients(run).map(name => {
    const input = Object.assign(document.createElement('input'), { type: 'checkbox', value: name });
    input.addEventListener('change', update);
    const label = document.createElement('label');
    label.append(input, ' ' + name);
    return label;
  }));

  function update() {
    const have = [...box.querySelectorAll('input:checked')].map(c => c.value);
    const found = recipesYouCanMake(run, have);
    $('recipes').replaceChildren(...found.map(r => {
      const li = document.createElement('li');
      li.textContent = `${r.name} (${r.needed.join(', ')})`;
      return li;
    }));
    $('status').textContent = found.length ? '' : 'Nothing yet. Tick more ingredients.';
  }
  update();
} catch (e) {
  $('status').textContent = 'Error: ' + e.message;
}
