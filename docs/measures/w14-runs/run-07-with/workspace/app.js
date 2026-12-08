import { ingredientNames, loadRecipes, makeableRecipes } from './graph.js';
import { renderIngredients, renderRecipes } from './ui.js';

// Wires the graph to two elements. `els` = { ingredients, results }; each needs innerHTML and addEventListener.
export function createApp(run, recipes, els) {
  const have = new Set();
  loadRecipes(run, recipes);
  els.ingredients.innerHTML = renderIngredients(ingredientNames(run));
  const refresh = () => {
    els.results.innerHTML = renderRecipes(makeableRecipes(run, [...have]), have.size > 0);
  };
  els.ingredients.addEventListener('change', (event) => {
    const { value, checked } = event.target;
    if (checked) have.add(value);
    else have.delete(value);
    refresh();
  });
  refresh();
  return { have };
}
