"""Builds the weekend Shorts / Reels / TikToks for Dockside Dispatch from clips recorded with rec_shorts.py.

    python Tools/promo/make_shorts.py <clips_dir> [name ...] [--preview]

Writes store/video/shorts/<name>.mp4: 1080 x 1920, 30 fps, H.264 + AAC at -14 LUFS, about 15 seconds.
--preview writes <name>_preview.png (key frames) instead.

House rules for every short (see store/marketing/weekend_shorts.md):
- Frame 1 is moving gameplay. No logo or menu intro.
- Captions sit in the upper-middle of the frame (y 230-640), clear of the Shorts/Reels buttons on the right and the
  caption bar at the bottom.
- Every claim on screen is true of the game: the move lines were searched with the game's own rules.
"""
import math, os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageEnhance
import scipy.io.wavfile as wavfile
import imageio_ffmpeg

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_video as mv

W, H, FPS, SR = 1080, 1920, 30, 48000
OUT = os.path.join(mv.ROOT, "store", "video", "shorts")
CREAM, INK, BLUE, GOLD = mv.CREAM, mv.INK, mv.BLUE, (255, 196, 61)
CAP_Y = 236            # top of the caption card: under the game's level chip, inside the safe area
PLAYBACK = 0.75        # gameplay runs at 0.75x (in-between frames are blended); end cards and the rewind don't


# ------------------------------------------------------------------ clips
class Clip(mv.Clip):
    """A recorded clip: frames, the sounds it played (sfx.csv) and the marks the recorder left (marks.csv)."""

    def __init__(self, folder):
        super().__init__(folder)
        self.marks = []
        p = os.path.join(folder, "marks.csv")
        if os.path.exists(p):
            for line in open(p):
                parts = line.strip().split(",")
                if len(parts) > 1: self.marks.append((int(parts[0]), parts[1:]))
        self._cache = {}

    def mark(self, what, nth=0):
        hits = [f for f, p in self.marks if p[0] == what]
        if len(hits) <= nth: raise SystemExit(f"{self.dir}: no mark {what} #{nth}")
        return hits[nth]

    def sound(self, name, nth=0, after=0):
        hits = [f for f, n, _ in self.sfx if n == name and f >= after]
        if len(hits) <= nth: raise SystemExit(f"{self.dir}: no sound {name} #{nth} after {after}")
        return hits[nth]

    def taps(self):
        return [(f, int(p[1]), int(p[2]), int(p[3])) for f, p in self.marks if p[0] == "tap"]

    def tap_of(self, container, after=0):
        for f, c, x, y in self.taps():
            if c == container and f >= after: return f, x, y
        raise SystemExit(f"{self.dir}: no tap on {container}")

    def _img(self, i):
        i = max(0, min(self.n - 1, i))
        if i not in self._cache:
            if len(self._cache) > 40: self._cache.clear()
            self._cache[i] = self.frame(i)
        return self._cache[i]

    def img(self, i):
        """Frame i; a fractional i (slowed playback) blends the two recorded frames around it."""
        i0 = math.floor(i)
        frac = i - i0
        if frac < 0.02: return self._img(i0)
        if frac > 0.98: return self._img(i0 + 1)
        return Image.blend(self._img(i0), self._img(i0 + 1), frac)


# ------------------------------------------------------------------ drawing helpers
def font(size, bold=True): return ImageFont.truetype(mv.FONT_B if bold else mv.FONT_S, size)


def caption_card(text, size=64, width=900, fill=CREAM, ink=INK, sub=None):
    """A cream card in the game's own style, with ink text centred on it (and an optional smaller second line)."""
    f = font(size)
    lines = mv.wrap(text, f, width - 90) if "\n" not in text else text.split("\n")
    f = mv.fit_font(lines, mv.FONT_B, size, width - 90)
    asc, desc = f.getmetrics()
    lh = int((asc + desc) * 1.06)
    sf = font(40, False)
    sub_lines = mv.wrap(sub, sf, width - 110) if sub else []
    slh = 52
    d = ImageDraw.Draw(Image.new("RGB", (1, 1)))
    tw = max([d.textlength(l, font=f) for l in lines] + [d.textlength(l, font=sf) for l in sub_lines])
    cw = int(min(width, tw + 96))
    ch = 44 + lh * len(lines) + (14 + slh * len(sub_lines) if sub_lines else 0) + 30
    img = Image.new("RGBA", (cw + 40, ch + 52), (0, 0, 0, 0))
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).rounded_rectangle((20, 30, 20 + cw, 30 + ch), 40, fill=(40, 20, 30, 120))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(12)))
    dd = ImageDraw.Draw(img)
    dd.rounded_rectangle((20, 14 + 8, 20 + cw, 14 + ch + 8), 40, fill=(214, 160, 120, 255))   # the cards' lip
    dd.rounded_rectangle((20, 14, 20 + cw, 14 + ch), 40, fill=fill)
    y = 14 + 40
    for l in lines:
        dd.text((20 + (cw - d.textlength(l, font=f)) / 2, y - 6), l, font=f, fill=ink)
        y += lh
    if sub_lines:
        y += 10
        for l in sub_lines:
            dd.text((20 + (cw - d.textlength(l, font=sf)) / 2, y - 4), l, font=sf, fill=(110, 84, 70))
            y += slh
    return img


def chip(text, size=44, fill=(28, 18, 70, 235), ink=(255, 255, 255)):
    f = font(size)
    tw = ImageDraw.Draw(Image.new("RGB", (1, 1))).textlength(text, font=f)
    asc, desc = f.getmetrics()
    w, h = int(tw + 56), asc + desc + 26
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((0, 0, w - 1, h - 1), h // 2, fill=fill)
    d.text((28, 11), text, font=f, fill=ink)
    return img


def paste_a(img, layer, x, y, k=1.0):
    if k <= 0: return
    if k < 1:
        layer = layer.copy()
        layer.putalpha(layer.split()[3].point(lambda v: int(v * k)))
    img.alpha_composite(layer, (int(x), int(y)))


def pop(layer, t, dur=8):
    """Scale-and-fade in over `dur` frames: returns (layer, k)."""
    k = mv.ease(t / dur)
    sc = 0.86 + 0.14 * k + 0.04 * math.sin(min(1.0, k) * math.pi)
    if abs(sc - 1) > 0.005:
        layer = layer.resize((max(1, int(layer.width * sc)), max(1, int(layer.height * sc))), Image.LANCZOS)
    return layer, k


def ring(img, x, y, r, width, color, alpha):
    ov = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(ov).ellipse((x - r, y - r, x + r, y + r), outline=color + (int(alpha),), width=width)
    img.alpha_composite(ov)


def rewind_look(frame):
    """VHS-style rewind: cooler, less saturated, with scan lines."""
    f = ImageEnhance.Color(frame).enhance(0.35)
    f = Image.blend(f, Image.new("RGB", f.size, (40, 60, 120)), 0.25)
    arr = np.asarray(f).copy()
    arr[::6] = (arr[::6] * 0.7).astype(np.uint8)
    return Image.fromarray(arr)


def rewind_icon(size=150):
    img = Image.new("RGBA", (size * 2, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for ox in (0, size * 0.8):
        d.polygon([(ox + size * 0.9, 0), (ox + size * 0.9, size), (ox + size * 0.1, size / 2)], fill=(255, 255, 255, 235))
    return img


# ------------------------------------------------------------------ the short
class Short:
    """A sequence of shots plus timed overlays, rendered at 1080 x 1920."""

    def __init__(self, name, clips_dir, music=True):
        self.name, self.dir, self.music = name, clips_dir, music
        self.clips, self.shots, self.overlays = {}, [], []
        self.total = 0
        self.whooshes = []

    def clip(self, name):
        if name not in self.clips: self.clips[name] = Clip(os.path.join(self.dir, name))
        return self.clips[name]

    def shot(self, clip, a, b, speed=1.0, rewind=False, ripples=True, look=None, sound=True, slow=True):
        """Source frames a..b-1 of a clip (played backwards when rewind), at `speed` times PLAYBACK (only `speed` when
        slow is False). Returns the shot."""
        c = self.clip(clip) if isinstance(clip, str) else None
        if slow: speed *= PLAYBACK
        n = int(round((b - a) / speed))
        s = dict(c=c, a=a, b=b, speed=speed, rewind=rewind, ripples=ripples, look=look, n=n, g0=self.total, sound=sound)
        self.shots.append(s)
        self.total += n
        return s

    def dissolve(self, clips, a, hold, xf, labels=None):
        """Several recordings of the same moves (e.g. one per time of day), dissolving from one to the next while the
        gameplay runs on: each holds `hold` frames, then crossfades over `xf` frames."""
        cs = [self.clip(c) for c in clips]
        n = len(cs) * hold + (len(cs) - 1) * xf
        s = dict(dissolve=cs, a=a, hold=hold, xf=xf, n=n, g0=self.total, ripples=True, rewind=False, speed=PLAYBACK,
                 look=None, c=cs[0], b=a + n * PLAYBACK, sound=True)
        self.shots.append(s)
        self.total += n
        if labels:
            for i, lab in enumerate(labels):
                t0 = s["g0"] + i * (hold + xf)
                self.overlays.append(dict(kind="clock", text=lab, g0=t0, g1=t0 + hold + xf + (xf if i == len(labels) - 1 else 0)))
        return s

    def freeze(self, clip, frame, n, look=None):
        """Holds one frame (e.g. under the end card)."""
        return self.shot(clip, frame, frame + 1, speed=1.0 / n, ripples=False, look=look or "blur", sound=False, slow=False)

    def at(self, s, src):
        """Output frame at which source frame `src` of shot s is shown."""
        if s.get("rewind"): return s["g0"] + int((s["b"] - 1 - src) / s["speed"])
        return s["g0"] + int((src - s["a"]) / s["speed"])

    # overlays: g0/g1 in output frames
    def caption(self, text, g0, g1, y=CAP_Y, size=64, sub=None, fill=CREAM, ink=INK, width=900):
        """A caption card. One that starts at frame 0 is there in full from the first frame (it is the thumbnail)."""
        self.overlays.append(dict(kind="card", img=caption_card(text, size, width, fill, ink, sub), g0=g0, g1=g1, y=y,
                                  instant=g0 == 0))

    def label(self, text, x, y, g0, g1, size=44, fill=(28, 18, 70, 235), ink=(255, 255, 255)):
        self.overlays.append(dict(kind="chip", img=chip(text, size, fill, ink), x=x, y=y, g0=g0, g1=g1))

    def target(self, x, y, g0, g1, color=GOLD, r=86, text=None):
        self.overlays.append(dict(kind="ring", x=x, y=y, g0=g0, g1=g1, color=color, r=r,
                                  img=chip(text, 50, (*color, 255), INK) if text else None))

    def rewind_badge(self, g0, g1):
        self.overlays.append(dict(kind="rewind", g0=g0, g1=g1, img=rewind_icon()))

    def end_card(self, g0, g1, line="Free on Google Play", sub='Search "Dockside Dispatch"', headline=None):
        self.overlays.append(dict(kind="end", g0=g0, g1=g1, line=line, sub=sub, headline=headline))

    def whoosh(self, g):
        self.whooshes.append(g)

    # ---------------------------------------------------------- render
    def _shot_at(self, g):
        for s in self.shots:
            if s["g0"] <= g < s["g0"] + s["n"]: return s
        return self.shots[-1]

    def _source(self, s, t):
        if s.get("dissolve"):
            cs, hold, xf = s["dissolve"], s["hold"], s["xf"]
            i = min(len(cs) - 1, t // (hold + xf))
            within = t - i * (hold + xf)
            img = cs[i].img(s["a"] + t * PLAYBACK)
            if within >= hold and i + 1 < len(cs):
                img = Image.blend(img, cs[i + 1].img(s["a"] + t * PLAYBACK), mv.ease((within - hold + 1) / xf))
            return img
        src = s["b"] - 1 - t * s["speed"] if s["rewind"] else s["a"] + t * s["speed"]
        return s["c"].img(src)

    def frame(self, g):
        s = self._shot_at(g)
        t = g - s["g0"]
        base = self._source(s, t)
        if s["look"] == "rewind": base = rewind_look(base)
        elif s["look"] == "blur":
            if s.get("_blur") is None: s["_blur"] = base.filter(ImageFilter.GaussianBlur(22))
            base = s["_blur"]
        if base.size != (W, H): base = base.resize((W, H), Image.LANCZOS)
        img = base.convert("RGBA")
        # tap ripples: where each tap landed, a gold dot that opens into a ring
        if s["ripples"] and not s["rewind"] and s["c"] is not None:
            for f, c, x, y in s["c"].taps():
                gt = self.at(s, f)
                age = g - gt
                if 0 <= age < 14:
                    ring(img, x, y, 34 + age * 6, 10, (255, 255, 255), 230 * (1 - age / 14))
                    if age < 6: ring(img, x, y, 26, 26, GOLD, 200)
        for o in self.overlays:
            if not (o["g0"] <= g < o["g1"]): continue
            t, left = g - o["g0"], o["g1"] - g
            out_k = min(1.0, left / 6)
            if o["kind"] == "card":
                layer, k = (o["img"], 1.0) if o.get("instant") else pop(o["img"], t)
                paste_a(img, layer, (W - layer.width) / 2, o["y"] + (o["img"].height - layer.height) / 2, k * out_k)
            elif o["kind"] == "chip":
                layer, k = pop(o["img"], t)
                paste_a(img, layer, o["x"] - layer.width / 2, o["y"] - layer.height / 2, k * out_k)
            elif o["kind"] == "ring":
                pulse = 1 + 0.08 * math.sin(t / FPS * 2 * math.pi * 1.6)
                k = mv.ease(t / 8) * out_k
                ring(img, o["x"], o["y"], int(o["r"] * pulse), 12, o["color"], 255 * k)
                if o["img"] is not None:
                    paste_a(img, o["img"], o["x"] - o["img"].width / 2, o["y"] - o["r"] - o["img"].height - 12, k)
            elif o["kind"] == "clock":
                layer, k = pop(chip(o["text"], 56, (28, 18, 70, 230)), t)
                paste_a(img, layer, (W - layer.width) / 2, 560, k * out_k)
            elif o["kind"] == "rewind":
                k = 0.6 + 0.4 * abs(math.sin(t / FPS * math.pi * 3))
                paste_a(img, o["img"], (W - o["img"].width) / 2, 700, k)
            elif o["kind"] == "end":
                self._end(img, t, o)
        img = img.convert("RGB")
        if g > self.total - 8: img = Image.blend(Image.new("RGB", img.size), img, max(0, self.total - g) / 8)
        return img

    def _end(self, img, t, o):
        # dim the gameplay, then the logo, the headline, the Play pill and the search line pop in one after another
        k = mv.ease(t / 10)
        img.alpha_composite(Image.new("RGBA", img.size, (28, 18, 70, int(165 * k))))
        if not hasattr(self, "_end_parts"):
            logo = Image.open(mv.LOGO).convert("RGBA")
            lw = 640
            logo = logo.resize((lw, round(lw * logo.height / logo.width)), Image.LANCZOS)
            parts = [logo]
            if o["headline"]:
                parts.append(mv.text_block(o["headline"].split("\n"), font(70), CREAM, W - 120, stroke=5))
            pf = font(56)
            tw = ImageDraw.Draw(Image.new("RGB", (1, 1))).textlength(o["line"], font=pf)
            pw, ph = int(tw + 120), 118
            pill = Image.new("RGBA", (pw, ph + 10), (0, 0, 0, 0))
            d = ImageDraw.Draw(pill)
            d.rounded_rectangle((0, 10, pw, ph + 9), ph // 2, fill=(20, 60, 120, 255))
            d.rounded_rectangle((0, 0, pw, ph), ph // 2, fill=BLUE)
            asc, desc = pf.getmetrics()
            d.text(((pw - tw) / 2, (ph - asc - desc) / 2 + 2), o["line"], font=pf, fill=CREAM)
            parts.append(pill)
            if o["sub"]: parts.append(mv.text_block([o["sub"]], font(46, False), (255, 255, 255, 240), W - 120))
            self._end_parts = parts
        parts = self._end_parts
        gap = 40
        y = 300
        for i, p in enumerate(parts):
            layer, kk = pop(p, t - 3 - i * 5, 9)
            paste_a(img, layer, (W - layer.width) / 2, y + (p.height - layer.height) / 2, kk)
            y += p.height + gap

    # ---------------------------------------------------------- audio
    def audio(self):
        n = int(self.total / FPS * SR) + SR
        out = np.zeros(n)
        cache = {}
        for s in self.shots:
            if not s["sound"] or s["rewind"] or s["c"] is None: continue
            for f, name, vol in s["c"].sfx:
                if not (s["a"] <= f < s["a"] + s["n"] * s["speed"]): continue
                if name not in cache:
                    p = os.path.join(mv.AUDIO, name + ".wav")
                    cache[name] = mv.load_wav(p) if os.path.exists(p) else None
                if cache[name] is None: continue
                at = int(self.at(s, f) / FPS * SR)
                clip = cache[name] * vol * 0.8
                end = min(n, at + len(clip))
                out[at:end] += clip[:end - at]
        for g in self.whooshes:   # a falling noise sweep for the rewind
            m = int(0.7 * SR)
            tt = np.arange(m) / SR
            noise = np.random.default_rng(1).standard_normal(m)
            sweep = np.sin(2 * np.pi * np.cumsum(np.linspace(1400, 300, m)) / SR)
            w = (0.12 * noise * sweep + 0.1 * sweep) * np.sin(np.pi * tt / tt[-1]) ** 2
            at = int(g / FPS * SR)
            out[at:at + m] += w[:max(0, min(m, n - at))]
        if self.music:
            out += mv.music_bed(n / SR)[:n] * 0.38
        total_n = int(self.total / FPS * SR)
        fade = int(0.6 * SR)
        out[total_n - fade:total_n] *= np.linspace(1, 0, fade)
        out = out[:total_n]
        return out / max(np.max(np.abs(out)), 1.0) * 0.89

    def render(self, preview=False):
        os.makedirs(OUT, exist_ok=True)
        path = os.path.join(OUT, self.name + ".mp4")
        if preview:
            keys = [int(self.total * i / 9) for i in range(10)]
            sheet = Image.new("RGB", (5 * 276, 2 * 490), "white")
            for i, g in enumerate(keys):
                sheet.paste(self.frame(g).resize((270, 480)), ((i % 5) * 276, (i // 5) * 490))
            sheet.save(path.replace(".mp4", "_preview.png"))
            print("preview:", path.replace(".mp4", "_preview.png"), f"{self.total / FPS:.1f} s")
            return
        wav = path.replace(".mp4", "_audio.wav")
        wavfile.write(wav, SR, (self.audio() * 32767).astype(np.int16))
        cmd = [imageio_ffmpeg.get_ffmpeg_exe(), "-y", "-loglevel", "error", "-f", "rawvideo", "-pix_fmt", "rgb24",
               "-s", f"{W}x{H}", "-r", str(FPS), "-i", "-", "-i", wav, "-c:v", "libx264", "-preset", "slow", "-crf", "18",
               "-pix_fmt", "yuv420p", "-profile:v", "high", "-af", "loudnorm=I=-14:TP=-1.5:LRA=11", "-ar", "48000",
               "-ac", "2", "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart", path]
        proc = subprocess.Popen(cmd, stdin=subprocess.PIPE)
        for g in range(self.total):
            proc.stdin.write(self.frame(g).tobytes())
        proc.stdin.close(); proc.wait()
        os.remove(wav)
        print(f"wrote {path} ({self.total / FPS:.1f} s, {os.path.getsize(path) / 1e6:.1f} MB)")


# ------------------------------------------------------------------ the five shorts
def sec(x): return int(round(x * FPS))


def one_slot_left(d):
    """1. Tension hook: start with one slot left in the holding bay; key, lock, long container, level complete."""
    s = Short("1_one_slot_left", d)
    c = s.clip("clutch_sg_sunset_p")
    a = c.mark("mv9") - sec(0.3)
    sh = s.shot("clutch_sg_sunset_p", a, c.n)
    u = s.at(sh, c.sound("unlock", after=a))
    s.caption("One wrong tap and the\nholding bay is full.", 0, u - sec(0.3))
    bay = BAY_FREE_SLOT
    s.target(bay[0], bay[1], sec(0.5), u - sec(0.3), color=(255, 92, 72), r=70, text="1 slot left")
    s.caption("Key out. Lock open.", u - sec(0.2), u + sec(1.8))
    end = s.total
    s.freeze("clutch_sg_sunset_p", c.n - 1, sec(3.2))
    s.end_card(end, s.total)
    return s


def calm_unload(d):
    """2. Calm hook: no music, only the harbour's own sounds; trucks leave one after another under the night sky."""
    s = Short("2_zero_timers", d, music=False)
    # Recorded at a calm pace (one thing moving at a time), so it plays at normal speed: no slowing, no blended frames,
    # which would ghost the moving trucks.
    name = "unload_calm_34_p"
    c = s.clip(name)
    a = c.mark("calm") - sec(0.3)
    horns = [f for f, n, _ in c.sfx if n == "horn" and a < f <= a + sec(13.5)]
    b = min(c.n, horns[-1] + sec(1.8))                # end as the last truck in the run rolls out
    s.shot(name, a, b, slow=False)
    s.caption("Zero timers.\nJust clean harbour sorting.", 0, sec(3.6))
    end = s.total
    s.freeze(name, b - 1, sec(2.6))
    s.end_card(end, s.total)
    return s


def wrong_move(d):
    """3. Challenge hook: two containers can go on a ship; one of them loses the level. Rewind, take the other."""
    s = Short("3_wrong_move", d)
    w, r = s.clip("trap_mum_wrong_p"), s.clip("trap_mum_right_p")
    hook_w, hook_r = w.mark("hook"), r.mark("hook")
    f17, x17, y17 = w.tap_of(17, after=hook_w)
    f14, x14, y14 = r.tap_of(14, after=hook_r)
    # A: the last two moves before the choice, the pause, the tempting tap and the holding bay filling up
    a = w.mark("mv8")
    lost = w.mark("lost")
    A = s.shot("trap_mum_wrong_p", a, lost + sec(1.3))
    g_hook = s.at(A, hook_w)
    s.caption("Both go on a ship.\nOnly one wins.", 0, s.at(A, f17))
    s.target(x17, y17, g_hook, s.at(A, f17), text=" A ")
    s.target(x14, y14, g_hook + sec(0.25), s.at(A, f17), text=" B ")
    s.caption("Tap A…", s.at(A, f17), s.at(A, f17) + sec(1.2), size=60)
    s.caption("…and the holding bay fills up.", s.at(A, f17) + sec(1.2), A["g0"] + A["n"], size=60)
    # rewind to the choice
    R = s.shot("trap_mum_wrong_p", hook_w, lost + sec(1.3), speed=5.0, rewind=True, ripples=False, look="rewind", slow=False)
    s.rewind_badge(R["g0"], R["g0"] + R["n"])
    s.whoosh(R["g0"])
    # B: the other one, then the rest of the level, a little faster
    B = s.shot("trap_mum_right_p", f14 - sec(0.4), r.mark("mv13"))
    s.target(x14, y14, B["g0"], s.at(B, f14), text=" B ")
    s.caption("Take B first.", B["g0"], B["g0"] + sec(1.6), size=60)
    won_card = r.n - sec(1.2)
    C = s.shot("trap_mum_right_p", r.mark("mv13"), won_card, speed=2.4)
    s.caption("Can you clear Mumbai?", C["g0"] + C["n"] - sec(1.6), C["g0"] + C["n"], size=64)
    end = s.total
    s.freeze("trap_mum_right_p", won_card, sec(3.0))
    s.end_card(end, s.total, headline="Can you clear Mumbai?")
    return s


def world_tour(d):
    """4. Curiosity hook: the same harbour from morning to night (the sky follows the phone's clock), then 4 ports."""
    s = Short("4_sky_follows_clock", d)
    phases = [f"hk_phase{p}_p" for p in range(5)]
    c0 = s.clip(phases[0])
    a = sec(2.4)                                    # the first move is played at 2.2 s
    D = s.dissolve(phases, a, hold=sec(0.75), xf=sec(0.35), labels=["8:00", "12:00", "15:00", "18:30", "22:00"])
    s.caption("The sky in this puzzle\nfollows your clock.", 0, D["n"], sub="Hong Kong, one level, five times of day")
    tour = [("tour_sg_sunset_p", "Singapore"), ("tour_dxb_midday_p", "Dubai"), ("tour_ams_morning_p", "Amsterdam"),
            ("tour_tyo_sunset_p", "Tokyo")]
    for name, city in tour:
        c = s.clip(name)
        h = c.sound("horn")
        S = s.shot(name, h - sec(0.55), h + sec(0.75))
        s.label(city, W / 2, 600, S["g0"], S["g0"] + S["n"], size=56)
    c = s.clip("tour_ven_night_p")
    h = c.sound("horn")
    V = s.shot("tour_ven_night_p", h - sec(0.5), h + sec(2.2))
    s.label("Venice", W / 2, 600, V["g0"], V["g0"] + V["n"], size=56)
    s.caption("20 ports. Plays offline.", V["g0"] + sec(0.5), V["g0"] + V["n"])
    end = s.total
    s.freeze("tour_ven_night_p", h + sec(2.2), sec(3.0))
    s.end_card(end, s.total)
    return s


def tv(d):
    """5. TV: the game on a television with the remote's gold cursor, the colour symbols up close, no ads on TV."""
    s = TvShort("5_tv_no_ads", d)
    c = s.clip("tv_remote_night_l")
    a = c.mark("mv2")
    T = s.shot("tv_remote_night_l", a, a + sec(5.2))
    s.caption("A harbour puzzle for\nyour TV. No ads.", 0, sec(3.6))
    s.caption("Play it with the remote.", sec(3.6), T["n"], size=58)
    Z = s.shot("tv_remote_night_l", a + sec(5.2), a + sec(10.4))
    s.caption("Every colour has its own symbol.", Z["g0"], Z["g0"] + Z["n"], size=58)
    end = s.total
    s.freeze("tv_remote_night_l", a + sec(10.4), sec(3.4))
    s.end_card(end, s.total, line="Free on Google Play", sub="No ads on Android TV · 15 free levels per mode")
    return s


class TvShort(Short):
    """The landscape TV clip on a television on a warm living-room wall, in the vertical frame."""

    def frame(self, g):
        s = self._shot_at(g)
        t = g - s["g0"]
        src = self._source(s, t)             # 1920 x 1080
        if not hasattr(self, "_room"):
            self._room = self._make_room()
        # the camera pushes in on the TV over the gameplay shots (to 2.1x, close enough to read the symbols), then holds
        run = sum(x["n"] for x in self.shots[:2])
        u = min(1.0, g / run)
        z = 1 + 1.1 * (3 * u * u - 2 * u * u * u)
        tw, th = 1020, 574
        x0, y0 = (W - tw) // 2, 700
        vw, vh = W / z, H / z
        vx = min(max(0.0, 540 - vw / 2), W - vw)
        vy = min(max(0.0, 1010 - vh * 0.55), H - vh)
        img = self._room.crop((round(vx), round(vy), round(vx + vw), round(vy + vh))).resize((W, H), Image.LANCZOS)
        img.paste(src.resize((round(tw * z), round(th * z)), Image.LANCZOS), (round((x0 - vx) * z), round((y0 - vy) * z)))
        img = img.convert("RGBA")
        for o in self.overlays:
            if not (o["g0"] <= g < o["g1"]): continue
            tt, left = g - o["g0"], o["g1"] - g
            if o["kind"] == "card":
                layer, k = (o["img"], 1.0) if o.get("instant") else pop(o["img"], tt)
                paste_a(img, layer, (W - layer.width) / 2, o["y"] + (o["img"].height - layer.height) / 2, k * min(1.0, left / 6))
            elif o["kind"] == "end":
                self._end(img, tt, o)
        img = img.convert("RGB")
        if g > self.total - 8: img = Image.blend(Image.new("RGB", img.size), img, max(0, self.total - g) / 8)
        return img

    def _make_room(self):
        img = mv.gradient(W, H, "#F2C9A0", "#B9866A")
        d = ImageDraw.Draw(img)
        tw, th = 1020, 574
        x0, y0 = (W - tw) // 2, 700
        # warm lamp glow behind the TV, the TV's bezel and stand, a low cabinet
        glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ImageDraw.Draw(glow).ellipse((x0 - 160, y0 - 200, x0 + tw + 160, y0 + th + 200), fill=(255, 226, 170, 120))
        img = Image.alpha_composite(img.convert("RGBA"), glow.filter(ImageFilter.GaussianBlur(90))).convert("RGB")
        d = ImageDraw.Draw(img)
        d.rounded_rectangle((x0 - 26, y0 - 26, x0 + tw + 26, y0 + th + 26), 22, fill=(22, 22, 28))
        d.rectangle((W // 2 - 40, y0 + th + 26, W // 2 + 40, y0 + th + 70), fill=(34, 34, 42))
        d.rounded_rectangle((W // 2 - 200, y0 + th + 66, W // 2 + 200, y0 + th + 84), 8, fill=(34, 34, 42))
        d.rounded_rectangle((60, y0 + th + 84, W - 60, y0 + th + 260), 18, fill=(122, 78, 52))
        d.rounded_rectangle((60, y0 + th + 84, W - 60, y0 + th + 104), 10, fill=(150, 98, 66))
        return img


SHORTS = {"1_one_slot_left": one_slot_left, "2_zero_timers": calm_unload, "3_wrong_move": wrong_move,
          "4_sky_follows_clock": world_tour, "5_tv_no_ads": tv}
BAY_FREE_SLOT = (800, 860)   # the holding bay's last free slot in the L9 clip (pixels in the 1080 x 1920 frame)

if __name__ == "__main__":
    clips_dir = sys.argv[1]
    names = [a for a in sys.argv[2:] if not a.startswith("--")] or list(SHORTS)
    for n in names:
        SHORTS[n](clips_dir).render(preview="--preview" in sys.argv)
