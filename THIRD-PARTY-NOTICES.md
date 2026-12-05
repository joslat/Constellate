# Third-party notices

Constellate's own code and text are under the Apache License 2.0 in `LICENSE`. This file lists third-party
material that the repository redistributes, the licence of each, and the attribution that licence asks for.

## Agent-instruction files of outside repositories (data)

The outside stores in `demo/outside/*.rl` and the explorer's data files `docs/explore/data/outside-*.json` hold
the text of agent-instruction files (`AGENTS.md`, `CLAUDE.md`, `.cursorrules`, `.github/copilot-instructions.md`)
of public repositories, read from their Git history by `tools/buildgraph/Build-OutsideGraph.ps1`. The stores
also hold commit hashes, commit dates, file paths and a reduced form of each commit subject from the same
history.

What Constellate changed: each version of each instruction file is split at its headings into rules, and each
rule's text is stored verbatim as the `text` of a `Revision` node; the explorer's data files carry the same text.
Nothing in the text is rewritten. Commit subjects are cut to their conventional-commit prefix and pull-request
number, and a file in a folder named `authors` has its name replaced by a hash (see `demo/outside/README.md`).

| Store | Repository | Commit read | Licence | Copyright notice in the repository's `LICENSE` |
| --- | --- | --- | --- | --- |
| `demo/outside/relate.rl`, `docs/explore/data/outside-relate.json` | [relatedb/relate](https://github.com/relatedb/relate) | `bd56080d070f730d76c90dc3d85ba3daef1478b1` | Apache License 2.0 | Copyright 2026 Neo4j, Inc. |
| `demo/outside/goose.rl`, `docs/explore/data/outside-goose.json` | [block/goose](https://github.com/block/goose) | `fa09753f35bfbfc42686c79b2f7e59268ceb9e56` | Apache License 2.0 | Copyright 2024 Block, Inc. |
| `demo/outside/browser-use.rl`, `docs/explore/data/outside-browser-use.json` | [browser-use/browser-use](https://github.com/browser-use/browser-use) | `f109c3840bbbc707277928d5ffc0b3d3626f261b` | MIT License | Not reproduced here: see below |

**Apache License 2.0.** relatedb/relate and block/goose are licensed under the Apache License, Version 2.0. A copy
of that licence is in this repository's `LICENSE` (the same text). Neither repository had a `NOTICE` file at the
commit read.

**browser-use: open, for the owner to decide before the repository is made public.** browser-use/browser-use is
under the MIT License, which asks that its copyright notice and permission notice be included in all copies or
substantial portions. Its copyright line names a person, and the rule for these stores is that no person is
stored or written anywhere. Before the repository is made public, the owner chooses one of two things: reproduce
the MIT notice of browser-use here, or remove `demo/outside/browser-use.rl`, `demo/outside/browser-use.cards.json`,
`docs/explore/data/outside-browser-use.json` and its entry in `docs/explore/data/datasets.json`.
