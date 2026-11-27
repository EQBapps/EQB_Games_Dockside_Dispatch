"""Builds the Knot Loose playable ad (one real level, a single HTML file) from Tools/promo/playable.html.

    python Tools/promo/make_playable.py <level.json from the harness "adexport" command>

Writes store/ads/playable/:
- knot_loose_playable_mraid.html   ironSource / Unity Ads / Meta / Mintegral / Liftoff (MRAID 2.0; mraid.open for the CTA)
- knot_loose_playable_google.zip   Google Ads HTML5 (index.html with the Exit API; upload as a zip)
Everything is inline (level data, a font subset, the logo), so each file works offline and stays well under 5 MB.
"""
import base64, io, json, os, sys, zipfile
from PIL import Image
from fontTools import subset
from fontTools.ttLib import TTFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
HERE = os.path.dirname(os.path.abspath(__file__))
FONT = os.path.join(ROOT, "KnotLoose", "Assets", "_Game", "Resources", "Fonts", "MPLUSRounded1c-ExtraBold.ttf")
LOGO = os.path.join(ROOT, "..", "branding", "knot-loose", "KnotLoose_Logo.png")
OUT = os.path.join(ROOT, "store", "ads", "playable")
STORE_URL = "https://play.google.com/store/apps/details?id=com.eqbbusiness.knotloose"


def font_b64():
    f = TTFont(FONT)
    opts = subset.Options(); opts.flavor = "woff"; opts.layout_features = ["kern"]
    s = subset.Subsetter(opts); s.populate(text="".join(chr(c) for c in range(32, 127)) + "·'’!"); s.subset(f)
    buf = io.BytesIO(); f.flavor = "woff"; f.save(buf)
    return base64.b64encode(buf.getvalue()).decode()


def logo_b64():
    im = Image.open(LOGO).convert("RGBA")
    im = im.crop(im.getbbox())
    im.thumbnail((640, 640), Image.LANCZOS)
    buf = io.BytesIO(); im.save(buf, "WEBP", quality=88)
    return base64.b64encode(buf.getvalue()).decode()


def build(level_json):
    tpl = open(os.path.join(HERE, "playable.html"), encoding="utf-8").read()
    level = json.load(open(level_json, encoding="utf-8"))
    base = (tpl.replace("__LEVEL_JSON__", json.dumps(level, separators=(",", ":")))
               .replace("__FONT_B64__", font_b64()).replace("__LOGO_B64__", logo_b64()).replace("__STORE_URL__", STORE_URL))
    os.makedirs(OUT, exist_ok=True)
    mraid = base.replace("__HEAD_EXTRA__", '<script src="mraid.js"></script>')
    p = os.path.join(OUT, "knot_loose_playable_mraid.html")
    open(p, "w", encoding="utf-8").write(mraid)
    print(f"wrote {p} ({os.path.getsize(p) / 1024:.0f} KB)")
    google = base.replace("__HEAD_EXTRA__", '<meta name="ad.size" content="width=320,height=480">\n'
                          '<script type="text/javascript" src="https://tpc.googlesyndication.com/pagead/gadgets/html5/api/exitapi.js"></script>')
    z = os.path.join(OUT, "knot_loose_playable_google.zip")
    with zipfile.ZipFile(z, "w", zipfile.ZIP_DEFLATED) as zf:
        zf.writestr("index.html", google)
    print(f"wrote {z} ({os.path.getsize(z) / 1024:.0f} KB)")
    # a plain copy to open in a browser while testing (no mraid.js request)
    open(os.path.join(OUT, "preview.html"), "w", encoding="utf-8").write(base.replace("__HEAD_EXTRA__", ""))


if __name__ == "__main__":
    build(sys.argv[1])
