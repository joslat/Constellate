"""Builds the architecture picture of Constellate and its film version from one hand-placed layout.

    python docs/images/architecture/build_architecture.py [--fonts D:/Constellate/video/fonts] [--chrome <chrome.exe>]

Writes, from the coordinates and words below (nothing is generated from data):

* docs/images/architecture/architecture.svg  1920 by 1080, with subsets of Inter and JetBrains Mono (SIL Open Font
  Licence 1.1) and the Relate mark embedded, so it reads the same in a browser, on GitHub and in a video editor.
* docs/images/brand/intro/arch-v2/            the HyperFrames composition: the same drawing, which first shows the whole
  design dashed and dim, then pushes in on each band as what works today lights, then lights the path in the ledger from
  a passing check back to your sentence, and ends on the whole picture (24.5 s, no sound).
* docs/images/architecture/architecture.png  only with --chrome: a headless screenshot of the SVG.

The drawing is in Starchart, a visual notation for coding agents (docs/design/agentic-workspace-visual-language.md and
docs/design/graph-visual-language.md); its key, at the top right, names every mark the picture uses. Status, as in
docs/architecture.md: "ok" is built and verified (solid, full strength), "built" is built and not yet run where it
matters (dashed, about 80 %, tagged "built, not yet run"), "next" is designed and not built (dashed and dim, 38 %, tagged
"next"). Dim never applies to words: dim text, the harness monograms among it, is drawn in TEXT3 at full opacity. In the
film each link lights with the later of the two bands it joins, so nothing solid runs into a part still drawn as
designed; "built" parts stay dashed when their band lights. The script fails when a line of text, or a caption of the
film, does not fit its place, when two lines of text overlap, or when text falls under the 4.5:1 contrast of WCAG AA on
its background.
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
FILM = os.path.join(REPO, "docs", "images", "brand", "intro", "arch-v2")
MARK = os.path.join(REPO, "src", "Constellate.App", "Assets", "RelateMark.png")
MONO = os.path.join(REPO, "src", "Constellate.App", "Assets", "Fonts", "JetBrainsMono-Regular.ttf")

# The Night chart tokens (src/Constellate.App/NightChart.axaml) and the harness hues (HarnessPresentation.cs).
GROUND, PANEL, RAISED, BUILT_FILL = "#0f1626", "#141d33", "#1a2642", "#172038"
LINE, STRONG = "#27324d", "#7380a2"
TEXT, TEXT2, TEXT3 = "#f0efec", "#c3c2b7", "#9299ab"
CC, CX, CP, OVERSEER = "#d95926", "#199e70", "#398ff1", "#a28bf5"
GOOD = "#0ca30c"   # the state colour for a passing check (graph-visual-language.md, "State")
DIM, HALF = 0.38, 0.8
SANS, MONOF = "Constellate Inter", "Constellate Mono"
# The visual language is Starchart (the owner's name for it, 7 December 2026).
KICKER = "CONSTELLATE · 7 DECEMBER 2026 · IN STARCHART, A VISUAL NOTATION FOR CODING AGENTS"
TITLE = "What it is meant to be, and what works today"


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

def _lum(hex_colour: str) -> float:
    rgb = [int(hex_colour[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    lin = [c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4 for c in rgb]
    return 0.2126 * lin[0] + 0.7152 * lin[1] + 0.0722 * lin[2]


def contrast(a: str, b: str) -> float:
    la, lb = sorted((_lum(a), _lum(b)), reverse=True)
    return (la + 0.05) / (lb + 0.05)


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
        if self.weight != 400:
            attrs.append(f'font-weight="{self.weight}"')
        if self.anchor != "start":
            attrs.append(f'text-anchor="{self.anchor}"')
        if self.spacing:
            attrs.append(f'letter-spacing="{self.spacing:g}"')
        return f'<text {" ".join(attrs)}>{html.escape(self.s, quote=False)}</text>'


ELEMENTS: list[str] = []
TOP: list[str] = []                                      # the title row: the kicker, the title and the key
CHECKS: list[tuple[str, Text, float, float, str]] = []   # (where, text, left, right, background)
PARTICLES: list[dict] = []                               # solid links that carry particles in the film
STATUS_ROWS: list[tuple[str, str, str]] = []             # (id, status, band) for the film and the self-check
KEY_LEFT = [0.0]                                         # where the key starts; the film's captions stay left of it


def box(id_: str, status: str, band: str, x: float, y: float, w: float, h: float, texts: list[Text],
        marks: str = "", strong: bool = False, pad: float = 18, background: str | None = None, tag: str | None = None,
        tag_y: float | None = None) -> None:
    """A component: a rounded box, its marks and its words. Every line must fit inside the box. A tag, right-aligned on
    the first line, says the status in words: "built, not yet run" or "next"."""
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
                 where: str = "monogram", width: float = 3.5) -> str:
    """A harness's hexagon and monogram. Dim is the outline's (stroke-opacity), never the monogram's: a dim monogram is
    TEXT3 at full opacity on the hexagon's opaque ground. In the film every monogram starts dim, so it is checked so too."""
    dash = '' if status == "ok" else f' stroke-dasharray="6 5" stroke-opacity="{DIM}"'
    fill = TEXT if status == "ok" else TEXT3
    mono = Text(cx, cy + 5.5, monogram, 16, fill=fill, mono=True, anchor="middle", cls="mg")
    CHECKS.append((f"{where} {monogram}", mono, cx - r, cx + r, GROUND))
    if film and status == "ok":
        CHECKS.append((f"{where} {monogram}, dim in the film's opening",
                       Text(cx, cy + 5.5, monogram, 16, fill=TEXT3, mono=True, anchor="middle"), cx - r, cx + r, GROUND))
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


def relate_mark(x: float, y: float, size: float, film: bool) -> str:
    href = "assets/relate-mark.png" if film else "data:image/png;base64," + base64.b64encode(open(MARK, "rb").read()).decode()
    return f'<image class="mark op" href="{href}" x="{x:g}" y="{y:g}" width="{size:g}" height="{size:g}"/>'


def link(id_: str, status: str, band: str, d: str, colour: str, particles: bool = True, width: float = 2.5,
         arrow: bool = True, spacing: float | None = None, bead: float | None = None) -> None:
    """A link, drawn in the direction of what flows. In the film it lights with `band`: the later of its two ends."""
    marker = {TEXT: "ah-text", TEXT2: "ah-grey", CC: "ah-cc", OVERSEER: "ah-violet"}[colour]
    dash = '' if status == "ok" else ' stroke-dasharray="8 6"'
    head = f' marker-end="url(#{marker})"' if arrow else ''
    ELEMENTS.append(f'<path id="{id_}" class="ln {status} {band}" d="{d}" fill="none" stroke="{colour}" stroke-width="{width:g}"'
                    f' stroke-linejoin="round" stroke-linecap="round"{head}{dash}/>')
    STATUS_ROWS.append((id_, status, band))
    if status == "ok" and particles:
        PARTICLES.append({"id": id_, "d": d, "colour": colour, "band": band, "length": path_length(d),
                          "spacing": spacing or SPACING, "bead": bead or 0.1})


def path_length(d: str) -> float:
    """Length of a path made of M, H, V and L commands with absolute coordinates."""
    tokens = d.replace(",", " ").split()
    x = y = 0.0
    total = 0.0
    i = 0
    while i < len(tokens):
        cmd = tokens[i]
        if cmd == "M":
            x, y = float(tokens[i + 1]), float(tokens[i + 2]); i += 3
        elif cmd == "L":
            nx, ny = float(tokens[i + 1]), float(tokens[i + 2]); total += math.hypot(nx - x, ny - y); x, y = nx, ny; i += 3
        elif cmd == "H":
            nx = float(tokens[i + 1]); total += abs(nx - x); x = nx; i += 2
        elif cmd == "V":
            ny = float(tokens[i + 1]); total += abs(ny - y); y = ny; i += 2
        else:
            raise SystemExit(f"unsupported path command {cmd} in {d}")
    return total


def label(id_: str, band: str, texts: list[Text], background: str = GROUND, status: str = "ok",
          knockout: bool = False) -> None:
    """Words on a link. With knockout, a patch of the ground sits behind them, so the link passes under the words."""
    patch = ""
    if knockout:
        left = min(t.bounds()[0] for t in texts) - 10
        right = max(t.bounds()[1] for t in texts) + 10
        top = min(t.vbounds()[0] for t in texts) - 4
        bottom = max(t.vbounds()[1] for t in texts) + 4
        patch = f'<rect x="{left:.0f}" y="{top:.0f}" width="{right - left:.0f}" height="{bottom - top:.0f}" fill="{background}"/>'
    ELEMENTS.append(f'<g id="{id_}" class="lb {status} {band}">' + patch + "".join(t.svg() for t in texts) + "</g>")
    for t in texts:
        CHECKS.append((id_, t, -1e9, 1e9, background))


def band(id_: str, x: float, y: float, w: float, h: float, cls: str) -> None:
    ELEMENTS.append(f'<rect id="{id_}" class="panel {cls}" x="{x:g}" y="{y:g}" width="{w:g}" height="{h:g}" rx="14"'
                    f' fill="{PANEL}" stroke="{LINE}" stroke-width="1.5"/>')


def heading(id_: str, cls: str, x: float, title: str, sub: str, right: float, mark: str = "") -> Text:
    """A band's title, at 30 px, above every box title, and the line under it."""
    t1 = Text(x, 308, title, 30, 600, TEXT, cls="tt")
    t2 = Text(x, 334, sub, 17, fill=TEXT3, cls="tg")
    ELEMENTS.append(f'<g id="{id_}" class="hd ok {cls}">{t1.svg()}{t2.svg()}{mark}</g>')
    for t in (t1, t2):
        CHECKS.append((id_, t, x - 1, right, PANEL))
    return t1


# ---------------------------------------------------------------- the key

def key(film: bool) -> None:
    """The key, top right: the three states, every mark and every colour of link the picture uses."""
    T = Text
    icon = 34
    rows: list[tuple[float, list[tuple[str, float, Text]]]] = []

    def state(kind: str):
        def draw(x: float, y: float) -> str:
            base = f'x="{x:g}" y="{y - 14:g}" width="{icon}" height="18" rx="4" stroke="{TEXT2}" stroke-width="2"'
            if kind == "ok":
                return f'<rect {base} fill="{RAISED}"/>'
            if kind == "built":
                return f'<rect {base} fill="{BUILT_FILL}" stroke-dasharray="7 5" stroke-opacity="{HALF}"/>'
            return f'<rect {base} fill="{PANEL}" stroke-dasharray="7 5" stroke-opacity="{DIM}"/>'
        return draw

    def hexm(hue: str, mono: str):
        return lambda x, y: harness_mark(x + 15, y - 6, hue, mono, "ok", film=False, r=15, where="key", width=2.5)

    def arrow(colour: str):
        marker = {TEXT: "ah-text", TEXT2: "ah-grey", CC: "ah-cc", OVERSEER: "ah-violet"}[colour]
        return lambda x, y: (f'<path d="M {x:g} {y - 6:g} H {x + 30:g}" stroke="{colour}" stroke-width="2.5" fill="none"'
                             f' stroke-linecap="round" marker-end="url(#{marker})"/>')

    rows.append((30, [
        ("works today", icon, state("ok"), TEXT),
        ("built, not yet run", icon, state("built"), TEXT2),
        ("designed, next", icon, state("next"), TEXT3)]))
    rows.append((58, [
        ("you", 22, lambda x, y: you_mark(x + 11, y - 6, 8.5, cls="ring", width=3), TEXT2),
        ("Claude Code", 30, hexm(CC, "CC"), TEXT2),
        ("Codex", 30, hexm(CX, "CX"), TEXT2),
        ("Copilot", 30, hexm(CP, "CP"), TEXT2),
        ("the Overseer", 30, lambda x, y: overseer_mark(x + 15, y - 6, 14, cls="ov"), TEXT2),
        ("a Relate store", 24, lambda x, y: relate_mark(x, y - 18, 24, film), TEXT2)]))
    rows.append((86, [
        ("from you", 36, arrow(TEXT), TEXT2),
        ("observed", 36, arrow(CC), TEXT2),
        ("rule words, reads, writes", 36, arrow(TEXT2), TEXT2),
        ("the Overseer's follow-ups", 36, arrow(OVERSEER), TEXT2)]))

    def row_width(items) -> float:
        return sum(w + 8 + text_width(words, 17, 400, False) for words, w, _, _ in items) + 22 * (len(items) - 1)

    x0 = 1880 - max(row_width(items) for _, items in rows)
    KEY_LEFT[0] = x0
    parts = ['<g id="key">']
    for y, items in rows:
        x = x0
        for words, w, draw_icon, fill in items:
            parts.append(draw_icon(x, y))
            t = T(x + w + 8, y, words, 17, fill=fill, cls="tk")
            parts.append(t.svg())
            CHECKS.append(("key", t, x0 - 1, 1881, GROUND))
            x = t.bounds()[1] + 22
    parts.append("</g>")
    TOP.append("".join(parts))


def top_row(film: bool) -> None:
    """The kicker, the title (not in the film, whose captions take its place) and the key."""
    TOP.clear()
    kicker = Text(40, 40, KICKER, 17, fill=TEXT3, mono=True, cls="tg", spacing=1.5)
    TOP.append(f'<g id="kicker">{kicker.svg()}</g>')
    key(film)
    CHECKS.append(("kicker", kicker, 39, KEY_LEFT[0] - 40, GROUND))
    if not film:
        title = Text(40, 84, TITLE, 32, 600, TEXT, cls="tt")
        TOP.append(f'<g id="title">{title.svg()}</g>')
        CHECKS.append(("title", title, 39, KEY_LEFT[0] - 40, GROUND))


# ---------------------------------------------------------------- the ledger's own graph

# The path LedgerStatements.Trace follows, in Starchart's shapes (graph-visual-language.md: a square is an event, a circle
# a thing, a hexagon an actor, a diamond a judgment; you are the ring with a dot). Row one runs left to right, row two
# right to left; the replaced revision hangs under the revision that supersedes it.
GA, GB, GC = 736, 960, 1180        # the three columns
R1, R2, R3 = 624, 704, 772         # the three rows
TRACE_D = f"M {GA} {R1} H {GC} V {R2} H {GA}"
TRACE_STOPS = [("g-check", 0), ("g-artifact", GB - GA), ("g-session", GC - GA), ("g-packet", GC - GA + R2 - R1),
               ("g-revision", GC - GA + R2 - R1 + GC - GB), ("g-sentence", 2 * (GC - GA) + R2 - R1)]


def ledger_graph(film: bool) -> str:
    T = Text
    out: list[str] = []
    texts: list[Text] = []
    if film:
        out.append(f'<path id="trace" d="{TRACE_D}" fill="none" stroke="{TEXT}" stroke-width="6" stroke-linecap="round"'
                   f' stroke-linejoin="round" opacity="0"/>')

    def edge(d: str, words: str, at: tuple[float, float], anchor: str = "middle") -> None:
        out.append(f'<path class="ge op" d="{d}" fill="none" stroke="{TEXT2}" stroke-width="2" marker-end="url(#ah-small)"/>')
        texts.append(T(at[0], at[1], words, 16, fill=TEXT3, mono=True, anchor=anchor, cls="tg"))

    def kind(x: float, y: float, words: str, anchor: str = "middle") -> None:
        texts.append(T(x, y, words, 16, fill=TEXT2, anchor=anchor, cls="ts"))

    edge(f"M {GA + 13} {R1} H {GB - 14}", "CHECKED_AGAINST", ((GA + GB) / 2, R1 + 22))
    edge(f"M {GC - 17} {R1} H {GB + 14}", "PRODUCED", ((GB + GC) / 2, R1 + 22))
    edge(f"M {GC} {R1 + 16} V {R2 - 12}", "RECEIVED", (GC - 12, (R1 + R2) / 2 + 5), anchor="end")
    edge(f"M {GC - 12} {R2} H {GB + 16}", "INCLUDES", ((GB + GC) / 2, R2 - 12))
    edge(f"M {GB - 16} {R2} H {GA + 14}", "DERIVED_FROM", ((GA + GB) / 2, R2 - 12))
    edge(f"M {GB} {R2 + 16} V {R3 - 14}", "SUPERSEDES", (GB + 12, (R2 + R3) / 2 + 5), anchor="start")

    tick = f"M {GA - 6} {R1} L {GA - 1.5} {R1 + 5} L {GA + 6.5} {R1 - 5}"
    out.append(f'<g id="g-check" class="gs op"><rect class="gk" x="{GA - 11}" y="{R1 - 11}" width="22" height="22" rx="3"'
               f' fill="{GROUND}" stroke="{TEXT2}" stroke-width="2"/><path d="{tick}" fill="none" stroke="{GOOD}"'
               f' stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/></g>')
    out.append(f'<g id="g-artifact" class="gs op"><circle class="gk" cx="{GB}" cy="{R1}" r="12" fill="{GROUND}" stroke="{TEXT2}"'
               f' stroke-width="2"/></g>')
    out.append(f'<g id="g-session" class="gs">{harness_mark(GC, R1, CC, "CC", "ok", film, r=17, where="ledger graph", width=2.5)}</g>')
    out.append(f'<g id="g-packet" class="gs op"><rect class="gk" x="{GC - 10}" y="{R2 - 10}" width="20" height="20" rx="3"'
               f' fill="{GROUND}" stroke="{TEXT2}" stroke-width="2"/></g>')
    out.append(f'<g id="g-revision" class="gs op"><polygon class="gk" points="{GB},{R2 - 15} {GB + 15},{R2} {GB},{R2 + 15} {GB - 15},{R2}"'
               f' fill="{GROUND}" stroke="{TEXT2}" stroke-width="2"/></g>')
    out.append(f'<g id="g-sentence" class="gs">{you_mark(GA, R2, 11, width=3)}</g>')
    out.append(f'<g id="g-replaced" class="gs op"><polygon class="gk" points="{GB},{R3 - 13} {GB + 13},{R3} {GB},{R3 + 13} {GB - 13},{R3}"'
               f' fill="{GROUND}" stroke="{TEXT3}" stroke-width="2"/></g>')

    kind(GA, R1 - 20, "Check")
    kind(GB, R1 - 20, "Artifact")
    kind(GC, R1 - 24, "Session")
    kind(GC + 18, R2 + 5, "Packet", anchor="start")
    kind(GB, R2 - 22, "Revision")
    kind(GA, R2 + 30, "your sentence")
    kind(GB + 20, R3 + 5, "Revision, replaced", anchor="start")
    for t in texts:
        out.append(t.svg())
        CHECKS.append(("ledger graph", t, 676 - 1, 1256 + 1, RAISED))
    return f'<g id="ledger-graph" class="gr">{"".join(out)}</g>'


def level_chip(x: float, y: float, words: str, status: str) -> str:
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
    ELEMENTS.clear(); CHECKS.clear(); PARTICLES.clear(); STATUS_ROWS.clear()
    T = Text
    top_row(film)

    # ---- the bands
    band("band-you", 40, 102, 1840, 134, "b-you")
    band("band-harness", 40, 270, 490, 664, "b-harness")
    band("band-memory", 640, 270, 650, 664, "b-memory")
    band("band-overseer", 1400, 270, 480, 664, "b-overseer")
    band("band-readers", 40, 964, 1840, 100, "b-readers")

    # ---- You
    t_you = T(88, 206, "You", 30, 600, TEXT, anchor="middle", cls="tt")
    ELEMENTS.append(f'<g id="you" class="hd ok b-you">{you_mark(88, 150, 16)}{t_you.svg()}</g>')
    CHECKS.append(("you", t_you, 50, 134, PANEL))
    box("app", "ok", "b-you", 140, 112, 550, 116, [
        T(160, 140, "The desktop app", 22, 600, TEXT, cls="tt"),
        T(160, 164, "Workspace, Timeline, Memory and Presence views,", cls="ts"),
        T(160, 186, "the Inspector and the Conversation; on Windows", cls="ts"),
    ])
    chip("app-platforms", "built", "b-you", 156, 196, 518, 26, "Its window on macOS and Linux", "built, not yet run", size=16)
    box("composer", "ok", "b-you", 726, 112, 478, 116, [
        T(746, 140, "The composer: only you approve", 22, 600, TEXT, cls="tt"),
        T(746, 164, "your sentence becomes the rule, word for word;", cls="ts"),
        T(746, 186, "rules, preferences and practices said in the chat", cls="ts"),
        T(746, 208, "are kept only when you approve them", cls="ts"),
    ])
    box("permission", "ok", "b-you", 1386, 112, 478, 116, [
        T(1406, 140, "Your permission to the Overseer", 22, 600, TEXT, cls="tt"),
        T(1406, 163, "for one session: Send, or Keep going", cls="ts"),
    ])
    chip("cap", "built", "b-you", 1402, 172, 446, 24, "A cap, and taking it back", "built, not yet run", size=16)
    chip("settings", "built", "b-you", 1402, 200, 446, 24, "Settings: per workspace, or for all", "built, not yet run", size=16)

    # ---- The One Harness
    heading("head-harness", "b-harness", 60, "The One Harness", "Constellate starts and watches your agents", 510)
    marks = "".join(harness_mark(cx, 394, CC, "CC", "ok", film, r=20) for cx in (96, 140, 184))
    box("sessions", "ok", "b-harness", 64, 350, 450, 88, [
        T(222, 380, "Claude Code", 24, 600, TEXT, cls="tt"),
        T(222, 404, "started and driven by", cls="ts"),
        T(222, 426, "Constellate, with role, model, task", cls="ts"),
    ], marks=marks)
    box("recorder", "ok", "b-harness", 64, 448, 450, 84, [
        T(84, 475, "The recorder", 22, 600, TEXT, cls="tt"),
        T(84, 499, "Claude Code's hooks and its output stream:", cls="ts"),
        T(84, 521, "tool calls, files written, turns", cls="ts"),
    ])
    chip("words", "built", "b-harness", 64, 544, 450, 34, "Its words while it works", "built, not yet run")
    box("checks", "ok", "b-harness", 64, 590, 450, 70, [
        T(84, 618, "Checks", 22, 600, TEXT, cls="tt"),
        T(84, 644, "run on the file a session wrote; no model", cls="ts"),
    ])
    chip("resume", "built", "b-harness", 64, 672, 450, 34, "A chat continued after a restart", "built, not yet run")
    marks = harness_mark(98, 764, CX, "CX", "next", film, r=20) + harness_mark(146, 764, CP, "CP", "next", film, r=20)
    box("harnesses-next", "next", "b-harness", 64, 720, 450, 92, [
        T(184, 752, "Codex · GitHub Copilot", 22, 600, TEXT, cls="tt"),
        T(184, 776, "as live sessions in the loop,", cls="ts"),
        T(184, 798, "after the submission", cls="ts"),
    ], marks=marks, tag="next")

    # ---- Shared memory in Relate
    title = heading("head-memory", "b-memory", 660, "Shared memory in Relate", "Relate is the only database", 1272,
                    mark=relate_mark(1040, 283, 32, film))
    if title.bounds()[1] + 12 > 1040:
        raise SystemExit("the Relate mark runs into the memory band's title")
    box("mindhost", "ok", "b-memory", 656, 350, 618, 126, [
        T(676, 383, "Mind host", 26, 600, TEXT, cls="tt"),
        T(676, 408, "the ledger's only writer, inside the app's process", cls="ts"),
        T(676, 434, "read_decision list_decisions read_evidence propose_revision", 16, mono=True, cls="tm"),
        T(676, 460, "four MCP tools, none of them approves; on this computer only", cls="ts"),
    ])
    chips, x = [], 744.0
    for words, status in (("session", "built"), ("task", "built"), ("workspace", "ok"), ("across harnesses · next", "next")):
        svg, right = level_chip(x, 546, words, status)
        chips.append(svg)
        x = right + 8
    if x - 8 > 1256:
        raise SystemExit("the ledger's level chips leave the box")
    box("ledger", "ok", "b-memory", 656, 500, 618, 342, [
        T(714, 534, "Relate: the workspace ledger", 24, 600, TEXT, cls="tt"),
        T(676, 564.8, "given at", 16, fill=TEXT2, cls="ts"),
        T(676, 812, "One path query: who still holds a replaced rule,", cls="ts"),
        T(676, 834, "what they wrote, which check failed", cls="ts"),
        T(1256, 834, "01-stale-work.cypher", 16, fill=TEXT3, mono=True, anchor="end", cls="tg"),
    ], marks=relate_mark(676, 511, 28, film) + "".join(chips) + ledger_graph(film), strong=True)
    box("personal", "ok", "b-memory", 656, 862, 384, 62, [
        T(676, 886, "Your personal store", 18, 600, TEXT, cls="tt"),
        T(676, 910, "your own Relate store, for every workspace", 16, cls="ts"),
    ])
    box("mind", "ok", "b-memory", 1056, 862, 218, 62, [
        T(1076, 886, ".mind/", 18, mono=True, fill=TEXT, cls="tt"),
        T(1076, 910, "approved rules, in Git", 16, cls="ts"),
    ])

    # ---- The Overseer, on a leash
    heading("head-overseer", "b-overseer", 1420, "The Overseer, on a leash", "in the app; rule-based, no model", 1860)
    box("overseer", "ok", "b-overseer", 1416, 350, 448, 78, [
        T(1500, 383, "Overseer", 24, 600, TEXT, cls="tt"),
        T(1500, 409, "acts only with your permission", cls="ts"),
    ], marks=overseer_mark(1458, 389, 25))
    box("stale", "ok", "b-overseer", 1416, 440, 448, 84, [
        T(1436, 468, "Notices a replaced rule", 22, 600, TEXT, cls="tt"),
        T(1436, 492, "says when a session holds a rule that an", cls="ts"),
        T(1436, 514, "approved one has since replaced", cls="ts"),
    ])
    box("plan", "ok", "b-overseer", 1416, 536, 448, 106, [
        T(1436, 564, "Keeps a session on your plan", 22, 600, TEXT, cls="tt"),
        T(1436, 588, "when it stops with steps open, drafts the", cls="ts"),
        T(1436, 610, "next step with your practices, and asks:", cls="ts"),
        T(1436, 632, "done? simple? where are the tests?", cls="ts"),
    ])
    box("finer", "next", "b-overseer", 1416, 654, 448, 88, [
        T(1436, 682, "Finer permissions", 22, 600, TEXT, cls="tt"),
        T(1436, 706, "ask for the checks, answer \u201cgo on?\u201d,", cls="ts"),
        T(1436, 728, "retry once, start the next session, tell me", cls="ts"),
    ], tag="next")
    chip("budgets", "next", "b-overseer", 1416, 754, 448, 34, "Budgets, and hand-over between harnesses", "next")
    chip("model", "next", "b-overseer", 1416, 798, 448, 34, "An Overseer backed by a model", "next")

    # ---- read without the app: the recorded run's ledger, and the history derived from Git, as files
    t_read = T(92, 990, "Read it without the app", 20, 600, TEXT, cls="tt")
    t_read2 = T(t_read.bounds()[1] + 16, 990, "the recorded run's ledger, and instruction history derived from Git, as single-file Relate stores",
                17, fill=TEXT3, cls="tg")
    ELEMENTS.append(f'<g id="head-readers" class="hd ok b-readers">{relate_mark(58, 970, 26, film)}{t_read.svg()}{t_read2.svg()}</g>')
    CHECKS.append(("head-readers", t_read, 91, 1860, PANEL))
    CHECKS.append(("head-readers", t_read2, 91, 1860, PANEL))
    for id_, x, title_, sub, mono in (
            ("rl", 60, ".rl stores, in Git", "the recorded run's ledger; Git history, derived", False),
            ("browser", 515, "A browser tab", "Relate's WebAssembly build, filled from exports", False),
            ("agent", 970, "Your own agent", "Relate's own MCP server, read-only", False),
            ("terminal", 1425, "One line in a terminal", "relate query --read-only", True)):
        box(id_, "ok", "b-readers", x, 1002, 435, 54, [
            T(x + 18, 1023, title_, 18, 600, TEXT, cls="tt"),
            T(x + 18, 1046, sub, 16, mono=mono, cls="tm" if mono else "ts"),
        ])

    # ---- the links, each in the direction of what flows; each lights with the later of the two bands it joins
    link("l-words", "ok", "b-harness", "M 460 228 V 350", TEXT)
    label("lb-words", "b-harness", [T(472, 256, "your words", 17, fill=TEXT, cls="ll")])
    link("l-approval", "ok", "b-memory", "M 1150 228 V 350", TEXT)
    label("lb-approval", "b-memory", [T(1162, 256, "your approval", 17, fill=TEXT, cls="ll")])
    link("l-permission", "ok", "b-overseer", "M 1820 228 V 350", TEXT)
    label("lb-permission", "b-overseer", [T(1808, 256, "your permission", 17, fill=TEXT, anchor="end", cls="ll")])
    link("l-delivery", "ok", "b-memory", "M 656 366 H 514", TEXT2)
    label("lb-delivery", "b-memory", [T(590, 336, "rule words,", 16, cls="ll", anchor="middle"),
                                      T(590, 354, "as read", 16, cls="ll", anchor="middle")])
    link("l-next-harness", "next", "b-memory", "M 538 366 V 766 H 514", TEXT2, particles=False)
    link("l-observed", "ok", "b-memory", "M 514 464 H 656", CC)
    link("l-checks", "ok", "b-memory", "M 514 625 H 604 V 464", CC, arrow=False)
    label("lb-observed", "b-memory", [T(597, 398, "tool calls,", 16, cls="ll", anchor="middle"),
                                      T(597, 416, "files, turns", 16, cls="ll", anchor="middle"),
                                      T(597, 434, "and checks:", 16, cls="ll", anchor="middle"),
                                      T(597, 452, "observed", 16, cls="ll", anchor="middle")])
    link("l-writer", "ok", "b-memory", "M 800 476 V 500", TEXT2)
    label("lb-writer", "b-memory", [T(812, 493, "one writer, parameterized Cypher", 16, cls="ll")], background=PANEL)
    link("l-personal", "ok", "b-memory", "M 760 862 V 842", TEXT2, particles=False)
    label("lb-personal", "b-memory", [T(772, 857, "copied in by the mind host", 16, cls="ll")], background=PANEL)
    link("l-mind", "ok", "b-memory", "M 1160 842 V 862", TEXT2, particles=False)
    link("l-reads", "ok", "b-overseer", "M 1274 590 H 1416", TEXT2)
    label("lb-reads", "b-overseer", [T(1345, 562, "reads the", 16, cls="ll", anchor="middle"),
                                     T(1345, 580, "ledger", 16, cls="ll", anchor="middle")])
    link("l-follow", "ok", "b-overseer", "M 1864 600 H 1872 V 948 H 52 V 394 H 64", OVERSEER,
         spacing=FOLLOW_SPACING, bead=12)
    label("lb-follow", "b-overseer", [T(960, 954, "the Overseer's follow-ups: recorded, then sent to the session on your behalf",
                                        16, cls="ll", anchor="middle")], knockout=True)
    return "\n".join(ELEMENTS)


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


def used_chars(body: str) -> str:
    words = "".join(html.unescape(m) for m in re.findall(r">([^<>]+)</text>", body))
    film = "".join(re.sub(r"<[^>]+>", "", c["text"]) for c in CAPTIONS)
    return "".join(sorted(set(words + film + " ")))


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
    if problems:
        raise SystemExit("layout check failed:\n  " + "\n  ".join(problems))


def caption_width(text: str) -> float:
    return sum(text_width(html.unescape(bold or plain), 34, 600 if bold else 400, False)
               for bold, plain in re.findall(r"<b>(.*?)</b>|([^<]+)", text))


def verify_captions() -> None:
    """Each caption of the film fits its line, left of the key; bold words in Inter 600, the rest in 400. A caption is
    held for at least 0.5 s and 0.3 s a word (references/motion.md of the HyperFrames skill), about 3 words a second."""
    problems = []
    room = KEY_LEFT[0] - 40 - 40
    for c in CAPTIONS:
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
    return [f"{fg} on {bg}: {contrast(fg, bg):.2f}:1" for fg, bg in pairs]


# ---------------------------------------------------------------- the film

DURATION = 24.5
LIGHT = 1.0          # seconds a band takes to light, ease in and out
CAM = 0.9            # seconds a camera move takes
SPACING = 190        # pixels between particles: single beads, not chains
SPEED = 200          # pixels a second
BEAD = 6.5           # the diameter of a particle
FOLLOW_SPACING = 1400   # the long follow-up loop carries two comets, not a chain
VIEW = (0, 100, 1920, 980)   # the frame under the title row
MAX_ZOOM = 2.2


def focus(x: float, y: float, w: float, h: float) -> dict:
    """The camera that shows the rectangle (x, y, w, h) of the drawing as large as fits under the title row."""
    vx, vy, vw, vh = VIEW
    s = min(MAX_ZOOM, 0.94 * min(vw / w, vh / h))
    tx = vx + vw / 2 - s * (x + w / 2)
    ty = vy + vh / 2 - s * (y + h / 2)
    tx = min(0.0, max(1920 * (1 - s), tx))
    ty = min(0.0, max(1080 * (1 - s), ty))
    return {"s": round(s, 4), "x": round(tx, 1), "y": round(ty, 1)}


# Each scene: the band that lights, when the camera starts to move (t0), when the band lights (at), when the scene ends,
# where the camera goes (None: it stays on the whole picture), the part left in the light, and the caption.
SCENES = [
    {"band": "b-you", "t0": 3.0, "at": 3.3, "end": 6.0, "cam": None, "hole": (32, 94, 1856, 150),
     "cap": "<b>You:</b> only you approve."},
    {"band": "b-harness", "t0": 6.0, "at": 6.6, "end": 9.0, "cam": (30, 240, 620, 704), "hole": (30, 240, 620, 704),
     "cap": "<b>Today it drives</b> Claude Code."},
    {"band": "b-memory", "t0": 9.0, "at": 9.6, "end": 12.6, "cam": (522, 240, 778, 704), "hole": (522, 240, 778, 704),
     "cap": "<b>One writer.</b> One ledger per workspace, in Relate."},
    {"band": "b-overseer", "t0": 12.6, "at": 13.2, "end": 16.0, "cam": (1280, 240, 610, 704), "hole": (1280, 240, 610, 704),
     "cap": "<b>The Overseer</b> acts only with your permission."},
]
PATH_SCENE = {"t0": 16.0, "at": 16.9, "end": 20.0, "cam": (648, 492, 634, 360), "hole": (648, 492, 634, 360),
              "cap": "<b>A passing check</b> leads back to your sentence."}
END_SCENE = {"t0": 20.0, "cap_at": 20.8, "cap": "<b>Solid:</b> works today. <b>Dashed:</b> not yet."}
TRACE_TIME = 1.8     # seconds the path takes to light, from the check to your sentence

CAPTIONS = [{"id": "cap-0", "start": 0.0, "duration": 3.0, "text": "What Constellate is meant to be"}] + [
    {"id": f"cap-{i + 1}", "start": s["at"], "duration": s["end"] - s["at"], "text": s["cap"]} for i, s in enumerate(SCENES)
] + [
    {"id": "cap-5", "start": PATH_SCENE["at"] - 0.3, "duration": PATH_SCENE["end"] - PATH_SCENE["at"] + 0.3, "text": PATH_SCENE["cap"]},
    {"id": "cap-6", "start": END_SCENE["cap_at"], "duration": DURATION - END_SCENE["cap_at"], "text": END_SCENE["cap"]},
]


def film_html(body: str, top: str, faces: str) -> str:
    particles = "\n".join(
        f'<path id="p-{p["id"][2:]}" class="pt {p["band"]}" d="{p["d"]}" fill="none"'
        f' stroke="{TEXT if p["colour"] == TEXT2 else p["colour"]}" stroke-width="{BEAD:g}" stroke-linecap="round"'
        f' stroke-dasharray="{p["bead"]:g} {p["spacing"]:g}" opacity="0"/>' for p in PARTICLES)
    captions = "\n".join(
        f'    <div id="{c["id"]}" class="clip cap" data-start="{c["start"]:g}" data-duration="{c["duration"]:g}" data-track-index="3">'
        f'<span class="s">{c["text"]}</span></div>' for c in CAPTIONS)
    scenes = [{"band": s["band"], "t0": s["t0"], "at": s["at"], "end": s["end"],
               "cam": focus(*s["cam"]) if s["cam"] else None, "hole": list(s["hole"])} for s in SCENES]
    path = {"t0": PATH_SCENE["t0"], "at": PATH_SCENE["at"], "end": PATH_SCENE["end"], "cam": focus(*PATH_SCENE["cam"]),
            "hole": list(PATH_SCENE["hole"]), "length": path_length(TRACE_D), "stops": TRACE_STOPS}
    flows = [{"id": "p-" + p["id"][2:], "band": p["band"], "spacing": p["spacing"]} for p in PARTICLES]
    caption_room = KEY_LEFT[0] - 40 - 40
    return f"""<template>
  <style>
    {faces}
    #root {{ position: absolute; inset: 0; background: {GROUND}; font-family: '{SANS}', sans-serif; }}
    #arch2-draw {{ position: absolute; inset: 0; overflow: hidden; }}
    #arch2-cam {{ position: absolute; left: 0; top: 0; width: 1920px; height: 1080px; }}
    #arch2-cam svg {{ position: absolute; left: 0; top: 0; width: 1920px; height: 1080px; }}
    #arch2-top {{ position: absolute; left: 0; top: 0; width: 1920px; height: 100px; }}
    {STYLE}
    .cap {{ position: absolute; left: 40px; top: 50px; width: {caption_room:.0f}px; height: 50px; display: flex; align-items: center;
      font-family: '{SANS}', sans-serif; font-size: 34px; font-weight: 400; line-height: 1.2; color: {TEXT2}; white-space: nowrap; }}
    .cap b {{ font-weight: 600; color: {TEXT}; }}
  </style>
  <div id="root" data-composition-id="arch2" data-width="1920" data-height="1080">
    <div id="arch2-draw" class="clip" data-start="0" data-duration="{DURATION:g}" data-track-index="1" data-layout-ignore>
      <div id="arch2-cam">
        <svg id="arch2-svg" viewBox="0 0 1920 1080" xmlns="http://www.w3.org/2000/svg">
{DEFS}
{body}
<g id="particles">
{particles}
</g>
<mask id="spot" maskUnits="userSpaceOnUse" x="-4000" y="-4000" width="12000" height="12000">
  <rect x="-4000" y="-4000" width="12000" height="12000" fill="white"/>
  <rect id="spot-hole" x="0" y="0" width="1920" height="1080" rx="18" fill="black"/>
</mask>
<rect id="spot-shade" x="-4000" y="-4000" width="12000" height="12000" fill="{GROUND}" opacity="0" mask="url(#spot)"/>
        </svg>
      </div>
      <svg id="arch2-top" viewBox="0 0 1920 100" xmlns="http://www.w3.org/2000/svg">
{DEFS.replace('id="ah-', 'id="top-ah-')}
<rect width="1920" height="100" fill="{GROUND}"/>
{top.replace('url(#ah-', 'url(#top-ah-')}
      </svg>
    </div>
{captions}
  </div>
  <script>
    // What Constellate is meant to be, then what works today. Built by docs/images/architecture/build_architecture.py
    // from the same layout as docs/images/architecture/architecture.svg. No randomness: every frame is a function of time.
    const tl = gsap.timeline({{ paused: true }});
    const DIM = {DIM}, HALF = {HALF}, LIGHT = {LIGHT}, CAM = {CAM}, END = {DURATION:g}, SPEED = {SPEED};
    const scenes = {json.dumps(scenes)};
    const path = {json.dumps(path)};
    const flows = {json.dumps(flows)};
    const ease = "power2.inOut";
    // Every part of a selector list is scoped to the drawing: the key above it never dims.
    const all = (sel) => Array.from(document.querySelectorAll(sel.split(",").map((s) => "#arch2-svg " + s.trim()).join(", ")));
    const init = (targets, vars) => {{ if (targets.length) gsap.set(targets, vars); }};
    const to = (targets, vars, at) => {{ if (targets.length) tl.to(targets, vars, at); }};
    const notTrace = (els) => els.filter((el) => el.id !== "trace");

    // 0 to 3 s: the whole design, dashed and dim, with the key beside it from the first second. What works today starts
    // in the look of what is designed: these are the starting styles; the timeline below changes them.
    gsap.set("#arch2-cam", {{ transformOrigin: "0 0", x: 0, y: 0, scale: 1 }});
    init(all(".ok > .fr"), {{ fill: "{PANEL}", strokeDasharray: "8 6", strokeOpacity: DIM, stroke: "{TEXT2}" }});
    init(all(".built > .fr"), {{ fill: "{PANEL}", strokeOpacity: DIM }});
    // Dim never applies to words: every word starts in the dim grey at full opacity (4.5:1 or more on its ground).
    init(all("text"), {{ fill: "{TEXT3}" }});
    init(notTrace(all(".ln.ok, .op, .lv.ok rect")), {{ opacity: DIM }});
    init(all(".lv.built rect"), {{ fill: "{PANEL}", strokeOpacity: DIM }});
    init(all(".hx.ok polygon"), {{ strokeOpacity: DIM }});
    init(all(".hx.ok polygon, .ln.ok"), {{ strokeDasharray: "8 6" }});
    init(all(".ov polygon, .ring .rg, .lv.ok rect, .gk, .ge"), {{ strokeDasharray: "5 4" }});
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
      to(inBand("text"), {{ fill: (i, el) => el.dataset.lit, duration: LIGHT, ease }}, at);
      to(notTrace(inBand(".op, .lv.ok rect")), {{ opacity: 1, duration: LIGHT, ease }}, at);
      to(inBand(".hx.ok polygon"), {{ strokeOpacity: 1, duration: LIGHT, ease }}, at);
      to(inBand(".hx.ok polygon, .ov polygon, .ring .rg, .lv.ok rect, .gk, .ge"), {{ strokeDasharray: "5 0", duration: LIGHT, ease }}, at);
      to(inBand(".ln.ok"), {{ opacity: 1, strokeDasharray: "8 0", duration: LIGHT, ease }}, at);
    }}
    // Particles run along a band's solid links in their direction while the band is in view, then fade: a stream is an
    // event, not a fixture (Starchart: streams fade within two seconds of the event).
    function stream(band, from, until) {{
      for (const flow of flows.filter((f) => f.band === band)) {{
        const run = until - from;
        tl.fromTo("#" + flow.id, {{ opacity: 0 }}, {{ opacity: 1, duration: 0.3, ease: "power1.out" }}, from);
        tl.fromTo("#" + flow.id, {{ strokeDashoffset: flow.spacing * 0.6 }}, {{ strokeDashoffset: flow.spacing * 0.6 - SPEED * run,
          duration: run, ease: "none" }}, from);
        tl.to("#" + flow.id, {{ opacity: 0, duration: 0.4, ease: "power1.in" }}, until - 0.4);
      }}
    }}
    function camera(cam, at) {{
      tl.to("#arch2-cam", {{ x: cam.x, y: cam.y, scale: cam.s, duration: CAM, ease }}, at);
    }}
    function spotlight(hole, at) {{
      const [x, y, width, height] = hole;
      tl.to("#spot-hole", {{ attr: {{ x, y, width, height }}, duration: CAM, ease }}, at);
    }}

    // 3 to 16 s: each band in turn; the camera pushes in, the rest of the picture is shaded, the band lights.
    tl.to("#spot-shade", {{ opacity: 0.62, duration: CAM, ease }}, scenes[0].t0);
    for (const s of scenes) {{
      if (s.cam) camera(s.cam, s.t0);
      spotlight(s.hole, s.t0);
      light(s.band, s.at);
      stream(s.band, s.at + LIGHT * 0.5, s.end);
    }}

    // 16 to 20 s: inside the ledger, the path from a passing check back to your sentence lights, as the app lights it.
    camera(path.cam, path.t0);
    spotlight(path.hole, path.t0);
    tl.set("#trace", {{ strokeDasharray: path.length, strokeDashoffset: path.length }}, path.t0);
    tl.to("#trace", {{ opacity: 0.9, duration: 0.3, ease: "power1.out" }}, path.at);
    tl.to("#trace", {{ strokeDashoffset: 0, duration: {TRACE_TIME}, ease: "none" }}, path.at);
    for (const [id, along] of path.stops) {{
      const at = path.at + {TRACE_TIME} * along / path.length;
      to(all("#" + id + " .gk, #" + id + " .rg"), {{ stroke: "{TEXT}", strokeWidth: 3.5, duration: 0.25, ease: "power2.out" }}, at);
      to(all("#" + id + " .hx polygon"), {{ strokeWidth: 4, duration: 0.25, ease: "power2.out" }}, at);
    }}

    // 20 s to the end: back to the whole picture, exactly the picture in the document: the shade, the path and its
    // highlights leave, and the strip of readers lights.
    camera({{ s: 1, x: 0, y: 0 }}, {END_SCENE["t0"]});
    spotlight([0, 0, 1920, 1080], {END_SCENE["t0"]});
    tl.to("#spot-shade", {{ opacity: 0, duration: CAM, ease }}, {END_SCENE["t0"]});
    tl.to("#trace", {{ opacity: 0, duration: 0.6, ease: "power1.in" }}, {END_SCENE["t0"]});
    for (const [id] of path.stops) {{
      to(all("#" + id + " .gk"), {{ stroke: "{TEXT2}", strokeWidth: 2, duration: 0.6, ease }}, {END_SCENE["t0"]});
      to(all("#" + id + " .rg"), {{ strokeWidth: 3, duration: 0.6, ease }}, {END_SCENE["t0"]});
      to(all("#" + id + " .hx polygon"), {{ strokeWidth: 2.5, duration: 0.6, ease }}, {END_SCENE["t0"]});
    }}
    light("b-readers", {END_SCENE["t0"]} + 0.3);

    // Captions rise in and leave before the next one.
    for (const cap of document.querySelectorAll("#arch2-draw ~ .cap")) {{
      const start = parseFloat(cap.dataset.start), length = parseFloat(cap.dataset.duration);
      tl.fromTo(cap.querySelector(".s"), {{ opacity: 0, y: 10 }}, {{ opacity: 1, y: 0, duration: 0.4, ease: "power2.out" }}, start + 0.05);
      if (start + length < END) tl.to(cap.querySelector(".s"), {{ opacity: 0, duration: 0.25, ease: "power1.in" }}, start + length - 0.3);
    }}
    window.__timelines["arch2"] = tl;
  </script>
</template>
"""


FONT_NOTICE = ("<!-- Fonts: subsets of Inter 4.001 (Copyright 2016 The Inter Project Authors, https://github.com/rsms/inter)"
               " and JetBrains Mono 2.304 (Copyright 2020 The JetBrains Mono Project Authors,"
               " https://github.com/JetBrains/JetBrainsMono), embedded below under the SIL Open Font License, Version 1.1"
               " (https://openfontlicense.org). See THIRD-PARTY-NOTICES.md and docs/reuse.md. -->")

DESC = ("Four bands and a strip, drawn in Starchart, a visual notation for coding agents; the key at the top right names "
        "every mark. You: the desktop app on Windows, its window on macOS and Linux built, not yet run; the composer, where "
        "only you approve; your permission to the Overseer for one session, Send or Keep going, with its cap, taking it "
        "back and the Settings for a workspace or for all built, not yet run. The One Harness: Claude Code sessions started "
        "and driven by Constellate, the recorder and the checks; its words while it works and a chat continued after a "
        "restart built, not yet run; Codex and GitHub Copilot designed, next. Shared memory in Relate: the mind host, the "
        "ledger's only writer, with four MCP tools; the workspace ledger, a Relate store, drawn as the path one query "
        "follows from a passing check through the file, the session, the packet and the revision to your sentence, with "
        "the revision it supersedes; memory given at the workspace level today, at the session and task levels built, not "
        "yet run, across harnesses designed; your personal store, copied in by the mind host; .mind/ in Git. The Overseer: "
        "notices a replaced rule and keeps a session on your plan; finer permissions, budgets and hand-over, and an "
        "Overseer backed by a model designed, next. Read it without the app: the recorded run's ledger and instruction "
        "history derived from Git, as single-file Relate stores, read in a browser tab by Relate's WebAssembly build filled "
        "from the stores' exports, by your own agent on Relate's own MCP server, or with one line in a terminal. Solid: "
        "works today. Dashed: built, not yet run. Dashed and dim: designed, next. See docs/architecture.md.")


INDEX = """<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=1920, height=1080" />
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>
      * { margin: 0; padding: 0; box-sizing: border-box; }
      html, body { margin: 0; width: 1920px; height: 1080px; overflow: hidden; background: #0f1626; }
      #root { position: relative; width: 100%; height: 100%; }
      #arch2 { position: absolute; inset: 0; }
    </style>
  </head>
  <body>
    <!-- The architecture, as it is meant to be and as it is today, for the video, no sound. The whole design appears
         dashed and dim; the camera pushes in on each band as what works today lights; the path in the ledger lights from
         a passing check back to your sentence; the end holds the picture with its key. The same drawing as
         docs/images/architecture/architecture.svg; both are built by build_architecture.py there. -->
    <div id="root" data-composition-id="main" data-start="0" data-duration="__DURATION__" data-width="1920" data-height="1080">
      <div id="arch2" data-composition-id="arch2" data-composition-src="compositions/arch2.html"
           data-start="0" data-duration="__DURATION__" data-track-index="1" data-track-kind="graphics"
           data-width="1920" data-height="1080"></div>
    </div>
    <script>
      window.__timelines["main"] = gsap.timeline({ paused: true });
    </script>
  </body>
</html>
""".replace("__DURATION__", f"{DURATION:g}")


PROJECT = """{
  "$schema": "https://hyperframes.heygen.com/schema/hyperframes.json",
  "registry": "https://raw.githubusercontent.com/heygen-com/hyperframes/main/registry",
  "paths": { "blocks": "compositions", "components": "compositions/components", "assets": "assets" },
  "media": { "autoProxy": true },
  "authoringSkill": "hyperframes"
}
"""
PACKAGE = """{
  "name": "arch-v2",
  "private": true,
  "type": "module",
  "scripts": {
    "check": "npx --yes hyperframes@0.9.9 check",
    "render": "npx --yes hyperframes@0.9.9 render"
  }
}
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
    body = draw(film=False)
    verify()
    top = "\n".join(TOP)
    faces, _ = font_faces(used_chars(top + body), args.fonts, embed=True)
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
    # above the camera.
    film_body = draw(film=True)
    verify()
    verify_captions()
    film_top = "\n".join(TOP)
    faces, files = font_faces(used_chars(film_top + film_body), args.fonts, embed=False)
    os.makedirs(os.path.join(FILM, "compositions"), exist_ok=True)
    os.makedirs(os.path.join(FILM, "assets", "fonts"), exist_ok=True)
    with open(os.path.join(FILM, "compositions", "arch2.html"), "w", encoding="utf-8", newline="\n") as f:
        f.write(film_html(film_body, film_top, faces))
    with open(os.path.join(FILM, "index.html"), "w", encoding="utf-8", newline="\n") as f:
        f.write(INDEX)
    for name, data in files.items():
        with open(os.path.join(FILM, "assets", "fonts", name), "wb") as f:
            f.write(data)
    shutil.copyfile(MARK, os.path.join(FILM, "assets", "relate-mark.png"))
    project = {"hyperframes.json": PROJECT, "package.json": PACKAGE, ".gitignore": ".hyperframes/\nrenders/\n"}
    for name, text in project.items():
        with open(os.path.join(FILM, name), "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
    print(f"wrote {FILM}")

    for row in contrast_report():
        print("contrast", row)
    print("components and links:", ", ".join(f"{i}={s}" for i, s, _ in statuses))
    for s in SCENES + [PATH_SCENE]:
        print("camera", s.get("band", "path"), focus(*s["cam"]) if s["cam"] else "whole picture")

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
