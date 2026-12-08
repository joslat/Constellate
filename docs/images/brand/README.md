# Constellate brand package

Assembled on 5 December 2026. One place for the logos and marks in use, the app's top bar for reference, the style of
the logo, the prompts, and the opening animation. Open [gallery.html](gallery.html) from a checkout to see everything.

## What is here

| Path | What |
|---|---|
| [`current/`](current/) | Copies of the logos and marks in use today, byte for byte |
| [`top-bar/`](top-bar/) | The app's top bar, cut from the real captures of 5 December, for reference |
| [`logo/`](logo/) | The logo as vector files: the full mark, a medium mark that keeps all five marks, a small mark, a one-colour mark and the name with the mark |
| [`intro/`](intro/) | The source of the seven-second opening, and a sheet of its frames |
| [`logo-style.md`](logo-style.md) | The style of the logo in detail, and where Relate's mark goes and does not go |
| [`prompts.md`](prompts.md) | Where the current logo came from, and prompts for each version |
| [`intro-animation.md`](intro-animation.md) | The opening: storyboard, what was built, prompts |
| [`inventory.md`](inventory.md) | Every image in the docs with its size and where it is used |
| [`gallery.html`](gallery.html) | The proposals at every size, and every image in the docs on one page |

## In use today (`current/`)

| File | Copied from | Used |
|---|---|---|
| `constellate-logo.svg`, `constellate-logo.png` | `docs/images/logo.svg`, `logo.png` | Top of the repository README |
| `app-icon.png`, `app-icon.ico` | `src/Constellate.App/Assets/Constellate.png`, `.ico` | The app's top-left corner, title bar and taskbar |
| `app-title-band.png` | `src/Constellate.App/Assets/TitleBand.png` | The faint network behind the app's header |
| `relate-mark.png` | `src/Constellate.App/Assets/RelateMark.png` | The store's identifier in the app's header. Neo4j's official Relate mark, unmodified (see `docs/reuse.md`) |
| `marks.png` | `docs/images/marks.png` | The sheet of the product's marks, from the design |

## The top bar (`top-bar/`)

| File | Shows |
|---|---|
| `top-bar-full.png` | The whole bar at its real size |
| `top-left-corner-3x.png` | The icon, "Constellate" and the breadcrumb, three times larger |
| `shared-memory-and-harness-3x.png` | Harness monograms, the mind host, the Relate mark with "Shared memory", three times larger |
| `left-rail-2x.png` | The navigation rail under the corner |
| `top-bar-before-3-december.png` | The earlier bar, from the walkthrough capture |

## Only the logos are copied

The docs hold 98 images, about 21 MB. Copying them all here would put a second 21 MB into the repository and leave two
copies to keep in step. So this package copies the logos and marks, and lists everything else in
[inventory.md](inventory.md) with a link to the one file; [gallery.html](gallery.html) shows them all. Eight images are
used by no page; the inventory marks them.

## What changed in the product, and what waits for a decision

- **Done, with the owner's yes on 5 December:** the repository README shows the new full mark, and Neo4j's Relate
  mark beside the words "Built on Relate by Neo4j". The opening animation is built and rendered.
- **Not changed:** the app's icon. The owner likes the current one.
- **Waits for the owner:** whether the app keeps its icon or takes the medium mark.

## Relate's marks

The Relate name, logo and mascot belong to Neo4j. The contest rules allow them only to identify the product, and say
they may not be modified; the Neo4j brand guidelines ask for clear space and the approved artwork. The file here is the
official mark as published, and it is used whole. Do not redraw it, recolour it, crop it or generate a version of it.

Since 8 December, at the owner's request, the site also shows Relate's smiling mark, the coloured arch with eyes and a
smile, as relatedb.ai draws it: [`relate/relate-face.svg`](relate/relate-face.svg), with its source in
[`relate/SOURCE.md`](relate/SOURCE.md). It goes only on the parts Relate powers (the workspace ledger, your personal
store, `.mind/`, the `.rl` stores, Relate's MCP server, its WebAssembly build and its command line), whole and
unmodified; the architecture pictures for the film and the site (`../architecture/architecture-constellate*.svg`) carry it the
same way.
