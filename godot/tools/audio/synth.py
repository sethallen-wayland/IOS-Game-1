"""Small DSP kit for Meridian's generated audio: oscillators, noise, filters, envelopes, instruments and a convolution
reverb, all in numpy/scipy. Everything the game plays is rendered from code in this folder, so it is original work that
belongs to the game (no third-party samples, no licence to track)."""
import numpy as np
from scipy import signal

SR = 44100


def secs(n):
    return np.arange(n) / SR


def N(d):
    return max(1, int(round(d * SR)))


# ---------- noise ----------
def white(n, rng):
    return rng.standard_normal(n)


def pink(n, rng):
    x = rng.standard_normal(n)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    f[0] = f[1]
    X /= np.sqrt(f)
    y = np.fft.irfft(X, n)
    return y / (np.std(y) + 1e-12)


def brown(n, rng):
    x = rng.standard_normal(n)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    f[0] = f[1]
    X /= f
    y = np.fft.irfft(X, n)
    y = hp(y, 20)
    return y / (np.std(y) + 1e-12)


# ---------- filters ----------
def _sos(kind, f, order=2):
    if kind == "band":
        lo, hi = f
        lo = max(10, lo); hi = min(SR / 2 * 0.98, hi)
        return signal.butter(order, [lo, hi], btype="bandpass", fs=SR, output="sos")
    f = min(SR / 2 * 0.98, max(10, f))
    return signal.butter(order, f, btype=kind, fs=SR, output="sos")


def lp(x, f, order=2):
    return signal.sosfilt(_sos("low", f, order), x, axis=-1)


def hp(x, f, order=2):
    return signal.sosfilt(_sos("high", f, order), x, axis=-1)


def bp(x, lo, hi, order=2):
    return signal.sosfilt(_sos("band", (lo, hi), order), x, axis=-1)


def reson(x, f, q):
    """A resonant peak (biquad bandpass, constant peak gain)."""
    w = 2 * np.pi * f / SR
    alpha = np.sin(w) / (2 * q)
    b = [alpha, 0, -alpha]
    a = [1 + alpha, -2 * np.cos(w), 1 - alpha]
    return signal.lfilter(b, a, x)


def sweep_lp(x, f0, f1, steps=24):
    """A low-pass whose cutoff glides from f0 to f1 (exponentially) across the sound, done in overlapping blocks."""
    n = len(x)
    out = np.zeros(n)
    edges = np.linspace(0, n, steps + 1).astype(int)
    for k in range(steps):
        a, b = edges[k], edges[k + 1]
        f = f0 * (f1 / f0) ** ((k + 0.5) / steps)
        lo = max(0, a - 2048)
        seg = lp(x[lo:b], f)
        out[a:b] = seg[a - lo:]
    return out


# ---------- envelopes ----------
def adsr(n, a=0.01, d=0.1, s=0.7, r=0.2):
    e = np.ones(n) * s
    na, nd, nr = N(a), N(d), N(r)
    na = min(na, n); e[:na] = np.linspace(0, 1, na)
    nd = min(nd, n - na)
    if nd > 0: e[na:na + nd] = np.linspace(1, s, nd)
    nr = min(nr, n)
    e[n - nr:] *= np.linspace(1, 0, nr)
    return e


def expdecay(n, tau, attack=0.002):
    t = secs(n)
    e = np.exp(-t / tau)
    na = min(n, N(attack))
    if na > 1: e[:na] *= np.linspace(0, 1, na)
    return e


def fade(x, a=0.005, r=0.02):
    x = x.copy()
    na, nr = min(len(x), N(a)), min(len(x), N(r))
    if x.ndim == 1:
        x[:na] *= np.linspace(0, 1, na); x[len(x) - nr:] *= np.linspace(1, 0, nr)
    else:
        x[:, :na] *= np.linspace(0, 1, na); x[:, x.shape[1] - nr:] *= np.linspace(1, 0, nr)
    return x


# ---------- oscillators ----------
def phase(freq, n):
    if np.isscalar(freq):
        return 2 * np.pi * freq * secs(n)
    return 2 * np.pi * np.cumsum(freq) / SR


def sine(freq, n, ph0=0.0):
    return np.sin(phase(freq, n) + ph0)


def additive(f, n, amps, ratios=None, decays=None, rng=None, detune=0.0):
    """Sum of partials. amps[k] for partial k+1 (or ratios[k]); decays[k] (seconds, None: steady)."""
    t = secs(n)
    out = np.zeros(n)
    for k, a in enumerate(amps):
        r = ratios[k] if ratios is not None else k + 1
        fk = f * r * (1 + (detune * (rng.random() - 0.5) if rng is not None else 0))
        if fk >= SR / 2 * 0.95 or a == 0: continue
        ph = rng.random() * 2 * np.pi if rng is not None else 0
        p = np.sin(2 * np.pi * fk * t + ph) * a
        if decays is not None and decays[k] is not None:
            p *= np.exp(-t / decays[k])
        out += p
    return out


def saw(f, n, vib=None, harmonics=None):
    """Band-limited sawtooth by sum of harmonics; f may be a scalar; vib an array of frequency multipliers."""
    ph = phase(f * (vib if vib is not None else 1.0), n)
    kmax = int((SR / 2 * 0.9) / f)
    if harmonics: kmax = min(kmax, harmonics)
    out = np.zeros(n)
    for k in range(1, kmax + 1):
        out += np.sin(k * ph) / k
    return out * 0.6


def square(f, n, vib=None, harmonics=None):
    ph = phase(f * (vib if vib is not None else 1.0), n)
    kmax = int((SR / 2 * 0.9) / f)
    if harmonics: kmax = min(kmax, harmonics)
    out = np.zeros(n)
    for k in range(1, kmax + 1, 2):
        out += np.sin(k * ph) / k
    return out * 0.8


def vibrato(n, rate=5.0, depth=0.004, delay=0.25, rng=None):
    t = secs(n)
    ramp = np.clip((t - delay) / 0.4, 0, 1)
    ph = rng.random() * 6.28 if rng is not None else 0
    return 1 + depth * ramp * np.sin(2 * np.pi * rate * t + ph)


# ---------- instruments (mono, peak about 1) ----------
def mtof(m):
    return 440.0 * 2 ** ((m - 69) / 12)


def harp(f, dur, rng, bright=1.0):
    n = N(dur + 1.5)
    pos = 0.18 + rng.random() * 0.06
    amps = [abs(np.sin(np.pi * k * pos)) / k ** (1.4 - 0.3 * bright) for k in range(1, 16)]
    base = 1.6 * (220 / f) ** 0.35 + 0.4
    decays = [base / (1 + 0.45 * k) for k in range(15)]
    ratios = [k * (1 + 0.0004 * k * k) for k in range(1, 16)]
    x = additive(f, n, amps, ratios, decays, rng)
    x *= expdecay(n, 99, 0.003)
    return fade(x / (np.max(np.abs(x)) + 1e-9), 0.002, 0.3)


def kalimba(f, dur, rng):
    n = N(dur + 1.2)
    x = additive(f, n, [1, 0.0, 0.25, 0, 0, 0.12], [1, 2, 3.01, 4, 5, 5.4], [1.1, 1, 0.25, 1, 1, 0.08], rng)
    return fade(x / (np.max(np.abs(x)) + 1e-9), 0.001, 0.2)


def pad(freqs, dur, rng, cutoff=1800, attack=1.2, release=1.8, voices=3, detune=0.006, harmonics=24, airy=0.0):
    n = N(dur + release)
    out = np.zeros(n)
    for f in freqs:
        for v in range(voices):
            d = 1 + detune * (v - (voices - 1) / 2) + rng.normal(0, detune * 0.15)
            vib = vibrato(n, 4.5 + rng.random(), 0.0025, 0.0, rng)
            out += saw(f * d, n, vib, harmonics) * (1 / voices)
    out = lp(out, cutoff, 2)
    if airy > 0:
        out += bp(white(n, rng), 1500, 6000) * airy * 0.05
    env = adsr(n, attack, 0.3, 0.9, release)
    out *= env
    return out / (len(freqs) ** 0.5)


def choir(freqs, dur, rng, vowel="ah", attack=1.5, release=2.0):
    form = {"ah": [(730, 1.0, 9), (1090, 0.5, 10), (2440, 0.25, 12)],
            "oo": [(300, 1.0, 8), (870, 0.4, 10), (2240, 0.1, 12)],
            "eh": [(530, 1.0, 9), (1840, 0.45, 11), (2480, 0.3, 12)]}[vowel]
    n = N(dur + release)
    src = np.zeros(n)
    for f in freqs:
        for v in range(4):
            vib = vibrato(n, 5 + rng.random() * 0.8, 0.005, 0.2, rng)
            src += saw(f * (1 + rng.normal(0, 0.003)), n, vib, 40) * 0.25
    out = np.zeros(n)
    for fc, g, q in form:
        out += reson(src, fc, q) * g
    out += bp(white(n, rng), 2000, 7000) * 0.003 * len(freqs)
    out *= adsr(n, attack, 0.4, 0.85, release)
    return out / (len(freqs) ** 0.5) * 2.0


def flute(f, dur, rng, breath=0.12):
    n = N(dur + 0.25)
    vib = vibrato(n, 5.2, 0.006, 0.3, rng)
    ph = phase(f * vib, n)
    x = np.sin(ph) + 0.22 * np.sin(2 * ph) + 0.09 * np.sin(3 * ph) + 0.03 * np.sin(4 * ph)
    nz = bp(white(n, rng), f * 1.5, min(f * 6, 12000)) * breath
    env = adsr(n, 0.07, 0.15, 0.8, 0.2)
    chiff = expdecay(n, 0.03) * bp(white(n, rng), f * 2, min(f * 8, 15000)) * 0.4
    y = (x + nz) * env + chiff
    return fade(y / (np.max(np.abs(y)) + 1e-9), 0.002, 0.1)


def horn(f, dur, rng, bright=0.7):
    n = N(dur + 0.4)
    vib = vibrato(n, 4.8, 0.003, 0.35, rng)
    env = adsr(n, 0.09, 0.2, 0.85, 0.35)
    ph = phase(f * vib, n)
    x = np.zeros(n)
    for k in range(1, 14):
        if f * k > SR * 0.45: break
        # the higher partials come in with the loudness: a brass "bloom"
        x += np.sin(k * ph) * (env ** (1 + 0.5 * k * (1 - bright))) / k ** 1.1
    x = lp(x, 2600)
    y = x * env
    return fade(y / (np.max(np.abs(y)) + 1e-9), 0.003, 0.1)


def cello(f, dur, rng):
    n = N(dur + 0.6)
    vib = vibrato(n, 5.0, 0.004, 0.25, rng)
    x = saw(f, n, vib, 40) + 0.5 * saw(f * 1.003, n, vib, 40)
    x = lp(x, 1400)
    x = reson(x, 280, 1.5) * 0.6 + x * 0.6
    x *= adsr(n, 0.25, 0.3, 0.8, 0.6)
    return fade(x / (np.max(np.abs(x)) + 1e-9), 0.01, 0.2)


BELL_RATIOS = [0.5, 1.0, 1.19, 1.56, 2.0, 2.51, 2.66, 3.01, 4.17, 5.43]
BELL_AMPS = [0.5, 1.0, 0.6, 0.4, 0.5, 0.3, 0.2, 0.25, 0.15, 0.08]


def bell(f, dur, rng, decay=3.0, bright=1.0):
    n = N(dur)
    decays = [decay * (1.4 if r < 1 else 1 / (0.6 + 0.5 * r)) for r in BELL_RATIOS]
    amps = [a * (bright if r > 2 else 1) for a, r in zip(BELL_AMPS, BELL_RATIOS)]
    x = additive(f, n, amps, BELL_RATIOS, decays, rng, detune=0.002)
    x += additive(f * 1.002, n, amps, BELL_RATIOS, decays, rng, detune=0.002) * 0.6  # slow beating
    x *= expdecay(n, 99, 0.001)
    return fade(x / (np.max(np.abs(x)) + 1e-9), 0.001, 0.3)


def drum(f0, dur, rng, f1=None, tone_decay=0.35, noise_amt=0.3, noise_decay=0.05, noise_lp=2500):
    n = N(dur)
    t = secs(n)
    f1 = f1 or f0 * 0.55
    freq = f1 + (f0 - f1) * np.exp(-t / 0.05)
    x = np.sin(phase(freq, n)) * np.exp(-t / tone_decay)
    x += np.sin(phase(freq * 1.6, n)) * np.exp(-t / (tone_decay * 0.4)) * 0.3
    x += lp(white(n, rng), noise_lp) * np.exp(-t / noise_decay) * noise_amt
    x = fade(x, 0.0005, 0.05)
    return x / (np.max(np.abs(x)) + 1e-9)


def shaker(dur, rng, decay=0.04):
    n = N(dur)
    x = bp(white(n, rng), 4000, 12000) * expdecay(n, decay, 0.004)
    return x / (np.max(np.abs(x)) + 1e-9)


# ---------- space ----------
def impulse(seconds, rng, damp=6000, predelay=0.012, stereo=True, early=0.3):
    n = N(seconds)
    t = secs(n)
    chans = []
    for c in range(2 if stereo else 1):
        nz = white(n, rng) * np.exp(-6.9 * t / seconds)
        # darker as it fades
        hi = nz - lp(nz, damp)
        nz = nz - hi * np.clip(t / (seconds * 0.5), 0, 1)
        er = np.zeros(n)
        for _ in range(10):
            k = int(rng.uniform(0.004, 0.06) * SR)
            if k < n: er[k] += rng.uniform(-1, 1) * early
        h = np.concatenate([np.zeros(N(predelay)), nz * 0.25 + er])[:n]
        chans.append(h)
    h = np.array(chans)
    return h / np.sqrt(np.sum(h ** 2, axis=-1, keepdims=True))


def reverb(x, rng, seconds=2.5, wet=0.3, damp=6000):
    """x: mono (n,) or stereo (2, n). Returns stereo (2, n + tail)."""
    if x.ndim == 1: x = np.vstack([x, x])
    h = impulse(seconds, rng, damp)
    out = np.zeros((2, x.shape[1] + h.shape[1] - 1))
    for c in range(2):
        out[c] = signal.fftconvolve(x[c], h[c])
    dry = np.zeros_like(out); dry[:, :x.shape[1]] = x
    return dry * (1 - wet * 0.5) + out * wet


def pan(x, p):
    """p in -1..1, equal power."""
    a = (p + 1) * np.pi / 4
    return np.vstack([x * np.cos(a), x * np.sin(a)])


def mix_into(buf, x, at):
    """Adds x (mono or stereo) into stereo buf at sample `at`, clipping to the buffer."""
    if x.ndim == 1: x = np.vstack([x, x]) * 0.7071
    if at >= buf.shape[1]: return
    m = min(x.shape[1], buf.shape[1] - at)
    buf[:, at:at + m] += x[:, :m]


def normalize(x, peak=0.89):
    return x * (peak / (np.max(np.abs(x)) + 1e-12))


def rms_db(x):
    return 20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-12)


def gain_to_rms(x, target_db, peak_cap=0.95):
    g = 10 ** ((target_db - rms_db(x)) / 20)
    y = x * g
    pk = np.max(np.abs(y))
    if pk > peak_cap:
        y = soft_limit(y, peak_cap)
    return y


def soft_limit(x, ceiling=0.95):
    """A gentle limiter: tanh above ~0.7 of the ceiling."""
    k = 0.7 * ceiling
    y = x.copy()
    over = np.abs(y) > k
    y[over] = np.sign(y[over]) * (k + (ceiling - k) * np.tanh((np.abs(y[over]) - k) / (ceiling - k)))
    return y


def seamless(x, xfade=3.0):
    """Makes a loop: the last `xfade` seconds are blended into the start, then cut off."""
    k = N(xfade)
    st = x.ndim == 2
    head = x[..., :k]
    tail = x[..., -k:]
    w = np.linspace(0, 1, k)
    w_in = np.sqrt(w); w_out = np.sqrt(1 - w)
    blended = head * w_in + tail * w_out
    y = x[..., :-k].copy()
    y[..., :k] = blended
    return y
