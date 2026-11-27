"""
UI icons for Knot Loose (Direction A), and a placeholder Kamo until the final character art (PLAN.md, M7).

    python Tools/make_icons.py   ->  KnotLoose/Assets/_Game/Resources/UI/*.png

Icons are white on transparent (the game tints them), 160 x 160, drawn at 4x and scaled down for smooth edges.
kamo_*.png (placeholder, only with the "kamo" argument; make_branding.py draws the real Kamo) are in colour.
"""
import math
import os

from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "KnotLoose", "Assets", "_Game", "Resources", "UI")
S = 160          # final size
K = 4            # supersampling
W = S * K
WHITE = (255, 255, 255, 255)
INK = (42, 33, 64, 255)


def canvas():
    im = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def save(im, name):
    im.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))


def u(v):
    """Design units (0..160) to supersampled pixels."""
    return v * K


def line(d, pts, width, fill=WHITE):
    pts = [(u(x), u(y)) for x, y in pts]
    d.line(pts, fill=fill, width=u(width), joint="curve")
    r = u(width) / 2
    for x, y in (pts[0], pts[-1]):
        d.ellipse((x - r, y - r, x + r, y + r), fill=fill)


def heart_points(cx, cy, size):
    pts = []
    for i in range(200):
        t = math.pi * 2 * i / 200
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((u(cx + x * size / 34), u(cy - y * size / 34)))
    return pts


def icon_heart(filled=True):
    im, d = canvas()
    if filled:
        d.polygon(heart_points(80, 84, 120), fill=WHITE)
    else:
        d.polygon(heart_points(80, 84, 120), fill=WHITE)
        d.polygon(heart_points(80, 84, 78), fill=(0, 0, 0, 0))
    return im


def icon_pause():
    im, d = canvas()
    for x in (52, 108):
        d.rounded_rectangle((u(x - 12), u(36), u(x + 12), u(124)), radius=u(10), fill=WHITE)
    return im


def icon_snip():
    im, d = canvas()
    # two handles (rings) at the bottom, blades crossing up to the top
    for cx in (52, 108):
        d.ellipse((u(cx - 22), u(100), u(cx + 22), u(144)), outline=WHITE, width=u(11))
    line(d, [(64, 104), (112, 22)], 13)
    line(d, [(96, 104), (48, 22)], 13)
    d.ellipse((u(74), u(68), u(86), u(80)), fill=(0, 0, 0, 0))
    return im


def lens(cx, cy, half_w, half_h, n=120):
    """A pointed almond: sine-shaped lids meeting at sharp corners."""
    top = [(u(cx - half_w + 2 * half_w * i / n), u(cy - half_h * math.sin(math.pi * i / n))) for i in range(n + 1)]
    bottom = [(u(cx + half_w - 2 * half_w * i / n), u(cy + half_h * math.sin(math.pi * i / n))) for i in range(n + 1)]
    return top + bottom


def icon_peek():
    im, d = canvas()
    d.polygon(lens(80, 80, 72, 46), fill=WHITE)
    d.polygon(lens(80, 80, 56, 32), fill=(0, 0, 0, 0))
    d.ellipse((u(58), u(58), u(102), u(102)), fill=WHITE)
    return im


def icon_mend():
    im, d = canvas()
    d.polygon(heart_points(70, 90, 112), fill=WHITE)
    d.polygon(heart_points(70, 90, 72), fill=(0, 0, 0, 0))
    # plus
    d.ellipse((u(98), u(14), u(152), u(68)), fill=(0, 0, 0, 0))
    d.rounded_rectangle((u(119), u(22), u(131), u(60)), radius=u(5), fill=WHITE)
    d.rounded_rectangle((u(106), u(35), u(144), u(47)), radius=u(5), fill=WHITE)
    return im


def icon_star():
    im, d = canvas()
    pts = []
    for i in range(10):
        r = 70 if i % 2 == 0 else 30
        a = -math.pi / 2 + i * math.pi / 5
        pts.append((u(80 + r * math.cos(a)), u(86 + r * math.sin(a))))
    d.polygon(pts, fill=WHITE)
    return im


def icon_retry():
    im, d = canvas()
    d.arc((u(26), u(26), u(134), u(134)), 40, 330, fill=WHITE, width=u(16))
    d.polygon([(u(118), u(16)), (u(140), u(66)), (u(90), u(60))], fill=WHITE)
    return im


def icon_play():
    im, d = canvas()
    d.polygon([(u(48), u(28)), (u(130), u(80)), (u(48), u(132))], fill=WHITE)
    return im


def icon_coin():
    im, d = canvas()
    d.ellipse((u(14), u(14), u(146), u(146)), fill=WHITE)
    d.ellipse((u(30), u(30), u(130), u(130)), outline=(0, 0, 0, 0), width=u(6))
    d.polygon([(u(80), u(48)), (u(104), u(80)), (u(80), u(112)), (u(56), u(80))], fill=(0, 0, 0, 0))
    return im


def icon_gear():
    im, d = canvas()
    cx = cy = u(80)
    for i in range(8):
        a = i * math.pi / 4
        pts = []
        for da, r in ((-0.2, 50), (-0.13, 68), (0.13, 68), (0.2, 50)):
            pts.append((cx + u(r) * math.cos(a + da), cy + u(r) * math.sin(a + da)))
        d.polygon(pts, fill=WHITE)
    d.ellipse((cx - u(54), cy - u(54), cx + u(54), cy + u(54)), fill=WHITE)
    d.ellipse((cx - u(22), cy - u(22), cx + u(22), cy + u(22)), fill=(0, 0, 0, 0))
    return im


def icon_shop():
    im, d = canvas()
    d.rounded_rectangle((u(26), u(56), u(134), u(144)), radius=u(14), fill=WHITE)
    d.arc((u(52), u(18), u(108), u(86)), 180, 360, fill=WHITE, width=u(12))
    d.ellipse((u(50), u(72), u(64), u(86)), fill=(0, 0, 0, 0))
    d.ellipse((u(96), u(72), u(110), u(86)), fill=(0, 0, 0, 0))
    return im


def icon_book():
    im, d = canvas()
    # Two pages open like a book, a spine down the middle.
    d.polygon([(u(14), u(36)), (u(74), u(46)), (u(74), u(138)), (u(14), u(128))], fill=WHITE)
    d.polygon([(u(86), u(46)), (u(146), u(36)), (u(146), u(128)), (u(86), u(138))], fill=WHITE)
    for y in (66, 86, 106):
        d.line([(u(26), u(y - 4)), (u(62), u(y + 2))], fill=(0, 0, 0, 0), width=u(6))
        d.line([(u(98), u(y + 2)), (u(134), u(y - 4))], fill=(0, 0, 0, 0), width=u(6))
    return im


def icon_daily():
    im, d = canvas()
    d.rounded_rectangle((u(18), u(30), u(142), u(146)), radius=u(18), fill=WHITE)
    d.rectangle((u(18), u(62), u(142), u(70)), fill=(0, 0, 0, 0))
    for x in (50, 110):
        d.rounded_rectangle((u(x - 7), u(14), u(x + 7), u(46)), radius=u(7), fill=WHITE)
    # A star on today.
    pts = []
    for i in range(10):
        r = 30 if i % 2 == 0 else 13
        a = -math.pi / 2 + i * math.pi / 5
        pts.append((u(80 + r * math.cos(a)), u(108 + r * math.sin(a))))
    d.polygon(pts, fill=(0, 0, 0, 0))
    return im


def kamo(expression="happy"):
    """Placeholder Kamo: a round white seagull head with an orange beak and a sailor cap with a blue band."""
    im, d = canvas()
    ow = u(6)
    # head
    d.ellipse((u(22), u(40), u(138), u(150)), fill=WHITE, outline=INK, width=ow)
    # cap: white crown, blue band, little brim
    d.chord((u(36), u(14), u(124), u(92)), 180, 360, fill=WHITE, outline=INK, width=ow)
    d.rounded_rectangle((u(32), u(46), u(128), u(64)), radius=u(6), fill=(47, 91, 217, 255), outline=INK, width=ow)
    # eyes
    if expression == "happy":
        d.arc((u(50), u(82), u(72), u(102)), 200, 340, fill=INK, width=u(6))
        d.arc((u(90), u(82), u(112), u(102)), 200, 340, fill=INK, width=u(6))
    else:
        d.ellipse((u(56), u(82), u(68), u(96)), fill=INK)
        d.ellipse((u(94), u(82), u(106), u(96)), fill=INK)
    # beak
    d.polygon([(u(62), u(106)), (u(100), u(106)), (u(81), u(132))], fill=(255, 154, 46, 255), outline=INK)
    d.line([(u(62), u(106)), (u(100), u(106)), (u(81), u(132)), (u(62), u(106))], fill=INK, width=u(4), joint="curve")
    # cheeks
    d.ellipse((u(38), u(104), u(54), u(114)), fill=(255, 170, 170, 200))
    d.ellipse((u(108), u(104), u(124), u(114)), fill=(255, 170, 170, 200))
    return im


def main():
    os.makedirs(OUT, exist_ok=True)
    icons = {
        "icon_heart": icon_heart(True),
        "icon_heart_empty": icon_heart(False),
        "icon_pause": icon_pause(),
        "icon_snip": icon_snip(),
        "icon_peek": icon_peek(),
        "icon_mend": icon_mend(),
        "icon_star": icon_star(),
        "icon_retry": icon_retry(),
        "icon_play": icon_play(),
        "icon_coin": icon_coin(),
        "icon_gear": icon_gear(),
        "icon_shop": icon_shop(),
        "icon_book": icon_book(),
        "icon_daily": icon_daily(),
    }
    # The placeholder Kamo only on request: Tools/make_branding.py draws the real one into the same files.
    if "kamo" in __import__("sys").argv[1:]:
        icons["kamo_happy"] = kamo("happy")
        icons["kamo_thinking"] = kamo("thinking")
    for name, im in icons.items():
        save(im, name)
    print(f"{len(icons)} images in {OUT}")


if __name__ == "__main__":
    main()
