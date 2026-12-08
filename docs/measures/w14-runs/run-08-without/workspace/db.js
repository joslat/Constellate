// Turns an initialised Relate module into run(query, params) -> rows.
export function createRun(mod) {
  const db = new mod.RelateDb();
  return function run(query, params) {
    const env = JSON.parse(db.execute(query, params == null ? null : JSON.stringify(params)));
    if (env.error) throw new Error(JSON.stringify(env.error));
    return env.rows;
  };
}

// Browser: load Relate from a base URL and open an in-memory database.
export async function openDb(base) {
  const mod = await import(base + 'relate.js');
  await mod.default({ module_or_path: base + 'relate_bg.wasm' });
  return createRun(mod);
}
