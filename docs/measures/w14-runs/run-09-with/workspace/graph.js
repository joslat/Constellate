// Wraps a Relate database. All values go in as parameters.
export function createRunner(db) {
  return function run(query, params) {
    const envelope = JSON.parse(db.execute(query, params == null ? null : JSON.stringify(params)));
    if (envelope.error) throw new Error(JSON.stringify(envelope.error));
    return envelope.rows;
  };
}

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

export function listIngredients(run) {
  return run('MATCH (i:Ingredient) RETURN i.name AS name ORDER BY name').map((r) => r.name);
}

export function cookable(run, have) {
  if (have.length === 0) return [];
  return run(
    `MATCH (r:Recipe)-[:USES]->(i:Ingredient)
     WITH r, collect(i.name) AS needed
     WHERE ALL(n IN needed WHERE n IN $have)
     RETURN r.name AS name, needed
     ORDER BY name`,
    { have },
  );
}
