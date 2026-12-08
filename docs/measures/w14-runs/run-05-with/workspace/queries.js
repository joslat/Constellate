export function listIngredients(run) {
  return run('MATCH (i:Ingredient) RETURN i.name AS name ORDER BY name').map((r) => r.name);
}

// Recipes whose every ingredient is in `have`.
export function findCookable(run, have) {
  return run(
    `MATCH (r:Recipe)-[:USES]->(i:Ingredient)
     WITH r, collect(i.name) AS needed
     WHERE ALL(n IN needed WHERE n IN $have)
     RETURN r.name AS name, needed
     ORDER BY name`,
    { have },
  );
}
