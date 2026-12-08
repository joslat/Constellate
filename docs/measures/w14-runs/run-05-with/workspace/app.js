import { recipes } from './recipes.js';
import { openGraph, loadRecipes } from './graph.js';
import { listIngredients, findCookable } from './queries.js';
import { renderIngredients, checkedValues, renderRecipes } from './view.js';

export async function start(ingredientsEl, resultsEl, run) {
  run ??= await openGraph();
  loadRecipes(run, recipes);
  const update = () => renderRecipes(resultsEl, findCookable(run, checkedValues(ingredientsEl)));
  renderIngredients(ingredientsEl, listIngredients(run), update);
  update();
}
