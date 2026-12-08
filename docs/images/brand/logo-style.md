# The Constellate logo: style

Written on 5 December 2026. The proposals are in [logo/](logo/); open [gallery.html](gallery.html) to see them
at every size. Nothing in the app or the README has been replaced yet, except where [README.md](README.md) says so.

## The idea

The logo is the product's own path, drawn once: **a check, a file, a session, a rule, your words**, joined by one white
line. Set on an arc, the five marks read as the letter **C**. It is the same path the app lights when you select a
passing check, so the logo is a picture of what the product does, not a decoration.

Every shape in it is a shape the product already uses for that thing. Nothing is invented for the logo.

| Mark | Shape | Colour | Where it sits |
|---|---|---|---|
| Check | Rounded square with a tick | Green `#0CA30C` | Lower right: where the path starts |
| File | Plain ring | Warm grey `#C3C2B7` | Lower left |
| Session | Hexagon, filled | Blue `#3987E5`, fill `#14284A` | Far left: the widest point of the C |
| Rule | Diamond with a centre dot | Off-white `#F0EFEC` | Upper left |
| Your words | Ring with a centre dot | Pure white `#FFFFFF` | Upper right: where the path ends |

## Geometry

The full mark is drawn on a 512 grid.

- **Tile.** A rounded square inset 8 from the edge, corner radius 112 (22% of the side). Keep that ratio at every size.
- **Path.** One open line through five points: (358, 374) → (196, 388) → (116, 256) → (196, 124) → (358, 138). Round
  caps and round joins. Width 10 on the 512 grid (2% of the side).
- **Opening.** The C opens to the right, and the two ends do not meet. The gap is the point: the path runs *from* a
  result *to* your words; it is not a loop.
- **Marks.** Each mark is drawn over the line with the ground colour inside it, so the line appears to pass behind.
  Outline width 8 to 9. The hexagon is the largest mark (92 across), the check the smallest (46).
- **Clear space.** Leave at least the hexagon's width free on every side of the tile.
- **Sizes.** Full mark: 64 pixels and up. Medium mark: 24 to 48. Small mark: 16 to 20.

## Colour

| Role | Value | Notes |
|---|---|---|
| Ground | `#16233D` at the top to `#0B1322` at the bottom | Flat `#0F1626` where a gradient is not possible |
| Tile edge | `#2A3854` | 4 on the 512 grid |
| Path, rule | `#F0EFEC` | The app's text colour |
| Your words | `#FFFFFF` | The only pure white in the mark |
| Session | `#3987E5` | The app's harness blue |
| Check | `#0CA30C` | Passing green |
| File | `#C3C2B7` | Neutral: a file has no state of its own |

**Amber is never in the logo.** In the product amber means work done under a rule that has since been replaced. A logo
that carried it would say something is stale.

## Light

Two soft lights, and only two: white under **your words** (radius about 15% of the side, peak opacity 0.42) and blue
under the **session** (18%, 0.38). They match the glow the app and the explorer now give those marks. No outer glow on
the tile, no drop shadow, no gloss, no bevel.

Six stars at most, each with a radius of at most 0.6% of the side, at 25% to 50% opacity, never joined by a line. They are
background. A star joined to the path would be a sixth mark, and the product has five.

## The medium mark

For 24 to 48 pixels: the top-left corner of the app, the taskbar, a large tab icon. The owner asked for a small size
that keeps the detail, so this cut keeps **all five marks**.

- The full mark's five points on a 64 grid, with the line at 5% of the side and every outline at about 4%.
- The tick stays in the check, the centre dots stay in the rule and in your words, and the white light stays under
  your words. The stars and the blue light are dropped.
- At 24 pixels the marks begin to touch. Below that use the small mark.

File: [constellate-mark-medium.svg](logo/constellate-mark-medium.svg).

## The small mark

For 16 to 20 pixels: the title bar and a browser tab.

- The same tile and the same C path, with the line at 8% of the side so that it survives at 16 pixels.
- Three marks, all solid: the green check as a square, the blue session as a hexagon, your words as a white dot. The
  file and the rule are dropped; at this size they become noise.
- No stars, no light, no tick.

A one-colour version with no tile ([constellate-mark-mono.svg](logo/constellate-mark-mono.svg)) is for places
where colour is not available. It uses `currentColor`.

## The name

- **Typeface.** Inter, the app's typeface. Weight 650, tracking −2.4%. Sentence case: "Constellate", never all capitals.
- **With the mark.** The mark sits to the left. The cap height of the name is 34% of the mark's height, and the gap
  between them equals the mark's corner radius.
- **The line.** "Git blame for the instructions you give your coding agents." Inter 400, in `#B5C3D8`, at 32% of the
  name's size, aligned to the name's left edge.

## Motion

When the logo moves, it moves the way the product does: the white line draws from the check to your words with ease in
and ease out, each mark lights as the line reaches it, and the light settles under your words. It never spins, bounces
or morphs. See [intro-animation.md](intro-animation.md).

## Do not

- Close the C into a ring, or mirror it.
- Recolour a mark, swap two marks, or add a sixth.
- Put the mark on a light or a photographic ground without its tile.
- Add amber, a gradient on the line, a glow on the tile, or a shadow.
- Put another company's logo inside the tile or touching it. That includes Relate's; see below.
- Stretch, rotate or outline the name.

## Relate and the Constellate logo

**The Relate logo does not go inside the Constellate logo.** Three reasons:

1. The contest rules (section 8) allow the Relate name, logo and mascot "only to identify the Product", and say "Do not
   modify the Relate logo or mascot" and that an entry "may not suggest that Neo4j endorses" it. A combined mark is a
   modified logo and reads as an endorsement.
2. The Neo4j brand guidelines ask for clear space around the logo with no other design element in it, for the approved
   artwork only, and for the name next to the monogram.
3. Constellate has to be recognisable alone, at 16 pixels, in a taskbar.

**What to do instead: a separate line.** "Built with Relate by Neo4j", with the official Relate mark as its own file
beside it, unmodified, with clear space, on the dark ground it was made for. "Built with" is the rules' own phrase for
what an entry does with the product. It sits under the Constellate lockup, smaller, never beside it at equal weight.

| Place | Constellate | Relate |
|---|---|---|
| App, top-left corner | Medium mark at 24 pixels, then "Constellate" and the breadcrumb | None there |
| App, header | None | The official mark with "Relate" and "Shared memory" beside it, as it is today: it names the store |
| Title bar, taskbar, `.ico` | Small mark at 16 and 20, medium at 24, 32 and 48, full at 256 | None |
| README, top | The lockup, centred | One line under it: the official mark at about 20 pixels, then "Built with Relate by Neo4j" |
| Video, opening | The mark draws itself, then the name | "Built with" slides in, then the official logo fades in, unmodified and still |
| Explorer page | Small mark beside the page title | Plain words: "runs Cypher on Relate's WebAssembly build" |
| getconstellate.dev, inner pages | Medium mark in the header and the footer | Relate's smiling mark (`relate/relate-face.svg`, 8 December) on each part Relate powers in the Architecture page's picture, and beside each way it is used on the Built on Relate page; never in the header beside the Constellate mark |
| Architecture pictures for the film and the site (`architecture/architecture-constellate*.svg`, 8 December) | None | Relate's smiling mark on each of the seven parts Relate powers (the workspace ledger, your personal store, `.mind/`, the `.rl` stores, its WebAssembly build, its MCP server, its command line) and once in the key; the shared-memory band and the strip of Relate's own doors in Relate's colours; never on the mind host, a harness, the Overseer or the app |

One open choice: the app's icon today (`current/app-icon.png`, a hexagon with three satellites) is a different symbol
from the README logo, and the owner likes it. Keeping it means two symbols for one product; using the medium mark
means one. [gallery.html](gallery.html) shows both at the same sizes.
