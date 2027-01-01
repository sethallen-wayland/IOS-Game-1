# Cloud Forge: a mountain-top forge, a crag with a great furnace door glowing in its face, chimneys venting into a ring of cloud.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    kit.blob('crag', kit.mat('#868790'), (0.55, 0.45, 0.6), at=(0, 0.2, 0.2), subdiv=2, jitter=0.18, seed=5)
    kit.blob('crag2', kit.mat('#72737c'), (0.3, 0.25, 0.35), at=(0.4, 0.35, 0.1), subdiv=2, jitter=0.2, seed=6)
    q.box(kit, 'gate', kit.mat('#4a4e58', rough=0.35), (0.3, 0.06, 0.3), at=(0, -0.18, 0))
    kit.box('glow', kit.mat('#ff8a2e', glow=0.5), (0.2, 0.01, 0.2), at=(0, -0.215, 0.02))
    for k, (x, y) in enumerate(((-0.15, 0.25), (0.18, 0.3))):
        kit.cone(f'chim{k}', kit.mat('#5a5e68'), 0.05, 0.04, 0.5, seg=o.seg(8), at=(x, y, 0.6))
    for k in range(7):
        a = k / 7 * math.tau
        kit.blob(f'cloud{k}', kit.mat('#f1f5f8', rough=0.95), (0.16, 0.13, 0.07), at=(math.cos(a) * 0.38, 0.2 + math.sin(a) * 0.32, 1.05 + (k % 2) * 0.05), subdiv=2 if w.HI else 1, jitter=0.15, seed=k)
    kit.banner('fl', (0, 0.2, 1.2), pole_h=0.2, size=0.1)
    if w.HI:
        kit.box('lintel', kit.mat(o.GOLD, rough=0.3), (0.34, 0.07, 0.04), at=(0, -0.18, 0.3))
        for k in range(5): kit.box(f'bar{k}', kit.mat('#3a3e48'), (0.012, 0.012, 0.2), at=(-0.08 + k * 0.04, -0.222, 0.02))
        for k in range(8): kit.box(f'step{k}', kit.mat('#9a9aa2'), (0.12, 0.05, 0.02), at=(-0.4 + k * 0.02, -0.1 + k * 0.05, k * 0.07))
        for k in range(6):
            kit.blob(f'spark{k}', kit.mat('#ffd36b', glow=0.6), (0.008, 0.008, 0.008), at=(-0.15 + (k % 2) * 0.33, 0.25 + (k % 2) * 0.05, 1.12 + k * 0.03))
        kit.box('lava', kit.mat('#ff7a2e', glow=0.5), (0.05, 0.5, 0.006), at=(0.3, -0.4, 0.0))
        for x in (-0.4, 0.42):
            kit.bbox(f'anvil{x}', kit.mat('#4a4e58', rough=0.35), (0.1, 0.05, 0.05), at=(x, -0.45, 0.05), width=0.004)
            kit.bbox(f'anb{x}', kit.mat(w.DWOOD), (0.05, 0.05, 0.05), at=(x, -0.45, 0), width=0.004)
make, far = w.detailed(draw, clutter=True)
