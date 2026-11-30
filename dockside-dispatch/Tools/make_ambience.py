"""
Harbour ambience for Dockside Dispatch, synthesised from scratch (no samples, nothing licensed):

    python Tools/make_ambience.py   ->  DocksideDispatch/Assets/_Game/Resources/Ambience/*.ogg

- amb_load.ogg    Load mode: calm ocean waves and a light wind, small birds chirping in time with the waves.
- amb_unload.ogg  Unload mode: ocean waves and the calm hum of the city behind the dock road.
  Both are seamless 64 s stereo loops: eight waves, each built from a surge, a soft break and a fizzing wash.
- amb_shiphorn.ogg, amb_truckhorn.ogg, amb_carhorn.ogg  Occasional horns, played now and then by the game (Ambience.cs),
  far off (filtered and with a little room), so they never repeat on a fixed beat.

The game streams the loops (Vorbis, 32 kHz) and plays them under the sound effects.
"""
import os
import subprocess

import imageio_ffmpeg
import numpy as np
from scipy import signal
from scipy.io import wavfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "DocksideDispatch", "Assets", "_Game", "Resources", "Ambience")
SR = 32000
LOOP = 64.0          # seconds; 8 waves of 8 s on average
TAIL = 4.0           # extra seconds synthesised and cross-faded back into the start, so the loop has no seam
rng = np.random.default_rng(11)


def noise(seconds, channels=2, common=0.65):
    """Stereo noise, partly shared between the channels so the sound is wide but not hollow."""
    n = int(SR * seconds)
    c = rng.standard_normal(n)
    return np.stack([common * c + (1 - common) * rng.standard_normal(n) for _ in range(channels)], axis=1)


def band(x, lo, hi, order=3):
    sos = signal.butter(order, [lo, hi], btype="bandpass", fs=SR, output="sos")
    return signal.sosfiltfilt(sos, x, axis=0)


def lowpass(x, f, order=3):
    sos = signal.butter(order, f, btype="lowpass", fs=SR, output="sos")
    return signal.sosfiltfilt(sos, x, axis=0)


def brown(seconds):
    """Brown-ish noise (a deep rumble), stereo."""
    x = np.cumsum(noise(seconds, common=0.8), axis=0)
    x = signal.sosfiltfilt(signal.butter(1, 20, btype="highpass", fs=SR, output="sos"), x, axis=0)
    return x / (np.abs(x).max() + 1e-9)


def smooth_random(seconds, rate_hz, lo=0.0, hi=1.0):
    """A slowly wandering control signal between lo and hi."""
    n = int(SR * seconds)
    k = max(4, int(seconds * rate_hz) + 4)
    pts = rng.uniform(lo, hi, k)
    return np.interp(np.linspace(0, k - 3, n), np.arange(k), pts)


def bump(t, start, rise, fall):
    """0 before start, a smooth rise over `rise` s, then an exponential-ish fall over `fall` s."""
    x = t - start
    up = np.clip(x / rise, 0, 1)
    up = 0.5 - 0.5 * np.cos(np.pi * up)
    down = np.where(x > rise, np.exp(-(x - rise) / fall), 1.0)
    return np.where(x < 0, 0.0, up * down)


def wave_times():
    """Eight wave starts over the loop, 7-9 s apart, adding up to exactly LOOP."""
    gaps = rng.uniform(7.0, 9.0, 8)
    gaps *= LOOP / gaps.sum()
    return np.concatenate([[0.6], 0.6 + np.cumsum(gaps)[:-1]]), gaps


def waves(level=1.0, distance=0.0):
    """The sea: a constant distant surf, plus eight waves (surge, break, wash). distance 0 = near, 1 = further off."""
    total = LOOP + TAIL
    t = np.arange(int(SR * total)) / SR
    low = band(noise(total), 60, 420)
    mid = band(noise(total), 300, 1600)
    high = band(noise(total), 1600, 7000 - 2500 * distance)
    # Bubbly fizz in the wash: fast random flicker on the high band.
    fizz = 0.6 + 0.4 * lowpass(rng.standard_normal(len(t)), 18)[:, None] / 0.25
    starts, gaps = wave_times()
    e_low = np.zeros_like(t); e_mid = np.zeros_like(t); e_high = np.zeros_like(t)
    for s, g in zip(np.concatenate([starts, starts + LOOP]), np.concatenate([gaps, gaps])):
        size = rng.uniform(0.75, 1.1)
        e_low += size * bump(t, s, 2.6, 2.4)
        e_mid += size * bump(t, s + 1.2, 1.8, 1.6)
        e_high += size * bump(t, s + 2.4, 0.5, 2.6 + 0.6 * rng.random())
    surf = 0.25   # never silent: the surf further along the shore
    x = (low * (surf + 0.9 * e_low)[:, None] * 0.9
         + mid * (surf * 0.6 + 0.8 * e_mid)[:, None] * 0.6
         + high * (surf * 0.4 + 0.7 * e_high)[:, None] * np.clip(fizz, 0.2, 1.4) * (0.45 - 0.2 * distance))
    if distance > 0: x = lowpass(x, 6000 - 3500 * distance)
    return x * level, starts


def wind(level=1.0):
    total = LOOP + TAIL
    x = band(brown(total) + 0.15 * noise(total), 150, 900)
    gust = smooth_random(total, 0.12, 0.35, 1.0)[:, None]
    # A faint whistle: a narrow band drifting slowly.
    whistle = band(noise(total, common=0.9), 700, 760, order=2) * smooth_random(total, 0.05, 0.0, 1.0)[:, None] * 0.25
    return (x * gust + whistle) * level


def chirp(f0, f1, dur, vib=0.0):
    n = int(SR * dur)
    f = np.geomspace(f0, f1, n) * (1 + vib * np.sin(2 * np.pi * 30 * np.arange(n) / SR))
    env = np.sin(np.pi * np.linspace(0, 1, n)) ** 1.5
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * env


def birdsong(starts, level=1.0):
    """Small birds in the dune grass: a short phrase in the lull after most waves, once the wash has run back (in step
    with the sea, and where the foam's hiss doesn't cover them)."""
    total = LOOP + TAIL
    out = np.zeros((int(SR * total), 2))
    for i, s in enumerate(np.concatenate([starts, starts + LOOP])):
        if rng.random() < 0.15: continue   # now and then a wave passes without them
        t0 = s + rng.uniform(5.4, 6.6)    # the lull before the next wave
        pan = rng.uniform(0.15, 0.85)
        base = rng.uniform(2600, 3800)
        for k in range(rng.integers(2, 6)):
            c = chirp(base * rng.uniform(0.9, 1.1), base * rng.uniform(1.25, 1.6), rng.uniform(0.05, 0.11), 0.02)
            if rng.random() < 0.3: c = np.concatenate([c, chirp(base * 1.5, base * 1.1, 0.06)])
            i0 = int(SR * (t0 + k * rng.uniform(0.11, 0.2)))
            if i0 + len(c) >= len(out): break
            amp = rng.uniform(0.5, 1.0)
            out[i0:i0 + len(c), 0] += c * amp * (1 - pan)
            out[i0:i0 + len(c), 1] += c * amp * pan
    return out * level


def city(level=1.0):
    """The town behind the dock road, far off and calm: a traffic rumble, a broad hum, and a slow swell of activity."""
    total = LOOP + TAIL
    rumble = lowpass(brown(total), 220)
    hum = band(noise(total, common=0.5), 250, 1800, order=2)
    swell = smooth_random(total, 0.08, 0.55, 1.0)[:, None]
    passing = smooth_random(total, 0.25, 0.0, 1.0)[:, None] ** 3   # now and then a car goes by a little nearer
    whoosh = band(noise(total), 300, 2500) * passing
    return (rumble * 0.9 + hum * 0.18 * swell + whoosh * 0.12) * level


def seamless(x):
    """Cross-fades the extra tail into the start (equal power), leaving exactly LOOP seconds."""
    n, m = int(SR * LOOP), int(SR * TAIL)
    a = np.linspace(0, 1, m)[:, None]
    y = x[:n].copy()
    y[:m] = x[:m] * np.sin(a * np.pi / 2) + x[n:n + m] * np.cos(a * np.pi / 2)
    return y


def room(x, seconds=1.4, wet=0.35):
    """A little distance: a short decaying-noise reverb."""
    n = int(SR * seconds)
    ir = rng.standard_normal(n) * np.exp(-np.linspace(0, 6, n))
    ir /= np.sqrt((ir ** 2).sum())
    y = np.stack([signal.fftconvolve(x[:, c], ir)[: len(x)] for c in range(x.shape[1])], axis=1)
    return x * (1 - wet) + y * wet


def horn(freqs, dur, attack=0.25, release=0.8, far=1500, pan=0.5, reverb=2.2):
    """A horn: a few reedy partials, filtered for distance, with a long room tail."""
    total = dur + reverb + 0.3
    t = np.arange(int(SR * total)) / SR
    env = np.clip(t / attack, 0, 1) * np.where(t > dur, np.exp(-(t - dur) / (release / 4)), 1.0)
    tone = sum(np.sign(np.sin(2 * np.pi * f * t)) * 0.3 + np.sin(2 * np.pi * f * t) for f in freqs)
    tone *= env * (1 + 0.01 * np.sin(2 * np.pi * 5 * t))
    tone = lowpass(tone, far)
    x = np.stack([tone * (1 - pan), tone * pan], axis=1)
    return room(x, reverb, 0.45)


def beeps(freqs, pattern, far=1800, pan=0.5):
    """A car's horn: short presses (start, length) of a two-tone horn, far off."""
    end = max(s + d for s, d in pattern) + 1.6
    t = np.arange(int(SR * end)) / SR
    env = np.zeros_like(t)
    for s, d in pattern:
        env += np.clip((t - s) / 0.02, 0, 1) * np.clip((s + d - t) / 0.04, 0, 1)
    tone = sum(np.sign(np.sin(2 * np.pi * f * t)) for f in freqs) * env
    tone = lowpass(tone, far)
    return room(np.stack([tone * (1 - pan), tone * pan], axis=1), 1.2, 0.4)


def save(name, x, lufs=-20.0):
    """Normalise the loudness (roughly, by RMS) and write an OGG via ffmpeg."""
    rms = np.sqrt((x ** 2).mean())
    gain = 10 ** ((lufs + 3.0) / 20) / (rms + 1e-9)
    x = x * gain
    peak = np.abs(x).max()
    if peak > 0.89: x *= 0.89 / peak
    os.makedirs(OUT, exist_ok=True)
    wav = os.path.join(OUT, name + ".tmp.wav")
    wavfile.write(wav, SR, (x * 32767).astype(np.int16))
    ogg = os.path.join(OUT, name + ".ogg")
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-hide_banner", "-loglevel", "error", "-y", "-i", wav,
                    "-c:a", "libvorbis", "-q:a", "5", ogg], check=True)
    os.remove(wav)
    print(f"{name}: {len(x) / SR:.1f} s, {os.path.getsize(ogg) / 1024:.0f} KB")


def main():
    sea, starts = waves(1.0)
    load = sea + wind(0.35) + birdsong(starts, 0.24)
    save("amb_load", seamless(load))

    sea2, _ = waves(0.9, distance=0.35)
    unload = sea2 + city(0.5) + wind(0.12)
    save("amb_unload", seamless(unload), lufs=-21.0)

    # Horns, far off: a ship's deep horn, a truck's air horn, a car's double toot.
    save("amb_shiphorn", horn((92, 138, 184), 2.4, far=900, pan=0.35, reverb=2.6), lufs=-24.0)
    save("amb_truckhorn", horn((311, 392), 0.9, attack=0.05, release=0.3, far=1600, pan=0.7, reverb=1.6), lufs=-27.0)
    save("amb_carhorn", beeps((415, 523), [(0.0, 0.16), (0.28, 0.22)], far=2000, pan=0.6), lufs=-28.0)


if __name__ == "__main__":
    main()
