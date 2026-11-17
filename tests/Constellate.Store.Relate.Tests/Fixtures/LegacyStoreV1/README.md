# Fixed first-party schema-v1 writer fixture

These seven C# files, schema and pinned-release resource are unchanged Git blobs from Constellate
commit `5f71a04ea415439351cad322caf0199ceabd524e`. `provenance.json` lists every original path, Git
blob ID, SHA-256, byte length and embedded resource name. They inherit this repository's Apache-2.0
licence (`LICENSE` at that commit; licence blob is recorded in the manifest). No external reference
project is used. Source is copied byte-for-byte; namespaces, guard and implementation are not edited.
The exact asset paths are marked `-text` locally so Git never changes their original line-ending
bytes across Windows/macOS/Linux checkouts; the provenance manifest is pinned the same way.

The test-only project uses an exact compile/resource whitelist and unique assembly name. Store
tests reference it through `extern alias LegacyV1`; the outer compile excludes this subtree. The
fixture embeds its exact inputs for provenance verification. It needs no Git history/fetch, runtime
archive extraction, dynamic compiler or custom load context, so a shallow checkout has the inputs.
It reuses current compatible Contracts/Mind and the already-used Neo4j.Driver6.3.0 dependency.
Normal offline build still requires the same SDK/dependency cache as the rest of the repository.

The actual historical OpenAsync/InitializeAsync checks version!=1 before schema writes, bootstrap
or export recovery. The acceptance test must prove a real v1 positive write, current trusted
migration to2 and this same legacy writer's actual refusal with unchanged stored facts/receipts.
This is historical writer source built on today's dependencies, not a historical release binary
or dependency time capsule. Compatibility and runtime acceptance are unverified until recorded
in the Store component evidence. Do not replace this implementation with a version-check proxy.
