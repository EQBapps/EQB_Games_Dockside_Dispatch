"""Builds Knot Loose's ad creatives for the Prototype A test (GDD: "Prototype A", PLAN.md M4) from gameplay recorded with
Tools/promo/rec.py.

    python Tools/promo/make_ads.py <clips_dir> [all | <ad id> ...] [--preview]
    python Tools/promo/make_ads.py <clips_dir> store      (Play screenshots and the feature graphic)

Writes store/ads/knotloose_<ad>_<format>.mp4: H.264 + AAC, 30 fps. Formats: v = 1080 x 1920 (TikTok, Reels, Shorts,
Google App campaigns), s = 1080 x 1080 (Meta feeds), l = 1920 x 1080 (YouTube, the Play listing video).
Each ad opens on a different hook (the thing being tested), shows real gameplay with a finger where the player
touches, and ends on the logo card. The soundtrack is the game's own sound effects where they played, over an
original synthesised music bed (no licence needed). --preview writes a contact sheet of key frames instead.

Wording follows the parent-facing rules (store/README.md): nothing aimed at children, no learning-outcome claims,
no "best" / "#1" / "download now".
"""
import math, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import scipy.io.wavfile as wavfile
import imageio_ffmpeg

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GAME = os.path.join(ROOT, "KnotLoose", "Assets", "_Game")
FONT_B = os.path.join(GAME, "Resources", "Fonts", "MPLUSRounded1c-ExtraBold.ttf")
FONT_S = os.path.join(GAME, "Resources", "Fonts", "MPLUSRounded1c-Bold.ttf")
LOGO = os.path.join(GAME, "Branding", "KnotLoose_Logo.png")
ICON = os.path.join(GAME, "Branding", "KnotLoose_Icon.png")
KAMO = os.path.join(GAME, "Resources", "UI", "kamo_happy.png")
AUDIO = os.path.join(GAME, "Resources", "Audio")
OUT = os.path.join(ROOT, "store", "ads")
FPS, SR, XF = 30, 48000, 8          # frame rate, audio rate, crossfade frames
INK, CREAM, RED, BLUE, GOLD = (42, 33, 64), (255, 248, 232), (240, 80, 74), (47, 91, 217), (255, 201, 60)

SKY = ("#6EC4FF", "#2B8FD6")
SUNSET = ("#FFB27E", "#D9607A")
SEA = ("#5FB3EA", "#2F5BD9")
NIGHT = ("#5A6FA0", "#232A44")
CORAL = ("#FF9F7E", "#C2453A")

# A scene: clip folder (None = end card), where it starts (frame, or (sound, seconds) = relative to the first time that
# sound played), how long it runs, the caption and the background. "big" = the opening hook, set larger.
ADS = {
    # Hook: the core rule, stated as a challenge.
    "toprope": dict(formats="vs", scenes=[
        dict(clip="solve_l14", start=("swish", -1.0), dur=4.2, title="Only the TOP rope\ncan move", big=True, bg=SKY),
        dict(clip="solve_l14", start=("swish", 1.6), dur=4.4, title="Pull them free,\none by one", bg=SKY),
        dict(clip="solve_l9", start=("swish", 1.0), dur=4.0, title="Clear the deck!", bg=SEA),
        dict(clip=None, dur=3.6),
    ]),
    # Hook: a mistake. Fail openings often stop the scroll.
    "fail": dict(formats="vs", scenes=[
        dict(clip="fail_l16", start=("blocked", -0.9), dur=3.6, title="Wrong rope?\nSNAP!", big=True, bg=CORAL),
        dict(clip="fail_l16", start=("swish", -0.4), dur=5.2, title="Read the tangle.\nTop rope first.", bg=SKY),
        dict(clip="fail_l16", start=("win", -1.4), dur=2.6, title="Untangled!", bg=SEA),
        dict(clip=None, dur=3.6),
    ]),
    # Hook: a real knot, untied, then tied.
    "bowline": dict(formats="vs", scenes=[
        dict(clip="knot_bowline", start=("swish", -1.6), dur=4.6, title="Can you untie\na bowline?", big=True, bg=SEA),
        dict(clip="knot_bowline", start=("win", -2.6), dur=3.2, title="Every rope\nin the right order", bg=SEA),
        dict(clip="tie_bowline", start=("click", -2.2), dur=5.4, title="Now tie it\nyourself", bg=SUNSET),
        dict(clip=None, dur=3.6),
    ]),
    # Hook: the knot lessons.
    "learn": dict(formats="vs", scenes=[
        dict(clip="lesson_bowline", start=15, dur=3.6, title="Learn real\nsailor knots", big=True, bg=SUNSET),
        dict(clip="tie_overhand", start=("click", -1.8), dur=5.0, title="Over or under?\nYou choose", bg=SUNSET),
        dict(clip="tie_overhand", start=("win", -0.8), dur=3.0, title="Knot tied!", bg=CORAL),
        dict(clip=None, dur=3.6),
    ]),
    # Hook: difficulty.
    "hard": dict(formats="v", scenes=[
        dict(clip="hard_l20", start=("swish", -1.4), dur=4.2, title="Every 5th level\nfights back", big=True, bg=CORAL),
        dict(clip="hard_l20", start=("swish", 4.0), dur=4.6, title="Plan your pulls.\nNo timer.", bg=NIGHT),
        dict(clip="hard_l20", start=("win", -1.6), dur=2.8, title="Hard level\ncleared!", bg=CORAL),
        dict(clip=None, dur=3.6),
    ]),
    # Hook: pure satisfaction, quick cuts, rising notes.
    "satisfying": dict(formats="v", scenes=[
        dict(clip="solve_l9", start=("swish", -0.5), dur=3.6, title="So satisfying...", big=True, bg=SKY),
        dict(clip="knot_reef", start=("swish", 2.0), dur=3.6, title="...pull by pull", bg=SEA),
        dict(clip="solve_l14", start=("win", -2.0), dur=3.0, title="Deck clear!", bg=SKY),
        dict(clip=None, dur=3.6),
    ]),
    # The Play listing / YouTube video: everything, 30 s.
    "listing": dict(formats="l", scenes=[
        dict(clip="solve_l14", start=("swish", -1.0), dur=5.0, logo=True, title="Untangle the\nharbour's ropes",
             sub="Only a rope with nothing on top of it can move", bg=SKY),
        dict(clip="fail_l16", start=("blocked", -0.8), dur=3.6, title="Top rope first",
             sub="Pull the wrong one and it snaps back", bg=CORAL),
        dict(clip="knot_bowline", start=("swish", -1.2), dur=4.6, title="Real knots,\ntaken apart",
             sub="Overhand, bowline, clove hitch, reef knot and more", bg=SEA),
        dict(clip="lesson_bowline", start=15, dur=3.6, title="Then learn\nto tie them",
             sub="Step-by-step lessons with Kamo the gull", bg=SUNSET),
        dict(clip="tie_bowline", start=("click", -2.2), dur=5.0, title="Over or under?",
             sub="Drag the rope through, then pull it tight", bg=SUNSET),
        dict(clip="hard_l20", start=("win", -2.4), dur=3.6, title="Every 5th level\nfights back",
             sub="No timers. Plan your pulls.", bg=NIGHT),
        dict(clip=None, dur=4.5),
    ]),
}


def hexrgb(h): return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def ease(t): return 1 - (1 - max(0.0, min(1.0, t))) ** 3


def gradient(w, h, top, bottom):
    a, b = np.array(hexrgb(top), float), np.array(hexrgb(bottom), float)
    t = np.linspace(0, 1, h)[:, None, None]
    img = (a * (1 - t) + b * t).repeat(w, axis=1)
    yy, xx = np.mgrid[0:h, 0:w]
    glow = np.exp(-(((xx - w * 0.3) / (w * 0.6)) ** 2 + ((yy - h * 0.1) / (h * 0.5)) ** 2))[..., None] * 45
    img = np.clip(img + glow, 0, 255).astype(np.uint8)
    im = Image.fromarray(img, "RGB")
    # Direction A sun rays, very faint.
    rays = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(rays)
    cx, cy, r = w * 0.3, -h * 0.1, max(w, h) * 1.6
    for i in range(0, 24, 2):
        a0, a1 = math.radians(i * 15), math.radians(i * 15 + 7)
        d.polygon([(cx, cy), (cx + r * math.cos(a0), cy + r * math.sin(a0)), (cx + r * math.cos(a1), cy + r * math.sin(a1))], fill=22)
    return Image.composite(Image.new("RGB", (w, h), (255, 255, 255)), im, rays)


def rounded_mask(size, r):
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, size[0] - 1, size[1] - 1), r, fill=255)
    return m


def fit_font(lines, path, size, width, stroke=0):
    d = ImageDraw.Draw(Image.new("RGB", (1, 1)))
    while size > 30:
        f = ImageFont.truetype(path, size)
        if max(d.textlength(l, font=f) for l in lines) + 2 * stroke <= width: return f
        size -= 2
    return ImageFont.truetype(path, size)


def text_block(lines, font, fill, width, align="center", spacing=0.08, stroke=0):
    asc, desc = font.getmetrics()
    lh = int((asc + desc) * (1 + spacing))
    img = Image.new("RGBA", (width, lh * len(lines) + 10 + 2 * stroke + 12), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for i, ln in enumerate(lines):
        tw = d.textlength(ln, font=font)
        x = (width - tw) / 2 if align == "center" else stroke
        if stroke:   # hard ink shadow under the outlined text, as in the logo
            d.text((x + 6, i * lh + stroke + 8), ln, font=font, fill=INK, stroke_width=stroke, stroke_fill=INK)
        d.text((x, i * lh + stroke), ln, font=font, fill=fill, stroke_width=stroke, stroke_fill=INK)
    return img


def wrap(text, font, width):
    words, lines, cur = text.split(), [], ""
    d = ImageDraw.Draw(Image.new("RGB", (1, 1)))
    for wd in words:
        t = (cur + " " + wd).strip()
        if d.textlength(t, font=font) <= width: cur = t
        else: lines.append(cur); cur = wd
    if cur: lines.append(cur)
    return lines


class Clip:
    def __init__(self, folder):
        self.dir = folder
        self.n = len([f for f in os.listdir(folder) if f.endswith(".jpg")])
        self.sfx, self.touch = [], []
        p = os.path.join(folder, "sfx.csv")
        if os.path.exists(p):
            for line in open(p):
                f, name, vol = line.strip().split(",")
                self.sfx.append((int(f), name, float(vol)))
        p = os.path.join(folder, "touch.csv")
        if os.path.exists(p):
            for line in open(p):
                f, kind, x, y = line.strip().split(",")
                self.touch.append((int(f), kind, float(x), float(y)))
        first = Image.open(os.path.join(folder, "00000.jpg"))
        self.size = first.size

    def frame(self, i):
        return Image.open(os.path.join(self.dir, f"{max(0, min(self.n - 1, i)):05d}.jpg")).convert("RGB")

    def anchor(self, start):
        if isinstance(start, int): return start
        name, off = start
        hits = [f for f, n, _ in self.sfx if n == name]
        if not hits: raise SystemExit(f"{self.dir}: no '{name}' sound to anchor on")
        return max(0, min(self.n - 1, hits[0] + int(off * FPS)))


class Renderer:
    def __init__(self, clips_dir, scenes, w, h):
        self.w, self.h = w, h
        self.kind = "v" if h > w else "s" if h == w else "l"
        self.scenes = scenes
        self.clips = {}
        self.logo = Image.open(LOGO).convert("RGBA")
        for s in scenes:
            if s["clip"]:
                if s["clip"] not in self.clips: self.clips[s["clip"]] = Clip(os.path.join(clips_dir, s["clip"]))
                s["c"] = self.clips[s["clip"]]
                s["f0"] = s["c"].anchor(s["start"])
            s["n"] = int(round(s["dur"] * FPS))
        t = 0
        for s in scenes:
            s["g0"] = t
            t += s["n"] - XF
        self.total = t + XF
        self._layout()
        for s in scenes: self._prepare(s)

    def _layout(self):
        w, h = self.w, self.h
        if self.kind == "v":
            fw = 800; fh = round(fw * 16 / 9)
            self.box = ((w - fw) // 2, h - fh - 60, fw, fh)
            self.cap = (50, 60, w - 100, self.box[1] - 60 - 20)
            self.title_px, self.big_px = 92, 116
        elif self.kind == "s":
            # Square: the caption across the top, the phone below it, centred.
            fh = 800; fw = round(fh * 9 / 16)
            self.box = ((w - fw) // 2, h - fh - 40, fw, fh)
            self.cap = (40, 26, w - 80, self.box[1] - 26 - 26)
            self.title_px, self.big_px = 80, 92
        else:
            fh = 980; fw = round(fh * 9 / 16)
            self.box = (w - fw - 180, (h - fh) // 2, fw, fh)
            self.cap = (110, 110, self.box[0] - 110 - 90, h - 220)
            self.title_px, self.big_px = 92, 104
        self.radius = 46
        self.mask = rounded_mask(self.box[2:], self.radius)
        # A phone body round the footage: ink rim, soft shadow.
        x, y, fw, fh = self.box
        b = 16
        frame = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        sh = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        ImageDraw.Draw(sh).rounded_rectangle((x - b + 10, y - b + 22, x + fw + b + 10, y + fh + b + 22), self.radius + b, fill=(20, 12, 40, 120))
        frame.alpha_composite(sh.filter(ImageFilter.GaussianBlur(18)))
        ImageDraw.Draw(frame).rounded_rectangle((x - b, y - b, x + fw + b, y + fh + b), self.radius + b, fill=INK + (255,))
        self.phone = frame

    def _prepare(self, s):
        w, h = self.w, self.h
        if s["clip"] is None:
            self._prepare_end(s)
            return
        s["bgimg"] = gradient(w, h, *s["bg"])
        s["bgimg"].paste(self.phone, (0, 0), self.phone)
        cx, cy, cw, ch = self.cap
        parts = []
        if s.get("logo"):
            lw = 460 if self.kind == "l" else 420
            parts.append(("logo", self.logo.resize((lw, round(lw * self.logo.height / self.logo.width)), Image.LANCZOS)))
        lines = s["title"].split("\n")
        px = self.big_px if s.get("big") else self.title_px
        tf = fit_font(lines, FONT_B, px, cw, stroke=7)
        align = "center" if self.kind != "l" else "left"
        parts.append(("title", text_block(lines, tf, GOLD if s.get("big") else CREAM, cw, align, stroke=7)))
        if s.get("sub") and self.kind == "l":
            sf = ImageFont.truetype(FONT_S, 42)
            parts.append(("sub", text_block(wrap(s["sub"], sf, cw), sf, (255, 255, 255, 240), cw, "left")))
        gap = 22
        th = sum(p.height for _, p in parts) + gap * (len(parts) - 1)
        if th > ch:
            k = ch / th
            parts = [(n, p.resize((round(p.width * k), round(p.height * k)), Image.LANCZOS)) for n, p in parts]
            th = sum(p.height for _, p in parts) + gap * (len(parts) - 1)
        y = cy + (ch - th) // 2
        s["parts"] = []
        for k, p in parts:
            x = cx + (cw - p.width) // 2 if self.kind != "l" else cx
            s["parts"].append((p, x, y))
            y += p.height + gap

    def _prepare_end(self, s):
        w, h = self.w, self.h
        s["bgimg"] = gradient(w, h, "#6EC4FF", "#2370C8")
        vertical = self.kind == "v"
        lw = 640 if vertical else 560 if self.kind == "s" else 760
        s["logo"] = self.logo.resize((lw, round(lw * self.logo.height / self.logo.width)), Image.LANCZOS)
        tf = ImageFont.truetype(FONT_B, 62 if vertical else 52)
        sf = ImageFont.truetype(FONT_S, 46 if vertical else 40)
        s["line1"] = text_block(["A cosy rope puzzle"], tf, CREAM, w, stroke=6)
        s["line2"] = text_block(["24 real knots to untie, then tie"], sf, (255, 255, 255, 235), w)
        pf = ImageFont.truetype(FONT_B, 54 if vertical else 46)
        label = "Free on Google Play"
        tw = ImageDraw.Draw(Image.new("RGB", (1, 1))).textlength(label, font=pf)
        pw, ph = int(tw + 110), 112 if vertical else 96
        pill = Image.new("RGBA", (pw, ph + 10), (0, 0, 0, 0))
        d = ImageDraw.Draw(pill)
        d.rounded_rectangle((0, 10, pw, ph + 9), ph // 2, fill=INK + (255,))
        d.rounded_rectangle((0, 0, pw, ph), ph // 2, fill=RED, outline=INK, width=6)
        asc, desc = pf.getmetrics()
        d.text(((pw - tw) / 2, (ph - asc - desc) / 2 + 2), label, font=pf, fill=CREAM)
        s["pill"] = pill
        items = [s["logo"], s["line1"], s["line2"], s["pill"]]
        gaps = [20, 0, 40]
        total = sum(i.height for i in items) + sum(gaps)
        y = (h - total) // 2 - (90 if vertical else 0)   # vertical: clear of the Reels/TikTok caption bar
        s["pos"] = []
        for i, it in enumerate(items):
            s["pos"].append((w // 2, y))
            y += it.height + (gaps[i] if i < len(gaps) else 0)

    def _touch(self, img, s, t):
        """The player's finger: a ripple where a rope was tapped, a fingertip while dragging or holding."""
        c = s["c"]
        x0, y0, fw, fh = self.box
        sx, sy = fw / c.size[0], fh / c.size[1]
        f = s["f0"] + t
        layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
        d = ImageDraw.Draw(layer)
        drew = False
        for tf, kind, x, y in c.touch:
            age = f - tf
            px, py = x0 + x * sx, y0 + y * sy
            if kind == "tap" and -6 <= age <= 14:
                if age < 0:     # the finger comes down
                    r = 34
                    d.ellipse((px - r, py - r, px + r, py + r), fill=(255, 255, 255, int(150 * (1 + age / 6))), outline=INK + (200,), width=5)
                else:           # ...and a ripple spreads out
                    k = age / 14
                    r = 30 + 70 * k
                    d.ellipse((px - r, py - r, px + r, py + r), outline=(255, 255, 255, int(255 * (1 - k))), width=10)
                    if age < 4:
                        d.ellipse((px - 30, py - 30, px + 30, py + 30), fill=(255, 255, 255, 170), outline=INK + (200,), width=5)
                drew = True
            elif kind in ("drag", "hold") and age == 0:
                r = 38
                d.ellipse((px - r, py - r, px + r, py + r), fill=(255, 255, 255, 140), outline=INK + (210,), width=5)
                drew = True
        if drew:
            mask = Image.new("L", img.size, 0)
            mask.paste(self.mask, (x0, y0))
            clipped = Image.new("RGBA", img.size, (0, 0, 0, 0))
            clipped.paste(layer, (0, 0), Image.composite(layer.split()[3], Image.new("L", img.size, 0), mask))
            img.paste(clipped, (0, 0), clipped)

    def scene_frame(self, s, t):
        if s["clip"] is None:
            return self._end_frame(s, t)
        img = s["bgimg"].copy()
        x, y, fw, fh = self.box
        foot = s["c"].frame(s["f0"] + t)
        if foot.size != (fw, fh): foot = foot.resize((fw, fh), Image.LANCZOS)
        img.paste(foot, (x, y), self.mask)
        self._touch(img, s, t)
        for i, (p, px, py) in enumerate(s["parts"]):
            if s.get("big"):    # the hook pops in with a little overshoot
                k = ease((t - 1 - i * 4) / 9)
                if k <= 0: continue
                sc = 0.7 + 0.3 * k + 0.08 * math.sin(min(1, k) * math.pi)
                q = p.resize((max(1, int(p.width * sc)), max(1, int(p.height * sc))), Image.LANCZOS)
                self._alpha_paste(img, q, px + (p.width - q.width) // 2, py + (p.height - q.height) // 2, k)
            else:
                k = ease((t - 3 - i * 5) / 10)
                if k <= 0: continue
                self._alpha_paste(img, p, px, py + int((1 - k) * 34), k)
        return img

    def _end_frame(self, s, t):
        img = s["bgimg"].copy()
        for i, (it, (cx, y)) in enumerate(zip([s["logo"], s["line1"], s["line2"], s["pill"]], s["pos"])):
            k = ease((t - 2 - i * 5) / 12)
            if k <= 0: continue
            if i == 0:
                sc = 0.82 + 0.18 * k + 0.05 * math.sin(min(1, k) * math.pi)
                lg = it.resize((max(1, int(it.width * sc)), max(1, int(it.height * sc))), Image.LANCZOS)
                self._alpha_paste(img, lg, cx - lg.width // 2, y + (it.height - lg.height) // 2, k)
            elif i == 3:
                pulse = 1 + 0.035 * math.sin(max(0, t - 30) / FPS * 2 * math.pi * 1.1) if t > 30 else 1
                pl = it.resize((int(it.width * pulse), int(it.height * pulse)), Image.LANCZOS)
                self._alpha_paste(img, pl, cx - pl.width // 2, y + (it.height - pl.height) // 2 + int((1 - k) * 30), k)
            else:
                self._alpha_paste(img, it, cx - it.width // 2, y + int((1 - k) * 30), k)
        return img

    @staticmethod
    def _alpha_paste(img, layer, x, y, k):
        if k >= 1:
            img.paste(layer, (x, y), layer)
        else:
            a = layer.split()[3].point(lambda v: int(v * k))
            img.paste(layer, (x, y), a)

    def frame(self, g):
        cur = max(i for i, s in enumerate(self.scenes) if s["g0"] <= g)
        s = self.scenes[cur]
        img = self.scene_frame(s, g - s["g0"])
        if cur > 0 and g - s["g0"] < XF:
            p = self.scenes[cur - 1]
            img = Image.blend(self.scene_frame(p, g - p["g0"]), img, ease((g - s["g0"] + 1) / XF))
        if g > self.total - 8: img = Image.blend(Image.new("RGB", img.size), img, max(0, self.total - g) / 8)
        return img

    def audio(self):
        n = int(self.total / FPS * SR) + SR
        out = np.zeros(n)
        cache = {}
        for s in self.scenes:
            if s["clip"] is None: continue
            for f, name, vol in s["c"].sfx:
                local = f - s["f0"]
                if local < 0 or local >= s["n"] - XF // 2: continue
                if name not in cache: cache[name] = load_wav(os.path.join(AUDIO, name + ".wav"))
                clip = cache[name] * vol * 0.8
                at = int((s["g0"] + local) / FPS * SR)
                end = min(n, at + len(clip))
                out[at:end] += clip[:end - at]
        end_card = self.scenes[-1]
        if end_card["clip"] is None:
            win = load_wav(os.path.join(AUDIO, "win.wav")) * 0.6
            at = int((end_card["g0"] + 4) / FPS * SR)
            out[at:at + len(win)] += win[:max(0, min(len(win), n - at))]
        mix = out + music_bed(n / SR)[:n] * 0.4
        total_n = int(self.total / FPS * SR)
        fade = int(0.8 * SR)
        mix[total_n - fade:total_n] *= np.linspace(1, 0, fade)
        peak = np.max(np.abs(mix)) or 1
        return (mix / max(peak, 1.0) * 0.89)[:total_n]


def load_wav(path):
    sr, d = wavfile.read(path)
    d = d.astype(np.float64) / 32768.0
    if d.ndim > 1: d = d.mean(axis=1)
    if sr != SR:
        x = np.linspace(0, len(d) - 1, int(len(d) * SR / sr))
        d = np.interp(x, np.arange(len(d)), d)
    return d


def music_bed(seconds):
    """A bright, original loop: ukulele-like plucks over soft pads, 104 bpm, I-vi-IV-V in F major."""
    n = int(seconds * SR) + SR
    t = np.arange(n) / SR
    out = np.zeros(n)
    beat = 60 / 104
    bar = beat * 4
    chords = [[65, 69, 72], [62, 65, 69], [58, 62, 65], [60, 64, 67]]   # F, Dm, Bb, C
    hz = lambda m: 440 * 2 ** ((m - 69) / 12)
    for b in range(int(seconds / bar) + 2):
        ch = chords[b % 4]
        s0 = int(b * bar * SR); s1 = min(n, int((b + 1) * bar * SR) + int(0.3 * SR))
        if s0 >= n: break
        tt = t[s0:s1] - b * bar
        env = np.minimum(1, tt / 0.5) * np.exp(-np.maximum(0, tt - bar) / 0.15)
        for m in ch:
            f = hz(m - 12)
            out[s0:s1] += env * 0.035 * (np.sin(2 * np.pi * f * tt) + 0.3 * np.sin(2 * np.pi * f * 2.003 * tt))
        out[s0:s1] += env * 0.06 * np.sin(2 * np.pi * hz(ch[0] - 24) * tt)
        pattern = [0, 2, 1, 2, 0, 2, 1, 2]
        for i, p in enumerate(pattern):
            st = b * bar + i * beat / 2
            a = int(st * SR); e = min(n, a + int(0.6 * SR))
            if a >= n: break
            tt = t[a:e] - st
            f = hz(ch[p] + 12)
            vel = 0.07 if i % 2 == 0 else 0.05
            pluck = np.sin(2 * np.pi * f * tt) + 0.4 * np.sin(2 * np.pi * 2 * f * tt) + 0.15 * np.sin(2 * np.pi * 3 * f * tt)
            out[a:e] += vel * np.exp(-tt / 0.16) * pluck * np.minimum(1, tt / 0.003)
    d = int(beat * 0.5 * SR)
    out[d:] += 0.2 * out[:-d]
    out[:int(0.4 * SR)] *= np.linspace(0, 1, int(0.4 * SR))
    return out


SIZES = {"v": (1080, 1920), "s": (1080, 1080), "l": (1920, 1080)}

# Play listing phone screenshots (1080 x 1920): a still from a clip under a caption, in the ads' style.
STILLS = [
    dict(clip="solve_l14", start=("swish", -0.4), title="Only the TOP rope\ncan move", bg=SKY),
    dict(clip="knot_bowline", start=("swish", -1.0), title="Real knots,\ntaken apart", bg=SEA),
    dict(clip="lesson_bowline", start=30, title="Learn each knot\nin 4 steps", bg=SUNSET),
    dict(clip="tie_bowline", start=("click", -1.0), title="Over or under?\nTie it yourself", bg=SUNSET),
    dict(clip="hard_l20", start=("swish", 2.0), title="Every 5th level\nfights back", bg=CORAL),
    dict(clip="solve_l14", start=("win", 0.8), title="Clear the deck,\nearn your stars", bg=SKY),
]


def make_stills(clips_dir):
    out = os.path.join(ROOT, "store", "play", "screenshots")
    os.makedirs(out, exist_ok=True)
    for i, st in enumerate(STILLS):
        s = dict(st, dur=2.0)
        r = Renderer(clips_dir, [s], 1080, 1920)
        img = r.scene_frame(r.scenes[0], 40)   # caption fully in
        path = os.path.join(out, f"phone_{i + 1:02d}.png")
        img.save(path)
        print("wrote", os.path.relpath(path, ROOT))


def make_feature_graphic():
    """Play's feature graphic, 1024 x 500: the logo on the sunlit blue, the app icon's tangle on the right."""
    w, h = 1024, 500
    img = gradient(w * 2, h * 2, "#6EC4FF", "#2370C8")
    logo = Image.open(LOGO).convert("RGBA")
    lw = 980
    logo = logo.resize((lw, round(lw * logo.height / logo.width)), Image.LANCZOS)
    if logo.height > h * 2 - 60:
        k = (h * 2 - 60) / logo.height
        logo = logo.resize((round(logo.width * k), round(logo.height * k)), Image.LANCZOS)
    icon = Image.open(ICON).convert("RGBA").resize((760, 760), Image.LANCZOS)
    m = rounded_mask(icon.size, 170)
    sh = Image.new("RGBA", (w * 2, h * 2), (0, 0, 0, 0))
    ix, iy = w * 2 - 760 - 90, (h * 2 - 760) // 2
    ImageDraw.Draw(sh).rounded_rectangle((ix + 12, iy + 24, ix + 772, iy + 784), 170, fill=(20, 12, 40, 130))
    img.paste(sh.filter(ImageFilter.GaussianBlur(20)), (0, 0), sh.filter(ImageFilter.GaussianBlur(20)))
    border = Image.new("RGBA", (780, 780), (0, 0, 0, 0))
    ImageDraw.Draw(border).rounded_rectangle((0, 0, 779, 779), 180, fill=INK + (255,))
    img.paste(border, (ix - 10, iy - 10), border)
    img.paste(icon, (ix, iy), m)
    img.paste(logo, (60, (h * 2 - logo.height) // 2), logo)
    path = os.path.join(ROOT, "store", "play", "feature_graphic_1024x500.png")
    img.resize((w, h), Image.LANCZOS).save(path)
    print("wrote", os.path.relpath(path, ROOT))


def encode(r, path, preview=False):
    if preview:
        keys = [s["g0"] + min(s["n"] - 1, 20) for s in r.scenes]
        th = [r.frame(g).resize((r.w // 4, r.h // 4)) for g in keys]
        sheet = Image.new("RGB", (len(th) * (r.w // 4 + 8), r.h // 4), (255, 255, 255))
        for i, im in enumerate(th): sheet.paste(im, (i * (r.w // 4 + 8), 0))
        sheet.save(path.replace(".mp4", "_preview.png"))
        print("preview:", path.replace(".mp4", "_preview.png"))
        return
    wav = path.replace(".mp4", "_audio.wav")
    wavfile.write(wav, SR, (r.audio() * 32767).astype(np.int16))
    ff = imageio_ffmpeg.get_ffmpeg_exe()
    cmd = [ff, "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", f"{r.w}x{r.h}", "-r", str(FPS),
           "-i", "-", "-i", wav, "-c:v", "libx264", "-preset", "medium", "-crf", "19", "-pix_fmt", "yuv420p",
           "-profile:v", "high", "-af", "loudnorm=I=-14:TP=-1.5:LRA=11", "-ar", "48000", "-ac", "2", "-c:a", "aac", "-b:a", "160k",
           "-shortest", "-movflags", "+faststart", path]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    for g in range(r.total):
        proc.stdin.write(r.frame(g).tobytes())
    proc.stdin.close(); proc.wait()
    os.remove(wav)
    print(f"wrote {os.path.relpath(path, ROOT)} ({r.total / FPS:.1f} s, {os.path.getsize(path) / 1e6:.1f} MB)")


if __name__ == "__main__":
    clips_dir = sys.argv[1]
    want = [a for a in sys.argv[2:] if not a.startswith("--")] or ["all"]
    preview = "--preview" in sys.argv
    os.makedirs(OUT, exist_ok=True)
    if want == ["store"]:   # the Play listing's screenshots and feature graphic
        make_stills(clips_dir)
        make_feature_graphic()
        sys.exit(0)
    for ad, spec in ADS.items():
        if want != ["all"] and ad not in want: continue
        for fmt in spec["formats"]:
            w, h = SIZES[fmt]
            encode(Renderer(clips_dir, [dict(s) for s in spec["scenes"]], w, h), os.path.join(OUT, f"knotloose_{ad}_{fmt}.mp4"), preview)
