"""
Caps the loudness of Knot Loose's music (team decision, 30 Nov: "max 32 dB, it is a bit loud at times").

    python Tools/level_music.py [--check] [out_dir]

Loudness is measured as a phone plays it: a 2nd-order 350 Hz high-pass (a phone speaker plays little below that; the
same weighting tuned Dockside's ambience to -32 dB) on the mono mix, times the game's Music volume (Music.cs, 0.38).
Every 3-second stretch is held under CEIL_3S (-32 dB) and every 1-second stretch under CEIL_1S. A track that is
mostly quiet but swells (Seto Harbour: typically about -42 dB, swelling to -32) is also held to SWELL dB over its own
median, so it never jumps out at the player. Only loud passages come down; quiet ones are left alone (no boost). The gain moves slowly (it starts falling 1.5 s ahead of a loud passage and
is smoothed over 2 s) so it never pumps, and it wraps round the loop point so each track still loops seamlessly.

Running it again changes nothing that is already under the ceiling. Writes high-quality Ogg (q6) back over
KnotLoose/Assets/_Game/Resources/Music/*.ogg (or into out_dir); Unity compresses them for the build (Vorbis, 32 kHz).
--check only prints the numbers.
"""
import os
import subprocess
import sys

import imageio_ffmpeg
import numpy as np
from scipy.signal import butter, sosfilt

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MUSIC = os.path.join(ROOT, "KnotLoose", "Assets", "_Game", "Resources", "Music")
TRACKS = ["music_seto.ogg", "music_lantern.ogg", "music_kujira.ogg", "music_calm.ogg"]
GAME_VOLUME = 0.38           # Music.Volume
CEIL_3S = -32.0              # dBFS, phone-weighted, as heard in the game
CEIL_1S = -31.0
SWELL = 6.0                  # dB a passage may rise above the track's median 3-second loudness
FF = imageio_ffmpeg.get_ffmpeg_exe()
HOP = 0.05                   # seconds between gain points


def load(path):
    info = subprocess.run([FF, "-nostdin", "-i", path], capture_output=True, text=True).stderr
    sr = int(info.split(" Hz")[0].split(", ")[-1])
    raw = subprocess.run([FF, "-nostdin", "-v", "error", "-i", path, "-ac", "2", "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).astype(np.float64).reshape(-1, 2), sr


def save(path, x, sr):
    data = np.clip(x, -1, 1).astype(np.float32).tobytes()
    subprocess.run([FF, "-nostdin", "-v", "error", "-y", "-f", "f32le", "-ar", str(sr), "-ac", "2", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "6", path], input=data, check=True)


def weighted(x, sr):
    m = x.mean(axis=1)
    # Run the filter over the loop twice so the start already has the end's history (it loops).
    y = sosfilt(butter(2, 350, "highpass", fs=sr, output="sos"), np.concatenate([m, m]))[len(m):]
    return y * GAME_VOLUME


def loudness(w, sr, sec, hop=HOP):
    """Circular RMS (dB) of `sec`-long windows centred every `hop` seconds."""
    n, h = int(sec * sr), int(hop * sr)
    sq = np.concatenate([w, w, w]) ** 2
    c = np.concatenate([[0], np.cumsum(sq)])
    centres = np.arange(0, len(w), h) + len(w)
    a, b = centres - n // 2, centres + n // 2
    return 10 * np.log10(np.maximum((c[b] - c[a]) / n, 1e-24))


def stats(x, sr):
    w = weighted(x, sr)
    l3, l1 = loudness(w, sr, 3), loudness(w, sr, 1)
    return dict(avg=10 * np.log10(np.mean(w ** 2)), max3=l3.max(), max1=l1.max(), quiet=np.percentile(l3, 5))


def circ_smooth(v, k):
    """Circular moving average over k points (applied twice: a soft, symmetric curve)."""
    if k < 2: return v
    for _ in range(2):
        p = np.concatenate([v[-k:], v, v[:k]])
        v = np.convolve(p, np.ones(k) / k, mode="same")[k:-k]
    return v


def circ_min(v, k):
    p = np.concatenate([v[-k:], v, v[:k]])
    return np.array([p[i:i + 2 * k + 1].min() for i in range(len(v))])


def ceilings(x, sr):
    """(3-second ceiling, 1-second ceiling) for a track: -32 / -31, or its median + SWELL if that is lower."""
    med = np.median(loudness(weighted(x, sr), sr, 3))
    c3 = min(CEIL_3S, round(med + SWELL, 1))
    return c3, c3 + (CEIL_1S - CEIL_3S)


def level(x, sr):
    c3, c1 = ceilings(x, sr)
    g_db = np.zeros(int(np.ceil(len(x) / (HOP * sr))))
    for margin in np.arange(0.0, 6.0, 0.25):
        y = apply(x, sr, g_db)
        w = weighted(y, sr)
        l1, l3 = loudness(w, sr, 1), loudness(w, sr, 3)
        if l1.max() <= c1 and l3.max() <= c3: return y, g_db
        over = np.maximum(l1[:len(g_db)] - (c1 - margin), l3[:len(g_db)] - (c3 - margin))
        cut = -np.maximum(over, 0)
        cut = circ_min(cut, int(1.5 / HOP))                     # start coming down 1.5 s ahead, recover 1.5 s after
        g_db = np.minimum(g_db, circ_smooth(cut, int(2.0 / HOP)))
        g_db = np.minimum(circ_smooth(g_db, int(1.0 / HOP)), 0)
    return apply(x, sr, g_db), g_db


def apply(x, sr, g_db):
    t_pts = np.arange(len(g_db)) * HOP * sr
    g = 10 ** (np.interp(np.arange(len(x)), np.concatenate([t_pts, [len(x)]]), np.concatenate([g_db, [g_db[0]]])) / 20)
    return x * g[:, None]


def fmt(s):
    return f"avg {s['avg']:6.1f}  loudest 3 s {s['max3']:6.1f}  loudest 1 s {s['max1']:6.1f}  quietest 5% {s['quiet']:6.1f}"


if __name__ == "__main__":
    args = sys.argv[1:]
    check = "--check" in args
    args = [a for a in args if a != "--check"]
    out = args[0] if args else MUSIC
    os.makedirs(out, exist_ok=True)
    for name in TRACKS:
        x, sr = load(os.path.join(MUSIC, name))
        before = stats(x, sr)
        print(f"{name:18s} now   {fmt(before)}   ceiling {ceilings(x, sr)[0]:.1f}")
        if check: continue
        y, g = level(x, sr)
        after = stats(y, sr)
        print(f"{'':18s} after {fmt(after)}  (cut up to {-g.min():.1f} dB, {np.mean(g < -0.5) * 100:.0f}% of the track)")
        save(os.path.join(out, name), y, sr)
