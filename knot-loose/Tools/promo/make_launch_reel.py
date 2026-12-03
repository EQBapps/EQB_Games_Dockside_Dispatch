"""Builds Knot Loose's launch reel ("out now on Google Play", about 43 s) from the trailer's gameplay clips.

    python Tools/promo/make_launch_reel.py <clips_dir> [vertical|landscape|all] [--preview] [--vo voice.wav]

<clips_dir> is the folder Tools/promo/rec.py wrote for the trailer (D:\\EQB\\Promo\\kl_trailer); no new recording needed.
Writes store/video/knotloose_launch_reel_vertical_1080x1920.mp4 (Instagram Reels, YouTube Shorts, Facebook Reels,
TikTok) and store/video/knotloose_launch_reel_landscape_1920x1080.mp4 (X, Facebook feed), H.264 + AAC, 30 fps.

The cut follows the launch script (store/marketing/launch_reel.md), then follows the Bowline from untying to tying:
  a close-up of a real knot, the Bowline, cut into pieces; the first rope pulled        "This knot looks impossible..."
  level 14: the ropes pulled free one by one, top rope first                            "Until you find the right rope."
  a montage of harder levels (three ports and a Hard level)                             "No rush. Just pure untangling."
  the Bowline's last rope comes free: Level cleared ("Now learn to tie it!"), the win chime
  the Bowline lesson card                                                               "Learn the knot step by step"
  Tie-it: lead the rope along the dots, over or under at a crossing, pull it tight      "Then tie it yourself"
  end card: the logo, "Out now", "Free to play", the official Google Play badge, a QR code to the Play listing,
            "Search Knot Loose" (vertical: all in one column; landscape: the QR code beside the column)
It reuses the trailer's renderer (make_trailer.py: the Dockside layout, captions, the finger, the synthesised score),
at PACE (0.6x) so every pull can be followed, and starts on gameplay with no fade from black, as reels do. The game's
sounds keep their pitch.

--vo mixes a recorded voiceover (any WAV; the lines are in launch_reel.md) and lowers the music under it.
--preview writes a contact sheet instead of the video.

Wording follows the store rules: parent-facing, no "best" / "#1" / "download now", no Japanese script.
"""
import os, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import make_trailer as mt  # noqa: E402
from make_trailer import (AUDIO, CREAM, FONT_B, FONT_S, FPS, GOLD, INK, ROOT, SR, alpha_paste, ease, load_wav,  # noqa: E402
                          score, soft_blur, spaced, text_block, fit_font)

mt.PACE = 0.6                 # 0.6x: footage (in-between frames blended), captions and transitions, so each pull is easy to follow
BADGE = os.path.join(ROOT, "..", "eqb-games-site", "assets", "img", "google-play-badge.png")   # Google's official badge
PLAY_URL = "https://play.google.com/store/apps/details?id=com.eqbbusiness.knotloose"            # the end card's QR code

SKY, CORAL, DUSK, SEA, SUNSET = mt.SKY, mt.CORAL, mt.DUSK, mt.SEA, mt.SUNSET

# Scene kinds (see make_trailer.py for box and its montage cuts):
#   close - full-screen gameplay, pushed in on the board, with an optional caption over the top
#   out   - the "out now" end card
VERTICAL = [   # durations are in game time: at PACE 0.6 each runs 1/0.6 times longer on screen
    dict(kind="close", clip="knot_bowline", start=4, dur=3.0, title="This knot looks\nimpossible...", zoom=(1.0, 1.08)),
    dict(kind="box", clip="solve_l14", start=("swish", -0.4), dur=4.8, title="Until you find\nthe right rope.", bg=SKY),
    dict(kind="box", dur=5.6, title="No rush.\nJust pure untangling.", bg=DUSK, cuts=[
        dict(clip="solve_l44", start=("swish", 0.3), dur=1.4, chip="Lantern Bay"),
        dict(clip="solve_l74", start=("swish", 0.3), dur=1.4, chip="Kujira Point"),
        dict(clip="solve_l104", start=("swish", 0.3), dur=1.4, chip="Hoshi Reef"),
        dict(clip="hard_l20", start=("swish", 0.3), dur=1.4, chip="Hard level"),
    ]),
    dict(kind="close", clip="knot_bowline", start=("win", -1.25), dur=2.6, title=None, zoom=(1.08, 1.0)),
    dict(kind="box", clip="lesson_bowline", start=15, dur=2.6, title="Learn the knot\nstep by step", bg=SUNSET),
    dict(kind="box", dur=6.2, title="Then tie it\nyourself", bg=SUNSET, cuts=[
        dict(clip="lesson_bowline", start=186, dur=2.4, chip="Lead the rope through"),
        dict(clip="lesson_bowline", start=383, dur=1.6, chip="Over or under?"),
        dict(clip="lesson_bowline", start=("cinch", -0.9), dur=2.2, chip="Pull it tight"),
    ]),
    dict(kind="out", clip="home_seto", start=30, dur=4.2),     # 7 s on screen: time to scan the QR code
]
LANDSCAPE = [dict(s, cuts=[dict(c) for c in s["cuts"]]) if "cuts" in s else dict(s) for s in VERTICAL]
LANDSCAPE[2]["title"] = "No rush.\nJust pure\nuntangling."     # three short lines read larger beside the frame


def qr_card(url, size, label_px, label="Scan to get it on Google Play"):
    """A QR code on a white card with a label, in the trailer's early-access card style. Scaled with NEAREST, so
    every module stays sharp."""
    import qrcode
    q = qrcode.QRCode(border=0, box_size=1, error_correction=qrcode.constants.ERROR_CORRECT_M)
    q.add_data(url); q.make(fit=True)
    code = q.make_image(fill_color=INK, back_color="white").convert("RGB")
    m = size // code.width                                   # whole pixels per module
    code = code.resize((code.width * m, code.height * m), Image.NEAREST)
    size = code.width
    pad, gap = max(size // 9, 4 * m), 14                     # the quiet zone: at least 4 modules of white
    f = ImageFont.truetype(FONT_B, label_px)
    asc, desc = f.getmetrics()
    tw = ImageDraw.Draw(Image.new("L", (1, 1))).textlength(label, font=f)
    cw = max(size + pad * 2, int(tw) + 48)
    ch = size + pad * 2 + asc + desc + gap - 6
    card = Image.new("RGBA", (cw, ch + 10), (0, 0, 0, 0))
    d = ImageDraw.Draw(card)
    d.rounded_rectangle((0, 10, cw - 1, ch + 9), 34, fill=INK + (255,))
    d.rounded_rectangle((0, 0, cw - 1, ch - 1), 34, fill=(255, 255, 255, 255), outline=INK, width=5)
    card.paste(code, ((cw - size) // 2, pad))
    d.text(((cw - tw) / 2, pad + size + gap - 4), label, font=f, fill=INK)
    return card


class Reel(mt.Trailer):
    def __init__(self, clips_dir, scenes, w, h, vo=None):
        self.vo = vo
        super().__init__(clips_dir, scenes, w, h)

    # ----- full-screen gameplay, pushed in on the board -----
    def _prep_close(self, s):
        if not s.get("title"):
            s["titleimg"] = []
            return
        lines = s["title"].split("\n")
        cw = self.w - 140 if self.vertical else 620
        f = fit_font(lines, FONT_B, 104 if self.vertical else 84, cw, stroke=8)
        s["titleimg"] = [text_block([l], f, CREAM, cw, "center", stroke=8) for l in lines]
        s["title_h"] = sum(tl.height - 20 for tl in s["titleimg"]) + 20
        if self.vertical:
            s["panel_h"] = 560
            s["panel"] = mt.gradient(self.w, self.h, "#3A2F7A", "#16122E")
        else:
            s["panel_w"] = 820
            s["panel"] = mt.gradient(self.w, self.h, "#3A2F7A", "#16122E")

    def draw_close(self, s, t):
        c, lt = self._cut_at(s, t)
        z0, z1 = s.get("zoom", (1.1, 1.2))
        z = z0 + (z1 - z0) * ease(t / s["n"])
        src = self._src(c["c"], c["f0"] + lt).copy()
        # the player's finger, drawn on the recording itself (the box is the whole frame here), then zoomed with it
        box, mask = self.box, self.mask
        self.box, self.mask = (0, 0) + src.size, Image.new("L", src.size, 255)
        try:
            self._touch(src, dict(c=c["c"], f0=c["f0"]), int(round(lt)))
        finally:
            self.box, self.mask = box, mask
        if not s["titleimg"]:
            return mt.cover(src, self.w, self.h, z, 0.5, 0.5)
        # With a caption: the caption on a dark panel (top in portrait, left in landscape), the board beside it, so
        # the caption never sits on the game's own header and hint.
        img = s["panel"].copy()
        if self.vertical:
            top = s["panel_h"]
            board = src.crop((0, int(src.height * 0.215), src.width, src.height))  # from the board's top edge down
            img.paste(mt.cover(board, self.w, self.h - top, z, 0.5, 0.0), (0, top))
            y = top - s["title_h"] - 50
            for i, tl in enumerate(s["titleimg"]):
                k = ease((t - 2 - i * 7) / 10)
                alpha_paste(img, tl, (self.w - tl.width) // 2, y + int((1 - k) * 30), k)
                y += tl.height - 20
        else:
            left = s["panel_w"]
            board = src.crop((int(src.width * 0.285), 0, int(src.width * 0.79), src.height))  # the board, between the side panels
            img.paste(mt.cover(board, self.w - left, self.h, z, 0.5, 0.5), (left, 0))
            y = (self.h - s["title_h"]) // 2
            for i, tl in enumerate(s["titleimg"]):
                k = ease((t - 2 - i * 7) / 10)
                alpha_paste(img, tl, (left - tl.width) // 2, y + int((1 - k) * 30), k)
                y += tl.height - 20
        return img

    # ----- the "out now" end card -----
    def _prep_out(self, s):
        v = self.vertical
        lw = 600 if v else 540
        s["logoimg"] = self.logo.resize((lw, round(lw * self.logo.height / self.logo.width)), Image.LANCZOS)
        s["now"] = spaced("OUT NOW", ImageFont.truetype(FONT_B, 112 if v else 96), GOLD, tracking=12, stroke=7)
        s["free"] = spaced("Free to play", ImageFont.truetype(FONT_B, 60 if v else 52), CREAM, tracking=2, stroke=5)
        badge = Image.open(BADGE).convert("RGBA")
        bw = 520 if v else 460
        s["badge"] = badge.resize((bw, round(bw * badge.height / badge.width)), Image.LANCZOS)
        s["search"] = spaced("Search \u201cKnot Loose\u201d", ImageFont.truetype(FONT_S, 44 if v else 38),
                             (255, 255, 255, 235), tracking=1)
        qr = qr_card(PLAY_URL, 280 if v else 420, 30 if v else 34)
        if v:      # one column: logo, OUT NOW, Free to play, badge, QR code, Search
            items = [s["logoimg"], s["now"], s["free"], s["badge"], qr, s["search"]]
            gaps = [4, -12, 22, 24, 14]
            cx = self.w // 2
        else:      # the column on the left, the QR code on its own on the right
            items = [s["logoimg"], s["now"], s["free"], s["badge"], s["search"]]
            gaps = [2, -12, 22, 12]
            cx = int(self.w * 0.38)
        total = sum(i.height for i in items) + sum(gaps)
        y = (self.h - total) // 2 - (90 if v else 0)        # vertical: clear of the Reels/Shorts caption bar
        s["items"], s["pos"] = items, []
        for i, it in enumerate(items):
            s["pos"].append((cx - it.width // 2, y))
            y += it.height + (gaps[i] if i < len(gaps) else 0)
        if not v:
            items.insert(4, qr)
            s["pos"].insert(4, (int(self.w * 0.79) - qr.width // 2, (self.h - qr.height) // 2))
        s["qr"] = 4
        print(f"  end card: column {total}px of {self.h}, top at {s['pos'][0][1]}, QR card {qr.width}x{qr.height}")

    def draw_out(self, s, t):
        c, lt = self._cut_at(s, t)
        bg = soft_blur(self._full(c, lt, 1.06 + 0.04 * t / s["n"]), k=5, r=1.6)
        img = Image.blend(bg, Image.new("RGB", bg.size, (14, 12, 36)), 0.40)
        for i, (it, (x, y)) in enumerate(zip(s["items"], s["pos"])):
            k = ease((t - 1 - i * 4) / 10)
            if k <= 0: continue
            if i == 0:     # the logo settles in
                sc = 1.1 - 0.1 * k
                lg = it.resize((int(it.width * sc), int(it.height * sc)), Image.LANCZOS)
                alpha_paste(img, lg, x + (it.width - lg.width) // 2, y + (it.height - lg.height) // 2, k)
            elif i == 1:   # OUT NOW: the letters close in from wide spacing
                sc = 1.12 - 0.12 * k
                sn = it.resize((int(it.width * sc), it.height), Image.LANCZOS)
                alpha_paste(img, sn, x + (it.width - sn.width) // 2, y, k)
            elif i == 3:   # the badge is never scaled or tinted (Google's badge rules), only faded in
                alpha_paste(img, it, x, y, k)
            elif i == s["qr"]:   # the QR code grows in, then holds still and sharp so phones can read it
                sc = 0.9 + 0.1 * k
                q = it if k >= 1 else it.resize((int(it.width * sc), int(it.height * sc)), Image.LANCZOS)
                alpha_paste(img, q, x + (it.width - q.width) // 2, y + (it.height - q.height) // 2, k)
            else:
                alpha_paste(img, it, x, y + int((1 - k) * 22), k)
        return img

    def frame(self, g):
        cur = max(i for i, s in enumerate(self.scenes) if s["g0"] <= g)
        s = self.scenes[cur]
        img = self.scene_frame(s, g - s["g0"])
        if cur > 0 and g - s["g0"] < mt.XF:
            p = self.scenes[cur - 1]
            img = Image.blend(self.scene_frame(p, g - p["g0"]), img, ease((g - s["g0"] + 1) / mt.XF))
        return img            # no fade from black: a reel opens on the game, and its last frame holds the end card

    # ----- audio: the game's own sounds where they played, the trailer's score, an optional voiceover -----
    def audio(self):
        total = self.frames / FPS
        n = int(total * SR) + SR
        out = np.zeros(n)
        cache = {}
        for s in self.scenes:
            if s["kind"] not in ("box", "close"): continue
            for c in s["cuts"]:
                for f, name, vol in c["c"].sfx:
                    local = f - c["f0"]
                    if local < 0 or local >= c["n"] - 3: continue
                    if name not in cache:
                        p = os.path.join(AUDIO, name + ".wav")
                        if not os.path.exists(p): continue
                        cache[name] = load_wav(p)
                    gain = 0.95 if name == "win" else 0.7
                    clip = cache[name] * vol * gain
                    at = int((s["g0"] + c["t0"] + local) / (FPS * mt.PACE) * SR)
                    end = min(n, at + len(clip))
                    out[at:end] += clip[:end - at]
        end_card = next(s["g0"] for s in self.scenes if s["kind"] == "out") / (FPS * mt.PACE)
        music = score(total + 1, 0.0, 0.0, end_card)[:n]      # a low hit on the first frame, the groove at once
        if self.vo is not None:
            vo = np.zeros(n)
            vo[:min(n, len(self.vo))] = self.vo[:n]
            env = np.convolve(np.abs(vo), np.ones(int(0.25 * SR)) / int(0.25 * SR), mode="same")
            duck = 1 - 0.6 * np.clip(env / (np.max(env) * 0.25 + 1e-9), 0, 1)
            music = music * duck
            out = out * (0.6 + 0.4 * duck) + vo * 1.1
        mix = out + music
        tn = int(total * SR)
        fade = int(0.8 * SR)
        mix[tn - fade:tn] *= np.linspace(1, 0, fade) ** 1.5
        peak = np.max(np.abs(mix)) or 1
        return (mix / max(peak, 1.0) * 0.89)[:tn]


def load_vo(path):
    """Any audio file -> mono float at SR, via ffmpeg."""
    import imageio_ffmpeg
    raw = subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-loglevel", "error", "-i", path, "-f", "f32le", "-ac", "1",
                          "-ar", str(SR), "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)


if __name__ == "__main__":
    clips_dir = sys.argv[1]
    args = sys.argv[2:]
    which = next((a for a in args if not a.startswith("--") and (args.index(a) == 0 or args[args.index(a) - 1] != "--vo")), "all")
    preview = "--preview" in args
    vo = load_vo(args[args.index("--vo") + 1]) if "--vo" in args else None
    os.makedirs(mt.OUT, exist_ok=True)
    tag = "_vo" if vo is not None else ""
    if which in ("vertical", "all"):
        mt.encode(Reel(clips_dir, mt.fresh(VERTICAL), 1080, 1920, vo),
                  os.path.join(mt.OUT, f"knotloose_launch_reel_vertical_1080x1920{tag}.mp4"), preview)
    if which in ("landscape", "all"):
        mt.encode(Reel(clips_dir, mt.fresh(LANDSCAPE), 1920, 1080, vo),
                  os.path.join(mt.OUT, f"knotloose_launch_reel_landscape_1920x1080{tag}.mp4"), preview)
