"""
Knot Loose branding in Direction A (Sunlit Cel Harbour), rendered from HTML/SVG with headless Edge:

    python Tools/make_branding.py     (run from PowerShell: headless Edge doesn't start inside the Bash sandbox)

Writes
  KnotLoose/Assets/_Game/Branding/KnotLoose_Logo.png   1200 x 990, transparent (boot splash, store art), with Kamo
  KnotLoose/Assets/_Game/Resources/UI/kamo_*.png        256 x 256, transparent (Kamo for the in-game banner)
  KnotLoose/Assets/_Game/Branding/KnotLoose_Icon*.png  1024 x 1024 app icon: square (store, iOS, legacy), _Round,
                                                        and the Android adaptive layers _Adaptive_BG / _Adaptive_FG
  ../branding/knot-loose/KnotLoose_Icon_Play512.png     512 x 512 for the Play Console listing
  KnotLoose/Assets/_Game/Branding/TV_Banner.png        320 x 180 (Android TV launcher)
  ../branding/knot-loose/                              the same PNGs and the HTML they were rendered from

The wordmark is M PLUS Rounded 1c ExtraBold (the game's UI font): white letters, thick ink outline, hard ink shadow,
and a white sticker border round the whole logo so it reads on dark and light backgrounds alike.
The "O" of KNOT is a yellow rope ring; a red rope runs from a bollard under LOOSE and pulls free with the game's
arrowhead. Kamo, the seagull deckhand, stands on the T and waves. The red 結 stamp (musubi: to tie, a knot, a bond) is
the first character of 結び, "a knot", and of the Japanese store title むすび港, in the style of a name seal (hanko).
"""
import math
import os
import shutil
import subprocess
import tempfile

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GAME = os.path.join(ROOT, "KnotLoose", "Assets", "_Game")
FONTS = os.path.join(GAME, "Resources", "Fonts")
OUT = os.path.join(GAME, "Branding")
SRC = os.path.join(os.path.dirname(ROOT), "branding", "knot-loose")
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"

INK = "#2A2140"
RED, RED_DARK = "#F0504A", "#C23A36"
YELLOW, YELLOW_DARK = "#FFC93C", "#D9A21C"
BLUE = "#2F5BD9"
SKY_TOP, SKY_BOTTOM, SEA = "#6EC4FF", "#D6F0FF", "#2B8FD6"
PLANK, SEAM = "#EDBE82", "#D9A266"

FONT_CSS = """
@font-face { font-family: MPR; src: url(MPLUSRounded1c-ExtraBold.ttf); font-weight: 800; }
html, body { margin: 0; background: transparent; }
"""


def rope(d, width, color, dark, ink=INK, ticks=True):
    """An SVG rope along path d: ink outline, colour body, twist ticks, a soft highlight."""
    out = [f'<path d="{d}" fill="none" stroke="{ink}" stroke-width="{width + 16}" stroke-linecap="round" stroke-linejoin="round"/>',
           f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{width}" stroke-linecap="round" stroke-linejoin="round"/>']
    if ticks:
        out.append(f'<path d="{d}" fill="none" stroke="{dark}" stroke-width="{width}" stroke-dasharray="5 14" opacity="0.4"/>')
    out.append(f'<path d="{d}" fill="none" stroke="#ffffff" stroke-width="{width * 0.22:.1f}" stroke-linecap="round" opacity="0.35" transform="translate(0,-{width * 0.22:.1f})"/>')
    return "\n".join(out)


def arrow(x, y, size, color, ink=INK):
    """The game's arrowhead pointing right, tip at (x, y)."""
    h = size * 0.62
    return (f'<polygon points="{x + 10},{y} {x - size},{y - h - 8} {x - size},{y + h + 8}" fill="{ink}" stroke="{ink}" stroke-width="10" stroke-linejoin="round"/>'
            f'<polygon points="{x - 4},{y} {x - size + 6},{y - h} {x - size + 6},{y + h}" fill="{color}"/>')


def bollard(x, y, r):
    return (f'<circle cx="{x + 6}" cy="{y + 8}" r="{r + 7}" fill="{INK}" opacity="0.25"/>'
            f'<circle cx="{x}" cy="{y}" r="{r + 7}" fill="{INK}"/>'
            f'<circle cx="{x}" cy="{y}" r="{r}" fill="#4A3A4F"/>'
            f'<circle cx="{x - r * 0.25}" cy="{y - r * 0.3}" r="{r * 0.5}" fill="#6B5A70"/>')


def stamp(x, y, size, rotate=-8):
    return (f'<g transform="translate({x},{y}) rotate({rotate})">'
            f'<rect x="{-size / 2 + 6}" y="{-size / 2 + 8}" width="{size}" height="{size}" rx="{size * 0.18}" fill="{INK}"/>'
            f'<rect x="{-size / 2}" y="{-size / 2}" width="{size}" height="{size}" rx="{size * 0.18}" fill="{RED}" stroke="{INK}" stroke-width="7"/>'
            f'<rect x="{-size / 2 + 12}" y="{-size / 2 + 12}" width="{size - 24}" height="{size - 24}" rx="{size * 0.12}" fill="none" stroke="#FFF3D6" stroke-width="4"/>'
            f'<text x="0" y="{size * 0.3}" text-anchor="middle" font-family="MPR" font-weight="800" font-size="{size * 0.62}" fill="#FFF3D6">結</text>'
            f'</g>')


def word(text, x, y, size, anchor="middle"):
    """SVG wordmark text: hard ink shadow, then white letters with a thick ink outline drawn under the fill."""
    common = f'font-family="MPR" font-weight="800" font-size="{size}" text-anchor="{anchor}" letter-spacing="4"'
    return (f'<text x="{x + 10}" y="{y + 12}" {common} fill="{INK}" stroke="{INK}" stroke-width="22" stroke-linejoin="round">{text}</text>'
            f'<text x="{x}" y="{y}" {common} fill="#FFFFFF" stroke="{INK}" stroke-width="22" stroke-linejoin="round" paint-order="stroke">{text}</text>')


def ring(cx, cy, r, width, color, dark):
    """A rope ring (the O of KNOT)."""
    return (f'<circle cx="{cx + 10}" cy="{cy + 12}" r="{r}" fill="none" stroke="{INK}" stroke-width="{width + 22}"/>'
            f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{INK}" stroke-width="{width + 22}"/>'
            f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{color}" stroke-width="{width}"/>'
            f'<circle cx="{cx}" cy="{cy}" r="{r}" fill="none" stroke="{dark}" stroke-width="{width}" stroke-dasharray="5 15" opacity="0.4"/>'
            f'<path d="M {cx - r * 0.85} {cy - r * 0.5} A {r} {r} 0 0 1 {cx + r * 0.2} {cy - r * 0.98}" fill="none" stroke="#fff" stroke-width="{width * 0.22:.1f}" stroke-linecap="round" opacity="0.45"/>')


def kamo(expression="happy", outfit="sailor"):
    """
    Kamo the seagull deckhand (GDD: "Kamo"), as SVG in a 300 x 320 box, feet at the bottom: a round white gull with an
    orange beak and feet, pink cheeks, one wing raised in a wave.
    Outfits (port rewards, GDD: "Kamo"): sailor (white cap with a blue band, red neckerchief), raincoat (yellow
    sou'wester and coat), yukata (indigo festival yukata with a red obi and a hachimaki headband), captain (navy coat
    with brass buttons and a peaked cap).
    """
    if expression == "happy":
        eyes = (f'<path d="M 108 178 Q 120 162 132 178" fill="none" stroke="{INK}" stroke-width="8" stroke-linecap="round"/>'
                f'<path d="M 170 178 Q 182 162 194 178" fill="none" stroke="{INK}" stroke-width="8" stroke-linecap="round"/>')
    else:
        eyes = (f'<ellipse cx="120" cy="175" rx="11" ry="15" fill="{INK}"/><circle cx="116" cy="169" r="4.5" fill="#fff"/>'
                f'<ellipse cx="182" cy="175" rx="11" ry="15" fill="{INK}"/><circle cx="178" cy="169" r="4.5" fill="#fff"/>')
    coat = {"raincoat": ("#FFD23F", "#E0A91C"), "yukata": ("#2F3E8C", "#22306E"), "captain": ("#1F3A6E", "#152A52")}.get(outfit)
    sleeve = coat[0] if coat else "#FFFFFF"
    sleeve_tip = coat[1] if coat else "#C9C3D6"
    left_wing = coat[0] if coat else "#EEEAF4"

    # The coat: the lower part of the body in the outfit's colour, with its own details.
    dress = ""
    if coat:
        body_clip = '<clipPath id="kbody"><ellipse cx="150" cy="202" rx="106" ry="102"/></clipPath>'
        detail = ""
        if outfit == "raincoat":
            detail = (f'<path d="M 150 232 L 150 304" stroke="{INK}" stroke-width="6"/>'
                      + "".join(f'<circle cx="166" cy="{y}" r="6" fill="{INK}"/>' for y in (256, 282)))
        elif outfit == "yukata":
            detail = (f'<rect x="40" y="258" width="220" height="24" fill="{RED}" stroke="{INK}" stroke-width="6"/>'
                      f'<path d="M 128 282 L 150 300 L 172 282" fill="none" stroke="#FFFFFF" stroke-width="4"/>'
                      + "".join(f'<circle cx="{x}" cy="{y}" r="5" fill="#9FB4FF"/>' for x, y in ((90, 296), (210, 296), (120, 248), (190, 246))))
        elif outfit == "captain":
            detail = (f'<path d="M 150 232 L 150 304" stroke="{INK}" stroke-width="6"/>'
                      + "".join(f'<circle cx="{x}" cy="{y}" r="7" fill="{YELLOW}" stroke="{INK}" stroke-width="3"/>' for x in (130, 170) for y in (252, 280)))
        dress = (f'<defs>{body_clip}</defs><g clip-path="url(#kbody)">'
                 f'<path d="M 30 226 L 150 252 L 270 226 L 270 320 L 30 320 Z" fill="{coat[0]}" stroke="{INK}" stroke-width="7" stroke-linejoin="round"/>'
                 f'{detail}</g>'
                 # The collar: a V in white (yukata) or the coat's darker colour.
                 f'<path d="M 108 228 L 150 256 L 192 228" fill="none" stroke="{"#FFFFFF" if outfit == "yukata" else coat[1]}" stroke-width="12" stroke-linecap="round"/>'
                 f'<ellipse cx="150" cy="202" rx="106" ry="102" fill="none" stroke="{INK}" stroke-width="9"/>')

    neckerchief = ""
    if outfit == "sailor":
        neckerchief = f"""
  <path d="M 92 248 Q 150 276 208 248" fill="none" stroke="{INK}" stroke-width="24" stroke-linecap="round"/>
  <path d="M 92 248 Q 150 276 208 248" fill="none" stroke="{RED}" stroke-width="12" stroke-linecap="round"/>
  <path d="M 150 262 l -16 30 l 14 -4 z M 150 262 l 16 30 l -14 -4 z" fill="{RED}" stroke="{INK}" stroke-width="6" stroke-linejoin="round"/>
  <circle cx="150" cy="262" r="11" fill="{RED}" stroke="{INK}" stroke-width="6"/>"""

    if outfit == "raincoat":
        hat = f"""
  <g transform="rotate(-8 150 112)">
    <path d="M 96 120 C 98 52, 202 52, 204 120 Z" fill="#FFD23F" stroke="{INK}" stroke-width="9" stroke-linejoin="round"/>
    <path d="M 60 126 Q 150 98 240 126 Q 250 150 228 152 Q 150 132 72 152 Q 50 150 60 126 Z" fill="#FFD23F" stroke="{INK}" stroke-width="8" stroke-linejoin="round"/>
    <path d="M 124 70 Q 150 60 176 70" fill="none" stroke="#FFF0A8" stroke-width="7" stroke-linecap="round"/>
  </g>"""
    elif outfit == "yukata":
        hat = f"""
  <g transform="rotate(-8 150 112)">
    <path d="M 56 132 Q 150 100 244 132" fill="none" stroke="{INK}" stroke-width="34" stroke-linecap="round"/>
    <path d="M 56 132 Q 150 100 244 132" fill="none" stroke="#FFFFFF" stroke-width="22" stroke-linecap="round"/>
    <circle cx="150" cy="116" r="12" fill="{RED}" stroke="{INK}" stroke-width="4"/>
    <path d="M 60 134 l -26 -22 M 60 134 l -30 10" stroke="{INK}" stroke-width="16" stroke-linecap="round"/>
    <path d="M 60 134 l -26 -22 M 60 134 l -30 10" stroke="#FFFFFF" stroke-width="8" stroke-linecap="round"/>
  </g>"""
    elif outfit == "captain":
        hat = f"""
  <g transform="rotate(-8 150 112)">
    <path d="M 70 112 C 60 56, 240 56, 230 112 Z" fill="#FFFFFF" stroke="{INK}" stroke-width="9" stroke-linejoin="round"/>
    <rect x="80" y="104" width="140" height="28" rx="8" fill="#1F3A6E" stroke="{INK}" stroke-width="8"/>
    <path d="M 92 132 Q 150 162 208 132 Z" fill="{INK}" stroke="{INK}" stroke-width="6" stroke-linejoin="round"/>
    <circle cx="150" cy="104" r="15" fill="{YELLOW}" stroke="{INK}" stroke-width="5"/>
    <path d="M 141 104 L 159 104 M 150 96 L 150 112" stroke="{INK}" stroke-width="4"/>
  </g>"""
    else:
        hat = f"""
  <g transform="rotate(-8 150 112)">
    <path d="M 84 126 C 84 34, 216 34, 216 126 Z" fill="#FFFFFF" stroke="{INK}" stroke-width="9" stroke-linejoin="round"/>
    <path d="M 112 66 Q 150 48 188 66" fill="none" stroke="#E7E1EE" stroke-width="7" stroke-linecap="round"/>
    <rect x="76" y="110" width="148" height="26" rx="12" fill="{BLUE}" stroke="{INK}" stroke-width="8"/>
  </g>"""

    return f"""
  <ellipse cx="150" cy="312" rx="74" ry="10" fill="{INK}" opacity="0.22"/>
  <path d="M 112 292 l -14 18 h 34 z M 176 292 l -10 18 h 34 z" fill="#FF9A2E" stroke="{INK}" stroke-width="7" stroke-linejoin="round"/>
  <polygon points="56,240 16,262 78,270" fill="#C9C3D6" stroke="{INK}" stroke-width="8" stroke-linejoin="round"/>
  <path d="M 228 196 C 250 176, 262 138, 276 112 C 292 104, 306 118, 300 140 C 292 172, 274 200, 248 216 Z" fill="{sleeve}" stroke="{INK}" stroke-width="8" stroke-linejoin="round"/>
  <path d="M 279 117 C 289 110, 302 118, 299 136 C 292 134, 284 126, 279 117 Z" fill="{sleeve_tip}"/>
  <ellipse cx="150" cy="202" rx="106" ry="102" fill="#FFFFFF" stroke="{INK}" stroke-width="9"/>
  {dress}
  <ellipse cx="62" cy="230" rx="22" ry="40" transform="rotate(-14 62 230)" fill="{left_wing}" stroke="{INK}" stroke-width="7"/>
  {eyes}
  <ellipse cx="98" cy="206" rx="15" ry="9" fill="#FFB3B3" opacity="0.85"/>
  <ellipse cx="204" cy="206" rx="15" ry="9" fill="#FFB3B3" opacity="0.85"/>
  <path d="M 136 196 L 168 196 L 152 224 Z" fill="#FF9A2E" stroke="{INK}" stroke-width="7" stroke-linejoin="round"/>
  {neckerchief}
  {hat}"""


def kamo_html(expression, size=256, outfit="sailor"):
    """Kamo alone, transparent, for the in-game banner."""
    return f"""<!doctype html><html><head><meta charset="utf-8"><style>{FONT_CSS}</style></head><body>
<svg width="{size}" height="{size}" viewBox="-12 -8 324 330">{kamo(expression, outfit)}</svg></body></html>"""


def logo_html():
    # Canvas 1200 x 760: "KN", a rope ring for the O, "T"; "LOOSE" below; the red rope from a bollard under LOOSE,
    # pulling free to the right with the game's arrowhead; the 結 stamp top right.
    rope_path = "M 150 625 C 300 690, 470 690, 600 655 S 860 600, 930 640 S 1030 675, 1080 610"
    return f"""<!doctype html><html><head><meta charset="utf-8"><style>{FONT_CSS}</style></head><body>
<svg width="1200" height="990" viewBox="0 0 1200 990">
  <defs><filter id="sticker" x="-5%" y="-5%" width="110%" height="110%">
    <feMorphology in="SourceAlpha" operator="dilate" radius="11" result="grown"/>
    <feFlood flood-color="#FFFFFF"/><feComposite in2="grown" operator="in" result="border"/>
    <feMerge><feMergeNode in="border"/><feMergeNode in="SourceGraphic"/></feMerge>
  </filter></defs>
  <g filter="url(#sticker)"><g transform="translate(0,230)">
  {rope(rope_path, 50, RED, RED_DARK)}
  <g transform="translate(1080,610) rotate(-52)">{arrow(62, 0, 96, RED)}</g>
  {bollard(150, 625, 40)}
  {word("KN", 500, 262, 236, "end")}
  {ring(605, 178, 66, 40, YELLOW, YELLOW_DARK)}
  {word("T", 708, 262, 236, "start")}
  {word("LOOSE", 600, 530, 236)}
  {stamp(1092, 112, 120)}
  <g transform="translate(640,-218)">{kamo()}</g>
  </g></g>
</svg></body></html>"""


# ---- App icon ---------------------------------------------------------------------------------------------------------
# Store-icon practice (ASO A/B write-ups from Supersonic, SplitMetrics, Gummicube): one big focal subject, an expressive
# character face, the core mechanic visible, bright saturated colours with hard contrast, no text, nothing that turns to
# mush at 48 px. So: Kamo's face, big, tugging the red rope in his beak out of a three-colour tangle; the rope ends in
# the game's arrowhead with speed lines (the "pull" mechanic). Background is a plain sunlit blue burst, so the white
# gull and the red / yellow / blue ropes all stand out, and it isn't the wood-plank look most tangle games use.
# Layers are drawn separately so Android gets a real adaptive icon (background + foreground); the foreground is scaled
# into the 66 dp safe zone of the 108 dp canvas there.

ICON_BG_IN, ICON_BG_MID, ICON_BG_OUT = "#A8E1FF", "#4AAEF2", "#2370C8"


def icon_background():
    rays = []
    for i in range(18):
        if i % 2:
            continue
        a0, a1 = math.radians(i * 20 - 4), math.radians(i * 20 + 14)
        cx, cy, r = 640, 360, 1100
        rays.append(f'M {cx} {cy} L {cx + r * math.cos(a0):.0f} {cy + r * math.sin(a0):.0f} L {cx + r * math.cos(a1):.0f} {cy + r * math.sin(a1):.0f} Z')
    waves = "M 0 905 " + " ".join(f"q 43 -34 86 0 t 86 0" for _ in range(6)) + " V 1024 H 0 Z"
    crests = "M 0 905 " + " ".join(f"q 43 -34 86 0 t 86 0" for _ in range(6))
    return f"""
  <defs><radialGradient id="burst" cx="640" cy="360" r="820" gradientUnits="userSpaceOnUse">
    <stop offset="0" stop-color="{ICON_BG_IN}"/><stop offset="0.45" stop-color="{ICON_BG_MID}"/><stop offset="1" stop-color="{ICON_BG_OUT}"/></radialGradient></defs>
  <rect width="1024" height="1024" fill="url(#burst)"/>
  <path d="{' '.join(rays)}" fill="#FFFFFF" opacity="0.10"/>
  <path d="{waves}" fill="#1D5FAE"/>
  <path d="{crests}" fill="none" stroke="#FFFFFF" stroke-width="10" stroke-linecap="round" opacity="0.55"/>"""


def sparkle(x, y, r, color="#FFFFFF"):
    t = r * 0.3
    pts = [(0, -r), (t, -t), (r, 0), (t, t), (0, r), (-t, t), (-r, 0), (-t, -t)]
    poly = " ".join(f"{x + px:.0f},{y + py:.0f}" for px, py in pts)
    return f'<polygon points="{poly}" fill="{color}" stroke="{INK}" stroke-width="7" stroke-linejoin="round"/>'


def icon_foreground():
    """Kamo and the ropes on a 1024 canvas, with no background."""
    red = "M 372 842 C 640 860, 760 720, 740 580 C 722 450, 560 400, 520 500 C 488 580, 610 640, 700 560 C 760 506, 790 400, 820 300"
    blue = "M 150 420 C 330 520, 520 330, 700 420 S 920 540, 1090 470"
    yellow = "M 300 -60 C 470 200, 560 300, 640 420 S 760 640, 940 700"
    # Kamo, head and shoulders, peeking up from the bottom left; eyes on the arrow.
    kamo_head = f"""
  <defs><clipPath id="head"><ellipse cx="330" cy="790" rx="250" ry="236"/></clipPath></defs>
  <ellipse cx="342" cy="806" rx="250" ry="236" fill="{INK}" opacity="0.35"/>
  <ellipse cx="330" cy="790" rx="250" ry="236" fill="#E2DCEE"/>
  <ellipse cx="352" cy="764" rx="236" ry="222" fill="#FFFFFF" clip-path="url(#head)"/>
  <ellipse cx="330" cy="790" rx="250" ry="236" fill="none" stroke="{INK}" stroke-width="18"/>
  <g transform="rotate(-14 315 590)">
    <path d="M 165 600 C 160 405, 470 405, 465 600 Z" fill="#FFFFFF"/>
    <path d="M 392 448 C 440 490, 452 548, 450 596 L 410 596 C 414 540, 408 490, 392 448 Z" fill="#E2DCEE"/>
    <path d="M 165 600 C 160 405, 470 405, 465 600 Z" fill="none" stroke="{INK}" stroke-width="18" stroke-linejoin="round"/>
    <circle cx="315" cy="420" r="38" fill="{RED}" stroke="{INK}" stroke-width="16"/>
    <circle cx="303" cy="408" r="12" fill="#FF8A84"/>
    <rect x="145" y="566" width="340" height="54" rx="24" fill="{BLUE}" stroke="{INK}" stroke-width="16"/>
  </g>
  <path d="M 232 704 Q 266 692 302 708" stroke="{INK}" stroke-width="16" fill="none" stroke-linecap="round"/>
  <path d="M 376 704 Q 412 688 446 698" stroke="{INK}" stroke-width="16" fill="none" stroke-linecap="round"/>
  <ellipse cx="268" cy="766" rx="30" ry="42" fill="{INK}"/><circle cx="280" cy="750" r="12" fill="#fff"/>
  <ellipse cx="410" cy="762" rx="30" ry="42" fill="{INK}"/><circle cx="422" cy="746" r="12" fill="#fff"/>
  <ellipse cx="200" cy="836" rx="34" ry="19" fill="#FF9EA6" opacity="0.9"/>
  <ellipse cx="474" cy="830" rx="30" ry="18" fill="#FF9EA6" opacity="0.9"/>"""
    beak = f"""
  <path d="M 296 800 Q 400 772 530 806 Q 430 836 300 830 Z" fill="#FFA43A" stroke="{INK}" stroke-width="14" stroke-linejoin="round"/>
  <path d="M 312 860 Q 400 856 486 870 Q 420 904 318 892 Z" fill="#F08A22" stroke="{INK}" stroke-width="14" stroke-linejoin="round"/>"""
    speed = "".join(
        f'<path d="M {x1} {y1} L {x2} {y2}" stroke="#FFFFFF" stroke-width="16" stroke-linecap="round"/>'
        for x1, y1, x2, y2 in [(700, 250, 640, 330), (760, 200, 690, 300), (880, 360, 830, 440)])
    return f"""
  {rope(blue, 58, "#3E7BEA", "#2552B8")}
  {bollard(150, 420, 40)}
  {rope(yellow, 58, YELLOW, YELLOW_DARK)}
  {bollard(940, 700, 40)}
  {speed}
  {rope(red, 84, RED, RED_DARK)}
  <g transform="translate(820,300) rotate(-72)">{arrow(78, 0, 150, RED)}</g>
  {kamo_head}
  <defs><clipPath id="bite"><rect x="300" y="760" width="330" height="160"/></clipPath></defs>
  <g clip-path="url(#bite)">{rope(red, 84, RED, RED_DARK)}</g>
  {beak}
  {sparkle(910, 170, 46, YELLOW)}
  {sparkle(640, 160, 30)}
  {sparkle(960, 330, 24)}"""


def icon_html(layer="full", size=1024):
    """
    layer "full": the square store / iOS / legacy icon. "round": the same clipped to a circle (Android round icon).
    "bg" / "fg": Android adaptive icon layers; the foreground is shrunk into the safe zone and is transparent.
    """
    bg = layer in ("full", "round", "bg")
    fg = layer != "bg"
    # Adaptive foreground: the art's middle (about 520, 540) to the canvas centre, scaled so Kamo's face, the knot and
    # the arrow sit inside the 66 dp safe circle (radius 313 of 1024).
    place = "translate(512,512) scale(0.62) translate(-520,-540)" if layer == "fg" else ""
    body = (icon_background() if bg else "") + (f'<g transform="{place}">{icon_foreground()}</g>' if fg else "")
    if layer == "round":
        body = f'<defs><clipPath id="disc"><circle cx="512" cy="512" r="512"/></clipPath></defs><g clip-path="url(#disc)">{body}</g>'
    return f"""<!doctype html><html><head><meta charset="utf-8"><style>{FONT_CSS}</style></head><body>
<svg width="{size}" height="{size}" viewBox="0 0 1024 1024">{body}</svg></body></html>"""


def tv_html():
    """Android TV banner, 320 x 180 (drawn at 4x): the logo on the sky over the sea."""
    return f"""<!doctype html><html><head><meta charset="utf-8"><style>{FONT_CSS}
html, body {{ background: #fff; }}
.c {{ position: relative; width: 1280px; height: 720px; overflow: hidden;
      background: linear-gradient(180deg, {SKY_TOP} 0%, {SKY_BOTTOM} 70%, {SEA} 70%, {SEA} 82%, #8C4B2A 82%, #8C4B2A 86%, {PLANK} 86%); }}
.c img {{ position: absolute; left: 250px; top: 4px; height: 700px; }}
</style></head><body><div class="c"><img src="KnotLoose_Logo.png"></div></body></html>"""


def render(work, name, html, size, png, transparent=False):
    path = os.path.join(work, name)
    with open(path, "w", encoding="utf-8") as f:
        f.write(html)
    args = [EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files",
            f"--window-size={size[0]},{size[1]}", f"--screenshot={png}"]
    if transparent:
        args.append("--default-background-color=00000000")
    subprocess.run(args + ["file:///" + path.replace("\\", "/")], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    shutil.copy(path, os.path.join(SRC, name))
    print("wrote", os.path.relpath(png, ROOT))


# ---- In-app product icons (Play Console > In-app products; App Store Connect) ---------------------------------------
# 1024 x 1024, opaque 32-bit PNG, the same sunlit blue burst as the app icon.

def product_html(kind, size=1024):
    bg = icon_background()
    if kind == "no_ads":
        # A wooden sign reading ADS, with a red rope tied into a "no" sign over it.
        art = f"""
  <g transform="rotate(-6 512 520)">
    <rect x="246" y="352" width="540" height="330" rx="46" fill="{INK}" opacity="0.3" transform="translate(14 22)"/>
    <rect x="246" y="352" width="540" height="330" rx="46" fill="#FFF8EC" stroke="{INK}" stroke-width="20"/>
    <rect x="282" y="388" width="468" height="258" rx="26" fill="none" stroke="#E7E1EE" stroke-width="10"/>
    <text x="516" y="580" text-anchor="middle" font-family="MPR" font-weight="800" font-size="190" fill="{BLUE}" stroke="{INK}" stroke-width="16" paint-order="stroke" letter-spacing="6">ADS</text>
  </g>
  <circle cx="512" cy="512" r="330" fill="none" stroke="{INK}" stroke-width="108"/>
  <circle cx="512" cy="512" r="330" fill="none" stroke="{RED}" stroke-width="80"/>
  <circle cx="512" cy="512" r="330" fill="none" stroke="{RED_DARK}" stroke-width="80" stroke-dasharray="6 16" opacity="0.4"/>
  <path d="M 284 284 L 740 740" stroke="{INK}" stroke-width="108" stroke-linecap="round"/>
  <path d="M 284 284 L 740 740" stroke="{RED}" stroke-width="80" stroke-linecap="round"/>
  <path d="M 284 284 L 740 740" stroke="{RED_DARK}" stroke-width="80" stroke-dasharray="6 16" opacity="0.4"/>
  <path d="M 300 240 A 330 330 0 0 1 560 184" fill="none" stroke="#FFFFFF" stroke-width="16" stroke-linecap="round" opacity="0.5"/>
  {sparkle(860, 190, 46, YELLOW)}
  {sparkle(170, 820, 34)}"""
    else:
        # The starter bundle: a sea chest spilling coins, a coil of Captain's Brass rope, Kamo in his captain's cap.
        coins = "".join(
            f'<ellipse cx="{x}" cy="{y}" rx="58" ry="40" fill="{INK}"/><ellipse cx="{x}" cy="{y - 6}" rx="50" ry="32" fill="{YELLOW}"/>'
            f'<ellipse cx="{x}" cy="{y - 6}" rx="30" ry="18" fill="none" stroke="{YELLOW_DARK}" stroke-width="8"/>'
            for x, y in ((390, 440), (520, 452), (650, 440), (450, 396), (590, 392), (520, 350)))
        art = f"""
  <ellipse cx="520" cy="842" rx="360" ry="44" fill="{INK}" opacity="0.25"/>
  <!-- the chest lid, open behind -->
  <path d="M 300 470 L 300 330 Q 520 220 740 330 L 740 470 Z" fill="#8C4B2A" stroke="{INK}" stroke-width="18" stroke-linejoin="round"/>
  <path d="M 340 440 L 340 350 Q 520 268 700 350 L 700 440 Z" fill="#A9653D"/>
  {coins}
  <!-- the chest -->
  <rect x="270" y="470" width="500" height="340" rx="34" fill="#8C4B2A" stroke="{INK}" stroke-width="18"/>
  <rect x="300" y="500" width="440" height="280" rx="20" fill="#A9653D"/>
  <rect x="270" y="560" width="500" height="44" fill="{YELLOW}" stroke="{INK}" stroke-width="12"/>
  <rect x="470" y="540" width="100" height="120" rx="18" fill="{YELLOW}" stroke="{INK}" stroke-width="12"/>
  <circle cx="520" cy="598" r="16" fill="{INK}"/>
  <!-- a coil of Captain's Brass rope (navy and brass) in front -->
  <g transform="translate(250 760)">
    <ellipse cx="0" cy="0" rx="150" ry="62" fill="none" stroke="{INK}" stroke-width="70"/>
    <ellipse cx="0" cy="0" rx="150" ry="62" fill="none" stroke="#1F4E9C" stroke-width="50"/>
    <ellipse cx="0" cy="0" rx="150" ry="62" fill="none" stroke="#E0B33A" stroke-width="50" stroke-dasharray="14 16"/>
    <ellipse cx="0" cy="-8" rx="96" ry="38" fill="none" stroke="{INK}" stroke-width="60"/>
    <ellipse cx="0" cy="-8" rx="96" ry="38" fill="none" stroke="#1F4E9C" stroke-width="40"/>
    <ellipse cx="0" cy="-8" rx="96" ry="38" fill="none" stroke="#E0B33A" stroke-width="40" stroke-dasharray="14 16"/>
  </g>
  <!-- Kamo the captain, peeking from behind the chest -->
  <g transform="translate(700 380) scale(1.05)">{kamo("happy", "captain")}</g>
  {sparkle(220, 230, 44, YELLOW)}
  {sparkle(420, 300, 30)}
  {sparkle(930, 250, 32, YELLOW)}"""
    return f"""<!doctype html><html><head><meta charset="utf-8"><style>{FONT_CSS}</style></head><body>
<svg width="{size}" height="{size}" viewBox="0 0 1024 1024">{bg}{art}</svg></body></html>"""


def render_products(work):
    out = os.path.join(os.path.dirname(ROOT), "branding", "knot-loose")
    for kind, name in (("no_ads", "product_premium_unlock"), ("starter", "product_starter_bundle")):
        png = os.path.join(out, f"{name}_1024.png")
        render(work, f"{name}.html", product_html(kind), (1024, 1024), png)
        Image.open(png).convert("RGBA").save(png)   # 32-bit PNG, fully opaque



def render_icons(work):
    """KnotLoose_Icon.png (opaque square), _Round (circle, transparent corners), _Adaptive_BG / _Adaptive_FG."""
    for layer, suffix, transparent in (("full", "", False), ("round", "_Round", True), ("bg", "_Adaptive_BG", False), ("fg", "_Adaptive_FG", True)):
        png = os.path.join(OUT, f"KnotLoose_Icon{suffix}.png")
        render(work, f"icon{suffix.lower()}.html", icon_html(layer), (1024, 1024), png, transparent)
        img = Image.open(png)
        (img.convert("RGBA") if transparent else img.convert("RGB")).save(png)
        shutil.copy(png, os.path.join(SRC, os.path.basename(png)))
    # Play Console's store icon: 512 x 512, opaque (store art only, not in the game).
    Image.open(os.path.join(OUT, "KnotLoose_Icon.png")).resize((512, 512), Image.LANCZOS).save(os.path.join(SRC, "KnotLoose_Icon_Play512.png"))


def render_outfits(work):
    """Kamo's outfits (Cosmetics.cs): UI/kamo_<expression>_<outfit>.png, used in place of the sailor pictures."""
    ui = os.path.join(GAME, "Resources", "UI")
    for outfit in ("raincoat", "yukata", "captain"):
        for expression in ("happy", "thinking"):
            name = f"kamo_{expression}_{outfit}"
            render(work, f"{name}.html", kamo_html(expression, 256, outfit), (256, 256), os.path.join(ui, name + ".png"), transparent=True)


def render_splash():
    """Boot-splash copies of the two logos on a 2:1 canvas: Unity's splash draws each logo in a fixed box and crops what
    sticks out (it cut off Kamo's head), so the logo sits inside with room to spare."""
    for src, dst in (("KnotLoose_Logo.png", "KnotLoose_Splash.png"), ("EQB_Games_Logo.png", "EQB_Games_Splash.png")):
        im = Image.open(os.path.join(OUT, src)).convert("RGBA")
        im = im.crop(im.getbbox())
        W, H = 2400, 1200
        k = min(W * 0.9 / im.width, H * 0.9 / im.height)
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        canvas.paste(im, ((W - im.width) // 2, (H - im.height) // 2), im)
        canvas.save(os.path.join(OUT, dst))


def main():
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(SRC, exist_ok=True)
    work = tempfile.mkdtemp(prefix="kl_brand_")
    shutil.copy(os.path.join(FONTS, "MPLUSRounded1c-ExtraBold.ttf"), work)

    logo = os.path.join(OUT, "KnotLoose_Logo.png")
    render(work, "logo.html", logo_html(), (1200, 990), logo, transparent=True)
    # A smaller copy the game loads at runtime (the harbour home screen).
    small = Image.open(logo).convert("RGBA")
    small.resize((900, round(900 * small.height / small.width)), Image.LANCZOS).save(os.path.join(GAME, "Resources", "UI", "logo_knotloose.png"))
    shutil.copy(logo, work)

    render_icons(work)

    tv4 = os.path.join(work, "tv_4x.png")
    render(work, "tv_banner.html", tv_html(), (1280, 720), tv4)
    Image.open(tv4).convert("RGB").resize((320, 180), Image.LANCZOS).save(os.path.join(OUT, "TV_Banner.png"))

    # Kamo for the in-game banner (replaces the placeholder drawn by make_icons.py).
    ui = os.path.join(GAME, "Resources", "UI")
    for expression in ("happy", "thinking"):
        png = os.path.join(ui, f"kamo_{expression}.png")
        render(work, f"kamo_{expression}.html", kamo_html(expression), (256, 256), png, transparent=True)
    render_outfits(work)

    render_splash()
    for f in ("KnotLoose_Logo.png", "KnotLoose_Icon.png", "TV_Banner.png"):
        shutil.copy(os.path.join(OUT, f), os.path.join(SRC, f))
    shutil.rmtree(work, ignore_errors=True)


if __name__ == "__main__":
    import sys
    if sys.argv[1:] == ["products"]:   # in-app product icons: python Tools/make_branding.py products
        tmp = tempfile.mkdtemp(prefix="kl_prod_")
        shutil.copy(os.path.join(FONTS, "MPLUSRounded1c-ExtraBold.ttf"), tmp)
        render_products(tmp)
        shutil.rmtree(tmp, ignore_errors=True)
    elif sys.argv[1:] == ["splash"]:   # boot-splash logos only: python Tools/make_branding.py splash
        render_splash()
    elif sys.argv[1:] == ["outfits"]:   # Kamo's outfits only: python Tools/make_branding.py outfits
        tmp = tempfile.mkdtemp(prefix="kl_kamo_")
        shutil.copy(os.path.join(FONTS, "MPLUSRounded1c-ExtraBold.ttf"), tmp)
        render_outfits(tmp)
        shutil.rmtree(tmp, ignore_errors=True)
    elif sys.argv[1:] == ["icon"]:   # icons only: python Tools/make_branding.py icon
        os.makedirs(SRC, exist_ok=True)
        tmp = tempfile.mkdtemp(prefix="kl_icon_")
        shutil.copy(os.path.join(FONTS, "MPLUSRounded1c-ExtraBold.ttf"), tmp)
        render_icons(tmp)
        shutil.rmtree(tmp, ignore_errors=True)
    else:
        main()
