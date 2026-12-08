export function loadRecipes(run, recipes) {
  const rows = recipes.flatMap((r) => r.ingredients.map((i) => ({ recipe: r.name, ingredient: i })));
  run(
    `UNWIND $rows AS r
     MERGE (rec:Recipe {name: r.recipe})
     MERGE (ing:Ingredient {name: r.ingredient})
     MERGE (rec)-[:USES]->(ing)`,
    { rows },
  );
}

export function allIngredients(run) {
  return run('MATCH (i:Ingredient) RETURN i.name AS name ORDER BY name').map((r) => r.name);
}

export function makeableRecipes(run, have) {
  return run(
    `MATCH (r:Recipe)-[:USES]->(i:Ingredient)
     WITH r, collect(i.name) AS needs
     WHERE ALL(n IN needs WHERE n IN $have)
     RETURN r.name AS name, needs
     ORDER BY name`,
    { have },
  );
}
