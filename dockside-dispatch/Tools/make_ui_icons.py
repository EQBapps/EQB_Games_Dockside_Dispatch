"""
Outline UI icons added in 0.8.0, drawn to match the existing set in Resources/UI (white, rounded strokes, 192 px,
tinted in game by UiFactory.Icon):

    python Tools/make_ui_icons.py   ->  icon_music_on/off, icon_vibrate_on/off, icon_shop
"""
import math
import os

from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "DocksideDispatch", "Assets", "_Game", "Resources", "UI")
S = 4                  # supersampling
SIZE = 192
W = 13                 # stroke width at 192 px, as in the existing icons


class Pen:
    def __init__(self):
        self.im = Image.new("RGBA", (SIZE * S, SIZE * S), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)

    def line(self, pts, w=W):
        pts = [(x * S, y * S) for x, y in pts]
        self.d.line(pts, fill="white", width=w * S, joint="curve")
        for x, y in (pts[0], pts[-1]):
            r = w * S / 2
            self.d.ellipse((x - r, y - r, x + r, y + r), fill="white")

    def rrect(self, x0, y0, x1, y1, r, w=W):
        self.d.rounded_rectangle((x0 * S, y0 * S, x1 * S, y1 * S), r * S, outline="white", width=w * S)

    def disc(self, cx, cy, r):
        self.d.ellipse(((cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S), fill="white")

    def ring(self, cx, cy, r, w=W):
        self.d.ellipse(((cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S), outline="white", width=w * S)

    def arc(self, cx, cy, r, a0, a1, w=W):
        pts = [(cx + r * math.cos(math.radians(a)), cy + r * math.sin(math.radians(a))) for a in range(a0, a1 + 1, 4)]
        self.line(pts, w)

    def save(self, name):
        self.im.resize((SIZE, SIZE), Image.LANCZOS).save(os.path.join(OUT, f"icon_{name}.png"))
        print("wrote", name)


def music(on):
    p = Pen()
    # Two beamed notes.
    p.line([(76, 128), (76, 50), (150, 36), (150, 114)])
    p.line([(76, 66), (150, 52)])
    for cx, cy in ((60, 132), (134, 118)):
        p.d.ellipse(((cx - 22) * S, (cy - 16) * S, (cx + 22) * S, (cy + 16) * S), fill="white")
    if not on:
        p.line([(34, 34), (158, 158)], w=W + 2)
    p.save("music_on" if on else "music_off")


def vibrate(on):
    p = Pen()
    p.rrect(66, 34, 126, 158, 14)
    p.line([(88, 138), (104, 138)], w=10)
    if on:
        for side in (-1, 1):
            x = 96 + side * 50
            p.line([(x, 64), (x + side * 10, 80), (x, 96), (x + side * 10, 112), (x, 128)], w=10)
    else:
        p.line([(34, 34), (158, 158)], w=W + 2)
    p.save("vibrate_on" if on else "vibrate_off")


def shop():
    p = Pen()
    p.line([(44, 66), (148, 66), (156, 158), (36, 158), (44, 66)])
    p.arc(96, 64, 28, 180, 360)
    p.save("shop")


if __name__ == "__main__":
    music(True); music(False); vibrate(True); vibrate(False); shop()
