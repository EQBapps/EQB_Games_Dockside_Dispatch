"""Records the gameplay clips for the weekend Shorts / Reels (store/video/shorts) from the open Unity Editor.

Usage:  python Tools/promo/rec_shorts.py <out_dir> <clip> [<clip> ...]      (or "all")
Same recorder as rec.py (30 fps JPEG frames, sfx.csv), plus marks.csv: where each tap landed and where each move of a
line began. It changes the Editor's PlayerPrefs: save and restore them around it.

The move lines below were found with the game's own rules (GameSession), searched in the Editor:
- L9 (Singapore): a winning line that leaves ONE free holding-bay slot after move 11, then a key unlocks its lock, a
  long container goes onto a ship and five ships sail.
- L18 (Mumbai): at move 9 two containers can go straight onto a waiting ship. Container 17 leaves a level that can
  no longer be won (every continuation was searched); four taps later the holding bay is full. Container 14 wins.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rec

L9 = [1, 11, 12, 14, 2, 3, 6, 5, 0, 8, 10, 16, 7, 4, 15, 13, 9, 17]
L18_SOL = [4, 7, 15, 22, 18, 1, 0, 6, 13, 14, 2, 5, 10, 8, 17, 3, 9, 16, 11, 19, 21, 23, 12, 20]
L18_LOSS = [17, 2, 3, 5, 9]          # the tempting move, then the shortest way the bay fills


def arr(a): return "new int[] {" + ",".join(map(str, a)) + "}"


START = "    yield return new UnityEngine.WaitForSeconds(2.2f);\n"
END_WON = """    { float end = UnityEngine.Time.time + 12f; while (!Won() && UnityEngine.Time.time < end) yield return null; }
    yield return new UnityEngine.WaitForSeconds(%s);"""
END_LOST = """    { float end = UnityEngine.Time.time + 12f; while (!Lost() && UnityEngine.Time.time < end) yield return null; }
    Mark("lost");
    yield return new UnityEngine.WaitForSeconds(%s);"""

CLUTCH = START + f"""    yield return Line({arr(L9)}, 0, 9, 0.6f);
    yield return Line({arr(L9)}, 9, 18, 0.8f);
""" + END_WON % "3.5f"

TRAP_WRONG = START + f"""    yield return Line({arr(L18_SOL)}, 0, 9, 0.6f);
    Mark("hook");
    yield return new UnityEngine.WaitForSeconds(1.8f);
    yield return Line({arr(L18_LOSS)}, 0, 5, 0.7f);
""" + END_LOST % "2.5f"

TRAP_RIGHT = START + f"""    yield return Line({arr(L18_SOL)}, 0, 9, 0.6f);
    Mark("hook");
    yield return new UnityEngine.WaitForSeconds(1.8f);
    yield return Line({arr(L18_SOL)}, 9, {len(L18_SOL)}, 0.55f);
""" + END_WON % "3.5f"

def solve(pace, tail):
    return START + f"    yield return Solve(0, 999, {pace}f);\n" + END_WON % f"{tail}f"

# Unload at a calm pace: one thing moving at a time. The first moves go quickly (they are cut); from the "calm" mark
# each move waits for the crane, and a move that sends a truck off waits for it to leave and the next one to pull in.
CALM_UNLOAD = START + """    var sol = Dockside.Core.Solver.Solve(S().Level).solution.ToArray();
    yield return Line(sol, 0, 12, 0.6f);
    yield return new UnityEngine.WaitForSeconds(2.6f);
    Mark("calm");
    for (int i = 12; i < sol.Length; i++)
    {
        int dep = S().ShipsDeparted;
        yield return Line(sol, i, i + 1, 1.2f);
        if (S().ShipsDeparted > dep) yield return new UnityEngine.WaitForSeconds(1.5f);
    }
""" + END_WON % "4f"

TV = START +"""    var sol = Dockside.Core.Solver.Solve(S().Level).solution.ToArray();
    yield return Line(sol, 0, sol.Length, 1.1f, true);
""" + END_WON % "3f"

# name: (mode, level, sky phase, tv, menu, max seconds, plan, orientations)   sky: 0 morning .. 4 night
CLIPS = {
    "clutch_sg_sunset": (0, 9, 3, 0, 0, 40, CLUTCH, "p"),
    "trap_mum_wrong":   (0, 18, 2, 0, 0, 30, TRAP_WRONG, "p"),
    "trap_mum_right":   (0, 18, 2, 0, 0, 40, TRAP_RIGHT, "p"),
    "unload_night_34":  (1, 34, 4, 0, 0, 45, solve(0.6, 4), "p"),
    "unload_calm_34":   (1, 34, 4, 0, 0, 90, CALM_UNLOAD, "p"),
    # The same Hong Kong level at each time of day: identical moves, so the frames line up for a dissolve.
    **{f"hk_phase{p}": (0, 3, p, 0, 0, 14, solve(0.8, 1), "p") for p in range(5)},
    "tour_sg_sunset":   (0, 7, 3, 0, 0, 22, solve(0.7, 1), "p"),
    "tour_dxb_midday":  (0, 12, 1, 0, 0, 22, solve(0.7, 1), "p"),
    "tour_ams_morning": (0, 22, 0, 0, 0, 22, solve(0.7, 1), "p"),
    "tour_tyo_sunset":  (0, 62, 3, 0, 0, 22, solve(0.7, 1), "p"),
    "tour_ven_night":   (0, 87, 4, 0, 0, 30, solve(0.7, 3), "p"),
    "tv_remote_night":  (0, 7, 4, 1, 0, 45, TV, "l"),
}

if __name__ == "__main__":
    rec.CLIPS = CLIPS
    out_root, names = sys.argv[1], sys.argv[2:]
    if names == ["all"]: names = list(CLIPS)
    for n in names:
        for orient in CLIPS[n][7]:
            rec.record(out_root, n, orient)
    rec.unity("command", "editor.playmode", "stop")
