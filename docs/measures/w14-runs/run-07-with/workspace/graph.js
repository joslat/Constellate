// All Cypher lives here. `run(query, params)` returns an array of row objects.

export function loadRecipes(run, recipes) {
  run(
    `UNWIND $rows AS r
     MERGE (rec:Recipe {name: r.name})
     WITH rec, r
     UNWIND r.ingredients AS n
     MERGE (i:Ingredient {name: n})
     MERGE (rec)-[:USES]->(i)`,
    { rows: recipes },
  );
}

export function ingredientNames(run) {
  return run('MATCH (i:Ingredient) RETURN i.name AS name ORDER BY name').map((r) => r.name);
}

export function makeableRecipes(run, have) {
  if (have.length === 0) return [];
  return run(
    `MATCH (r:Recipe)-[:USES]->(i:Ingredient)
     WITH r, collect(i.name) AS needed
     WHERE ALL(n IN needed WHERE n IN $have)
     RETURN r.name AS name, needed AS ingredients
     ORDER BY name`,
    { have },
  );
}
