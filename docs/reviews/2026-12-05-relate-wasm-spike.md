# Relate in the browser: spike (task X0)

**Answer: yes, with one limit.** A static page can run Cypher on the demo ledger in the visitor's browser with no server. It cannot open `demo/constellate-loop.rl` from fetched bytes. It replays `seed.cypher` into an in-memory store instead.

## Evidence

- Package: `@relate/relate-wasm` 1.5.0 on npm (`npm view`: licence Apache-2.0; published by the neo4j-organization account per `npm search`, 2026-12-01). Source repository: https://github.com/relatedb/relate (Apache-2.0 per its LICENSE). The scope is `@relate`, not `@relatedb`; `@relatedb/relate-wasm` returns 404.
- Size (from `npm pack`, unpacked): `relate_bg.wasm` 7,337,548 bytes; `relate.js` 29,604 bytes; tarball 2,704,549 bytes; the wasm gzips to 2,673,395 bytes (`gzip -c`). Expect about 2.7 MB over the wire with compression, 7.3 MB without.
- API (`relate.d.ts`, README in the package): `new RelateDb(readOnly?, preview?)` is an in-memory store. `execute(query, paramsJson)` returns a JSON envelope string with `columns`, `rows`, `stats`, `error`. `executeScript(script)` runs many statements. `RelateDb.open("opfs://name")` is durable but works only in a dedicated worker. There is no call that takes `.rl` bytes or a URL. I found no import-from-bytes function in the typings.
- No special headers: the page ran from `python -m http.server` (plain static headers, no cross-origin isolation) in a real Chrome. The wasm and JS came from jsDelivr, which answers with `Access-Control-Allow-Origin: *` (`curl -I`).
- Limit stated by the package docs and `docs/design/relate-research.md`: the ontology preview cannot be turned on in WebAssembly builds. The constructor takes a `preview` string, but I did not test it with the ontology feature.

## Steps run

1. `npm pack @relate/relate-wasm`, unpack, read README and typings. Scratch in `.relate/wave-b/x0/` (ignored by Git).
2. Node 22 script: `initSync` with the wasm bytes, `executeScript(demo/seed.cypher)` returned 5 envelopes, no errors, 91 ms. Query 02 returned 1 row (rows 24, `src/ImportBatch.cs`, Implementer, packet `ctx-import-02`, basis `user-stated`, saidBy `you`, the words of revision 2). `count(n)` = 23 nodes, `count(r)` = 32 relationships (46 entries, far below the 20,000 limit).
3. Page `docs/explore/wasm-spike/index.html`, served by `python -m http.server`, opened in Chrome through the browser tool. The page showed "OK: 1 row(s) in 32.2 ms" and the same row as step 2.

## Page design choices

- Library: loaded from a pinned CDN URL (`https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/...`). Reason: the wasm is 7.3 MB and should not enter the public repository. Cost: the page needs the visitor to reach jsDelivr. Alternative: commit the 7.3 MB wasm beside the page.
- Data: Pages serves `/docs` from `main` (`gh api repos/:owner/:repo/pages`: branch main, path `/docs`), so `demo/` is not served and `../../../demo/` cannot be fetched. The page uses copies `seed.cypher` and `02-path-to-your-words.cypher` beside it. They are byte copies of `demo/seed.cypher` and `demo/queries/02-path-to-your-words.cypher` and will drift unless a CI step copies them.
- The replayed store is the seed, not the `.rl` file. They matched on query 02; I did not diff the two stores otherwise.

## Not verified

- Not run on GitHub Pages itself (only localhost). Not run in Firefox or Safari. Not run offline.
- Not tested: the other two queries, `preview=ontology`, OPFS, a store near 20,000 entries (load time of a large seed script is unknown).
- No `.rl` import was found; it may exist in a later version or an undocumented path.

## Recommendation for the explorer

Use live Cypher in the page for the demo-sized ledger: it works, loads in about a second after the download, and shows judges the real query. Ship the Cypher text and a seed script generated from the store, and add a CI step that copies `demo/seed.cypher` and the queries into `docs/explore/`. Keep a fallback: also export the query results as a JSON file so the page still shows the answer if the CDN is unreachable. Choose between the CDN and a committed 7.3 MB wasm; the CDN is the lighter option.
