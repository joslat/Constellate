// Cypher queries only. `run(query, params)` is injected, so this works with any executor.

export function loadRecipes(run, recipes) {
  const rows = recipes.flatMap(r => r.items.map(i => ({ recipe: r.name, ingredient: i })));
  run(`UNWIND $rows AS r
       MERGE (rec:Recipe {name: r.recipe})
       MERGE (ing:Ingredient {name: r.ingredient})
       MERGE (rec)-[:USES]->(ing)`, { rows });
}

export function listIngredients(run) {
  return run('MATCH (i:Ingredient) RETURN i.name AS name ORDER BY name').map(r => r.name);
}

export function recipesYouCanMake(run, have) {
  return run(`MATCH (r:Recipe)-[:USES]->(i:Ingredient)
              WITH r, collect(i.name) AS needed
              WHERE ALL(n IN needed WHERE n IN $have)
              RETURN r.name AS name, needed ORDER BY name`, { have });
}
