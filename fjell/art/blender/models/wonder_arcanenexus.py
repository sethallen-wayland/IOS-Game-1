# Arcane Nexus: floating crystals over a rune circle, bound by arcs of light to three pylons.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    kit.cone('circle', kit.mat('#3a2f5a'), 0.5, 0.5, 0.02, seg=o.seg(16), at=(0, 0, 0))
    kit.cone('circle2', kit.mat('#b48cff', glow=0.3), 0.44, 0.44, 0.022, seg=o.seg(16), at=(0, 0, 0))
    kit.cone('circle3', kit.mat('#3a2f5a'), 0.4, 0.4, 0.024, seg=o.seg(16), at=(0, 0, 0))
    for k in range(3):
        a = k / 3 * math.tau + math.pi / 2
        x, y = math.cos(a) * 0.5, math.sin(a) * 0.5
        kit.cone(f'pyl{k}', kit.mat('#4a3f6a'), 0.06, 0.03, 0.55, seg=4, at=(x, y, 0), rot=a)
        o.glowstone(kit, f'pg{k}', (x, y, 0.58), 0.03, '#b48cff', 0.5)
        kit.rod(f'arc{k}', kit.mat('#d8c0ff', glow=0.5), (x, y, 0.58), (0, 0, 0.8), 0.008, seg=3)
    for k, (h, s, t) in enumerate(((0.8, 1.0, 0), (0.55, 0.6, 1.2), (1.05, 0.55, 2.4))):
        at = (0.12 * math.cos(t) * (k > 0), 0.12 * math.sin(t) * (k > 0), h)
        kit.cone(f'cr{k}', kit.mat('#b48cff', glow=0.4, rough=0.1), 0.09 * s, 0.0, 0.26 * s, seg=5, at=at)
        kit.cone(f'crb{k}', kit.mat('#b48cff', glow=0.4, rough=0.1), 0.09 * s, 0.0, 0.16 * s, seg=5, at=at).rotation_euler = (math.pi, 0, 0)
    if w.HI:
        for k in range(12):
            a = k / 12 * math.tau
            kit.box(f'rune{k}', kit.mat('#e0c8ff', glow=0.4), (0.03, 0.05, 0.004), at=(math.cos(a) * 0.47, math.sin(a) * 0.47, 0.024)).rotation_euler = (0, 0, a)
        for k in range(14):
            a = k * 1.7
            kit.blob(f'mote{k}', kit.mat('#e0c8ff', glow=0.6), (0.01, 0.01, 0.01), at=(math.cos(a) * 0.25, math.sin(a) * 0.25, 0.1 + k * 0.06))
        for k in range(2):
            r = kit.cone(f'orbit{k}', kit.mat(o.GOLD, rough=0.3), 0.2 + k * 0.05, 0.2 + k * 0.05, 0.006, seg=20, at=(0, 0, 0.92)); r.rotation_euler = (0.5 + k * 0.6, k * 0.8, 0)
make, far = w.detailed(draw, clutter=True)
