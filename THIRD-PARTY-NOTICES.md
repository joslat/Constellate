# Third-party notices

Constellate's own code and text are under the Apache License 2.0 in `LICENSE`. This file lists third-party
material that the repository redistributes, the licence of each, and the attribution that licence asks for.

## Fonts in the architecture picture and its film

The four SVG files in `docs/images/architecture/` (`architecture.svg` and `architecture-constellate*.svg`) embed, and
`docs/images/brand/intro/arch-v2/assets/fonts/`, `docs/images/brand/intro/arch-v2-short/assets/fonts/` and
`docs/images/brand/intro/arch-v3/assets/fonts/` hold, subsets of two typefaces, made by
`docs/images/architecture/build_architecture.py` with only the characters the pictures and the films' captions use.
The PNG pictures of the architecture and the rendered films are drawn with them.

| Files | Font | Copyright notice | Licence |
| --- | --- | --- | --- |
| `inter-400.woff2`, `inter-600.woff2`; embedded in the architecture SVGs | Inter 4.001, regular and semibold | Copyright 2016 The Inter Project Authors (https://github.com/rsms/inter) | SIL Open Font License, Version 1.1 |
| `jetbrains-mono-400.woff2`; embedded in the architecture SVGs | JetBrains Mono 2.304, regular | Copyright 2020 The JetBrains Mono Project Authors (https://github.com/JetBrains/JetBrainsMono) | SIL Open Font License, Version 1.1 |

The full licence text is beside the font files, in `OFL.txt` in each of the three `assets/fonts/` folders above, and
at https://openfontlicense.org. Each SVG carries a notice comment that names both fonts, their copyright and the licence.
The desktop app's own copy of JetBrains Mono is `src/Constellate.App/Assets/Fonts/JetBrainsMono-Regular.ttf`, with its
licence in `OFL.txt` beside it.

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
| `demo/outside/browser-use.rl`, `docs/explore/data/outside-browser-use.json` | [browser-use/browser-use](https://github.com/browser-use/browser-use) | `f109c3840bbbc707277928d5ffc0b3d3626f261b` | MIT License | Reproduced in full below |

**Apache License 2.0.** relatedb/relate and block/goose are licensed under the Apache License, Version 2.0. A copy
of that licence is in this repository's `LICENSE` (the same text). Neither repository had a `NOTICE` file at the
commit read.

**MIT License (browser-use).** browser-use/browser-use is under the MIT License, which asks that its copyright
notice and permission notice be included in all copies or substantial portions. This is its `LICENSE` file at
the commit read, in full. The stores themselves still hold no person: the name below is the licence's own
public notice, reproduced because the licence requires it (the owner's decision of 5 December 2026).
> MIT License
>
> Copyright (c) 2024 Gregor Zunic
>
> Permission is hereby granted, free of charge, to any person obtaining a copy
> of this software and associated documentation files (the "Software"), to deal
> in the Software without restriction, including without limitation the rights
> to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
> copies of the Software, and to permit persons to whom the Software is
> furnished to do so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all
> copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
> IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
> FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
> AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
> LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
> OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
> SOFTWARE.

