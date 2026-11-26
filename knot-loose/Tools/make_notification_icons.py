"""
Android notification icons for Knot Loose.
- Small (status bar): a white silhouette on transparency, as Android requires: a figure-eight knot with an arrowhead,
  drawn thick so it still reads at 24 px.
- Large: the app icon at 256 px.
Usage: python Tools/make_notification_icons.py   (run from the knot-loose folder)
"""
import math
import os

from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BRANDING = os.path.join(ROOT, "KnotLoose", "Assets", "_Game", "Branding")
SS = 4
N = 256


def small_icon():
    n = N * SS
    im = Image.new("L", (n, n), 0)
    d = ImageDraw.Draw(im)
    w = 30 * SS
    # A Lissajous figure eight, standing up: x = sin(2t), y = sin(t). Its two strands cross in the middle at about
    # +-30 degrees; the one running down to the right passes under (a gap), the other over.
    ax, ay, cx, cy = 76, 90, 122, 120
    pts = [((cx + ax * math.sin(2 * math.radians(i))) * SS, (cy + ay * math.sin(math.radians(i))) * SS) for i in range(0, 361, 2)]
    d.line(pts, fill=255, width=w, joint="curve")
    v = (2 * ax, -ay)         # the strand on top: its tangent at t = 180 degrees
    def seg(t, half):
        l = math.hypot(*t)
        return [((cx - t[0] / l * half) * SS, (cy - t[1] / l * half) * SS), ((cx + t[0] / l * half) * SS, (cy + t[1] / l * half) * SS)]
    d.line(seg(v, 36), fill=0, width=int(w * 1.8))   # the gap round the strand on top
    d.line(seg(v, 44), fill=255, width=w)
    # A tail with an arrowhead at the bottom right: the rope pulling free.
    d.line([(150 * SS, 210 * SS), (206 * SS, 228 * SS)], fill=255, width=w)
    d.polygon([(250 * SS, 242 * SS), (196 * SS, 204 * SS), (184 * SS, 252 * SS)], fill=255)
    alpha = im.resize((N, N), Image.LANCZOS)
    out = Image.new("RGBA", (N, N), (255, 255, 255, 0))
    out.putalpha(alpha)
    return out


def main():
    small_icon().save(os.path.join(BRANDING, "Notification_Small.png"))
    large = Image.open(os.path.join(BRANDING, "KnotLoose_Icon.png")).convert("RGB").resize((N, N), Image.LANCZOS)
    large.save(os.path.join(BRANDING, "Notification_Large.png"))
    print("wrote Notification_Small.png and Notification_Large.png")


if __name__ == "__main__":
    main()
