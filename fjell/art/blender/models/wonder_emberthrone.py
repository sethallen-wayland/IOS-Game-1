# Ember Throne: a black basalt throne before a volcanic cone, lava glowing in its cracks, flames on pillars around it.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    kit.cone('cone', kit.mat('#3a3436'), 0.6, 0.18, 0.55, seg=o.seg(10), at=(0, 0.25, 0), jitter=0.03)
    kit.cone('crater', kit.mat('#ff6a2e', glow=0.5), 0.15, 0.15, 0.01, seg=o.seg(10), at=(0, 0.25, 0.55))
    q.box(kit, 'seat', kit.mat('#2a2628', rough=0.4), (0.3, 0.22, 0.2), at=(0, -0.15, 0))
    q.box(kit, 'back', kit.mat('#2a2628', rough=0.4), (0.34, 0.08, 0.6), at=(0, -0.02, 0))
    kit.box('cush', kit.team(), (0.24, 0.16, 0.03), at=(0, -0.17, 0.2))
    for x in (-0.45, 0.45):
        kit.cone(f'pil{x}', kit.mat('#2a2628'), 0.05, 0.04, 0.42, seg=o.seg(6), at=(x, -0.35, 0))
        o.flames(kit, f'fl{x}', (x, -0.35, 0.42), 1.0)
    if w.HI:
        for k in range(5):
            kit.cone(f'spk{k}', kit.mat('#2a2628'), 0.02, 0.0, 0.1 + (k == 2) * 0.06, seg=4, at=(-0.14 + k * 0.07, -0.02, 0.6))
        for k in range(8):
            a = k / 8 * math.tau + 0.2
            kit.rod(f'crack{k}', kit.mat('#ff7a2e', glow=0.5), (math.cos(a) * 0.17, 0.25 + math.sin(a) * 0.17, 0.53), (math.cos(a) * 0.56, 0.25 + math.sin(a) * 0.56, 0.03), 0.008, seg=3)
        for k in range(3): kit.blob(f'smoke{k}', kit.mat('#6a6460'), (0.08 + k * 0.03, 0.08 + k * 0.03, 0.06), at=(0.02 * k, 0.25, 0.65 + k * 0.1), jitter=0.2, seed=k)
        kit.box('armL', kit.mat('#2a2628'), (0.04, 0.2, 0.1), at=(-0.16, -0.15, 0.2)); kit.box('armR', kit.mat('#2a2628'), (0.04, 0.2, 0.1), at=(0.16, -0.15, 0.2))
        kit.blob('gemL', kit.mat('#ff5a3a', glow=0.4), (0.018, 0.018, 0.018), at=(-0.16, -0.25, 0.3)); kit.blob('gemR', kit.mat('#ff5a3a', glow=0.4), (0.018, 0.018, 0.018), at=(0.16, -0.25, 0.3))
make, far = w.detailed(draw, clutter=True)
