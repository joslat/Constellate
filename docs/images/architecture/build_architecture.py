"""Builds the architecture picture of Constellate and its film version from one hand-placed layout.

    python docs/images/architecture/build_architecture.py [--fonts D:/Constellate/video/fonts] [--chrome <chrome.exe>]

Writes, from the coordinates and words below (nothing is generated from data):

* docs/images/architecture/architecture.svg  1920 by 1080, with subsets of Inter and JetBrains Mono (SIL Open Font
  Licence 1.1) and the Relate mark embedded, so it reads the same in a browser, on GitHub and in a video editor.
* docs/images/brand/intro/arch-v2/            the HyperFrames composition: the same drawing, which first shows the whole
  design dashed and dim, then lights what works today band by band (about 15 s, no sound).
* docs/images/architecture/architecture.png  only with --chrome: a headless screenshot of the SVG.

The drawing is in Starchart, a visual notation for coding agents (docs/design/agentic-workspace-visual-language.md).
Status, as in docs/architecture.md: "ok" is built and verified (solid, full strength), "built" is built and not yet run
where it matters (dashed, about 80 %), "next" is designed and not built (dashed and dim, 38 %). Dim never applies to
words: dim text, the harness monograms among it, is drawn in TEXT3 at full opacity. The film keeps "built" parts dashed
when their band lights, as its end caption says. The script fails when a line of text, or a caption of the film, does
not fit its place, or when text falls under the 4.5:1 contrast of WCAG AA on its background.
"""
from __future__ import annotations

import argparse
import base64
import html
import io
import json
import math
import os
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
DIM, HALF = 0.38, 0.8
SANS, MONOF = "Constellate Inter", "Constellate Mono"
# The visual language is Starchart (the owner's name for it, 7 December 2026).
KICKER = "CONSTELLATE · THE ARCHITECTURE · 7 DECEMBER 2026 · DRAWN IN STARCHART, A VISUAL NOTATION FOR CODING AGENTS"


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

    def svg(self) -> str:
        family = f"'{MONOF}', 'JetBrains Mono', monospace" if self.mono else f"'{SANS}', Inter, 'Segoe UI', sans-serif"
        attrs = [f'x="{self.x:g}"', f'y="{self.y:g}"', f'class="{self.cls}"',
                 f'font-family="{family}"', f'font-size="{self.size:g}"', f'fill="{self.fill}"']
        if self.weight != 400:
            attrs.append(f'font-weight="{self.weight}"')
        if self.anchor != "start":
            attrs.append(f'text-anchor="{self.anchor}"')
        if self.spacing:
            attrs.append(f'letter-spacing="{self.spacing:g}"')
        return f'<text {" ".join(attrs)}>{html.escape(self.s, quote=False)}</text>'


ELEMENTS: list[str] = []
CHECKS: list[tuple[str, Text, float, float, str]] = []   # (where, text, left, right, background)
PARTICLES: list[dict] = []                               # solid links that carry particles in the film
STATUS_ROWS: list[tuple[str, str, str]] = []             # (id, status, band) for the film and the self-check


def box(id_: str, status: str, band: str, x: float, y: float, w: float, h: float, texts: list[Text],
        marks: str = "", strong: bool = False, pad: float = 18, background: str | None = None) -> None:
    """A component: a rounded box, its marks and its words. Every line must fit inside the box."""
    fill = {"ok": RAISED, "built": BUILT_FILL, "next": PANEL}[status]
    background = background or fill
    frame_cls = "fr strong" if strong else "fr"
    parts = [f'<g id="{id_}" class="nd {status} {band}">',
             f'<rect class="{frame_cls}" x="{x:g}" y="{y:g}" width="{w:g}" height="{h:g}" rx="10"/>']
    if marks:
        parts.append(marks)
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
    texts = [Text(x + 16, y + h / 2 + size * 0.36, words, size, fill=TEXT2 if status != "ok" else TEXT, cls="tt")]
    if tag:
        texts.append(Text(x + w - 16, y + h / 2 + 16 * 0.36, tag, 16, fill=TEXT3, anchor="end", cls="tg"))
    box(id_, status, band, x, y, w, h, texts, pad=14)


def hexagon(cx: float, cy: float, r: float) -> str:
    h = r * math.sqrt(3) / 2
    pts = [(cx + r, cy), (cx + r / 2, cy + h), (cx - r / 2, cy + h), (cx - r, cy), (cx - r / 2, cy - h), (cx + r / 2, cy - h)]
    return " ".join(f"{px:.1f},{py:.1f}" for px, py in pts)


def harness_mark(cx: float, cy: float, hue: str, monogram: str, status: str, film: bool = False) -> str:
    """A harness's hexagon and monogram. Dim is the outline's (stroke-opacity), never the monogram's: a dim monogram is
    TEXT3 at full opacity on the hexagon's opaque ground. In the film every monogram starts dim, so it is checked so too."""
    dash = '' if status == "ok" else f' stroke-dasharray="6 5" stroke-opacity="{DIM}"'
    fill = TEXT if status == "ok" else TEXT3
    mono = Text(cx, cy + 5.5, monogram, 16, fill=fill, mono=True, anchor="middle", cls="mg")
    CHECKS.append((f"monogram {monogram}", mono, cx - 20, cx + 20, GROUND))
    if film and status == "ok":
        CHECKS.append((f"monogram {monogram}, dim in the film's opening",
                       Text(cx, cy + 5.5, monogram, 16, fill=TEXT3, mono=True, anchor="middle"), cx - 20, cx + 20, GROUND))
    return (f'<g class="hx {status}"><polygon points="{hexagon(cx, cy, 22)}" fill="{GROUND}" stroke="{hue}" stroke-width="3.5"'
            f' stroke-linejoin="round"{dash}/>'
            f'<text x="{cx:g}" y="{cy + 5.5:g}" text-anchor="middle" font-family="&apos;{MONOF}&apos;, monospace" font-size="16" fill="{fill}"'
            f' class="mg">{monogram}</text></g>')


def link(id_: str, status: str, band: str, d: str, colour: str, particles: bool = True, width: float = 2.5,
         arrow: bool = True) -> None:
    marker = {TEXT: "ah-text", TEXT2: "ah-grey", CC: "ah-cc", OVERSEER: "ah-violet"}[colour]
    dash = '' if status == "ok" else ' stroke-dasharray="8 6"'
    head = f' marker-end="url(#{marker})"' if arrow else ''
    ELEMENTS.append(f'<path id="{id_}" class="ln {status} {band}" d="{d}" fill="none" stroke="{colour}" stroke-width="{width:g}"'
                    f' stroke-linejoin="round" stroke-linecap="round"{head}{dash}/>')
    STATUS_ROWS.append((id_, status, band))
    if status == "ok" and particles:
        PARTICLES.append({"id": id_, "d": d, "colour": colour, "band": band, "length": path_length(d)})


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


def label(id_: str, band: str, texts: list[Text], background: str = GROUND, status: str = "ok") -> None:
    ELEMENTS.append(f'<g id="{id_}" class="lb {status} {band}">' + "".join(t.svg() for t in texts) + "</g>")
    for t in texts:
        CHECKS.append((id_, t, -1e9, 1e9, background))


def band(id_: str, x: float, y: float, w: float, h: float, cls: str) -> None:
    ELEMENTS.append(f'<rect id="{id_}" class="panel {cls}" x="{x:g}" y="{y:g}" width="{w:g}" height="{h:g}" rx="14"'
                    f' fill="{PANEL}" stroke="{LINE}" stroke-width="1.5"/>')


def heading(id_: str, cls: str, x: float, title: str, sub: str, right: float) -> None:
    t1 = Text(x, 322, title, 24, 600, TEXT, cls="tt")
    t2 = Text(x, 346, sub, 17, fill=TEXT3, cls="tg")
    ELEMENTS.append(f'<g id="{id_}" class="hd ok {cls}">{t1.svg()}{t2.svg()}</g>')
    for t in (t1, t2):
        CHECKS.append((id_, t, x - 1, right, PANEL))


def draw(film: bool) -> str:
    ELEMENTS.clear(); CHECKS.clear(); PARTICLES.clear(); STATUS_ROWS.clear()
    T = Text

    # ---- the title row: in the film the captions take the title's place
    kicker = T(40, 46, KICKER, 17, fill=TEXT3, mono=True, cls="tg", spacing=1.5)
    ELEMENTS.append(f'<g id="kicker">{kicker.svg()}</g>')
    CHECKS.append(("kicker", kicker, 39, 1480, GROUND))
    if not film:
        title = T(40, 86, "What it is meant to be, and what works today", 32, 600, TEXT, cls="tt")
        ELEMENTS.append(f'<g id="title">{title.svg()}</g>')
        CHECKS.append(("title", title, 39, 1480, GROUND))
    legend = [
        f'<rect x="1508" y="28" width="40" height="18" rx="4" fill="{RAISED}" stroke="{TEXT2}" stroke-width="2"/>',
        T(1562, 43, "Solid: works today", 17, fill=TEXT).svg(),
        f'<rect x="1508" y="53" width="40" height="18" rx="4" fill="{BUILT_FILL}" stroke="{TEXT2}" stroke-width="2" stroke-dasharray="8 6" stroke-opacity="{HALF}"/>',
        T(1562, 68, "Dashed: built, not yet run", 17, fill=TEXT2).svg(),
        f'<rect x="1508" y="78" width="40" height="18" rx="4" fill="{PANEL}" stroke="{TEXT2}" stroke-width="2" stroke-dasharray="8 6" stroke-opacity="{DIM}"/>',
        T(1562, 93, "Dashed and dim: designed, next", 17, fill=TEXT3).svg(),
    ]
    ELEMENTS.append('<g id="legend">' + "".join(legend) + "</g>")
    for t in (T(1562, 43, "Solid: works today", 17, fill=TEXT), T(1562, 68, "Dashed: built, not yet run", 17, fill=TEXT2),
              T(1562, 93, "Dashed and dim: designed, next", 17, fill=TEXT3)):
        CHECKS.append(("legend", t, 1561, 1880, GROUND))

    # ---- the bands
    band("band-you", 40, 104, 1840, 140, "b-you")
    band("band-harness", 40, 290, 510, 590, "b-harness")
    band("band-memory", 710, 290, 510, 590, "b-memory")
    band("band-overseer", 1370, 290, 510, 590, "b-overseer")
    band("band-readers", 40, 932, 1840, 112, "b-memory")

    # ---- You
    you_mark = (f'<g class="ring"><circle cx="88" cy="158" r="16" fill="{GROUND}" stroke="{TEXT}" stroke-width="5"/>'
                f'<circle cx="88" cy="158" r="6" fill="{TEXT}"/></g>')
    t_you = T(88, 212, "You", 24, 600, TEXT, anchor="middle", cls="tt")
    ELEMENTS.append(f'<g id="you" class="hd ok b-you">{you_mark}{t_you.svg()}</g>')
    CHECKS.append(("you", t_you, 56, 130, PANEL))
    box("app", "ok", "b-you", 140, 116, 550, 116, [
        T(160, 146, "The desktop app", 22, 600, TEXT, cls="tt"),
        T(160, 171, "Workspace, Timeline, Memory and Presence views,", cls="ts"),
        T(160, 193, "the Inspector and the Conversation; on Windows", cls="ts"),
    ])
    chip("app-platforms", "built", "b-you", 156, 201, 518, 26, "On macOS and Linux", "built, not yet run", size=16)
    box("composer", "ok", "b-you", 726, 116, 478, 116, [
        T(746, 146, "The composer: only you approve", 22, 600, TEXT, cls="tt"),
        T(746, 171, "your sentence becomes the rule, word for word;", cls="ts"),
        T(746, 193, "rules, preferences and practices said in the chat", cls="ts"),
        T(746, 215, "are kept only when you approve them", cls="ts"),
    ])
    box("permission", "ok", "b-you", 1386, 116, 478, 116, [
        T(1406, 146, "Your permission to the Overseer", 22, 600, TEXT, cls="tt"),
        T(1406, 171, "for one session: Send once, or Keep going,", cls="ts"),
        T(1406, 193, "capped and taken back at any time", cls="ts"),
    ])
    chip("settings", "built", "b-you", 1402, 201, 446, 26, "In Settings: per workspace, or for all", "not yet run", size=16)

    # ---- The One Harness
    heading("head-harness", "b-harness", 60, "The One Harness", "Constellate starts and watches your agents", 490)
    marks = "".join(harness_mark(cx, 414, CC, "CC", "ok", film) for cx in (100, 152, 204))
    box("sessions", "ok", "b-harness", 64, 362, 470, 104, [
        T(244, 404, "Claude Code", 24, 600, TEXT, cls="tt"),
        T(244, 430, "started and driven by", cls="ts"),
        T(244, 452, "Constellate, with role, model, task", cls="ts"),
    ], marks=marks)
    box("recorder", "ok", "b-harness", 64, 478, 470, 86, [
        T(84, 506, "The recorder", 22, 600, TEXT, cls="tt"),
        T(84, 530, "Claude Code's hooks and its output stream:", cls="ts"),
        T(84, 552, "tool calls, files written, turns", cls="ts"),
    ])
    chip("words", "built", "b-harness", 64, 574, 470, 34, "Its words while it works", "built, not yet run")
    box("checks", "ok", "b-harness", 64, 618, 470, 70, [
        T(84, 646, "Checks", 22, 600, TEXT, cls="tt"),
        T(84, 672, "run on the file a session wrote; no model", cls="ts"),
    ])
    chip("resume", "built", "b-harness", 64, 698, 470, 34, "A chat continued after a restart", "built, not yet run")
    marks = harness_mark(100, 789, CX, "CX", "next", film) + harness_mark(152, 789, CP, "CP", "next", film)
    box("harnesses-next", "next", "b-harness", 64, 744, 470, 90, [
        T(194, 776, "Codex · GitHub Copilot", 22, 600, TEXT, cls="tt"),
        T(194, 800, "as live sessions in the loop:", cls="ts"),
        T(194, 822, "designed, next, after the submission", cls="ts"),
    ], marks=marks)

    # ---- Shared memory in Relate
    heading("head-memory", "b-memory", 730, "Shared memory in Relate", "Relate is the only database", 1160)
    box("mindhost", "ok", "b-memory", 726, 362, 478, 194, [
        T(750, 400, "Mind host", 28, 600, TEXT, cls="tt"),
        T(750, 426, "the ledger's only writer, inside the app's process", cls="ts"),
        T(750, 460, "read_decision    list_decisions", 16, mono=True, cls="tm"),
        T(750, 484, "read_evidence    propose_revision", 16, mono=True, cls="tm"),
        T(750, 516, "four MCP tools; none of them approves", cls="ts"),
        T(750, 540, "MCP and HTTP, on this computer only", cls="ts"),
    ], strong=True)
    mark_href = "assets/relate-mark.png" if film else "data:image/png;base64," + base64.b64encode(open(MARK, "rb").read()).decode()
    ledger_marks = (f'<image class="mark" href="{mark_href}" x="744" y="620" width="40" height="40"/>'
                    + "".join(level_chip(x, w, s, st) for x, w, s, st in (
                        (744, 90, "session", "ok"), (842, 62, "task", "ok"), (912, 114, "workspace", "ok"),
                        (1034, 152, "across harnesses", "next"))))
    box("ledger", "ok", "b-memory", 726, 604, 478, 156, [
        T(798, 648, "Relate: the workspace ledger", 24, 600, TEXT, cls="tt"),
        T(746, 690, "relate serve on a directory store in .relate/", cls="ts"),
        T(746, 714, "who was given which rule, and what each made", cls="ts"),
    ], marks=ledger_marks)
    box("personal", "ok", "b-memory", 726, 780, 254, 86, [
        T(746, 806, "Your personal store", 20, 600, TEXT, cls="tt"),
        T(746, 830, "your own Relate store,", cls="ts"),
        T(746, 852, "given in every workspace", cls="ts"),
    ])
    box("mind", "ok", "b-memory", 996, 780, 208, 86, [
        T(1016, 806, ".mind/", 20, mono=True, fill=TEXT, cls="tt"),
        T(1016, 830, "approved rules as", cls="ts"),
        T(1016, 852, "Markdown, in Git", cls="ts"),
    ])

    # ---- The Overseer, on a leash
    heading("head-overseer", "b-overseer", 1390, "The Overseer, on a leash", "in the app; rule-based, no model", 1800)
    overseer_mark = (f'<g class="ov"><polygon points="{hexagon(1428, 401, 25)}" fill="{GROUND}" stroke="{OVERSEER}" stroke-width="3"'
                     f' stroke-linejoin="round"/><polygon points="{hexagon(1428, 401, 17)}" fill="none" stroke="{OVERSEER}"'
                     f' stroke-width="2" stroke-linejoin="round"/></g>')
    box("overseer", "ok", "b-overseer", 1386, 362, 478, 78, [
        T(1470, 395, "Overseer", 24, 600, TEXT, cls="tt"),
        T(1470, 421, "acts only with your permission", cls="ts"),
    ], marks=overseer_mark)
    box("stale", "ok", "b-overseer", 1386, 452, 478, 84, [
        T(1406, 480, "Notices a replaced rule", 22, 600, TEXT, cls="tt"),
        T(1406, 504, "says when a session holds a rule that an", cls="ts"),
        T(1406, 526, "approved one has since replaced", cls="ts"),
    ])
    box("plan", "ok", "b-overseer", 1386, 548, 478, 106, [
        T(1406, 576, "Keeps a session on your plan", 22, 600, TEXT, cls="tt"),
        T(1406, 600, "when it stops with steps open, drafts the", cls="ts"),
        T(1406, 622, "next step with your practices, and asks:", cls="ts"),
        T(1406, 644, "done? simple? where are the tests?", cls="ts"),
    ])
    box("finer", "next", "b-overseer", 1386, 666, 478, 88, [
        T(1406, 694, "Finer permissions", 22, 600, TEXT, cls="tt"),
        T(1406, 718, "ask for the checks, answer \u201cgo on?\u201d,", cls="ts"),
        T(1406, 740, "retry once, start the next session, tell me", cls="ts"),
    ])
    chip("budgets", "next", "b-overseer", 1386, 766, 478, 34, "Usage budgets, and hand-over between harnesses")
    chip("model", "next", "b-overseer", 1386, 810, 478, 34, "An Overseer backed by a model")

    # ---- read without the app
    t_read = T(60, 962, "Read it without the app", 20, 600, TEXT, cls="tt")
    t_read2 = T(318, 962, "the same graph, as single-file Relate stores", 17, fill=TEXT3, cls="tg")
    ELEMENTS.append(f'<g id="head-readers" class="hd ok b-memory">{t_read.svg()}{t_read2.svg()}</g>')
    CHECKS.append(("head-readers", t_read, 59, 320, PANEL))
    CHECKS.append(("head-readers", t_read2, 317, 1860, PANEL))
    for id_, x, w, title, sub, mono in (
            ("rl", 60, 440, ".rl stores, in Git", "a recorded run; Git history, derived", False),
            ("browser", 520, 440, "A browser tab", "Relate's WebAssembly build", False),
            ("agent", 980, 440, "Your own agent", "Relate's own MCP server, read-only", False),
            ("terminal", 1440, 420, "One line in a terminal", "relate query --read-only", True)):
        box(id_, "ok", "b-memory", x, 974, w, 58, [
            T(x + 18, 998, title, 18, 600, TEXT, cls="tt"),
            T(x + 18, 1021, sub, 16, mono=mono, cls="tm" if mono else "ts"),
        ])

    # ---- the links, each in the direction of what flows
    link("l-words", "ok", "b-you", "M 500 232 V 362", TEXT)
    label("lb-words", "b-you", [T(512, 272, "your words", 17, fill=TEXT, cls="ll")])
    link("l-approval", "ok", "b-you", "M 1150 232 V 362", TEXT)
    label("lb-approval", "b-you", [T(1162, 272, "your approval", 17, fill=TEXT, cls="ll")])
    link("l-permission", "ok", "b-you", "M 1820 232 V 362", TEXT)
    label("lb-permission", "b-you", [T(1808, 272, "your permission", 17, fill=TEXT, anchor="end", cls="ll")])
    link("l-delivery", "ok", "b-harness", "M 726 404 H 534", TEXT2)
    label("lb-delivery", "b-harness", [T(630, 374, "rule words,", 16, cls="ll", anchor="middle"),
                                       T(630, 392, "as read", 16, cls="ll", anchor="middle")])
    link("l-observed", "ok", "b-harness", "M 534 520 H 726", CC)
    link("l-checks", "ok", "b-harness", "M 534 652 H 592 V 520", CC, arrow=False)
    label("lb-observed", "b-harness", [T(630, 466, "tool calls, files,", 16, cls="ll", anchor="middle"),
                                       T(630, 484, "turns and checks:", 16, cls="ll", anchor="middle"),
                                       T(630, 502, "observed", 16, cls="ll", anchor="middle")])
    link("l-next-harness", "next", "b-harness", "M 726 544 H 624 V 788 H 534", TEXT2, particles=False)
    link("l-writer", "ok", "b-memory", "M 965 556 V 604", TEXT2)
    label("lb-writer", "b-memory", [T(978, 576, "one writer,", 16, cls="ll"), T(978, 596, "parameterized Cypher", 16, cls="ll")],
          background=PANEL)
    link("l-personal", "ok", "b-memory", "M 853 780 V 760", TEXT2, particles=False)
    link("l-mind", "ok", "b-memory", "M 1100 760 V 780", TEXT2, particles=False)
    link("l-reads", "ok", "b-overseer", "M 1204 624 H 1386", TEXT2)
    label("lb-reads", "b-overseer", [T(1295, 612, "reads the ledger", 16, cls="ll", anchor="middle")])
    link("l-follow", "ok", "b-overseer", "M 1864 600 H 1872 V 898 H 52 V 440 H 64", OVERSEER)
    label("lb-follow", "b-overseer", [T(960, 920, "the Overseer's follow-ups: recorded, then sent to the session on your behalf",
                                        16, cls="ll", anchor="middle")])
    return "\n".join(ELEMENTS)


def level_chip(x: float, w: float, words: str, status: str) -> str:
    dash = '' if status == "ok" else ' stroke-dasharray="6 5"'
    opacity = '' if status == "ok" else f' opacity="{DIM}"'
    fill = TEXT if status == "ok" else TEXT3
    t = Text(x + w / 2, 748, words, 16, fill=fill, anchor="middle", cls="tt" if status == "ok" else "tg")
    CHECKS.append(("ledger-levels", t, x + 6, x + w - 6, RAISED))
    return (f'<g class="lv {status}"><rect x="{x:g}" y="728" width="{w:g}" height="28" rx="14" fill="{RAISED}" stroke="{TEXT2}"'
            f' stroke-width="1.5"{dash}{opacity}/>{t.svg()}</g>')


DEFS = f"""<defs>
  <marker id="ah-text" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="11" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="{TEXT}"/></marker>
  <marker id="ah-grey" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="11" markerHeight="11" markerUnits="userSpaceOnUse" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="{TEXT2}"/></marker>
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
    import re
    words = "".join(html.unescape(m) for m in re.findall(r">([^<>]+)</text>", body))
    film = "".join(c["text"] for c in CAPTIONS)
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
    if problems:
        raise SystemExit("layout check failed:\n  " + "\n  ".join(problems))


def verify_captions() -> None:
    """Each caption of the film fits its 1440-pixel line, left of the legend; bold words in Inter 600, the rest in 400."""
    import re
    problems = []
    for c in CAPTIONS:
        width = 0.0
        for bold, plain in re.findall(r"<b>(.*?)</b>|([^<]+)", c["text"]):
            width += text_width(html.unescape(bold or plain), 34, 600 if bold else 400, False)
        if width > 1440:
            problems.append(f"{c['id']}: '{c['text']}' is {width:.0f} px, wider than 1440")
        for fg in (TEXT, TEXT2):
            if contrast(fg, GROUND) < 4.5:
                problems.append(f"{c['id']}: {fg} on {GROUND} is {contrast(fg, GROUND):.2f}:1")
    if problems:
        raise SystemExit("caption check failed:\n  " + "\n  ".join(problems))


def contrast_report() -> list[str]:
    pairs = sorted({(t.fill, bg) for _, t, _, _, bg in CHECKS})
    return [f"{fg} on {bg}: {contrast(fg, bg):.2f}:1" for fg, bg in pairs]


# ---------------------------------------------------------------- the film

DURATION = 15.0
BANDS = [  # band class, when it lights, its caption
    ("b-you", 3.0, "<b>You:</b> only you approve."),
    ("b-harness", 5.2, "<b>Today it drives</b> Claude Code."),
    ("b-memory", 7.4, "<b>One writer,</b> one Relate graph."),
    ("b-overseer", 9.6, "<b>The Overseer</b> asks your permission."),
]
CAPTIONS = [
    {"id": "cap-0", "start": 0.0, "duration": 3.0, "text": "What Constellate is meant to be"},
] + [
    {"id": f"cap-{i + 1}", "start": at, "duration": (BANDS[i + 1][1] if i + 1 < len(BANDS) else 12.0) - at, "text": words}
    for i, (_, at, words) in enumerate(BANDS)
] + [
    {"id": "cap-5", "start": 12.0, "duration": 3.0, "text": "<b>Solid: works today.</b> Dashed: built, not yet run. Dim: designed, next."},
]
LIGHT = 1.0      # seconds each band takes to light, ease in and out
SPACING = 44     # pixels between particles
SPEED = 110      # pixels a second


def film_html(body: str, faces: str) -> str:
    particles = "\n".join(
        f'<path id="p-{p["id"][2:]}" class="pt {p["band"]}" d="{p["d"]}" fill="none" stroke="{TEXT if p["colour"] == TEXT2 else p["colour"]}" stroke-width="9"'
        f' stroke-linecap="round" stroke-dasharray="0.1 {SPACING}" opacity="0"/>' for p in PARTICLES)
    captions = "\n".join(
        f'    <div id="{c["id"]}" class="clip cap" data-start="{c["start"]:g}" data-duration="{c["duration"]:g}" data-track-index="3">'
        f'<span class="s">{c["text"]}</span></div>' for c in CAPTIONS)
    lights = json.dumps([[cls, at] for cls, at, _ in BANDS])
    flows = json.dumps([{"id": "p-" + p["id"][2:], "band": p["band"]} for p in PARTICLES])
    return f"""<template>
  <style>
    {faces}
    #root {{ position: absolute; inset: 0; background: {GROUND}; font-family: '{SANS}', sans-serif; }}
    #arch2-draw {{ position: absolute; inset: 0; }}
    #arch2-draw svg {{ position: absolute; left: 0; top: 0; width: 1920px; height: 1080px; }}
    {STYLE}
    #legend {{ opacity: 0; }}
    .cap {{ position: absolute; left: 40px; top: 52px; width: 1440px; height: 52px; display: flex; align-items: center;
      font-family: '{SANS}', sans-serif; font-size: 34px; font-weight: 400; line-height: 1.2; color: {TEXT2}; white-space: nowrap; }}
    .cap b {{ font-weight: 600; color: {TEXT}; }}
  </style>
  <div id="root" data-composition-id="arch2" data-width="1920" data-height="1080">
    <div id="arch2-draw" class="clip" data-start="0" data-duration="{DURATION:g}" data-track-index="1" data-layout-ignore>
      <svg id="arch2-svg" viewBox="0 0 1920 1080" xmlns="http://www.w3.org/2000/svg">
{DEFS}
{body}
<g id="particles">
{particles}
</g>
      </svg>
    </div>
{captions}
  </div>
  <script>
    // What Constellate is meant to be, then what works today. Built by docs/images/architecture/build_architecture.py
    // from the same layout as docs/images/architecture/architecture.svg. No randomness: every frame is a function of time.
    const tl = gsap.timeline({{ paused: true }});
    const DIM = {DIM}, HALF = {HALF}, LIGHT = {LIGHT}, END = {DURATION};
    const lights = {lights};
    const flows = {flows};
    const ease = "power2.inOut";
    const all = (sel) => Array.from(document.querySelectorAll("#arch2-svg " + sel));
    const init = (targets, vars) => {{ if (targets.length) gsap.set(targets, vars); }};
    const to = (targets, vars, at) => {{ if (targets.length) tl.to(targets, vars, at); }};

    // 0 to 3 s: the whole design, dashed and dim. What works today starts in the look of what is designed: these are
    // the starting styles, as a stylesheet would give them; the timeline below changes them.
    init(all(".ok > .fr, .ok > .fr.strong"), {{ fill: "{PANEL}", strokeDasharray: "8 6", strokeOpacity: DIM, stroke: "{TEXT2}" }});
    init(all(".built > .fr"), {{ fill: "{PANEL}", strokeOpacity: DIM }});
    init(all(".nd.ok text, .nd.built text, .hd text"), {{ fill: "{TEXT3}" }});
    init(all(".ln.ok, .lv.ok rect, .ov, .ring, .mark"), {{ opacity: DIM }});
    // Dim never applies to words: a dim monogram or label is TEXT3 at full opacity (4.5:1 or more on its ground).
    init(all(".hx.ok polygon"), {{ strokeOpacity: DIM }});
    init(all(".hx.ok .mg"), {{ fill: "{TEXT3}" }});
    for (const el of all(".lb text")) el.dataset.lit = el.getAttribute("fill");
    init(all(".lb text"), {{ fill: "{TEXT3}" }});
    init(all(".hx.ok polygon, .ln.ok"), {{ strokeDasharray: "8 6" }});
    init(all(".ov polygon, .ring circle, .lv.ok rect"), {{ strokeDasharray: "6 5" }});
    tl.fromTo(all(".panel"), {{ opacity: 0.35 }}, {{ opacity: 1, duration: 0.9, ease: "power1.out", stagger: 0.12 }}, 0);
    tl.fromTo(all(".nd, .hd, .lb, .ln, .hx"), {{ opacity: 0 }}, {{ opacity: (i, el) => el.classList.contains("ln") ? DIM : 1,
      duration: 1.2, ease: "power1.out", stagger: {{ amount: 1.2, from: "start" }} }}, 0.25);

    // 3 to 12 s: what works today lights, band by band. What is built and not yet run takes its fill and its 80 %
    // outline but stays dashed (the stylesheet's dash is never animated), as the end caption says.
    for (const [band, at] of lights) {{
      const inBand = (sel) => all(sel).filter((el) => el.closest("." + band) || el.classList.contains(band));
      to(inBand(".ok > .fr"), {{ fill: "{RAISED}", strokeDasharray: "8 0", strokeOpacity: 1, duration: LIGHT, ease }}, at);
      to(inBand(".ok > .fr.strong"), {{ stroke: "{TEXT}", duration: LIGHT, ease }}, at);
      to(inBand(".built > .fr"), {{ fill: "{BUILT_FILL}", strokeOpacity: HALF, duration: LIGHT, ease }}, at);
      to(inBand(".ok .tt, .hd .tt"), {{ fill: "{TEXT}", duration: LIGHT, ease }}, at);
      to(inBand(".ok .ts, .ok .tm, .built .tt"), {{ fill: "{TEXT2}", duration: LIGHT, ease }}, at);
      to(inBand(".ov, .ring, .mark, .lv.ok rect"), {{ opacity: 1, duration: LIGHT, ease }}, at);
      to(inBand(".hx.ok polygon"), {{ strokeOpacity: 1, duration: LIGHT, ease }}, at);
      to(inBand(".hx.ok polygon, .ov polygon, .ring circle, .lv.ok rect"), {{ strokeDasharray: "6 0", duration: LIGHT, ease }}, at);
      to(inBand(".ln.ok"), {{ opacity: 1, strokeDasharray: "8 0", duration: LIGHT, ease }}, at);
      to(inBand(".lb text"), {{ fill: (i, el) => el.dataset.lit, duration: LIGHT, ease }}, at);
      to(inBand(".hx.ok .mg"), {{ fill: "{TEXT}", duration: LIGHT, ease }}, at);
      // Particles run along the solid links in their direction, from the moment the band is lit to the end.
      for (const flow of flows.filter((f) => f.band === band)) {{
        const run = END - (at + LIGHT * 0.6);
        tl.fromTo("#" + flow.id, {{ opacity: 0 }}, {{ opacity: 1, duration: 0.6, ease: "power1.out" }}, at + LIGHT * 0.6);
        tl.fromTo("#" + flow.id, {{ strokeDashoffset: 0 }}, {{ strokeDashoffset: -{SPEED} * run, duration: run, ease: "none" }}, at + LIGHT * 0.6);
      }}
    }}

    // 12 to 15 s: the whole picture, with its legend.
    tl.fromTo("#legend", {{ opacity: 0, y: -6 }}, {{ opacity: 1, y: 0, duration: 0.6, ease: "power2.out" }}, 12.0);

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
    <!-- The architecture, as it is meant to be and as it is today: fifteen seconds, for the video, no sound. The whole
         design appears dashed and dim; what works today lights band by band; the end holds the picture with its legend.
         The same drawing as docs/images/architecture/architecture.svg; both are built by build_architecture.py there. -->
    <div id="root" data-composition-id="main" data-start="0" data-duration="15" data-width="1920" data-height="1080">
      <div id="arch2" data-composition-id="arch2" data-composition-src="compositions/arch2.html"
           data-start="0" data-duration="15" data-track-index="1" data-track-kind="graphics"
           data-width="1920" data-height="1080"></div>
    </div>
    <script>
      window.__timelines["main"] = gsap.timeline({ paused: true });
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
    faces, _ = font_faces(used_chars(body), args.fonts, embed=True)
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1920 1080" width="1920" height="1080" role="img"'
           f' aria-labelledby="arch-title arch-desc">\n'
           f'<title id="arch-title">Constellate: the architecture, what it is meant to be and what works today</title>\n'
           f'<desc id="arch-desc">Four bands. You: the desktop app, the composer where only you approve, your permission to '
           f'the Overseer. The One Harness: Claude Code sessions started by Constellate, the recorder, checks; Codex and '
           f'Copilot designed. Shared memory in Relate: the mind host as the ledger\'s only writer, the workspace ledger, your '
           f'personal store, .mind/; read without the app from single-file stores. The Overseer: notices a replaced rule, '
           f'keeps a session on your plan; finer permissions, budgets and a model-backed Overseer designed. Solid: works '
           f'today. Dashed: built, not yet run. Dashed and dim: designed, next. Drawn in Starchart, a visual notation for '
           f'coding agents. See docs/architecture.md.</desc>\n'
           f'{FONT_NOTICE}\n<style>\n  {faces}\n{STYLE}</style>\n{DEFS}\n'
           f'<rect width="1920" height="1080" fill="{GROUND}"/>\n{body}\n</svg>\n')
    out = os.path.join(HERE, "architecture.svg")
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write(svg)
    print(f"wrote {out} ({len(svg) // 1024} KB)")
    statuses = list(STATUS_ROWS)

    # The film's drawing: the same layout without the title, which the captions replace.
    film_body = draw(film=True)
    verify()
    verify_captions()
    faces, files = font_faces(used_chars(film_body), args.fonts, embed=False)
    os.makedirs(os.path.join(FILM, "compositions"), exist_ok=True)
    os.makedirs(os.path.join(FILM, "assets", "fonts"), exist_ok=True)
    with open(os.path.join(FILM, "compositions", "arch2.html"), "w", encoding="utf-8", newline="\n") as f:
        f.write(film_html(film_body, faces))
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
