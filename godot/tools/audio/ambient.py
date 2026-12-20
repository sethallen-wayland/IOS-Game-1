"""Meridian's ambient loops, rendered from code (see synth.py): one per kind of land and one bed per world mood.
Each is a seamless 64-second stereo loop, written as Ogg Vorbis into godot/game/audio/ambient/.
Run: python3 ambient.py [name ...]"""
import os
import subprocess
import sys
import tempfile
import zlib
import numpy as np
from scipy.io import wavfile
from synth import *

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "audio", "ambient")
LEN = 64.0
XF = 4.0


def lfo_noise(n, rng, rate=0.1):
    """A smooth random curve, 0..1, changing about `rate` times a second."""
    k = max(4, int(n / SR * rate) + 3)
    pts = rng.random(k)
    x = np.interp(np.linspace(0, k - 3, n), np.arange(k), pts)
    return x


def place(buf, x, at, p, dist, rng, room=0.0):
    """Puts a mono call into the stereo buffer at time `at` (s), pan p, distance 0 (near) .. 1 (far)."""
    x = lp(x, 9000 - 6000 * dist) * (1 - 0.75 * dist)
    mix_into(buf, pan(x, p), N(at))


def wind_layer(n, rng, lo=120, hi=900, gust=0.12):
    out = np.zeros((2, n))
    for c in range(2):
        b = brown(n, rng) * 0.6 + pink(n, rng) * 0.4
        bands = [(lo, lo * 2.2), (lo * 2, hi), (hi * 0.8, hi * 3)]
        y = np.zeros(n)
        for k, (a, z) in enumerate(bands):
            g = 0.25 + lfo_noise(n, rng, gust) ** 2 * (1.4 - 0.3 * k)
            y += bp(b, a, z) * g
        out[c] = y
    # some cross-feed so the two sides are related
    m = out.mean(axis=0)
    return out * 0.6 + m * 0.4


def bird_trill(rng, f0=None):
    f0 = f0 or rng.uniform(3500, 5500)
    k = rng.integers(6, 16)
    syl = rng.uniform(0.04, 0.07)
    gap = rng.uniform(0.015, 0.04)
    up = rng.random() < 0.5
    out = []
    for i in range(k):
        n = N(syl)
        t = np.linspace(0, 1, n)
        f = f0 * (1 + (0.35 if up else -0.35) * t) * (1 - 0.01 * i)
        e = np.sin(np.pi * t) ** 2
        out.append(np.sin(phase(f, n)) * e)
        out.append(np.zeros(N(gap)))
    return np.concatenate(out)


def bird_whistle(rng):
    notes = rng.integers(2, 5)
    base = rng.uniform(1800, 3200)
    out = []
    for i in range(notes):
        d = rng.uniform(0.12, 0.35)
        n = N(d)
        t = np.linspace(0, 1, n)
        a = base * rng.choice([1, 1.12, 1.25, 0.89, 1.33])
        b = a * rng.uniform(0.85, 1.2)
        f = a + (b - a) * t
        e = np.sin(np.pi * t) ** 1.2
        out.append(np.sin(phase(f * (1 + 0.01 * np.sin(2 * np.pi * 25 * t * d)), n)) * e)
        out.append(np.zeros(N(rng.uniform(0.04, 0.12))))
    return np.concatenate(out)


def dove(rng):
    base = rng.uniform(420, 520)
    out = []
    for d, r in [(0.35, 1.0), (0.5, 1.08), (0.3, 0.92), (0.3, 0.92)]:
        n = N(d)
        t = np.linspace(0, 1, n)
        f = base * r * (1 + 0.04 * np.sin(np.pi * t))
        e = np.sin(np.pi * t) ** 0.8
        x = np.sin(phase(f, n)) + 0.15 * np.sin(2 * phase(f, n))
        out.append(x * e)
        out.append(np.zeros(N(0.12)))
    return np.concatenate(out)


def crow(rng):
    out = []
    for i in range(rng.integers(2, 5)):
        d = rng.uniform(0.25, 0.4)
        n = N(d)
        t = np.linspace(0, 1, n)
        f = rng.uniform(480, 620) * (1 - 0.15 * t)
        rough = 1 + 0.6 * np.sin(phase(rng.uniform(55, 80), n))
        x = np.zeros(n)
        ph = phase(f, n)
        for k in range(1, 18):
            x += np.sin(k * ph) / k ** 0.8
        x *= rough
        y = reson(x, 1300, 4) + reson(x, 1900, 5) * 0.7 + reson(x, 700, 3) * 0.4
        e = np.sin(np.pi * np.clip(t * 1.2, 0, 1)) ** 0.6
        out.append(y * e)
        out.append(np.zeros(N(rng.uniform(0.18, 0.35))))
    x = np.concatenate(out)
    return x / (np.max(np.abs(x)) + 1e-9)


def cricket(rng, f=None, dur=LEN):
    """One cricket's whole part: chirps (3-4 pulses) at a steady rate, with rests."""
    f = f or rng.uniform(3800, 5200)
    n = N(dur)
    t = secs(n)
    rate = rng.uniform(1.2, 2.4)
    pulses = rng.integers(3, 5)
    pr = rng.uniform(28, 40)
    ph = (t * rate) % 1.0
    inchirp = ph < pulses / pr * rate
    pul = (np.sin(2 * np.pi * pr * t) > 0.2) * inchirp
    gate = lp(pul.astype(float), 300)
    # rests: some stretches of silence
    on = (lfo_noise(n, rng, 0.07) > 0.35).astype(float)
    on = lp(on, 2)
    return np.sin(phase(f, n)) * gate * on


def frog(rng):
    d = rng.uniform(0.25, 0.5)
    n = N(d)
    t = np.linspace(0, 1, n)
    rate = rng.uniform(14, 26)
    p = (np.sin(phase(rate, n)) > 0.6).astype(float)
    src = lp(p, 2000) * (1 + white(n, rng) * 0.3)
    f1 = rng.uniform(300, 520)
    x = reson(src, f1, 6) + reson(src, f1 * 2.6, 8) * 0.5
    x *= np.sin(np.pi * t) ** 0.5
    return x / (np.max(np.abs(x)) + 1e-9)


def peeper(rng):
    n = N(0.12)
    t = np.linspace(0, 1, n)
    f = rng.uniform(2400, 3000) * (1 + 0.15 * t)
    return np.sin(phase(f, n)) * np.sin(np.pi * t)


def owl(rng):
    out = []
    base = rng.uniform(340, 420)
    for d, r, g in [(0.35, 1.0, 1), (0.12, 1.0, 0), (0.25, 0.96, 0.8), (0.2, 1, 0), (0.5, 0.94, 1.0)]:
        n = N(d)
        t = np.linspace(0, 1, n)
        x = np.sin(phase(base * r * (1 - 0.03 * t), n)) * np.sin(np.pi * t) ** 0.7 * g
        out.append(x)
    return np.concatenate(out)


def cicada(n, rng):
    t = secs(n)
    car = bp(white(n, rng), 4500, 7500)
    am = 0.5 + 0.5 * np.sin(2 * np.pi * rng.uniform(150, 250) * t)
    swell = lfo_noise(n, rng, 0.06) ** 3
    return car * am * swell


def scatter(buf, rng, make, per_min, spread=(0, 1), dist=(0.2, 0.9)):
    count = int(per_min * LEN / 60)
    for _ in range(count):
        x = make(rng)
        at = rng.uniform(0, LEN - len(x) / SR - XF)
        place(buf, x, at, rng.uniform(-0.9, 0.9), rng.uniform(*dist), rng)


# ---------- the layers ----------
def amb_wind(rng):
    n = N(LEN)
    return wind_layer(n, rng, 100, 700, 0.1)


def amb_highwind(rng):
    n = N(LEN)
    w = wind_layer(n, rng, 160, 1200, 0.14)
    # a cold whistle: a narrow drifting band of noise
    wh = np.zeros((2, n))
    for c in range(2):
        src = pink(n, rng)
        f = 650 + 350 * lfo_noise(n, rng, 0.06)
        blk = N(0.25)
        y = np.zeros(n)
        for s0 in range(0, n, blk):
            e = min(n, s0 + blk)
            lo = max(0, s0 - 4096)
            seg = reson(src[lo:e], f[s0], 35)
            y[s0:e] = seg[s0 - lo:]
        wh[c] = y * (lfo_noise(n, rng, 0.07) ** 2)
    return w + wh * 0.5


def amb_sea(rng):
    n = N(LEN)
    out = np.zeros((2, n))
    t = secs(n)
    at = 0.0
    while at < LEN:
        per = rng.uniform(6.5, 10)
        for c in range(2):
            dn = N(per + 3)
            tt = secs(dn)
            rise = np.clip(tt / (per * 0.55), 0, 1) ** 2
            fall = np.exp(-np.clip(tt - per * 0.55, 0, None) / 1.6)
            env = rise * fall
            body = lp(brown(dn, rng), 500) * env * 1.0
            wash = bp(white(dn, rng), 1200, 7000) * np.exp(-np.clip(tt - per * 0.55 - 0.2, 0, None) / 1.0) * (tt > per * 0.5) * 0.25
            fizz = hp(white(dn, rng), 4000) * (rng.random(dn) > 0.97) * np.exp(-np.clip(tt - per * 0.6, 0, None) / 2.0) * (tt > per * 0.55) * 0.3
            seg = body + wash + fizz
            s0 = N(at + (0.15 if c else 0))
            m = min(dn, n - s0)
            if m > 0: out[c, s0:s0 + m] += seg[:m]
        at += per
    # the end runs into the start (the loop is made below); keep a constant low surf under it
    under = np.vstack([lp(brown(n, rng), 300), lp(brown(n, rng), 300)]) * 0.3
    return out + under


def amb_forest(rng):
    n = N(LEN)
    rustle = np.vstack([bp(pink(n, rng), 1500, 7000) * (0.3 + lfo_noise(n, rng, 0.15) ** 2) for _ in range(2)]) * 0.35
    base = wind_layer(n, rng, 120, 600, 0.08) * 0.35
    out = rustle + base
    birds = np.zeros((2, n))
    scatter(birds, rng, bird_trill, 14)
    scatter(birds, rng, bird_whistle, 12)
    scatter(birds, rng, dove, 3, dist=(0.5, 0.9))
    return out + birds * 1.6


def amb_jungle(rng):
    n = N(LEN)
    out = np.vstack([cicada(n, rng), cicada(n, rng)]) * 0.5
    out += np.vstack([bp(pink(n, rng), 800, 6000) for _ in range(2)]) * 0.12
    calls = np.zeros((2, n))

    def hoot(rng):
        d = rng.uniform(0.5, 0.9)
        k = N(d)
        tt = np.linspace(0, 1, k)
        f = rng.uniform(700, 1100) * (1 + 0.6 * tt - 0.7 * tt ** 2)
        return np.sin(phase(f, k)) * np.sin(np.pi * tt) ** 1.5

    def kek(rng):
        out = []
        for _ in range(rng.integers(4, 9)):
            k = N(0.07)
            tt = np.linspace(0, 1, k)
            ph = phase(rng.uniform(1300, 1700), k)
            x = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.3 * np.sin(3 * ph)) * np.sin(np.pi * tt)
            out.append(x); out.append(np.zeros(N(0.06)))
        return np.concatenate(out)

    scatter(calls, rng, hoot, 8)
    scatter(calls, rng, kek, 6)
    scatter(calls, rng, bird_trill, 10)
    return out + calls * 1.4


def amb_marsh(rng):
    n = N(LEN)
    out = np.vstack([bp(pink(n, rng), 300, 3000) * 0.08 for _ in range(2)])
    frogs = np.zeros((2, n))
    # a few frogs that call again and again from one place
    for _ in range(4):
        p = rng.uniform(-0.8, 0.8); dist = rng.uniform(0.1, 0.8)
        at = rng.uniform(0, 3)
        gap = rng.uniform(0.7, 2.0)
        while at < LEN - XF - 1:
            if rng.random() < 0.75: place(frogs, frog(rng), at, p, dist, rng)
            at += gap * rng.uniform(0.8, 1.3)
            if rng.random() < 0.08: at += rng.uniform(3, 8)
    for _ in range(int(LEN * 1.2)):
        place(frogs, peeper(rng) * 0.4, rng.uniform(0, LEN - XF - 1), rng.uniform(-1, 1), rng.uniform(0.4, 1), rng)
    bugs = np.vstack([cricket(rng, rng.uniform(5500, 7000)) for _ in range(2)]) * 0.08
    return out + frogs + bugs


def amb_fields(rng):
    n = N(LEN)
    breeze = wind_layer(n, rng, 150, 900, 0.08) * 0.45
    grass = np.vstack([bp(pink(n, rng), 2500, 9000) * (0.2 + lfo_noise(n, rng, 0.12) ** 2) for _ in range(2)]) * 0.18
    hoppers = np.zeros((2, n))
    for _ in range(3):
        c = cricket(rng, rng.uniform(6000, 8000)) * 0.06
        hoppers += pan(c, rng.uniform(-0.8, 0.8))
    birds = np.zeros((2, n))

    def lark(rng):
        return np.concatenate([bird_trill(rng, rng.uniform(3000, 4500)), bird_whistle(rng)])

    scatter(birds, rng, lark, 7, dist=(0.5, 0.95))
    return breeze + grass + hoppers + birds * 1.2


def bed_grim(rng):
    n = N(LEN)
    howl = wind_layer(n, rng, 60, 400, 0.06) * 0.9
    crows = np.zeros((2, n))
    scatter(crows, rng, crow, 4, dist=(0.3, 0.9))
    # a far-off bell now and then
    for at in [rng.uniform(8, 20), rng.uniform(36, 50)]:
        b = lp(bell(rng.uniform(110, 140), 6.0, rng, 3.0, 0.4), 1500) * 0.15
        place(crows, b, at, rng.uniform(-0.5, 0.5), 0.8, rng)
    return howl + reverb(crows, rng, 2.5, 0.35)[:, :n]


def bed_dusk(rng):
    n = N(LEN)
    out = np.zeros((2, n))
    for _ in range(6):
        c = cricket(rng) * rng.uniform(0.04, 0.12)
        out += pan(c, rng.uniform(-0.9, 0.9))
    scatter(out, rng, owl, 2.5, dist=(0.4, 0.9))
    out += wind_layer(n, rng, 80, 400, 0.05) * 0.2
    return out


def bed_blighted(rng):
    n = N(LEN)
    t = secs(n)
    drone = np.zeros(n)
    for f, g in [(55, 1.0), (58.27, 0.8), (82.4, 0.4), (116.5, 0.25), (164.8, 0.12)]:
        drone += np.sin(phase(f * (1 + 0.003 * np.sin(2 * np.pi * 0.05 * t)), n)) * g
    drone = drone * (0.6 + 0.4 * lfo_noise(n, rng, 0.05))
    breath = np.vstack([bp(pink(n, rng), 300, 2500) * lfo_noise(n, rng, 0.2) ** 4 for _ in range(2)]) * 0.5
    groans = np.zeros((2, n))

    def groan(rng):
        d = rng.uniform(2, 4)
        k = N(d)
        tt = np.linspace(0, 1, k)
        src = saw(rng.uniform(70, 110), k, 1 - 0.2 * tt, 30)
        y = reson(src, 600 + 300 * rng.random(), 6) * np.sin(np.pi * tt) ** 2
        return y / (np.max(np.abs(y)) + 1e-9)

    scatter(groans, rng, groan, 4, dist=(0.5, 0.95))
    out = np.vstack([drone, drone]) * 0.5 + breath + groans * 0.4
    return reverb(out, rng, 3.0, 0.3)[:, :n]


LAYERS = {
    "wind": amb_wind, "highwind": amb_highwind, "sea": amb_sea, "forest": amb_forest, "jungle": amb_jungle,
    "marsh": amb_marsh, "fields": amb_fields, "grim": bed_grim, "dusk": bed_dusk, "blighted": bed_blighted,
}
TARGET = -24.0


def write_ogg(path, y, q=4):
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tmp:
        wavfile.write(tmp.name, SR, (np.clip(y.T, -1, 1) * 32767).astype(np.int16))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", tmp.name, "-c:a", "libvorbis", "-q:a", str(q), path], check=True)
    os.unlink(tmp.name)


def main(names):
    os.makedirs(OUT, exist_ok=True)
    for name in names or LAYERS:
        rng = np.random.default_rng(zlib.crc32(name.encode()))
        x = LAYERS[name](rng)
        x = x[:, : N(LEN)]
        x = seamless(x, XF)
        x = hp(x, 30)
        y = gain_to_rms(x, TARGET, 0.9)
        path = os.path.join(OUT, f"{name}.ogg")
        write_ogg(path, y)
        print(f"{path}: {y.shape[1] / SR:.1f}s rms {rms_db(y):.1f} dB peak {20 * np.log10(np.max(np.abs(y))):.1f} dB")


if __name__ == "__main__":
    main(sys.argv[1:])
