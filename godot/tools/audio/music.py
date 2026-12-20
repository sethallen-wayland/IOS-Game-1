"""Meridian's music, composed and rendered from code (see synth.py): a theme for the menus and two pieces for each world
mood. Written as Ogg Vorbis into godot/game/audio/music/. Run: python3 music.py [name ...]"""
import copy
import os
import sys
import zlib
import numpy as np
from synth import *
from ambient import write_ogg

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "game", "audio", "music")

SCALES = {
    "major": [0, 2, 4, 5, 7, 9, 11],
    "minor": [0, 2, 3, 5, 7, 8, 10],
    "dorian": [0, 2, 3, 5, 7, 9, 10],
    "phrygian": [0, 1, 3, 5, 7, 8, 10],
    "lydian": [0, 2, 4, 6, 7, 9, 11],
}


class Song:
    def __init__(self, root, scale, bpm, seed):
        self.root, self.scale, self.bpm = root, SCALES[scale], bpm
        self.beat = 60.0 / bpm
        self.bar = self.beat * 4
        self.rng = np.random.default_rng(seed)
        self.parts = {}  # name -> (stereo buffer)

    def deg(self, d, octave=0):
        """Scale degree d (0-based, may run past 6) to a midi note."""
        return self.root + 12 * (octave + d // 7) + self.scale[d % 7]

    def chord(self, d, octave=0, size=3):
        return [self.deg(d + 2 * i, octave) for i in range(size)]

    def buf(self, name, length):
        if name not in self.parts:
            self.parts[name] = np.zeros((2, N(length)))
        return self.parts[name]

    def put(self, part, x, t, p=0.0, gain=1.0):
        jitter = self.rng.normal(0, 0.006) if t > 0 else 0
        mix_into(self.parts[part], pan(x * gain, p), N(max(0, t + jitter)))


def melody_phrase(song, rng, chords, start_bar, rhythm_bank, lo, hi, prev):
    """Notes for one phrase: one chord (scale degree) per bar. Strong beats land on chord tones, the rest move by step,
    and the last note settles on the chord. Returns [(time in beats from start_bar, beats, midi)], last scale index."""
    rhythm = rhythm_bank[rng.integers(len(rhythm_bank))]
    notes = []
    at = 0.0
    idx = prev
    direction = 1 if rng.random() < 0.5 else -1
    total = sum(abs(r) for r in rhythm)
    for k, r in enumerate(rhythm):
        bar = int(at // 4)
        ch = chords[min(bar, len(chords) - 1)]
        tones = {(ch + 2 * i) % 7 for i in range(3)}
        strong = abs(at % 2) < 1e-6
        last = k == len(rhythm) - 1
        if r < 0:  # a rest
            at += -r
            continue
        if last:
            cands = [i for i in range(lo, hi + 1) if i % 7 == ch % 7 or (i % 7 == (ch + 2) % 7 and rng.random() < 0.3)]
            idx = min(cands, key=lambda i: abs(i - idx))
        elif strong:
            cands = [i for i in range(lo, hi + 1) if i % 7 in tones and abs(i - idx) <= 3]
            if cands:
                idx = cands[rng.integers(len(cands))]
        else:
            if rng.random() < 0.25: direction = -direction
            step = direction * (1 if rng.random() < 0.8 else 2)
            idx += step
            if idx > hi or idx < lo:
                direction = -direction
                idx -= 2 * step
        notes.append((at, r, idx))
        at += r
    return notes, idx


def render_melody(song, part, inst, phrases, beat0, gain, p=0.0, octave=0, legato=0.95):
    for notes in phrases:
        for at, beats, idx in notes:
            m = song.deg(idx, octave)
            dur = beats * song.beat * legato
            x = inst(mtof(m), dur, song.rng)
            song.put(part, x, (beat0 + at) * song.beat, p, gain)
        beat0 += 8


def compose(name, spec):
    s = Song(spec["root"], spec["scale"], spec["bpm"], zlib.crc32(name.encode()))
    rng = s.rng
    form = spec["form"]  # list of (section name, progression list of degrees, layers)
    bars = sum(len(p) for _, p, _ in form)
    length = bars * s.bar + 8
    for part in ["pad", "bass", "arp", "lead", "perc", "bell"]:
        s.buf(part, length)
    bar0 = 0
    motif_rng = None
    for sec, prog, layers in form:
        for b, d in enumerate(prog):
            t = (bar0 + b) * s.bar
            last_bar = (bar0 + b) == bars - 1
            hold = s.bar * (2.2 if last_bar else 1.0)
            if "pad" in layers:
                notes = [mtof(m) for m in s.chord(d, spec["pad_oct"], spec.get("pad_size", 3))]
                x = spec["pad"](notes, hold, rng)
                s.put("pad", x, t, 0, spec.get("pad_gain", 0.5))
            if "bass" in layers:
                m = s.deg(d, spec["bass_oct"])
                spec["bass"](s, m, t, hold)
            if "arp" in layers and spec.get("arp"):
                spec["arp"](s, d, t)
            if "perc" in layers and spec.get("perc"):
                spec["perc"](s, t, sec, b)
            if "bell" in layers and spec.get("bell"):
                spec["bell"](s, d, t, b)
        if "lead" in layers:
            # four 2-bar phrases: a, a' (same choices over new chords), b, cadence
            lo, hi = spec["lead_range"]
            pairs = [prog[i:i + 2] for i in range(0, len(prog), 2)]
            if motif_rng is None or sec.startswith("A") or sec.startswith("C"):
                motif_rng = np.random.default_rng(rng.integers(1 << 30))
            phrases = []
            idx = (lo + hi) // 2
            for k, pr in enumerate(pairs):
                r = copy.deepcopy(motif_rng) if k in (0, 1) else np.random.default_rng(rng.integers(1 << 30))
                if k == 1: r = copy.deepcopy(motif_rng)
                notes, idx = melody_phrase(s, r, pr, 0, spec["rhythms"], lo, hi, idx)
                phrases.append(notes)
            render_melody(s, "lead", spec["lead"], phrases, bar0 * 4, spec.get("lead_gain", 0.4), spec.get("lead_pan", 0.1),
                          spec.get("lead_oct", 0))
        bar0 += len(prog)
    # mix the parts
    out = np.zeros((2, N(length)))
    for part, x in s.parts.items():
        out += x
    out = reverb(out, rng, spec.get("hall", 3.2), spec.get("wet", 0.35), spec.get("damp", 5000))
    out = hp(out, 35)
    # fade in, and cut the silence at the end
    out = fade(out, 1.5, 0.05)
    a = np.max(np.abs(out), axis=0)
    end = np.where(a > np.max(a) * 0.003)[0][-1]
    out = fade(out[:, : end + N(0.2)], 0.0, 3.0)
    return gain_to_rms(out, spec.get("rms", -21), 0.89)


# ---------- the parts each mood plays ----------
def harp_arp(pattern, octave, gain, every=0.5):
    def f(s, d, t):
        ch = s.chord(d, octave) + [s.deg(d, octave + 1)]
        for k, i in enumerate(pattern):
            if i is None: continue
            m = ch[i]
            x = harp(mtof(m), 1.2, s.rng) * gain * (1.0 if k % 4 == 0 else 0.75)
            s.put("arp", x, t + k * every * s.beat, -0.35 + 0.1 * (i % 2))
    return f


def kalimba_arp(octave, gain, density=0.6):
    def f(s, d, t):
        ch = s.chord(d, octave) + [s.deg(d, octave + 1), s.deg(d + 4, octave)]
        for k in range(8):
            if s.rng.random() > density and k % 4: continue
            m = ch[s.rng.integers(len(ch))]
            s.put("arp", kalimba(mtof(m), 1.0, s.rng) * gain, t + k * 0.5 * s.beat, s.rng.uniform(-0.5, 0.5))
    return f


def cello_bass(gain, pattern=((0, 4),)):
    def f(s, m, t, hold):
        for at, beats in pattern:
            d = min(beats * s.beat, hold)
            s.put("bass", cello(mtof(m), d, s.rng) * gain, t + at * s.beat, -0.1)
    return f


def pluck_bass(gain):
    def f(s, m, t, hold):
        for at in (0, 2.5):
            s.put("bass", harp(mtof(m), 1.6, s.rng, 0.4) * gain, t + at * s.beat, 0)
    return f


def drone_bass(gain):
    def f(s, m, t, hold):
        s.put("bass", pad([mtof(m), mtof(m) * 1.5], hold, s.rng, cutoff=500, attack=0.8, release=1.6, voices=2) * gain, t, 0)
    return f


def frame_drum(pattern, gain, low=150):
    def f(s, t, sec, b):
        for at, v in pattern:
            x = drum(low, 0.5, s.rng, low * 0.7, 0.15, 0.35, 0.03, 3000) * v * gain
            s.put("perc", x, t + at * s.beat, s.rng.uniform(-0.2, 0.2))
        if sec.startswith("C"):
            for k in range(8):
                s.put("perc", shaker(0.15, s.rng) * gain * 0.15 * (1 if k % 2 == 0 else 0.6), t + k * 0.5 * s.beat, 0.4)
    return f


def war_drums(gain):
    def f(s, t, sec, b):
        hits = [(0, 1.0), (2, 0.7)] if not sec.startswith("C") else [(0, 1.0), (1.5, 0.5), (2, 0.8), (3, 0.5), (3.5, 0.6)]
        for at, v in hits:
            s.put("perc", drum(70, 1.2, s.rng, 42, 0.45, 0.25, 0.05, 900) * v * gain, t + at * s.beat, s.rng.uniform(-0.3, 0.3))
    return f


def heartbeat(gain):
    def f(s, t, sec, b):
        for at, v in [(0, 1.0), (0.45, 0.6)]:
            s.put("perc", drum(55, 0.8, s.rng, 38, 0.3, 0.1, 0.03, 500) * v * gain, t + at * s.beat, 0)
    return f


def bells(octave, gain, chance=0.5, detune=1.0):
    def f(s, d, t, b):
        if s.rng.random() > chance: return
        ch = s.chord(d, octave)
        m = ch[s.rng.integers(3)]
        at = s.rng.integers(0, 4)
        x = bell(mtof(m) * detune, 5.0, s.rng, 2.5, 0.6) * gain
        s.put("bell", x, t + at * s.beat, s.rng.uniform(-0.6, 0.6))
    return f


def soft_flute(f, dur, rng):
    return flute(f, dur, rng, 0.18) * 0.9


def low_horn(f, dur, rng):
    return horn(f, dur, rng, 0.55)


def oo_choir(f, dur, rng):
    return choir([f], dur, rng, "oo", 0.4, 0.8)


def pad_strings(cut):
    return lambda notes, dur, rng: pad(notes, dur, rng, cutoff=cut, attack=1.0, release=1.6, voices=3, harmonics=18)


def pad_choir(vowel):
    return lambda notes, dur, rng: choir(notes, dur, rng, vowel, 1.0, 1.6)


def pad_dark(notes, dur, rng):
    # a cluster: the chord plus a minor second rubbing against its root
    notes = notes + [notes[0] * 2 ** (1 / 12)]
    return pad(notes, dur, rng, cutoff=700, attack=2.0, release=2.5, voices=2, harmonics=14, airy=0.5)


R_FLOWING = [[1, 1, 2, 1, 1, 2], [1.5, 0.5, 1, 1, 2, 2], [2, 1, 1, 1, 1, 2], [1, 0.5, 0.5, 2, 1, 1, 2], [3, 1, 2, 2]]
R_SLOW = [[2, 2, 3, -1], [3, 1, 4], [2, 1, 1, 4], [4, 2, 2]]
R_SPARSE = [[3, -1, 2, 2], [4, -2, 2], [2, -2, 3, -1], [6, -2]]
R_HEROIC = [[1.5, 0.5, 2, 1.5, 0.5, 2], [1, 1, 1, 1, 4], [3, 1, 2, 2], [1.5, 0.5, 1, 1, 4]]

PIECES = {
    # the menus: heroic, A minor rising to C major
    "menu": dict(root=57, scale="minor", bpm=74, pad=pad_strings(1600), pad_oct=0, bass=cello_bass(0.45, ((0, 4),)), bass_oct=-1,
                 arp=harp_arp([0, 1, 2, 3, 2, 1, 0, 1], 0, 0.22), perc=war_drums(0.3), lead=low_horn, lead_oct=0,
                 lead_range=(5, 13), rhythms=R_HEROIC, lead_gain=0.4, rms=-20,
                 form=[("I", [0, 5, 2, 6], {"pad", "bass"}),
                       ("A", [0, 5, 2, 6, 0, 5, 3, 4], {"pad", "bass", "arp", "lead"}),
                       ("C", [5, 3, 0, 4, 5, 3, 4, 4], {"pad", "bass", "arp", "lead", "perc"}),
                       ("A2", [0, 5, 2, 6, 3, 4, 0, 0], {"pad", "bass", "arp", "lead", "perc"}),
                       ("O", [5, 6, 0, 0], {"pad", "bass"})]),
    # Bright: D major, harp and flute over strings, a hand drum
    "bright_1": dict(root=62, scale="major", bpm=84, pad=pad_strings(2200), pad_oct=-1, bass=pluck_bass(0.35), bass_oct=-2,
                     arp=harp_arp([0, 1, 2, 3, 2, 1, 2, 1], 0, 0.25), perc=frame_drum([(0, 1), (1.5, 0.5), (2, 0.8), (3, 0.5)], 0.25, 170),
                     lead=flute, lead_range=(7, 15), rhythms=R_FLOWING, lead_gain=0.32, rms=-21,
                     form=[("I", [0, 4, 5, 3], {"pad", "arp"}),
                           ("A", [0, 4, 5, 3, 0, 3, 4, 0], {"pad", "bass", "arp", "lead"}),
                           ("B", [3, 0, 4, 5, 3, 0, 1, 4], {"pad", "bass", "arp", "lead", "perc"}),
                           ("A2", [0, 4, 5, 3, 0, 3, 4, 0], {"pad", "bass", "arp", "lead", "perc"}),
                           ("O", [3, 4, 0, 0], {"pad", "arp"})]),
    "bright_2": dict(root=65, scale="lydian", bpm=76, pad=pad_strings(2000), pad_oct=-1, bass=pluck_bass(0.3), bass_oct=-2,
                     arp=harp_arp([0, 2, 1, 3, 0, 2, 1, 2], 0, 0.24), perc=frame_drum([(0, 1), (2.5, 0.6)], 0.22, 160),
                     lead=flute, lead_range=(5, 13), rhythms=R_SLOW + R_FLOWING[:2], lead_gain=0.3, rms=-21,
                     form=[("I", [0, 1, 0, 1], {"pad", "arp"}),
                           ("A", [0, 1, 5, 4, 0, 1, 3, 4], {"pad", "bass", "arp", "lead"}),
                           ("B", [5, 3, 0, 4, 5, 3, 1, 4], {"pad", "bass", "arp", "lead", "perc"}),
                           ("A2", [0, 1, 5, 4, 3, 4, 0, 0], {"pad", "bass", "arp", "lead"}),
                           ("O", [0, 1, 0, 0], {"pad", "arp"})]),
    # Grim: D minor, low strings and horn, war drums
    "grim_1": dict(root=50, scale="minor", bpm=62, pad=pad_strings(1100), pad_oct=0, bass=cello_bass(0.55, ((0, 2), (2, 2))), bass_oct=-1,
                   arp=None, perc=war_drums(0.4), lead=low_horn, lead_range=(4, 11), rhythms=R_SLOW, lead_gain=0.38, rms=-21,
                   bell=bells(1, 0.12, 0.3), hall=3.8,
                   form=[("I", [0, 5, 0, 5], {"pad", "bass"}),
                         ("A", [0, 5, 2, 6, 0, 3, 4, 0], {"pad", "bass", "lead", "bell"}),
                         ("C", [5, 6, 0, 0, 3, 5, 4, 4], {"pad", "bass", "lead", "perc"}),
                         ("A2", [0, 5, 2, 6, 3, 4, 0, 0], {"pad", "bass", "lead", "perc", "bell"}),
                         ("O", [0, 5, 0, 0], {"pad", "bass"})]),
    "grim_2": dict(root=52, scale="phrygian", bpm=56, pad=pad_choir("ah"), pad_oct=-1, pad_gain=0.4, bass=drone_bass(0.4), bass_oct=-2,
                   arp=None, perc=war_drums(0.3), lead=cello, lead_range=(4, 11), rhythms=R_SLOW, lead_gain=0.32, rms=-21,
                   bell=bells(0, 0.14, 0.4), hall=4.0,
                   form=[("I", [0, 1, 0, 1], {"pad", "bass"}),
                         ("A", [0, 1, 3, 0, 5, 3, 1, 0], {"pad", "bass", "lead", "bell"}),
                         ("C", [3, 4, 5, 1, 3, 4, 1, 1], {"pad", "bass", "lead", "perc"}),
                         ("A2", [0, 1, 3, 0, 5, 1, 0, 0], {"pad", "bass", "lead", "bell"}),
                         ("O", [0, 1, 0, 0], {"pad", "bass"})]),
    # Dusk: E dorian, kalimba and a soft flute, warm and slow
    "dusk_1": dict(root=64, scale="dorian", bpm=68, pad=pad_strings(1500), pad_oct=-1, bass=pluck_bass(0.3), bass_oct=-2,
                   arp=kalimba_arp(0, 0.2, 0.55), perc=None, lead=soft_flute, lead_range=(3, 11), rhythms=R_SLOW + R_SPARSE,
                   lead_gain=0.3, rms=-22, hall=3.6, wet=0.42,
                   form=[("I", [0, 3, 0, 3], {"pad", "arp"}),
                         ("A", [0, 3, 0, 3, 1, 4, 0, 6], {"pad", "bass", "arp", "lead"}),
                         ("B", [5, 3, 4, 0, 5, 3, 6, 6], {"pad", "bass", "arp", "lead"}),
                         ("A2", [0, 3, 0, 3, 1, 4, 0, 0], {"pad", "bass", "arp", "lead"}),
                         ("O", [0, 3, 0, 0], {"pad", "arp"})]),
    "dusk_2": dict(root=62, scale="minor", bpm=64, pad=pad_choir("oo"), pad_oct=-1, pad_gain=0.35, bass=drone_bass(0.3), bass_oct=-2,
                   arp=harp_arp([0, None, 2, None, 3, None, 1, None], 0, 0.22), perc=None, lead=soft_flute, lead_range=(4, 11),
                   rhythms=R_SPARSE + R_SLOW, lead_gain=0.28, rms=-22, bell=bells(1, 0.1, 0.35), hall=4.0, wet=0.45,
                   form=[("I", [0, 5, 0, 5], {"pad", "arp"}),
                         ("A", [0, 5, 3, 4, 0, 5, 6, 4], {"pad", "bass", "arp", "lead", "bell"}),
                         ("B", [2, 5, 3, 0, 2, 5, 6, 6], {"pad", "bass", "arp", "lead"}),
                         ("A2", [0, 5, 3, 4, 5, 6, 0, 0], {"pad", "bass", "arp", "lead", "bell"}),
                         ("O", [0, 5, 0, 0], {"pad"})]),
    # Blighted: C phrygian, clusters, bent bells and a heartbeat
    "blighted_1": dict(root=48, scale="phrygian", bpm=52, pad=pad_dark, pad_oct=0, pad_gain=0.55, bass=drone_bass(0.4), bass_oct=-1,
                       arp=None, perc=heartbeat(0.45), lead=oo_choir, lead_range=(5, 11), rhythms=R_SPARSE, lead_gain=0.28, rms=-22,
                       bell=bells(1, 0.16, 0.6, 2 ** (0.3 / 12)), hall=5.0, wet=0.5, damp=3500,
                       form=[("I", [0, 1, 0, 1], {"pad", "bass", "bell"}),
                             ("A", [0, 1, 0, 6, 3, 1, 0, 0], {"pad", "bass", "lead", "bell"}),
                             ("C", [5, 1, 3, 1, 5, 4, 1, 1], {"pad", "bass", "lead", "perc", "bell"}),
                             ("A2", [0, 1, 0, 6, 3, 1, 0, 0], {"pad", "bass", "lead", "perc", "bell"}),
                             ("O", [0, 1, 0, 0], {"pad", "bass"})]),
    "blighted_2": dict(root=45, scale="minor", bpm=48, pad=pad_dark, pad_oct=0, pad_gain=0.5, bass=cello_bass(0.4, ((0, 4),)), bass_oct=-1,
                       arp=None, perc=heartbeat(0.35), lead=cello, lead_range=(4, 10), rhythms=R_SPARSE, lead_gain=0.28, rms=-22,
                       bell=bells(1, 0.15, 0.7, 2 ** (-0.4 / 12)), hall=5.0, wet=0.5, damp=3500,
                       form=[("I", [0, 1, 0, 1], {"pad", "bell"}),
                             ("A", [0, 1, 5, 1, 0, 3, 1, 0], {"pad", "bass", "lead", "bell"}),
                             ("C", [5, 1, 6, 1, 3, 4, 1, 1], {"pad", "bass", "lead", "perc", "bell"}),
                             ("A2", [0, 1, 5, 1, 3, 1, 0, 0], {"pad", "bass", "lead", "bell"}),
                             ("O", [0, 1, 0, 0], {"pad"})]),
}


def main(names):
    os.makedirs(OUT, exist_ok=True)
    for name in names or PIECES:
        spec = PIECES[name]
        y = compose(name, spec)
        path = os.path.join(OUT, f"{name}.ogg")
        write_ogg(path, y, 5)
        print(f"{path}: {y.shape[1] / SR:.1f}s rms {rms_db(y):.1f} dB peak {20 * np.log10(np.max(np.abs(y))):.1f} dB", flush=True)


if __name__ == "__main__":
    main(sys.argv[1:])
