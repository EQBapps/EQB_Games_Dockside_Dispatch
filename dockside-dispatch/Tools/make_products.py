"""
Play product images for the 0.8.0 shop: 1080 x 1080, 32-bit PNG, no text, promotions or branding.

    python Tools/make_products.py   ->  store/play/iap/product_<id>_1080.png

The game's golden-hour harbour (the Premium image's sky, sun and sea), with the goods on the quay:
starter_bundle  an open container spilling coins, and the three boosters as tokens (Extra Berth, Crane Lift, Undo)
coins_small     a pallet with a few stacks of coins
coins_medium    a wooden crate brimming with coins
coins_large     a shipping container overflowing with coins, stacks either side
Rendered by headless Edge from SVG.
"""
import os
import subprocess
import tempfile
import time

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "store", "play", "iap")
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
INK = "#3A2E2B"
GOLD, GOLD_DARK, GOLD_LIGHT = "#F7C431", "#C9952A", "#FFE79A"


def background():
    return f"""
  <defs>
    <linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="#B8679C"/><stop offset="0.55" stop-color="#F08A7E"/><stop offset="1" stop-color="#FFC28A"/>
    </linearGradient>
  </defs>
  <rect width="1024" height="1024" fill="url(#sky)"/>
  <circle cx="512" cy="600" r="300" fill="#FFE3A3" opacity="0.85"/>
  <rect x="0" y="760" width="1024" height="264" fill="#2AA79B"/>
  <rect x="0" y="760" width="1024" height="18" fill="#7FD3C8"/>
  <path d="M 120 860 h 140 M 640 890 h 180 M 300 950 h 120 M 820 960 h 120" stroke="#9BE0D6" stroke-width="10" stroke-linecap="round"/>
  <!-- the quay -->
  <rect x="-20" y="700" width="1064" height="80" fill="#E9C08E" stroke="{INK}" stroke-width="14"/>
  <rect x="-20" y="764" width="1064" height="16" fill="#C48F5C"/>"""


def coin(x, y, r=46, tilt=0.6):
    ry = r * tilt
    return (f'<ellipse cx="{x}" cy="{y + r * 0.18}" rx="{r + 7}" ry="{ry + 7}" fill="{INK}"/>'
            f'<ellipse cx="{x}" cy="{y + r * 0.14}" rx="{r}" ry="{ry}" fill="{GOLD_DARK}"/>'
            f'<ellipse cx="{x}" cy="{y}" rx="{r}" ry="{ry}" fill="{GOLD}"/>'
            f'<ellipse cx="{x}" cy="{y}" rx="{r * 0.6}" ry="{ry * 0.6}" fill="none" stroke="{GOLD_DARK}" stroke-width="{max(5, r * 0.12):.0f}"/>'
            f'<path d="M {x - r * 0.55} {y - ry * 0.3} Q {x - r * 0.3} {y - ry * 0.8} {x + r * 0.1} {y - ry * 0.82}" fill="none" stroke="{GOLD_LIGHT}" stroke-width="{max(4, r * 0.1):.0f}" stroke-linecap="round"/>')


def stack(x, base, n, r=46):
    return "".join(coin(x, base - i * r * 0.34, r) for i in range(n))


def heap(cx, top, w, rows, r=44):
    """A mound of coins: rows from the widest at the bottom to one on top."""
    out = []
    for i in range(rows):
        n = rows - i + 1
        y = top + (rows - 1 - i) * r * 0.62
        for k in range(n):
            x = cx + (k - (n - 1) / 2) * (w / max(rows, 1)) * 0.9
            out.append(coin(x, y, r))
    return "".join(out)


def container(x, y, w, h, color, dark, open_doors=False):
    ribs = "".join(f'<rect x="{x + 18 + i * (w - 36) / 8:.0f}" y="{y + 16}" width="10" height="{h - 32}" rx="4" fill="{dark}" opacity="0.55"/>' for i in range(9))
    doors = ""
    if open_doors:
        doors = (f'<rect x="{x - 70}" y="{y + 6}" width="76" height="{h - 12}" rx="8" fill="{color}" stroke="{INK}" stroke-width="12" transform="skewY(-8) translate(0 {y * 0.14:.0f})"/>'
                 f'<rect x="{x + w - 6}" y="{y + 6}" width="76" height="{h - 12}" rx="8" fill="{color}" stroke="{INK}" stroke-width="12" transform="skewY(8) translate(0 {-(x + w) * 0.14:.0f})"/>')
    return (doors + f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="16" fill="{color}" stroke="{INK}" stroke-width="14"/>' + ribs
            + f'<rect x="{x}" y="{y}" width="{w}" height="26" rx="12" fill="{dark}" opacity="0.5"/>')


def token(x, y, color, kind):
    """A booster as a round token, with the game's icon shape in white."""
    inner = {
        "berth": f'<path d="M {x - 30} {y} h 60 M {x} {y - 30} v 60" stroke="#fff" stroke-width="16" stroke-linecap="round"/>',
        "crane": f'<path d="M {x} {y - 34} v 30 q 0 22 -20 22 q -14 0 -16 -14" fill="none" stroke="#fff" stroke-width="14" stroke-linecap="round"/>',
        "undo": f'<path d="M {x + 26} {y + 24} q 6 -46 -40 -40 h -14 M {x - 28} {y - 30} l -14 14 l 14 14" fill="none" stroke="#fff" stroke-width="14" stroke-linecap="round" stroke-linejoin="round"/>',
    }[kind]
    return (f'<circle cx="{x}" cy="{y + 8}" r="66" fill="{INK}"/><circle cx="{x}" cy="{y}" r="60" fill="{color}" stroke="{INK}" stroke-width="12"/>' + inner)


def sparkle(x, y, r, color="#FFFFFF"):
    return (f'<path d="M {x} {y - r} Q {x + r * 0.18} {y - r * 0.18} {x + r} {y} Q {x + r * 0.18} {y + r * 0.18} {x} {y + r} '
            f'Q {x - r * 0.18} {y + r * 0.18} {x - r} {y} Q {x - r * 0.18} {y - r * 0.18} {x} {y - r} Z" fill="{color}" stroke="{INK}" stroke-width="7" stroke-linejoin="round"/>')


def art(kind):
    if kind == "coins_small":
        pallet = (f'<rect x="300" y="640" width="424" height="40" rx="8" fill="#A9653D" stroke="{INK}" stroke-width="12"/>'
                  f'<rect x="320" y="676" width="60" height="34" fill="#8C4B2A" stroke="{INK}" stroke-width="10"/>'
                  f'<rect x="482" y="676" width="60" height="34" fill="#8C4B2A" stroke="{INK}" stroke-width="10"/>'
                  f'<rect x="644" y="676" width="60" height="34" fill="#8C4B2A" stroke="{INK}" stroke-width="10"/>')
        return pallet + stack(400, 610, 4) + stack(512, 610, 6) + stack(624, 610, 3) + coin(760, 690, 40) + sparkle(250, 330, 40, GOLD) + sparkle(790, 300, 30)
    if kind == "coins_medium":
        crate = (f'<rect x="300" y="470" width="424" height="250" rx="14" fill="#C98E52" stroke="{INK}" stroke-width="14"/>'
                 + "".join(f'<rect x="300" y="{470 + i * 62}" width="424" height="12" fill="#A9653D"/>' for i in range(1, 4))
                 + f'<path d="M 316 486 L 708 704 M 708 486 L 316 704" stroke="#A9653D" stroke-width="16"/>'
                 + f'<rect x="300" y="470" width="424" height="250" rx="14" fill="none" stroke="{INK}" stroke-width="14"/>')
        return heap(512, 360, 400, 4, 46) + crate + stack(200, 700, 5) + coin(820, 700, 44) + coin(880, 730, 38) + sparkle(220, 280, 44, GOLD) + sparkle(820, 250, 34)
    if kind == "coins_large":
        box = container(250, 450, 524, 270, "#F7C431", "#C9952A")
        mouth = f'<rect x="274" y="474" width="476" height="80" rx="8" fill="#6E5D57"/>'
        return (box + mouth + heap(512, 330, 470, 5, 46) + stack(150, 720, 7) + stack(874, 720, 5)
                + coin(360, 760, 44) + coin(660, 770, 40) + sparkle(190, 250, 50, GOLD) + sparkle(850, 220, 42, GOLD) + sparkle(520, 150, 30))
    # starter_bundle
    box = container(330, 470, 420, 240, "#E8463F", "#B8322C", open_doors=True)
    mouth = f'<rect x="352" y="494" width="376" height="70" rx="8" fill="#6E5D57"/>'
    return (box + mouth + heap(540, 380, 360, 4, 42)
            + token(190, 560, "#2F7FE0", "berth") + token(170, 400, "#F7C431", "crane") + token(860, 470, "#2FB36B", "undo")
            + coin(330, 760, 40) + coin(760, 770, 38) + sparkle(290, 250, 40, GOLD) + sparkle(830, 260, 32))


def render(kind, work):
    html = f"""<!doctype html><html><head><meta charset="utf-8"><style>html,body{{margin:0;background:#fff}}</style></head><body>
<svg width="1080" height="1080" viewBox="0 0 1024 1024">{background()}{art(kind)}</svg></body></html>"""
    path = os.path.join(work, kind + ".html")
    open(path, "w", encoding="utf-8").write(html)
    png = os.path.join(OUT, f"product_{kind}_1080.png")
    if os.path.exists(png): os.remove(png)
    subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={os.path.join(work, 'edge')}",
                    "--window-size=1080,1080", f"--screenshot={png}", "file:///" + path.replace("\\", "/")],
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    for _ in range(100):   # headless Edge can return before the file is written
        if os.path.exists(png) and os.path.getsize(png) > 0: break
        time.sleep(0.2)
    time.sleep(0.3)
    Image.open(png).convert("RGBA").save(png)   # 32-bit PNG, opaque
    print("wrote", os.path.relpath(png, ROOT))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    work = tempfile.mkdtemp(prefix="dd_prod_")
    for k in ("starter_bundle", "coins_small", "coins_medium", "coins_large"):
        render(k, work)
