# Grand Bazaar: a great domed market hall in the realm colour ringed by awnings, minarets at its corners, goods heaped outside.
import math, random
from . import _works as w
from . import _wonder as o
from . import _quarter as q
def draw(kit):
    o.court(kit)
    q.box(kit, 'hall', kit.mat('#e8d8b4'), (0.6, 0.5, 0.3), at=(0, 0.2, 0))
    kit.cone('drum', kit.mat('#e8d8b4'), 0.2, 0.2, 0.08, seg=o.seg(12), at=(0, 0.2, 0.3))
    kit.blob('dome', kit.team(), (0.2, 0.2, 0.2), at=(0, 0.2, 0.38), jitter=0)
    kit.cone('finial', kit.mat(o.GOLD, rough=0.3), 0.02, 0.0, 0.1, seg=6, at=(0, 0.2, 0.57))
    for k, (x, y) in enumerate(((-0.36, 0.5), (0.36, 0.5), (-0.36, -0.08), (0.36, -0.08))):
        kit.cone(f'min{k}', kit.mat('#f0e6d2'), 0.045, 0.04, 0.6, seg=o.seg(8), at=(x, y, 0))
        kit.cone(f'minr{k}', kit.team(), 0.055, 0.0, 0.12, seg=o.seg(8), at=(x, y, 0.6))
    from . import _city
    rnd = random.Random(3)
    for k, (x, y, r) in enumerate(((-0.5, -0.35, -0.5), (0.0, -0.45, 0.0), (0.5, -0.35, 0.5))):
        if w.HI: _city.stall(kit, f'st{k}', (x, y, 0), r, rnd)
        else: kit.gable(f'aw{k}', kit.team(), 0.18, 0.1, 0.03, at=(x, y, 0.1))
    if w.HI:
        for k in range(12):
            fx = (k % 6 + 0.5) / 6 * 0.6 - 0.3
            kit.box(f'arch{k}', kit.mat('#5a3a2a'), (0.05, 0.01, 0.12), at=(fx, 0.2 + (0.252 if k >= 6 else -0.252), 0))
        for k, col in enumerate(('#c04030', '#3050a0', '#d0a040')):
            kit.box(f'rug{k}', kit.mat(col), (0.1, 0.006, 0.16), at=(-0.15 + k * 0.15, -0.055, 0.1))
        for k in range(6):
            a = k * 1.05
            kit.cone(f'jar{k}', kit.mat('#b0603a'), 0.025, 0.012, 0.07, seg=10, at=(0.55 + math.cos(a) * 0.06, 0.1 + math.sin(a) * 0.06, 0))
        for k, (x, y) in enumerate(((-0.36, 0.5), (0.36, 0.5), (-0.36, -0.08), (0.36, -0.08))):
            kit.cone(f'balc{k}', kit.mat('#d8c8a8'), 0.065, 0.065, 0.02, seg=10, at=(x, y, 0.45))
make, far = w.detailed(draw, clutter=True)
