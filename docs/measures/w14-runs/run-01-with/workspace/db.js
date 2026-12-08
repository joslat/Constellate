const BASE = 'https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/';

// Turns a RelateDb into a run(query, params) function returning rows.
export function makeRun(db) {
  return function run(query, params) {
    const envelope = JSON.parse(db.execute(query, params == null ? null : JSON.stringify(params)));
    if (envelope.error) throw new Error(JSON.stringify(envelope.error));
    return envelope.rows;
  };
}

// Loads the Relate wasm build and returns a run function over an empty in-memory graph.
export async function openDb() {
  const mod = await import(BASE + 'relate.js');
  await mod.default({ module_or_path: BASE + 'relate_bg.wasm' });
  return makeRun(new mod.RelateDb());
}
