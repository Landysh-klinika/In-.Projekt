"""Generate the HandMouse gesture icons.

Writes app/src/HandMouse.App/Assets/GestureIcons.axaml (Avalonia StreamGeometry resources)
and docs/design/gesture-icons-preview.svg (preview sheet). See docs/design/gesture-icons.md.

Icons are composed from simple shapes on a 24x24 grid (capsules for fingers, rounded
rectangles, circles, arrows) and turned into single filled outlines with Skia path ops, so
they work in PathIcon without strokes.

Run from the repository root (one command; skia-python is pinned so the output is
byte-identical):
    uv run --no-project --python 3.12 --with skia-python==144.1
        python docs/design/tools/make_gesture_icons.py
"""

import math
from pathlib import Path

import skia

ROOT = Path(__file__).resolve().parents[3]
AXAML = ROOT / "app" / "src" / "HandMouse.App" / "Assets" / "GestureIcons.axaml"
PREVIEW = ROOT / "docs" / "design" / "gesture-icons-preview.svg"

GAP = 1.0  # clearance around an element that sits on top of another one
SW = 2.0  # outline stroke width
CUT = 1.5  # width of detail cuts in the filled variant

ROUND = skia.Paint.kRound_Cap
RJOIN = skia.Paint.kRound_Join


# ---------- primitives ----------
def op(a, b, kind):
    return skia.Op(a, b, kind)


def union(*paths):
    out = skia.Path()
    for p in paths:
        out = op(out, p, skia.kUnion_PathOp)
    return out


def diff(a, b):
    return op(a, b, skia.kDifference_PathOp)


def inter(a, b):
    return op(a, b, skia.kIntersect_PathOp)


def stroke(path, w, cap=ROUND):
    paint = skia.Paint()
    paint.setStyle(skia.Paint.kStroke_Style)
    paint.setStrokeWidth(w)
    paint.setStrokeCap(cap)
    paint.setStrokeJoin(RJOIN)
    out = skia.Path()
    paint.getFillPath(path, out)
    return skia.Simplify(out)


def expand(shape, d):
    """Shape grown by d on every side."""
    return union(shape, stroke(shape, 2 * d))


def line(*pts):
    p = skia.Path()
    p.moveTo(*pts[0])
    for q in pts[1:]:
        p.lineTo(*q)
    return p


def closed(*pts):
    p = line(*pts)
    p.close()
    return p


def capsule(x1, y1, x2, y2, w):
    return stroke(line((x1, y1), (x2, y2)), w)


def rrect(left, top, right, bottom, rad):
    p = skia.Path()
    p.addRRect(skia.RRect.MakeRectXY(skia.Rect.MakeLTRB(left, top, right, bottom), rad, rad))
    return p


def circle(cx, cy, r):
    p = skia.Path()
    p.addCircle(cx, cy, r)
    return p


def arc(cx, cy, r, start, sweep):
    p = skia.Path()
    p.addArc(skia.Rect.MakeLTRB(cx - r, cy - r, cx + r, cy + r), start, sweep)
    return p


def heart(cx, cy, s):
    """Heart of width ~2s, top lobes at cy - 0.55s, point at cy + 0.85s."""
    p = skia.Path()
    p.moveTo(cx, cy + 0.85 * s)
    p.cubicTo(cx - 0.35 * s, cy + 0.55 * s, cx - 1.0 * s, cy + 0.1 * s, cx - 1.0 * s, cy - 0.35 * s)
    p.cubicTo(cx - 1.0 * s, cy - 0.85 * s, cx - 0.35 * s, cy - 1.05 * s, cx, cy - 0.5 * s)
    p.cubicTo(
        cx + 0.35 * s, cy - 1.05 * s, cx + 1.0 * s, cy - 0.85 * s, cx + 1.0 * s, cy - 0.35 * s
    )
    p.cubicTo(cx + 1.0 * s, cy + 0.1 * s, cx + 0.35 * s, cy + 0.55 * s, cx, cy + 0.85 * s)
    p.close()
    return p


def xf(path, m):
    out = skia.Path(path)
    out.transform(m)
    return out


# ---------- elements ----------
class Body:
    """A filled silhouette (union of shapes) with interior detail lines.

    Outline variant: silhouette contour + details as 2px strokes.
    Filled variant: solid silhouette with details cut out as thin gaps.
    Holes (e.g. a play triangle) are solid in the outline variant and cut out in the filled one.
    Anything drawn earlier is cleared around the silhouette (occlusion).
    """

    def __init__(self, shapes, details=(), occlude=True, holes=()):
        self.shape = union(*shapes)
        self.details = list(details)
        self.occlude = occlude
        self.holes = list(holes)

    def transformed(self, m):
        b = Body([], [xf(d, m) for d in self.details], self.occlude)
        b.shape = xf(self.shape, m)
        b.holes = [xf(h, m) for h in self.holes]
        return b


class Line:
    """A plain stroke (arrows, motion lines), identical in both variants."""

    def __init__(self, path, w=SW, knockout=True, cap=ROUND):
        self.path = path
        self.w = w
        self.knockout = knockout
        self.cap = cap

    def transformed(self, m):
        return Line(xf(self.path, m), self.w, self.knockout, self.cap)


class Solid:
    """A shape filled in both variants (dots, arrow heads)."""

    def __init__(self, shape, knockout=True):
        self.shape = shape
        self.knockout = knockout

    def transformed(self, m):
        return Solid(xf(self.shape, m), self.knockout)


def render(elements, variant):
    out = skia.Path()
    for el in elements:
        if isinstance(el, Body):
            sil = el.shape
            if el.occlude:
                out = diff(out, expand(sil, SW / 2 + GAP))
            if variant == "outline":
                out = union(out, stroke(sil, SW), *[stroke(d, SW) for d in el.details])
                if el.holes:
                    out = union(out, *el.holes)
            else:
                body = expand(sil, SW / 2)
                for d in el.details:
                    body = diff(body, stroke(d, CUT))
                for h in el.holes:
                    body = diff(body, h)
                out = union(out, body)
        elif isinstance(el, Line):
            s = stroke(el.path, el.w, el.cap)
            if el.knockout:
                out = diff(out, expand(s, GAP))
            out = union(out, s)
        elif isinstance(el, Solid):
            if el.knockout:
                out = diff(out, expand(el.shape, GAP))
            out = union(out, el.shape)
    return skia.Simplify(out)


# ---------- hands ----------
FW = 3.25  # finger width


def open_palm():
    tops = [4.25, 2.5, 3.25, 5.75]  # index, middle, ring, pinky
    x0 = 7.25
    shapes = []
    details = []
    for i, top in enumerate(tops):
        left = x0 + i * FW
        shapes.append(rrect(left, top, left + FW, 14, FW / 2))
    for i in range(3):
        x = x0 + (i + 1) * FW
        notch = max(tops[i], tops[i + 1]) + FW / 2
        details.append(line((x, notch - 1.0), (x, 12.5)))
    shapes.append(rrect(x0, 10.5, x0 + 4 * FW, 21.5, 4.5))
    shapes.append(capsule(x0 + 1.5, 17.0, 4.0, 11.0, FW))
    return Body(shapes, details)


def thumbs_up():
    cuff = Body([rrect(2.5, 10.5, 6.0, 21.5, 1.0)])
    ys = [10.5, 14.17, 17.83, 21.5]
    rights = [21.0, 20.5, 19.5]
    shapes = [rrect(8.0, 10.5, 14.0, 21.5, 2.0)]
    details = []
    for i in range(3):
        shapes.append(rrect(10.5, ys[i], rights[i], ys[i + 1], (ys[1] - ys[0]) / 2))
    for i in range(1, 3):
        details.append(line((rights[i] - 1.6, ys[i]), (13.0, ys[i])))
    shapes.append(capsule(10.0, 11.5, 12.0, 4.0, 3.6))
    return [cuff, Body(shapes, details)]


def finger_heart():
    ys = [13.0, 16.0, 19.0, 22.0]
    rights = [20.5, 20.0, 19.0]
    fist = [rrect(8.0, 13.0, 15.0, 22.0, 2.5)]
    details = []
    for i in range(3):
        fist.append(rrect(11.5, ys[i], rights[i], ys[i + 1], 1.5))
    for i in range(1, 3):
        details.append(line((rights[i] - 1.5, ys[i]), (14.0, ys[i])))
    index = capsule(13.0, 14.5, 9.25, 4.0, FW)
    hand = Body(fist + [index], details)
    thumb = Body([capsule(9.5, 16.5, 14.5, 6.0, FW)])
    love = Body([heart(18.75, 5.25, 2.9)])
    m = skia.Matrix()
    m.setTranslate(-1.5, 0.0)
    return [e.transformed(m) for e in (hand, thumb, love)]


def l_hand():
    """Top-left 'L' of the zoom frame: hand in the corner, index right, thumb down."""
    fist = rrect(2.0, 2.0, 9.0, 9.0, 2.75)
    index = rrect(5.0, 2.0, 15.0, 2.0 + FW, FW / 2)
    thumb = rrect(2.0, 5.0, 2.0 + FW, 15.0, FW / 2)
    return Body([fist, index, thumb])


def zoom():
    tl = l_hand()
    m = skia.Matrix()
    m.setRotate(180, 12, 12)
    br = tl.transformed(m)
    lo, hi, h = 8.0, 16.0, 3.0
    diag = [
        Line(line((lo, hi), (hi, lo)), knockout=False),
        Line(line((lo, hi - h), (lo, hi), (lo + h, hi)), knockout=False),
        Line(line((hi - h, lo), (hi, lo), (hi, lo + h)), knockout=False),
    ]
    return [tl, br] + diag


def small_palm(m):
    return open_palm().transformed(m)


def arrow(x1, y1, x2, y2, head=3.0):
    ang = math.atan2(y2 - y1, x2 - x1)
    a1 = ang + math.radians(140)
    a2 = ang - math.radians(140)
    h1 = (x2 + head * math.cos(a1), y2 + head * math.sin(a1))
    h2 = (x2 + head * math.cos(a2), y2 + head * math.sin(a2))
    return [Line(line((x1, y1), (x2, y2))), Line(line(h1, (x2, y2), h2), knockout=False)]


def swipe(direction):
    m = skia.Matrix()
    if direction in ("left", "right"):
        m.setScaleTranslate(0.8, 0.8, 1.6, 5.0)
        palm = small_palm(m)
        if direction == "left":
            arr = arrow(20.0, 3.0, 5.0, 3.0)
        else:
            arr = arrow(4.0, 3.0, 19.0, 3.0)
    else:
        m.setScaleTranslate(0.8, 0.8, -1.4, 3.2)
        palm = small_palm(m)
        if direction == "up":
            arr = arrow(20.5, 20.0, 20.5, 4.0)
        else:
            arr = arrow(20.5, 4.0, 20.5, 20.0)
    return [palm] + arr


def webcam():
    head = Body([circle(12, 10, 7.5)], [circle(12, 10, 3.0)])
    lens = Solid(circle(12, 10, 1.0), knockout=False)
    stand = Line(line((8.5, 21.5), (15.5, 21.5)))
    neck = Line(line((12, 17.5), (12, 21.5)), knockout=False)
    return [neck, stand, head, lens]


def camera_off():
    return webcam() + [Line(line((3.5, 3.0), (20.5, 20.0)))]


def hand_present():
    m = skia.Matrix()
    m.setScaleTranslate(0.68, 0.68, 4.0, 3.9)
    palm = small_palm(m)
    c = 6.0
    corners = [
        line((2.5, 2.5 + c), (2.5, 2.5), (2.5 + c, 2.5)),
        line((21.5 - c, 2.5), (21.5, 2.5), (21.5, 2.5 + c)),
        line((21.5, 21.5 - c), (21.5, 21.5), (21.5 - c, 21.5)),
        line((2.5 + c, 21.5), (2.5, 21.5), (2.5, 21.5 - c)),
    ]
    return [Line(p, knockout=False) for p in corners] + [palm]


def low_light():
    ring = Line(circle(12, 12, 4.5), knockout=False)
    half = skia.Path()
    half.addArc(skia.Rect.MakeLTRB(7.5, 7.5, 16.5, 16.5), 90, 180)
    half.close()
    dots = []
    for k in range(8):
        a = math.radians(45 * k)
        dots.append(Solid(circle(12 + 8.5 * math.cos(a), 12 + 8.5 * math.sin(a), 1.25)))
    return [ring, Solid(half, knockout=False)] + dots


# ---------- file types (file explorer) ----------
def folder():
    tab = rrect(2.5, 3.5, 10.5, 10.0, 1.5)
    slope = closed((8.5, 3.5), (10.0, 3.5), (12.5, 6.5), (8.5, 6.5))
    back = rrect(2.5, 6.5, 21.5, 20.0, 2.0)
    return [Body([tab, slope, back], [line((2.5, 10.0), (21.5, 10.0))])]


def document():
    page = closed((5.0, 2.5), (14.0, 2.5), (19.0, 7.5), (19.0, 21.5), (5.0, 21.5))
    fold = line((14.0, 2.5), (14.0, 7.5), (19.0, 7.5))
    text = [
        line((8.5, 12.0), (15.5, 12.0)),
        line((8.5, 15.0), (15.5, 15.0)),
        line((8.5, 18.0), (12.5, 18.0)),
    ]
    return [Body([page], [fold] + text)]


def image():
    frame = rrect(2.5, 4.0, 21.5, 20.0, 2.5)
    sun = circle(16.0, 9.0, 1.75)
    hills = line((2.5, 18.0), (9.0, 11.5), (14.5, 17.0), (16.5, 15.0), (20.0, 18.5))
    return [Body([frame], [sun, hills])]


def video():
    frame = rrect(2.5, 4.5, 21.5, 19.5, 3.0)
    play = closed((10.0, 8.75), (10.0, 15.25), (15.5, 12.0))
    play = expand(play, 0.6)
    return [Body([frame], holes=[play])]


def audio():
    heads = [Body([circle(7.5, 18.0, 3.0)], occlude=False)]
    heads.append(Body([circle(17.5, 16.0, 3.0)], occlude=False))
    stems = [
        Line(line((10.5, 18.0), (10.5, 6.5)), knockout=False),
        Line(line((20.5, 16.0), (20.5, 4.5)), knockout=False),
    ]
    beam = Solid(expand(closed((10.5, 5.5), (20.5, 3.5), (20.5, 6.5), (10.5, 8.5)), 0.5), False)
    return heads + stems + [beam]


ICONS = {
    "open_palm": lambda: [open_palm()],
    "swipe_left": lambda: swipe("left"),
    "swipe_right": lambda: swipe("right"),
    "swipe_up": lambda: swipe("up"),
    "swipe_down": lambda: swipe("down"),
    "thumbs_up": thumbs_up,
    "thumbs_down": None,
    "heart": finger_heart,
    "zoom": zoom,
    "camera_on": webcam,
    "camera_off": camera_off,
    "hand_present": hand_present,
    "low_light": low_light,
    "folder": folder,
    "document": document,
    "image": image,
    "video": video,
    "audio": audio,
}


def build(name, variant):
    if name == "thumbs_down":
        m = skia.Matrix()
        m.setScaleTranslate(1, -1, 0, 24)
        return xf(build("thumbs_up", variant), m)
    return render(ICONS[name](), variant)


# ---------- output ----------
def fmt(v):
    s = f"{v:.2f}".rstrip("0").rstrip(".")
    if s == "-0":
        s = "0"
    return s


def to_svg_d(path):
    parts = []
    it = skia.Path.Iter(path, False)
    while True:
        verb, pts = it.next()
        if verb == skia.Path.kDone_Verb:
            break
        if verb == skia.Path.kMove_Verb:
            parts.append(f"M{fmt(pts[0].x())},{fmt(pts[0].y())}")
        elif verb == skia.Path.kLine_Verb:
            parts.append(f"L{fmt(pts[1].x())},{fmt(pts[1].y())}")
        elif verb == skia.Path.kQuad_Verb:
            parts.append(
                f"Q{fmt(pts[1].x())},{fmt(pts[1].y())} {fmt(pts[2].x())},{fmt(pts[2].y())}"
            )
        elif verb == skia.Path.kConic_Verb:
            w = it.conicWeight()
            k = 4 * w / (3 * (1 + w))
            p0, p1, p2 = pts[0], pts[1], pts[2]
            c1 = (p0.x() + k * (p1.x() - p0.x()), p0.y() + k * (p1.y() - p0.y()))
            c2 = (p2.x() + k * (p1.x() - p2.x()), p2.y() + k * (p1.y() - p2.y()))
            parts.append(
                f"C{fmt(c1[0])},{fmt(c1[1])} {fmt(c2[0])},{fmt(c2[1])} {fmt(p2.x())},{fmt(p2.y())}"
            )
        elif verb == skia.Path.kCubic_Verb:
            parts.append(
                f"C{fmt(pts[1].x())},{fmt(pts[1].y())} {fmt(pts[2].x())},{fmt(pts[2].y())} "
                f"{fmt(pts[3].x())},{fmt(pts[3].y())}"
            )
        elif verb == skia.Path.kClose_Verb:
            parts.append("Z")
    return "".join(parts)


NAMES = list(ICONS)
VARIANTS = ["outline", "filled"]


def main():
    data = {(n, v): to_svg_d(build(n, v)) for n in NAMES for v in VARIANTS}

    # ---- AXAML ----
    # Empty contours at the grid corners pin the geometry bounds to 0,0-24,24, so PathIcon
    # (which stretches its Data uniformly) keeps the 24x24 layout and padding.
    FRAME = "M0,0Z M24,24Z "
    lines = [
        '<ResourceDictionary xmlns="https://github.com/avaloniaui"',
        '                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">',
        "  <!--",
        "    Gesture, state and file-type icons. See docs/design/gesture-icons.md.",
        "    24x24 design grid, single colour, even-odd fill: use with",
        '      <PathIcon Data="{StaticResource Icon.thumbs_up}" Width="24" Height="24" />',
        "    and the colour follows Foreground, so the icons work in light and dark themes.",
        "    Variants: Icon.<name> = outline (2px strokes), Icon.<name>.filled = solid.",
        "    Each path starts with empty contours at 0,0 and 24,24: they draw nothing but keep",
        "    the geometry bounds at the full 24x24 grid, so every icon keeps its padding.",
        "    Generated by docs/design/tools/make_gesture_icons.py - edit the script and rerun it,",
        "    do not edit the path data by hand.",
        "  -->",
    ]
    for v in VARIANTS:
        lines.append("")
        lines.append(f"  <!-- {v.capitalize()} variant -->")
        for n in NAMES:
            key = f"Icon.{n}" if v == "outline" else f"Icon.{n}.filled"
            lines.append(f'  <StreamGeometry x:Key="{key}">{FRAME}{data[(n, v)]}</StreamGeometry>')
    lines.append("</ResourceDictionary>")
    open(AXAML, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")

    # ---- preview SVG ----
    CELL = 104
    LEFT = 92
    W = LEFT + CELL * len(NAMES) + 16
    ROW = 118
    PANEL = 30 + ROW * len(VARIANTS)
    H = 56 + 2 * PANEL + 24
    out = [
        '<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink"'
        f' width="{W}" height="{H}" viewBox="0 0 {W} {H}"'
        ' font-family="Segoe UI, Arial, sans-serif">',
        "  <!-- Generated preview of app/src/HandMouse.App/Assets/GestureIcons.axaml -->",
        "  <defs>",
    ]
    for (n, v), d in data.items():
        out.append(f'    <path id="{n}.{v}" fill-rule="evenodd" d="{d}"/>')
    out.append("  </defs>")
    out.append(f'  <rect width="{W}" height="{H}" fill="#ffffff"/>')
    out.append(
        '  <text x="16" y="32" font-size="20" font-weight="600" fill="#111">'
        "HandMouse gesture icons: outline vs filled, 24 px and 64 px, light and dark theme</text>"
    )
    for pi, (bg, fg, sub, title) in enumerate(
        (
            ("#ffffff", "#1b1b1f", "#666", "Light theme"),
            ("#202024", "#f2f2f5", "#aaa", "Dark theme"),
        )
    ):
        y0 = 56 + pi * (PANEL + 12)
        out.append(f'  <g transform="translate(0,{y0})">')
        out.append(
            f'    <rect x="8" y="0" width="{W - 16}" height="{PANEL}" rx="8"'
            f' fill="{bg}" stroke="#ccc"/>'
        )
        out.append(
            f'    <text x="20" y="20" font-size="13" font-weight="600" fill="{fg}">{title}</text>'
        )
        for vi, v in enumerate(VARIANTS):
            ry = 30 + vi * ROW
            out.append(f'    <text x="20" y="{ry + 44}" font-size="13" fill="{fg}">{v}</text>')
            for ni, n in enumerate(NAMES):
                x = LEFT + ni * CELL
                ref = f"#{n}.{v}"
                use = f'    <use xlink:href="{ref}" href="{ref}" fill="{fg}"'
                out.append(f'{use} transform="translate({x},{ry + 20})"/>')
                out.append(f'{use} transform="translate({x + 30},{ry}) scale({64 / 24:.4f})"/>')
                out.append(
                    f'    <text x="{x + 47}" y="{ry + 82}" font-size="11"'
                    f' text-anchor="middle" fill="{sub}">{n}</text>'
                )
        out.append("  </g>")
    out.append("</svg>")
    open(PREVIEW, "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n")
    print(f"wrote {AXAML}")
    print(f"wrote {PREVIEW}")


if __name__ == "__main__":
    main()
