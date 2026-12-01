"""Builds Knot Loose's cinematic "coming soon" trailer from gameplay recorded with Tools/promo/rec.py ("trailer" clips).

    python Tools/promo/rec.py <clips_dir> trailer                      (records the clips from the open Editor)
    python Tools/promo/make_trailer.py <clips_dir> [vertical|landscape|all] [--preview]

Writes store/video/knotloose_coming_soon_landscape_1920x1080.mp4 (YouTube) and
store/video/knotloose_coming_soon_vertical_1080x1920.mp4 (Shorts, Reels, TikTok, Facebook), H.264 + AAC, 30 fps, loudness-normalised (about -16 LUFS).

It follows Dockside's promo video (dockside-dispatch/Tools/promo/make_video.py): real gameplay in a framed box on a
gradient, a caption beside it (landscape) or above it (vertical), crossfades, the game's own sounds where they played, and
an end card. On top of that template it adds the trailer's cinematic parts:
  - a cold open on the harbour with its menu hidden, full screen, letterboxed, with a slow push-in;
  - the logo landing with a flash and a light sweep;
  - a full-screen tour of the four ports, each at a different hour;
  - an original synthesised score (no licence needed) that builds from a soft pad to the gameplay groove, rises into
    the end card and lands on a low hit;
  - a "Coming soon" end card on the night harbour, with a QR code to the early-access sign-up (landscape).
Everything plays at PACE (0.75x): the footage (in-between frames blended), captions and transitions, so each beat has
time to land; scene durations in the lists below are in game time, so the video runs 1/PACE times longer.
--preview writes a contact sheet of key frames instead of the video.

Wording follows the store rules (store/README.md): parent-facing, no "best" / "#1" / "download now", no Japanese script.
"""
import math, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
import scipy.io.wavfile as wavfile
import imageio_ffmpeg

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from make_ads import (AUDIO, CREAM, FONT_B, FONT_S, GOLD, INK, LOGO, RED, ROOT, Clip, Renderer as AdRenderer,  # noqa: E402
                      ease, fit_font, gradient, load_wav, rounded_mask, text_block, wrap)

OUT = os.path.join(ROOT, "store", "video")
FPS, SR = 30, 48000
XF = 10                       # crossfade frames between scenes (a touch slower than the ads: it's a trailer)
PACE = 0.75                   # the whole cut plays at 0.75x: footage (in-between frames blended), captions, transitions;
                              # the score is built for the slower timeline at its own tempo, the sounds keep their pitch
SITE = "games.eqbsolutions.com"
QR_URL = "https://games.eqbsolutions.com/#early-access"

SKY = ("#6EC4FF", "#2B8FD6")
SUNSET = ("#FFB27E", "#D9607A")
SEA = ("#5FB3EA", "#2F5BD9")
NIGHT = ("#5A6FA0", "#232A44")
CORAL = ("#FF9F7E", "#C2453A")
DUSK = ("#7A63D6", "#2E2A5E")

# Scene kinds:
#   open  - full screen, letterboxed, slow push-in; `lines` fade in one after another (the cold open)
#   logo  - the logo lands over the blurred harbour, with `tag` underneath
#   ports - full screen tour: `cuts` of the harbour, each with its port name; `title` across the top
#   box   - Dockside's layout: footage framed on a gradient, `title` (+ `sub` in landscape) beside or above it;
#           a box scene may be `cuts` (a quick montage inside the frame, each with a `chip` label)
#   end   - the coming-soon card
# A cut / clip start is a frame number, or (sound, seconds) = relative to the first time that sound played in the clip.
LANDSCAPE = [
    dict(kind="open", clip="home_lantern", start=24, dur=6.2, lines=["A quiet harbour.", "And a lot of tangled rope."]),
    dict(kind="logo", clip="home_lantern", start=210, dur=3.4, tag="A cosy rope puzzle"),
    dict(kind="box", clip="solve_l14", start=("swish", -1.0), dur=5.4, title="Only the top\nrope can move",
         sub="Read the tangle, then pull the ropes free, one by one", bg=SKY),
    dict(kind="box", clip="fail_l16", start=("blocked", -0.8), dur=4.0, title="Wrong rope?\nIt snaps back",
         sub="A wrong pull costs a heart. No timers, ever.", bg=CORAL),
    dict(kind="ports", dur=7.6, title="Four harbour ports", cuts=[
        dict(clip="home_seto", start=30, dur=2.0, name="Seto Harbour", when="Morning"),
        dict(clip="home_lantern", start=60, dur=2.0, name="Lantern Bay", when="Sunset"),
        dict(clip="home_kujira", start=30, dur=2.0, name="Kujira Point", when="Midday"),
        dict(clip="home_hoshi", start=30, dur=2.2, name="Hoshi Reef", when="Night"),
    ]),
    dict(kind="box", dur=6.0, title="200 levels", sub="Pegs, hatches, tarps and pulleys join the ropes as you sail on",
         bg=DUSK, cuts=[
             dict(clip="solve_l44", start=("swish", 0.4), dur=2.0, chip="Lantern Bay"),
             dict(clip="solve_l74", start=("swish", 0.4), dur=2.0, chip="Kujira Point"),
             dict(clip="solve_l104", start=("swish", 0.4), dur=2.0, chip="Hoshi Reef"),
         ]),
    dict(kind="box", clip="hard_l20", start=("win", -2.6), dur=4.2, title="Every 5th level\nfights back",
         sub="Hard levels pay extra coins", bg=NIGHT),
    dict(kind="box", clip="knot_bowline", start=("swish", -1.2), dur=5.0, title="Real knots,\ntaken apart",
         sub="Some decks are a real knot cut into pieces. This one is a bowline.", bg=SEA),
    dict(kind="box", clip="lesson_bowline", start=15, dur=4.2, title="Learn it\nstep by step",
         sub="Four steps and a trick from Kamo the gull for every knot", bg=SUNSET),
    dict(kind="box", dur=6.4, title="Then tie it\nyourself", sub="Over or under? Lead the rope through, then pull it tight",
         bg=SUNSET, cuts=[
             dict(clip="lesson_bowline", start=("click", -2.0), dur=3.4),
             dict(clip="lesson_bowline", start=("cinch", -1.8), dur=3.2),
         ]),
    dict(kind="end", clip="home_hoshi", start=30, dur=7.0),
]

VERTICAL = [
    dict(kind="open", clip="home_lantern", start=24, dur=4.6, lines=["A quiet harbour.", "And a lot of\ntangled rope."]),
    dict(kind="logo", clip="home_lantern", start=170, dur=2.8, tag="A cosy rope puzzle"),
    dict(kind="box", clip="solve_l14", start=("swish", -1.0), dur=3.8, title="Only the top\nrope can move", bg=SKY),
    dict(kind="box", clip="fail_l16", start=("blocked", -0.8), dur=3.2, title="Wrong rope?\nIt snaps back", bg=CORAL),
    dict(kind="ports", dur=5.4, title="Four harbour\nports", cuts=[
        dict(clip="home_seto", start=30, dur=1.4, name="Seto Harbour", when="Morning"),
        dict(clip="home_lantern", start=60, dur=1.4, name="Lantern Bay", when="Sunset"),
        dict(clip="home_kujira", start=30, dur=1.4, name="Kujira Point", when="Midday"),
        dict(clip="home_hoshi", start=30, dur=1.6, name="Hoshi Reef", when="Night"),
    ]),
    dict(kind="box", dur=4.2, title="200 levels", bg=DUSK, cuts=[
        dict(clip="solve_l44", start=("swish", 0.4), dur=1.4, chip="Lantern Bay"),
        dict(clip="solve_l74", start=("swish", 0.4), dur=1.4, chip="Kujira Point"),
        dict(clip="solve_l104", start=("swish", 0.4), dur=1.4, chip="Hoshi Reef"),
    ]),
    dict(kind="box", clip="knot_bowline", start=("swish", -1.2), dur=3.6, title="Real knots,\ntaken apart", bg=SEA),
    dict(kind="box", clip="lesson_bowline", start=15, dur=3.0, title="Learn it\nstep by step", bg=SUNSET),
    dict(kind="box", dur=4.8, title="Then tie it\nyourself", bg=SUNSET, cuts=[
        dict(clip="lesson_bowline", start=("click", -2.0), dur=2.6),
        dict(clip="lesson_bowline", start=("cinch", -1.5), dur=2.4),
    ]),
    dict(kind="end", clip="home_hoshi", start=30, dur=5.6),
]


# ---------- small drawing helpers ----------

def load_logo():
    """The game's logo (with its 結 hanko stamp: a visual theme, kept), trimmed to its edges."""
    im = Image.open(LOGO).convert("RGBA")
    return im.crop(im.getbbox())


def spaced(text, font, fill, tracking=0, stroke=0, shadow=True):
    """One line of text with extra letter spacing, on a transparent image, with a soft shadow for footage."""
    d = ImageDraw.Draw(Image.new("RGB", (1, 1)))
    widths = [d.textlength(ch, font=font) for ch in text]
    asc, desc = font.getmetrics()
    w = int(sum(widths) + tracking * (len(text) - 1) + 2 * stroke + 40)
    h = asc + desc + 2 * stroke + 40
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dd = ImageDraw.Draw(img)
    x = 20 + stroke
    for ch, cw in zip(text, widths):
        dd.text((x, 20 + stroke), ch, font=font, fill=fill, stroke_width=stroke, stroke_fill=INK)
        x += cw + tracking
    if shadow:
        a = img.split()[3].filter(ImageFilter.GaussianBlur(10)).point(lambda v: int(v * 0.6))
        sh = Image.new("RGBA", img.size, (10, 6, 24, 0)); sh.putalpha(a)
        base = Image.new("RGBA", img.size, (0, 0, 0, 0))
        base.alpha_composite(sh, (0, 4))
        base.alpha_composite(img)
        img = base
    return img


def alpha_paste(img, layer, x, y, k=1.0):
    if k <= 0: return
    if k >= 1:
        img.paste(layer, (int(x), int(y)), layer)
    else:
        img.paste(layer, (int(x), int(y)), layer.split()[3].point(lambda v: int(v * k)))


def cover(im, w, h, zoom=1.0, cx=0.5, cy=0.5):
    """Scale `im` to cover w x h, zoomed by `zoom` about (cx, cy) (fractions of the image)."""
    s = max(w / im.width, h / im.height) * zoom
    cw, ch = w / s, h / s
    x0 = min(max(0, im.width * cx - cw / 2), im.width - cw)
    y0 = min(max(0, im.height * cy - ch / 2), im.height - ch)
    return im.resize((w, h), Image.BILINEAR, box=(x0, y0, x0 + cw, y0 + ch))


def soft_blur(im, k=8, r=2.2):
    """A cheap heavy blur: down, blur, up."""
    small = im.resize((max(1, im.width // k), max(1, im.height // k)), Image.BILINEAR).filter(ImageFilter.GaussianBlur(r))
    return small.resize(im.size, Image.BICUBIC)


def vignette(w, h, strength=0.55):
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.sqrt(((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    v = 1 - strength * np.clip((d - 0.55) / 0.9, 0, 1) ** 1.6
    return v[..., None]


def pill(label, font, fill, text_fill=CREAM, pad=56, h=96, outline=INK):
    tw = ImageDraw.Draw(Image.new("RGB", (1, 1))).textlength(label, font=font)
    pw = int(tw + pad * 2)
    im = Image.new("RGBA", (pw, h + 10), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((0, 10, pw - 1, h + 9), h // 2, fill=INK + (255,))
    d.rounded_rectangle((0, 0, pw - 1, h - 1), h // 2, fill=fill, outline=outline, width=5)
    asc, desc = font.getmetrics()
    d.text(((pw - tw) / 2, (h - asc - desc) / 2 + 2), label, font=font, fill=text_fill)
    return im


def qr_card(size, label_px):
    import qrcode
    q = qrcode.QRCode(border=0, error_correction=qrcode.constants.ERROR_CORRECT_M)
    q.add_data(QR_URL); q.make(fit=True)
    code = q.make_image(fill_color=INK, back_color="white").convert("RGB").resize((size, size), Image.NEAREST)
    pad, gap = size // 9, 14
    f = ImageFont.truetype(FONT_B, label_px)
    asc, desc = f.getmetrics()
    cw, ch = size + pad * 2, size + pad * 2 + asc + desc + gap
    card = Image.new("RGBA", (cw, ch + 10), (0, 0, 0, 0))
    d = ImageDraw.Draw(card)
    d.rounded_rectangle((0, 10, cw - 1, ch + 9), 34, fill=INK + (255,))
    d.rounded_rectangle((0, 0, cw - 1, ch - 1), 34, fill=(255, 255, 255, 255), outline=INK, width=5)
    card.paste(code, (pad, pad))
    label = "Scan for early access"
    tw = d.textlength(label, font=f)
    d.text(((cw - tw) / 2, pad + size + gap - 4), label, font=f, fill=INK)
    return card


# ---------- the renderer ----------

class Trailer:
    _touch = AdRenderer._touch        # the player's finger, as in the ads

    def __init__(self, clips_dir, scenes, w, h):
        self.w, self.h = w, h
        self.vertical = h > w
        self.suffix = "_p" if self.vertical else "_l"
        self.scenes = scenes
        self.clips = {}
        self.logo = load_logo()
        for s in scenes:
            cuts = s.get("cuts") or ([dict(clip=s["clip"], start=s["start"], dur=s["dur"])] if s.get("clip") else [])
            t = 0
            for c in cuts:
                c["c"] = self._clip(clips_dir, c["clip"])
                c["f0"] = c["c"].anchor(c["start"])
                c["n"] = int(round(c["dur"] * FPS))
                c["t0"] = t
                t += c["n"]
            s["cuts"] = cuts
            s["n"] = int(round(s["dur"] * FPS))
            if cuts and not s.get("clip"):        # a montage runs as long as its cuts
                s["n"] = max(s["n"], t)
        t = 0
        for s in scenes:
            s["g0"] = t
            t += s["n"] - XF
        self.total = t + XF                       # in content frames (frame() takes content time)
        self.frames = int(self.total / PACE)      # frames in the video: content time = frame * PACE
        self._cache = {}
        self.vig = vignette(w, h)
        # Harbour shots: how far in to frame the harbour (portrait has the empty deck under the sea: crop above it).
        self.hzoom, self.hcy = (1.32, 0.30) if self.vertical else (1.05, 0.42)
        self.bar = int((h - w / 2.39) / 2) if not self.vertical else 150    # letterbox bars
        self._layout()
        for s in scenes: getattr(self, "_prep_" + s["kind"])(s)

    def _clip(self, root, name):
        key = name + self.suffix
        if key not in self.clips: self.clips[key] = Clip(os.path.join(root, key))
        return self.clips[key]

    # ----- layout (Dockside's) -----
    def _layout(self):
        w, h = self.w, self.h
        if self.vertical:
            fw = 820; fh = round(fw * 16 / 9)
            self.box = ((w - fw) // 2, h - fh - 60, fw, fh)
            self.cap = (60, 80, w - 120, self.box[1] - 80 - 26)
            self.title_px = 96
        else:
            fw = 1200; fh = round(fw * 9 / 16)
            self.box = (w - fw - 90, (h - fh) // 2, fw, fh)
            self.cap = (90, 120, self.box[0] - 90 - 60, h - 240)
            self.title_px = 86
        self.radius = 44 if self.vertical else 30
        self.mask = rounded_mask(self.box[2:], self.radius)
        x, y, fw, fh = self.box
        b = 14
        frame = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        sh = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        ImageDraw.Draw(sh).rounded_rectangle((x - b + 8, y - b + 20, x + fw + b + 8, y + fh + b + 20), self.radius + b, fill=(20, 12, 40, 120))
        frame.alpha_composite(sh.filter(ImageFilter.GaussianBlur(18)))
        ImageDraw.Draw(frame).rounded_rectangle((x - b, y - b, x + fw + b, y + fh + b), self.radius + b, fill=INK + (255,))
        self.frame_layer = frame

    # ----- prepare -----
    def _prep_open(self, s):
        f = ImageFont.truetype(FONT_B, 66 if self.vertical else 62)
        s["lines"] = [[spaced(l, f, CREAM, tracking=3) for l in line.split("\n")] for line in s["lines"]]

    def _prep_logo(self, s):
        lw = 760 if self.vertical else 860
        s["logoimg"] = self.logo.resize((lw, round(lw * self.logo.height / self.logo.width)), Image.LANCZOS)
        s["tagimg"] = spaced(s["tag"], ImageFont.truetype(FONT_S, 52 if self.vertical else 48), CREAM, tracking=4)

    def _prep_ports(self, s):
        tf = ImageFont.truetype(FONT_B, 84 if self.vertical else 76)
        s["titleimg"] = [spaced(l, tf, CREAM, tracking=2, stroke=6) for l in s["title"].split("\n")]
        nf = ImageFont.truetype(FONT_B, 76 if self.vertical else 70)
        wf = ImageFont.truetype(FONT_S, 40 if self.vertical else 38)
        for c in s["cuts"]:
            c["nameimg"] = spaced(c["name"], nf, CREAM, tracking=2, stroke=6)
            c["whenimg"] = spaced(c["when"].upper(), wf, (255, 236, 190, 255), tracking=10)

    def _prep_box(self, s):
        w, h = self.w, self.h
        big = gradient(int(w * 1.08), int(h * 1.08), *s["bg"])
        s["bgbig"] = big
        cx, cy, cw, ch = self.cap
        parts = []
        lines = s["title"].split("\n")
        tf = fit_font(lines, FONT_B, self.title_px, cw, stroke=7)
        parts.append(("title", text_block(lines, tf, CREAM, cw, "center" if self.vertical else "left", stroke=7)))
        if s.get("sub") and not self.vertical:
            sf = ImageFont.truetype(FONT_S, 42)
            parts.append(("sub", text_block(wrap(s["sub"], sf, cw), sf, (255, 255, 255, 240), cw, "left")))
        # Montage cuts name their port on a tag under the caption (inside the frame it would cover the game's buttons).
        cf = ImageFont.truetype(FONT_B, 40 if self.vertical else 36)
        chips = [c for c in s["cuts"] if c.get("chip")]
        for c in chips:
            c["chipimg"] = pill(c["chip"], cf, (255, 255, 255, 240), text_fill=INK, pad=34, h=66 if self.vertical else 62, outline=INK)
        if chips:
            parts.append(("chip", Image.new("RGBA", (1, max(c["chipimg"].height for c in chips)), (0, 0, 0, 0))))
        gap = 24
        th = sum(p.height for _, p in parts) + gap * (len(parts) - 1)
        if th > ch:
            k = ch / th
            parts = [(n, p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS)) for n, p in parts]
            th = sum(p.height for _, p in parts) + gap * (len(parts) - 1)
        y = cy + (ch - th) // 2
        s["parts"] = []
        for n, p in parts:
            if n == "chip":
                s["chip_y"] = y
                continue
            x = cx + (cw - p.width) // 2 if self.vertical else cx
            s["parts"].append((p, x, y))
            y += p.height + gap

    def _prep_end(self, s):
        w, h = self.w, self.h
        v = self.vertical
        lw = 700 if v else 640
        s["logoimg"] = self.logo.resize((lw, round(lw * self.logo.height / self.logo.width)), Image.LANCZOS)
        s["soon"] = spaced("COMING SOON", ImageFont.truetype(FONT_B, 104 if v else 96), GOLD, tracking=12, stroke=7)
        s["to"] = spaced("to Google Play and the App Store", ImageFont.truetype(FONT_S, 46 if v else 42), CREAM, tracking=1)
        pf = ImageFont.truetype(FONT_B, 44 if v else 40)
        gp = pill("Google Play", pf, RED, h=92 if v else 84)
        ap = pill("App Store", pf, (47, 91, 217), h=92 if v else 84)
        gap = 28
        row = Image.new("RGBA", (gp.width + ap.width + gap, max(gp.height, ap.height)), (0, 0, 0, 0))
        row.paste(gp, (0, 0), gp); row.paste(ap, (gp.width + gap, 0), ap)
        s["pills"] = row
        s["site"] = spaced(SITE, ImageFont.truetype(FONT_S, 40 if v else 36), (255, 255, 255, 230), tracking=2)
        items = [s["logoimg"], s["soon"], s["to"], s["pills"], s["site"]]
        gaps = [10, -6, 34, 26] if v else [6, -8, 30, 22]
        total = sum(i.height for i in items) + sum(gaps)
        y = (h - total) // 2 - (110 if v else 0)            # vertical: clear of the Reels/Shorts caption bar
        cx = w // 2 if v else int(w * 0.37)
        s["pos"] = []
        for i, it in enumerate(items):
            s["pos"].append((cx - it.width // 2, y))
            y += it.height + (gaps[i] if i < len(gaps) else 0)
        s["items"] = items
        if not v:
            q = qr_card(330, 32)
            s["items"].append(q)
            s["pos"].append((int(w * 0.80) - q.width // 2, (h - q.height) // 2))

    # ----- drawing -----
    def _cut_at(self, s, t):
        for c in reversed(s["cuts"]):
            if t >= c["t0"]: return c, t - c["t0"]
        return s["cuts"][0], t

    def _bars(self, img, k):
        if k <= 0: return
        b = int(self.bar * k)
        d = ImageDraw.Draw(img)
        d.rectangle((0, 0, self.w, b), fill=(0, 0, 0))
        d.rectangle((0, self.h - b, self.w, self.h), fill=(0, 0, 0))

    def _src(self, clip, f):
        """Clip frame at a fractional index: the two nearest recorded frames, blended."""
        i = int(math.floor(f)); k = f - i
        a = self._raw(clip, i)
        return a if k < 0.02 else Image.blend(a, self._raw(clip, i + 1), k)

    def _raw(self, clip, i):
        key = (clip.dir, max(0, min(clip.n - 1, i)))
        if key not in self._cache:
            if len(self._cache) > 24: self._cache.pop(next(iter(self._cache)))
            self._cache[key] = clip.frame(key[1])
        return self._cache[key]

    def _full(self, c, t, zoom, cy=None):
        im = cover(self._src(c["c"], c["f0"] + t), self.w, self.h, zoom * self.hzoom, 0.5, self.hcy if cy is None else cy)
        return Image.fromarray(np.clip(np.asarray(im, np.float32) * self.vig, 0, 255).astype(np.uint8))

    def draw_open(self, s, t):
        c, lt = self._cut_at(s, t)
        img = self._full(c, lt, 1.0 + 0.07 * t / s["n"])
        self._bars(img, ease(t / 30))
        # the lines appear one after another in the lower third, the first fading as the second arrives
        per = s["n"] / len(s["lines"])
        for i, line in enumerate(s["lines"]):
            a = ease((t - 14 - i * per) / 16)
            out = 1 - ease((t - (i + 1) * per + 4) / 10) if i < len(s["lines"]) - 1 else 1
            k = min(a, out)
            if k <= 0: continue
            hh = sum(l.height for l in line) - 20 * (len(line) - 1)
            y = self.h - self.bar - hh - (90 if not self.vertical else 260)
            for l in line:
                alpha_paste(img, l, (self.w - l.width) // 2, y + int((1 - a) * 18), k)
                y += l.height - 20
        return img

    def draw_logo(self, s, t):
        c, lt = self._cut_at(s, t)
        bg = soft_blur(self._full(c, lt, 1.12))
        img = Image.blend(bg, Image.new("RGB", bg.size, (18, 14, 40)), 0.35)
        self._bars(img, 1 - ease((t - s["n"] + 16) / 14))
        lg = s["logoimg"]
        k = ease(t / 10)
        sc = 1.18 - 0.18 * k
        l2 = lg.resize((int(lg.width * sc), int(lg.height * sc)), Image.LANCZOS)
        y0 = (self.h - lg.height) // 2 - (60 if self.vertical else 40)
        x = (self.w - l2.width) // 2
        y = y0 + (lg.height - l2.height) // 2
        alpha_paste(img, l2, x, y, k)
        # a light sweep across the logo once it has landed
        st = (t - 14) / 22
        if 0 <= st <= 1 and k >= 1:
            band = Image.new("L", l2.size, 0)
            d = ImageDraw.Draw(band)
            bx = -l2.width * 0.3 + st * l2.width * 1.6
            d.polygon([(bx, 0), (bx + 90, 0), (bx + 30, l2.height), (bx - 60, l2.height)], fill=150)
            band = ImageChops.multiply(band.filter(ImageFilter.GaussianBlur(14)), l2.split()[3])
            img.paste(Image.new("RGB", l2.size, (255, 250, 230)), (x, y), band)
        tk = ease((t - 16) / 14)
        tg = s["tagimg"]
        alpha_paste(img, tg, (self.w - tg.width) // 2, y0 + lg.height + 10 + int((1 - tk) * 20), tk)
        if t < 5:    # the flash as it lands
            img = Image.blend(img, Image.new("RGB", img.size, (255, 248, 232)), 0.55 * (1 - t / 5))
        return img

    def draw_ports(self, s, t):
        c, lt = self._cut_at(s, t)
        img = self._full(c, lt, 1.04 + 0.05 * lt / c["n"])
        # a quick dissolve between ports
        idx = s["cuts"].index(c)
        if idx > 0 and lt < 6:
            p = s["cuts"][idx - 1]
            img = Image.blend(self._full(p, p["n"] + lt, 1.09), img, ease((lt + 1) / 6))
        self._bars(img, 1)
        # the title across the top of the picture, the port name in the lower left
        y = self.bar + (40 if not self.vertical else 70)
        k = ease((t - 2) / 12)
        for tl in s["titleimg"]:
            alpha_paste(img, tl, (self.w - tl.width) // 2, y + int((1 - k) * 20), k)
            y += tl.height - 62
        nk = ease((lt - 3) / 9)
        yb = self.h - self.bar - (60 if not self.vertical else 120)
        # portrait: lower left (the lighthouse is on the right); landscape: lower right (it's on the left)
        def nx(im): return 70 - int((1 - nk) * 30) if self.vertical else self.w - 80 - im.width + int((1 - nk) * 30)
        alpha_paste(img, c["whenimg"], nx(c["whenimg"]), yb - c["nameimg"].height - c["whenimg"].height + 30, nk)
        alpha_paste(img, c["nameimg"], nx(c["nameimg"]), yb - c["nameimg"].height + 10, nk)
        return img

    def draw_box(self, s, t):
        w, h = self.w, self.h
        big = s["bgbig"]
        dx = int((big.width - w) * (0.15 + 0.7 * t / s["n"]))         # the background drifts slowly
        dy = int((big.height - h) * 0.5)
        img = big.crop((dx, dy, dx + w, dy + h))
        img.paste(self.frame_layer, (0, 0), self.frame_layer)
        x, y, fw, fh = self.box
        c, lt = self._cut_at(s, t)
        foot = self._src(c["c"], c["f0"] + lt)
        if foot.size != (fw, fh): foot = foot.resize((fw, fh), Image.LANCZOS)
        idx = s["cuts"].index(c)
        if idx > 0 and lt < 5:      # a quick dissolve inside the frame between montage cuts
            p = s["cuts"][idx - 1]
            pf = self._src(p["c"], p["f0"] + p["n"] + lt).resize((fw, fh), Image.LANCZOS)
            foot = Image.blend(pf, foot, ease((lt + 1) / 5))
        img.paste(foot, (x, y), self.mask)
        self._touch(img, dict(c=c["c"], f0=c["f0"]), int(round(lt)))
        if c.get("chipimg"):
            ck = ease((lt - 2) / 8)
            ch = c["chipimg"]
            cx0 = (self.w - ch.width) // 2 if self.vertical else self.cap[0]
            alpha_paste(img, ch, cx0, s["chip_y"] + int((1 - ck) * 16), ck)
        for i, (p, px, py) in enumerate(s["parts"]):
            k = ease((t - 4 - i * 6) / 12)
            alpha_paste(img, p, px, py + int((1 - k) * 34), k)
        return img

    def draw_end(self, s, t):
        c, lt = self._cut_at(s, t)
        bg = soft_blur(self._full(c, lt, 1.06 + 0.04 * t / s["n"]), k=5, r=1.6)
        img = Image.blend(bg, Image.new("RGB", bg.size, (14, 12, 36)), 0.42)
        for i, (it, (x, y)) in enumerate(zip(s["items"], s["pos"])):
            k = ease((t - 2 - i * 6) / 14)
            if k <= 0: continue
            if i == 0:   # the logo settles in
                sc = 1.1 - 0.1 * k
                lg = it.resize((int(it.width * sc), int(it.height * sc)), Image.LANCZOS)
                alpha_paste(img, lg, x + (it.width - lg.width) // 2, y + (it.height - lg.height) // 2, k)
            elif i == 1:  # COMING SOON: the letters close in from wide spacing
                sc = 1.12 - 0.12 * k
                sn = it.resize((int(it.width * sc), it.height), Image.LANCZOS)
                alpha_paste(img, sn, x + (it.width - sn.width) // 2, y, k)
            elif i == 5:  # the QR card: scales up, then holds still so phones can read it
                sc = 0.9 + 0.1 * k
                q = it if k >= 1 else it.resize((int(it.width * sc), int(it.height * sc)), Image.LANCZOS)
                alpha_paste(img, q, x + (it.width - q.width) // 2, y + (it.height - q.height) // 2, k)
            else:
                alpha_paste(img, it, x, y + int((1 - k) * 26), k)
        return img

    def scene_frame(self, s, t):
        return getattr(self, "draw_" + s["kind"])(s, t)

    def frame(self, g):
        cur = max(i for i, s in enumerate(self.scenes) if s["g0"] <= g)
        s = self.scenes[cur]
        img = self.scene_frame(s, g - s["g0"])
        if cur > 0 and g - s["g0"] < XF and s["kind"] != "logo":     # the logo cuts in on its flash
            p = self.scenes[cur - 1]
            img = Image.blend(self.scene_frame(p, g - p["g0"]), img, ease((g - s["g0"] + 1) / XF))
        if g < 18: img = Image.blend(Image.new("RGB", img.size), img, g / 18)
        if g > self.total - 14: img = Image.blend(Image.new("RGB", img.size), img, max(0, self.total - g) / 14)
        return img

    # ----- audio -----
    def marks(self):
        """Seconds at which the score changes: the logo lands, the groove starts, the end card lands."""
        sec = FPS * PACE
        at = {s["kind"]: s["g0"] / sec for s in reversed(self.scenes)}
        return at["logo"], at["logo"] + next(s["n"] for s in self.scenes if s["kind"] == "logo") / sec, at["end"]

    def audio(self):
        total = self.frames / FPS
        n = int(total * SR) + SR
        out = np.zeros(n)
        cache = {}
        for s in self.scenes:
            if s["kind"] not in ("box",): continue       # the harbour shots carry the score alone
            for c in s["cuts"]:
                for f, name, vol in c["c"].sfx:
                    local = f - c["f0"]
                    if local < 0 or local >= c["n"] - 3: continue
                    if name not in cache:
                        p = os.path.join(AUDIO, name + ".wav")
                        if not os.path.exists(p): continue
                        cache[name] = load_wav(p)
                    clip = cache[name] * vol * 0.7
                    at = int((s["g0"] + c["t0"] + local) / (FPS * PACE) * SR)
                    end = min(n, at + len(clip))
                    out[at:end] += clip[:end - at]
        logo, groove, end = self.marks()
        win = load_wav(os.path.join(AUDIO, "win.wav")) * 0.45
        at = int((end + 0.35) * SR)
        out[at:at + len(win)] += win[:max(0, min(len(win), n - at))]
        mix = out + score(total + 1, logo, groove, end)[:n]
        tn = int(total * SR)
        fade = int(1.6 * SR)
        mix[tn - fade:tn] *= np.linspace(1, 0, fade) ** 1.5
        peak = np.max(np.abs(mix)) or 1
        return (mix / max(peak, 1.0) * 0.89)[:tn]


# ---------- the score ----------

def score(seconds, logo, groove, end):
    """An original cinematic cue in F major: a soft pad and a slow bell motif for the cold open, a low hit as the logo
    lands, the game's bright plucked groove (as in the ads) with a soft kick and low drums under the gameplay, a noise
    riser into the end card, a big low hit on it, then the pad alone, ringing out."""
    n = int(seconds * SR) + SR
    t = np.arange(n) / SR
    out = np.zeros(n)
    hz = lambda m: 440 * 2 ** ((m - 69) / 12)
    rng = np.random.default_rng(7)

    def add(at, sig, gain=1.0):
        a = int(at * SR)
        if a >= n or a < 0: return
        e = min(n, a + len(sig))
        out[a:e] += gain * sig[:e - a]

    def env_seg(length, attack, release):
        k = np.arange(int(length * SR)) / SR
        return np.minimum(1, k / attack) * np.minimum(1, np.maximum(0, (length - k) / release))

    # Pad: F - Dm - Bb - C, two bars each in the open, then under everything (quieter in the groove).
    chords = [[53, 57, 60, 65], [50, 53, 57, 62], [46, 50, 53, 58], [48, 52, 55, 60]]
    beat = 60 / 100
    bar = beat * 4
    pad_len = bar * 2
    k = 0
    tt0 = 0.0
    while tt0 < seconds:
        ch = chords[k % 4]
        seg = env_seg(pad_len + 0.8, 0.9, 1.2)
        kk = np.arange(len(seg)) / SR
        sig = np.zeros(len(seg))
        for m in ch:
            f = hz(m)
            sig += np.sin(2 * np.pi * f * kk) + 0.35 * np.sin(2 * np.pi * f * 1.004 * kk) + 0.12 * np.sin(2 * np.pi * 2 * f * kk)
        level = 0.030 if tt0 < groove or tt0 >= end else 0.016
        add(tt0, seg * sig, level)
        tt0 += pad_len
        k += 1

    # Bell motif in the cold open (a slow rising figure), and again softly on the end card.
    def bell(at, m, gain):
        L = int(2.4 * SR); kk = np.arange(L) / SR; f = hz(m)
        sig = (np.sin(2 * np.pi * f * kk) + 0.5 * np.sin(2 * np.pi * 2.76 * f * kk) * np.exp(-kk / 0.4)) * np.exp(-kk / 1.1)
        add(at, sig * np.minimum(1, kk / 0.004), gain)
    motif = [72, 74, 77, 76, 72, 69]
    for i, m in enumerate(motif):
        at = 0.6 + i * beat * 1.5
        if at < logo - 0.3: bell(at, m, 0.05)
    for i, m in enumerate([77, 76, 72, 74, 77]):
        bell(end + 1.2 + i * beat * 1.5, m, 0.04)

    # Low hits: the logo and the end card.
    def boom(at, gain):
        L = int(2.8 * SR); kk = np.arange(L) / SR
        f = 55 * np.exp(-kk / 0.9) + 32
        ph = 2 * np.pi * np.cumsum(f) / SR
        sig = np.sin(ph) * np.exp(-kk / 0.9) + 0.4 * rng.standard_normal(L) * np.exp(-kk / 0.04)
        add(at, sig, gain)
    boom(logo, 0.42)
    boom(end, 0.5)

    # Risers: filtered noise swelling into the logo and into the end card.
    def riser(stop, length, gain):
        L = int(length * SR)
        noise = rng.standard_normal(L)
        spec = np.fft.rfft(noise)
        fr = np.fft.rfftfreq(L, 1 / SR)
        spec *= np.exp(-((fr - 3000) / 2500) ** 2)
        sig = np.fft.irfft(spec, L)
        sig /= np.max(np.abs(sig)) or 1
        kk = np.arange(L) / L
        add(stop - length, sig * kk ** 2.5, gain)
    riser(logo, 1.6, 0.10)
    riser(end, 2.4, 0.16)

    # The groove: plucked arpeggio (the ads' pattern), a soft kick on 1 and 3, low drums every other bar.
    b = 0
    while True:
        st = groove + b * bar
        if st >= end - 0.05: break
        ch = chords[(b // 2) % 4]
        for i, p in enumerate([0, 2, 1, 2, 0, 2, 1, 2]):
            at = st + i * beat / 2
            if at >= end - 0.05: break
            L = int(0.6 * SR); kk = np.arange(L) / SR; f = hz(ch[[0, 1, 2][p] % 3] + 12)
            pl = np.sin(2 * np.pi * f * kk) + 0.4 * np.sin(2 * np.pi * 2 * f * kk) + 0.15 * np.sin(2 * np.pi * 3 * f * kk)
            add(at, np.exp(-kk / 0.16) * pl * np.minimum(1, kk / 0.003), 0.062 if i % 2 == 0 else 0.045)
        for i in (0, 2):
            at = st + i * beat
            if at >= end - 0.05: break
            L = int(0.35 * SR); kk = np.arange(L) / SR
            f = 90 * np.exp(-kk / 0.05) + 45
            add(at, np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-kk / 0.12), 0.20)
        if b % 2 == 1:
            for i, at in enumerate((st + beat * 3, st + beat * 3.5)):
                L = int(0.6 * SR); kk = np.arange(L) / SR
                f = 75 * np.exp(-kk / 0.15) + 55
                add(at, np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-kk / 0.25), 0.16 + 0.04 * i)
        b += 1

    # A little air on the groove: echo; then fade the very start in.
    d = int(beat * 0.5 * SR)
    out[d:] += 0.18 * out[:-d]
    out[:int(1.0 * SR)] *= np.linspace(0, 1, int(1.0 * SR))
    return out


def encode(r, path, preview=False):
    if preview:
        keys = []
        for s in r.scenes:
            if len(s["cuts"]) > 1:
                keys += [s["g0"] + c["t0"] + min(c["n"] - 1, 20) for c in s["cuts"]]
            else:
                keys.append(s["g0"] + min(s["n"] - 1, 40 if s["kind"] in ("open", "end", "logo") else 24))
        sc = 5 if r.vertical else 4
        tw, th = r.w // sc, r.h // sc
        cols = 8 if r.vertical else 5
        rows = math.ceil(len(keys) / cols)
        sheet = Image.new("RGB", (cols * (tw + 8), rows * (th + 8)), (255, 255, 255))
        for i, g in enumerate(keys):
            sheet.paste(r.frame(g).resize((tw, th)), ((i % cols) * (tw + 8), (i // cols) * (th + 8)))
        out = path.replace(".mp4", "_preview.png")
        sheet.save(out)
        print("preview:", out)
        return
    wav = path.replace(".mp4", "_audio.wav")
    wavfile.write(wav, SR, (r.audio() * 32767).astype(np.int16))
    ff = imageio_ffmpeg.get_ffmpeg_exe()
    cmd = [ff, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{r.w}x{r.h}", "-r", str(FPS),
           "-i", "-", "-i", wav, "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-pix_fmt", "yuv420p",
           "-profile:v", "high", "-af", "loudnorm=I=-14:TP=-1.5:LRA=11", "-ar", "48000", "-ac", "2", "-c:a", "aac", "-b:a", "192k",
           "-shortest", "-movflags", "+faststart", path]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    for g in range(r.frames):
        proc.stdin.write(r.frame(g * PACE).tobytes())
        if g % 300 == 0: print(f"  {os.path.basename(path)}: {g}/{r.frames}", flush=True)
    proc.stdin.close(); proc.wait()
    os.remove(wav)
    print(f"wrote {os.path.relpath(path, ROOT)} ({r.frames / FPS:.1f} s, {os.path.getsize(path) / 1e6:.1f} MB)")


def fresh(scenes):
    return [dict(s, cuts=[dict(c) for c in s["cuts"]]) if "cuts" in s else dict(s) for s in scenes]


if __name__ == "__main__":
    clips_dir = sys.argv[1]
    which = next((a for a in sys.argv[2:] if not a.startswith("--")), "all")
    preview = "--preview" in sys.argv
    os.makedirs(OUT, exist_ok=True)
    if which in ("landscape", "all"):
        encode(Trailer(clips_dir, fresh(LANDSCAPE), 1920, 1080), os.path.join(OUT, "knotloose_coming_soon_landscape_1920x1080.mp4"), preview)
    if which in ("vertical", "all"):
        encode(Trailer(clips_dir, fresh(VERTICAL), 1080, 1920), os.path.join(OUT, "knotloose_coming_soon_vertical_1080x1920.mp4"), preview)
