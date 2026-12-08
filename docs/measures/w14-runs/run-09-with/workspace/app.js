import { recipes } from './data.js';
import { createRunner, loadRecipes, listIngredients, cookable } from './graph.js';
import { renderIngredients, selectedIngredients, renderRecipes } from './ui.js';

// Wires a database to the page elements. Used by main.js and the tests.
export function startApp(doc, db) {
  const run = createRunner(db);
  loadRecipes(run, recipes);
  const ingredientsEl = doc.getElementById('ingredients');
  const recipesEl = doc.getElementById('recipes');
  const update = () => {
    const have = selectedIngredients(ingredientsEl);
    renderRecipes(doc, recipesEl, cookable(run, have), have.length > 0);
  };
  renderIngredients(doc, ingredientsEl, listIngredients(run), update);
  update();
}
