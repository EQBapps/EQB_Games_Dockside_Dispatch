"""
Play Games achievements for Knot Loose: the 512 x 512 icons and the import zip for Play Console
(Play Games Services > Achievements > Import achievements).

    python Tools/make_achievements.py

Writes branding/knot-loose/achievements/: one PNG per achievement, AchievementsMetadata.csv,
AchievementsIconsMappings.csv and KnotLoose_Achievements.zip (the CSVs and icons, no folders, no header rows).
No AchievementsLocalizations.csv: the game is English only, and Play Console only takes translations for locales
other than the default one.

The names must stay in step with GameServices.cs: Play Console turns each name into the resource name the game uses
(First Pull -> achievement_first_pull). Icons have no text (one icon serves every language) and keep their art inside
the middle circle, because Play shows them cropped to a circle.
"""
import csv
import math
import os
import shutil
import subprocess
import tempfile
import time
import zipfile

from PIL import Image

from make_branding import (BLUE, EDGE, FONT_CSS, FONTS, INK, RED, RED_DARK, ROOT, YELLOW, YELLOW_DARK, kamo, ring, rope,
                           arrow, sparkle, stamp)

OUT = os.path.join(os.path.dirname(ROOT), "branding", "knot-loose", "achievements")

# name, description, points, list order, icon. Names have no commas (the CSV format forbids them).
ACHIEVEMENTS = [
    ("First Pull", "Clear your first level.", 10, "first_pull"),
    ("Seto Harbour", "Clear all 30 levels of Seto Harbour.", 50, "seto_harbour"),
    ("Lantern Bay", "Clear all 30 levels of Lantern Bay.", 75, "lantern_bay"),
    ("Kujira Point", "Clear all 30 levels of Kujira Point.", 100, "kujira_point"),
    ("Hoshi Reef", "Clear all 30 levels of Hoshi Reef.", 125, "hoshi_reef"),
    ("Long Haul", "Clear level 200.", 150, "long_haul"),
    ("First Knot", "Tie your first knot in Tie-it.", 25, "first_knot"),
    ("Knot Keeper", "Learn 10 knots in Tie-it.", 75, "knot_keeper"),
    ("Master Rigger", "Learn 20 knots in Tie-it.", 150, "master_rigger"),
    ("Clean Sweep", "Clear a Hard level without losing a heart.", 50, "clean_sweep"),
    ("Daily Tie", "Tie the daily knot.", 25, "daily_tie"),
]


def burst(inner, outer, rays=True):
    """A full-bleed radial background with soft sun rays (Play crops the corners away)."""
    ray = ""
    if rays:
        parts = []
        for i in range(0, 18, 2):
            a0, a1 = math.radians(i * 20 - 4), math.radians(i * 20 + 14)
            parts.append(f"M 512 512 L {512 + 900 * math.cos(a0):.0f} {512 + 900 * math.sin(a0):.0f} "
                         f"L {512 + 900 * math.cos(a1):.0f} {512 + 900 * math.sin(a1):.0f} Z")
        ray = f'<path d="{" ".join(parts)}" fill="#FFFFFF" opacity="0.10"/>'
    return (f'<defs><radialGradient id="bg" cx="512" cy="470" r="640" gradientUnits="userSpaceOnUse">'
            f'<stop offset="0" stop-color="{inner}"/><stop offset="1" stop-color="{outer}"/></radialGradient></defs>'
            f'<rect width="1024" height="1024" fill="url(#bg)"/>{ray}')


def sky(top, bottom, sea_top, sea_bottom, horizon=660):
    waves = f"M 0 {horizon} " + " ".join("q 43 -26 86 0 t 86 0" for _ in range(6)) + " V 1024 H 0 Z"
    crests = f"M 0 {horizon} " + " ".join("q 43 -26 86 0 t 86 0" for _ in range(6))
    return (f'<defs><linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{top}"/>'
            f'<stop offset="1" stop-color="{bottom}"/></linearGradient>'
            f'<linearGradient id="sea" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{sea_top}"/>'
            f'<stop offset="1" stop-color="{sea_bottom}"/></linearGradient></defs>'
            f'<rect width="1024" height="1024" fill="url(#sky)"/>'
            f'<path d="{waves}" fill="url(#sea)"/>'
            f'<path d="{crests}" fill="none" stroke="#FFFFFF" stroke-width="9" stroke-linecap="round" opacity="0.5"/>')


def heart(cx, cy, s, fill=RED):
    d = (f"M {cx} {cy + s * 0.9} C {cx - s * 1.5} {cy - s * 0.1}, {cx - s * 0.9} {cy - s * 1.25}, {cx} {cy - s * 0.5} "
         f"C {cx + s * 0.9} {cy - s * 1.25}, {cx + s * 1.5} {cy - s * 0.1}, {cx} {cy + s * 0.9} Z")
    return (f'<path d="{d}" fill="{INK}" transform="translate(12 16)" opacity="0.3"/>'
            f'<path d="{d}" fill="{fill}" stroke="{INK}" stroke-width="20" stroke-linejoin="round"/>'
            f'<ellipse cx="{cx - s * 0.5}" cy="{cy - s * 0.45}" rx="{s * 0.22}" ry="{s * 0.13}" fill="#FFFFFF" opacity="0.6" '
            f'transform="rotate(-35 {cx - s * 0.5} {cy - s * 0.45})"/>')


def art(kind):
    if kind == "first_pull":
        # A red rope sliding free of a blue-and-yellow tangle, its arrow pointing the way out.
        return (burst("#8FD3FF", "#2F6FD0")
                + rope("M 170 690 C 300 560, 300 380, 420 420 S 520 640, 640 560", 46, "#3D8BEA", "#2462B8")
                + rope("M 250 330 C 380 420, 300 640, 470 660 S 600 470, 520 330", 46, YELLOW, YELLOW_DARK)
                + rope("M 220 520 C 380 520, 560 470, 760 400", 58, RED, RED_DARK)
                + arrow(860, 366, 110, RED)
                + sparkle(800, 250, 40, YELLOW) + sparkle(330, 240, 28))
    if kind == "seto_harbour":
        # Seto Harbour in the morning: the torii standing in the sea.
        torii = (f'<g stroke="{INK}" stroke-width="16" stroke-linejoin="round">'
                 f'<rect x="372" y="330" width="54" height="400" fill="{RED}"/><rect x="598" y="330" width="54" height="400" fill="{RED}"/>'
                 f'<rect x="318" y="410" width="388" height="42" fill="{RED}"/>'
                 f'<path d="M 262 300 Q 512 330 762 300 L 742 352 Q 512 376 282 352 Z" fill="{INK}"/>'
                 f'<path d="M 290 318 Q 512 344 734 318 L 722 344 Q 512 366 302 344 Z" fill="{RED}" stroke="none"/>'
                 f'<rect x="490" y="352" width="44" height="58" fill="{RED}"/></g>'
                 f'<path d="M 360 740 h 78 M 586 740 h 78" stroke="#FFFFFF" stroke-width="10" stroke-linecap="round" opacity="0.6"/>')
        return (sky("#FFD8B0", "#BFE6FF", "#3FA2E0", "#1D5FAE", 640)
                + f'<circle cx="740" cy="220" r="80" fill="#FFF3C4" opacity="0.9"/>' + torii)
    if kind == "lantern_bay":
        # Lantern Bay at sunset: paper lanterns on a rope.
        lanterns = []
        for x, y in ((300, 430), (512, 470), (724, 430)):
            lanterns.append(
                f'<circle cx="{x}" cy="{y + 40}" r="120" fill="#FFB238" opacity="0.25"/>'
                f'<line x1="{x}" y1="{y - 112}" x2="{x}" y2="{y - 82}" stroke="{INK}" stroke-width="12"/>'
                f'<rect x="{x - 40}" y="{y - 92}" width="80" height="24" rx="6" fill="{INK}"/>'
                f'<ellipse cx="{x}" cy="{y}" rx="88" ry="104" fill="{RED}" stroke="{INK}" stroke-width="16"/>'
                f'<path d="M {x - 70} {y - 40} Q {x} {y - 52} {x + 70} {y - 40} M {x - 86} {y} H {x + 86} M {x - 70} {y + 40} Q {x} {y + 52} {x + 70} {y + 40}" '
                f'fill="none" stroke="{RED_DARK}" stroke-width="8"/>'
                f'<ellipse cx="{x - 32}" cy="{y - 30}" rx="20" ry="34" fill="#FFE2C2" opacity="0.55"/>'
                f'<rect x="{x - 40}" y="{y + 92}" width="80" height="24" rx="6" fill="{INK}"/>'
                f'<line x1="{x}" y1="{y + 116}" x2="{x}" y2="{y + 160}" stroke="{YELLOW}" stroke-width="12" stroke-linecap="round"/>')
        return (sky("#FF8A5B", "#FFD08A", "#C0587A", "#6A3A7A", 760)
                + f'<circle cx="512" cy="760" r="150" fill="#FFE08A" opacity="0.8"/>'
                + rope("M 120 300 Q 512 400 904 300", 26, "#B98A5A", "#8A6038") + "".join(lanterns))
    if kind == "kujira_point":
        # Kujira Point under cloud: a whale's tail rising from the sea.
        tail = ("M 512 720 C 500 640, 490 560, 470 500 C 420 470, 330 470, 250 400 C 330 380, 430 390, 512 460 "
                "C 594 390, 694 380, 774 400 C 694 470, 604 470, 554 500 C 534 560, 524 640, 512 720 Z")
        return (sky("#9DB4C8", "#DCE7EF", "#4E86B0", "#2A577E", 700)
                + '<g fill="#FFFFFF" opacity="0.85"><ellipse cx="300" cy="230" rx="150" ry="56"/><ellipse cx="390" cy="200" rx="110" ry="60"/>'
                  '<ellipse cx="740" cy="270" rx="130" ry="48"/></g>'
                + f'<path d="{tail}" fill="{INK}" transform="translate(10 14)" opacity="0.3"/>'
                + f'<path d="{tail}" fill="#3A5A86" stroke="{INK}" stroke-width="18" stroke-linejoin="round"/>'
                + '<path d="M 300 410 C 380 410, 450 430, 500 470" fill="none" stroke="#FFFFFF" stroke-width="12" stroke-linecap="round" opacity="0.45"/>'
                + '<g fill="#FFFFFF" stroke="#2A577E" stroke-width="6"><circle cx="300" cy="330" r="18"/><circle cx="740" cy="320" r="16"/>'
                  '<circle cx="360" cy="270" r="12"/><circle cx="680" cy="260" r="12"/></g>'
                + '<path d="M 400 712 q 56 -30 112 0 t 112 0" fill="none" stroke="#FFFFFF" stroke-width="14" stroke-linecap="round"/>')
    if kind == "hoshi_reef":
        # Hoshi Reef at night: the lit lighthouse under the stars.
        stars = "".join(sparkle(x, y, r, "#FFF3C4") for x, y, r in ((180, 420, 22), (430, 150, 18), (800, 150, 28), (680, 540, 18), (300, 560, 14)))
        house = (f'<path d="M 512 330 L 1100 160 L 1100 420 Z" fill="#FFD86A" opacity="0.6"/>'
                 f'<g stroke="{INK}" stroke-width="16" stroke-linejoin="round">'
                 f'<path d="M 450 740 L 474 420 H 550 L 574 740 Z" fill="#FFFFFF"/>'
                 f'<path d="M 466 530 H 558 L 562 590 H 462 Z M 458 650 H 566 L 570 710 H 454 Z" fill="{RED}"/>'
                 f'<rect x="460" y="350" width="104" height="72" rx="10" fill="#FFE08A"/>'
                 f'<path d="M 446 352 L 512 290 L 578 352 Z" fill="{RED}"/>'
                 f'<rect x="436" y="414" width="152" height="22" rx="6" fill="{INK}"/></g>'
                 f'<path d="M 380 740 Q 512 700 644 740 L 660 780 H 364 Z" fill="#3B3352" stroke="{INK}" stroke-width="14"/>')
        return (sky("#14183A", "#2E3C7A", "#1C2E5E", "#0E1834", 740)
                + f'<path d="M 330 330 a 80 80 0 1 1 -70 -114 a 64 64 0 1 0 70 114 Z" fill="#FFF3C4"/>'
                + stars + house)
    if kind == "long_haul":
        # A brass ship's wheel on the harbour blue.
        spokes = "".join(
            f'<line x1="{512 + 70 * math.cos(math.radians(a)):.0f}" y1="{500 + 70 * math.sin(math.radians(a)):.0f}" '
            f'x2="{512 + 330 * math.cos(math.radians(a)):.0f}" y2="{500 + 330 * math.sin(math.radians(a)):.0f}" '
            f'stroke="{INK}" stroke-width="54" stroke-linecap="round"/>'
            f'<line x1="{512 + 70 * math.cos(math.radians(a)):.0f}" y1="{500 + 70 * math.sin(math.radians(a)):.0f}" '
            f'x2="{512 + 326 * math.cos(math.radians(a)):.0f}" y2="{500 + 326 * math.sin(math.radians(a)):.0f}" '
            f'stroke="#B8743E" stroke-width="30" stroke-linecap="round"/>' for a in range(0, 360, 45))
        return (burst("#7FC8FF", "#1D4F9E")
                + spokes
                + f'<circle cx="512" cy="500" r="246" fill="none" stroke="{INK}" stroke-width="86"/>'
                + f'<circle cx="512" cy="500" r="246" fill="none" stroke="{YELLOW}" stroke-width="58"/>'
                + f'<circle cx="512" cy="500" r="246" fill="none" stroke="{YELLOW_DARK}" stroke-width="12" stroke-dasharray="4 22"/>'
                + f'<path d="M 300 390 A 246 246 0 0 1 470 258" fill="none" stroke="#FFFFFF" stroke-width="14" stroke-linecap="round" opacity="0.6"/>'
                + f'<circle cx="512" cy="500" r="86" fill="{YELLOW}" stroke="{INK}" stroke-width="18"/>'
                + f'<circle cx="512" cy="500" r="30" fill="{INK}"/>'
                + sparkle(800, 210, 40, YELLOW) + sparkle(230, 800, 30))
    if kind == "first_knot":
        # An overhand knot in the red rope: the under strand first, then the strand that crosses over it.
        return (burst("#FFD27A", "#F07A3A")
                + rope("M 170 690 C 340 700, 560 600, 620 440 C 670 300, 520 230, 440 300", 64, RED, RED_DARK)
                + rope("M 440 300 C 360 380, 380 560, 540 620 C 680 670, 790 640, 860 560", 64, RED, RED_DARK)
                + sparkle(800, 260, 42, "#FFFFFF") + sparkle(250, 300, 30, YELLOW))
    if kind == "knot_keeper":
        # The Knot Log: an open book, a knot drawn on each page, a rope bookmark.
        return (burst("#9EE0C8", "#2A9D8F")
                + f'<path d="M 190 360 Q 350 320 512 370 Q 674 320 834 360 V 720 Q 674 680 512 730 Q 350 680 190 720 Z" fill="{INK}" transform="translate(12 18)" opacity="0.3"/>'
                + f'<path d="M 190 360 Q 350 320 512 370 V 730 Q 350 680 190 720 Z" fill="#FFF8EC" stroke="{INK}" stroke-width="18" stroke-linejoin="round"/>'
                + f'<path d="M 834 360 Q 674 320 512 370 V 730 Q 674 680 834 720 Z" fill="#FFF8EC" stroke="{INK}" stroke-width="18" stroke-linejoin="round"/>'
                + '<path d="M 250 560 C 300 450, 420 450, 400 540 C 380 620, 290 560, 330 500 C 360 460, 430 520, 460 600" fill="none" stroke="#3D8BEA" stroke-width="14" stroke-linecap="round"/>'
                + '<path d="M 570 600 C 600 470, 700 440, 740 500 C 780 560, 680 620, 640 560 C 610 510, 700 460, 780 470" fill="none" stroke="#7DB343" stroke-width="14" stroke-linecap="round"/>'
                + rope("M 600 352 V 560 L 630 610", 24, RED, RED_DARK, ticks=False)
                + sparkle(820, 250, 38, YELLOW) + sparkle(220, 260, 26))
    if kind == "master_rigger":
        # The 結 hanko stamp inside a gold rope ring: the mark of someone who has learned the ropes.
        return (burst("#FFE08A", "#E0932A")
                + ring(512, 512, 300, 54, YELLOW, YELLOW_DARK)
                + stamp(512, 512, 300, rotate=-8)
                + sparkle(820, 200, 46, "#FFFFFF") + sparkle(200, 820, 32, "#FFFFFF") + sparkle(850, 780, 26, RED))
    if kind == "clean_sweep":
        # A full heart in a white rope ring: a Hard level cleared without losing one.
        return (burst("#FFB3C1", "#D8435C")
                + ring(512, 512, 320, 40, "#FFFFFF", "#D8D2E0")
                + heart(512, 530, 190)
                + sparkle(800, 220, 44, YELLOW) + sparkle(230, 260, 30, "#FFFFFF") + sparkle(820, 790, 28, "#FFFFFF"))
    if kind == "daily_tie":
        # A calendar page with a rope tick across it.
        return (burst("#B9C8FF", "#4B5FD0")
                + f'<rect x="260" y="270" width="504" height="500" rx="56" fill="{INK}" transform="translate(12 18)" opacity="0.3"/>'
                + f'<rect x="260" y="270" width="504" height="500" rx="56" fill="#FFF8EC" stroke="{INK}" stroke-width="18"/>'
                + f'<path d="M 260 410 V 326 Q 260 270 316 270 H 708 Q 764 270 764 326 V 410 Z" fill="{RED}" stroke="{INK}" stroke-width="18" stroke-linejoin="round"/>'
                + "".join(f'<rect x="{x - 18}" y="220" width="36" height="100" rx="18" fill="#B8743E" stroke="{INK}" stroke-width="14"/>' for x in (380, 644))
                + "".join(f'<circle cx="{x}" cy="{y}" r="16" fill="#E7E1EE"/>' for x in (340, 430, 520, 610, 700) for y in (480, 560, 640, 720) if not (y == 720 and x > 610))
                + rope("M 360 590 L 470 690 L 690 470", 50, BLUE, "#1F3FA0")
                + sparkle(800, 240, 40, YELLOW) + sparkle(220, 800, 28, "#FFFFFF"))
    raise ValueError(kind)


def render(work, kind, png):
    html = (f'<!doctype html><html><head><meta charset="utf-8"><style>{FONT_CSS}</style></head><body>'
            f'<svg width="1024" height="1024" viewBox="0 0 1024 1024">{art(kind)}</svg></body></html>')
    path = os.path.join(work, kind + ".html")
    with open(path, "w", encoding="utf-8") as f:
        f.write(html)
    big = os.path.join(work, kind + ".png")
    # Its own profile: with Edge already open, a headless run would hand off to that window and draw nothing.
    subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files",
                    "--user-data-dir=" + os.path.join(work, "edge"),
                    "--window-size=1024,1024", f"--screenshot={big}", "file:///" + path.replace("\\", "/")],
                   check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    # Edge can return before the screenshot is written: wait for the file to appear and finish.
    for _ in range(300):
        if os.path.exists(big) and os.path.getsize(big) > 0:
            time.sleep(0.5)
            break
        time.sleep(0.1)
    Image.open(big).convert("RGB").resize((512, 512), Image.LANCZOS).save(png)


def main():
    os.makedirs(OUT, exist_ok=True)
    work = tempfile.mkdtemp(prefix="kl_ach_")
    shutil.copy(os.path.join(FONTS, "MPLUSRounded1c-ExtraBold.ttf"), work)
    meta, icons, files = [], [], []
    for order, (name, desc, points, kind) in enumerate(ACHIEVEMENTS, 1):
        assert "," not in name and "," not in desc and points % 5 == 0 and 5 <= points <= 200
        icon = f"achievement_{kind}.png"
        render(work, kind, os.path.join(OUT, icon))
        meta.append([name, desc, "False", "", "Revealed", points, order])
        icons.append([name, icon])
        files.append(icon)
        print("drew", icon)
    for fname, rows in (("AchievementsMetadata.csv", meta), ("AchievementsIconsMappings.csv", icons)):
        with open(os.path.join(OUT, fname), "w", newline="", encoding="utf-8") as f:
            csv.writer(f, lineterminator="\n").writerows(rows)
        files.append(fname)
    with zipfile.ZipFile(os.path.join(OUT, "KnotLoose_Achievements.zip"), "w", zipfile.ZIP_DEFLATED) as z:
        for fname in files:
            z.write(os.path.join(OUT, fname), fname)
    # A contact sheet, to look the set over at a glance (not uploaded).
    sheet = Image.new("RGB", (4 * 260, 3 * 260), "#FFFFFF")
    for i, fname in enumerate(f for f in files if f.endswith(".png")):
        im = Image.open(os.path.join(OUT, fname)).resize((240, 240), Image.LANCZOS)
        mask = Image.new("L", (240, 240), 0)
        from PIL import ImageDraw
        ImageDraw.Draw(mask).ellipse((0, 0, 239, 239), fill=255)
        sheet.paste(im, (10 + (i % 4) * 260, 10 + (i // 4) * 260), mask)
    sheet_path = os.environ.get("KL_SHEET") or os.path.join(tempfile.gettempdir(), "kl_achievements_sheet.png")
    sheet.save(sheet_path)
    print("total points", sum(a[2] for a in ACHIEVEMENTS), "; sheet", sheet_path)
    shutil.rmtree(work, ignore_errors=True)


if __name__ == "__main__":
    main()
