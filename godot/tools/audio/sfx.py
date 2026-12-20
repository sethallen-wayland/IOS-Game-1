"""Meridian's sound effects, rendered from code (see synth.py). Writes 16-bit stereo WAVs into godot/game/audio/sfx/.
Run: python3 sfx.py [name ...]   (no names: all of them)."""
import os
import sys
import zlib
import numpy as np
from scipy.io import wavfile
from synth import *

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "audio", "sfx")


def room(x, rng, seconds=0.9, wet=0.16, damp=5000):
    return reverb(x, rng, seconds, wet, damp)


def trim(x, floor_db=-62):
    """Cuts the silent tail."""
    a = np.max(np.abs(x), axis=0) if x.ndim == 2 else np.abs(x)
    thr = np.max(a) * 10 ** (floor_db / 20)
    idx = np.where(a > thr)[0]
    end = idx[-1] + N(0.02) if len(idx) else len(a)
    return fade(x[..., :end], 0.0005, 0.03)


def metal(f, dur, rng, decay=0.3, ratios=(1, 2.76, 5.40, 8.93, 13.3), amps=(1, 0.7, 0.45, 0.3, 0.15)):
    n = N(dur)
    decs = [decay / (1 + 0.35 * k) for k in range(len(ratios))]
    x = additive(f, n, list(amps), list(ratios), decs, rng, detune=0.01)
    x = fade(x, 0.0005, dur * 0.4)
    return x / (np.max(np.abs(x)) + 1e-9)


def knock(f, rng, dur=0.12, decay=0.035, q=6):
    n = N(dur)
    ex = white(n, rng) * expdecay(n, 0.004, 0.0005)
    x = reson(ex, f, q) + reson(ex, f * 2.3, q * 1.4) * 0.4
    x += np.sin(phase(f, n)) * expdecay(n, decay, 0.001) * 0.6
    return x / (np.max(np.abs(x)) + 1e-9)


def whoosh(dur, rng, lo=300, hi=2500, peak_at=0.5, down=True):
    n = N(dur)
    t = secs(n) / dur
    env = np.exp(-((t - peak_at) ** 2) / 0.03)
    nz = white(n, rng)
    a = bp(nz, lo, hi)
    b = bp(nz, lo * 0.5, hi * 0.5)
    w = t if down else 1 - t
    x = (a * (1 - w) + b * w) * env
    return x / (np.max(np.abs(x)) + 1e-9)


def step(rng, soft=1.0):
    n = N(0.18)
    nz = white(n, rng)
    crunch = bp(nz, 1500, 5500) * expdecay(n, 0.03, 0.002) * 0.35
    body = lp(nz, 900) * expdecay(n, 0.05, 0.004) * 1.0
    thump = np.sin(phase(70 + 30 * rng.random(), n)) * expdecay(n, 0.06, 0.002) * 0.8
    x = (crunch + body + thump) * soft
    return x / (np.max(np.abs(x)) + 1e-9)


def jingle(rng, k=4):
    n = N(0.35)
    x = np.zeros(n)
    for _ in range(k):
        at = int(rng.uniform(0, 0.12) * SR)
        m = metal(rng.uniform(2800, 5200), 0.2, rng, 0.06)
        x[at:at + len(m)] += m[: n - at] * rng.uniform(0.3, 1)
    return x / (np.max(np.abs(x)) + 1e-9)


def creak(dur, rng, rate=(35, 70), f=(650, 1300)):
    """Stick-slip creak of wood: a stuttering pulse train through two wood resonances."""
    n = N(dur)
    r = np.interp(np.linspace(0, 1, n), [0, 0.3, 0.7, 1], [rate[0], rate[1], rate[1] * 0.8, rate[0]])
    r *= 1 + 0.15 * lp(white(n, rng), 8)
    ph = np.cumsum(r) / SR
    pulses = np.diff(np.floor(ph), prepend=0) * rng.uniform(0.4, 1, n)
    x = reson(pulses, f[0], 8) + reson(pulses, f[1], 10) * 0.6 + reson(pulses, 2400, 6) * 0.2
    x *= np.sin(np.linspace(0, np.pi, n)) ** 0.7
    return x / (np.max(np.abs(x)) + 1e-9)


# ---------- the effects ----------
def ui_click(rng, v):
    n = N(0.12)
    f = [1900, 2300, 2100][v % 3]
    tick = np.sin(phase(f, n)) * expdecay(n, 0.008, 0.0004)
    body = knock(520 + 60 * v, rng, 0.12, 0.02, 4)[:n] * 0.5
    click = hp(white(n, rng), 3000) * expdecay(n, 0.0015, 0.0002) * 0.4
    x = tick * 0.6 + body + click
    return room(x, rng, 0.4, 0.08)


def ui_deny(rng, v):
    out = np.zeros(N(0.4))
    for k, f in enumerate([233, 185]):
        n = N(0.14)
        x = fade(additive(f, n, [1, 0, 0.12], decays=[0.06, 1, 0.03]), 0.002, 0.03)
        x += knock(f * 1.5, rng, 0.14, 0.03, 3)[:n] * 0.4
        at = N(0.11 * k)
        out[at:at + n] += x
    return room(out, rng, 0.5, 0.1)


def ui_open(rng, v):
    x = whoosh(0.32, rng, 600, 5000, 0.35, down=False) * 0.6
    x += knock(700, rng, 0.32, 0.02, 3)[:len(x)] * 0.0
    return room(x, rng, 0.5, 0.1)


def move_foot(rng, v):
    out = np.zeros(N(0.9))
    beat = rng.uniform(0.17, 0.21)
    for k in range(4):
        at = N(k * beat + rng.uniform(-0.01, 0.01))
        s = step(rng, 1.0 - 0.1 * (k % 2)) * (0.75 + 0.25 * (k == 0))
        out[at:at + len(s)] += s[: len(out) - at]
    j = jingle(rng, 5) * 0.18
    out[: len(j)] += j[: len(out)]
    return room(out, rng, 0.6, 0.12)


def move_horse(rng, v):
    out = np.zeros(N(1.0))
    t = 0.0
    for bar in range(2):
        for k, dt in enumerate([0, 0.085, 0.17]):
            at = N(t + dt + rng.uniform(-0.006, 0.006))
            c = knock(rng.uniform(380, 520), rng, 0.12, 0.03, 5) * 0.7 + step(rng)[:N(0.12)] * 0.5
            out[at:at + len(c)] += c[: len(out) - at] * (0.8 + 0.2 * (k == 2))
        t += 0.38
    j = jingle(rng, 4) * 0.12
    out[: len(j)] += j
    return room(out, rng, 0.6, 0.12)


def move_ship(rng, v):
    n = N(1.4)
    t = secs(n) / 1.4
    nz = pink(n, rng)
    swish = bp(nz, 250, 1800) * np.sin(np.pi * t) ** 1.5
    fizz = bp(white(n, rng), 3000, 9000) * np.sin(np.pi * np.clip(t * 1.3 - 0.2, 0, 1)) ** 2 * 0.25
    cr = creak(1.0, rng, (30, 55), (500 + 80 * v, 1100)) * 0.35
    x = swish + fizz
    x[N(0.2):N(0.2) + len(cr)] += cr
    return room(x, rng, 0.9, 0.15)


def move_wheels(rng, v):
    n = N(1.1)
    t = secs(n) / 1.1
    rumble = lp(brown(n, rng), 220) * np.sin(np.pi * t) ** 0.8
    clack = np.zeros(n)
    for k in range(5):
        at = N(0.12 + 0.19 * k)
        c = knock(rng.uniform(250, 330), rng, 0.1, 0.03, 4) * 0.25
        clack[at:at + len(c)] += c[: n - at]
    cr = lp(creak(0.9, rng, (25, 45), (420, 900)), 2500) * 0.25
    x = rumble + clack
    x[N(0.1):N(0.1) + len(cr)] += cr[: n - N(0.1)]
    return room(x, rng, 0.6, 0.12)


def move_wings(rng, v):
    out = np.zeros(N(1.0))
    for k in range(4):
        at = N(0.06 + k * 0.21)
        w = whoosh(0.2, rng, 150, 1200, 0.45) * (1.0 - 0.12 * k)
        w += lp(white(len(w), rng), 500) * expdecay(len(w), 0.03) * 0.3
        out[at:at + len(w)] += w[: len(out) - at]
    return room(out, rng, 0.7, 0.12)


def attack_melee(rng, v):
    out = np.zeros(N(0.9))
    f = [1150, 980, 1320][v % 3]
    clash = metal(f, 0.6, rng, 0.22) * 0.8 + metal(f * 1.47, 0.6, rng, 0.14) * 0.4
    trans = hp(white(N(0.6), rng), 2500) * expdecay(N(0.6), 0.006, 0.0003) * 0.9
    hit = clash + trans
    out[: len(hit)] += hit
    # the shield
    sh = knock(140, rng, 0.25, 0.08, 3) * 0.7 + lp(white(N(0.25), rng), 1200) * expdecay(N(0.25), 0.03) * 0.5
    at = N(0.16 + 0.03 * v)
    out[at:at + len(sh)] += sh
    w = whoosh(0.15, rng, 500, 3000, 0.8) * 0.35
    pre = np.zeros(N(0.15)); out = np.concatenate([pre, out]); out[: len(w)] += w
    return room(out, rng, 0.8, 0.16)


def attack_ranged(rng, v):
    out = np.zeros(N(1.0))
    # the bow's string
    n = N(0.3)
    tw = additive(110 + 15 * v, n, [1, 0.6, 0.35, 0.2, 0.1], decays=[0.12, 0.08, 0.05, 0.03, 0.02], rng=rng)
    tw += reson(white(n, rng) * expdecay(n, 0.005), 900, 3) * 0.5
    out[: n] += tw / np.max(np.abs(tw))
    # the arrow (or two)
    for k in range(1 + (v == 2)):
        at = N(0.05 + 0.05 * k)
        w = whoosh(0.4, rng, 1200, 6000, 0.45) * 0.55
        out[at:at + len(w)] += w
        th = knock(240, rng, 0.2, 0.04, 3) * 0.7 + lp(white(N(0.2), rng), 2500) * expdecay(N(0.2), 0.02) * 0.4
        at2 = N(0.42 + 0.05 * k + 0.03 * v)
        out[at2:at2 + len(th)] += th
    return room(out, rng, 0.9, 0.16)


def attack_siege(rng, v):
    out = np.zeros(N(2.2))
    cr = creak(0.45, rng, (20, 60), (350, 800)) * 0.5
    out[: len(cr)] += cr
    th = drum(70, 0.5, rng, 45, 0.18, 0.5, 0.04, 1200)
    out[N(0.42):N(0.42) + len(th)] += th * 0.9
    w = whoosh(0.7, rng, 150, 1500, 0.5) * 0.6
    out[N(0.45):N(0.45) + len(w)] += w
    n = N(1.2)
    t = secs(n)
    crash = lp(brown(n, rng), 600) * np.exp(-t / 0.25) * 1.0 + bp(white(n, rng), 800, 5000) * np.exp(-t / 0.12) * 0.5
    boom = drum(55, 1.2, rng, 35, 0.4, 0.4, 0.06, 800)
    imp = crash + boom
    # rubble
    for _ in range(10):
        at = int(rng.uniform(0.05, 0.6) * SR)
        k = knock(rng.uniform(600, 1800), rng, 0.06, 0.01, 4) * rng.uniform(0.05, 0.25)
        imp[at:at + len(k)] += k[: n - at]
    out[N(1.0):N(1.0) + n] += imp / np.max(np.abs(imp))
    return room(out, rng, 1.4, 0.18)


def attack_magic(rng, v):
    n = N(1.2)
    t = secs(n)
    f = 300 + 1600 * np.exp(-t / 0.25) if v == 0 else 1800 - 1500 * np.exp(-t / 0.2)
    mod = np.sin(phase(f * 1.41, n)) * 3
    zap = np.sin(phase(f, n) + mod) * expdecay(n, 0.35, 0.005)
    shim = np.zeros(n)
    for k in range(6):
        fk = rng.uniform(1800, 4200)
        shim += np.sin(phase(fk, n)) * np.exp(-t / rng.uniform(0.2, 0.6)) * (np.sin(2 * np.pi * rng.uniform(9, 17) * t) * 0.5 + 0.5)
    crackle = hp(white(n, rng), 3000) * (rng.random(n) > 0.985) * expdecay(n, 0.3) * 3
    boom = drum(90, 1.2, rng, 50, 0.3, 0.2, 0.05)[:n]
    x = zap * 0.6 + shim / 6 * 0.5 + crackle * 0.3 + boom * 0.5
    return room(x, rng, 1.6, 0.3, 8000)


def death(rng, v):
    out = np.zeros(N(1.3))
    th = drum(65 + 10 * v, 0.6, rng, 45, 0.15, 0.8, 0.05, 900)
    at = N(0.05)
    out[at:at + len(th)] += th
    # armour and weapon falling
    for k in range(4 + v):
        a = int(rng.uniform(0.0, 0.45) * SR)
        m = metal(rng.uniform(1400, 3200), 0.4, rng, rng.uniform(0.06, 0.2)) * rng.uniform(0.15, 0.45)
        out[a:a + len(m)] += m[: len(out) - a]
    bd = step(rng) * 0.6
    out[N(0.28):N(0.28) + len(bd)] += bd
    # a low falling tone underneath: the loss
    n = N(1.0)
    t = secs(n)
    tone = np.sin(phase(196 * 2 ** (-t * 0.35), n)) * 0.12 * np.sin(np.pi * t / 1.0) ** 2
    out[N(0.1):N(0.1) + n] += lp(tone, 800)
    return room(out, rng, 1.0, 0.18)


def city_found(rng, v):
    out = np.zeros((2, N(3.8)))
    root = 293.66  # D4
    for k, (r, p) in enumerate([(1, -0.4), (1.5, 0.4), (2, 0)]):
        b = bell(root * r, 3.0, rng, 2.0, 0.8) * 0.45
        mix_into(out, pan(b, p), N(0.18 * k))
    ch = choir([root / 2, root * 0.75, root, root * 1.25], 1.6, rng, "ah", 0.25, 1.4) * 0.35
    mix_into(out, ch, N(0.3))
    d = drum(80, 1.2, rng, 50, 0.45, 0.2, 0.05) * 0.6
    mix_into(out, d, 0)
    return reverb(out, rng, 2.4, 0.35)


def city_captured(rng, v):
    out = np.zeros((2, N(3.2)))
    f = 110.0
    a, b = horn(f, 1.4, rng, 0.9), horn(f * 1.5, 1.2, rng, 0.9)
    hn = np.zeros(len(a)); hn += a * 0.5; hn[N(0.1):N(0.1) + len(b)] += b[: len(a) - N(0.1)] * 0.25
    hn = np.tanh(hn * 2.2) * 0.5 + reson(hn, 1200, 2) * 0.2
    mix_into(out, hn, N(0.05))
    for k, at in enumerate([0, 0.25, 0.5, 1.0]):
        d = drum(75, 0.8, rng, 45, 0.3, 0.4, 0.05) * (0.9 if k == 3 else 0.6)
        mix_into(out, pan(d, -0.2 + 0.15 * k), N(at))
    return reverb(out, rng, 2.2, 0.3)


def build_done(rng, v):
    out = np.zeros(N(1.8))
    f = [1480, 1320][v % 2]
    for k, at in enumerate([0, 0.26, 0.52] if v == 0 else [0, 0.22, 0.36, 0.62]):
        m = metal(f * (1 + 0.01 * k), 1.0, rng, 0.45 if k == (2 if v == 0 else 3) else 0.22, (1, 2.92, 4.95, 7.7), (1, 0.5, 0.3, 0.1))
        tr = hp(white(len(m), rng), 3000) * expdecay(len(m), 0.003) * 0.5
        out[N(at):N(at) + len(m)] += (m + tr) * (0.75 if k < 2 else 1.0)
    b = bell(880 if v == 0 else 784, 1.2, rng, 0.8, 0.6) * 0.25
    out[N(0.65):N(0.65) + len(b)] += b[: len(out) - N(0.65)]
    return room(out, rng, 1.1, 0.2)


def work(rng, v):
    out = np.zeros(N(0.9))
    for k in range(3):
        at = N(0.2 * k + rng.uniform(-0.01, 0.01))
        kn = knock(rng.uniform(300, 380) * (1.06 if v else 1), rng, 0.15, 0.04, 5) * (0.8 + 0.2 * (k == 2))
        out[at:at + len(kn)] += kn
    return room(out, rng, 0.7, 0.14)


def turn_end(rng, v):
    out = np.zeros((2, N(4.0)))
    d = drum(62, 2.0, rng, 42, 0.7, 0.35, 0.06, 900) * 0.9
    mix_into(out, d, 0)
    g = bell(98, 3.8, rng, 2.6, 0.5) * 0.35
    g = lp(g, 3000)
    mix_into(out, g, N(0.02))
    return reverb(out, rng, 2.6, 0.3)


def turn_start(rng, v):
    out = np.zeros((2, N(2.4)))
    f = 196.0
    a = horn(f, 0.35, rng, 0.6) * 0.35
    b = horn(f * 1.5, 0.75, rng, 0.6) * 0.35
    mix_into(out, pan(a, -0.15), 0)
    mix_into(out, pan(b, 0.15), N(0.3))
    return reverb(out, rng, 2.4, 0.35)


def learn(rng, v):
    out = np.zeros((2, N(2.6)))
    notes = [72, 76, 79, 84, 88]
    for k, m in enumerate(notes):
        h = harp(mtof(m), 1.4, rng) * 0.35
        mix_into(out, pan(h, -0.5 + 0.25 * k), N(0.08 * k))
    n = N(1.6)
    t = secs(n)
    sh = np.zeros(n)
    for k in range(8):
        sh += np.sin(phase(rng.uniform(2500, 6000), n)) * np.exp(-((t - rng.uniform(0.3, 0.9)) ** 2) / 0.05)
    mix_into(out, sh / 8 * 0.15, N(0.2))
    return reverb(out, rng, 2.2, 0.35)


def magic(rng, v):
    n = N(1.6)
    t = secs(n)
    out = np.zeros((2, n))
    for k in range(14):
        f = mtof(rng.choice([79, 83, 86, 88, 91, 95, 98]))
        at = rng.uniform(0, 0.6)
        g = np.exp(-((t - at - 0.05) ** 2) / 0.004) * (t > at)
        e = np.where(t > at, np.exp(-(t - at) / 0.3), 0)
        mix_into(out, pan(np.sin(phase(f, n)) * e * 0.1, rng.uniform(-0.7, 0.7)), 0)
    sw = bp(white(n, rng), 2000, 8000) * np.sin(np.pi * np.clip(t / 0.9, 0, 1)) ** 2 * 0.06
    mix_into(out, sw, 0)
    return reverb(out, rng, 2.0, 0.45, 9000)


def notify(rng, v):
    out = np.zeros((2, N(2.0)))
    for k, at in enumerate([0, 0.22]):
        d = drum(85, 1.0, rng, 55, 0.35, 0.3, 0.04) * (0.7 if k == 0 else 0.9)
        mix_into(out, d, N(at))
    return reverb(out, rng, 1.6, 0.25)


def win(rng, v):
    out = np.zeros((2, N(6.0)))
    seq = [(0.0, [62], 0.3), (0.32, [62], 0.15), (0.5, [67], 0.3), (0.85, [71], 0.3), (1.2, [74, 67, 71, 62], 2.6)]
    for at, notes, dur in seq:
        for k, m in enumerate(notes):
            h = horn(mtof(m - 12 if k else m), dur, rng, 0.75) * (0.3 if k == 0 else 0.16)
            mix_into(out, pan(h, -0.3 + 0.2 * k), N(at))
    ch = choir([mtof(m) for m in [50, 62, 66, 69, 74]], 2.8, rng, "ah", 0.6, 2.0) * 0.35
    mix_into(out, ch, N(1.2))
    for at in [0, 0.5, 1.2]:
        mix_into(out, drum(80, 1.2, rng, 50, 0.4, 0.3, 0.05) * 0.5, N(at))
    b = bell(mtof(86), 3.0, rng, 2.0, 0.7) * 0.18
    mix_into(out, b, N(1.2))
    return reverb(out, rng, 3.0, 0.35)


def lose(rng, v):
    out = np.zeros((2, N(6.0)))
    chords = [(0.0, [45, 57, 60, 64]), (1.5, [41, 53, 57, 60]), (3.0, [40, 52, 55, 59])]
    for at, notes in chords:
        ch = choir([mtof(m) for m in notes], 1.6, rng, "oo", 0.4, 1.6) * 0.3
        mix_into(out, ch, N(at))
        mix_into(out, drum(60, 1.4, rng, 40, 0.6, 0.3, 0.06, 800) * 0.6, N(at))
    return reverb(out, rng, 3.2, 0.35)


# name: (render function, variants, target loudness in dB RMS)
EFFECTS = {
    "ui_click": (ui_click, 3, -27),
    "ui_deny": (ui_deny, 1, -26),
    "ui_open": (ui_open, 1, -30),
    "move_foot": (move_foot, 3, -24),
    "move_horse": (move_horse, 3, -24),
    "move_ship": (move_ship, 2, -24),
    "move_wheels": (move_wheels, 2, -24),
    "move_wings": (move_wings, 2, -24),
    "attack_melee": (attack_melee, 3, -20),
    "attack_ranged": (attack_ranged, 3, -22),
    "attack_siege": (attack_siege, 2, -20),
    "attack_magic": (attack_magic, 2, -21),
    "death": (death, 3, -22),
    "city_found": (city_found, 1, -21),
    "city_captured": (city_captured, 1, -20),
    "build_done": (build_done, 2, -23),
    "work": (work, 2, -24),
    "turn_end": (turn_end, 1, -22),
    "turn_start": (turn_start, 1, -25),
    "learn": (learn, 1, -23),
    "magic": (magic, 1, -24),
    "notify": (notify, 1, -23),
    "win": (win, 1, -19),
    "lose": (lose, 1, -20),
}


def render(name, v):
    fn, _, target = EFFECTS[name]
    rng = np.random.default_rng(zlib.crc32(name.encode()) * 10 + v + 7)
    x = fn(rng, v)
    if x.ndim == 1: x = np.vstack([x, x]) * 0.7071
    x = trim(x)
    # loudness measured over the loud part only, so long tails do not inflate the gain
    a = np.max(np.abs(x), axis=0)
    body = x[:, a > np.max(a) * 0.05]
    g = 10 ** ((target - rms_db(body)) / 20)
    y = soft_limit(x * g, 0.92)
    return y


def main(names):
    os.makedirs(OUT, exist_ok=True)
    for name in names or EFFECTS:
        _, count, _ = EFFECTS[name]
        for v in range(count):
            y = render(name, v)
            path = os.path.join(OUT, f"{name}_{v + 1}.wav")
            wavfile.write(path, SR, (np.clip(y.T, -1, 1) * 32767).astype(np.int16))
            print(f"{path}: {y.shape[1] / SR:.2f}s peak {20 * np.log10(np.max(np.abs(y))):.1f} dB")


if __name__ == "__main__":
    main(sys.argv[1:])
