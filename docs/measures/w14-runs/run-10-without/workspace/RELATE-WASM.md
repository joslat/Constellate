# Relate in a web page: how to load it and run Cypher

Relate by Neo4j has a WebAssembly build. A page loads it from the jsDelivr CDN and keeps a graph in memory.

```html
<script type="module">
  const BASE = 'https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/';
  const mod = await import(BASE + 'relate.js');
  await mod.default({ module_or_path: BASE + 'relate_bg.wasm' });
  const db = new mod.RelateDb();            // an empty in-memory store

  // Run one statement. Values go in as parameters, never pasted into the text.
  function run(query, params) {
    const envelope = JSON.parse(db.execute(query, params == null ? null : JSON.stringify(params)));
    if (envelope.error) throw new Error(JSON.stringify(envelope.error));
    return envelope.rows;                    // an array of objects, one per row, keyed by the RETURN names
  }

  run('CREATE (:Ingredient {name: $name})', { name: 'eggs' });
  const rows = run('MATCH (i:Ingredient) RETURN i.name AS name');
</script>
```

- `db.execute(query, paramsJson)` returns a JSON string: `{ "rows": [...], "error": ... }`.
- Cypher as in Neo4j: `CREATE`, `MERGE`, `MATCH`, `WHERE`, `UNWIND $list AS x`, `collect()`, `count()`, `ALL(...)`,
  variable-length paths `-[:USES*1..3]->`.
- Load many rows at once with `UNWIND $rows AS r CREATE (...)` and one parameter `rows`.
- The page must be served over http (for example `python -m http.server`), not opened as a file.
