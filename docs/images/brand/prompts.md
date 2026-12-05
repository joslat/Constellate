# Prompts for the Constellate logo

Written on 5 December 2026. The style these prompts describe is in [logo-style.md](logo-style.md).

## Where the current logo came from

**No image-generation prompt exists for the current logo.** It was not generated as a picture. It entered the
repository on 16 November 2026 in commit `f7fff53` as hand-written SVG (`docs/images/logo.svg`, with a PNG export),
built from one sentence of the design. That sentence is the nearest thing to an original prompt, and it is still in
[`docs/design/repository.md`](../../design/repository.md):

> The logo is the product's path in five marks: a check, a file, a session, a rule and your words. Set on an arc, they
> read as a C.

The app's icon (`current/app-icon.png`, a hexagon with three satellites) arrived on 3 December 2026 in commit
`fba62d8`. No prompt or brief for it is recorded in the repository.

## How to use these prompts

An image model is good at mood and bad at exact geometry and at text. So:

1. Use a prompt to explore a look, or to make a large hero picture.
2. Rebuild whatever you keep as vector, on the grid in the style guide. The proposals in [proposals/](proposals/) are
   already vector and need no generation.
3. Never ask a model to draw the Relate logo or mascot, or the word "Constellate". Place the official Relate file and
   real type in an editor afterwards.

## 1. The full mark (512 and up)

```text
App icon, flat vector style, on a rounded-square tile with a deep navy night-sky ground (top #16233D, bottom #0B1322)
and a thin slate edge. One continuous off-white line (#F0EFEC), round caps and joins, traces an open letter C that
opens to the right, as five straight segments through five small marks, like a constellation. From the lower right
end to the upper right end the marks are: a green rounded square with a tick (#0CA30C); a plain warm-grey ring; a
blue hexagon with a dark blue fill (#3987E5), the largest mark, at the far left; an off-white diamond with a centre
dot; a pure white ring with a centre dot. The line passes behind each mark. A soft white glow sits only under the
white ring, and a soft blue glow only under the hexagon. Six tiny faint stars in the background, none touching the
line. Centred, generous margin, crisp geometric shapes, even stroke weight, no text.

Avoid: text, letters, a closed ring, a mirrored C, more than five marks, amber or orange, gradients on the line,
drop shadow, bevel, gloss, 3D, photographic texture, lens flare, other logos.
```

## 2. The small mark (16 to 48 pixels)

```text
Tiny app icon designed to read at 16 pixels, flat vector, on a rounded-square deep navy tile (#0F1626). A thick
off-white line (#F0EFEC), round caps, draws an open letter C that opens to the right. Three solid shapes sit on it and
nothing else: a small solid green rounded square (#0CA30C) at the lower right end, a solid blue hexagon (#3987E5) at
the far left, a solid white dot at the upper right end. Very bold, very simple, high contrast, pixel-crisp edges,
centred with a small margin, no text.

Avoid: text, thin lines, outlines on the shapes, stars, glow, gradients, more than three shapes, a closed ring,
amber or orange, shadow, 3D.
```

## 3. The one-colour mark (title bar, stamps, print)

```text
Single-colour glyph on a transparent ground, flat vector, one weight throughout. A bold open letter C that opens to
the right, drawn as five straight segments with round caps. A hexagon sits on its far left, a small rounded square at
its lower right end, a filled dot at its upper right end. No tile, no background, no shading, no text.

Avoid: more than one colour, gradients, a closed ring, thin lines, text.
```

## 4. The README header and the video's title card (wide, no logos, no words)

Use this only for the *background*. The lockup, the line and the Relate mark are placed on top as real files.

```text
Wide banner background, 3:1, deep navy night sky fading from #16233D at the top to #0B1322 at the bottom. On the right
third, a sparse constellation of thin pale blue lines joining a few small points, very faint, like a star chart seen
through haze. The left two thirds stay empty and dark for a title. One soft horizontal band of light low in the
frame, like a horizon. Calm, precise, no clutter.

Avoid: text, logos, icons, planets, galaxies, nebula clouds, lens flare, bright colours, amber or orange, people.
```

## 5. The app's title band (replaces `current/app-title-band.png` if wanted)

```text
Very wide strip, 6:1, transparent ground. A light network of thin pale blue-grey lines joining small points, denser
at the right and fading to nothing at the left, three of the points with a soft pale glow. Flat, delicate, low
contrast, made to sit behind white text on a dark bar.

Avoid: text, logos, strong colour, thick lines, filled shapes, a visible edge.
```

## 6. The opening animation

Shot-by-shot prompts for a video model are in [intro-animation.md](intro-animation.md), with the reason the logo
frames themselves should be built from the vector files and not generated.
