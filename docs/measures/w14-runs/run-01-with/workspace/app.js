import { RECIPES } from './recipes.js';
import { openDb } from './db.js';
import { loadRecipes, allIngredients, makeableRecipes } from './graph.js';
import { renderIngredients, checkedValues, renderRecipes } from './view.js';

// Wires a run function to the page elements.
export function start(run, doc) {
  const ingredientsEl = doc.getElementById('ingredients');
  const recipesEl = doc.getElementById('recipes');
  loadRecipes(run, RECIPES);
  const refresh = () => renderRecipes(doc, recipesEl, makeableRecipes(run, checkedValues(ingredientsEl)));
  renderIngredients(doc, ingredientsEl, allIngredients(run), refresh);
  refresh();
}

export async function main() {
  start(await openDb(), document);
}
