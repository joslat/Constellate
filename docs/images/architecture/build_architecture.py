"""Builds the architecture picture of Constellate and its two film cuts from one hand-placed layout.

    python docs/images/architecture/build_architecture.py [--fonts D:/Constellate/video/fonts] [--chrome <chrome.exe>]

Writes, from the coordinates and words below (nothing is generated from data):

* docs/images/architecture/architecture.svg  1920 by 1080, with subsets of Inter and JetBrains Mono (SIL Open Font
  Licence 1.1) and the Relate mark embedded, so it reads the same in a browser, on GitHub and in a video editor.
* docs/images/brand/intro/arch-v2/            the standalone film (about 33 s, no sound): the whole design dashed and
  dim, then the camera pushes in on each band as what works today lights, then inside the ledger why it is a graph,
  who still holds a replaced rule (the Importer and the Proposer) and the path from a passing check back to your
  sentence, then the strip of ways to read it without the app, and an end card with the titles only, still at the end.
* docs/images/brand/intro/arch-v2-short/      the cut for the main film (about 15 s): the design dim, every band
  lights at once, then the ledger: why it is a graph, who still holds a replaced rule, and the path back to your
  sentence.
* docs/images/architecture/architecture.png  only with --chrome: a headless screenshot of the SVG.

The drawing is in Starchart, a visual notation for coding agents (docs/design/agentic-workspace-visual-language.md and
docs/design/graph-visual-language.md); its key, at the top right, and the labels inside the ledger name every mark the
picture uses. Status, as in docs/architecture.md: "ok" is built and verified (solid, full strength), "built" is built and
not yet run where it matters (dashed, about 80 %, tagged "built, not yet run"), "next" is designed and not built (dashed
and dim, 50 %, tagged "next"). Dim never applies to words: dim text, the harness monograms among it, is drawn in TEXT3
at full opacity. In the film each link lights with the later of the two bands it joins, so nothing solid runs into a
part still drawn as designed; "built" parts stay dashed when their band lights. The script fails when a line of text,
or a caption of the film, does not fit its place, when two lines of text overlap, when a drawn line runs through a word,
when text falls under the 4.5:1 contrast of WCAG AA on its background, or when a dim outline falls under 3:1.
"""
from __future__ import annotations

import argparse
import base64
import html
import io
import json
import math
import os
import re
import shutil
import subprocess
import tempfile
from dataclasses import dataclass

from fontTools import subset
from fontTools.ttLib import TTFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
INTRO = os.path.join(REPO, "docs", "images", "brand", "intro")
MARK = os.path.join(REPO, "src", "Constellate.App", "Assets", "RelateMark.png")
MONO = os.path.join(REPO, "src", "Constellate.App", "Assets", "Fonts", "JetBrainsMono-Regular.ttf")

# The Night chart tokens (src/Constellate.App/NightChart.axaml) and the harness hues (HarnessPresentation.cs).
GROUND, PANEL, RAISED, BUILT_FILL = "#0f1626", "#141d33", "#1a2642", "#172038"
LINE, STRONG = "#27324d", "#7380a2"
TEXT, TEXT2, TEXT3 = "#f0efec", "#c3c2b7", "#9299ab"
CC, CX, CP, OVERSEER = "#d95926", "#199e70", "#398ff1", "#a28bf5"
GOOD, CRITICAL = "#0ca30c", "#d03b3b"   # the state colours for a passing and a failing check (graph-visual-language.md)
AMBER = "#fab219"   # work done under a rule that has since been replaced (agentic-workspace-visual-language.md, "Colour")
# Dim outlines at 50 %: TEXT2 over the panel reaches 3.2:1, the 3:1 that WCAG 1.4.11 asks of graphics that carry meaning.
DIM, HALF = 0.5, 0.8
SANS, MONOF = "Constellate Inter", "Constellate Mono"
# The visual language is Starchart (the owner's name for it, 7 December 2026).
KICKER = "CONSTELLATE · 7 DECEMBER 2026 · IN STARCHART, A VISUAL NOTATION FOR CODING AGENTS"
TITLE = "What it is meant to be, and what works today"
TOP_H = 80   # the title row; the film keeps it still above the camera


# ---------------------------------------------------------------- measuring text

class Metrics:
    def __init__(self, path: str):
        font = TTFont(path)
        self.upem = font["head"].unitsPerEm
        self.cmap = font.getBestCmap()
        self.hmtx = font["hmtx"]

    def width(self, text: str, size: float, spacing: float = 0) -> float:
        total = 0
        for ch in text:
            glyph = self.cmap.get(ord(ch))
            if glyph is None:
                raise SystemExit(f"no glyph for {ch!r} in {text!r}")
            total += self.hmtx[glyph][0]
        return total * size / self.upem + spacing * len(text)


FONTS: dict[str, Metrics] = {}


def text_width(text: str, size: float, weight: int, mono: bool, spacing: float = 0) -> float:
    key = "mono" if mono else f"sans{weight}"
    return FONTS[key].width(text, size, spacing)


# ---------------------------------------------------------------- contrast (WCAG 2.x)

def _rgb(hex_colour: str) -> list[float]:
    return [int(hex_colour[i:i + 2], 16) / 255 for i in (1, 3, 5)]


def _lum(hex_colour: str) -> float:
    lin = [c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4 for c in _rgb(hex_colour)]
    return 0.2126 * lin[0] + 0.7152 * lin[1] + 0.0722 * lin[2]


def contrast(a: str, b: str) -> float:
    la, lb = sorted((_lum(a), _lum(b)), reverse=True)
    return (la + 0.05) / (lb + 0.05)


def blend(fg: str, bg: str, alpha: float) -> str:
    """The colour a stroke of `fg` at `alpha` shows over `bg`."""
    mixed = [alpha * f + (1 - alpha) * b for f, b in zip(_rgb(fg), _rgb(bg))]
    return "#" + "".join(f"{round(c * 255):02x}" for c in mixed)


# ---------------------------------------------------------------- the drawing

FILM_BUILD = False   # set by draw(): in the film every word carries its lit colour, which the film restores


@dataclass
class Text:
    x: float
    y: float
    s: str
    size: float = 17
    weight: int = 400
    fill: str = TEXT2
    mono: bool = False
    anchor: str = "start"
    cls: str = "ts"
    spacing: float = 0
    end_dy: float = 0   # in the film's end card, how far the words move down to sit in the middle of their box

    def bounds(self) -> tuple[float, float]:
        w = text_width(self.s, self.size, self.weight, self.mono, self.spacing)
        if self.anchor == "middle":
            return self.x - w / 2, self.x + w / 2
        if self.anchor == "end":
            return self.x - w, self.x
        return self.x, self.x + w

    def vbounds(self) -> tuple[float, float]:
        """From the top of a capital to the bottom of a descender, roughly, for the overlap check."""
        return self.y - 0.74 * self.size, self.y + 0.22 * self.size

    def svg(self) -> str:
        family = f"'{MONOF}', 'JetBrains Mono', monospace" if self.mono else f"'{SANS}', Inter, 'Segoe UI', sans-serif"
        attrs = [f'x="{self.x:g}"', f'y="{self.y:g}"', f'class="{self.cls}"',
                 f'font-family="{family}"', f'font-size="{self.size:g}"', f'fill="{self.fill}"']
        if FILM_BUILD:
            attrs.append(f'data-lit="{self.fill}"')
            if abs(self.end_dy) >= 2:
                attrs.append(f'data-end-dy="{self.end_dy:.1f}"')
        if self.weight != 400:
            attrs.append(f'font-weight="{self.weight}"')
        if self.anchor != "start":
            attrs.append(f'text-anchor="{self.anchor}"')
        if self.spacing:
            attrs.append(f'letter-spacing="{self.spacing:g}"')
        return f'<text {" ".join(attrs)}>{html.escape(self.s, quote=False)}</text>'


ELEMENTS: list[str] = []
OVERLAY: list[str] = []                                  # knocked-out link words: in the film, above the particles
TOP: list[str] = []                                    # the title row: the kicker, the title and the key
CHECKS: list[tuple[str, Text, float, float, str]] = []   # (where, text, left, right, background)
SEGMENTS: list[tuple[str, tuple[float, float, float, float], frozenset]] = []   # drawn lines, for the line-through-word check
PARTICLES: list[dict] = []                               # solid links that carry particles in the film
STATUS_ROWS: list[tuple[str, str, str]] = []             # (id, status, band) for the film and the self-check
KEY_ROWS: list[tuple[float, float]] = []                 # (baseline, left) of each row of the key


def stays_at_end(t: Text) -> bool:
    """Whether a line of a box stays on the film's end card: titles, status tags and the lines marked "keep" do;
    sentences ("ts") and command lines ("tm") leave, as the film's end scene says."""
    classes = t.cls.split()
    return "keep" in classes or not ({"ts", "tm"} & set(classes))


def box(id_: str, status: str, band: str, x: float, y: float, w: float, h: float, texts: list[Text],
        marks: str = "", strong: bool = False, pad: float = 18, background: str | None = None, tag: str | None = None,
        tag_y: float | None = None, end_center: bool = True, end_bottom: float | None = None) -> None:
    """A component: a rounded box, its marks and its words. Every line must fit inside the box. A tag, right-aligned on
    the first line, says the status in words: "built, not yet run" or "next". On the film's end card the lines that stay
    move down together to the middle of the box (or of its part above `end_bottom`, where chips sit), so that no box
    shows a title pinned to its top over an empty frame."""
    fill = {"ok": RAISED, "built": BUILT_FILL, "next": PANEL}[status]
    background = background or fill
    frame_cls = "fr strong" if strong else "fr"
    parts = [f'<g id="{id_}" class="nd {status} {band}">',
             f'<rect class="{frame_cls}" x="{x:g}" y="{y:g}" width="{w:g}" height="{h:g}" rx="10"/>']
    if marks:
        parts.append(marks)
    if tag:
        tag_text = Text(x + w - pad, tag_y if tag_y is not None else texts[0].y, tag, 16, fill=TEXT3, anchor="end", cls="tg")
        if texts[0].bounds()[1] + 10 > tag_text.bounds()[0] and abs(texts[0].y - tag_text.y) < 1:
            raise SystemExit(f"{id_}: '{texts[0].s}' runs into its tag '{tag}'")
        texts = texts + [tag_text]
    remaining = [t for t in texts if stays_at_end(t)]
    if end_center and remaining and len(remaining) < len(texts):
        top = min(t.y - 0.73 * t.size for t in remaining)
        bottom = max(t.y for t in remaining)
        dy = (y + (end_bottom if end_bottom is not None else y + h)) / 2 - (top + bottom) / 2
        for t in remaining:
            t.end_dy = dy
    for t in texts:
        if status == "next":
            t.fill = TEXT3
        elif status == "built" and t.fill == TEXT:
            t.fill = TEXT2
        parts.append(t.svg())
        CHECKS.append((id_, t, x + pad - 1, x + w - pad + 1, background))
    parts.append("</g>")
    ELEMENTS.append("\n".join(parts))
    STATUS_ROWS.append((id_, status, band))


def chip(id_: str, status: str, band: str, x: float, y: float, w: float, h: float, words: str, tag: str | None = None,
         size: float = 17) -> None:
    t = Text(x + 16, y + h / 2 + size * 0.36, words, size, fill=TEXT2 if status != "ok" else TEXT, cls="tt")
    box(id_, status, band, x, y, w, h, [t], pad=14, tag=tag, tag_y=y + h / 2 + 16 * 0.36)


def hexagon(cx: float, cy: float, r: float) -> str:
    h = r * math.sqrt(3) / 2
    pts = [(cx + r, cy), (cx + r / 2, cy + h), (cx - r / 2, cy + h), (cx - r, cy), (cx - r / 2, cy - h), (cx + r / 2, cy - h)]
    return " ".join(f"{px:.1f},{py:.1f}" for px, py in pts)


def harness_mark(cx: float, cy: float, hue: str, monogram: str, status: str, film: bool = False, r: float = 22,
                 where: str = "monogram", width: float = 3.5, size: float = 16) -> str:
    """A harness's hexagon and monogram. Dim is the outline's (stroke-opacity), never the monogram's: a dim monogram is
    TEXT3 at full opacity on the hexagon's opaque ground. In the film every monogram starts dim, so it is checked so too."""
    dash = '' if status == "ok" else f' stroke-dasharray="6 5" stroke-opacity="{DIM}"'
    fill = TEXT if status == "ok" else TEXT3
    mono = Text(cx, cy + size * 0.34, monogram, size, fill=fill, mono=True, anchor="middle", cls="mg")
    CHECKS.append((f"{where} {monogram}", mono, cx - r, cx + r, GROUND))
    if film and status == "ok":
        CHECKS.append((f"{where} {monogram}, dim in the film's opening",
                       Text(cx, cy + size * 0.34, monogram, size, fill=TEXT3, mono=True, anchor="middle"), cx - r, cx + r, GROUND))
    return (f'<g class="hx {status}"><polygon points="{hexagon(cx, cy, r)}" fill="{GROUND}" stroke="{hue}" stroke-width="{width:g}"'
            f' stroke-linejoin="round"{dash}/>{mono.svg()}</g>')


def overseer_mark(cx: float, cy: float, r: float, cls: str = "ov op") -> str:
    """The Overseer: a double-outlined hexagon, in its violet."""
    return (f'<g class="{cls}"><polygon points="{hexagon(cx, cy, r)}" fill="{GROUND}" stroke="{OVERSEER}" stroke-width="3"'
            f' stroke-linejoin="round"/><polygon points="{hexagon(cx, cy, r * 0.68)}" fill="none" stroke="{OVERSEER}"'
            f' stroke-width="2" stroke-linejoin="round"/></g>')


def you_mark(cx: float, cy: float, r: float, cls: str = "ring op", width: float = 5, id_: str = "") -> str:
    """You: a ring with a dot, in paper white."""
    ident = f' id="{id_}"' if id_ else ""
    return (f'<g{ident} class="{cls}"><circle class="rg" cx="{cx:g}" cy="{cy:g}" r="{r:g}" fill="{GROUND}" stroke="{TEXT}" stroke-width="{width:g}"/>'
            f'<circle cx="{cx:g}" cy="{cy:g}" r="{r * 0.38:.1f}" fill="{TEXT}"/></g>')


def words_mark(cx: float, cy: float, r: float, cls: str = "ring op", width: float = 2.5) -> str:
    """Your words, an Interaction in the ledger: the ring with a dot as a speech balloon, so it is not you yourself."""
    tail = (f"M {cx - 0.45 * r:.1f} {cy + 0.75 * r:.1f} L {cx - 1.05 * r:.1f} {cy + 1.45 * r:.1f}"
            f" L {cx + 0.05 * r:.1f} {cy + 0.98 * r:.1f}")
    return (f'<g class="{cls}"><path class="rg" d="{tail}" fill="{GROUND}" stroke="{TEXT}" stroke-width="{width:g}"'
            f' stroke-linejoin="round"/><circle class="rg" cx="{cx:g}" cy="{cy:g}" r="{r:g}" fill="{GROUND}" stroke="{TEXT}"'
            f' stroke-width="{width:g}"/><circle cx="{cx:g}" cy="{cy:g}" r="{r * 0.36:.1f}" fill="{TEXT}"/></g>')


def approval_mark(cx: float, cy: float, half: float, cls: str = "gs op", id_: str = "") -> str:
    """An approval, a LedgerApproval: an event (a square), yours (paper white), with your dot."""
    ident = f' id="{id_}"' if id_ else ""
    return (f'<g{ident} class="{cls}"><rect class="gk" x="{cx - half:g}" y="{cy - half:g}" width="{2 * half:g}" height="{2 * half:g}"'
            f' rx="3" fill="{GROUND}" stroke="{TEXT}" stroke-width="2.5"/><circle cx="{cx:g}" cy="{cy:g}" r="{half * 0.36:.1f}"'
            f' fill="{TEXT}"/></g>')


def relate_mark(x: float, y: float, size: float, film: bool) -> str:
    href = "assets/relate-mark.png" if film else "data:image/png;base64," + base64.b64encode(open(MARK, "rb").read()).decode()
    return f'<image class="mark op" href="{href}" x="{x:g}" y="{y:g}" width="{size:g}" height="{size:g}"/>'


def path_points(d: str) -> list[tuple[float, float]]:
    """The corners of a path made of M, H, V and L commands with absolute coordinates."""
    tokens = d.replace(",", " ").split()
    pts: list[tuple[float, float]] = []
    x = y = 0.0
    i = 0
    while i < len(tokens):
        cmd = tokens[i]
        if cmd in ("M", "L"):
            x, y = float(tokens[i + 1]), float(tokens[i + 2]); i += 3
        elif cmd == "H":
            x = float(tokens[i + 1]); i += 2
        elif cmd == "V":
            y = float(tokens[i + 1]); i += 2
        else:
            raise SystemExit(f"unsupported path command {cmd} in {d}")
        pts.append((x, y))
    return pts


def path_length(d: str) -> float:
    pts = path_points(d)
    return sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(pts, pts[1:]))


def segments_of(where: str, d: str, exempt: frozenset = frozenset()) -> None:
    pts = path_points(d)
    for a, b in zip(pts, pts[1:]):
        SEGMENTS.append((where, (a[0], a[1], b[0], b[1]), exempt))


def link(id_: str, status: str, band: str, d: str, colour: str, particles: bool = True, width: float = 2.5,
         arrow: bool = True, spacing: float | None = None, bead: float | None = None, speed: float | None = None,
         exempt: frozenset = frozenset(), start: float | None = None) -> None:
    """A link, drawn in the direction of what flows. In the film it lights with `band`: the later of its two ends."""
    marker = {TEXT: "ah-text", TEXT2: "ah-grey", CC: "ah-cc", OVERSEER: "ah-violet"}[colour]
    dash = '' if status == "ok" else ' stroke-dasharray="8 6"'
    head = f' marker-end="url(#{marker})"' if arrow else ''
    ELEMENTS.append(f'<path id="{id_}" class="ln {status} {band}" d="{d}" fill="none" stroke="{colour}" stroke-width="{width:g}"'
                    f' stroke-linejoin="round" stroke-linecap="round"{head}{dash}/>')
    STATUS_ROWS.append((id_, status, band))
    segments_of(id_, d, exempt)
    if status == "ok" and particles:
        PARTICLES.append({"id": id_, "d": d, "colour": colour, "band": band, "length": path_length(d),
                          "spacing": spacing or SPACING, "bead": bead or 0.1, "speed": speed or SPEED,
                          # the dash offset a stream starts from: 0 puts a particle at the link's start
                          "start": (spacing or SPACING) * 0.6 if start is None else start})


def label(id_: str, band: str, texts: list[Text], background: str = GROUND, status: str = "ok",
          knockout: bool = False) -> None:
    """Words on a link. With knockout, a patch of the ground sits behind them, so the link passes under the words; in the
    film such words are drawn above the particles, so a particle passes under them too and never runs across a word."""
    patch = ""
    if knockout:
        left = min(t.bounds()[0] for t in texts) - 10
        right = max(t.bounds()[1] for t in texts) + 10
        top = min(t.vbounds()[0] for t in texts) - 4
        bottom = max(t.vbounds()[1] for t in texts) + 4
        patch = (f'<rect class="lp" x="{left:.0f}" y="{top:.0f}" width="{right - left:.0f}" height="{bottom - top:.0f}"'
                 f' fill="{background}"/>')
    (OVERLAY if knockout else ELEMENTS).append(
        f'<g id="{id_}" class="lb {status} {band}">' + patch + "".join(t.svg() for t in texts) + "</g>")
    for t in texts:
        CHECKS.append((id_, t, -1e9, 1e9, background))


def band(id_: str, x: float, y: float, w: float, h: float, cls: str) -> None:
    ELEMENTS.append(f'<rect id="{id_}" class="panel {cls}" x="{x:g}" y="{y:g}" width="{w:g}" height="{h:g}" rx="14"'
                    f' fill="{PANEL}" stroke="{LINE}" stroke-width="1.5"/>')


HEAD_Y = 282   # a band's title; its line under it at HEAD_Y + 26


def heading(id_: str, cls: str, x: float, title: str, sub: str, right: float, mark: str = "") -> Text:
    """A band's title, at 30 px, above every box title, and the line under it."""
    t1 = Text(x, HEAD_Y, title, 30, 600, TEXT, cls="tt")
    t2 = Text(x, HEAD_Y + 26, sub, 17, fill=TEXT3, cls="tg")
    ELEMENTS.append(f'<g id="{id_}" class="hd ok {cls}">{t1.svg()}{t2.svg()}{mark}</g>')
    for t in (t1, t2):
        CHECKS.append((id_, t, x - 1, right, PANEL))
    return t1


# ---------------------------------------------------------------- the key

def key(film: bool) -> None:
    """The key, top right: the three states, your words and an approval, every actor and store, and every colour of
    link the picture uses. Each row is right-aligned on its own, so the kicker and the title keep their room."""
    T = Text
    sw, sh = 44, 22   # the state swatches: the three states are the message

    def state(kind: str):
        def draw(x: float, y: float) -> str:
            base = f'x="{x:g}" y="{y - 17:g}" width="{sw}" height="{sh}" rx="4" stroke="{TEXT2}" stroke-width="2"'
            if kind == "ok":
                return f'<rect {base} fill="{RAISED}"/>'
            if kind == "built":
                return f'<rect {base} fill="{BUILT_FILL}" stroke-dasharray="7 5" stroke-opacity="{HALF}"/>'
            return f'<rect {base} fill="{PANEL}" stroke-dasharray="7 5" stroke-opacity="{DIM}"/>'
        return draw

    def hexm(hue: str, mono: str):
        return lambda x, y: harness_mark(x + 14, y - 6, hue, mono, "ok", film=False, r=13.5, where="key", width=2.5)

    def arrow(colour: str):
        marker = {TEXT: "ah-text", TEXT2: "ah-grey", CC: "ah-cc", OVERSEER: "ah-violet"}[colour]
        return lambda x, y: (f'<path d="M {x:g} {y - 6:g} H {x + 30:g}" stroke="{colour}" stroke-width="2.5" fill="none"'
                             f' stroke-linecap="round" marker-end="url(#{marker})"/>')

    rows: list[tuple[float, list]] = [
        (22, [("works today", sw, state("ok"), TEXT),
              ("built, not yet run", sw, state("built"), TEXT2),
              ("designed, next", sw, state("next"), TEXT3),
              ("your words", 22, lambda x, y: words_mark(x + 9, y - 8, 7.5, cls="ring", width=2), TEXT2),
              ("an approval", 18, lambda x, y: approval_mark(x + 9, y - 6, 8, cls="gs"), TEXT2)]),
        (48, [("you", 22, lambda x, y: you_mark(x + 11, y - 6, 8.5, cls="ring", width=3), TEXT2),
              ("Claude Code", 28, hexm(CC, "CC"), TEXT2),
              ("Codex", 28, hexm(CX, "CX"), TEXT2),
              ("Copilot", 28, hexm(CP, "CP"), TEXT2),
              ("the Overseer", 28, lambda x, y: overseer_mark(x + 14, y - 6, 13, cls="ov"), TEXT2),
              ("a Relate store", 24, lambda x, y: relate_mark(x, y - 18, 24, film), TEXT2)]),
        (74, [("from you", 36, arrow(TEXT), TEXT2),
              ("observed", 36, arrow(CC), TEXT2),
              ("rule words, reads, writes", 36, arrow(TEXT2), TEXT2),
              ("the Overseer's follow-ups", 36, arrow(OVERSEER), TEXT2)])]

    def row_width(items) -> float:
        return sum(w + 8 + text_width(words, 17, 400, False) for words, w, _, _ in items) + 22 * (len(items) - 1)

    KEY_ROWS.clear()
    parts = ['<g id="key">']
    for y, items in rows:
        x0 = 1880 - row_width(items)
        KEY_ROWS.append((y, x0))
        x = x0
        for words, w, draw_icon, fill in items:
            parts.append(draw_icon(x, y))
            t = T(x + w + 8, y, words, 17, fill=fill, cls="tk")
            parts.append(t.svg())
            CHECKS.append(("key", t, x0 - 1, 1881, GROUND))
            x = t.bounds()[1] + 22
    parts.append("</g>")
    TOP.append("".join(parts))


def key_left(lo: float, hi: float) -> float:
    """The left edge of the key between the heights lo and hi (the rows whose words reach into that band of height)."""
    lefts = [x0 for y, x0 in KEY_ROWS if y - 18 < hi and y + 6 > lo]   # icons reach 18 px above a row's baseline
    return min(lefts) if lefts else 1880


def top_row(film: bool) -> None:
    """The kicker, the title (not in the film, whose captions take its place) and the key."""
    TOP.clear()
    kicker = Text(40, 30, KICKER, 17, fill=TEXT3, mono=True, cls="tg", spacing=1.5)
    TOP.append(f'<g id="kicker">{kicker.svg()}</g>')
    key(film)
    CHECKS.append(("kicker", kicker, 39, key_left(*kicker.vbounds()) - 40, GROUND))
    if not film:
        title = Text(40, 66, TITLE, 30, 600, TEXT, cls="tt")
        TOP.append(f'<g id="title">{title.svg()}</g>')
        CHECKS.append(("title", title, 39, key_left(*title.vbounds()) - 40, GROUND))


# ---------------------------------------------------------------- the ledger's own graph

# Two sessions of the recorded run, side by side, in Starchart's shapes (graph-visual-language.md: a square is an event, a
# circle a thing, a hexagon an actor, a diamond a judgment). Each column runs from a check down to the revision its
# session received; the row headers name the node labels of the schema. On the left, the Importer still holds the
# replaced revision and its file failed (23 of 24); on the right, the Fixer received revision 2 and its file passed. Under
# revision 2: your sentence it was derived from, the session that proposed it, the failed check that supported it, and
# your approval. The Proposer is the second session that still holds the replaced revision (it made no file), so its own
# packet runs to the replaced revision too: demo/queries/01-stale-work.cypher returns the Importer and the Proposer.
# Every relationship is one the recorded store holds (demo/constellate-loop.rl), and SUPERSEDES is one hop there.
XA, XB, XP, XS = 880, 1090, 1220, 960      # the stale column, the passing column, the approval, the proposer
GY = [580, 625, 670, 715, 780, 834]        # check, artifact, session, packet, revision, and the row under revision 2
TRACE_D = f"M {XB} {GY[0]} V {GY[5]}"
TRACE_STOPS = [("g2-check", 0), ("g2-artifact", GY[1] - GY[0]), ("g2-session", GY[2] - GY[0]), ("g2-packet", GY[3] - GY[0]),
               ("g2-revision", GY[4] - GY[0]), ("g-sentence", GY[5] - GY[0])]
GRAPH_LEFT, GRAPH_RIGHT = 675, 1257        # inside the ledger box


def ledger_graph(film: bool) -> str:
    T = Text
    out: list[str] = []
    texts: list[Text] = []
    knock: list[Text] = []
    if film:
        out.append(f'<path id="trace" d="{TRACE_D}" fill="none" stroke="{TEXT}" stroke-width="6" stroke-linecap="round"'
                   f' stroke-linejoin="round" opacity="0"/>')

    def edge(id_: str, d: str, words: str, at: tuple[float, float] = (0, 0), anchor: str = "middle", stale: bool = False,
             knockout: bool = False) -> None:
        """A relationship. With no words, it repeats a type the column beside it already names."""
        cls = "ge op stale" if stale else "ge op"
        out.append(f'<path class="{cls}" d="{d}" fill="none" stroke="{TEXT2}" stroke-width="2" marker-end="url(#ah-small)"/>')
        if words:
            t = T(at[0], at[1], words, 16, fill=TEXT3, mono=True, anchor=anchor, cls="tg")
            (knock if knockout else texts).append(t)
        segments_of(f"ledger {words or id_}", d, frozenset({words}) if knockout else frozenset())

    def note(x: float, y: float, words: str, anchor: str = "start", fill: str = TEXT2, cls: str = "ts") -> None:
        texts.append(T(x, y, words, 16, fill=fill, anchor=anchor, cls=cls))

    # The row headers: the schema's node labels.
    for words, y in zip(("Check", "Artifact", "Session", "Packet", "Revision"), GY):
        note(GRAPH_LEFT + 1, y + 5, words, fill=TEXT3)
    # The two columns: CHECKED_AGAINST, PRODUCED, RECEIVED, INCLUDES; the left column's words on its left, the right's on
    # its right, so the middle stays free for what joins them.
    mid = [(GY[i] + GY[i + 1]) / 2 + 5 for i in range(4)]
    for x, side, stale in ((XA, -1, True), (XB, 1, False)):
        lx, anchor = x + side * 14, "end" if side < 0 else "start"
        edge("ca", f"M {x} {GY[0] + 10} V {GY[1] - 12}", "CHECKED_AGAINST", (lx, mid[0]), anchor, stale)
        edge("pr", f"M {x} {GY[2] - 13} V {GY[1] + 12}", "PRODUCED", (lx, mid[1]), anchor, stale)
        edge("re", f"M {x} {GY[2] + 13} V {GY[3] - 11}", "RECEIVED", (lx, mid[2]), anchor, stale)
        edge("in", f"M {x} {GY[3] + 9} V {GY[4] - 16}", "INCLUDES", (lx, mid[3]), anchor, stale)
    # SUPERSEDES, revision 2 to the one it replaced: one hop, as the recorded store holds it. The query follows it to any
    # length (*1..); the document says so, and the note says that here it is one hop.
    edge("su", f"M {XB - 14} {GY[4]} H {XA + 16}", "SUPERSEDES", (XA + 20, GY[4] - 10), "start", stale=True)
    note(XA + 20 + text_width("SUPERSEDES", 16, 400, True) + 6, GY[4] - 10, "one hop", fill=TEXT3, cls="tg")
    # The second holder: the Proposer received its own packet with the replaced revision and nothing newer, and made no
    # file (the demo query's second row). Its RECEIVED and INCLUDES run on the diagonal from it to the replaced revision.
    ux, uy = XA - XS, GY[4] - GY[5]
    ul = math.hypot(ux, uy)
    ux, uy = ux / ul, uy / ul
    qx, qy = XS + 49.7 * ux, GY[5] + 49.7 * uy     # the Proposer's packet, between its hexagon and the diamond
    edge("pr-re", f"M {XS + 14 * ux:.1f} {GY[5] + 14 * uy:.1f} L {qx - 12.9 * ux:.1f} {qy - 12.9 * uy:.1f}", "", stale=True)
    edge("pr-in", f"M {qx + 11.9 * ux:.1f} {qy + 11.9 * uy:.1f} L {XA - 12.1 * ux:.1f} {GY[4] - 12.1 * uy:.1f}", "", stale=True)
    # Revision 2's proposal and permission: proposed by a session, supported by the failed check, derived from your
    # sentence, approved by your approval.
    edge("sb", f"M {XB - 7} {GY[4] - 7} L {XA + 10} {GY[0] + 10}", "SUPPORTED_BY",
         ((XA + XB) / 2 + 1.5, (GY[0] + GY[4]) / 2 + 7), knockout=True)
    edge("df", f"M {XB} {GY[4] + 14} V {GY[5] - 12}", "DERIVED_FROM", (XB + 12, (GY[4] + 14 + GY[5] - 12) / 2 + 5), "start")
    edge("ap", f"M {XP - 11} {GY[4]} H {XB + 15}", "APPROVES", (XP - 14, GY[4] - 10), "end")
    edge("pb", f"M {XB - 7} {GY[4] + 7} L {XS + 16} {GY[5]}", "PROPOSED_BY", (940, GY[4] + 19), "start")

    # The nodes.
    def check_mark(id_: str, x: float, y: float, passed: bool, cls: str) -> None:
        glyph = (f'<path d="M {x - 5} {y} L {x - 1} {y + 4.5} L {x + 6} {y - 4.5}" fill="none" stroke="{GOOD}" stroke-width="3"'
                 f' stroke-linecap="round" stroke-linejoin="round"/>' if passed else
                 f'<path d="M {x - 4.5} {y - 4.5} L {x + 4.5} {y + 4.5} M {x + 4.5} {y - 4.5} L {x - 4.5} {y + 4.5}" fill="none"'
                 f' stroke="{CRITICAL}" stroke-width="3" stroke-linecap="round"/>')
        out.append(f'<g id="{id_}" class="{cls}"><rect class="gk" x="{x - 10}" y="{y - 10}" width="20" height="20" rx="3"'
                   f' fill="{GROUND}" stroke="{TEXT2}" stroke-width="2"/>{glyph}</g>')

    for x, n, stale in ((XA, "g1", True), (XB, "g2", False)):
        cls = "gs op stale" if stale else "gs op"
        check_mark(f"{n}-check", x, GY[0], not stale, cls)
        out.append(f'<g id="{n}-artifact" class="{cls}"><circle class="gk" cx="{x}" cy="{GY[1]}" r="10" fill="{GROUND}"'
                   f' stroke="{TEXT2}" stroke-width="2"/></g>')
        out.append(f'<g id="{n}-session" class="gs{" stale" if stale else ""}">'
                   f'{harness_mark(x, GY[2], CC, "CC", "ok", film, r=15, where="ledger graph", width=2.5, size=16)}</g>')
        out.append(f'<g id="{n}-packet" class="{cls}"><rect class="gk" x="{x - 9}" y="{GY[3] - 9}" width="18" height="18" rx="3"'
                   f' fill="{GROUND}" stroke="{TEXT2}" stroke-width="2"/></g>')
    r = 14
    out.append(f'<g id="g1-revision" class="gs op stale"><polygon class="gk" points="{XA},{GY[4] - r} {XA + r},{GY[4]} {XA},{GY[4] + r}'
               f' {XA - r},{GY[4]}" fill="{GROUND}" stroke="{TEXT3}" stroke-width="2"/></g>')
    out.append(f'<g id="g2-revision" class="gs op"><polygon class="gk" points="{XB},{GY[4] - r} {XB + r},{GY[4]} {XB},{GY[4] + r}'
               f' {XB - r},{GY[4]}" fill="{GROUND}" stroke="{TEXT2}" stroke-width="2"/>'
               f'<circle cx="{XB}" cy="{GY[4]}" r="4" fill="{TEXT}"/></g>')
    out.append(f'<g id="g-sentence" class="gs">{words_mark(XB, GY[5], 10.5)}</g>')
    out.append(f'<g id="g-proposer" class="gs stale">{harness_mark(XS, GY[5], CC, "CC", "ok", film, r=15, where="ledger graph", width=2.5)}</g>')
    out.append(f'<g id="g3-packet" class="gs op stale"><rect class="gk" x="{qx - 9:.1f}" y="{qy - 9:.1f}" width="18" height="18"'
               f' rx="3" fill="{GROUND}" stroke="{TEXT2}" stroke-width="2"/></g>')
    out.append(approval_mark(XP, GY[4], 10, id_="g-approval"))

    # What each node is in the recorded run.
    note(XA - 22, GY[0] + 5, "23 of 24", "end", cls="ts sw")
    note(XB + 22, GY[0] + 5, "24 of 24")
    note(XA - 22, GY[1] + 5, "ImportBatch.cs", "end")
    note(XB + 22, GY[1] + 5, "ImportBatch.cs")
    note(XA - 24, GY[2] + 5, "Importer", "end", cls="ts sw")
    note(XB + 24, GY[2] + 5, "Fixer")
    note(XA - 22, GY[4] + 5, "replaced", "end", fill=TEXT3, cls="ts sw")
    note(XB + 20, GY[5] + 5, "your sentence")
    note(XS - 22, GY[5] + 5, "Proposer", "end", cls="ts sw")
    # The two questions the columns answer.
    note(GRAPH_LEFT + 1, GY[0] - 22, "Who still holds a replaced rule", fill=TEXT, cls="ts sw")
    note(GRAPH_RIGHT, GY[0] - 22, "Trace: back to your sentence", "end", fill=TEXT)

    for t in knock:
        left, right = t.bounds()
        top, bottom = t.vbounds()
        out.append(f'<rect class="kp" x="{left - 6:.0f}" y="{top - 3:.0f}" width="{right - left + 12:.0f}"'
                   f' height="{bottom - top + 6:.0f}" fill="{RAISED}"/>')
    for t in texts + knock:
        out.append(t.svg())
        CHECKS.append(("ledger graph", t, GRAPH_LEFT, GRAPH_RIGHT, RAISED))
    return f'<g id="ledger-graph" class="gr">{"".join(out)}</g>'


def level_chip(x: float, y: float, words: str, status: str) -> tuple[str, float]:
    """A level at which memory is given: solid when seen, dashed when built and not yet run, dashed and dim when next."""
    w = text_width(words, 16, 400, False) + 24
    style = {"ok": f'fill="{RAISED}" stroke="{TEXT2}"',
             "built": f'fill="{BUILT_FILL}" stroke="{TEXT2}" stroke-dasharray="6 5" stroke-opacity="{HALF}"',
             "next": f'fill="{PANEL}" stroke="{TEXT2}" stroke-dasharray="6 5" stroke-opacity="{DIM}"'}[status]
    fill = {"ok": TEXT, "built": TEXT2, "next": TEXT3}[status]
    t = Text(x + w / 2, y + 18.8, words, 16, fill=fill, anchor="middle", cls="tt")
    CHECKS.append(("ledger-levels", t, x + 6, x + w - 6, {"ok": RAISED, "built": BUILT_FILL, "next": PANEL}[status]))
    return (f'<g class="lv {status}"><rect x="{x:g}" y="{y:g}" width="{w:.1f}" height="26" rx="13" {style}'
            f' stroke-width="1.5"/>{t.svg()}</g>'), x + w


def draw(film: bool) -> str:
    global FILM_BUILD
    FILM_BUILD = film
    ELEMENTS.clear(); OVERLAY.clear(); CHECKS.clear(); PARTICLES.clear(); STATUS_ROWS.clear(); SEGMENTS.clear()
    T = Text
    top_row(film)

    # ---- the bands
    band("band-you", 40, 84, 1840, 128, "b-you")
    band("band-harness", 40, 244, 490, 720, "b-harness")
    band("band-memory", 640, 244, 650, 720, "b-memory")
    band("band-overseer", 1400, 244, 480, 720, "b-overseer")
    band("band-readers", 40, 990, 1840, 80, "b-readers")

    # ---- You
    t_you = T(88, 184, "You", 30, 600, TEXT, anchor="middle", cls="tt")
    ELEMENTS.append(f'<g id="you" class="hd ok b-you">{you_mark(88, 128, 16)}{t_you.svg()}</g>')
    CHECKS.append(("you", t_you, 50, 134, PANEL))
    box("app", "ok", "b-you", 140, 92, 550, 112, [
        T(160, 118, "The desktop app", 22, 600, TEXT, cls="tt"),
        T(160, 141, "Workspace, Timeline, Memory and Presence views,", cls="ts"),
        T(160, 163, "the Inspector and the Conversation; on Windows", cls="ts"),
    ], end_bottom=172)
    chip("app-platforms", "built", "b-you", 156, 172, 518, 24, "Its window on macOS and Linux", "built, not yet run", size=16)
    box("composer", "ok", "b-you", 726, 92, 478, 112, [
        T(746, 118, "The composer: no agent approves", 22, 600, TEXT, cls="tt"),
        T(746, 141, "your sentence becomes the rule, word for word;", cls="ts"),
        T(746, 163, "rules, preferences and practices said in the chat", cls="ts"),
        T(746, 185, "are kept only when you approve them", cls="ts"),
    ])
    box("permission", "ok", "b-you", 1386, 92, 478, 112, [
        T(1406, 118, "Your permission to the Overseer", 22, 600, TEXT, cls="tt"),
        T(1406, 141, "for one session: Keep going, after each stop", cls="ts"),
    ], end_bottom=150)
    chip("send-cap", "built", "b-you", 1402, 150, 446, 24, "Send once; a cap; taking it back", "built, not yet run", size=16)
    chip("settings", "built", "b-you", 1402, 178, 446, 24, "Settings: per workspace, or for all", "built, not yet run", size=16)

    # ---- The One Harness
    heading("head-harness", "b-harness", 60, "The One Harness", "Constellate starts and watches your agents", 510)
    marks = "".join(harness_mark(cx, 364, CC, "CC", "ok", film, r=20) for cx in (96, 140, 184))
    box("sessions", "ok", "b-harness", 64, 320, 450, 88, [
        T(222, 350, "Claude Code", 24, 600, TEXT, cls="tt"),
        T(222, 374, "started and driven by", cls="ts"),
        T(222, 396, "Constellate, with role, model, task", cls="ts"),
    ], marks=marks)
    box("recorder", "ok", "b-harness", 64, 418, 450, 84, [
        T(84, 445, "The recorder", 22, 600, TEXT, cls="tt"),
        T(84, 469, "Claude Code's hooks and its output stream:", cls="ts"),
        T(84, 491, "tool calls, files written, turns", cls="ts"),
    ])
    chip("words", "built", "b-harness", 64, 514, 450, 34, "Its words while it works", "built, not yet run")
    box("checks", "ok", "b-harness", 64, 560, 450, 70, [
        T(84, 588, "Checks", 22, 600, TEXT, cls="tt"),
        T(84, 614, "run on the file a session wrote; no model", cls="ts"),
    ])
    chip("resume", "built", "b-harness", 64, 642, 450, 34, "A chat continued after a restart", "built, not yet run")
    marks = harness_mark(98, 734, CX, "CX", "next", film, r=20) + harness_mark(146, 734, CP, "CP", "next", film, r=20)
    box("harnesses-next", "next", "b-harness", 64, 690, 450, 92, [
        T(184, 722, "Codex · GitHub Copilot", 22, 600, TEXT, cls="tt"),
        T(184, 746, "as live sessions in the loop,", cls="ts"),
        T(184, 768, "after the submission", cls="ts"),
    ], marks=marks, tag="next")

    # ---- Shared memory in Relate
    title = heading("head-memory", "b-memory", 660, "Shared memory in Relate", "Relate is the only database", 1272,
                    mark=relate_mark(1040, 257, 32, film))
    if title.bounds()[1] + 12 > 1040:
        raise SystemExit("the Relate mark runs into the memory band's title")
    t_host = T(676, 350, "Mind host", 26, 600, TEXT, cls="tt")
    box("mindhost", "ok", "b-memory", 656, 320, 618, 92, [
        t_host,
        T(t_host.bounds()[1] + 16, 350, "the ledger's only writer, inside the app's process", cls="ts keep"),
        T(676, 376, "read_decision list_decisions read_evidence propose_revision", 16, mono=True, cls="tm"),
        T(676, 400, "four MCP tools, none of them approves; on this computer only", cls="ts"),
    ])
    chips, x = [], 744.0
    for words, status in (("workspace", "ok"), ("task", "built"), ("personal", "ok"), ("across harnesses · next", "next")):
        svg, right = level_chip(x, 513, words, status)
        chips.append(svg)
        x = right + 8
    if x - 8 > GRAPH_RIGHT:
        raise SystemExit("the ledger's level chips leave the box")
    box("ledger", "ok", "b-memory", 656, 464, 618, 408, [
        T(714, 499, "Relate: the workspace ledger", 24, 600, TEXT, cls="tt"),
        T(676, 531, "given at", 16, fill=TEXT2, cls="ts"),
        T(676, 864, "Left: 01-stale-work.cypher returns both, the Importer and the Proposer", 16, fill=TEXT3, cls="ts"),
    ], marks=relate_mark(676, 476, 28, film) + "".join(chips) + ledger_graph(film), strong=True, end_center=False)
    box("personal", "ok", "b-memory", 656, 908, 300, 50, [
        T(676, 930, "Your personal store", 18, 600, TEXT, cls="tt"),
        T(676, 950, "a Relate store; the app writes it", 16, cls="ts"),
    ])
    t_mind = T(992, 930, ".mind/", 18, mono=True, fill=TEXT, cls="tt")
    box("mind", "ok", "b-memory", 972, 908, 302, 50, [
        t_mind,
        T(t_mind.bounds()[1] + 10, 930, "approved rules", 18, 600, TEXT, cls="tt"),
        T(992, 950, "Relate's Markdown format, in Git", 16, cls="ts"),
    ])

    # ---- The Overseer, on a leash
    heading("head-overseer", "b-overseer", 1420, "The Overseer, on a leash", "in the app; rule-based, no model", 1860)
    box("overseer", "ok", "b-overseer", 1416, 320, 448, 78, [
        T(1500, 353, "Overseer", 24, 600, TEXT, cls="tt"),
        T(1500, 379, "acts only with your permission", cls="ts keep"),
    ], marks=overseer_mark(1458, 359, 25))
    box("stale", "ok", "b-overseer", 1416, 410, 448, 84, [
        T(1436, 438, "Notices a replaced rule", 22, 600, TEXT, cls="tt"),
        T(1436, 462, "says when a session holds a rule that an", cls="ts"),
        T(1436, 484, "approved one has since replaced", cls="ts"),
    ])
    box("plan", "ok", "b-overseer", 1416, 506, 448, 106, [
        T(1436, 534, "Keeps a session on your plan", 22, 600, TEXT, cls="tt"),
        T(1436, 558, "when it stops with steps open, drafts the", cls="ts"),
        T(1436, 580, "next step with your practices, and asks:", cls="ts"),
        T(1436, 602, "done? simple? where are the tests?", cls="ts"),
    ])
    box("finer", "next", "b-overseer", 1416, 624, 448, 88, [
        T(1436, 652, "Finer permissions", 22, 600, TEXT, cls="tt"),
        T(1436, 676, "ask for the checks, answer \u201cgo on?\u201d,", cls="ts"),
        T(1436, 698, "retry once, start the next session, tell me", cls="ts"),
    ], tag="next")
    chip("budgets", "next", "b-overseer", 1416, 724, 448, 34, "Budgets, and hand-over between harnesses", "next")
    chip("model", "next", "b-overseer", 1416, 768, 448, 34, "An Overseer backed by a model", "next")

    # ---- read without the app: four of Relate's own doors onto the stores committed in Git
    t_read = T(96, 1023, "Read it without the app", 20, 600, TEXT, cls="tt")
    t_read2 = T(60, 1052, "Relate's own tools: stores in Git or exports", 16, fill=TEXT3, cls="tg")
    # On the end card the strip's title and its mark move to the middle of the strip, level with the boxes' titles.
    t_read.end_dy = 1030 - (t_read.y - 0.73 * t_read.size + t_read.y) / 2
    read_mark = relate_mark(60, 1004, 26, film)
    if film:
        read_mark = read_mark.replace("<image ", f'<image data-end-dy="{t_read.end_dy:.1f}" ', 1)
    ELEMENTS.append(f'<g id="head-readers" class="hd ok b-readers">{read_mark}{t_read.svg()}{t_read2.svg()}</g>')
    CHECKS.append(("head-readers", t_read, 95, 384, PANEL))
    CHECKS.append(("head-readers", t_read2, 59, 384, PANEL))
    for i, (id_, title_, sub, mono) in enumerate((
            ("rl", ".rl stores, in Git", "the run's ledger; Git history, derived", False),
            ("browser", "A browser tab", "Relate's WebAssembly build, from exports", False),
            ("agent", "Your own agent", "Relate's own MCP server, read-only", False),
            ("terminal", "One line in a terminal", "relate query --read-only", True))):
        x = 400 + i * 369
        box(id_, "ok", "b-readers", x, 1000, 357, 60, [
            T(x + 16, 1024, title_, 18, 600, TEXT, cls="tt"),
            T(x + 16, 1048, sub, 16, mono=mono, cls="tm" if mono else "ts"),
        ], pad=16)

    # ---- the links, each in the direction of what flows; each lights with the later of the two bands it joins
    link("l-words", "ok", "b-harness", "M 460 204 V 320", TEXT)
    label("lb-words", "b-harness", [T(472, 233, "your words", 17, fill=TEXT, cls="ll")])
    link("l-approval", "ok", "b-memory", "M 1150 204 V 320", TEXT)
    label("lb-approval", "b-memory", [T(1162, 233, "your approval", 17, fill=TEXT, cls="ll")])
    link("l-permission", "ok", "b-overseer", "M 1820 204 V 320", TEXT)
    label("lb-permission", "b-overseer", [T(1808, 233, "your permission", 17, fill=TEXT, anchor="end", cls="ll")])
    link("l-delivery", "ok", "b-memory", "M 656 336 H 514", TEXT2)
    label("lb-delivery", "b-memory", [T(585, 300, "rule words,", 16, cls="ll", anchor="middle"),
                                      T(585, 318, "as read", 16, cls="ll", anchor="middle")])
    link("l-next-harness", "next", "b-memory", "M 538 336 V 736 H 514", TEXT2, particles=False)
    link("l-observed", "ok", "b-memory", "M 514 440 H 636 V 396 H 656", CC)
    link("l-checks", "ok", "b-memory", "M 514 595 H 636 V 440", CC, arrow=False)
    # One word in the gutter: the recorder's box and the checks' box already say what is observed.
    label("lb-observed", "b-memory", [T(588, 429, "observed", 16, cls="ll", anchor="middle")])
    link("l-writer", "ok", "b-memory", "M 700 412 V 464", TEXT2)
    label("lb-writer", "b-memory", [T(714, 434, "one writer, parameterized Cypher", 18, cls="ll keep"),
                                    T(714, 455, "relate serve, Bolt on 127.0.0.1, Relate 1.0.1", 16, fill=TEXT3, mono=True,
                                      cls="ll")], background=PANEL)
    link("l-personal", "ok", "b-memory", "M 760 908 V 872", TEXT2)
    label("lb-personal", "b-memory", [T(774, 895, "copied in by the mind host", 18, cls="ll")], background=PANEL)
    link("l-mind", "ok", "b-memory", "M 1160 872 V 908", TEXT2, particles=False)
    link("l-reads", "ok", "b-overseer", "M 1274 560 H 1416", TEXT2)
    label("lb-reads", "b-overseer", [T(1345, 532, "reads the", 16, cls="ll", anchor="middle"),
                                     T(1345, 550, "ledger", 16, cls="ll", anchor="middle")])
    follow = "the Overseer's follow-ups: recorded, then sent to the session on your behalf"
    link("l-follow", "ok", "b-overseer", "M 1864 590 H 1872 V 977 H 52 V 364 H 64", OVERSEER,
         spacing=FOLLOW_SPACING, bead=12, speed=FOLLOW_SPEED, exempt=frozenset({follow}), start=0)
    label("lb-follow", "b-overseer", [T(960, 983, follow, 16, cls="ll", anchor="middle")], knockout=True)
    return "\n".join(ELEMENTS)


def overlay() -> str:
    """The knocked-out link words of the last draw(): after every link in the picture, above the particles in the film."""
    return "\n".join(OVERLAY)


DEFS = f"""<defs>
  <marker id="ah-text" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="11" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="{TEXT}"/></marker>
  <marker id="ah-grey" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="11" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="{TEXT2}"/></marker>
  <marker id="ah-small" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="9" markerHeight="9" markerUnits="userSpaceOnUse" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="{TEXT2}"/></marker>
  <marker id="ah-cc" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="11" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="{CC}"/></marker>
  <marker id="ah-violet" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="11" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="{OVERSEER}"/></marker>
</defs>"""

STYLE = f"""
  .fr {{ fill: {RAISED}; stroke: {TEXT2}; stroke-width: 2; }}
  .fr.strong {{ stroke: {TEXT}; stroke-width: 3; }}
  .built > .fr {{ fill: {BUILT_FILL}; stroke-dasharray: 8 6; stroke-opacity: {HALF}; }}
  .next > .fr {{ fill: {PANEL}; stroke-dasharray: 8 6; stroke-opacity: {DIM}; }}
  .ln.next {{ opacity: {DIM}; }}
"""


def font_faces(chars: str, fonts_dir: str, embed: bool) -> tuple[str, dict[str, bytes]]:
    """Subsets of Inter 400 and 600 and JetBrains Mono, as woff2: embedded, or as files for the film."""
    files: dict[str, bytes] = {}
    faces = []
    for name, path, family, weight in (
            ("inter-400.woff2", os.path.join(fonts_dir, "inter-latin-400-normal.woff2"), SANS, 400),
            ("inter-600.woff2", os.path.join(fonts_dir, "inter-latin-600-normal.woff2"), SANS, 600),
            ("jetbrains-mono-400.woff2", MONO, MONOF, 400)):
        options = subset.Options()
        options.flavor = "woff2"
        # Keep the copyright (0) and the licence (13, 14) in each subset, as the SIL Open Font Licence 1.1 asks.
        options.name_IDs = [0, 1, 2, 3, 4, 5, 6, 13, 14]
        # JetBrains Mono's ligatures would join "--" in a command line: literal text keeps its characters.
        options.layout_features = [] if family == MONOF else ["kern", "liga", "calt"]
        font = subset.load_font(path, options)
        subsetter = subset.Subsetter(options)
        subsetter.populate(text=chars)
        subsetter.subset(font)
        buffer = io.BytesIO()
        subset.save_font(font, buffer, options)
        data = buffer.getvalue()
        files[name] = data
        src = ("data:font/woff2;base64," + base64.b64encode(data).decode()) if embed else f"assets/fonts/{name}"
        faces.append(f"@font-face {{ font-family: '{family}'; font-weight: {weight}; src: url('{src}') format('woff2'); }}")
    return "\n  ".join(faces), files


def used_chars(body: str, captions: list[dict]) -> str:
    words = "".join(html.unescape(m) for m in re.findall(r">([^<>]+)</text>", body))
    film = "".join(re.sub(r"<[^>]+>", "", c["text"]) for c in captions)
    return "".join(sorted(set(words + film + " ")))


def _crosses(seg: tuple[float, float, float, float], rect: tuple[float, float, float, float]) -> bool:
    """Whether a straight segment runs through a rectangle (Liang and Barsky's clipping)."""
    x1, y1, x2, y2 = seg
    left, top, right, bottom = rect
    dx, dy = x2 - x1, y2 - y1
    t0, t1 = 0.0, 1.0
    for p, q in ((-dx, x1 - left), (dx, right - x1), (-dy, y1 - top), (dy, bottom - y1)):
        if p == 0:
            if q < 0:
                return False
            continue
        t = q / p
        if p < 0:
            t0 = max(t0, t)
        else:
            t1 = min(t1, t)
        if t0 > t1:
            return False
    return True


def verify() -> None:
    problems = []
    for where, t, left, right, background in CHECKS:
        a, b = t.bounds()
        if a < left or b > right:
            problems.append(f"{where}: '{t.s}' runs from {a:.0f} to {b:.0f}, outside {left:.0f}..{right:.0f}")
        ratio = contrast(t.fill, background)
        if ratio < 4.5:
            problems.append(f"{where}: '{t.s}' {t.fill} on {background} is {ratio:.2f}:1")
        if t.size < 16:
            problems.append(f"{where}: '{t.s}' is {t.size}px")
    # No two lines of text may overlap. The film's copies of the monograms, checked dim, stand on the same place.
    placed = [(where, t) for where, t, _, _, _ in CHECKS if "dim in the film" not in where]
    for i, (wa, a) in enumerate(placed):
        ax0, ax1 = a.bounds(); ay0, ay1 = a.vbounds()
        for wb, b in placed[i + 1:]:
            bx0, bx1 = b.bounds(); by0, by1 = b.vbounds()
            if ax0 < bx1 - 0.5 and bx0 < ax1 - 0.5 and ay0 < by1 - 0.5 and by0 < ay1 - 0.5:
                problems.append(f"overlap: {wa} '{a.s}' and {wb} '{b.s}'")
    # No drawn line runs through a word, except a link under its own knocked-out words.
    for where, seg, exempt in SEGMENTS:
        for wt, t in placed:
            if t.s in exempt or wt.startswith("key") or wt == "kicker" or "monogram" in wt or wt.startswith("ledger graph C"):
                continue
            x0, x1 = t.bounds(); y0, y1 = t.vbounds()
            if _crosses(seg, (x0 + 1, y0 + 1, x1 - 1, y1 - 1)):
                problems.append(f"line through words: {where} through '{t.s}'")
    # A dim outline still carries meaning: at least 3:1 against what it is drawn on (WCAG 1.4.11).
    for ground in (PANEL, GROUND):
        ratio = contrast(blend(TEXT2, ground, DIM), ground)
        if ratio < 3.0:
            problems.append(f"a dim outline on {ground} is {ratio:.2f}:1")
    if problems:
        raise SystemExit("layout check failed:\n  " + "\n  ".join(problems))


def caption_width(text: str) -> float:
    return sum(text_width(html.unescape(bold or plain), CAPTION_SIZE, 600 if bold else 400, False)
               for bold, plain in re.findall(r"<b>(.*?)</b>|([^<]+)", text))


def caption_room() -> float:
    return key_left(CAPTION_TOP, TOP_H) - 40 - 40


def verify_captions(captions: list[dict]) -> None:
    """Each caption of the film fits its line, left of the key; bold words in Inter 600, the rest in 400. A caption is
    held for at least 0.5 s and 0.3 s a word (references/motion.md of the HyperFrames skill), about 3 words a second."""
    problems = []
    room = caption_room()
    for c in captions:
        width = caption_width(c["text"])
        if width > room:
            problems.append(f"{c['id']}: '{c['text']}' is {width:.0f} px, wider than {room:.0f}")
        words = len(re.sub(r"<[^>]+>", "", c["text"]).split())
        if c["duration"] < 0.5 + 0.3 * words:
            problems.append(f"{c['id']}: {words} words in {c['duration']:.2f} s")
    for fg in (TEXT, TEXT2):
        if contrast(fg, GROUND) < 4.5:
            problems.append(f"captions: {fg} on {GROUND} is {contrast(fg, GROUND):.2f}:1")
    if problems:
        raise SystemExit("caption check failed:\n  " + "\n  ".join(problems))


def contrast_report() -> list[str]:
    pairs = sorted({(t.fill, bg) for _, t, _, _, bg in CHECKS})
    rows = [f"{fg} on {bg}: {contrast(fg, bg):.2f}:1" for fg, bg in pairs]
    rows += [f"dim outline {blend(TEXT2, g, DIM)} on {g}: {contrast(blend(TEXT2, g, DIM), g):.2f}:1" for g in (PANEL, GROUND)]
    return rows


# ---------------------------------------------------------------- the film

LIGHT = 1.0          # seconds a band takes to light, ease in and out
CAM = 0.9            # seconds a camera move takes
SPACING = 110        # pixels between particles, so each short link carries one
SPEED = 200          # pixels a second
BEAD = 10            # the diameter of a particle; a 2 px ring of the ground colour sets it off its line
FOLLOW_SPACING = 1400   # the long follow-up loop carries two comets, not a chain; the first leaves the Overseer as its band lights
FOLLOW_SPEED = 300      # one and a half times the other beads: a comet the eye can follow, not a streak
STILL = 1.5             # seconds of the end card with no particle moving, so the last frame is still
VIEW = (0, TOP_H, 1920, 1080 - TOP_H)   # the frame under the title row
MAX_ZOOM = 2.2
SHADE, SHADE_MOVING = 0.62, 0.15        # the shade outside the spotlight; lighter while the spotlight moves
CAPTION_SIZE, CAPTION_TOP = 34, 36      # the captions sit under the kicker, left of the key


def focus(x: float, y: float, w: float, h: float) -> dict:
    """The camera that shows the rectangle (x, y, w, h) of the drawing as large as fits under the title row."""
    vx, vy, vw, vh = VIEW
    s = min(MAX_ZOOM, 0.94 * min(vw / w, vh / h))
    tx = vx + vw / 2 - s * (x + w / 2)
    ty = vy + vh / 2 - s * (y + h / 2)
    tx = min(0.0, max(1920 * (1 - s), tx))
    ty = min(0.0, max(1080 * (1 - s), ty))
    return {"s": round(s, 4), "x": round(tx, 1), "y": round(ty, 1)}


YOU_HOLE = (30, 76, 1860, 144)
HARNESS_HOLE = (30, 234, 620, 740)
MEMORY_HOLE = (630, 234, 670, 740)
OVERSEER_HOLE = (1390, 234, 500, 740)
LEDGER = (646, 454, 638, 428)
READERS_HOLE = (30, 980, 1860, 100)
ALL_BANDS = ["b-you", "b-harness", "b-memory", "b-overseer", "b-readers"]

# Each cut is a list of scenes and captions. A band scene: the band that lights, when the camera starts to move (t0),
# when the band lights (at), when it ends, the camera's stops (time, rectangle) and the part left in the light. A ledger
# scene: the camera pushes in while the caption says why the ledger is a graph, then who still holds a replaced rule
# lights in amber (stale: the Importer and the Proposer), then the path from the passing check back to your sentence
# (trace). An "all" scene lights every band in turn at full view. The end scene returns to the whole picture.
WHY_GRAPH = "<b>Markdown keeps the words.</b> The graph keeps who got them."
CUTS = {
    "standalone": {
        "dir": "arch-v2", "comp": "arch2", "duration": 33.2,
        "scenes": [
            {"kind": "band", "band": "b-you", "t0": 2.6, "at": 2.9, "end": 6.2, "hole": YOU_HOLE,
             "cams": [(2.6, (40, 84, 1180, 128)), (4.5, (700, 84, 1180, 128))]},
            {"kind": "band", "band": "b-harness", "t0": 6.2, "at": 6.8, "end": 9.0, "hole": HARNESS_HOLE,
             "cams": [(6.2, (30, 234, 620, 560))]},
            {"kind": "band", "band": "b-memory", "t0": 9.0, "at": 9.6, "end": 12.6, "hole": MEMORY_HOLE,
             "cams": [(9.0, MEMORY_HOLE)]},
            {"kind": "band", "band": "b-overseer", "t0": 12.6, "at": 13.2, "end": 15.9, "hole": OVERSEER_HOLE,
             "cams": [(12.6, (1390, 234, 500, 580))]},
            {"kind": "ledger", "t0": 15.9, "stale": 20.5, "trace": 23.0, "end": 25.9, "hole": LEDGER, "cam": LEDGER},
            {"kind": "band", "band": "b-readers", "t0": 25.9, "at": 26.5, "end": 29.7, "hole": READERS_HOLE,
             "cams": [(25.9, (30, 980, 1080, 100)), (27.9, (820, 980, 1070, 100))]},
            {"kind": "end", "t0": 29.7},
        ],
        "captions": [
            (0.0, 2.6, "What Constellate is meant to be"),
            (2.9, 3.3, "<b>No agent can approve.</b> Your sentence becomes the rule."),
            (6.8, 2.2, "<b>Today it drives</b> Claude Code."),
            (9.6, 3.0, "<b>One writer.</b> One ledger per workspace, in Relate."),
            (13.2, 2.7, "<b>The Overseer</b> acts only with your permission."),
            (16.5, 3.6, WHY_GRAPH),
            (20.2, 2.8, "<b>Who still holds</b> the replaced rule?"),
            (23.0, 3.0, "<b>A passing check</b> leads back to your sentence."),
            (26.5, 3.2, "<b>Without the app:</b> Relate in a browser tab."),
            (30.3, 2.9, "<b>Solid:</b> works today. <b>Dashed:</b> not yet."),
        ],
    },
    "short": {
        "dir": "arch-v2-short", "comp": "arch2s", "duration": 15.2,
        "scenes": [
            {"kind": "all", "at": 2.4, "step": 0.3, "end": 5.2},
            {"kind": "ledger", "t0": 5.0, "stale": 9.5, "trace": 12.0, "end": 15.2, "hole": LEDGER, "cam": LEDGER},
        ],
        "captions": [
            (0.0, 2.4, "What Constellate is meant to be"),
            (2.5, 2.5, "<b>Lit:</b> what works today."),
            (5.5, 3.6, WHY_GRAPH),
            (9.2, 2.6, "<b>Who still holds</b> the replaced rule?"),
            (12.0, 3.2, "<b>A passing check</b> leads back to your sentence."),
        ],
    },
}
TRACE_TIME = 1.8     # seconds the path takes to light, from the check to your sentence


def captions_of(cut: dict) -> list[dict]:
    return [{"id": f"cap-{i}", "start": s, "duration": d, "text": t} for i, (s, d, t) in enumerate(cut["captions"])]


def film_html(cut: dict, body: str, over: str, top: str, faces: str) -> str:
    comp, duration = cut["comp"], cut["duration"]
    particles = "\n".join(
        f'<path id="ph-{p["id"][2:]}" class="pt {p["band"]}" d="{p["d"]}" fill="none" stroke="{GROUND}"'
        f' stroke-width="{BEAD + 4:g}" stroke-linecap="round" stroke-dasharray="{p["bead"]:g} {p["spacing"]:g}" opacity="0"/>\n'
        f'<path id="p-{p["id"][2:]}" class="pt {p["band"]}" d="{p["d"]}" fill="none"'
        f' stroke="{TEXT if p["colour"] == TEXT2 else p["colour"]}" stroke-width="{BEAD:g}" stroke-linecap="round"'
        f' stroke-dasharray="{p["bead"]:g} {p["spacing"]:g}" opacity="0"/>' for p in PARTICLES)
    captions = captions_of(cut)
    caption_divs = "\n".join(
        f'    <div id="{c["id"]}" class="clip cap" data-start="{c["start"]:g}" data-duration="{c["duration"]:g}" data-track-index="3">'
        f'<span class="s">{c["text"]}</span></div>' for c in captions)
    scenes = []
    for s in cut["scenes"]:
        s = dict(s)
        if "cams" in s:
            s["cams"] = [[t, focus(*rect)] for t, rect in s["cams"]]
        if "cam" in s:
            s["cam"] = focus(*s["cam"])
        if "hole" in s:
            s["hole"] = list(s["hole"])
        scenes.append(s)
    trace = {"length": path_length(TRACE_D), "stops": TRACE_STOPS}
    flows = [{"id": p["id"][2:], "band": p["band"], "spacing": p["spacing"], "speed": p["speed"], "start": p["start"]}
             for p in PARTICLES]
    room = caption_room()
    return f"""<template>
  <style>
    {faces}
    #root {{ position: absolute; inset: 0; background: {GROUND}; font-family: '{SANS}', sans-serif; }}
    #{comp}-draw {{ position: absolute; inset: 0; overflow: hidden; }}
    #{comp}-cam {{ position: absolute; left: 0; top: 0; width: 1920px; height: 1080px; }}
    #{comp}-cam svg {{ position: absolute; left: 0; top: 0; width: 1920px; height: 1080px; }}
    #{comp}-top {{ position: absolute; left: 0; top: 0; width: 1920px; height: {TOP_H}px; }}
    {STYLE}
    .cap {{ position: absolute; left: 40px; top: {CAPTION_TOP}px; width: {room:.0f}px; height: {TOP_H - CAPTION_TOP}px; display: flex;
      align-items: center; font-family: '{SANS}', sans-serif; font-size: {CAPTION_SIZE}px; font-weight: 400; line-height: 1.2;
      color: {TEXT2}; white-space: nowrap; }}
    .cap b {{ font-weight: 600; color: {TEXT}; }}
  </style>
  <div id="root" data-composition-id="{comp}" data-width="1920" data-height="1080">
    <div id="{comp}-draw" class="clip" data-start="0" data-duration="{duration:g}" data-track-index="1" data-layout-ignore>
      <div id="{comp}-cam">
        <svg id="{comp}-svg" viewBox="0 0 1920 1080" xmlns="http://www.w3.org/2000/svg">
{DEFS}
<defs><filter id="feather" x="-0.5" y="-0.5" width="2" height="2"><feGaussianBlur stdDeviation="24"/></filter></defs>
{body}
<g id="particles">
{particles}
</g>
{over}
<mask id="spot" maskUnits="userSpaceOnUse" x="-4000" y="-4000" width="12000" height="12000">
  <rect x="-4000" y="-4000" width="12000" height="12000" fill="white"/>
  <rect id="spot-hole" x="0" y="0" width="1920" height="1080" rx="18" fill="black" filter="url(#feather)"/>
</mask>
<rect id="spot-shade" x="-4000" y="-4000" width="12000" height="12000" fill="{GROUND}" opacity="0" mask="url(#spot)"/>
        </svg>
      </div>
      <svg id="{comp}-top" viewBox="0 0 1920 {TOP_H}" xmlns="http://www.w3.org/2000/svg">
{DEFS.replace('id="ah-', 'id="top-ah-')}
<rect width="1920" height="{TOP_H}" fill="{GROUND}"/>
{top.replace('url(#ah-', 'url(#top-ah-')}
      </svg>
    </div>
{caption_divs}
  </div>
  <script>
    // What Constellate is meant to be, then what works today. Built by docs/images/architecture/build_architecture.py
    // from the same layout as docs/images/architecture/architecture.svg. No randomness: every frame is a function of time.
    const tl = gsap.timeline({{ paused: true }});
    const DIM = {DIM}, HALF = {HALF}, LIGHT = {LIGHT}, CAM = {CAM}, END = {duration:g}, SHADE = {SHADE}, SHADE_MOVING = {SHADE_MOVING};
    const scenes = {json.dumps(scenes)};
    const trace = {json.dumps(trace)};
    const flows = {json.dumps(flows)};
    const bands = {json.dumps(ALL_BANDS)};
    const ease = "power2.inOut";
    // Every part of a selector list is scoped to the drawing: the key above it never dims.
    const all = (sel) => Array.from(document.querySelectorAll(sel.split(",").map((s) => "#{comp}-svg " + s.trim()).join(", ")));
    const init = (targets, vars) => {{ if (targets.length) gsap.set(targets, vars); }};
    const to = (targets, vars, at) => {{ if (targets.length) tl.to(targets, vars, at); }};
    const notTrace = (els) => els.filter((el) => el.id !== "trace");

    // The whole design, dashed and dim, with the key beside it from the first second. What works today starts in the
    // look of what is designed: these are the starting styles; the timeline below changes them.
    gsap.set("#{comp}-cam", {{ transformOrigin: "0 0", x: 0, y: 0, scale: 1 }});
    init(all(".ok > .fr"), {{ fill: "{PANEL}", strokeDasharray: "8 6", strokeOpacity: DIM, stroke: "{TEXT2}" }});
    init(all(".built > .fr"), {{ fill: "{PANEL}", strokeOpacity: DIM }});
    // Dim never applies to words: every word starts in the dim grey at full opacity (4.5:1 or more on its ground).
    init(all("text"), {{ fill: "{TEXT3}" }});
    init(notTrace(all(".ln.ok, .op, .lv.ok rect")), {{ opacity: DIM }});
    init(all(".lv.built rect"), {{ fill: "{PANEL}", strokeOpacity: DIM }});
    init(all(".kp"), {{ fill: "{PANEL}" }});
    init(all(".hx.ok polygon"), {{ strokeOpacity: DIM }});
    init(all(".hx.ok polygon, .ln.ok"), {{ strokeDasharray: "8 6" }});
    init(all(".ov polygon, .ring .rg, .lv.ok rect, .gk, .ge"), {{ strokeDasharray: "5 4" }});
    init(all(".pt"), {{ opacity: 0 }});
    tl.fromTo("#key", {{ opacity: 0 }}, {{ opacity: 1, duration: 0.5, ease: "power1.out" }}, 0.2);
    tl.fromTo(all(".panel"), {{ opacity: 0.35 }}, {{ opacity: 1, duration: 0.9, ease: "power1.out", stagger: 0.12 }}, 0);
    tl.fromTo(all(".nd, .hd, .lb, .ln"), {{ opacity: 0 }}, {{ opacity: (i, el) => el.classList.contains("ln") ? DIM : 1,
      duration: 1.2, ease: "power1.out", stagger: {{ amount: 1.2, from: "start" }} }}, 0.25);

    // What works today lights, band by band: a fill, a thicker frame that settles, and full-strength words. What is built
    // and not yet run takes its fill and its 80 % outline but stays dashed (the stylesheet's dash is never animated).
    function light(band, at) {{
      const inBand = (sel) => all(sel).filter((el) => el.closest("." + band) || el.classList.contains(band));
      to(inBand(".ok > .fr"), {{ fill: "{RAISED}", strokeDasharray: "8 0", strokeOpacity: 1, duration: LIGHT, ease }}, at);
      to(inBand(".ok > .fr.strong"), {{ stroke: "{TEXT}", duration: LIGHT, ease }}, at);
      to(inBand(".ok > .fr"), {{ strokeWidth: (i, el) => el.classList.contains("strong") ? 6 : 4.5, duration: LIGHT * 0.5, ease: "power2.out" }}, at);
      to(inBand(".ok > .fr"), {{ strokeWidth: (i, el) => el.classList.contains("strong") ? 3 : 2, duration: LIGHT * 0.5, ease: "power2.in" }}, at + LIGHT * 0.5);
      to(inBand(".built > .fr"), {{ fill: "{BUILT_FILL}", strokeOpacity: HALF, duration: LIGHT, ease }}, at);
      to(inBand(".lv.built rect"), {{ fill: "{BUILT_FILL}", strokeOpacity: HALF, duration: LIGHT, ease }}, at);
      to(inBand(".kp"), {{ fill: "{RAISED}", duration: LIGHT, ease }}, at);
      to(inBand("text"), {{ fill: (i, el) => el.dataset.lit, duration: LIGHT, ease }}, at);
      to(notTrace(inBand(".op, .lv.ok rect")), {{ opacity: 1, duration: LIGHT, ease }}, at);
      to(inBand(".hx.ok polygon"), {{ strokeOpacity: 1, duration: LIGHT, ease }}, at);
      to(inBand(".hx.ok polygon, .ov polygon, .ring .rg, .lv.ok rect, .gk, .ge"), {{ strokeDasharray: "5 0", duration: LIGHT, ease }}, at);
      to(inBand(".ln.ok"), {{ opacity: 1, strokeDasharray: "8 0", duration: LIGHT, ease }}, at);
    }}
    // Particles run along a band's solid links in their direction while the band is in view, then fade: a stream is an
    // event, not a fixture (Starchart: streams fade within two seconds of the event). Each bead has a ring of the ground.
    function stream(band, from, until, fade = true) {{
      for (const flow of flows.filter((f) => f.band === band)) {{
        const run = until - from, both = "#p-" + flow.id + ", #ph-" + flow.id;
        tl.fromTo(both, {{ opacity: 0 }}, {{ opacity: 1, duration: 0.3, ease: "power1.out", immediateRender: false }}, from);
        tl.fromTo(both, {{ strokeDashoffset: flow.start }}, {{ strokeDashoffset: flow.start - flow.speed * run,
          duration: run, ease: "none", immediateRender: false }}, from);
        if (fade) tl.to(both, {{ opacity: 0, duration: 0.4, ease: "power1.in" }}, until - 0.4);
      }}
    }}
    function camera(cam, at) {{
      tl.to("#{comp}-cam", {{ x: cam.x, y: cam.y, scale: cam.s, duration: CAM, ease }}, at);
    }}
    // The spotlight moves only while the shade is light, so its soft edge never sweeps across words at full shade.
    function spotlight(hole, at, shade = SHADE) {{
      const [x, y, width, height] = hole;
      tl.to("#spot-shade", {{ opacity: SHADE_MOVING, duration: 0.25, ease: "power1.out" }}, at);
      tl.to("#spot-hole", {{ attr: {{ x, y, width, height }}, duration: CAM, ease }}, at);
      tl.to("#spot-shade", {{ opacity: shade, duration: 0.4, ease: "power1.inOut" }}, at + CAM);
    }}
    // Inside the ledger: who still holds the replaced rule, in amber (work done under a rule since replaced): its
    // marks, its relationships and its words.
    function stale(at) {{
      to(all("#ledger-graph .sw"), {{ fill: "{AMBER}", duration: 0.5, ease }}, at);
      to(all("#ledger-graph .stale.ge, #ledger-graph .stale .gk"), {{ stroke: "{AMBER}", strokeWidth: 3, duration: 0.5, ease }}, at);
    }}
    // Then the path from a passing check back to your sentence lights, as the app lights it.
    function lightTrace(at) {{
      tl.set("#trace", {{ strokeDasharray: trace.length, strokeDashoffset: trace.length }}, at - 0.01);
      tl.to("#trace", {{ opacity: 0.9, duration: 0.3, ease: "power1.out" }}, at);
      tl.to("#trace", {{ strokeDashoffset: 0, duration: {TRACE_TIME}, ease: "none" }}, at);
      for (const [id, along] of trace.stops) {{
        const t = at + {TRACE_TIME} * along / trace.length;
        to(all("#" + id + " .gk, #" + id + " .rg"), {{ stroke: "{TEXT}", strokeWidth: 3.5, duration: 0.25, ease: "power2.out" }}, t);
        to(all("#" + id + " .hx polygon"), {{ strokeWidth: 4, duration: 0.25, ease: "power2.out" }}, t);
      }}
    }}

    for (const s of scenes) {{
      if (s.kind === "band") {{
        for (const [t, cam] of s.cams) camera(cam, t);
        spotlight(s.hole, s.t0);
        light(s.band, s.at);
        stream(s.band, s.at + LIGHT * 0.5, s.end);
      }} else if (s.kind === "all") {{
        bands.forEach((b, i) => light(b, s.at + i * s.step));
        bands.forEach((b, i) => stream(b, s.at + i * s.step + LIGHT * 0.5, s.end));
      }} else if (s.kind === "ledger") {{
        camera(s.cam, s.t0);
        spotlight(s.hole, s.t0);
        stale(s.stale);
        lightTrace(s.trace);
      }} else if (s.kind === "end") {{
        // Back to the whole picture with its titles only, so that it reads at a distance; the PNG keeps every word.
        camera({{ s: 1, x: 0, y: 0 }}, s.t0);
        tl.to("#spot-shade", {{ opacity: 0, duration: CAM, ease }}, s.t0);
        tl.to("#spot-hole", {{ attr: {{ x: 0, y: 0, width: 1920, height: 1080 }}, duration: CAM, ease }}, s.t0);
        tl.to("#trace", {{ opacity: 0, duration: 0.6, ease: "power1.in" }}, s.t0);
        to(all("#ledger-graph .sw"), {{ fill: (i, el) => el.dataset.lit, duration: 0.6, ease }}, s.t0);
        to(all("#ledger-graph .stale.ge, #ledger-graph .gk").filter((el) => !el.closest("#g-approval") && !el.closest("#g1-revision")),
          {{ stroke: "{TEXT2}", strokeWidth: 2, duration: 0.6, ease }}, s.t0);
        to(all("#g1-revision .gk"), {{ stroke: "{TEXT3}", strokeWidth: 2, duration: 0.6, ease }}, s.t0);
        to(all("#ledger-graph .rg"), {{ strokeWidth: 2.5, duration: 0.6, ease }}, s.t0);
        to(all("#ledger-graph .hx polygon"), {{ strokeWidth: 2.5, duration: 0.6, ease }}, s.t0);
        // Titles only: the names of the parts, their status words, the words that come from you and the lines marked
        // "keep" (the mind host is the ledger's only writer, with parameterized Cypher; the Overseer acts only with your
        // permission) stay; other sentences, the ledger's words and the grey link words leave.
        const quiet = (el) => !el.classList.contains("keep") && (el.classList.contains("ts") || el.classList.contains("tm") ||
          el.closest("#ledger-graph") || (el.classList.contains("ll") && el.dataset.lit !== "{TEXT}") ||
          (el.classList.contains("tg") && el.closest(".hd")));
        to(all("text").filter(quiet), {{ opacity: 0, duration: 0.6, ease }}, s.t0 + 0.3);
        // A knocked-out patch leaves with its words, so that no solid link is left with a gap ("not observed").
        const patches = all(".lb").filter((g) => Array.from(g.querySelectorAll("text")).every(quiet))
          .flatMap((g) => Array.from(g.querySelectorAll(".lp")));
        to(patches.concat(all("#ledger-graph .kp")), {{ opacity: 0, duration: 0.6, ease }}, s.t0 + 0.3);
        // What stays in a box moves to its middle, so no title sits pinned to the top of an empty frame.
        to(all("[data-end-dy]"), {{ y: (i, el) => parseFloat(el.dataset.endDy), duration: 0.8, ease }}, s.t0 + 0.6);
        // The streams run once more as the picture returns, then stop: the last {STILL} s are still.
        bands.forEach((b) => stream(b, s.t0 + 0.6, END - {STILL}));
      }}
    }}

    // Captions rise in and leave before the next one.
    for (const cap of document.querySelectorAll("#{comp}-draw ~ .cap")) {{
      const start = parseFloat(cap.dataset.start), length = parseFloat(cap.dataset.duration);
      tl.fromTo(cap.querySelector(".s"), {{ opacity: 0, y: 10 }}, {{ opacity: 1, y: 0, duration: 0.4, ease: "power2.out" }}, start + 0.05);
      if (start + length < END - 0.01) tl.to(cap.querySelector(".s"), {{ opacity: 0, duration: 0.25, ease: "power1.in" }}, start + length - 0.3);
    }}
    window.__timelines["{comp}"] = tl;
  </script>
</template>
"""


FONT_NOTICE = ("<!-- Fonts: subsets of Inter 4.001 (Copyright 2016 The Inter Project Authors, https://github.com/rsms/inter)"
               " and JetBrains Mono 2.304 (Copyright 2020 The JetBrains Mono Project Authors,"
               " https://github.com/JetBrains/JetBrainsMono), embedded below under the SIL Open Font License, Version 1.1"
               " (https://openfontlicense.org). See THIRD-PARTY-NOTICES.md and docs/reuse.md. -->")

DESC = ("Four bands and a strip, drawn in Starchart, a visual notation for coding agents; the key at the top right and "
        "the labels inside the ledger name every mark. You: the desktop app on Windows, its window on macOS and Linux "
        "built, not yet run; the composer, where no agent approves and your sentence becomes the rule; your permission "
        "to the Overseer for one session, Keep going, with Send once, its cap and taking it back, and the Settings for a "
        "workspace or for all built, not yet run. The One Harness: Claude Code sessions started and driven by "
        "Constellate, the recorder and the checks; its words while it works and a chat continued after a restart "
        "built, not yet run; Codex and GitHub Copilot designed, next. Shared memory in Relate: the mind host, the "
        "ledger's only writer, with four MCP tools, writing with parameterized Cypher to relate serve over Bolt on "
        "127.0.0.1, Relate 1.0.1; the workspace ledger, a Relate store, with items given at the workspace and personal "
        "levels today, at the task level built, not yet run, across harnesses designed; inside it sessions of the "
        "recorded run: the Importer, whose file failed with 23 of 24 rows and which still holds the replaced revision, "
        "and the Fixer, whose file passed with 24 of 24 and which received revision 2; revision 2 supersedes the "
        "replaced one, one hop in this run, was proposed by the Proposer, supported by the failed check, derived from "
        "your sentence and approved by your approval; the Proposer received the replaced revision too and made no file, "
        "so the query 01-stale-work.cypher returns both the Importer and the Proposer; your personal store, which the "
        "app writes and the mind host copies in; .mind/, approved rules in Relate's Markdown format, in Git. The "
        "Overseer: notices a replaced rule and keeps a session on your plan; finer permissions, budgets and hand-over, "
        "and an Overseer backed by a model designed, next. Read it without the app, with Relate's own tools on the "
        "stores in Git or their exports: .rl stores in Git, a browser tab on Relate's WebAssembly build filled from "
        "exports, your own agent on Relate's own MCP server, and one line in a terminal. Solid: works today. Dashed: "
        "built, not yet run. Dashed and dim: designed, next. See docs/architecture.md.")


def index_html(cut: dict) -> str:
    comp, duration = cut["comp"], f'{cut["duration"]:g}'
    return f"""<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=1920, height=1080" />
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>
      * {{ margin: 0; padding: 0; box-sizing: border-box; }}
      html, body {{ margin: 0; width: 1920px; height: 1080px; overflow: hidden; background: {GROUND}; }}
      #root {{ position: relative; width: 100%; height: 100%; }}
      #{comp} {{ position: absolute; inset: 0; }}
    </style>
  </head>
  <body>
    <!-- The architecture, as it is meant to be and as it is today, for the video, no sound ({cut["dir"]}). The same
         drawing as docs/images/architecture/architecture.svg; both are built by build_architecture.py there. -->
    <div id="root" data-composition-id="main" data-start="0" data-duration="{duration}" data-width="1920" data-height="1080">
      <div id="{comp}" data-composition-id="{comp}" data-composition-src="compositions/{comp}.html"
           data-start="0" data-duration="{duration}" data-track-index="1" data-track-kind="graphics"
           data-width="1920" data-height="1080"></div>
    </div>
    <script>
      window.__timelines["main"] = gsap.timeline({{ paused: true }});
    </script>
  </body>
</html>
"""


PROJECT = """{
  "$schema": "https://hyperframes.heygen.com/schema/hyperframes.json",
  "registry": "https://raw.githubusercontent.com/heygen-com/hyperframes/main/registry",
  "paths": { "blocks": "compositions", "components": "compositions/components", "assets": "assets" },
  "media": { "autoProxy": true },
  "authoringSkill": "hyperframes"
}
"""


def package_json(name: str) -> str:
    return f"""{{
  "name": "{name}",
  "private": true,
  "type": "module",
  "scripts": {{
    "check": "npx --yes hyperframes@0.9.9 check",
    "render": "npx --yes hyperframes@0.9.9 render"
  }}
}}
"""


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--fonts", default="D:/Constellate/video/fonts", help="folder with inter-latin-400/600-normal.woff2")
    parser.add_argument("--chrome", help="a Chrome or Chromium binary, to render architecture.png headlessly")
    args = parser.parse_args()
    FONTS["sans400"] = Metrics(os.path.join(args.fonts, "inter-latin-400-normal.woff2"))
    FONTS["sans600"] = Metrics(os.path.join(args.fonts, "inter-latin-600-normal.woff2"))
    FONTS["mono"] = Metrics(MONO)

    # The document's picture.
    body = draw(film=False) + "\n" + overlay()
    verify()
    top = "\n".join(TOP)
    faces, _ = font_faces(used_chars(top + body, []), args.fonts, embed=True)
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1920 1080" width="1920" height="1080" role="img"'
           f' aria-labelledby="arch-title arch-desc">\n'
           f'<title id="arch-title">Constellate: the architecture, what it is meant to be and what works today</title>\n'
           f'<desc id="arch-desc">{html.escape(DESC, quote=False)}</desc>\n'
           f'{FONT_NOTICE}\n<style>\n  {faces}\n{STYLE}</style>\n{DEFS}\n'
           f'<rect width="1920" height="1080" fill="{GROUND}"/>\n{top}\n{body}\n</svg>\n')
    out = os.path.join(HERE, "architecture.svg")
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write(svg)
    print(f"wrote {out} ({len(svg) // 1024} KB)")
    statuses = list(STATUS_ROWS)

    # The film's drawing: the same layout without the title, which the captions replace; the title row stays still
    # above the camera. One drawing, two cuts.
    film_body = draw(film=True)
    film_overlay = overlay()
    verify()
    film_top = "\n".join(TOP)
    for name, cut in CUTS.items():
        captions = captions_of(cut)
        verify_captions(captions)
        folder = os.path.join(INTRO, cut["dir"])
        faces, files = font_faces(used_chars(film_top + film_body + film_overlay, captions), args.fonts, embed=False)
        os.makedirs(os.path.join(folder, "compositions"), exist_ok=True)
        os.makedirs(os.path.join(folder, "assets", "fonts"), exist_ok=True)
        with open(os.path.join(folder, "compositions", f'{cut["comp"]}.html'), "w", encoding="utf-8", newline="\n") as f:
            f.write(film_html(cut, film_body, film_overlay, film_top, faces))
        with open(os.path.join(folder, "index.html"), "w", encoding="utf-8", newline="\n") as f:
            f.write(index_html(cut))
        for font_name, data in files.items():
            with open(os.path.join(folder, "assets", "fonts", font_name), "wb") as f:
                f.write(data)
        shutil.copyfile(MARK, os.path.join(folder, "assets", "relate-mark.png"))
        # The SIL Open Font Licence travels with the font subsets (THIRD-PARTY-NOTICES.md); the standalone cut holds it.
        licence = os.path.join(INTRO, "arch-v2", "assets", "fonts", "OFL.txt")
        if os.path.abspath(os.path.join(folder, "assets", "fonts", "OFL.txt")) != os.path.abspath(licence):
            shutil.copyfile(licence, os.path.join(folder, "assets", "fonts", "OFL.txt"))
        project = {"hyperframes.json": PROJECT, "package.json": package_json(cut["dir"]), ".gitignore": ".hyperframes/\nrenders/\n"}
        for file_name, text in project.items():
            with open(os.path.join(folder, file_name), "w", encoding="utf-8", newline="\n") as f:
                f.write(text)
        print(f"wrote {folder} ({name}, {cut['duration']:g} s)")

    for row in contrast_report():
        print("contrast", row)
    print("caption room", f"{caption_room():.0f} px;", "key rows", [(y, round(x)) for y, x in KEY_ROWS])
    print("components and links:", ", ".join(f"{i}={s}" for i, s, _ in statuses))
    for name, cut in CUTS.items():
        for s in cut["scenes"]:
            cams = s.get("cams") or ([(s["t0"], s["cam"])] if "cam" in s else [])
            for t, rect in cams:
                print("camera", name, s.get("band", s["kind"]), t, focus(*rect))

    if args.chrome:
        png = os.path.join(HERE, "architecture.png")
        with tempfile.TemporaryDirectory() as profile:
            subprocess.run([args.chrome, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={profile}",
                            "--no-first-run", "--window-size=1920,1080", "--force-device-scale-factor=1",
                            f"--screenshot={png}", "file:///" + out.replace("\\", "/")], check=True,
                           stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=120)
        print(f"wrote {png}")


if __name__ == "__main__":
    main()
