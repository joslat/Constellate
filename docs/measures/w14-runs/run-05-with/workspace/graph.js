const BASE = 'https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/';

// Wraps a RelateDb into run(query, params) -> rows.
export function makeRunner(db) {
  return (query, params) => {
    const envelope = JSON.parse(db.execute(query, params == null ? null : JSON.stringify(params)));
    if (envelope.error) throw new Error(JSON.stringify(envelope.error));
    return envelope.rows;
  };
}

// Loads the wasm build and returns a runner over an empty in-memory graph.
export async function openGraph() {
  const mod = await import(BASE + 'relate.js');
  await mod.default({ module_or_path: BASE + 'relate_bg.wasm' });
  return makeRunner(new mod.RelateDb());
}

// Stores recipes as (:Recipe)-[:USES]->(:Ingredient).
export function loadRecipes(run, recipes) {
  const rows = recipes.flatMap((r) => r.ingredients.map((ingredient) => ({ recipe: r.name, ingredient })));
  run(
    `UNWIND $rows AS r
     MERGE (rc:Recipe {name: r.recipe})
     MERGE (i:Ingredient {name: r.ingredient})
     MERGE (rc)-[:USES]->(i)`,
    { rows },
  );
}
