"""Generate the HandMouse application icon in the style of the gesture icons.

The glyph is built from the same primitives as docs/design/tools/make_gesture_icons.py (24x24
grid, 2px outlines, the same open palm) and drawn white on a rounded coloured tile.

    uv run --no-project --python 3.12 --with skia-python==144.1
        python docs/design/tools/make_app_icon.py [--preview]

--preview writes docs/design/app-icon-options.png (all concepts side by side) instead of the icon
files. Without it the chosen concept is written to app/src/HandMouse.App/Assets/app.ico
(16-256 px) and docs/design/app-icon.png (256 px).
"""

import io
import struct
import sys
from pathlib import Path

import skia

sys.path.insert(0, str(Path(__file__).resolve().parent))
import make_gesture_icons as g  # noqa: E402

ROOT = Path(__file__).resolve().parents[3]
ICO = ROOT / "app" / "src" / "HandMouse.App" / "Assets" / "app.ico"
PNG = ROOT / "docs" / "design" / "app-icon.png"
OPTIONS = ROOT / "docs" / "design" / "app-icon-options.png"

TILE_TOP = 0xFF4F7BFF  # tile gradient, top-left
TILE_BOTTOM = 0xFF2B4FD8  # bottom-right
GLYPH = 0xFFFFFFFF


def palm(scale, dx, dy):
    m = skia.Matrix()
    m.setScaleTranslate(scale, scale, dx, dy)
    return g.open_palm().transformed(m)


def waves(cx, cy, radii, start=-80, sweep=70):
    """Wireless arcs to the upper right of (cx, cy)."""
    return [g.Line(g.arc(cx, cy, r, start, sweep), knockout=False) for r in radii]


def cursor(x, y, s):
    """Mouse arrow with its tip at (x, y), size s."""
    pts = [(0, 0), (0, 10), (2.6, 7.6), (4.4, 11.6), (6.0, 10.9), (4.3, 7.0), (7.6, 7.0)]
    p = g.closed(*[(x + px * s, y + py * s) for px, py in pts])
    return g.Body([p])


def concept_waves():
    """Open palm sending a wireless signal: the 'wireless mouse from hands'."""
    return [palm(0.82, -1.2, 3.6)] + waves(14.5, 9.5, (4.0, 7.0), start=-75, sweep=60)


def concept_cursor():
    """Open palm with a mouse cursor in front of it."""
    return [palm(0.9, -2.0, 0.6), cursor(13.2, 9.8, 0.95)]


def concept_both():
    """Open palm, a cursor and a wireless arc."""
    return [palm(0.8, -2.0, 3.8), cursor(14.0, 11.6, 0.8)] + waves(13.0, 8.0, (4.0,), -70, 55)


CONCEPTS = {"waves": concept_waves, "cursor": concept_cursor, "both": concept_both}
CHOSEN = "cursor"


def glyph_path(name, size):
    """Glyph path in pixels for an icon of `size` px (outline style; thicker strokes when small)."""
    if size <= 24:
        sw_old = g.SW
        g.SW = 2.6  # 2px strokes vanish at 16 px
        try:
            path = g.render(CONCEPTS[name](), "outline")
        finally:
            g.SW = sw_old
    else:
        path = g.render(CONCEPTS[name](), "outline")
    m = skia.Matrix()
    pad = size * 0.16  # glyph inside the tile
    k = (size - 2 * pad) / 24.0
    m.setScaleTranslate(k, k, pad, pad)
    return g.xf(path, m)


def draw(canvas, name, size, x=0.0, y=0.0):
    canvas.save()
    canvas.translate(x, y)
    tile = skia.Paint(AntiAlias=True)
    tile.setShader(
        skia.GradientShader.MakeLinear(
            [skia.Point(0, 0), skia.Point(size, size)], [TILE_TOP, TILE_BOTTOM]
        )
    )
    canvas.drawRoundRect(skia.Rect.MakeWH(size, size), size * 0.22, size * 0.22, tile)
    fill = skia.Paint(AntiAlias=True, Color=GLYPH)
    path = glyph_path(name, size)
    path.setFillType(skia.PathFillType.kEvenOdd)
    canvas.drawPath(path, fill)
    canvas.restore()


def png_bytes(name, size):
    surface = skia.Surface(size, size)
    canvas = surface.getCanvas()
    canvas.clear(skia.ColorTRANSPARENT)
    draw(canvas, name, size)
    return surface.makeImageSnapshot().encodeToData().bytes()


def write_ico(name, path, sizes=(16, 24, 32, 48, 64, 128, 256)):
    """ICO with PNG-compressed entries (supported by Windows Vista+)."""
    images = [png_bytes(name, s) for s in sizes]
    header = struct.pack("<HHH", 0, 1, len(sizes))
    offset = 6 + 16 * len(sizes)
    entries = b""
    for s, data in zip(sizes, images):
        dim = 0 if s >= 256 else s
        entries += struct.pack("<BBBBHHII", dim, dim, 0, 0, 1, 32, len(data), offset)
        offset += len(data)
    path.write_bytes(header + entries + b"".join(images))


def preview():
    sizes = [256, 64, 32, 16]
    gap = 24
    col = 256 + gap
    w = gap + col * len(CONCEPTS)
    h = 256 + 64 + 3 * gap + 40
    surface = skia.Surface(w, h)
    canvas = surface.getCanvas()
    canvas.clear(0xFFF4F4F6)
    font = skia.Font(skia.Typeface("Segoe UI"), 18)
    text = skia.Paint(AntiAlias=True, Color=0xFF222222)
    for i, name in enumerate(CONCEPTS):
        x0 = gap + i * col
        canvas.drawString(f"{i + 1}. {name}", x0, 26, font, text)
        draw(canvas, name, 256, x0, 40)
        x = x0
        for s in sizes[1:]:
            draw(canvas, name, s, x, 40 + 256 + gap)
            x += s + gap
    OPTIONS.write_bytes(surface.makeImageSnapshot().encodeToData().bytes())
    print(f"wrote {OPTIONS}")


def main():
    if "--preview" in sys.argv:
        preview()
        return
    write_ico(CHOSEN, ICO)
    PNG.write_bytes(png_bytes(CHOSEN, 256))
    print(f"wrote {ICO}")
    print(f"wrote {PNG}")


if __name__ == "__main__":
    main()
