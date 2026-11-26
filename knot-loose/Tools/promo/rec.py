"""Records gameplay clips for Knot Loose's ad creatives from the open Unity Editor (Play mode, Game view).

    python Tools/promo/rec.py <out_dir> <clip> [<clip> ...]      (or "all")

Each clip is recorded portrait, 1080 x 1920, as a 30 fps JPEG sequence plus sfx.csv (frame,sound,volume) and touch.csv
(frame,kind,x,y: where a finger would be). Adapted from Dockside's Tools/promo/rec.py.
It changes the Editor's PlayerPrefs (kl.*) and puts back the ones it saved when it finishes.
"""
import os, subprocess, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))
TPL = open(os.path.join(HERE, "rec.tpl.cs"), encoding="utf-8").read()

# Plans run inside the recorder coroutine (see rec.tpl.cs: Solve, Blocked, Tie, Lesson).
SOLVE = """    yield return new UnityEngine.WaitForSeconds({lead});
    yield return Solve({pace});
    yield return new UnityEngine.WaitForSeconds({tail});"""

FAIL = """    yield return new UnityEngine.WaitForSeconds(1.6f);
    yield return Blocked();
    yield return Blocked();
    yield return Solve(0.75f);
    yield return new UnityEngine.WaitForSeconds(3f);"""

TIE = """    yield return new UnityEngine.WaitForSeconds(0.5f);
    yield return Tie({knot}, {speed});
    yield return new UnityEngine.WaitForSeconds(3.5f);"""

LESSON_TIE = """    yield return new UnityEngine.WaitForSeconds(0.5f);
    yield return Lesson({knot}, 4.5f);
    yield return Tie({knot}, {speed});
    yield return new UnityEngine.WaitForSeconds(3.5f);"""

# name: (level, max seconds, seed, plan)
CLIPS = {
    "solve_l14":     (14, 30, 3, SOLVE.format(lead="1.4f", pace="0.7f", tail="3.5f")),
    "solve_l9":      (9,  25, 5, SOLVE.format(lead="1.2f", pace="0.55f", tail="3f")),
    "fail_l16":      (16, 35, 7, FAIL),
    "hard_l20":      (20, 40, 11, SOLVE.format(lead="1.6f", pace="0.8f", tail="3.5f")),
    "knot_bowline":  (18, 40, 13, SOLVE.format(lead="2.0f", pace="0.8f", tail="3.5f")),
    "knot_reef":     (23, 40, 17, SOLVE.format(lead="2.0f", pace="0.75f", tail="3.5f")),
    "tie_overhand":  (3,  25, 19, TIE.format(knot=0, speed="5.5f")),
    "tie_bowline":   (18, 40, 23, TIE.format(knot=3, speed="7f")),
    "lesson_bowline": (18, 45, 29, LESSON_TIE.format(knot=3, speed="7f")),
}

PREFS = """// Promo recorder: a mid-game player with every booster introduced and no knot tied yet.
foreach (var b in new[]{"Snip","Peek","Mend"}) { UnityEngine.PlayerPrefs.SetInt("kl.booster.intro."+b, 1); UnityEngine.PlayerPrefs.SetInt("kl.booster."+b, 2); }
for (int k = 0; k < 24; k++) UnityEngine.PlayerPrefs.DeleteKey("kl.knot." + k);
UnityEngine.PlayerPrefs.SetInt("kl.coins", 340);
UnityEngine.PlayerPrefs.SetInt("kl.level", __LEVEL__);
UnityEngine.PlayerPrefs.DeleteKey("kl.tieit.tap");
UnityEngine.PlayerPrefs.DeleteKey("dev_tv");
UnityEngine.PlayerPrefs.Save();
return "prefs ok";"""

KEYS = ["kl.level", "kl.coins", "kl.tieit.tap"] + [f"kl.booster.{b}" for b in ("Snip", "Peek", "Mend")] + \
       [f"kl.booster.intro.{b}" for b in ("Snip", "Peek", "Mend")] + [f"kl.knot.{k}" for k in range(24)]


def unity(*args, timeout=60):
    r = subprocess.run(["unity", *args], capture_output=True, text=True, timeout=timeout + 30, shell=(os.name == "nt"))
    return (r.stdout + r.stderr).strip()


def eval_code(code, timeout=30):
    out = unity("command", "script", "eval", "--", "--code", code, "--timeout", str(timeout), timeout=timeout)
    lines = [l for l in out.splitlines() if "warning" not in l and l.strip()]
    return lines[-1] if lines else out


def eval_file(path, timeout=30):
    out = unity("command", "script", "eval", "--", "--file", path, "--timeout", str(timeout), timeout=timeout)
    lines = [l for l in out.splitlines() if "warning" not in l and l.strip()]
    return lines[-1] if lines else out


def save_prefs():
    code = "var sb = new System.Text.StringBuilder(); foreach (var k in new[]{" + ",".join(f'"{k}"' for k in KEYS) + \
           "}) if (UnityEngine.PlayerPrefs.HasKey(k)) sb.Append(k).Append('=').Append(UnityEngine.PlayerPrefs.GetInt(k)).Append(';'); return sb.ToString();"
    return eval_code(code)


def restore_prefs(saved):
    vals = dict(p.split("=") for p in saved.split(";") if "=" in p)
    code = "".join(f'UnityEngine.PlayerPrefs.DeleteKey("{k}");' for k in KEYS) + \
           "".join(f'UnityEngine.PlayerPrefs.SetInt("{k}", {v});' for k, v in vals.items()) + \
           'UnityEngine.PlayerPrefs.Save(); return "restored";'
    print(eval_code(code))


def record(out_root, name):
    level, maxsec, seed, plan = CLIPS[name]
    out = os.path.join(out_root, name)
    tmp = os.path.join(out_root, "_tmp")
    os.makedirs(tmp, exist_ok=True)
    rep = {"__LEVEL__": level, "__MAXSEC__": maxsec, "__SEED__": seed, "__DIR__": out.replace("\\", "/")}

    def fill(s):
        for k, v in rep.items(): s = s.replace(k, str(v))
        return s

    unity("command", "editor.playmode", "stop"); time.sleep(2)
    p = os.path.join(tmp, "prefs.cs"); open(p, "w", encoding="utf-8").write(fill(PREFS))
    print(f"{name}:", eval_file(p))
    print("   ", eval_code('return KnotLoose.EditorTools.GameViewSizeTool.Set(1080, 1920);'))
    unity("command", "editor.playmode", "start"); time.sleep(9)
    unity("status", "--until-ready", timeout=120)
    p = os.path.join(tmp, "rec.cs"); open(p, "w", encoding="utf-8").write(fill(TPL.replace("__PLAN__", plan)))
    r = ""
    for _ in range(4):   # retry only if the game wasn't up yet; never start a second recorder
        r = eval_file(p)
        if "recording" in r or "no gc" not in r: break
        time.sleep(3)
    print("   ", r)
    done = os.path.join(out, "done.txt")
    end = time.time() + 900
    while not os.path.exists(done) and time.time() < end: time.sleep(3)
    print("    frames:", open(done).read() if os.path.exists(done) else "TIMED OUT")


if __name__ == "__main__":
    out_root, names = sys.argv[1], sys.argv[2:]
    if names == ["all"]: names = list(CLIPS)
    saved = save_prefs()
    try:
        for n in names: record(out_root, n)
    finally:
        unity("command", "editor.playmode", "stop"); time.sleep(3)
        restore_prefs(saved)
