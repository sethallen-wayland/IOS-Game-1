# Incense: a brass burner on three feet, a glowing coal and curling smoke.
from . import _works as w
import math
def draw(kit):
    kit.cone('bowl', kit.mat('#b8862e', rough=0.4), 0.05, 0.09, 0.1, seg=6, at=(0, 0, 0.02))
    kit.cone('lip', kit.mat('#d9a53c', rough=0.4), 0.09, 0.05, 0.04, seg=6, at=(0, 0, 0.12))
    for a in (0.5, 2.6, 4.7): kit.rod(f'f{a}', kit.mat('#b8862e'), (math.cos(a) * 0.06, math.sin(a) * 0.06, 0.03), (math.cos(a) * 0.09, math.sin(a) * 0.09, 0), 0.012, seg=3)
    kit.blob('coal', kit.mat('#ff9a2e', glow=0.6), (0.025, 0.025, 0.02), at=(0, 0, 0.15), jitter=0)
    for k, (dx, z, s) in enumerate(((0.02, 0.24, 0.04), (-0.02, 0.34, 0.055), (0.04, 0.46, 0.07))):
        kit.blob(f'smoke{k}', kit.mat('#eeeaf4'), (s, s, s * 0.8), at=(dx, 0, z), jitter=0.2, seed=k)
    if w.HI:
        for k in range(6):   # a pattern round the bowl, resin lumps beside it and a dish of them
            a = k / 6 * math.tau
            kit.blob(f'dot{k}', kit.mat('#8a5a20', rough=0.4), (0.008, 0.008, 0.008), at=(math.cos(a) * 0.072, math.sin(a) * 0.072, 0.08))
        kit.cone('dish', kit.mat('#b8862e', rough=0.4), 0.05, 0.06, 0.015, seg=14, at=(0.15, -0.1, 0))
        for k in range(5): kit.blob(f'resin{k}', kit.mat('#e0b060', rough=0.3), (0.012, 0.012, 0.01), at=(0.15 + math.cos(k * 1.3) * 0.025, -0.1 + math.sin(k * 1.3) * 0.025, 0.018))
        for k in range(3): kit.blob(f'wisp{k}', kit.mat('#f4f0f8'), (0.02, 0.02, 0.018), at=(0.05 - k * 0.04, 0.01, 0.55 + k * 0.06), jitter=0.2, seed=20 + k)
make, far = w.detailed(draw, clutter=None)
