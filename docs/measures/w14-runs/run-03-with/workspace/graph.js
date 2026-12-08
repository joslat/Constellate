// Wraps a Relate database (anything with execute(query, paramsJson) -> JSON string).
export function createGraph(db) {
  function run(query, params) {
    const envelope = JSON.parse(db.execute(query, params == null ? null : JSON.stringify(params)));
    if (envelope.error) throw new Error(JSON.stringify(envelope.error));
    return envelope.rows;
  }

  return {
    load(recipes) {
      const rows = recipes.map(r => ({ name: r.name, ingredients: r.ingredients }));
      run(
        `UNWIND $rows AS r
         CREATE (rec:Recipe {name: r.name})
         WITH rec, r
         UNWIND r.ingredients AS ing
         MERGE (i:Ingredient {name: ing})
         CREATE (rec)-[:USES]->(i)`,
        { rows },
      );
    },

    ingredients() {
      return run('MATCH (i:Ingredient) RETURN i.name AS name ORDER BY name').map(r => r.name);
    },

    // Recipes whose every ingredient is in `have`.
    makeable(have) {
      return run(
        `MATCH (r:Recipe)-[:USES]->(i:Ingredient)
         WITH r, collect(i.name) AS needed
         WHERE ALL(n IN needed WHERE n IN $have)
         RETURN r.name AS name, needed AS ingredients
         ORDER BY name`,
        { have },
      );
    },
  };
}
