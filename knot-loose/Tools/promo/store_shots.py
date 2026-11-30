"""
Play listing screenshots for every device family, captured from the open Unity Editor (Play mode, Game view):

    python Tools/promo/store_shots.py [capture] [compose] [device ...] [scene ...]

    capture   plays each scene at each device's size and saves the raw Game view (store/play/raw/<device>/)
    compose   adds the captions (phone, tablet, Chromebook) and writes store/play/screenshots/<device>_NN.png
              TV screenshots stay plain game captures (Play wants the app's real TV screen), and the TV banner
              is written at 1280 x 720 (store/play/tv_banner_1280x720.png).

With no arguments it does both, for every device. Run it from anywhere; the Editor must have the project open.
It changes the Editor's PlayerPrefs (kl.*, dev_tv) and puts back the ones it saved when it finishes.

Sizes (Play Console): phone 1080 x 1920; 7- and 10-inch tablets 1920 x 1200 (each side 1080 px or more);
Chromebook 1920 x 1080; Android TV 1920 x 1080. Foldables: 8 shots in store/play/foldable/ (see FOLDABLE).
"""
import os
import subprocess
import sys
import time

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from make_ads import (CORAL, CREAM, FONT_B, INK, NIGHT, ROOT, SEA, SKY, SUNSET, fit_font, gradient,  # noqa: E402
                      rounded_mask, text_block)
import rec  # noqa: E402

PROJECT = os.path.join(ROOT, "KnotLoose")
RAW = os.path.join(ROOT, "store", "play", "raw")
OUT = os.path.join(ROOT, "store", "play", "screenshots")

# name: (width, height, captions, tv)
DEVICES = {
    "phone": (1080, 1920, True, False),
    "tablet": (1920, 1200, True, False),
    "chromebook": (1920, 1080, True, False),
    "tv": (1920, 1080, False, True),
    "foldable": (None, None, True, False),   # sizes per shot: FOLDABLE
}

# Foldables (Play Console): at least one unfolded 1:1, one unfolded 4:3 and one outer (folded) screen at 10:16 portrait;
# the rest in the other allowed shapes; each side 960-3840 px. Each scene once, in the same order as the other devices,
# so the first three Play shows are the three required shapes. (file name, width, height, scene)
FOLDABLE = [
    ("unfolded_1x1", 1600, 1600, "board"),
    ("unfolded_4x3", 2048, 1536, "knot"),
    ("folded_10x16", 1200, 1920, "lesson"),
    ("unfolded_3x4", 1536, 2048, "tieit"),
    ("unfolded_4x3", 2048, 1536, "harbour"),
    ("unfolded_1x1", 1600, 1600, "knotlog"),
    ("folded_10x16", 1200, 1920, "hard"),
    ("unfolded_3x4", 1536, 2048, "win"),
]
FOLD_OUT = os.path.join(ROOT, "store", "play", "foldable")


def shots(dev, only=None):
    """(raw file, width, height, scene) for each screenshot of a device."""
    if dev == "foldable":
        return [(os.path.join(RAW, dev, f"{n + 1:02d}_{f}_{sc}.png"), w, h, sc) for n, (f, w, h, sc) in enumerate(FOLDABLE)
                if not only or sc in only]
    w, h, _, _ = DEVICES[dev]
    return [(os.path.join(RAW, dev, sc[0] + ".png"), w, h, sc[0]) for sc in SCENES if not only or sc[0] in only]

# The bowline (knot 3, level 18) is the listing's hero knot, as in the ads.
BOWLINE = 3

BF = "var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; " \
     "var gc = KnotLoose.GameController.Instance; var T = typeof(KnotLoose.GameController); "


def call(method, arg):
    return BF + f'T.GetMethod("{method}", bf).Invoke(gc, new object[] {{ {arg} }}); return "ok";'


def tap(rope):
    return BF + f'T.GetMethod("OnRopeTapped", bf).Invoke(gc, new object[] {{ {rope} }}); return "ok";'


FREE = BF + ('var s = gc.Session; var list = new System.Collections.Generic.List<int>(); '
             'for (int r = 0; r < s.OnDeck.Length; r++) if (s.OnDeck[r] && s.CanPull(r) && gc.Board.Ropes.ContainsKey(r) && !gc.Board.Ropes[r].Busy) list.Add(r); '
             'return string.Join(" ", list);')
ORDER = BF + 'return string.Join(" ", KnotLoose.Core.Solver.Solve(gc.Session.Board).Order);'

# Tie-it: slide the end along the path, taking the right lane at every crossing, until `frac` of the knot is laid.
TIE_TO = BF + """var t = UnityEngine.Object.FindFirstObjectByType<KnotLoose.TieItScreen>();
if (t == null) return "no tie-it";
var ty = typeof(KnotLoose.TieItScreen);
var moveTo = ty.GetMethod("MoveTo", bf); var pick = ty.GetMethod("PickLane", bf); var atStop = ty.GetMethod("AtLaneStop", bf);
var crossings = (System.Collections.IList)ty.GetField("_crossings", bf).GetValue(t);
var sF = ty.GetField("_s", bf); var nextF = ty.GetField("_next", bf); var phase = ty.GetField("_phase", bf);
var g = ty.GetField("_g", bf).GetValue(t);
var wl = g.GetType().GetProperty("WorkingLength");
float total = wl != null ? (float)wl.GetValue(g) : (float)g.GetType().GetField("WorkingLength").GetValue(g);
for (int i = 0; i < 5000 && phase.GetValue(t).ToString() == "Tie"; i++)
{
    float s = (float)sF.GetValue(t);
    if (s >= total * __FRAC__f) break;
    if ((bool)atStop.Invoke(t, null))
    {
        var item = crossings[(int)nextF.GetValue(t)];
        var x = (KnotLoose.Core.KnotCrossing)item.GetType().GetField("Item1").GetValue(item);
        pick.Invoke(t, new object[] { x.LaterOver });
        continue;
    }
    moveTo.Invoke(t, new object[] { s + 0.05f });
}
return "laid " + sF.GetValue(t);"""


def cs(code, timeout=30):
    """Runs C# in the Editor from a file (the shell would split code with line breaks)."""
    path = os.path.join(RAW, "_step.cs")
    os.makedirs(RAW, exist_ok=True)
    open(path, "w", encoding="utf-8").write(code)
    return rec.eval_file(path, timeout)


def free_taps(n):
    """Pull n free ropes, one at a time, as a player would."""
    def run():
        for _ in range(n):
            ropes = cs(FREE).split()
            if not ropes or not ropes[0].isdigit(): return
            cs(tap(ropes[len(ropes) // 2]))
            time.sleep(1.3)
    return run


def solve():
    def run():
        for r in cs(ORDER).split():
            if r.isdigit():
                cs(tap(r))
                time.sleep(1.2)
        time.sleep(2.5)
    return run


# name, caption, background, level the player is on, steps (C# or a Python function), seconds to settle
SCENES = [
    ("board", "Only the TOP rope\ncan move", SKY, 40,
     [BF + "gc.StartLevel(14); return \"ok\";", 2.0, free_taps(1)], 1.2),
    ("knot", "Real knots,\ntaken apart", SEA, 40,
     [BF + "gc.StartLevel(18); return \"ok\";", 2.0, free_taps(2)], 1.2),
    ("lesson", "Learn each knot\nstep by step", SUNSET, 40,
     [call("OpenLesson", f"KnotLoose.Core.KnotLibrary.Get({BOWLINE})"), 3.0], 0.5),
    ("tieit", "Over or under?\nTie it yourself", SUNSET, 40,
     [call("OpenTieIt", f"KnotLoose.Core.KnotLibrary.Get({BOWLINE})"), 2.0, TIE_TO.replace("__FRAC__", "0.55")], 1.5),
    ("harbour", "Four harbour ports,\n200 levels", SKY, 40,
     [BF + "gc.ShowHome(); return \"ok\";", 2.5], 0.5),
    ("knotlog", "Every knot you tie\ngoes in your Knot Log", SEA, 40,
     [call("OpenKnotLog", "0"), 2.0], 0.5),
    ("hard", "Every 5th level\nfights back", CORAL, 40,
     [BF + "gc.StartLevel(20); return \"ok\";", 2.0], 0.5),
    ("win", "Clear the deck,\nearn your stars", NIGHT, 40,
     [BF + "gc.StartLevel(12); return \"ok\";", 2.0, solve()], 0.5),
]

# A player part-way through Lantern Bay: boosters introduced, the first port's knots (and the sheet bend) learned.
PREFS = """foreach (var b in new[]{"Snip","Peek","Mend"}) { UnityEngine.PlayerPrefs.SetInt("kl.booster.intro."+b, 1); UnityEngine.PlayerPrefs.SetInt("kl.booster."+b, 2); }
for (int k = 0; k < 24; k++) UnityEngine.PlayerPrefs.DeleteKey("kl.knot." + k);
for (int k = 0; k <= 6; k++) UnityEngine.PlayerPrefs.SetInt("kl.knot." + k, 1);
UnityEngine.PlayerPrefs.SetInt("kl.coins", 1240);
UnityEngine.PlayerPrefs.SetInt("kl.level", __LEVEL__);
UnityEngine.PlayerPrefs.DeleteKey("kl.tieit.tap");
foreach (var id in new[]{"first","top","lane","hearts","last_heart","stars","swell","tv_controls","oops_under","oops_lane","oops_hatch","oops_peg","oops_post"}) UnityEngine.PlayerPrefs.SetInt("kl.tip." + id, 1);   // Kamo's one-time tips already seen
UnityEngine.PlayerPrefs.SetInt("dev_tv", __TV__);
UnityEngine.PlayerPrefs.SetInt("kl.sky", 3);   // the harbour at sunset, Lantern Bay's own look, whatever the time
UnityEngine.PlayerPrefs.Save();
return "prefs ok";"""


def play(level, tv, w, h):
    rec.unity("command", "editor.playmode", "stop")
    time.sleep(2)
    print("   ", cs(PREFS.replace("__LEVEL__", str(level)).replace("__TV__", "1" if tv else "0")))
    print("   ", rec.eval_code(f"return KnotLoose.EditorTools.GameViewSizeTool.Set({w}, {h});"))
    rec.unity("command", "editor.playmode", "start")
    for _ in range(40):
        time.sleep(3)
        if rec.eval_code('return UnityEditor.EditorApplication.isPlaying && KnotLoose.GameController.Instance != null ? "yes" : "no";') == "yes":
            return True
    return False


def capture(devices, only=None):
    os.chdir(PROJECT)   # the unity CLI finds the project from the working folder
    saved = rec.save_prefs()
    try:
        scenes = {sc[0]: sc for sc in SCENES}
        for dev in devices:
            tv = DEVICES[dev][3]
            os.makedirs(os.path.join(RAW, dev), exist_ok=True)
            for path, w, h, name in shots(dev, only):
                _, _, _, level, steps, settle = scenes[name]
                print(f"{dev}/{os.path.basename(path)}")
                if not play(level, tv, w, h):
                    print("    the game didn't start"); continue
                for step in steps:
                    if isinstance(step, (int, float)): time.sleep(step)
                    elif callable(step): step()
                    else: print("   ", cs(step))
                time.sleep(settle)
                print("   ", rec.unity("command", "capture", "game_view", "--width", str(w), "--height", str(h),
                                      "--output-path", path).splitlines()[-1][:80])
    finally:
        rec.unity("command", "editor.playmode", "stop")
        time.sleep(3)
        rec.restore_prefs(saved)
        rec.eval_code('UnityEngine.PlayerPrefs.DeleteKey("dev_tv"); UnityEngine.PlayerPrefs.DeleteKey("kl.sky"); UnityEngine.PlayerPrefs.Save(); return "ok";')


def compose_one(shot, caption, bg, w, h):
    """The game screen in an ink-rimmed frame under a caption, on the ads' sunlit gradient."""
    img = gradient(w, h, *bg)
    portrait = h > w
    cap_h = round(h * (0.2 if portrait else 0.19))
    pad = round(min(w, h) * 0.045)
    box_w, box_h = w - 2 * pad, h - cap_h - pad
    k = min(box_w / shot.width, box_h / shot.height)
    sw, sh = round(shot.width * k), round(shot.height * k)
    x, y = (w - sw) // 2, cap_h + (box_h - sh) // 2
    radius, rim = round(min(sw, sh) * 0.04), max(8, round(min(w, h) * 0.012))
    shadow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle((x - rim + 10, y - rim + 20, x + sw + rim + 10, y + sh + rim + 20), radius + rim, fill=(20, 12, 40, 120))
    img.paste(shadow.filter(ImageFilter.GaussianBlur(18)), (0, 0), shadow.filter(ImageFilter.GaussianBlur(18)))
    ImageDraw.Draw(img).rounded_rectangle((x - rim, y - rim, x + sw + rim, y + sh + rim), radius + rim, fill=INK)
    img.paste(shot.resize((sw, sh), Image.LANCZOS), (x, y), rounded_mask((sw, sh), radius))
    lines = caption.split("\n") if portrait else [caption.replace("\n", " ")]
    cw = w - 2 * pad
    font = fit_font(lines, FONT_B, round(cap_h * (0.36 if portrait else 0.5)), cw, stroke=7)
    block = text_block(lines, font, CREAM, cw, "center", stroke=7)
    if block.height > cap_h - pad:
        f = (cap_h - pad) / block.height
        block = block.resize((round(block.width * f), round(block.height * f)), Image.LANCZOS)
    img.paste(block, ((w - block.width) // 2, (cap_h - block.height) // 2 + pad // 3), block)
    return img


def compose(devices):
    scenes = {sc[0]: sc for sc in SCENES}
    for dev in devices:
        captions = DEVICES[dev][2]
        out = FOLD_OUT if dev == "foldable" else OUT
        os.makedirs(out, exist_ok=True)
        n = 0
        for raw, w, h, name in shots(dev):
            _, caption, bg, *_ = scenes[name]
            if not os.path.exists(raw): print("missing", raw); continue
            shot = Image.open(raw).convert("RGB")
            n += 1
            img = compose_one(shot, caption, bg, w, h) if captions else shot.resize((w, h), Image.LANCZOS)
            path = os.path.join(out, os.path.basename(raw) if dev == "foldable" else f"{dev}_{n:02d}.png")
            img.save(path)
            print("wrote", os.path.relpath(path, ROOT))
    if "tv" in devices: tv_banner()


def tv_banner():
    """The Android TV banner at Play's 1280 x 720 (the game's own copy is 320 x 180)."""
    sys.path.insert(0, os.path.join(ROOT, "Tools"))
    import shutil
    import tempfile
    from make_branding import EDGE, FONTS, OUT as BRANDING, tv_html
    work = tempfile.mkdtemp(prefix="kl_tv_")
    shutil.copy(os.path.join(FONTS, "MPLUSRounded1c-ExtraBold.ttf"), work)
    shutil.copy(os.path.join(BRANDING, "KnotLoose_Logo.png"), work)   # the page draws the logo from its own folder
    html = os.path.join(work, "tv.html")
    open(html, "w", encoding="utf-8").write(tv_html())
    png = os.path.join(work, "tv.png")
    # Its own profile: with Edge already open, a headless run hands off to that window; and it can return before the
    # screenshot is written, so wait for the file.
    subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", "--allow-file-access-from-files",
                    "--user-data-dir=" + os.path.join(work, "edge"), "--window-size=1280,720", f"--screenshot={png}",
                    "file:///" + html.replace("\\", "/")], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    for _ in range(300):
        if os.path.exists(png) and os.path.getsize(png) > 0: time.sleep(0.5); break
        time.sleep(0.1)
    out = os.path.join(ROOT, "store", "play", "tv_banner_1280x720.png")
    Image.open(png).convert("RGB").save(out)
    shutil.rmtree(work, ignore_errors=True)
    print("wrote", os.path.relpath(out, ROOT))


if __name__ == "__main__":
    args = sys.argv[1:]
    modes = [a for a in args if a in ("capture", "compose")] or ["capture", "compose"]
    devices = [a for a in args if a in DEVICES] or list(DEVICES)
    scenes = [a for a in args if a in [sc[0] for sc in SCENES]]
    if "capture" in modes: capture(devices, scenes)
    if "compose" in modes: compose(devices)
