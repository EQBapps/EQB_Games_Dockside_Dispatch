"""
Sound effects for Knot Loose, synthesised from scratch (no samples, nothing licensed), as for Dockside.

    python Tools/make_sfx.py   ->  KnotLoose/Assets/_Game/Resources/Audio/*.wav  (44.1 kHz, 16-bit mono)

GDD "Audio": rope swish (its pitch is raised in game for each rope freed), pop, twang + boing for a blocked pull,
ship's horn + jingle for a cleared board, and short UI sounds. Placeholders until the audio pass (PLAN.md, M7).
"""
import os
import wave

import numpy as np

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "KnotLoose", "Assets", "_Game", "Resources", "Audio")
SR = 44100
rng = np.random.default_rng(7)


def t(seconds):
    return np.arange(int(SR * seconds)) / SR


def env(n, attack=0.005, release=0.1, curve=3.0):
    """Attack then exponential-ish decay over n samples."""
    x = np.linspace(0, 1, n)
    a = np.clip(x * (n / SR) / max(attack, 1e-4), 0, 1)
    d = (1 - x) ** curve
    return a * d


def sine(freq, dur, phase=0.0):
    tt = t(dur)
    f = np.broadcast_to(freq, tt.shape) if np.ndim(freq) else np.full(tt.shape, freq)
    return np.sin(2 * np.pi * np.cumsum(f) / SR + phase)


def bandpass_noise(dur, f_from, f_to, q=4.0):
    """White noise through a resonant band-pass whose centre sweeps from f_from to f_to (a 'swish')."""
    n = int(SR * dur)
    noise = rng.standard_normal(n)
    out = np.zeros(n)
    y1 = y2 = 0.0
    for i in range(n):
        f = f_from * (f_to / f_from) ** (i / n)
        w = 2 * np.pi * f / SR
        alpha = np.sin(w) / (2 * q)
        b0, a1, a2 = alpha, -2 * np.cos(w), 1 - alpha
        a0 = 1 + alpha
        y = (b0 * noise[i] - a1 * y1 - a2 * y2) / a0
        y2, y1 = y1, y
        out[i] = y
    return out / (np.max(np.abs(out)) + 1e-9)


def pluck(freq, dur, damping=0.996):
    """Karplus-Strong plucked string (the rope's twang)."""
    n = int(SR * dur)
    period = int(SR / freq)
    buf = rng.uniform(-1, 1, period)
    out = np.zeros(n)
    for i in range(n):
        out[i] = buf[i % period]
        buf[i % period] = damping * 0.5 * (buf[i % period] + buf[(i + 1) % period])
    return out


def mix(*parts):
    n = max(len(p) for p in parts)
    o = np.zeros(n)
    for p in parts:
        o[: len(p)] += p
    return o


def pad(x, before=0.0):
    return np.concatenate([np.zeros(int(SR * before)), x])


def save(name, x, gain=0.8):
    x = x / (np.max(np.abs(x)) + 1e-9) * gain
    # Short fades so nothing clicks.
    f = min(len(x) // 4, int(SR * 0.004))
    x[:f] *= np.linspace(0, 1, f)
    x[-f:] *= np.linspace(1, 0, f)
    data = (x * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def main():
    os.makedirs(OUT, exist_ok=True)

    # Rope swish: a rising band-pass sweep with a soft wooden creak underneath.
    d = 0.32
    swish = bandpass_noise(d, 500, 3200, q=2.5) * env(int(SR * d), 0.04, curve=2.2)
    creak = sine(np.linspace(180, 150, int(SR * 0.12)), 0.12) * env(int(SR * 0.12), 0.01, curve=4) * 0.25
    save("swish", mix(swish, creak), 0.7)

    # Rope leaves the deck: a light pop and a sparkle.
    pop = sine(np.geomspace(900, 300, int(SR * 0.07)), 0.07) * env(int(SR * 0.07), 0.002, curve=3)
    sparkle = mix(*[pad(sine(f, 0.12) * env(int(SR * 0.12), 0.002, curve=4) * 0.3, s)
                    for f, s in ((2637, 0.03), (3136, 0.06), (3951, 0.09))])
    save("pop", mix(pop, sparkle), 0.6)

    # Blocked pull: a tight twang, then a snap-back boing.
    twang = pluck(98, 0.45, 0.994) * env(int(SR * 0.45), 0.001, curve=2)
    boing_f = 220 * (1 + 0.25 * np.sin(2 * np.pi * 9 * t(0.3))) * np.geomspace(1.4, 0.8, int(SR * 0.3))
    boing = sine(boing_f, 0.3) * env(int(SR * 0.3), 0.005, curve=2.5) * 0.6
    save("blocked", mix(twang, pad(boing, 0.08)), 0.75)

    # Board cleared: ship's horn (two low reedy tones) and a short jingle.
    hd = 0.7
    horn = sum(np.sign(sine(f, hd)) * 0.18 + sine(f, hd) * 0.5 for f in (147, 220)) * env(int(SR * hd), 0.06, curve=1.2)
    jingle = mix(*[pad(sine(f, 0.22) * env(int(SR * 0.22), 0.004, curve=3) * 0.5, s)
                   for f, s in ((523, 0.55), (659, 0.66), (784, 0.77), (1047, 0.88))])
    save("win", mix(horn * 0.6, jingle), 0.75)

    # Out of hearts: a gentle falling phrase.
    lose = mix(*[pad(sine(f, 0.3) * env(int(SR * 0.3), 0.01, curve=2.5) * 0.6, s)
                 for f, s in ((523, 0.0), (440, 0.18), (349, 0.36))])
    save("lose", lose, 0.6)

    # UI click.
    save("click", sine(np.geomspace(1800, 1200, int(SR * 0.03)), 0.03) * env(int(SR * 0.03), 0.001, curve=4), 0.5)

    # Snip: two quick metallic clicks.
    snip1 = bandpass_noise(0.05, 5000, 4000, q=8) * env(int(SR * 0.05), 0.001, curve=5)
    save("snip", mix(snip1, pad(snip1, 0.08)), 0.6)

    # Peek: a soft shimmering chime.
    peek = mix(*[sine(f, 0.6) * env(int(SR * 0.6), 0.02, curve=2.5) * a for f, a in ((1319, 0.5), (1976, 0.3), (2637, 0.2))])
    save("peek", peek, 0.5)

    # Mend: two rising notes.
    mend = mix(sine(659, 0.18) * env(int(SR * 0.18), 0.005, curve=2), pad(sine(988, 0.3) * env(int(SR * 0.3), 0.005, curve=2.5), 0.12))
    save("mend", mend, 0.55)

    print("sounds in", OUT)


if __name__ == "__main__":
    main()
